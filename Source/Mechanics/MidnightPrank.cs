using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using LBoL.Core;
using LBoL.Core.Battle;
using LBoL.Core.Battle.BattleActions;
using LBoL.Core.Cards;
using LBoL.EntityLib.EnemyUnits.Character;
using LBoL.Presentation;
using LBoL.Presentation.UI.Panels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KagerouPrototype {
 public sealed class KgMidnightPrankSave {
  public bool Triggered { get; set; }
  public bool U52Upgraded { get; set; }
  public bool U28Upgraded { get; set; }
  public bool T11Eaten { get; set; }
  public bool T12Eaten { get; set; }
  public int BonusMaxPowerLevel { get; set; }
  public bool ExhibitGranted { get; set; }
  public bool DarkFormActive { get; set; }
  public bool SeijaResolved { get; set; }
 }

 public static class MidnightPrank {
  public const string DarkModelId = "KgDarkModel";
  public const string SpecialScoreText = "666666666666666666";
  private static readonly ConditionalWeakTable<GameRunController, KgMidnightPrankSave> states =
   new ConditionalWeakTable<GameRunController, KgMidnightPrankSave>();

  internal static bool? TestRollOverride;
  internal static bool? TestResultOverride;

  public static KgMidnightPrankSave State(GameRunController run) =>
   run == null ? new KgMidnightPrankSave() : states.GetOrCreateValue(run);

  public static string HumanModelId(KgImaizumiKagerou player) =>
   player?.GameRun != null && State(player.GameRun).DarkFormActive ? DarkModelId : Plugin.CharacterId;

  public static KgMidnightPrankSave Save(GameRunController run) {
   var s = State(run);
   return new KgMidnightPrankSave {
    Triggered = s.Triggered,
    U52Upgraded = s.U52Upgraded,
    U28Upgraded = s.U28Upgraded,
    T11Eaten = s.T11Eaten,
    T12Eaten = s.T12Eaten,
    BonusMaxPowerLevel = s.BonusMaxPowerLevel,
    ExhibitGranted = s.ExhibitGranted,
    DarkFormActive = s.DarkFormActive,
    SeijaResolved = s.SeijaResolved
   };
  }

  public static void Restore(GameRunController run, KgMidnightPrankSave saved) {
   if (run == null) return;
   var target = State(run);
   if (saved == null) {
    target.Triggered = target.U52Upgraded = target.U28Upgraded = target.T11Eaten = target.T12Eaten =
     target.ExhibitGranted = target.DarkFormActive = target.SeijaResolved = false;
    target.BonusMaxPowerLevel = 0;
    return;
   }
   target.Triggered = saved.Triggered;
   target.U52Upgraded = saved.U52Upgraded;
   target.U28Upgraded = saved.U28Upgraded;
   target.T11Eaten = saved.T11Eaten;
   target.T12Eaten = saved.T12Eaten;
   target.BonusMaxPowerLevel = Math.Max(0, saved.BonusMaxPowerLevel);
   target.ExhibitGranted = saved.ExhibitGranted;
   target.DarkFormActive = saved.DarkFormActive;
   target.SeijaResolved = saved.SeijaResolved;
   if (run.Player is KgImaizumiKagerou p && p.Us != null) {
    p.Us.MaxPowerLevel = p.Us.Config.MaxPowerLevel + target.BonusMaxPowerLevel;
   }
  }

  public static IEnumerable<BattleAction> Eat(Card food) {
   if (!(food?.Battle?.Player is KgImaizumiKagerou player) || player.GameRun == null) yield break;
   var run = player.GameRun;
   var state = State(run);
   if (food.Id == "KgT11") {
    state.T11Eaten = true;
    run.GainMaxHp(50, triggerVisual: true);
   }
   else if (food.Id == "KgT12") {
    state.T12Eaten = true;
    state.BonusMaxPowerLevel += 2;
    if (player.Us != null) player.Us.MaxPowerLevel = player.Us.Config.MaxPowerLevel + state.BonusMaxPowerLevel;
   }
   else {
    yield break;
   }

   if (!state.ExhibitGranted && !player.HasExhibit<KgEndlessDarkness>()) {
    state.ExhibitGranted = true;
    run.GainExhibitInstantly(Library.CreateExhibit<KgEndlessDarkness>(), triggerVisual: true);
   }
  }
 }

 public sealed partial class KgImaizumiKagerou {
  private void InitializeMidnightPrank(BattleController battle) {
   ReactBattleEvent(battle.BattleStarted, EnsureDarkBattleModel, GameEventPriority.Highest);
   ReactBattleEvent(TurnStarted, CheckMidnightPrankTrigger, GameEventPriority.Lowest);
   ReactBattleEvent(battle.EnemyDied, ResolvePrankOnSeijaDefeat, GameEventPriority.Lowest);
  }

  private IEnumerable<BattleAction> EnsureDarkBattleModel(GameEventArgs args) {
   if (args.IsCanceled || !IsAlive || Battle.BattleShouldEnd) yield break;
   if (MidnightPrank.State(GameRun).DarkFormActive && !Rules.IsWolf) {
    yield return PerformAction.TransformModel(this, MidnightPrank.DarkModelId);
   }
  }

  private IEnumerable<BattleAction> CheckMidnightPrankTrigger(UnitEventArgs args) {
   if (args.IsCanceled || !IsAlive || Battle.BattleShouldEnd) yield break;
   var state = MidnightPrank.State(GameRun);
   if (state.Triggered) yield break;

   var u52 = Battle.HandZone.FirstOrDefault(c => c.Id == "KgU52" && c.Summoned);
   var u28 = Battle.HandZone.FirstOrDefault(c => c.Id == "KgU28" && c.Summoned);
   if (u52 == null || u28 == null) yield break;

   bool hit = MidnightPrank.TestRollOverride ?? (GameRun.BattleRng.NextInt(0, 99) == 0);
   if (!hit) yield break;

   state.Triggered = true;
   state.DarkFormActive = true;
   state.U52Upgraded = u52.IsUpgraded;
   state.U28Upgraded = u28.IsUpgraded;

   if (u28.Zone == CardZone.Hand) yield return new ExileCardAction(u28);
   yield return PerformAction.Chat(this, Wolf055Text.Pick("你干了什么！？", "你幹了什麼！？", "What did you do!?", "何をしたの！？", "무슨 짓을 한 거야!?"), 2.5f);
   yield return PerformAction.TransformModel(this, MidnightPrank.DarkModelId);
   yield return PerformAction.Sfx("Wolf");
   if (u52.Zone == CardZone.Hand) yield return new ExileCardAction(u52);
   yield return PerformAction.Chat(this, Wolf055Text.Pick("我要，我要和你们永远在一起.......", "我要，我要和你們永遠在一起.......", "I want to, I want to stay with you forever...", "ずっと、ずっと一緒にいたいの……。", "나, 나 너희와 영원히 함께 있을 거야......."), 3f);
   yield return PerformAction.Chat(this, Wolf055Text.Pick("嘻嘻，我一定要找到你们。", "嘻嘻，我一定要找到你們。", "Hehe, I'll definitely find you.", "ふふっ、絶対に見つけてあげる。", "히히, 꼭 찾아내고 말 거야."), 2.5f);

   var foods = new[] { Library.CreateCard("KgT11"), Library.CreateCard("KgT12") };
   var addFoods = new AddCardsToHandAction(foods);
   yield return addFoods;
   if (!addFoods.IsCanceled) {
    var overflow = foods.Where(c => c.Zone == CardZone.None).ToArray();
    if (overflow.Length > 0) yield return new AddCardsToDiscardAction(overflow);
   }
  }

  private IEnumerable<BattleAction> ResolvePrankOnSeijaDefeat(DieEventArgs args) {
   if (args.IsCanceled || !IsAlive || !(args.Unit is Seija) || args.DieCause == DieCause.ServantDie) yield break;
   var state = MidnightPrank.State(GameRun);
   if (!state.Triggered || state.SeijaResolved) yield break;

   state.SeijaResolved = true;
   state.DarkFormActive = false;

   var u52 = Library.CreateCard("KgU52");
   if (state.U52Upgraded) u52.Upgrade();
   var u28 = Library.CreateCard("KgU28");
   if (state.U28Upgraded) u28.Upgrade();
   var companions = new[] { u52, u28 };
   var add = new AddCardsToHandAction(companions);
   yield return add;
   if (!add.IsCanceled) {
    var overflow = companions.Where(c => c.Zone == CardZone.None).ToArray();
    if (overflow.Length > 0) yield return new AddCardsToDiscardAction(overflow);
   }

   if (!Rules.IsWolf) yield return PerformAction.TransformModel(this, Plugin.CharacterId);
   yield return PerformAction.Chat(this, Wolf055Text.Pick("你们回来了......", "你們回來了......", "You're back...", "戻ってきたのね……。", "돌아왔구나......"), 2.5f);
   yield return PerformAction.Chat(this, Wolf055Text.Pick("真是的，吓唬咱很好玩吗……别再拿这种恶作剧捉弄咱啦！", "真是的，嚇唬咱很好玩嗎……別再拿這種惡作劇捉弄咱啦！", "Honestly, was scaring me that fun...? Don't pull a prank like that on me again!", "もう、驚かせて楽しかったの……？こんなイタズラ、もうやめてよね！", "정말이지, 놀래키니까 재밌었니……? 다시는 이런 장난 치지 마!"), 3f);
  }
 }

 internal sealed class KgDarkResultLock : MonoBehaviour {
  public TextMeshProUGUI ScoreText;
  public Image Portrait;
  public Image Shadow;
  public Sprite DarkSprite;
  public bool Active;

  private void LateUpdate() {
   if (!Active) return;
   if (ScoreText != null && ScoreText.text != MidnightPrank.SpecialScoreText) {
    ScoreText.text = MidnightPrank.SpecialScoreText;
   }
   if (DarkSprite != null) {
    if (Portrait != null && Portrait.sprite != DarkSprite) Portrait.sprite = DarkSprite;
    if (Shadow != null && Shadow.sprite != DarkSprite) Shadow.sprite = DarkSprite;
   }
  }
 }

 [HarmonyPatch]
 internal static class MidnightPrankPatches {
  [HarmonyPrefix, HarmonyPatch(typeof(AudioManager), "InternalPlayUi")]
  private static void ClampUltCanUseUi(ref string key) {
   if (key != null && key.StartsWith("UltCanUse", StringComparison.Ordinal) && key.Length > 9 &&
       int.TryParse(key.Substring(9), out int level) && level > 3) {
    key = "UltCanUse3";
   }
  }

  [HarmonyPostfix, HarmonyPatch(typeof(GameResultPanel), "OnShowing")]
  private static void OnShowingResult(
   GameResultPanel __instance,
   GameResultData payload,
   TextMeshProUGUI ___totalScoreText,
   Image ___portrait,
   Image ___shadow) {
   bool special = payload != null && payload.PlayerId == Plugin.CharacterId &&
    (MidnightPrank.TestResultOverride ?? (Singleton<GameMaster>.Instance?.CurrentGameRun is GameRunController run && MidnightPrank.State(run).SeijaResolved));
   var locker = __instance.GetComponent<KgDarkResultLock>() ?? __instance.gameObject.AddComponent<KgDarkResultLock>();
   if (!special) {
    locker.Active = false;
    return;
   }
   var dark = ArtAssets.DarkResultPortrait();
   ___portrait.sprite = dark;
   ___shadow.sprite = dark;
   ___totalScoreText.text = MidnightPrank.SpecialScoreText;
   locker.ScoreText = ___totalScoreText;
   locker.Portrait = ___portrait;
   locker.Shadow = ___shadow;
   locker.DarkSprite = dark;
   locker.Active = true;
  }

  [HarmonyPostfix, HarmonyPatch(typeof(GameResultPanel), "OnHiding")]
  private static void OnHidingResult(GameResultPanel __instance) {
   var locker = __instance.GetComponent<KgDarkResultLock>();
   if (locker != null) locker.Active = false;
  }
 }
}
