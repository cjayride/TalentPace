using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.TalentPace
{
    /// <summary>
    /// Traders Extended sells from a sellable list; vanilla GetSellableItem is the first valuable
    /// item. Either path can dump an HBC boss trophy in the same click as a talent shard.
    /// Intercept the selected shard only.
    /// </summary>
    internal static class HaldorShardSell
    {
        private static FieldInfo _teSelectedItem;
        private static FieldInfo _teItemField;
        internal static bool TradersExtendedPatched;
        private static Harmony _harmony;

        internal static void Apply(Harmony harmony)
        {
            _harmony = harmony;
            harmony.Patch(
                AccessTools.Method(typeof(StoreGui), "SellItem"),
                prefix: new HarmonyMethod(typeof(HaldorShardSell), nameof(VanillaSellPrefix))
                {
                    priority = Priority.First
                });
            harmony.Patch(
                AccessTools.Method(typeof(StoreGui), "GetSellableItem"),
                postfix: new HarmonyMethod(typeof(HaldorShardSell), nameof(GetSellableItemPostfix)));
            PatchTradersExtended(harmony);
        }

        internal static void PatchTradersExtended(Harmony harmony)
        {
            if (TradersExtendedPatched)
            {
                return;
            }

            System.Type panel = AccessTools.TypeByName("TradersExtended.StorePanel");
            if (panel == null)
            {
                return;
            }

            MethodInfo sell = AccessTools.Method(panel, "SellSelectedItem", new[] { typeof(StoreGui) });
            if (sell == null)
            {
                Plugin.Log("TradersExtended StorePanel.SellSelectedItem not found.");
                return;
            }

            _teSelectedItem = AccessTools.Field(panel, "selectedItem");
            harmony.Patch(sell, prefix: new HarmonyMethod(typeof(HaldorShardSell), nameof(TeSellPrefix)));
            TradersExtendedPatched = true;
            Plugin.Log("Patched TradersExtended Haldor sell for HBC talent shards.");
        }

        internal static void RetryTePatch()
        {
            if (_harmony != null)
            {
                PatchTradersExtended(_harmony);
            }
        }

        private static bool TeSellPrefix(StoreGui storeGui)
        {
            return !TrySellSelected(storeGui, GetTeSelectedItem());
        }

        private static bool VanillaSellPrefix(StoreGui __instance)
        {
            ItemDrop.ItemData item = TradersExtendedPatched
                ? GetTeSelectedItem()
                : ResolveVanillaItem(__instance);
            return !TrySellSelected(__instance, item);
        }

        private static void GetSellableItemPostfix(ref ItemDrop.ItemData __result)
        {
            if (!TradersExtendedPatched)
            {
                return;
            }

            ItemDrop.ItemData selected = GetTeSelectedItem();
            if (selected != null)
            {
                __result = selected;
            }
        }

        private static bool TrySellSelected(StoreGui storeGui, ItemDrop.ItemData item)
        {
            if (item == null)
            {
                return false;
            }

            if (Plugin.EnableEvaSurtrRewards.Value && EvaSurtrRewards.TrySell(storeGui, item))
            {
                return true;
            }

            if (Plugin.EnableMlzHeroicRewards.Value && MlzHeroicRewards.TrySell(storeGui, item))
            {
                return true;
            }

            return false;
        }

        internal static ItemDrop.ItemData GetTeSelectedItem()
        {
            if (_teSelectedItem == null)
            {
                return null;
            }

            object selected = _teSelectedItem.GetValue(null);
            if (selected == null)
            {
                return null;
            }

            if (_teItemField == null)
            {
                _teItemField = AccessTools.Field(selected.GetType(), "item");
            }

            return _teItemField?.GetValue(selected) as ItemDrop.ItemData;
        }

        private static ItemDrop.ItemData ResolveVanillaItem(StoreGui storeGui)
        {
            MethodInfo getSellable = AccessTools.Method(typeof(StoreGui), "GetSellableItem");
            return getSellable?.Invoke(storeGui, null) as ItemDrop.ItemData;
        }

        internal static string PrefabName(ItemDrop.ItemData item)
        {
            if (item == null)
            {
                return string.Empty;
            }

            if (item.m_dropPrefab != null)
            {
                string drop = item.m_dropPrefab.name;
                if (IsKnownShardId(drop))
                {
                    return drop;
                }
            }

            string fromDb = MatchObjectDbShared(item);
            if (!string.IsNullOrEmpty(fromDb))
            {
                return fromDb;
            }

            if (item.m_dropPrefab != null)
            {
                return item.m_dropPrefab.name;
            }

            return item.m_shared?.m_name ?? string.Empty;
        }

        internal static bool IsKnownShardId(string prefab)
        {
            return prefab == EvaSurtrRewards.PrefabMist
                || prefab == EvaSurtrRewards.PrefabAsh
                || prefab == EvaSurtrRewards.PrefabDeep
                || prefab == MlzHeroicRewards.PrefabFrigga
                || prefab == MlzHeroicRewards.PrefabBalder
                || prefab == MlzHeroicRewards.PrefabKraken
                || prefab == MlzHeroicRewards.PrefabSurtr
                || prefab == MlzHeroicRewards.PrefabAshQueen
                || prefab == "Cjayride_EvaSurtr_Mist"
                || prefab == "Cjayride_EvaSurtr_Ash"
                || prefab == "Cjayride_EvaSurtr_Deep"
                || prefab == "Cjayride_MLZShard_Frigga"
                || prefab == "Cjayride_MLZShard_Balder"
                || prefab == "Cjayride_MLZShard_Kraken"
                || prefab == "Cjayride_MLZShard_Surtr"
                || prefab == "Cjayride_MLZShard_AshQueen";
        }

        private static string MatchObjectDbShared(ItemDrop.ItemData item)
        {
            if (item.m_shared == null || ObjectDB.instance == null)
            {
                return null;
            }

            List<GameObject> items = ObjectDB.instance.m_items;
            if (items == null)
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                GameObject go = items[i];
                if (go == null || !IsKnownShardId(go.name))
                {
                    continue;
                }

                ItemDrop drop = go.GetComponent<ItemDrop>();
                if (drop != null && drop.m_itemData != null && drop.m_itemData.m_shared == item.m_shared)
                {
                    return go.name;
                }
            }

            return null;
        }
    }
}
