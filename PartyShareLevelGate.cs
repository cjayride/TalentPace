using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;
using BepInEx.Configuration;
using UnityEngine;

namespace Cjayride.TalentPace
{
    // Limits SkillsReworked party / group kill XP share when the recipient's Level
    // skill is too far from the killer's, so low-level players cannot tag-along
    // farm endgame mobs for free levels.
    internal static class PartyShareLevelGate
    {
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<int> MaxLevelGap;
        internal static ConfigEntry<bool> DiminishOverGap;
        internal static ConfigEntry<float> OverGapFloorFraction;

        private static bool s_patched;
        private static MethodInfo s_getPlayerLevel;
        private static MethodInfo s_getLevelBasedXpFactor;

        private static readonly (Heightmap.Biome biome, int optimalLevel)[] ZoneOptimals =
        {
            (Heightmap.Biome.Meadows, 15),
            (Heightmap.Biome.BlackForest, 25),
            (Heightmap.Biome.Swamp, 35),
            (Heightmap.Biome.Mountain, 45),
            (Heightmap.Biome.Plains, 55),
            (Heightmap.Biome.Mistlands, 65),
            (Heightmap.Biome.AshLands, 75),
            (Heightmap.Biome.DeepNorth, 85),
        };

        internal static void Bind(BepInEx.Configuration.ConfigFile config)
        {
            Enabled = config.Bind(
                "Party share XP",
                "Limit party share by level gap",
                true,
                "When SkillsReworked is installed, party or group kill XP share is adjusted when the recipient's Level is far from the killer's.");
            MaxLevelGap = config.Bind(
                "Party share XP",
                "Max level gap for party share",
                15,
                new ConfigDescription(
                    "Within this gap (± levels), shared kill XP is unchanged. Beyond it, share is heavily reduced (or blocked if diminish is off).",
                    new AcceptableValueRange<int>(0, 50)));
            DiminishOverGap = config.Bind(
                "Party share XP",
                "Diminish over-gap party share",
                true,
                "When true, recipients still get some shared XP beyond the gap, scaled down like farming in their own level band instead of zero.");
            OverGapFloorFraction = config.Bind(
                "Party share XP",
                "Over gap minimum share fraction",
                0.05f,
                new ConfigDescription(
                    "Smallest fraction of the killer's share XP still awarded after over-gap scaling (0.05 = 5%).",
                    new AcceptableValueRange<float>(0.01f, 0.5f)));
        }

        internal static void Apply(Harmony harmony, Plugin plugin)
        {
            if (!Enabled.Value)
            {
                return;
            }

            if (PatchNow(harmony))
            {
                return;
            }

            plugin.StartCoroutine(RetryPatch(harmony));
        }

        private static IEnumerator RetryPatch(Harmony harmony)
        {
            for (int i = 0; i < 60 && !s_patched; i++)
            {
                yield return new WaitForSeconds(1f);
                PatchNow(harmony);
            }

            if (!s_patched)
            {
                Plugin.Log("Talent Pace: SkillsReworked party share was not found, so party level gating is off.");
            }
        }

        private static bool PatchNow(Harmony harmony)
        {
            if (s_patched)
            {
                return true;
            }

            Type party = SR.Type("SkillsReworked.Integration.Party.PartyXpIntegration");
            MethodInfo method = party == null ? null : AccessTools.Method(party, "TryAwardPartyShare");
            if (method == null)
            {
                return false;
            }

            Type progression = SR.Type("SkillsReworked.Systems.Progression.LevelXpCalculator");
            s_getPlayerLevel = progression == null ? null : AccessTools.Method(progression, "GetPlayerLevel");
            s_getLevelBasedXpFactor = progression == null
                ? null
                : AccessTools.Method(progression, "GetLevelBasedXpFactor", new[] { typeof(Player), typeof(Heightmap.Biome) });
            if (s_getPlayerLevel == null)
            {
                progression = SR.Type("SkillsReworked.Systems.Progression.LevelSkillService");
                s_getPlayerLevel = progression == null ? null : AccessTools.Method(progression, "GetLevel");
            }

            if (s_getPlayerLevel == null || s_getLevelBasedXpFactor == null)
            {
                return false;
            }

            MethodInfo prefix = AccessTools.Method(typeof(PartyShareLevelGatePatch), "Prefix");
            harmony.Patch(method, new HarmonyMethod(prefix));
            s_patched = true;
            string mode = DiminishOverGap.Value ? "diminish beyond ±" + MaxLevelGap.Value : "block beyond ±" + MaxLevelGap.Value;
            Plugin.Log("Talent Pace: party share XP — full share within ±" + MaxLevelGap.Value + "; " + mode + " Level.");
            return true;
        }

