using UnityEngine;
namespace KagerouPrototype {
 internal sealed class HuntFormation {
    readonly Vector3[] goals=new Vector3[MoonPack.ActorLimit];
    internal Vector3 this[int i]=>goals[i];
    // Stable slot for each inactive volunteer. The next one leans out in front.
    internal void Arrange(MoonPack p,float left,float right){
        int count=p.Ready+(p.Present(MoonPack.Echo)?1:0);if(count==0)return;
        int front=count==1?1:count>=3&&right>=1.08f?2:1;
        if(count>=4)front=count==6||count==5&&right>=left?3:2;
        if(count==3&&left<1.04f)front=2;
        int rear=count-front;
        // A pack of guards still needs a front slot, but has no gold lead.
        int anchor=p.Next;
        if(anchor<0)for(int i=0;i<p.Count;i++)if(p.Present(i)){anchor=i;break;}
        if(anchor<0&&p.Present(MoonPack.Echo))anchor=MoonPack.Echo;
        if(anchor<0)return;
        Place(anchor,0,front,1,right,p.Next>=0);
        int rank=1;
        for(int i=0;i<MoonPack.ActorLimit;i++){
            if(!p.Present(i)||i==anchor)continue;
            if(rank<front)Place(i,rank,front,1,right,false);
            else Place(i,rank-front,rear,-1,left,false);
            rank++;
        }
    }
    void Place(int i,int lane,int n,int side,float room,bool next){
        if(n==3){
            float w=Mathf.Clamp((room-.20f)/2.1f,.26f,.34f);
            float far=room-w*.5f-.012f,inner=Mathf.Max(.20f+w*.46f,far-w);
            bool outside=side>0?lane==0:lane==1;
            float column=lane==2?(inner+far)*.5f:outside?far:inner;
            goals[i]=new Vector3(side*column,lane==2?.535f:outside?.115f:.185f,w);
            return;
        }
        float width=n==1?.41f:Mathf.Clamp((room-.49f)/2,.305f,.38f);
        float edge=room-width*.5f-.012f;
        float near=Mathf.Min(edge,(side<0?.52f:.47f)+width*.5f);
        float x=near,y=.125f;
        if(n==1)x=Mathf.Min(edge,near+(next?.09f:.015f));
        else{
            bool outside=side>0?lane==0:lane==1;
            if(edge-near<width*.93f)near=Mathf.Max(.23f+width*.5f,edge-width);
            x=outside?edge:near;
            if(!outside)y+=edge-near<width*.89f?.39f:.16f;
        }
        goals[i]=new Vector3(side*x,y,width);
    }
 }
}