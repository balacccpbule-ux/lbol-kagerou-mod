namespace KagerouPrototype {
 // A transition takes a smaller reward from each neighboring anchor.
 internal readonly struct HuntMoon {
    internal readonly int Calls, Might, Fire, Graze;
    internal readonly bool Full;
    internal HuntMoon(int phase){
        // New / first quarter / full / last quarter are independent.
        (Calls,Might,Fire,Graze,Full)=phase switch {
            0=>(2,0,0,0,false),
            1=>(1,2,0,0,false),
            2=>(0,5,0,0,false),
            3=>(0,2,2,0,false),
            4=>(0,0,0,0,true),
            5=>(0,0,2,1,false),
            6=>(0,0,0,2,false),
            7=>(1,0,0,1,false),
            _=>throw new System.ArgumentOutOfRangeException(nameof(phase))
        };
    }
 }
}