        internal static int PlayerLevel(Player player)
        {
            if (player == null || s_getPlayerLevel == null)
            {
                return 0;
            }

            object result = s_getPlayerLevel.Invoke(null, new object[] { player });
            return result is int level ? level : 0;
        }

        internal static float XpFactor(Player player, Heightmap.Biome biome)
        {
            if (player == null || s_getLevelBasedXpFactor == null)
            {
                return 1f;
            }

            object result = s_getLevelBasedXpFactor.Invoke(null, new object[] { player, biome });
            return result is float factor ? factor : 1f;
        }

        internal static Heightmap.Biome HomeBiomeForLevel(int level)
        {
            Heightmap.Biome best = Heightmap.Biome.Meadows;
            int bestDiff = int.MaxValue;
            for (int i = 0; i < ZoneOptimals.Length; i++)
            {
                int diff = Mathf.Abs(level - ZoneOptimals[i].optimalLevel);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = ZoneOptimals[i].biome;
                }
            }

            return best;
        }

        internal static int OptimalLevel(Heightmap.Biome biome)
        {
            for (int i = 0; i < ZoneOptimals.Length; i++)
            {
                if (ZoneOptimals[i].biome == biome)
                {
                    return ZoneOptimals[i].optimalLevel;
                }
            }

            return ZoneOptimals[0].optimalLevel;
        }

        internal static float OverGapScale(Player recipient, Player killer, Heightmap.Biome killBiome, int gap, int maxGap)
        {
            if (gap <= maxGap)
            {
                return 1f;
            }

            if (!DiminishOverGap.Value)
            {
                return -1f;
            }

            float floor = Mathf.Clamp(OverGapFloorFraction.Value, 0.01f, 0.5f);
            int recipientLevel = PlayerLevel(recipient);
            Heightmap.Biome homeBiome = HomeBiomeForLevel(recipientLevel);
            int homeOpt = OptimalLevel(homeBiome);
            int killOpt = Mathf.Max(1, OptimalLevel(killBiome));
            float tierRatio = Mathf.Clamp((float)homeOpt / killOpt, floor, 1f);
            float recipientHome = XpFactor(recipient, homeBiome);
            float recipientHere = XpFactor(recipient, killBiome);
            float killerHere = Mathf.Max(0.01f, XpFactor(killer, killBiome));
            float gapSteps = (gap - maxGap) / 5f;
            float gapPenalty = Mathf.Pow(floor, gapSteps);
            float scale = tierRatio * tierRatio * recipientHome * recipientHere / killerHere * gapPenalty;
            return Mathf.Clamp(scale, floor, 1f);
        }

        internal static Player FindPlayerByPeerId(long peerId)
        {
            foreach (Player player in Player.GetAllPlayers())
            {
                if (player == null || player.m_nview == null)
                {
                    continue;
                }

                ZNetView nview = player.m_nview;
                if (nview == null)
                {
                    continue;
                }

                ZDO zdo = nview.GetZDO();
                if (zdo != null && zdo.GetOwner() == peerId)
                {
                    return player;
                }
            }

            return null;
        }
    }

    internal static class PartyShareLevelGatePatch
    {
        private static void Prefix(Player localPlayer, long killerPeerId, Heightmap.Biome biome, ref float xp)
        {
            if (!PartyShareLevelGate.Enabled.Value || xp <= 0f)
            {
                return;
            }

            if (localPlayer == null)
            {
                return;
            }

            Player killer = PartyShareLevelGate.FindPlayerByPeerId(killerPeerId);
            if (killer == null || killer == localPlayer)
            {
                return;
            }

            int gap = Mathf.Abs(
                PartyShareLevelGate.PlayerLevel(localPlayer) - PartyShareLevelGate.PlayerLevel(killer));
            float scale = PartyShareLevelGate.OverGapScale(localPlayer, killer, biome, gap, PartyShareLevelGate.MaxLevelGap.Value);
            if (scale < 0f)
            {
                xp = 0f;
                return;
            }

            if (scale < 1f)
            {
                xp *= scale;
            }
        }
    }
}