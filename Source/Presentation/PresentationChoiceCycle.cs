using System;

namespace KagerouPrototype {
 // Cosmetic RNG only. Each shuffled group uses every variant; group boundaries cannot repeat.
 internal sealed class PresentationChoiceCycle {
  readonly Random random;
  int[] bag=Array.Empty<int>();
  int position,last=-1;
  internal PresentationChoiceCycle(Random random){this.random=random??throw new ArgumentNullException(nameof(random));}
  internal int Next(int count){
   if(count<=0)throw new ArgumentOutOfRangeException(nameof(count));
   if(count!=bag.Length||position>=bag.Length){
    bag=new int[count];for(int i=0;i<count;i++)bag[i]=i;
    for(int i=count-1;i>0;i--){int j=random.Next(i+1);int temp=bag[i];bag[i]=bag[j];bag[j]=temp;}
    if(count>1&&bag[0]==last){int j=1+random.Next(count-1);int temp=bag[0];bag[0]=bag[j];bag[j]=temp;}
    position=0;
   }
   return last=bag[position++];
  }
 }
}
