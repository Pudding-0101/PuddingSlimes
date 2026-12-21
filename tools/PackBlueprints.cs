// Offline KAnim packer. Run once after exporting a building's colored source art.
// Usage: PackBlueprints <source anim/assets> <staging anim/assets> pudding_dish ...
// The game tints the place symbol for legal, forbidden and unreachable positions.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class PackBlueprints
{
    const string Symbol="place";
    static readonly uint Key=Hash(Symbol);
    static uint Hash(string name) {
        uint v=0;
        foreach(char c in name) v=unchecked(v*65599u+c);
        return v;
    }
    static void Require(bool pass,string message) {
        if(!pass)throw new InvalidDataException(message);
    }
    static string Text(BinaryReader r)=>Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
    static byte[] AppendName(BinaryReader r,BinaryWriter w) {
        int n=r.ReadInt32();
        w.Write(n+1);
        for(int i=0;i<n;i++){
            uint h=r.ReadUInt32();Require(h!=Key,"Already has place symbol");
            int size=r.ReadInt32();
            w.Write(h);w.Write(size);w.Write(r.ReadBytes(size));
        }
        Require(r.BaseStream.Position==r.BaseStream.Length,"Unexpected name table");
        w.Write(Key);w.Write(Symbol.Length);w.Write(Encoding.ASCII.GetBytes(Symbol));
        return ((MemoryStream)w.BaseStream).ToArray();
    }

    // All atlas calculations below use top-left pixel coordinates, including
    // the Flash transforms in ANIM. Preserve the exact pivot and frame bounds.
    class Piece {
        public int offset;
        public float x,y,w,h;
        public Rectangle rect;
    }
    readonly Dictionary<(uint,int),Piece> pieces=new Dictionary<(uint,int),Piece>();
    readonly List<Piece> regions=new List<Piece>();
    int table,oldW,oldH;
    void ReadBuild(byte[] bytes,string id){
        using var r=new BinaryReader(new MemoryStream(bytes));
        Require(r.ReadUInt32()==0x444c4942 && r.ReadInt32()==10,"Expected BILD v10");
        int count=r.ReadInt32(),total=r.ReadInt32();
        Require(Text(r)==id,"Build id mismatch");
        for(int i=0;i<count;i++){
            uint hash=r.ReadUInt32();
            Require(hash!=Key,"Input already packed");
            r.BaseStream.Position+=12;
            int n=r.ReadInt32();
            for(int j=0;j<n;j++){
                int key=r.ReadInt32(),len=r.ReadInt32();
                Require(r.ReadInt32()==0,"Expected single atlas");
                var p=new Piece{x=r.ReadSingle(),y=r.ReadSingle(),w=r.ReadSingle(),h=r.ReadSingle(),
                    offset=(int)r.BaseStream.Position};
                int X()=> (int)Math.Round(r.ReadSingle()*oldW);
                int Y()=> (int)Math.Round(r.ReadSingle()*oldH);
                p.rect=Rectangle.FromLTRB(X(),Y(),X(),Y());
                Require(p.rect.Width>0 && p.rect.Height>0 && p.w>0 && p.h>0,"Invalid symbol");
                for(int k=0;k<len;k++)pieces.Add((hash,key+k),p);
                regions.Add(p);total--;
            }
        }
        Require(total==0,"Frame count");
        table=(int)r.BaseStream.Position;
    }
    static int[] Pixels(Bitmap bmp,int[] data=null){
        var bits=bmp.LockBits(new Rectangle(0,0,bmp.Width,bmp.Height),
            data==null?ImageLockMode.ReadOnly:ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        try{
            Require(bits.Stride==bmp.Width*4,"Unexpected stride");
            if(data==null){
                data=new int[bmp.Width*bmp.Height];
                Marshal.Copy(bits.Scan0,data,0,data.Length);
            }else Marshal.Copy(data,0,bits.Scan0,data.Length);
            return data;
        }finally{bmp.UnlockBits(bits);}
    }
    class Layer {
        public Piece p;
        public float opacity,a,b,c,d,tx,ty;
    }
    int width,height;
    float midX,midY,boundW,boundH;
    int[] original;
    // Composite in back-to-front order. Thin glass, colored lamps and parts
    // behind the casing must not add construction lines on top of the casing.
    Bitmap Render(byte[] frame){
        using var r=new BinaryReader(new MemoryStream(frame));
        midX=r.ReadSingle();midY=r.ReadSingle();boundW=r.ReadSingle();boundH=r.ReadSingle();
        width=(int)Math.Ceiling(boundW);height=(int)Math.Ceiling(boundH);
        int n=r.ReadInt32();
        var parts=new List<Layer>();
        for(int i=0;i<n;i++){
            var piece=pieces[(r.ReadUInt32(),r.ReadInt32())];
            r.BaseStream.Position+=8;
            float opacity=r.ReadSingle();
            r.BaseStream.Position+=12;
            var layer=new Layer{p=piece,opacity=opacity,a=r.ReadSingle(),b=r.ReadSingle(),
                c=r.ReadSingle(),d=r.ReadSingle(),tx=r.ReadSingle(),ty=r.ReadSingle()};
            r.ReadSingle();
            if(opacity>0.12f)parts.Add(layer);
        }
        var canvas=new Bitmap(width,height);
        using var atlas=new Bitmap(oldW,oldH);
        Pixels(atlas,original);
        using var g=Graphics.FromImage(canvas);
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
        g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
        using var attrs=new ImageAttributes();
        parts.Reverse();
        foreach(var t in parts){
            Piece p=t.p;
            PointF Map(float u,float v){
                float x=p.x+(u-.5f)*p.w,y=p.y+(v-.5f)*p.h;
                return new PointF((t.a*x+t.c*y+t.tx-midX)*width/boundW+width*.5f,
                                  (t.b*x+t.d*y+t.ty-midY)*height/boundH+height*.5f);
            }
            attrs.SetColorMatrix(new ColorMatrix{Matrix33=t.opacity});
            g.DrawImage(atlas,new[]{Map(0,0),Map(1,0),Map(0,1)},p.rect,GraphicsUnit.Pixel,attrs);
        }
        return canvas;
    }
    // Rasterize two weights of linework: an unbroken silhouette, and finer
    // structural seams. Smooth shading isn't part of the construction plan.
    Bitmap Trace(Bitmap art){
        int[] color=Pixels(art),mask=new int[color.Length];
        float[] light=new float[mask.Length],alpha=new float[mask.Length];
        for(int i=0;i<color.Length;i++){
            int x=color[i];
            alpha[i]=(uint)x>>24;
            light[i]=((x>>16&255)*3+(x>>8&255)*6+(x&255))*.1f;
        }
        int[] dirs={1,width,width+1,width-1};
        for(int y=0;y<height;y++)for(int x=0;x<width;x++){
            int i=y*width+x;
            float a=alpha[i];
            float outer=0,seam=0;
            if(a>8){
                foreach(int dir in dirs){
                    int dx=dir==1 || dir==width+1?1:dir==width?0:-1;
                    int dy=dir==1?0:1;
                    bool diagonal=dx!=0 && dy!=0;
                    int reach=diagonal?4:6;
                    float Before(int n)=>x-n*dx<0 || x-n*dx>=width || y-n*dy<0?0:alpha[i-n*dir];
                    float After(int n)=>x+n*dx<0 || x+n*dx>=width || y+n*dy>=height?0:alpha[i+n*dir];
                    float left=Before(reach),right=After(reach);
                    float contour=a-Math.Min(left,right);
                    outer=Math.Max(outer,contour);
                    if(Math.Min(left,right)<100)continue;
                    // Trace the edge on its shaded side. Stencil directions let
                    // narrow dark seams share a center and keep broad panels hollow.
                    int s=diagonal?2:3;
                    if(Before(s)<140 || After(s)<140)continue;
                    float side=Math.Max(light[i-s*dir],light[i+s*dir]);
                    float delta=side-light[i];
                    float strength=Math.Min(191,(delta-7)*3.3f);
                    seam=Math.Max(seam,strength);
                }
            }
            int intensity=(int)Math.Min(255,Math.Max(outer,Math.Min(a,seam)));
            mask[i]=(intensity<<24)|0xffffff;
        }
        var plan=new Bitmap(width,height);
        Pixels(plan,mask);
        return plan;
    }

    // Prefer unused atlas space. Keep all old texel rectangles fixed even if
    // we have to append a strip. Leave a gutter for bilinear sampling.
    Rectangle Allocate(out int newH){
        const int pad=6;
        newH=oldH;
        var xs=new[]{pad}.Concat(regions.Select(p=>p.rect.Right+pad*2)).Distinct().OrderBy(v=>v);
        var ys=new[]{pad}.Concat(regions.Select(p=>p.rect.Bottom+pad*2)).Distinct().OrderBy(v=>v);
        Rectangle best=Rectangle.Empty;
        int growth=int.MaxValue;
        foreach(float density in new[]{.8f,.72f,.64f,.56f}){
            int w=(int)Math.Ceiling(width*density),h=(int)Math.Ceiling(height*density);
            foreach(int y in ys)foreach(int x in xs){
                var area=new Rectangle(x,y,w,h);
                if(area.Right+pad>oldW || regions.Any(p=>Rectangle.Inflate(p.rect,2*pad,2*pad).IntersectsWith(area)))continue;
                if(area.Bottom+pad<=oldH)return area;
                if(density>=.72f && area.Bottom+pad-oldH<growth){
                    growth=area.Bottom+pad-oldH;best=area;
                }
            }
        }
        Require(!best.IsEmpty,"No room for blueprint");
        newH=(best.Bottom+pad+3)&~3;
        return best;
    }
    void PackAtlas(string file,Bitmap plan,Rectangle area,int newH){
        using var small=new Bitmap(area.Width,area.Height);
        using(var g=Graphics.FromImage(small)){
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
            g.DrawImage(plan,new Rectangle(0,0,area.Width,area.Height),0,0,width,height,GraphicsUnit.Pixel);
        }
        int[] outline=Pixels(small);
        int[] packed=new int[oldW*newH];
        Array.Copy(original,packed,original.Length);
        int ink=0;
        for(int y=-2;y<area.Height+2;y++)for(int x=-2;x<area.Width+2;x++){
            int alpha=(x<0 || y<0 || x>=area.Width || y>=area.Height)?0:
                (int)((uint)outline[y*area.Width+x]>>24);
            if(alpha>48)ink++;
            packed[(area.Top+y)*oldW+area.Left+x]=(alpha<<24)|0xffffff;
        }
        Require(ink>outline.Length*.02 && ink<outline.Length*.66,"Empty or opaque blueprint");
        using var atlas=new Bitmap(oldW,newH);
        Pixels(atlas,packed);
        atlas.Save(file,ImageFormat.Png);
        using var check=new Bitmap(file);
        Require(Pixels(check).SequenceEqual(packed),"Atlas roundtrip");
    }
    byte[] Build(byte[] src,Rectangle area,int newH){
        using var r=new BinaryReader(new MemoryStream(src));
        using var w=new BinaryWriter(new MemoryStream());
        w.Write(r.ReadBytes(8));w.Write(r.ReadInt32()+1);w.Write(r.ReadInt32()+1);
        w.Write(r.ReadBytes(table-16));
        if(newH!=oldH){
            foreach(var piece in regions){
                w.BaseStream.Position=piece.offset+4;
                w.Write((float)piece.rect.Top/newH);
                w.BaseStream.Position+=4;
                w.Write((float)piece.rect.Bottom/newH);
            }
        }
        w.BaseStream.Position=table;
        w.Write(Key);w.Write(Key);
        foreach(int v in new[]{0,0,1,0,1,0})w.Write(v);
        foreach(float v in new[]{0,0,boundW,boundH,(float)area.Left/oldW,(float)area.Top/newH,
            (float)area.Right/oldW,(float)area.Bottom/newH})w.Write(v);
        return AppendName(r,w);
    }
    byte[] place;
    byte[] Animation(byte[] src){
        using var r=new BinaryReader(new MemoryStream(src));
        using var w=new BinaryWriter(new MemoryStream());
        Require(r.ReadUInt32()==0x4d494e41 && r.ReadInt32()==5,"Expected ANIM v5");
        w.Write(src,0,8);
        int count=r.ReadInt32(),frames=r.ReadInt32(),clips=r.ReadInt32();
        w.Write(count);w.Write(frames);w.Write(clips);
        for(int i=0;i<clips;i++){
            int start=(int)r.BaseStream.Position;
            string clip=Text(r);
            r.BaseStream.Position+=8;
            int n=r.ReadInt32();
            w.Write(src,start,(int)r.BaseStream.Position-start);
            for(int j=0;j<n;j++){
                int at=(int)r.BaseStream.Position;
                float x=r.ReadSingle(),y=r.ReadSingle();
                r.BaseStream.Position+=8;
                int elements=r.ReadInt32();
                r.BaseStream.Position+=60*elements;
                int len=20+60*elements;
                if(clip!=Symbol){w.Write(src,at,len);continue;}
                var frame=new ArraySegment<byte>(src,at,len);
                if(place==null)place=frame.ToArray();
                Require(place.SequenceEqual(frame),"Animated source placement requires review");
                w.Write(src,at,16);w.Write(1);
                w.Write(Key);w.Write(0);w.Write(Key);w.Write(0);
                foreach(float v in new[]{1,1,1,1,1,0,0,1,x,y,0})w.Write(v);
                count+=1-elements;
            }
        }
        Require(place!=null,"Missing placement clip");
        w.BaseStream.Position=8;
        w.Write(count);
        w.BaseStream.Position=w.BaseStream.Length;
        w.Write(r.ReadInt32());
        return AppendName(r,w);
    }
    void Run(string source,string target,string id){
        string from=Path.Combine(source,id,id),to=Path.Combine(target,id,id);
        Directory.CreateDirectory(Path.Combine(target,id));
        using(var png=new Bitmap(from+"_0.png")){
            oldW=png.Width;oldH=png.Height;original=Pixels(png);
        }
        byte[] build=File.ReadAllBytes(from+"_build.bytes");
        ReadBuild(build,id);
        byte[] anim=Animation(File.ReadAllBytes(from+"_anim.bytes"));
        using var art=Render(place);
        using var plan=Trace(art);
        var area=Allocate(out int height);
        PackAtlas(to+"_0.png",plan,area,height);
        File.WriteAllBytes(to+"_build.bytes",Build(build,area,height));
        File.WriteAllBytes(to+"_anim.bytes",anim);
        Console.WriteLine("{0} {1}x{2}, +{3} rows",id,area.Width,area.Height,height-oldH);
    }
    static void Main(string[] args){
        Require(args.Length>2 && Path.GetFullPath(args[0])!=Path.GetFullPath(args[1]),"Use a separate staging directory");
        foreach(var id in args.Skip(2))new PackBlueprints().Run(args[0],args[1],id);
    }
}

