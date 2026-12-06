using HarmonyLib;
using UnityEngine;

namespace Cjayride.TalentPace
{
    /// <summary>
    /// Overwrites HBC_Shard_* item descriptions from live Talent Pace config so Wacky YAML
    /// cannot go stale.
    /// </summary>
    internal static class ShardTooltipSync
    {
        internal static void Apply(Harmony harmony)
        {
            harmony.PatchAll(typeof(ObjectDbAwakePatch));
            harmony.PatchAll(typeof(ZNetSceneAwakePatch));
            Plugin.Instance.Config.SettingChanged += (_, e) =>
            {
                if (e.ChangedSetting == null)
                {
                    return;
                }

                string section = e.ChangedSetting.Definition?.Section;
                if (section == "EVA Surtr shards" || section == "MLZ heroic shards")
                {
                    ApplyNow();
                }
            };
        }

        internal static void ApplyNow()
        {
            ObjectDB db = ObjectDB.instance;
            if (db == null)
            {
                return;
            }

            Set(db, EvaSurtrRewards.PrefabMist, Plugin.EvaCapPerBoss.Value, Plugin.EvaCoinsMist.Value);
            Set(db, EvaSurtrRewards.PrefabAsh, Plugin.EvaCapPerBoss.Value, Plugin.EvaCoinsAsh.Value);
            Set(db, EvaSurtrRewards.PrefabDeep, Plugin.EvaJotunnCapBonus.Value, Plugin.EvaCoinsDeep.Value);
            Set(db, MlzHeroicRewards.PrefabFrigga, Plugin.MlzFriggaCapBonus.Value, Plugin.MlzFriggaCoins.Value);
            Set(db, MlzHeroicRewards.PrefabBalder, Plugin.MlzBalderCapBonus.Value, Plugin.MlzBalderCoins.Value);
            Set(db, MlzHeroicRewards.PrefabKraken, Plugin.MlzKrakenCapBonus.Value, Plugin.MlzKrakenCoins.Value);
            Set(db, MlzHeroicRewards.PrefabSurtr, Plugin.MlzSurtrCapBonus.Value, Plugin.MlzSurtrCoins.Value);
            Set(db, MlzHeroicRewards.PrefabAshQueen, Plugin.MlzAshQueenCapBonus.Value, Plugin.MlzAshQueenCoins.Value);
        }

        internal static string Description(int cap, int coins)
        {
            return "Sell to Haldor. First sale per character raises your talent limit by +"
                + cap
                + " and pays "
                + coins
                + " coins. Extra shards sell for "
                + coins
                + " coins. Does not sell boss trophies.";
        }

        private static void Set(ObjectDB db, string prefab, int cap, int coins)
        {
            GameObject go = db.GetItemPrefab(prefab);
            if (go == null)
            {
                return;
            }

            ItemDrop drop = go.GetComponent<ItemDrop>();
            if (drop?.m_itemData?.m_shared == null)
            {
                return;
            }

            drop.m_itemData.m_shared.m_description = Description(cap, coins);
        }

        [HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.Awake))]
        [HarmonyPriority(Priority.Last)]
        private static class ObjectDbAwakePatch
        {
            private static void Postfix()
            {
                ApplyNow();
            }
        }

        [HarmonyPatch(typeof(ZNetScene), nameof(ZNetScene.Awake))]
        [HarmonyPriority(Priority.Last)]
        private static class ZNetSceneAwakePatch
        {
            private static void Postfix()
            {
                ApplyNow();
            }
        }
    }
}
