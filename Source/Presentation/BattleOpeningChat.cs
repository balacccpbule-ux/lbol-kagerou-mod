using System.Collections.Generic;
using System.Linq;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Units;

namespace KagerouPrototype {
 public sealed partial class KgImaizumiKagerou {
  bool openingChatPlayed,humanFearChatPlayed;
  static readonly HashSet<string> HumanOpponents=new HashSet<string>{"Reimu","Marisa","Sakuya","Sanae","Sumireko","Mokou"};
  void InitializeOpeningChat(BattleController battle){
   openingChatPlayed=false;humanFearChatPlayed=false;
   InitializeSeijaPreparation(battle);
   ReactBattleEvent(battle.BattleStarted,OpeningChat);
   HandleBattleEvent(DamageReceived,HumanFearChat,GameEventPriority.Highest);
  }
  void HumanFearChat(DamageEventArgs args){
   if(humanFearChatPlayed||args.IsCanceled||!IsAlive||args.Target!=this||args.DamageInfo.Damage<=0||!(args.Source is EnemyUnit enemy)||!HumanOpponents.Contains(enemy.Id)||(long)Hp*5>MaxHp)return;
   // Capture post-hit life now, before reactions such as wolf healing resolve.
   humanFearChatPlayed=true;
   React(new[]{PerformAction.Chat(this,KgLocale.Text("好恐怖～\n人类好恐怖～","So scary...\nHumans are so scary..."),3f)});
  }
  IEnumerable<BattleAction> OpeningChat(GameEventArgs args){
   if(openingChatPlayed)yield break;
   openingChatPlayed=true;
   var enemies=Battle.AllAliveEnemies.ToArray();
   bool originalTrio=enemies.Length==3&&enemies.All(e=>e.Id=="Maoyu");
   bool fiveKedama=enemies.Length==5&&enemies.All(e=>e is LBoL.EntityLib.EnemyUnits.Normal.Maoyus.MaoyuOrigin);
   if(!originalTrio&&!fiveKedama)yield break;
   yield return PerformAction.Chat(this,KgLocale.Text("毛茸茸什么的......很麻烦。","Being fluffy... is such a hassle."),3f);
  }
 }
}
