using System;
using System.Linq;
using System.Collections.Generic;
using LBoL.Base;
using LBoL.Core;
using LBoL.Core.Cards;
using LBoL.Core.Units;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Battle.Interactions;
using LBoL.Core.StatusEffects;
using LBoLEntitySideloader.Attributes;
namespace KagerouPrototype {
 public sealed class KgWolfGuardRuleDef:KgStatusTemplate {protected override string StatusArt=>"pack-icon";}
 [EntityLogic(typeof(KgWolfGuardRuleDef))] public sealed class KgWolfGuardRule:KgVisibleState {}
 public sealed class KgInscriptionDef:KgStatusTemplate {protected override string StatusArt=>"moon044-phase2";}
 [EntityLogic(typeof(KgInscriptionDef))] public sealed class KgInscription:KgVisibleState {}
 public sealed class KgDispatchChoiceDef:KgCardTemplate {
   protected override string Art=>"wolf-order";
   public override LBoL.ConfigData.CardConfig MakeConfig(){
    var c=Config(13804981);
    ConfigAccess.Set(c,"HideMesuem",true);ConfigAccess.Set(c,"Illustrator",KgArtCredits.Generated);
    ConfigAccess.Set(c,"Type",CardType.Skill);ConfigAccess.Set(c,"IsUpgradable",false);
    ConfigAccess.Set(c,"Cost",ManaGroup.Empty);ConfigAccess.Set(c,"TargetType",TargetType.Nobody);
    return c;
   }
 }
 [EntityLogic(typeof(KgDispatchChoiceDef))]
 public sealed class KgDispatchChoice:Card {
   internal int Index;
   public int Might{get;internal set;}
   public override string Name=>base.Name+" "+(Index+1);
 }
 public abstract partial class KgReworkCard {
    int Command=>Slot=="R09"?MoonPack.Mastery:Slot=="I03"?0:int.Parse(Slot.Substring(1));
    bool CanOrder{
      get{
       var pack=Player?.Pack;
       if(pack==null)return Battle==null;
       int id=Command;
       if(id==18||id==19||id==27||id==35)return pack.Available>0;
       if(id==34)return pack.CanExpand;
       if(id==26)return pack.Available>0||pack.Guard>=0;

       if(id==22&&pack.Knows(1))return false;
       return id==10||id==31||!pack.Knows(id);
      }
    }
    string OrderReason=>Command>=14&&Command<=16?
      Wolf055Text.Pick("当前月相无法刻入此印","當前月相無法刻入此印","Cannot inscribe this mark here","今の月相には刻めない","현재 월상에 새길 수 없습니다"):
      (Command==22||Command==34)&&Player?.Pack?.Knows(1)==true?
      Wolf055Text.Pick("孤狼时无法打出。","孤狼時無法打出。","Unplayable while Lone Wolf is active.","一匹狼の間は使用できない。","고독한 늑대 상태에서는 사용할 수 없다."):
      Command==34?Wolf055Text.Pick("无法再增加狼影上限","無法再增加狼影上限","Cannot raise the wolf limit","狼影の上限を増やせない","늑대 상한을 늘릴 수 없습니다"):
      Command==26||Command==27||Command==18||Command==19||Command==35?
      Wolf055Text.Pick("没有可派遣的狼影","沒有可派遣的狼影","No wolf available","派遣できる狼影がいない","출격 가능한 늑대가 없습니다"):
      Wolf055Text.Pick("能力已生效或冲突","能力已生效或衝突","Already active or incompatible","発動済み、または併用不可","이미 적용되었거나 함께 사용할 수 없습니다");
    internal static IEnumerable<BattleAction> ChooseWolf(Card source,KgImaizumiKagerou p,bool hand,Action<int> select){
        var pack=p.Pack;
        int chosen=pack.Next;
        if(pack.Knows(21)&&pack.Available>1&&hand){
            var choices=Enumerable.Range(0,pack.Count).Where(pack.CanSend).OrderBy(i=>i==pack.Next?0:1)
              .Select(i=>{var c=(KgDispatchChoice)Library.CreateCard("KgDispatchChoice");c.Index=i;c.Might=pack.Effective(i);return (Card)c;}).ToArray();
            var choose=new SelectCardInteraction(1,1,choices){Source=source};
            yield return new InteractionAction(choose);
            if(choose.SelectedCards.FirstOrDefault() is KgDispatchChoice wolf)chosen=wolf.Index;
        }
        select(chosen);
    }
    IEnumerable<BattleAction> HuntActions(UnitSelector selector){
        var p=Player;var pack=p?.Pack;
        int id=Command;
        if(CardType==CardType.Ability){
            if(pack==null||!CanOrder)yield break;
            var effect=typeof(Plugin).Assembly.GetType("KagerouPrototype.KgAbility"+Slot,true);
            var apply=new ApplyStatusEffectAction(effect,p,1);yield return apply;
            if(!apply.IsCanceled&&p.GetStatusEffect(effect)!=null&&!pack.Knows(id)){
                pack.Learn(id);p.UpdatePack();
                if(!p.IsAlive||Battle.BattleShouldEnd)yield break;
                if(id==22||id==38){
                    foreach(var action in p.CallWolves(id==22?2:1))yield return action;
                    if(!p.IsAlive||Battle.BattleShouldEnd)yield break;
                    if(id==38){pack.PrepareGuard();p.UpdatePack();}
                }
                switch(HuntOnPlay.For(id)){
                 case HuntOpening.Call:
                    foreach(var action in p.CallWolves(1))yield return action;
                    break;
                 case HuntOpening.Full:
                    foreach(var action in p.MoveMoon(target:4))yield return action;
                    break;
                 case HuntOpening.Flip:
                    foreach(var action in p.Moonflip())yield return action;
                    break;
                 case HuntOpening.Recall:
                    if(pack.Recall())p.UpdatePack();
                    break;
                 case HuntOpening.Send:
                    var foe=Battle.AllAliveEnemies.Where(e=>!e.IsInvalidTarget).OrderBy(e=>e.Hp).FirstOrDefault();
                    if(foe==null||pack.Available==0)yield break;
                    int wolf=pack.Next;
                    foreach(var a in ChooseWolf(this,p,p.HandOrder(this),i=>wolf=i))yield return a;
                    if(pack.CanSend(wolf))foreach(var a in p.Dispatch(foe,wolf))yield return a;
                    break;
                }
            }
            yield break;
        }

        if(id==34){
            if(pack?.Expand()==true){
                foreach(var a in p.CallWolves(1))yield return a;
                pack.BoostAll(2);p.UpdatePack();
            }
            yield break;
        }
        if(id==26||id==27){
            if(pack==null)yield break;
            if(id==26){
                if(!pack.PrepareGuard(3)&&pack.Guard>=0)pack.SwitchNext();
            }else{
                for(int j=0;j<2;j++)if(!pack.PrepareGuard(2))break;
            }
            p.UpdatePack();yield break;
        }
        var target=CardType==CardType.Attack||id==35?selector.GetEnemy(Battle):null;
        if(target!=null&&id!=35){
            foreach(var a in Shoot(selector,1))yield return a;
            if(id==0||id==17||Battle.BattleShouldEnd||(!target.IsAlive&&id!=20))yield break;
        }
        if(pack==null||pack.Available==0)yield break;
        if(id==20){
            int[] group=Enumerable.Range(0,pack.Count).Where(pack.CanSend).ToArray();
            // A dead focus cannot cancel the other wolves. The roster is fixed before the volley.
            foreach(int index in group){
                if(Battle.BattleShouldEnd||!p.IsAlive)yield break;
                if(!pack.CanSend(index))continue;
                if(!target.IsAlive)target=Battle.AllAliveEnemies.OrderBy(e=>e.Hp).FirstOrDefault();
                if(target==null)yield break;
                foreach(var a in p.Encircle(target,index))yield return a;
            }
            yield break;
        }
        int chosen=pack.Next;
        foreach(var step in ChooseWolf(this,p,p.HandOrder(this),i=>chosen=i))yield return step;
        if(id==18||id==19){
            if(!pack.CanSend(chosen)||!pack.Depart(chosen))yield break;
            p.UpdatePack();
            if(id==18)yield return new CastBlockShieldAction(p,Block);
            else yield return new ApplyStatusEffectAction<Graze>(p,1);
            yield break;
        }
        if(target==null||!target.IsAlive||!pack.CanSend(chosen))yield break;
        foreach(var a in p.Dispatch(target,chosen,biteBonus:id==35?pack.BiteFloorBonus(chosen):0,extraBites:id==35?N(1,2):0))yield return a;

    }
 }
}
