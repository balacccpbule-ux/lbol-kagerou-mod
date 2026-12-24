using UnityEngine;
using UnityEngine.UI;
namespace KagerouPrototype {
 // Like the game's mana tray, the rim and inset stay crisp at any UI scale.
 // One non-interactive mesh per plaque; redrawn only when its role changes.
 public sealed class MoonPlate:MaskableGraphic {
  internal const int Board=0,Idle=1,Current=2,Next=3,Chase=4,Hub=5;
  int style=-1;
  internal void SetStyle(int value){
   if(style==value)return;
   style=value;SetVerticesDirty();
  }
  static Color32 Ink(uint rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
  static void Bevel(VertexHelper vh,float x,float y,float cut,uint top,uint bottom){
   int start=vh.currentVertCount;
   void Add(float a,float b,uint c)=>vh.AddVert(new Vector2(a,b),Ink(c),Vector2.zero);
   Add(-x+cut,y,top);Add(x-cut,y,top);Add(x,y-cut,top);Add(x,-y+cut,bottom);
   Add(x-cut,-y,bottom);Add(-x+cut,-y,bottom);Add(-x,-y+cut,bottom);Add(-x,y-cut,top);
   for(int i=1;i<=6;i++)vh.AddTriangle(start,start+i,start+i+1);
  }
  static void Gem(VertexHelper vh,float x,float y,float w,float h,uint tint){
   int n=vh.currentVertCount;
   void Add(float a,float b)=>vh.AddVert(new Vector2(a,b),Ink(tint),Vector2.zero);
   Add(x-w,y);Add(x,y+h);Add(x+w,y);Add(x,y-h);
   vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
  }
  protected override void OnPopulateMesh(VertexHelper vh){
   vh.Clear();
   float x=rectTransform.rect.width/2,y=rectTransform.rect.height/2;
   bool board=style==Board,hub=style==Hub,quiet=style==Idle;
   float cut=board?40:hub?34:23;
   uint rim=style switch {Current=>0xffda82u,Next=>0x81f7dfu,Chase=>0xe5b7ffu,Idle=>0x9e927au,_=>0xeac180u};
   uint field=style switch {Current=>0x594127u,Next=>0x10544fu,Chase=>0x47345bu,Idle=>0x1b3039u,Board=>0x102530u,_=>0x183844u};
   uint lower=style switch {Current=>0x2d2019u,Next=>0x082f36u,Chase=>0x271d35u,_=>0x091822u};
   float edge=quiet?5:9;
   Bevel(vh,x,y,cut,0x071116,0x020911);
   Bevel(vh,x-2,y-2,cut-1,rim,quiet?0x59564du:0xac8452u);
   Bevel(vh,x-edge,y-edge,cut-4,field,lower);
   if(board||hub){
    Bevel(vh,x-14,y-14,cut-7,0x927750,0x4d483c);
    Bevel(vh,x-17,y-17,cut-8,field,lower);
   }
   if(!quiet){
    float t=y-edge-3;
    Gem(vh,0,t,35,12,0x0e222b);
    Gem(vh,0,t,18,9,rim);
    Gem(vh,0,-t,12,6,rim);
   }
   if(board)for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
    Gem(vh,i*(x-34),j*(y-34),12,12,rim);
  }
 }
}

