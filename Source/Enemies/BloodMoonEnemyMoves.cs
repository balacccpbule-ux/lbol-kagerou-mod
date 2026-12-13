using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using LBoL.Base;
using LBoL.Core.Randoms;
using LBoL.Core.Stations;
using LBoL.Core.Units;
using LBoL.EntityLib.EnemyUnits.Normal.Bats;
using LBoL.EntityLib.EnemyUnits.Normal.Drones;
using LBoL.EntityLib.EnemyUnits.Normal.Guihuos;
using LBoL.EntityLib.EnemyUnits.Normal.Maoyus;
using LBoL.EntityLib.EnemyUnits.Normal.Ravens;

namespace KagerouPrototype
{
    internal static class BloodMoonEnemyMoves
    {
        private static bool Applies(EnemyUnit enemy) => enemy.Config.Type == EnemyType.Normal &&
            enemy.GameRun.CurrentStation is EnemyStation && BloodMoonRules.Active(enemy.GameRun);

        // RngFix re-reads the unit's pool when sampling. Keep both the native Sample
        // call and the unit's RNG getter intact so either mod can load first.
        [HarmonyPatch]
        private static class WeightedMoves
        {
            private sealed class PoolAdapter
            {
                public readonly FieldInfo Field;
                public readonly Func<object,object> WeightedCopy;
                public PoolAdapter(Type unit)
                {
                    Field=AccessTools.Field(unit,"_pool");
                    var method=AccessTools.Method(typeof(WeightedMoves),nameof(Copy)).MakeGenericMethod(Field.FieldType.GetGenericArguments()[0]);
                    WeightedCopy=(Func<object,object>)method.CreateDelegate(typeof(Func<object,object>));
                }
            }
            private static readonly Dictionary<Type,PoolAdapter> Pools=new Dictionary<Type,PoolAdapter>
            {
                [typeof(BatOrigin)]=new PoolAdapter(typeof(BatOrigin)),
                [typeof(ScoutOrigin)]=new PoolAdapter(typeof(ScoutOrigin)),
                [typeof(PurifierOrigin)]=new PoolAdapter(typeof(PurifierOrigin))
            };
            static IEnumerable<MethodBase> TargetMethods()
            {
                foreach(var unit in Pools.Keys)yield return AccessTools.DeclaredMethod(unit,"UpdateMoveCounters");
            }
            private static object Copy<T>(object source)
            {
                var weighted=new RepeatableRandomPool<T>();
                foreach(var entry in (RepeatableRandomPool<T>)source)
                {
                    string move=entry.Elem.ToString();
                    bool attacks=move=="Shoot" || move=="DoubleShoot";
                    weighted.Add(entry.Elem,attacks?entry.Weight*1.25f:entry.Weight);
                }
                return weighted;
            }
            static void Prefix(EnemyUnit __instance,MethodBase __originalMethod,out object __state)
            {
                __state=null;
                if(!Applies(__instance))return;
                var pool=Pools[__originalMethod.DeclaringType];
                var original=pool.Field.GetValue(__instance);
                pool.Field.SetValue(__instance,pool.WeightedCopy(original));
                __state=original;
            }
            static void Finalizer(EnemyUnit __instance,MethodBase __originalMethod,object __state)
            {
                if(__state!=null)Pools[__originalMethod.DeclaringType].Field.SetValue(__instance,__state);
            }
        }

        [HarmonyPatch]
        private static class OpeningMoves
        {
            static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Raven),"NormalStart");
                yield return AccessTools.Method(typeof(MaoyuOrigin),"SetFirstTurn");
                yield return AccessTools.Method(typeof(Guihuo),"SetFirstTurn");
            }
            private static int Roll(RandomGen rng,int min,int max,EnemyUnit enemy)
            {
                if(!Applies(enemy) || min!=0)return rng.NextInt(min,max);
                if(enemy is Raven && max==1)return rng.NextInt(1,9)<=5 ? 0 : 1;
                if((enemy is MaoyuOrigin || enemy is Guihuo) && max==2)
                {
                    int pick=rng.NextInt(1,14);
                    return pick<=4 ? 0 : pick<=9 ? 1 : 2;
                }
                return rng.NextInt(min,max);
            }
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var nextInt=AccessTools.Method(typeof(RandomGen),nameof(RandomGen.NextInt));
                var roll=AccessTools.Method(typeof(OpeningMoves),nameof(Roll));
                foreach(var instruction in instructions)
                {
                    if(!instruction.Calls(nextInt)){yield return instruction;continue;}
                    yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
                    yield return new CodeInstruction(OpCodes.Call,roll);
                }
            }
        }
    }
}
