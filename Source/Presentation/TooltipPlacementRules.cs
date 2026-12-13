using System;
namespace KagerouPrototype {
 internal static class TooltipPlacementRules {
  // Native ordering is retained, but a marginally better edge must not flip an open tooltip.
  internal static int Choose(float[] overflow,int previous,float threshold=24f){
   if(overflow==null||overflow.Length==0)throw new ArgumentException("No tooltip positions");
   int best=0;
   for(int i=0;i<overflow.Length;i++){
    if(overflow[i]<=0){best=i;break;}
    if(overflow[i]<overflow[best])best=i;
   }
   if(previous>=0&&previous<overflow.Length&&overflow[previous]<=overflow[best]+threshold)return previous;
   return best;
  }
 }
}
