using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace Cjayride.TalentPace
{
    internal static class VanillaBossCap
    {
        private static readonly string[] DefeatKeys =
        {
            "defeated_eikthyr",
            "defeated_gdking",
            "defeated_bonemass",
            "defeated_dragon",
            "defeated_goblinking",
            "defeated_queen",
            "defeated_fader"
        };

        private static MethodInfo _getDefeatedCount;
        private static bool _budgetRulesApplied;

        internal static ConfigEntry<int> TalentPointsPerLevel;

        internal static void Bind(ConfigFile config)
        {
            Plugin.EnableVanillaBossCapBonus = config.Bind(
                "Caps",
                "Enable vanilla boss cap bonus",
                true,
                "When boss-tier caps are off, each personal vanilla boss kill adds this many spendable talent points and raises Points Allowed by the same amount (replaces Talent Tree +5 per boss).");
            Plugin.VanillaCapPerBoss = config.Bind(
                "Caps",
                "Cap bonus per vanilla boss",
                3,
                new ConfigDescription(
                    "Spendable points and cap bonus per defeated vanilla boss (Eikthyr through Fader) when boss-tier caps are off.",
                    new AcceptableValueRange<int>(0, 50)));
            Plugin.ZeroTalentTreeBossEarnedPoints = config.Bind(
                "Caps",
                "Zero Talent Tree boss earned points",
                true,
                "Talent Tree normally adds +5 earned points per boss. When true, that is disabled on load (bosses only widen cap via this mod).");
            TalentPointsPerLevel = config.Bind(
                "Caps",
                "Talent points per level",
                1,
                new ConfigDescription(
                    "Sets Talent Tree PointsPerLevel on load (1 point per SkillsReworked Level). Retroactive — lowers inflated earned totals from a higher built-in default.",
                    new AcceptableValueRange<int>(0, 10)));
        }

        internal static void ApplyOnLoad()
        {
            if (!TT.Available || _budgetRulesApplied)
            {
                return;
            }

            Type budget = TT.Type("Core.TalentPointBudgetService");
            if (budget == null)
            {
                return;
            }

            if (Plugin.ZeroTalentTreeBossEarnedPoints.Value)
            {
                FieldInfo perBoss = AccessTools.Field(budget, "PointsPerBoss");
                if (perBoss != null)
                {
                    perBoss.SetValue(null, 0);
                    Plugin.Log("Talent Pace: Talent Tree PointsPerBoss set to 0 (bosses raise cap only).");
                }
            }

            if (TalentPointsPerLevel != null)
            {
                FieldInfo perLevel = AccessTools.Field(budget, "PointsPerLevel");
                if (perLevel != null)
                {
                    int target = Math.Max(0, TalentPointsPerLevel.Value);
                    perLevel.SetValue(null, target);
                    Plugin.Log("Talent Pace: Talent Tree PointsPerLevel set to " + target + ".");
                }
            }

            _budgetRulesApplied = true;
        }

        internal static int CapBonus(Player player)
        {
            if (player == null
                || !Plugin.EnableTalentPointCap.Value
                || Plugin.EnableBossTierCaps.Value
                || !Plugin.EnableVanillaBossCapBonus.Value)
            {
                return 0;
            }

            int per = Math.Max(0, Plugin.VanillaCapPerBoss.Value);
            if (per == 0)
            {
                return 0;
            }

            return DefeatedCount(player) * per;
        }

        internal static int DefeatedCount(Player player)
        {
            if (player == null)
            {
                return 0;
            }

            if (EnsureDefeatedApi())
            {
                try
                {
                    object result = _getDefeatedCount.Invoke(null, new object[] { player });
                    if (result is int count)
                    {
                        return Math.Max(0, count);
                    }
                }
                catch (Exception)
                {
                }
            }

            int fallback = 0;
            for (int i = 0; i < DefeatKeys.Length; i++)
            {
                if (player.HaveUniqueKey(DefeatKeys[i]))
                {
                    fallback++;
                }
            }

            return fallback;
        }

        private static bool EnsureDefeatedApi()
        {
            if (_getDefeatedCount != null)
            {
                return true;
            }

            Type api = SR.Type("SkillsReworked.PublicApi.SkillsReworkedApi");
            _getDefeatedCount = api == null ? null : SR.Method(api, "GetDefeatedBossCount", typeof(Player));
            return _getDefeatedCount != null;
        }
    }
}