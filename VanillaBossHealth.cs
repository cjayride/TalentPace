using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.TalentPace
{
    /// <summary>
    /// Extra max HP on Eikthyr–Fader world bosses after CL&amp;LC star / level scaling (SetupMaxHealth).
    /// Does not touch adds, summons, or mod bosses.
    /// </summary>
    internal static class VanillaBossHealth
    {
        internal static BepInEx.Configuration.ConfigEntry<bool> Enable;
        internal static BepInEx.Configuration.ConfigEntry<float> Multiplier;

        static readonly HashSet<string> VanillaBossPrefabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Eikthyr",
            "gd_king",
            "Bonemass",
            "Dragon",
            "GoblinKing",
            "SeekerQueen",
            "Fader",
            "FrozenKing",
            "FrozenKing_p2",
            "FrozenKing_p3"
        };

        static MethodInfo _setupMaxHealth;

        internal static void Bind(BepInEx.Configuration.ConfigFile config)
        {
            Enable = config.Bind(
                "Vanilla bosses",
                "Enable vanilla boss health scaling",
                false,
                "When true, multiplies max HP on Eikthyr–Fader world bosses after other mods scale health (e.g. CL&LC). Does not affect adds or mod bosses.");
            Multiplier = config.Bind(
                "Vanilla bosses",
                "Vanilla boss health multiplier",
                1.5f,
                new BepInEx.Configuration.ConfigDescription(
                    "Applied after level/star scaling. 1 = unchanged, 1.5 = +50% max HP on the boss body only.",
                    new BepInEx.Configuration.AcceptableValueRange<float>(1f, 5f)));
        }

        internal static void Apply(Harmony harmony)
        {
            _setupMaxHealth = AccessTools.DeclaredMethod(typeof(Character), "SetupMaxHealth");
            if (_setupMaxHealth == null)
            {
                Plugin.Log("Talent Pace: Character.SetupMaxHealth not found; vanilla boss HP scaling disabled.");
                return;
            }

            harmony.Patch(
                _setupMaxHealth,
                postfix: new HarmonyMethod(typeof(VanillaBossHealth), nameof(AfterSetupMaxHealth)));
        }

        static void AfterSetupMaxHealth(Character __instance)
        {
            if (__instance == null || !Enable.Value)
            {
                return;
            }

            float mult = Multiplier.Value;
            if (mult <= 1f + 0.0001f)
            {
                return;
            }

            if (__instance.IsPlayer() || !__instance.IsBoss() || !IsVanillaWorldBoss(__instance))
            {
                return;
            }

            ZNetView nview = __instance.m_nview;
            if (nview == null || !nview.IsOwner())
            {
                return;
            }

            // SetupMaxHealth always writes CL&LC (or vanilla) max from prefab * stars first.
            // Postfix then applies our extra: CLCC_max * 1.5. Do not divide by a stored
            // previous multiplier — that would undo this bonus on the next SetLevel refresh.
            float clccMax = __instance.GetMaxHealth();
            if (clccMax < 1f)
            {
                return;
            }

            float newMax = clccMax * mult;
            float curHealth = __instance.GetHealth();
            bool wasFull = curHealth >= clccMax - 0.5f;
            float ratio = clccMax > 0f ? curHealth / clccMax : 1f;

            __instance.SetMaxHealth(newMax);
            __instance.SetHealth(wasFull ? newMax : Mathf.Clamp(newMax * ratio, 1f, newMax));
        }

        static bool IsVanillaWorldBoss(Character character)
        {
            string name = PrefabName(character.gameObject);
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            if (name.StartsWith("ML_", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return VanillaBossPrefabs.Contains(name);
        }

        static string PrefabName(GameObject go)
        {
            if (go == null)
            {
                return string.Empty;
            }

            string n = go.name;
            const string clone = "(Clone)";
            if (n.EndsWith(clone, StringComparison.Ordinal))
            {
                n = n.Substring(0, n.Length - clone.Length).TrimEnd();
            }

            return n;
        }
    }
}