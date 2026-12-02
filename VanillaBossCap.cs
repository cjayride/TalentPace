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
            "defeated_fader",
            "defeated_frozenking_p3",
        };

        private static MethodInfo _getDefeatedCount;
        private static MethodInfo _getLevel;
        private static bool _budgetRulesApplied;

        internal static ConfigEntry<int> TalentPointsPerLevel;
        internal static ConfigEntry<int> MilestoneEvery;
        internal static ConfigEntry<int> MilestonePoints;
        internal static ConfigEntry<int> TenthEvery;
        internal static ConfigEntry<int> TenthPoints;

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
                8,
                new ConfigDescription(
                    "Spendable points and cap bonus per defeated vanilla boss (Eikthyr through Fader and Frozen King) when boss-tier caps are off.",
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
            MilestoneEvery = config.Bind(
                "Caps",
                "Extra talent points every N levels",
                5,
                new ConfigDescription(
                    "Every this many levels (5, 15, 25…) grant Extra talent points on milestone. Levels that also hit the 10-level interval use only that bonus, not both. 0 = off.",
                    new AcceptableValueRange<int>(0, 100)));
            MilestonePoints = config.Bind(
                "Caps",
                "Extra talent points on milestone",
                1,
                new ConfigDescription(
                    "Added on top of Talent points per level at each N-level milestone. With defaults, level 5 grants 3 (1+2). Retroactive.",
                    new AcceptableValueRange<int>(0, 40)));
            TenthEvery = config.Bind(
                "Caps",
                "Extra talent points every 10 levels",
                0,
                new ConfigDescription(
                    "Every this many levels (10, 20, 30…) grant Extra talent points on 10-level milestone instead of the 5-level bonus. 0 = off.",
                    new AcceptableValueRange<int>(0, 100)));
            TenthPoints = config.Bind(
                "Caps",
                "Extra talent points on 10-level milestone",
                4,
                new ConfigDescription(
                    "Added on top of Talent points per level at each 10-level milestone (replaces the 5-level extra on that level). With defaults, level 10 grants 5 (1+4). Retroactive.",
                    new AcceptableValueRange<int>(0, 40)));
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

        internal static int PlayerLevel(Player player)
        {
            if (player == null)
            {
                return 0;
            }

            if (_getLevel == null)
            {
                Type budget = TT.Type("Core.TalentPointBudgetService");
                _getLevel = budget == null
                    ? null
                    : AccessTools.DeclaredMethod(budget, "GetLevel", new[] { typeof(Player) });
            }

            if (_getLevel == null)
            {
                return 0;
            }

            try
            {
                object result = _getLevel.Invoke(null, new object[] { player });
                return result is int level ? Math.Max(0, level) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>
        /// Extra points across 1..level: +MilestonePoints on every MilestoneEvery level,
        /// except multiples of TenthEvery get TenthPoints instead (not stacked).
        /// </summary>
        internal static int MilestoneBonus(int level)
        {
            if (level <= 0)
            {
                return 0;
            }

            int fiveEvery = MilestoneEvery != null ? Math.Max(0, MilestoneEvery.Value) : 0;
            int tenEvery = TenthEvery != null ? Math.Max(0, TenthEvery.Value) : 0;
            int fivePts = MilestonePoints != null ? Math.Max(0, MilestonePoints.Value) : 0;
            int tenPts = TenthPoints != null ? Math.Max(0, TenthPoints.Value) : 0;
            if (fivePts == 0 && tenPts == 0)
            {
                return 0;
            }

            int extra = 0;
            for (int i = 1; i <= level; i++)
            {
                bool tenHit = tenEvery > 0 && i % tenEvery == 0;
                bool fiveHit = fiveEvery > 0 && i % fiveEvery == 0;
                if (tenHit)
                {
                    extra += tenPts;
                }
                else if (fiveHit)
                {
                    extra += fivePts;
                }
            }

            return extra;
        }

        internal static int DefeatedCount(Player player)
        {
            if (player == null)
            {
                return 0;
            }

            int local = 0;
            for (int i = 0; i < DefeatKeys.Length; i++)
            {
                if (player.HaveUniqueKey(DefeatKeys[i]))
                {
                    local++;
                }
            }

            if (EnsureDefeatedApi())
            {
                try
                {
                    object result = _getDefeatedCount.Invoke(null, new object[] { player });
                    if (result is int count)
                    {
                        return Math.Max(local, Math.Max(0, count));
                    }
                }
                catch (Exception)
                {
                }
            }

            return local;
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