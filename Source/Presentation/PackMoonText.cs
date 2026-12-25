using System.Linq;
namespace KagerouPrototype {
 internal static class PackMoonText {
  static string P(string a,string b,string c,string d,string e)=>Wolf055Text.Pick(a,b,c,d,e);
  static string PF(System.FormattableString a,System.FormattableString b,System.FormattableString c,System.FormattableString d,System.FormattableString e)=>Wolf055Text.PickFormat(a,b,c,d,e);

  static int Gain(int amount,MoonPack pack=null)=>(pack??KgVisibleState.CurrentBattlePlayer?.Pack)?.MightGain(amount)??amount;
  static string Describe(int phase,bool shortForm,MoonPack pack=null){
   var moon=new HuntMoon(phase);
   if(moon.Full){
    string mana=KgManaIcons.One(LBoL.Base.ManaColor.Philosophy);
    return shortForm?P("狼化","狼化","Transform","狼化","늑대화")+"  +"+mana:
     PF($"获得{mana}，狼化。",$"獲得{mana}，狼化。",$"Transform and gain {mana}.",$"{mana}を得て狼化する。",$"{mana}을 얻고 늑대화한다.");
   }
   var lines=new System.Collections.Generic.List<string>(2);
   if(moon.Calls>0){
    int n=moon.Calls;
    if(n==1)
     lines.Add(shortForm
      ?P("召唤1只狼影","召喚1隻狼影","Call 1 wolf","狼影を1体召喚","늑대 1마리 소환")
      :P("召唤1只狼影。达到上限后改为召回离场的狼影。","召喚1隻狼影。達到上限後改為召回離場的狼影。",
         "Call 1 wolf. At capacity, recall absent wolves instead.",
         "狼影を1体召喚する。上限に達した場合、代わりに離れた狼影を呼び戻す。","늑대 1마리를 소환한다. 상한에 도달하면 대신 떠난 늑대를 복귀시킨다."));
    else
     lines.Add(shortForm
      ?PF($"召唤{n}只狼影",$"召喚{n}隻狼影",$"Call {n} wolves",$"狼影を{n}体召喚",$"늑대 {n}마리 소환")
      :PF($"召唤{n}只狼影。达到上限后改为召回离场的狼影。",$"召喚{n}隻狼影。達到上限後改為召回離場的狼影。",
         $"Call {n} wolves. At capacity, recall absent wolves instead.",
         $"狼影を{n}体召喚する。上限に達した場合、代わりに離れた狼影を呼び戻す。",$"늑대 {n}마리를 소환한다. 상한에 도달하면 대신 떠난 늑대를 복귀시킨다."));
   }
   if(moon.Might>0){
    int n=Gain(moon.Might,pack);
    lines.Add(shortForm
      ?PF($"本场狼影威+{n}",$"本場狼影威+{n}",$"Base Might +{n}",$"基本の威+{n}",$"기본 위력 +{n}")
      :PF($"本场战斗中，所有狼影的威和基础威提高{n}点。",$"本場戰鬥中，所有狼影的威和基礎威提高{n}點。",
         $"All wolves gain {n} current and base Might this battle.",$"この戦闘中、全ての狼影の現在の威と基本の威が{n}増える。",$"이번 전투 동안 모든 늑대의 현재 및 기본 위력이 {n} 증가한다."));
   }
   if(moon.Fire>0){
    int n=moon.Fire;
    lines.Add(shortForm
      ?PF($"暂得火力+{n}",$"暫得火力+{n}",$"Temp. FP +{n}",$"臨時火力+{n}",$"일시 화력 +{n}")
      :PF($"获得{n}点暂得火力。",$"獲得{n}點暫得火力。",$"Gain {n} Temporary Firepower.",$"臨時火力{n}を得る。",$"일시 화력을 {n} 얻는다."));
   }
   if(moon.Graze>0){
    int n=moon.Graze;
    lines.Add(shortForm
      ?PF($"获得{n}层闪避",$"獲得{n}層閃避",$"Gain {n} Graze",$"グレイズ{n}を得る",$"그레이즈 {n} 획득")
      :PF($"获得{n}层闪避。",$"獲得{n}層閃避。",$"Gain {n} Graze.",$"グレイズ{n}を得る。",$"그레이즈를 {n} 얻는다."));
   }
   return string.Join("\n",lines);
  }
  internal static string Action(int phase)=>Describe(phase,false);
  static string TileEffect(int phase,MoonPack pack=null)=>Describe(phase,true,pack);
  internal static string Mark(int kind,MoonPack pack=null)=>kind switch{
    1=>P("牙 · 最弱狼影威+2","牙 · 最弱狼影威+2","Fang · Low +2","牙・最弱の威+2","송곳니 · 최저+2").Replace("+2","+"+Gain(2,pack)),
    2=>P("归 · 召回1只狼影","歸 · 召回1隻狼影","Home · Recall 1","帰・1体帰還","귀환 · 1마리 복귀"),
    3=>P("明 · 抽1张牌","明 · 抽1張牌","Light · Draw 1","明・1枚引く","빛 · 1장 뽑기"),
    _=>""
  };
  static string Detail(int kind,MoonPack pack=null)=>kind==2
     ?PF($"归 · 召回1只狼影。若已全部在场，威最高的1只狼影获得{Gain(1,pack)}点威。",$"歸 · 召回1隻狼影。若已全部在場，威最高的1隻狼影獲得{Gain(1,pack)}點威。",$"Home · Recall 1 wolf. If all are present, the strongest gains {Gain(1,pack)} Might.",$"帰・狼影を1体呼び戻す。全員いるなら最強の狼影に威+{Gain(1,pack)}。",$"귀환 · 늑대 1마리 복귀. 모두 대기 중이면 가장 강한 늑대의 위력+{Gain(1,pack)}.")
     :Mark(kind,pack);
  internal static string Info(int phase,BattleRules r){
   return Join(phase,r?.Progress.OlderMarks[phase]??0,r?.Progress.Marks[phase]??0);
  }
  internal static string Join(int phase,int older,int recent,MoonPack pack=null)=>Describe(phase,false,pack)+(older>0?"\n"+Detail(older,pack):"")+(recent>0?"\n"+Detail(recent,pack):"");
  internal static string Inscribe(int phase,BattleRules r)=>Join(phase,r?.Progress.Slots==2?r.Progress.Marks[phase]:0,3)+KgEtchCard.Warning(r?.Progress,phase,3);
  internal static string PathOnly=>P("自然转月不触发","自然轉月不觸發","No passive effect","自然移動は効果なし","자연 전환 효과 없음");
  static string ShortInfo(int phase,BattleRules rules){
   var mark=Pair(rules?.Progress.OlderMarks[phase]??0,rules?.Progress.Marks[phase]??0);
   return TileEffect(phase).Replace("\n"," · ")+(mark==""?"":" · "+mark);
  }
  internal static string Preview(BattleRules r,MoonForecastEntry[] path,bool manual){
   return string.Join("\n",path.Where(f=>f.Valid&&f.Known).Select(f=>KgVisibleState.PhaseNames[f.Phase]+(manual?" · "+ShortInfo(f.Phase,r):"")));
  }
  static string Pair(int old,int current,MoonPack pack=null){
   if(old==0)return Mark(current,pack);
   string Short(int kind)=>kind==1?P("牙+2","牙+2","Fang +2","牙+2","이빨+2"):
    kind==2?P("归","歸","Home","帰","귀환"):P("抽1","抽1","Draw 1","1枚","뽑기 1");
   return (Short(old)+" · "+Short(current)).Replace("+2","+"+Gain(2,pack));
  }
  internal static string Tile(int phase,int mark,int older=0,MoonPack pack=null){
   string extra=mark>0?"\n<size=41><color=#FFD194>"+Pair(older,mark,pack)+"</color></size>":"";
   const int spacing=57;
   return "<line-height="+spacing+"><size=48><color=#F5E7D4>"+KgVisibleState.PhaseNames[phase]+"</color></size>\n<size=41>"+TileEffect(phase,pack)+"</size>"+extra+"</line-height>";
  }
 }
}
