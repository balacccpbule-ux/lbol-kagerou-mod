using LBoL.Presentation.UI;
using LBoL.Presentation.UI.Widgets;
using UnityEngine;

namespace KagerouPrototype {
 // The number has no raycast target. PackStage asks the native tooltip layer
 // to show this source only after it has hit a visible part of a wolf.
 public sealed class WolfTooltip : TooltipSource {
    static readonly TooltipPosition[] positions={
        new TooltipPosition(TooltipDirection.Top,TooltipAlignment.Center),
        new TooltipPosition(TooltipDirection.Right,TooltipAlignment.Center),
        new TooltipPosition(TooltipDirection.Left,TooltipAlignment.Center)};
    public override RectTransform TargetRectTransform=>(RectTransform)transform;
    public override TooltipPosition[] TooltipPositions=>positions;
    public override float Gap=>14;
    public override string Title=>title;
    public override string Description=>detail;
    string title,detail;
    static string T(string a,string b,string c,string d,string e)=>Wolf055Text.Pick(a,b,c,d,e);
    static string TF(System.FormattableString a,System.FormattableString b,System.FormattableString c,System.FormattableString d,System.FormattableString e)=>Wolf055Text.PickFormat(a,b,c,d,e);
    internal void Bind(MoonPack pack,int i){
        int power=pack.Effective(i);
        string shown=pack.Display(i);
        int damage=pack.Preview(i,out int times,out _);
        bool first=pack.Next==i;
        string state=pack.Guarding(i)?T("防反姿态","防反姿態","Counter stance","防御反撃態勢","방어 반격 태세"):
            first?T("预备","預備","Next","次の狼影","다음 출격"):T("攻击姿态","攻擊姿態","Attack stance","攻撃態勢","공격 태세");
        title=TF($"狼影 · 威 {shown}",$"狼影 · 威 {shown}",$"Wolf · Might {shown}",$"狼影・威 {shown}",$"늑대 그림자 · 위력 {shown}")+"  "+state;
        string repeats=times>1?TF($" {times} 次",$" {times} 次",$" {times} times",$"を{times}回",$" {times}회"):T("","","","を","");
        string amount=TF($"{damage} 点伤害{repeats}。",$"{damage} 點傷害{repeats}。",$"{damage} damage{repeats}",$"{damage}ダメージ{repeats}",$"피해 {damage}{repeats}");
        detail=TF($"造成 {amount}",$"造成 {amount}",$"Deal {amount}.",$"{amount}与える。",$"{amount}.");
        if(pack.Guarding(i)){
            int counter=pack.CounterDamage(power);
            detail=TF($"不可主动派遣。最多抵挡{power}点攻击伤害后离场。若攻击者仍存活，对其造成{counter}点伤害。",$"不可主動派遣。最多抵擋{power}點攻擊傷害後離場。若攻擊者仍存活，對其造成{counter}點傷害。",$"Cannot be sent. Prevent up to {power} unblocked attack damage and leave. Deal {counter} to the attacker if still alive.",$"指令では出撃しない。攻撃ダメージを最大{power}防いで離れる。攻撃者が生存していれば{counter}ダメージを与える。",$"출격 지시 불가. 공격 피해를 최대 {power} 막고 떠난다. 공격자가 살아 있다면 피해를 {counter} 준다.");
        }else if(first&&pack.CanAssist){
            detail+="\n"+TF($"本回合可追击1次，造成{power}点伤害。",$"本回合可追擊1次，造成{power}點傷害。",$"Can follow up once for {power} this turn.",$"このターン1回、{power}ダメージで追撃可能。",$"이번 턴에 한 번 추격하여 피해 {power}.");
        }
        if(i==MoonPack.Echo){
            title=T("残影","殘影","Afterimage","残影","잔영")+" · "+shown;
            detail+="\n"+T("不占狼影槽位。下回合开始时消失。","不佔狼影槽位。下回合開始時消失。","Uses no slot. Fades at the start of your next turn.","枠を使わず、次のターン開始時に消える。","슬롯을 차지하지 않고 다음 턴 시작 시 사라진다.");
            return;
        }
        detail+="\n"+TF($"在场 {pack.Ready}/{pack.Count}",$"在場 {pack.Ready}/{pack.Count}",$"Present · {pack.Ready}/{pack.Count}",$"場にいる狼 {pack.Ready}/{pack.Count}",$"전장 {pack.Ready}/{pack.Count}");
    }
 }
}
