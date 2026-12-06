
using System;
using System.Collections;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Cjayride.TalentPace
{
        [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency("M2Valheim.TalentTree")]
    [BepInDependency("randyknapp.mods.epicloot", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("M2Valheim.SkillsReworked", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("shudnal.TradersExtended", BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGUID = "cjayride.talentpace";
        public const string PluginName = "Talent Pace";
        public const string PluginVersion = "1.4.17";

        internal static Plugin Instance;
        internal static ConfigEntry<int> CapNone;
        internal static ConfigEntry<int> CapEikthyr;
        internal static ConfigEntry<int> CapElder;
        internal static ConfigEntry<int> CapBonemass;
        internal static ConfigEntry<int> CapModer;
        internal static ConfigEntry<int> CapYagluth;
        internal static ConfigEntry<int> CapQueen;
        internal static ConfigEntry<int> CapFader;
        internal static ConfigEntry<bool> QueenRemovesCap;
        internal static ConfigEntry<bool> FaderRemovesCap;
        internal static ConfigEntry<bool> EnableEffectScaling;
        internal static ConfigEntry<float> MovementEffectScale;
        internal static ConfigEntry<float> DamageEffectScale;
        internal static ConfigEntry<float> ParryEffectScale;
        internal static ConfigEntry<bool> RestoreVanillaBlockTooltip;
        internal static ConfigEntry<bool> EnableTalentPointCap;
        internal static ConfigEntry<bool> EnableBossTierCaps;
        internal static ConfigEntry<int> BaseTalentCap;
        internal static ConfigEntry<bool> EnableEvaSurtrRewards;
        internal static ConfigEntry<int> EvaCapPerBoss;
        internal static ConfigEntry<int> EvaJotunnCapBonus;
        internal static ConfigEntry<bool> EnableVanillaBossCapBonus;
        internal static ConfigEntry<int> VanillaCapPerBoss;
        internal static ConfigEntry<bool> ZeroTalentTreeBossEarnedPoints;
        internal static ConfigEntry<int> EvaCoinsMist;
        internal static ConfigEntry<int> EvaCoinsAsh;
        internal static ConfigEntry<int> EvaCoinsDeep;
        internal static ConfigEntry<bool> EnableMlzHeroicRewards;
        internal static ConfigEntry<int> MlzFriggaCapBonus;
        internal static ConfigEntry<int> MlzBalderCapBonus;
        internal static ConfigEntry<int> MlzKrakenCapBonus;
        internal static ConfigEntry<int> MlzSurtrCapBonus;
        internal static ConfigEntry<int> MlzAshQueenCapBonus;
        internal static ConfigEntry<int> MlzFriggaCoins;
        internal static ConfigEntry<int> MlzBalderCoins;
        internal static ConfigEntry<int> MlzKrakenCoins;
        internal static ConfigEntry<int> MlzSurtrCoins;
        internal static ConfigEntry<int> MlzAshQueenCoins;
        internal static ConfigEntry<bool> EnableAutoTrim;

        private void Awake()
        {
            Instance = this;
            CapNone = BindCap("Before any boss", 25);
            CapEikthyr = BindCap("After Eikthyr", 37);
            CapElder = BindCap("After the Elder", 53);
            CapBonemass = BindCap("After Bonemass", 63);
            CapModer = BindCap("After Moder", 77);
            CapYagluth = BindCap("After Yagluth", 93);
            CapQueen = BindCap("After the Queen", 110);
            CapFader = BindCap("After the Fader", 125);
            QueenRemovesCap = Config.Bind(
                "Caps",
                "Queen removes the cap",
                false,
                "When true, a personal Queen defeat removes the point cap entirely. When false, use the After the Queen cap.");
            FaderRemovesCap = Config.Bind(
                "Caps",
                "Fader removes the cap",
                true,
                "The last boss. When true, a personal Fader defeat removes the point cap entirely. When false, use the After the Fader cap.");
            EnableTalentPointCap = Config.Bind(
                "Caps",
                "Enable talent point cap",
                true,
                "When false, spending is not clamped. When true, spend is limited to the active cap (boss-tier or base + heroic).");
            EnableBossTierCaps = Config.Bind(
                "Caps",
                "Enable boss-tier caps",
                true,
                "When true, Eikthyr–Fader caps apply. When false, skip those gates: players can spend up to Base talent cap from leveling. Heroic/EVA shard bonuses still raise the cap above that, with no Prestige required.");
            BaseTalentCap = Config.Bind(
                "Caps",
                "Base talent cap",
                100,
                new ConfigDescription(
                    "Spend limit when boss-tier caps are off (typical max Level). Heroic/EVA cap bonuses add on top.",
                    new AcceptableValueRange<int>(0, 500)));
            EnableEvaSurtrRewards = Config.Bind(
                "EVA Surtr shards",
                "Enable Haldor EVA surtr rewards",
                true,
                "When true, selling HBC_Shard_MistQueen, AshDemon, or DeepJotunn to Haldor applies talent rewards (cap on first sale; coins every sale). Legacy Cjayride_EvaSurtr_* names still work. Items come from Heroic Boss Creatures / the CJAYCRAFT pack.");
            EvaCapPerBoss = Config.Bind(
                "EVA Surtr shards",
                "Cap bonus per Svartalfar Queen or Hel Demon shard",
                12,
                new ConfigDescription(
                    "Raises the active talent limit by this much on the first Haldor sale per character. Repeat sales pay coins only.",
                    new AcceptableValueRange<int>(0, 50)));
            EvaJotunnCapBonus = Config.Bind(
                "EVA Surtr shards",
                "Jotunn shard cap bonus",
                24,
                new ConfigDescription(
                    "Raises the active talent limit on the first Jotunn (Deep North) shard sale.",
                    new AcceptableValueRange<int>(0, 100)));
            EvaCoinsMist = Config.Bind(
                "EVA Surtr shards",
                "Svartalfar Queen shard coins",
                1500,
                new ConfigDescription(
                    "Coins per shard, on the first sale and every repeat sale.",
                    new AcceptableValueRange<int>(0, 100000)));
            EvaCoinsAsh = Config.Bind(
                "EVA Surtr shards",
                "Hel Demon shard coins",
                3000,
                new ConfigDescription(
                    "Coins per shard, on the first sale and every repeat sale.",
                    new AcceptableValueRange<int>(0, 100000)));
            EvaCoinsDeep = Config.Bind(
                "EVA Surtr shards",
                "Jotunn shard coins",
                15000,
                new ConfigDescription(
                    "Coins per shard, on the first sale and every repeat sale.",
                    new AcceptableValueRange<int>(0, 100000)));
            EnableMlzHeroicRewards = Config.Bind(
                "MLZ heroic shards",
                "Enable Haldor MLZ heroic rewards",
                true,
                "When true, selling HBC_Shard_Frigga / Balder / Kraken / Surtr / AshQueen to Haldor raises the talent cap once per character (per shard type) and pays coins every sale. Legacy Cjayride_MLZShard_* names still work.");
            MlzFriggaCapBonus = BindMlzCap("Frigga cap bonus", 8);
            MlzBalderCapBonus = BindMlzCap("Balder cap bonus", 8);
            MlzKrakenCapBonus = BindMlzCap("Kraken cap bonus", 8);
            MlzSurtrCapBonus = BindMlzCap("Surtr cap bonus", 12);
            MlzAshQueenCapBonus = BindMlzCap("Ash Huldra Queen cap bonus", 12);
            MlzFriggaCoins = BindMlzCoins("Frigga shard coins", 800);
            MlzBalderCoins = BindMlzCoins("Balder shard coins", 1000);
            MlzKrakenCoins = BindMlzCoins("Kraken shard coins", 1500);
            MlzSurtrCoins = BindMlzCoins("Surtr shard coins", 2000);
            MlzAshQueenCoins = BindMlzCoins("Ash Huldra Queen shard coins", 3000);
            EnableAutoTrim = Config.Bind(
                "Caps",
                "Auto trim over-cap nodes",
                true,
                "When a player spends more talent points than the cap allows, the outer nodes are removed from the tree automatically. Inner nodes are kept. Free respec button still works.");
            EnableEffectScaling = Config.Bind(
                "TalentTree effect scaling",
                "Enable effect scaling",
                true,
                "Scale only M2Valheim TalentTree movement and damage. Nothing else in the game is changed.");
            MovementEffectScale = Config.Bind(
                "TalentTree effect scaling",
                "Movement effect scale",
                1f,
                new ConfigDescription(
                    "Multiplier on positive Talent Tree movement modifiers. 1 = Talent Tree default.",
                    new AcceptableValueRange<float>(0f, 1f)));
            DamageEffectScale = Config.Bind(
                "TalentTree effect scaling",
                "Damage effect scale",
                0.5f,
                new ConfigDescription(
                    "Multiplier on Talent Tree damage bonuses. 1 = Talent Tree default.",
                    new AcceptableValueRange<float>(0f, 1f)));
            ParryEffectScale = Config.Bind(
                "Parry",
                "Parry effect scale",
                0.55f,
                new ConfigDescription(
                    "Multiplier on extra parry power (timed-block bonus above 1x), after other mods. 1 = unchanged. 0.55 turns a 2x parry into 1.55x.",
                    new AcceptableValueRange<float>(0f, 1f)));
            RestoreVanillaBlockTooltip = Config.Bind(
                "Tooltips",
                "Restore vanilla item tooltips",
                true,
                "Temporary: Talent Tree's forge/item tooltips show fake mains (block at 100 Blocking, weapon damage at their 70% cap). On = vanilla card numbers (orange = listed, yellow = your skill). Does not change combat. Turn off when Talent Tree fixes the tooltips.");
            VanillaBossCap.Bind(Config);
            StarKillXp.Bind(Config);
            PartyShareLevelGate.Bind(Config);
            RebirthCostHint.Bind(Config);
            RebirthTalentWipe.Bind(Config);
            SkillsLevelUpFanfare.Bind(Config);
            ActiveSkillRespec.Bind(Config);
            ProgressionRecalc.Bind(Config);
            EffectToggles.Bind(Config);
            CapHint.FontNames = Config.Bind(
                "Description text",
                "Font names",
                "Stats",
                "Comma-separated font preference for the talent window description text. 'Stats' = the SAME font the Talent Tree Stats window uses (game's AveriaSerifBold; default). 'Valheim-AlveriaSansLibre' = the Talent Tree window title's own font. Any Windows name (Arial, Verdana, ...) = that installed font, first match in the list wins. Set 'List installed fonts' to true once, start the game, and the BepInEx log prints every Windows font name this machine offers (then set this back to false).");
            CapHint.FontStyle = Config.Bind(
                "Description text",
                "Font style",
                UnityEngine.FontStyle.Normal,
                "Normal, Bold, Italic, or BoldAndItalic for the description text.");
            CapHint.FontSize = Config.Bind(
                "Description text",
                "Font size",
                16,
                new ConfigDescription(
                    "Description text size in points. 0 = automatic (60% of the window title, 15-20).",
                    new AcceptableValueRange<int>(0, 40)));
            CapHint.ListInstalledFonts = Config.Bind(
                "Description text",
                "List installed fonts",
                false,
                "One-time helper: when true, the next game start logs every font name available on this machine to the BepInEx log, so you can fill the Font names setting. Set back to false afterwards.");

            Harmony harmony = new Harmony(PluginGUID);

            BlockTooltipPatch.Apply(harmony);
            HaldorShardSell.Apply(harmony);
            ShardTooltipSync.Apply(harmony);
            harmony.PatchAll(typeof(ParryScalePatch));

            TalentTreeEffectScale.Apply(harmony);
            StarKillXp.Apply(harmony, this);
            PartyShareLevelGate.Apply(harmony, this);
            RebirthCostHint.Apply(harmony, this);
            RebirthTalentWipe.Apply(harmony, this);
            SkillsLevelUpFanfare.Apply(harmony, this);
            ActiveSkillRespec.Apply(harmony, this);
            ProgressionRecalc.Apply(harmony, this);
            EffectToggles.Apply(harmony);

            VanillaBossCap.ApplyOnLoad();
            VanillaBossHealth.Bind(Config);
            VanillaBossHealth.Apply(harmony);

            bool budgetOk = TT.Available
                && TT.Type("Core.TalentPointBudgetService") != null
                && TT.Type("Core.TalentRebuildService") != null;
            if (EnableTalentPointCap.Value)
            {
                if (budgetOk)
                {
                    harmony.PatchAll(typeof(BudgetPatch));
                    harmony.PatchAll(typeof(RebuildPatch));
                    harmony.PatchAll(typeof(BossKeyPatch));
                }
            }

            if (TT.Available)
            {
                CapHint.Apply(harmony);
            }

            new Terminal.ConsoleCommand(
                "talentpace",
                "Print Talent Pace scaling and cap for your character.",
                args =>
                {
                    args.Context.AddString(DescribeState());
                    Player player = Player.m_localPlayer;
                    if (player == null)
                    {
                        args.Context.AddString("Talent Pace: no local player.");
                        return;
                    }

                    if (!EnableTalentPointCap.Value)
                    {
                        args.Context.AddString("Talent cap: off.");
                        return;
                    }

                    if (!EnableBossTierCaps.Value)
                    {
                        args.Context.AddString(
                            "Boss-tier caps: off. Base cap " + BaseTalentCap.Value
                            + " + heroic/EVA bonuses.");
                    }

                    Pace.Summary summary = Pace.Describe(player);
                    args.Context.AddString(summary.Line);
                });
        }

        private void Start()
        {
            HaldorShardSell.RetryTePatch();
        }

        internal static string DescribeState()
        {
            string scale = EnableEffectScaling.Value
                ? "move " + MovementEffectScale.Value.ToString("0.##") + " damage " + DamageEffectScale.Value.ToString("0.##")
                : "off";
            string cap = !EnableTalentPointCap.Value
                ? "off"
                : (EnableBossTierCaps.Value ? "boss-tier" : "base " + BaseTalentCap.Value);
            string parry = ParryEffectScale.Value.ToString("0.##");
            return "Talent Pace: effect scaling " + scale + ", parry " + parry + ", point cap " + cap + ".";
        }

        internal static void ScaleTimedBlockBonus(ref float timedBlockBonus)
        {
            float scale = ParryEffectScale.Value;
            if (scale >= 0.999f || timedBlockBonus <= 1.0001f)
            {
                return;
            }

            timedBlockBonus = 1f + (timedBlockBonus - 1f) * scale;
        }

        private ConfigEntry<int> BindCap(string key, int value)
        {
            return Config.Bind(
                "Caps",
                key,
                value,
                new ConfigDescription(
                    "Talent points that apply once this player has that boss key. Outer nodes past the cap stay saved and turn back on after the next boss.",
                    new AcceptableValueRange<int>(0, 500)));
        }

        private ConfigEntry<int> BindMlzCap(string key, int value)
        {
            return Config.Bind(
                "MLZ heroic shards",
                key,
                value,
                new ConfigDescription(
                    "Raises the active talent limit by this much on the first Haldor sale per character for this shard. Repeat sales pay coins only.",
                    new AcceptableValueRange<int>(0, 50)));
        }

        private ConfigEntry<int> BindMlzCoins(string key, int value)
        {
            return Config.Bind(
                "MLZ heroic shards",
                key,
                value,
                new ConfigDescription(
                    "Coins per shard on every Haldor sale (first sale includes the cap bonus).",
                    new AcceptableValueRange<int>(0, 100000)));
        }

        internal static void Log(string message)
        {
            if (Instance != null)
            {
                Instance.Logger.LogInfo(message);
            }
        }
    }

    [HarmonyPatch]
    internal static class BudgetPatch
    {
        private static MethodBase TargetMethod()
        {
            Type budget = TT.Type("Core.TalentPointBudgetService");
            return AccessTools.DeclaredMethod(budget, "GetTotalPoints", new[] { typeof(Player), TT.Type("Core.TalentRuntime") });
        }

        private static void Postfix([HarmonyArgument(0)] Player player, ref int __result)
        {
            if (player == null)
            {
                return;
            }

            __result += VanillaBossCap.MilestoneBonus(VanillaBossCap.PlayerLevel(player));
            __result += Pace.ProgressionSpendBonus(player);

            Pace.RememberNatural(player, __result);
            int cap = Pace.CapFor(player);
            if (cap < int.MaxValue && __result > cap)
            {
                __result = cap;
            }
        }
    }

    [HarmonyPatch]
    internal static class RebuildPatch
    {
        private static MethodBase TargetMethod()
        {
            Type rebuild = TT.Type("Core.TalentRebuildService");
            return AccessTools.DeclaredMethod(rebuild, "Rebuild", new[] { TT.Type("Core.TalentRuntime") });
        }

        private static void Postfix([HarmonyArgument(0)] object runtime)
        {
            Pace.TrimCache(runtime);
        }
    }

    [HarmonyPatch(typeof(Player), nameof(Player.AddUniqueKey))]
    internal static class BossKeyPatch
    {
        private static void Postfix(Player __instance, string name)
        {
            if (__instance == null || string.IsNullOrEmpty(name))
            {
                return;
            }

            if (name.IndexOf("defeated_", StringComparison.Ordinal) < 0
                && name.IndexOf("talentpace_", StringComparison.Ordinal) < 0)
            {
                return;
            }

            Pace.InvalidateStage(__instance);
            Pace.MarkDirty(__instance);
        }
    }

    internal static class Pace
    {
        private const int Minor = 0;
        private const int Keystone = 1;
        private const int Mid = 2;

        private static readonly string[] BossOrder =
        {
            "defeated_eikthyr",
            "defeated_gdking",
            "defeated_bonemass",
            "defeated_dragon",
            "defeated_goblinking"
        };

        private static MethodInfo _tryGet;
        private static MethodInfo _buildCache;
        private static MethodInfo _rebuild;
        private static MethodInfo _commitAndSave;
        private static PropertyInfo _cacheVersion;
        private static MethodInfo _sync;
        private static MethodInfo _getRuntime;
        private static FieldInfo _runtimes;
        private static PropertyInfo _isDirty;
        private static PropertyInfo _playerProp;
        private static PropertyInfo _stateProp;
        private static PropertyInfo _ranksProp;
        private static PropertyInfo _cacheProp;
        private static PropertyInfo _ringProp;
        private static PropertyInfo _tierProp;
        private static bool _reflected;
        private static bool _reflectFailed;

        internal struct Summary
        {
            public string Line;
        }

        internal static int CapFor(Player player)
        {
            return EffectiveCap(player, StageFor(player));
        }

        /// <summary>Vanilla bosses (boss-tier off) plus first-sale EVA/MLZ shard cap keys — same extras as Points Allowed, added to spend budget.</summary>
        internal static int ProgressionSpendBonus(Player player)
        {
            if (player == null || !Plugin.EnableTalentPointCap.Value)
            {
                return 0;
            }

            return VanillaBossCap.CapBonus(player)
                + EvaSurtrRewards.EvaCapBonus(player)
                + MlzHeroicRewards.MlzCapBonus(player);
        }

        internal static int EffectiveCap(Player player, int stage)
        {
            int cap = BaseCapFor(player, stage);
            if (cap == int.MaxValue)
            {
                return cap;
            }

            return cap
                + VanillaBossCap.CapBonus(player)
                + EvaSurtrRewards.EvaCapBonus(player)
                + MlzHeroicRewards.MlzCapBonus(player);
        }

        private static int BaseCapFor(Player player, int stage)
        {
            if (!Plugin.EnableBossTierCaps.Value)
            {
                return Plugin.BaseTalentCap.Value;
            }

            if (player == null)
            {
                return Plugin.CapNone.Value;
            }

            if (stage >= 7 && Plugin.FaderRemovesCap.Value)
            {
                return int.MaxValue;
            }

            if (stage == 6 && Plugin.QueenRemovesCap.Value)
            {
                return int.MaxValue;
            }

            switch (stage)
            {
                case 0: return Plugin.CapNone.Value;
                case 1: return Plugin.CapEikthyr.Value;
                case 2: return Plugin.CapElder.Value;
                case 3: return Plugin.CapBonemass.Value;
                case 4: return Plugin.CapModer.Value;
                case 5: return Plugin.CapYagluth.Value;
                case 6: return Plugin.CapQueen.Value;
                default: return Plugin.CapFader.Value;
            }
        }

        private static int StageFor(Player player)
        {
            if (player == null)
            {
                return 0;
            }

            long id = player.GetPlayerID();
            if (_stage.TryGetValue(id, out int cached))
            {
                return cached;
            }

            int stage = 0;
            if (player.HaveUniqueKey("defeated_frozenking_p3"))
            {
                _stage[id] = 8;
                return 8;
            }

            if (player.HaveUniqueKey("defeated_fader"))
            {
                _stage[id] = 7;
                return 7;
            }

            if (player.HaveUniqueKey("defeated_queen"))
            {
                _stage[id] = 6;
                return 6;
            }

            if (player.HaveUniqueKey(BossOrder[0])) stage = 1;
            if (player.HaveUniqueKey(BossOrder[1])) stage = 2;
            if (player.HaveUniqueKey(BossOrder[2])) stage = 3;
            if (player.HaveUniqueKey(BossOrder[3])) stage = 4;
            if (player.HaveUniqueKey(BossOrder[4])) stage = 5;
            _stage[id] = stage;
            return stage;
        }

        internal static void InvalidateStage(Player player)
        {
            if (player == null)
            {
                return;
            }

            _stage.Remove(player.GetPlayerID());
            InvalidateHintCache(player);
        }

        internal static void InvalidateHintCache(Player player)
        {
            if (player != null && player == _hintPlayer)
            {
                _hintPlayer = null;
            }
        }

        internal static int NaturalFor(Player player)
        {
            if (player == null)
            {
                return 0;
            }

            long id = player.GetPlayerID();
            return _natural.TryGetValue(id, out int points) ? points : 0;
        }

        internal static void RememberNatural(Player player, int points)
        {
            if (player == null)
            {
                return;
            }

            _natural[player.GetPlayerID()] = points;
        }

        internal static bool NeedsFreeRespec(Player player)
        {
            if (player == null || !Plugin.EnableTalentPointCap.Value)
            {
                return false;
            }

            int cap = CapFor(player);
            if (cap == int.MaxValue)
            {
                return false;
            }

            return CountSpentPoints(player) > cap;
        }

        internal static int CountSpentPoints(Player player)
        {
            if (player == null)
            {
                return 0;
            }

            if (TryGetTreeSpent(player, out int spent))
            {
                return spent;
            }

            return CountSpentPointsFallback(player);
        }

        internal static int CountAvailablePoints(Player player)
        {
            if (player == null || !TryGetTreeBudget(player, out int total, out int spent, out int available))
            {
                return 0;
            }

            return available;
        }

        internal static int CountSpendablePoints(Player player)
        {
            if (player == null || !TryGetTreeBudget(player, out int total, out int _, out int _))
            {
                return 0;
            }

            return total;
        }

        static bool TryGetTreeSpent(Player player, out int spent)
        {
            spent = 0;
            if (!EnsureBudgetReflection())
            {
                return false;
            }

            object runtime = GetRuntime(player);
            if (runtime == null)
            {
                return false;
            }

            spent = (int)_getSpentOnRuntime.Invoke(null, new object[] { runtime });
            return true;
        }

        static bool TryGetTreeBudget(Player player, out int total, out int spent, out int available)
        {
            total = 0;
            spent = 0;
            available = 0;
            if (!EnsureBudgetReflection() || !EnsureReflection())
            {
                return false;
            }

            object runtime = GetRuntime(player);
            if (runtime == null)
            {
                return false;
            }

            total = (int)_getTotalOnPlayerRuntime.Invoke(null, new object[] { player, runtime });
            spent = (int)_getSpentOnRuntime.Invoke(null, new object[] { runtime });
            available = (int)_getAvailableOnPlayerRuntime.Invoke(null, new object[] { player, runtime });
            return true;
        }

        static int CountSpentPointsFallback(Player player)
        {
            if (player == null || !EnsureReflection())
            {
                return 0;
            }

            object runtime = GetRuntime(player);
            if (runtime == null)
            {
                return 0;
            }

            return CountPointCostForRanks(runtime, includeDraft: true);
        }

        static int CountDraftPointCost(object runtime)
        {
            if (runtime == null)
            {
                return 0;
            }

            IDictionary draft = _draftRanksProp == null
                ? null
                : _draftRanksProp.GetValue(runtime, null) as IDictionary;
            if (draft == null || draft.Count == 0)
            {
                return 0;
            }

            int cost = 0;
            foreach (DictionaryEntry entry in draft)
            {
                string id = entry.Key as string;
                int rank = entry.Value is int value ? value : 0;
                if (string.IsNullOrEmpty(id) || rank <= 0)
                {
                    continue;
                }

                object def = _tryGetOne(id);
                if (def == null)
                {
                    continue;
                }

                int tier = Convert.ToInt32(_tierProp.GetValue(def, null));
                cost += rank * Cost(tier);
            }

            return cost;
        }

        static int CountPointCostForRanks(object runtime, bool includeDraft)
        {
            object state = _stateProp.GetValue(runtime, null);
            if (state == null)
            {
                return 0;
            }

            int spent = 0;
            IDictionary ranks = _ranksProp.GetValue(state, null) as IDictionary;
            if (ranks != null)
            {
                foreach (DictionaryEntry entry in ranks)
                {
                    string id = entry.Key as string;
                    int rank = entry.Value is int value ? value : 0;
                    if (string.IsNullOrEmpty(id) || rank <= 0)
                    {
                        continue;
                    }

                    object def = _tryGetOne(id);
                    if (def == null)
                    {
                        continue;
                    }

                    int tier = Convert.ToInt32(_tierProp.GetValue(def, null));
                    spent += rank * Cost(tier);
                }
            }

            if (includeDraft)
            {
                spent += CountDraftPointCost(runtime);
            }

            return spent;
        }

        internal static bool TryFreeRespec(Player player)
        {
            if (player == null || !EnsureReflection())
            {
                return false;
            }

            if (!NeedsFreeRespec(player))
            {
                return false;
            }

            if (TryInvokeTalentRespec(player))
            {
                InvalidateHintCache(player);
                MarkDirty(player);
                return true;
            }

            object runtime = GetRuntime(player);
            if (runtime == null)
            {
                return false;
            }

            object state = _stateProp.GetValue(runtime, null);
            IDictionary ranks = state == null ? null : _ranksProp.GetValue(state, null) as IDictionary;
            if (ranks == null)
            {
                return false;
            }

            _keys.Clear();
            foreach (DictionaryEntry entry in ranks)
            {
                if (entry.Key is string id)
                {
                    _keys.Add(id);
                }
            }

            for (int i = 0; i < _keys.Count; i++)
            {
                ranks.Remove(_keys[i]);
            }

            _isDirty.SetValue(runtime, true, null);
            Type rebuildType = TT.Type("Core.TalentRebuildService");
            MethodInfo rebuild = rebuildType == null
                ? null
                : AccessTools.DeclaredMethod(rebuildType, "Rebuild", new[] { TT.Type("Core.TalentRuntime") });
            if (rebuild != null)
            {
                rebuild.Invoke(null, new object[] { runtime });
            }

            _sync.Invoke(null, new object[] { runtime });
            InvalidateStage(player);
            return true;
        }

        private static bool _respecSearched;
        private static MethodInfo _freeRespecMethod;

        private static bool TryInvokeTalentRespec(Player player)
        {
            if (!_respecSearched)
            {
                _respecSearched = true;
                Assembly assembly = TT.Assembly;
                if (assembly != null)
                {
                    Type[] types = assembly.GetTypes();
                    for (int i = 0; i < types.Length; i++)
                    {
                        Type type = types[i];
                        if (type.FullName == null || type.FullName.IndexOf("Respec", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        MethodInfo method = AccessTools.DeclaredMethod(type, "Respec", new[] { typeof(Player) })
                            ?? AccessTools.DeclaredMethod(type, "TryRespec", new[] { typeof(Player) });
                        if (method != null && method.IsStatic)
                        {
                            _freeRespecMethod = method;
                            break;
                        }
                    }
                }
            }

            if (_freeRespecMethod == null)
            {
                return false;
            }

            try
            {
                object result = _freeRespecMethod.Invoke(null, new object[] { player });
                return result is bool flag ? flag : true;
            }
            catch
            {
                return false;
            }
        }

        private static object GetRuntime(Player player)
        {
            if (_getRuntime == null)
            {
                return null;
            }

            _oneArg[0] = player;
            object runtime = _getRuntime.Invoke(null, _oneArg);
            _oneArg[0] = null;
            return runtime;
        }

        internal static object GetRuntimeForMigration(Player player)
        {
            EnsureReflection();
            return GetRuntime(player);
        }

        internal static bool WipeTalentRanks(Player player)
        {
            if (player == null || !EnsureReflection())
            {
                return false;
            }

            object runtime = GetRuntime(player);
            if (runtime == null)
            {
                return false;
            }

            object state = _stateProp.GetValue(runtime, null);
            if (state == null)
            {
                return false;
            }

            IDictionary ranks = _ranksProp.GetValue(state, null) as IDictionary;
            if (ranks != null)
            {
                ranks.Clear();
            }

            if (_draftRanksProp != null)
            {
                object draft = _draftRanksProp.GetValue(runtime, null);
                if (draft is IDictionary draftMap)
                {
                    draftMap.Clear();
                }
            }

            PropertyInfo bonus = AccessTools.Property(state.GetType(), "BonusPoints");
            if (bonus != null)
            {
                bonus.SetValue(state, 0, null);
            }

            _isDirty.SetValue(runtime, true, null);
            if (_cacheVersion != null)
            {
                object ver = _cacheVersion.GetValue(runtime, null);
                int n = ver is int i ? i : 0;
                _cacheVersion.SetValue(runtime, n + 1, null);
            }

            if (_commitAndSave != null)
            {
                _commitAndSave.Invoke(null, new object[] { runtime });
            }
            else if (_rebuild != null)
            {
                _rebuild.Invoke(null, new object[] { runtime });
            }

            if (_sync != null)
            {
                _sync.Invoke(null, new object[] { runtime });
            }

            InvalidateHintCache(player);
            Plugin.Log("Talent Pace: wiped Talent Tree ranks for " + player.GetPlayerName() + ".");
            return true;
        }

        internal static string Hint(Player player)
        {
            int stage = StageFor(player);
            int cap = EffectiveCap(player, stage);
            int natural = NaturalFor(player);
            int granted = 0;
            int spent = CountSpentPoints(player);
            int available = CountAvailablePoints(player);
            object runtime = GetRuntime(player);
            int draft = runtime == null ? 0 : CountDraftPointCost(runtime);

            if (player == _hintPlayer && stage == _hintStage && natural == _hintNatural && cap == _hintCap
                && spent == _hintSpent && granted == _hintGranted && available == _hintAvailable
                && draft == _hintDraft)
            {
                return _hintText;
            }

            _hintPlayer = player;
            _hintStage = stage;
            _hintNatural = natural;
            _hintCap = cap;
            _hintSpent = spent;
            _hintGranted = granted;
            _hintAvailable = available;
            _hintDraft = draft;

            var lines = new System.Text.StringBuilder(256);
            lines.Append("Points Spent: ").Append(Num(spent)).Append('\n');
            lines.Append("Points Left: ").Append(Num(available)).Append('\n');
            if (draft > 0)
            {
                lines.Append("Reserved (unconfirmed picks): ").Append(Num(draft)).Append('\n');
            }

            lines.Append("Points Earned: ").Append(Num(natural + granted)).Append('\n');
            lines.Append("Points Allowed: ");
            lines.Append(cap == int.MaxValue ? "Unlimited" : Num(cap));

            if (Plugin.EnableBossTierCaps.Value)
            {
                lines.Append("\n\n");
                if (cap == int.MaxValue)
                {
                    lines.Append("Next Unlock: Nothing, all limits removed\n");
                }
                else if (stage < NextBoss.Length)
                {
                    lines.Append("Next Unlock Kill: ").Append(Boss(NextBoss[stage])).Append('\n');
                }

                lines.Append("Current Progress: ").Append(Boss(StageBossShort(stage)));
            }

            if (NeedsFreeRespec(player))
            {
                lines.Append("\nSpent ").Append(Num(spent)).Append(" points, above the ").Append(Num(cap))
                    .Append(" allowed — use Free respec below (no cost)");
            }

            _hintText = lines.ToString();
            return _hintText;
        }

        static string Num(int value)
        {
            return "<color=#FFFFFF>" + value + "</color>";
        }

        static string Boss(string name)
        {
            return "<color=#FFFFFF>" + name + "</color>";
        }

        static string StageBossShort(int stage)
        {
            switch (stage)
            {
                case 0: return "No boss";
                case 1: return "Eikthyr";
                case 2: return "The Elder";
                case 3: return "Bonemass";
                case 4: return "Moder";
                case 5: return "Yagluth";
                case 6: return "The Queen";
                case 7: return "Fader";
                default: return "Frozen King";
            }
        }

        static readonly string[] NextBoss =
        {
            "Eikthyr",
            "The Elder",
            "Bonemass",
            "Moder",
            "Yagluth",
            "The Queen",
            "Fader",
            "Frozen King",
        };

        static readonly System.Collections.Generic.Dictionary<long, int> _natural = new System.Collections.Generic.Dictionary<long, int>();
        static readonly System.Collections.Generic.Dictionary<long, int> _stage = new System.Collections.Generic.Dictionary<long, int>(8);
        static readonly object[] _oneArg = new object[1];
        static readonly object[] _tryGetArgs = new object[2];
        static Player _hintPlayer;
        static int _hintStage = -1;
        static int _hintNatural = -1;
        static int _hintCap = -1;
        static int _hintSpent = -1;
        static string _hintText;
        static int _hintGranted;
        static int _hintAvailable = -1;
        static int _hintDraft = -1;

        private static MethodInfo _getSpentOnRuntime;
        private static MethodInfo _getAvailableOnPlayerRuntime;
        private static MethodInfo _getTotalOnPlayerRuntime;
        private static PropertyInfo _draftRanksProp;
        private static bool _budgetReflected;
        private static bool _budgetReflectFailed;

        static bool EnsureBudgetReflection()
        {
            if (_budgetReflected)
            {
                return !_budgetReflectFailed;
            }

            _budgetReflected = true;
            if (!EnsureReflection())
            {
                _budgetReflectFailed = true;
                return false;
            }

            Type budget = TT.Type("Core.TalentPointBudgetService");
            Type runtime = TT.Type("Core.TalentRuntime");
            if (budget == null || runtime == null)
            {
                _budgetReflectFailed = true;
                return false;
            }

            _getSpentOnRuntime = AccessTools.DeclaredMethod(budget, "GetSpentPoints", new[] { runtime });
            _getAvailableOnPlayerRuntime = AccessTools.DeclaredMethod(
                budget,
                "GetAvailablePoints",
                new[] { typeof(Player), runtime });
            _getTotalOnPlayerRuntime = AccessTools.DeclaredMethod(
                budget,
                "GetTotalPoints",
                new[] { typeof(Player), runtime });
            _draftRanksProp = AccessTools.Property(runtime, "DraftRanks");
            _budgetReflectFailed = _getSpentOnRuntime == null || _getAvailableOnPlayerRuntime == null
                || _getTotalOnPlayerRuntime == null || _draftRanksProp == null;
            return !_budgetReflectFailed;
        }

        internal static Summary Describe(Player player)
        {
            string hint = Hint(player);
            return new Summary { Line = hint ?? "Talent Pace: no cap." };
        }

        internal static void MarkDirty(Player player)
        {
            if (!EnsureReflection())
            {
                return;
            }

            IDictionary runtimes = _runtimes.GetValue(null) as IDictionary;
            if (runtimes == null)
            {
                return;
            }

            long id = player.GetPlayerID();
            if (!runtimes.Contains(id))
            {
                return;
            }

            object runtime = runtimes[id];
            _isDirty.SetValue(runtime, true, null);
            _oneArg[0] = player;
            _getRuntime.Invoke(null, _oneArg);
            _oneArg[0] = null;
        }

        private static readonly System.Collections.Generic.List<Node> _nodes = new System.Collections.Generic.List<Node>(64);
        private static readonly System.Collections.Generic.Dictionary<string, int> _kept = new System.Collections.Generic.Dictionary<string, int>(64);
        private static readonly System.Collections.Generic.List<string> _keys = new System.Collections.Generic.List<string>(64);
        private static readonly Func<string, int> _lookup = id => _kept.TryGetValue(id, out int rank) ? rank : 0;
        private static bool _inTrim;

        internal static void TrimCache(object runtime)
        {
            if (runtime == null || !EnsureReflection())
            {
                return;
            }

            Player player = _playerProp.GetValue(runtime, null) as Player;
            if (player == null)
            {
                return;
            }

            int cap = CapFor(player);
            if (cap == int.MaxValue)
            {
                return;
            }

            object state = _stateProp.GetValue(runtime, null);
            if (state == null)
            {
                return;
            }

            IDictionary ranks = _ranksProp.GetValue(state, null) as IDictionary;
            if (ranks == null || ranks.Count == 0)
            {
                return;
            }

            _nodes.Clear();
            _kept.Clear();
            foreach (DictionaryEntry entry in ranks)
            {
                string id = entry.Key as string;
                int rank = entry.Value is int value ? value : 0;
                if (string.IsNullOrEmpty(id) || rank <= 0)
                {
                    continue;
                }

                object def = _tryGetOne(id);
                if (def == null)
                {
                    continue;
                }

                int ring = Convert.ToInt32(_ringProp.GetValue(def, null));
                int tier = Convert.ToInt32(_tierProp.GetValue(def, null));
                _nodes.Add(new Node(id, ring, Cost(tier), rank));
            }

            _nodes.Sort(static (Node a, Node b) =>
            {
                int ring = a.Ring.CompareTo(b.Ring);
                return ring != 0 ? ring : string.CompareOrdinal(a.Id, b.Id);
            });

            int remaining = cap;
            int keptPoints = 0;
            bool trimmed = false;
            for (int i = 0; i < _nodes.Count; i++)
            {
                Node node = _nodes[i];
                int affordable = node.Cost <= 0 ? node.Rank : remaining / node.Cost;
                int apply = Math.Min(node.Rank, Math.Max(0, affordable));
                _kept[node.Id] = apply;
                remaining -= apply * node.Cost;
                keptPoints += apply * node.Cost;
                if (apply != node.Rank)
                {
                    trimmed = true;
                }
            }

            if (!trimmed)
            {
                return;
            }

            _keys.Clear();
            foreach (DictionaryEntry entry in ranks)
            {
                if (entry.Key is string id)
                {
                    _keys.Add(id);
                }
            }

            object cache = _buildCache.Invoke(null, new object[] { _keys, _lookup });
            _cacheProp.SetValue(runtime, cache, null);
            _sync.Invoke(null, new object[] { runtime });

            if (Plugin.EnableAutoTrim.Value)
            {
                TrimRanksPersistently(runtime, ranks, cap, keptPoints);
            }
        }

        private static void TrimRanksPersistently(object runtime, IDictionary ranks, int cap, int keptPoints)
        {
            if (_inTrim)
            {
                return;
            }

            _keys.Clear();
            foreach (DictionaryEntry entry in ranks)
            {
                string id = entry.Key as string;
                int rank = entry.Value is int value ? value : 0;
                if (string.IsNullOrEmpty(id) || rank <= 0)
                {
                    continue;
                }

                _kept.TryGetValue(id, out int keep);
                if (keep >= rank)
                {
                    continue;
                }

                _keys.Add(id);
            }

            if (_keys.Count == 0)
            {
                return;
            }

            _inTrim = true;
            try
            {
                for (int i = 0; i < _keys.Count; i++)
                {
                    string id = _keys[i];
                    _kept.TryGetValue(id, out int keep);
                    if (keep > 0)
                    {
                        ranks[id] = keep;
                    }
                    else
                    {
                        ranks.Remove(id);
                    }
                }

                _isDirty.SetValue(runtime, true, null);
                _cacheVersion?.SetValue(runtime, _cacheVersionInt(runtime) + 1, null);

                if (_commitAndSave != null)
                {
                    _commitAndSave.Invoke(null, new object[] { runtime });
                }
                else if (_rebuild != null)
                {
                    _rebuild.Invoke(null, new object[] { runtime });
                    _sync.Invoke(null, new object[] { runtime });
                }

                Player trimmed = _playerProp.GetValue(runtime, null) as Player;
                if (trimmed != null)
                {
                    InvalidateHintCache(trimmed);
                }
            }
            finally
            {
                _inTrim = false;
                _keys.Clear();
            }
        }

        static int _cacheVersionInt(object runtime)
        {
            if (_cacheVersion == null)
            {
                return 0;
            }

            object value = _cacheVersion.GetValue(runtime, null);
            return value is int i ? i : 0;
        }

        static object _tryGetOne(string id)
        {
            _tryGetArgs[0] = id;
            _tryGetArgs[1] = null;
            if (!(bool)_tryGet.Invoke(null, _tryGetArgs))
            {
                _tryGetArgs[0] = null;
                return null;
            }

            object def = _tryGetArgs[1];
            _tryGetArgs[0] = null;
            _tryGetArgs[1] = null;
            return def;
        }

        private static int Cost(int tier)
        {
            if (tier == Minor) return 1;
            if (tier == Mid) return 2;
            if (tier == Keystone) return 3;
            return 3;
        }

        private static bool EnsureReflection()
        {
            if (_reflected)
            {
                return !_reflectFailed;
            }

            _reflected = true;
            Type registry = TT.Type("Core.TalentRegistry");
            Type definition = TT.Type("Core.TalentDefinition");
            Type rebuild = TT.Type("Core.TalentRebuildService");
            Type runtime = TT.Type("Core.TalentRuntime");
            Type service = TT.Type("Core.TalentRuntimeService");
            Type passives = TT.Type("Core.TalentPassivesService");
            _tryGet = AccessTools.DeclaredMethod(registry, "TryGet", new[] { typeof(string), definition.MakeByRefType() });
            _buildCache = AccessTools.DeclaredMethod(rebuild, "BuildCache");
            _rebuild = AccessTools.DeclaredMethod(rebuild, "Rebuild", new[] { runtime });
            _commitAndSave = AccessTools.DeclaredMethod(service, "CommitAndSave", new[] { runtime });
            _cacheVersion = AccessTools.DeclaredProperty(runtime, "CacheVersion");
            _sync = AccessTools.DeclaredMethod(passives, "SyncToPlayer", new[] { runtime });
            _getRuntime = AccessTools.DeclaredMethod(service, "Get", new[] { typeof(Player) });
            _runtimes = AccessTools.DeclaredField(service, "_runtimes");
            _isDirty = AccessTools.DeclaredProperty(runtime, "IsDirty");
            _playerProp = AccessTools.DeclaredProperty(runtime, "Player");
            _stateProp = AccessTools.DeclaredProperty(runtime, "State");
            _cacheProp = AccessTools.DeclaredProperty(runtime, "Cache");
            _ranksProp = AccessTools.DeclaredProperty(TT.Type("Core.TalentState"), "Ranks");
            _ringProp = AccessTools.DeclaredProperty(definition, "Ring");
            _tierProp = AccessTools.DeclaredProperty(definition, "Tier");
            _reflectFailed = _tryGet == null || _buildCache == null || _sync == null || _getRuntime == null
                || _runtimes == null || _isDirty == null || _playerProp == null || _stateProp == null
                || _cacheProp == null || _ranksProp == null || _ringProp == null || _tierProp == null;

            return !_reflectFailed;
        }

        private struct Node
        {
            public Node(string id, int ring, int cost, int rank)
            {
                Id = id;
                Ring = ring;
                Cost = cost;
                Rank = rank;
            }

            public string Id;
            public int Ring;
            public int Cost;
            public int Rank;
        }
    }

    [HarmonyPatch(typeof(SEMan), nameof(SEMan.ModifyTimedBlockBonus))]
    [HarmonyPriority(Priority.Last)]
    internal static class ParryScalePatch
    {
        private static void Postfix(ref float timedBlockBonus)
        {
            Plugin.ScaleTimedBlockBonus(ref timedBlockBonus);
        }
    }
}
