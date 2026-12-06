using System;
using System.Collections;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.TalentPace
{
    /// <summary>
    /// SkillsReworked Rebirth used to leave Talent Tree ranks spent. That put players
    /// over their new (lower) earned budget. Wipe ranks on successful rebirth.
    /// Shard unique keys stay (already claimed Haldor rewards).
    /// </summary>
    internal static class RebirthTalentWipe
    {
        internal static ConfigEntry<bool> Enable;
        static bool _patched;

        internal static void Bind(ConfigFile config)
        {
            Enable = config.Bind(
                "Skills Reworked UI",
                "Reset Talent Tree on Rebirth",
                true,
                "When SkillsReworked Rebirth succeeds, clear all Talent Tree ranks and refund those points. Does not remove Haldor shard cap keys. Prestige is unchanged.");
        }

        internal static void Apply(Harmony harmony, Plugin plugin)
        {
            if (!Enable.Value)
            {
                return;
            }

            if (PatchNow(harmony))
            {
                return;
            }

            plugin.StartCoroutine(Retry(harmony));
        }

        static IEnumerator Retry(Harmony harmony)
        {
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForSeconds(1f);
                if (PatchNow(harmony))
                {
                    yield break;
                }
            }
        }

        static bool PatchNow(Harmony harmony)
        {
            if (_patched)
            {
                return true;
            }

            Type flow = SR.Type("SkillsReworked.Systems.Rebirth.RebirthFlow");
            MethodInfo execute = flow == null ? null : AccessTools.Method(flow, "Execute");
            if (execute == null)
            {
                return false;
            }

            harmony.Patch(execute, postfix: new HarmonyMethod(typeof(RebirthTalentWipe), nameof(AfterExecute)));
            _patched = true;
            Plugin.Log("Talent Pace: Rebirth now resets the Talent Tree.");
            return true;
        }

        static void AfterExecute(object __result, object[] __args)
        {
            if (!Enable.Value || !Succeeded(__result))
            {
                return;
            }

            Player player = PlayerFromArgs(__args) ?? Player.m_localPlayer;
            if (player == null)
            {
                return;
            }

            if (Pace.WipeTalentRanks(player))
            {
                player.Message(
                    MessageHud.MessageType.TopLeft,
                    "Rebirth: Talent Tree reset.",
                    0,
                    null);
            }
        }

        static bool Succeeded(object result)
        {
            if (result == null)
            {
                return false;
            }

            PropertyInfo success = result.GetType().GetProperty("Success");
            return success != null && success.GetValue(result, null) is bool ok && ok;
        }

        static Player PlayerFromArgs(object[] args)
        {
            if (args == null)
            {
                return null;
            }

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] is Player player)
                {
                    return player;
                }
            }

            return null;
        }
    }
}
