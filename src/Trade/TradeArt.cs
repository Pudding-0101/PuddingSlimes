using UnityEngine;
using UnityEngine.UI;

namespace Pudding.Slimes
{
    // Small procedural decorations. No extra texture atlas or per-frame allocations.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class TradeArt:MaskableGraphic
    {
        internal bool coin;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r=rectTransform.rect;
            float x=r.center.x,y=r.center.y;
            if(r.width<=0 || r.height<=0)return;
            void Point(float a,float b,Color32 c)=>vh.AddVert(new Vector3(a,b),c,Vector2.zero);
            void Fan(float cx,float cy,float rx,float ry,int sides,Color32 tint,float arc=2)
            {
                int first=vh.currentVertCount;
                Point(cx,cy,tint);
                for(int i=0;i<=sides;i++){
                    float angle=i*Mathf.PI*arc/sides;
                    Point(cx+rx*Mathf.Cos(angle),cy+ry*Mathf.Sin(angle),tint);
                    if(i>0)vh.AddTriangle(first,first+i+1,first+i);
                }
            }
            if(coin){
                float w=Mathf.Min(r.width,r.height)*.5f;
                Fan(x,y,w,w,18,new Color32(151,90,44,255));
                Fan(x,y+.6f,w*.87f,w*.87f,18,new Color32(255,219,134,255));
                Fan(x,y+.6f,w*.51f,w*.69f,4,new Color32(165,92,32,255));
                Fan(x,y+.6f,w*.23f,w*.36f,4,new Color32(255,234,170,255));
                return;
            }
            var a=new Color32(37,83,97,255);
            var b=new Color32(42,49,77,255);
            Point(r.xMin,r.yMin,a);Point(r.xMin,r.yMax,b);
            Point(r.xMax,r.yMax,b);Point(r.xMax,r.yMin,a);
            vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
            Fan(x,r.yMin,39,34,28,new Color32(70,141,144,255),1);
            Fan(x-5,r.yMin,32,32,28,new Color32(110,178,167,255),1);
            var star=new Color32(225,255,245,255);
            Fan(x-46,y+5,3,5,4,star);Fan(x+37,y+10,2,4,4,star);
            Fan(x+48,y-6,1.5f,2.5f,4,star);Fan(x-31,y+16,1,2,4,star);
        }
    }
}
