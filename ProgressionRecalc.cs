using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using BepInEx.Configuration;
using UnityEngine;

namespace Cjayride.TalentPace
{
    /// <summary>
    /// One-time per-character fixes after cap/budget rule changes: migrate EVA Jotunn keys,
    /// clear stale Talent Tree bonus points, trim over-cap talents, refund over-budget Active Skills.
    /// </summary>
    internal static class ProgressionRecalc
    {
        internal const string MigrationKey = "talentpace_budget_mig_2";
        private const string LegacyJotunnPointsKey = "talentpace_eva_points_deep";
        internal const string JotunnCapKey = "talentpace_eva_cap_deep";

        internal static ConfigEntry<bool> EnableMigration;
        internal static ConfigEntry<bool> AutoRecalcOnSpawn;

        private static PropertyInfo _bonusPointsProp;
        private static MethodInfo _commitAndSave;
        internal static void Bind(ConfigFile config)
        {
            EnableMigration = config.Bind(
                "Progression migration",
                "Run budget migration",
                true,
                "One-time per character after cap rule changes: Jotunn shard cap key, clear stale bonus talent points, trim talents over cap.");
            AutoRecalcOnSpawn = config.Bind(
                "Progression migration",
                "Recalc on spawn",
                true,
                "On login/spawn, refund Active Skills if over budget and trim talent nodes if over cap (uses existing auto-trim).");
        }

        internal static void Apply(Harmony harmony, Plugin plugin)
        {
            if (!EnableMigration.Value && !AutoRecalcOnSpawn.Value)
            {
                return;
            }

            MethodInfo spawned = AccessTools.DeclaredMethod(typeof(Player), "OnSpawned", new[] { typeof(bool) });
            if (spawned == null)
            {
                return;
            }

            harmony.Patch(spawned, postfix: new HarmonyMethod(typeof(ProgressionRecalc), nameof(AfterSpawned)));
            plugin.StartCoroutine(RetryReflection());
        }

        static IEnumerator RetryReflection()
        {
            for (int i = 0; i < 30; i++)
            {
                if (EnsureTalentReflection())
                {
                    yield break;
                }

                yield return new WaitForSeconds(1f);
            }
        }

        static void AfterSpawned(Player __instance, bool spawnValkyrie)
        {
            if (__instance == null)
            {
                return;
            }

            if (ZNet.instance == null || !ZNet.instance.IsServer())
            {
                return;
            }

            if (AutoRecalcOnSpawn.Value)
            {
                TryClearBonusPoints(__instance);
                ActiveSkillRespec.TryRefund(__instance);
                TryTrimTalents(__instance);
                Pace.InvalidateHintCache(__instance);
            }

            if (EnableMigration.Value && !__instance.HaveUniqueKey(MigrationKey))
            {
                if (RunMigration(__instance))
                {
                    __instance.AddUniqueKey(MigrationKey);
                }
            }
        }

        static bool RunMigration(Player player)
        {
            if (player.HaveUniqueKey(LegacyJotunnPointsKey) && !player.HaveUniqueKey(JotunnCapKey))
            {
                player.AddUniqueKey(JotunnCapKey);
            }

            if (!TryClearBonusPoints(player))
            {
                return false;
            }

            Pace.MarkDirty(player);
            TryTrimTalents(player);
            ActiveSkillRespec.TryRefund(player);
            player.Message(
                MessageHud.MessageType.TopLeft,
                "Talent budget updated: boss kills now raise your cap (not bonus earned points).",
                0,
                null);
            Plugin.Log("Talent Pace: budget migration v2 for " + player.GetPlayerName());
            return true;
        }

        static bool EnsureTalentReflection()
        {
            if (_commitAndSave != null)
            {
                return true;
            }

            Type state = TT.Type("Core.TalentState");
            Type runtimeService = TT.Type("Core.TalentRuntimeService");
            _bonusPointsProp = state == null ? null : AccessTools.Property(state, "BonusPoints");
            _commitAndSave = runtimeService == null
                ? null
                : AccessTools.Method(runtimeService, "CommitAndSave", new[] { TT.Type("Core.TalentRuntime") });
            return _bonusPointsProp != null && _commitAndSave != null;
        }

        static bool TryClearBonusPoints(Player player)
        {
            if (player == null || !EnsureTalentReflection())
            {
                return false;
            }

            object runtime = Pace.GetRuntimeForMigration(player);
            if (runtime == null)
            {
                return false;
            }

            PropertyInfo stateProp = AccessTools.Property(runtime.GetType(), "State");
            object state = stateProp?.GetValue(runtime, null);
            if (state == null)
            {
                return false;
            }

            if (_bonusPointsProp.GetValue(state, null) is int bonus && bonus != 0)
            {
                _bonusPointsProp.SetValue(state, 0, null);
                _commitAndSave.Invoke(null, new[] { runtime });
                Plugin.Log("Talent Pace: cleared " + bonus + " stale bonus talent points for " + player.GetPlayerName() + ".");
            }

            return true;
        }

        static void TryTrimTalents(Player player)
        {
            if (player == null || !Plugin.EnableAutoTrim.Value)
            {
                return;
            }

            object runtime = Pace.GetRuntimeForMigration(player);
            if (runtime == null)
            {
                return;
            }

            Pace.TrimCache(runtime);
        }
    }
}