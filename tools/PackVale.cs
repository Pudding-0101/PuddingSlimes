using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
// Pack the existing RGB backdrop into a Unity DXT1 mip chain, bottom row first.
class PackVale {
    static int Pack(Color c){return (c.R>>3)<<11|(c.G>>2)<<5|(c.B>>3);}
    static Color Decode(int v){return Color.FromArgb((v>>11)*255/31,(v>>5&63)*255/63,(v&31)*255/31);}
    static Color Blend(Color a,Color b){return Color.FromArgb((2*a.R+b.R)/3,(2*a.G+b.G)/3,(2*a.B+b.B)/3);}
    static int Dist(Color a,Color b){
        int x=a.R-b.R,y=a.G-b.G,z=a.B-b.B;
        return x*x+y*y+z*z;
    }
    static void Main(string[] args){
        using(var src=new Bitmap(args[0]))
        using(var writer=new BinaryWriter(File.Create(args[1])))
        for(int w=1024;w>0;w/=2)
        using(var bmp=new Bitmap(w,w)){
            using(var g=Graphics.FromImage(bmp))
            using(var attr=new ImageAttributes()){
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(src,new Rectangle(0,0,w,w),0,0,src.Width,src.Height,GraphicsUnit.Pixel,attr);
            }
            var p=new Color[16];
            for(int y=0;y<w;y+=4)for(int x=0;x<w;x+=4){
                int a=0,b=0,max=-1;
                for(int i=0;i<16;i++){
                    p[i]=bmp.GetPixel(Math.Min(w-1,x+i%4),w-1-Math.Min(w-1,y+i/4));
                    for(int j=0;j<i;j++){
                        int d=Dist(p[i],p[j]);
                        if(d>max){max=d;a=Pack(p[i]);b=Pack(p[j]);}
                    }
                }
                int hi=Math.Max(a,b),lo=Math.Min(a,b);
                if(hi==lo){if(hi<65535)hi++;else lo--;}
                Color h=Decode(hi),l=Decode(lo);
                Color[] table={h,l,Blend(h,l),Blend(l,h)};
                uint bits=0;
                for(int i=0;i<16;i++){
                    int best=int.MaxValue,k=0;
                    for(int j=0;j<4;j++){
                        int d=Dist(table[j],p[i]);
                        if(d<best){best=d;k=j;}
                    }
                    bits|=(uint)k<<(2*i);
                }
                writer.Write((ushort)hi);writer.Write((ushort)lo);writer.Write(bits);
            }
        }
    }
}
