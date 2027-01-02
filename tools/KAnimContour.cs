using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;

// Offline BILD v10 renderer. Read unmodified banks, emit only the replacement atlas.
class KAnimContour {
    static string Name(BinaryReader b){return Encoding.UTF8.GetString(b.ReadBytes(b.ReadInt32()));}
    static int Light(int c){return Math.Max(c&255,Math.Max((c>>8)&255,(c>>16)&255));}
    static int Mix(int c,double w){
        int v=c&unchecked((int)0xff000000);
        for(int k=0;k<24;k+=8){
            int a=(c>>k)&255;
            v|=(int)Math.Round(a-w*Math.Max(0,a-10))<<k;
        }
        return v;
    }
    static int Render(int[] atlas,int stride,Rectangle rect,double extra,double limit,double shade){
        // Flood from outside the sprite only. Never seed a line on an enclosed detail.
        int w=rect.Width+2,h=rect.Height+2,n=w*h;
        int[] px=new int[n],q=new int[n];
        for(int y=1;y<h-1;y++)Array.Copy(atlas,(y+rect.Top-1)*stride+rect.Left,px,y*w+1,w-2);
        int[] dirs={1,-1,w,-w};
        bool[] outside=new bool[n];outside[0]=true;
        int tail=1;
        for(int i=0;i<tail;i++)foreach(int d in dirs){
            int j=q[i]+d;
            if(j<0||j>=n||outside[j]||(uint)px[j]>>24>=128)continue;
            outside[j]=true;q[tail++]=j;
        }
        // Two chamfer passes give distance from the exterior and the nearest dark edge.
        float[] depth=new float[n],ink=new float[n];
        for(int j=0;j<n;j++){
            depth[j]=outside[j]?0:999;
            ink[j]=999;
        }
        for(int pass=0;pass<2;pass++){
            int step=pass==0?1:-1;
            for(int i=w+1;i<n-w-1;i++){
                int j=pass==0?i:n-1-i;
                if(!outside[j])depth[j]=Math.Min(depth[j],Math.Min(1+Math.Min(depth[j-step],depth[j-step*w]),
                    1.414214f+Math.Min(depth[j-step*w-1],depth[j-step*w+1])));
            }
        }
        for(int j=w+1;j<n-w-1;j++)if(depth[j]>0&&depth[j]<=limit&&Light(px[j])<=72)
            ink[j]=0;
        // Trace inward only from ink connected to the outer edge.
        bool[] connected=new bool[n];tail=0;
        for(int j=w+1;j<n-w-1;j++)if(depth[j]==1&&ink[j]==0){connected[j]=true;q[tail++]=j;}
        for(int i=0;i<tail;i++)foreach(int d in dirs){
            int j=q[i]+d;
            if(!connected[j]&&ink[j]==0){connected[j]=true;q[tail++]=j;}
        }
        int changed=0;
        float[] coverage=new float[n];
        for(int i=0;i<tail;i++){
            int j=q[i];
            coverage[j]=(float)shade;
            int r=(int)Math.Ceiling(extra);
            if(connected[j-1]&&connected[j+1]&&connected[j-w]&&connected[j+w])continue;
            for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++){
                int k=j+y*w+x;
                if(k<0||k>=n||Math.Abs(k%w-j%w)>r||outside[k]||depth[k]<=depth[j]||
                    depth[k]>limit+extra||connected[k]||ink[k]==0)continue;
                float a=(float)Math.Min(1,extra+1-Math.Sqrt(x*x+y*y));
                if(a>coverage[k])coverage[k]=a;
            }
        }
        for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){
            int j=y*w+x;
            if(coverage[j]<=0)continue;
            int c=Mix(px[j],coverage[j]);
            if(c!=px[j]){atlas[(rect.Top+y-1)*stride+rect.Left+x-1]=c;changed++;}
        }
        return changed;
    }
    static void Bank(string root,string dest,string name,string layer,double width,double extra,double shade){
        string id="pudding_"+name;
        string path=Path.Combine(root,id,id);
        using(var b=new BinaryReader(File.OpenRead(path+"_build.bytes")))
        using(var im=new Bitmap(path+"_0.png")){
            if(b.ReadInt32()!=0x444c4942||b.ReadInt32()!=10)throw new InvalidDataException(id);
            int symbols=b.ReadInt32(),frames=b.ReadInt32();
            if(Name(b)!=id)throw new InvalidDataException(id);
            var keys=new List<uint>();var boxes=new List<Rectangle>();
            for(int i=0;i<symbols;i++){
                uint key=b.ReadUInt32();b.BaseStream.Position+=12;int count=b.ReadInt32();
                for(int f=0;f<count;f++){
                    b.BaseStream.Position+=8;if(b.ReadInt32()!=0)throw new InvalidDataException();
                    b.BaseStream.Position+=16;
                    keys.Add(key);
                    boxes.Add(Rectangle.FromLTRB((int)Math.Round(b.ReadSingle()*im.Width),(int)Math.Round(b.ReadSingle()*im.Height),
                        (int)Math.Round(b.ReadSingle()*im.Width),(int)Math.Round(b.ReadSingle()*im.Height)));
                }
            }
            var names=new Dictionary<uint,string>();
            for(int i=b.ReadInt32();i>0;i--){uint k=b.ReadUInt32();names.Add(k,Name(b));}
            var data=im.LockBits(new Rectangle(0,0,im.Width,im.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
            int[] a=new int[im.Width*im.Height];Marshal.Copy(data.Scan0,a,0,a.Length);
            var seen=new HashSet<Rectangle>();int delta=0;
            for(int i=0;i<frames;i++){
                string symbol=names[keys[i]];
                if(symbol!="ui"&&symbol!=layer&&symbol!=id)continue;
                var box=boxes[i];if(!seen.Add(box))continue;
                double scale=box.Width/width;
                double grow=extra*scale;
                delta+=Render(a,im.Width,box,grow,Math.Max(1.5,extra*scale*4.1),shade);
            }
            Marshal.Copy(a,0,data.Scan0,a.Length);im.UnlockBits(data);
            if(delta==0)throw new InvalidDataException(id);
            Console.WriteLine(id+" "+seen.Count+" frames "+delta+" samples");
            string dir=Path.Combine(dest,id);
            Directory.CreateDirectory(dir);im.Save(Path.Combine(dir,id+"_0.png"),ImageFormat.Png);
        }
    }
    static void Main(string[] args){
        string root=Path.GetFullPath(args[0]),dest=Path.GetFullPath(args[1]);
        if(String.Equals(root,dest,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException();
        if(Directory.Exists(dest))throw new IOException("Choose a new output folder.");
        var lines=File.ReadAllLines(args[2]);
        if(lines.Length!=18)throw new InvalidDataException("Expected 17 source hashes.");
        using(var hash=System.Security.Cryptography.SHA256.Create()){
            for(int i=1;i<lines.Length;i++){
                var row=lines[i].Split('\t');
                string png=Path.Combine(root,Path.GetFileName(Path.GetDirectoryName(row[0])),Path.GetFileName(row[0]));
                using(var s=File.OpenRead(png)){
                    string digest=BitConverter.ToString(hash.ComputeHash(s)).Replace("-","");
                    if(!String.Equals(digest,row[1],StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Expected original, unprocessed atlas: "+png);
                }
            }
        }
        foreach(var n in "gelstone fluorite frostrock".Split())Bank(root,dest,n,null,296,3.8,.73);
        foreach(var n in "cat_slime cat_slime_baby".Split())Bank(root,dest,n,"body",576,2.4,.38);
        foreach(var n in "blue_slime amber_slime mud_slime frost_slime tidal_slime".Split())Bank(root,dest,n,"body",108,.39,.36);
        foreach(var n in "blast_generator royal_blast_generator".Split())Bank(root,dest,n,"housing",880,1.55,.42);
        foreach(var n in "basic_chemical_station advanced_chemical_station distiller".Split())Bank(root,dest,n,"chassis",830,1.85,.42);
        Bank(root,dest,"settling_tank","chassis",540,1.62,.42);
        Bank(root,dest,"wine_cask","body",800,1.8,.42);
    }
}

