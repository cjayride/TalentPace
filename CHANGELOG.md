# 1.4.18 (release)

- Talent window **Hit Neutrals** (off by default; F1 `Hit neutrals`). Talent auras/procs skip un-aggravated neutrals (Mistlands Dvergr) and tames. Weapon attacks unchanged. Turn it on if you want Immolation etc. to hit them.

# 1.4.17 (release)

- **Rebirth resets the Talent Tree.** SkillsReworked Rebirth now clears talent ranks (points refund to the new level budget). Haldor shard cap keys stay. F1: `Reset Talent Tree on Rebirth` (default on).

# 1.4.16 (release)

- **Haldor shard sell:** only the **selected talent shard** is sold. Boss trophies in the same inventory are no longer eaten by vanilla “first valuable item” / Traders Extended sell-list in the same click.
- **Shard tooltips:** `HBC_Shard_*` descriptions are written from live Talent Pace config (cap + coins) on ObjectDB load and when those F1 keys change. Wacky YAML can stay stale; the in-game card matches config.

# 1.4.15 (release)

- **SkillsReworked level-up notice:** custom **ding** + sparkle **VFX** when Level rises from XP (`Play level up sound and VFX`, default on).
- **Yell chat:** optional shout line `has reached level N!` via `Terminal.AddString` shout path (`Yell in chat on level up`, default on; lowercase with **SeneaLHudLayout**).
- **Talent points per level:** `[Caps]` **Talent points per level** (default **1**) sets Talent Tree `PointsPerLevel` on load so earned points match SR Level (see 1.4.7 fix notes).
- Fanfare **test button** on Talent Tree hidden by default (`Show level up fanfare test button`).
- **Config defaults (CJAYCRAFT pack alignment):** HBC shard rewards enabled (`HBC_Shard_*`; F1 sections still `[EVA Surtr shards]` / `[MLZ heroic shards]`); star kill XP +5%/star; TalentTree effect scaling on (move 1, damage 0.5); vanilla boss HP scale on at 1.5×.

# 1.4.29

- **8th vanilla boss:** `defeated_frozenking_p3` (Frozen King) counts for vanilla cap bonus. Local key list is used even when SkillsReworked `GetDefeatedBossCount` still stops at 7.
- **SkillsReworked:** shout posts through `Terminal.AddString(title, text, Shout, false)` — the 4-arg method SeneaLHudLayout patches for lowercase. 1.4.28 looked on `Chat` and found no method.

# 1.4.28

- **SkillsReworked:** level-up yell uses `Chat.AddString(name, text, Shout)` so **SeneaLHudLayout** shout lowercase / colour rules apply (not the raw one-string shortcut).

# 1.4.27

- **SkillsReworked:** level-up yell text stays lowercase (`has reached level N!`); removed our ALL CAPS formatting.

# 1.4.26

- **SkillsReworked:** fanfare test no longer skips chat when VFX mute hits reflection ambiguity; chat refresh forces the window open after `AddString`.

# 1.4.25

- **SkillsReworked:** level-up yell writes the chat buffer with `AddString` and unhides the chat window (does not use `SendText` / `OnNewChatMessage`).

# 1.4.28

- **Talent caps (pack defaults):** base cap 100; +1 talent every 5 levels (10-level milestone off); vanilla boss cap +10; MLZ heroics 10/10/10/16/16; EVA Mist+Ash +16, Jotunn +32.
- **Party share XP:** beyond the level gap, shared XP is heavily diminished (home-biome tier + SkillsReworked zone scaling) instead of zero (`Diminish over-gap party share`, `Over gap minimum share fraction`).

# 1.4.24

- **Party share XP:** optional gate on SkillsReworked group/party kill XP — recipients only get share when within `Max level gap for party share` levels of the killer (`Limit party share by level gap`, default on, gap 15).

# 1.4.23

- **SkillsReworked:** level-up yell now posts to chat via `Chat.OnNewChatMessage` (local chat log + floating shout) instead of `SendText` only; SR level lookup uses API/skill fallbacks so the message is not skipped.

# 1.4.22

- **SkillsReworked:** removed on-screen level-up banners; optional **/y shout** in chat: `<name> has reached level N!` (`Yell in chat on level up`, default on).

# 1.4.21

- **SkillsReworked:** level-up text uses a **Tally-style centred TMP banner** (removed in 1.4.22).

# 1.4.20

- **SkillsReworked:** optional **center banner** on level-up (superseded by 1.4.21 Tally-style UI).

# 1.4.19

- **SkillsReworked level fanfare:** VFX uses the player’s vanilla **skill level-up** EffectList (visible sparkles) plus a golden potion burst at the torso; ZSFX is blocked while spawning so only the custom ding is heard.

# 1.4.18

- **SkillsReworked level fanfare:** golden **health-potion** burst VFX (`vfx_Potion_health_medium`, with fallbacks); all ZSFX / AudioSource on that burst is muted so only the custom **ding** plays.

# 1.4.17

- **SkillsReworked (dev):** fanfare test button moved to the **Talent Tree** window (`Test SR level ding / VFX`; removed from the SR skills panel).

# 1.4.16

- **SkillsReworked (dev):** temporary test button on the skills window (superseded by 1.4.17).

# 1.4.15 (dev iterations)

- **SkillsReworked:** optional level-up **ding** and **sparkle** on the local player when SkillsReworked Level increases from XP. One setting under `[Skills Reworked UI]`, on by default. (Shipped as release **1.4.15** above.)

# 1.4.14

- Thunderstore dependency: **ValheimModding-Jotunn-2.30.3**.
- Heroic shard item ids are now `HBC_Shard_*` (MistQueen / AshDemon / DeepJotunn / Frigga / Balder / Kraken / Surtr / AshQueen). Old `Cjayride_MLZShard_*` / `Cjayride_EvaSurtr_*` still sell for the same rewards.

# 1.4.13

- **Vanilla boss HP:** optional multiplier on Eikthyr–Fader max health after CL&LC scaling (pack default **1.5**, bosses only — not adds).
- HeroicBossCreatures: shard item ids (`Cjayride_MLZShard_*`, `Cjayride_EvaSurtr_*`) are unchanged; no Talent Pace code change.

# 1.4.12

- Removed **Points Spendable now** from the talent window hint (it showed the budget total, not remaining points).
- Builds sub-windows (Save tree / rename / confirm) stay above the cap hint: overlay hides while those dialogs are open and their canvases sort above it.

# 1.4.11

- **Level milestones:** extra talent points every **5** levels (**+2**, so that level grants **3**) and every **10** levels (**+4**, so that level grants **5**). A 10-level hit does not also add the 5-level bonus. Config in `[Caps]`. Retroactive. Raise `Base talent cap` if you want to spend the extras (160 at level 100 with defaults).

# 1.4.10

- **Spend budget:** first-sale **EVA** and **MLZ** shard cap bonuses now add to earned/spendable the same as they do for **Points Allowed** (vanilla +3/boss already included via shared progression bonus).

# 1.4.9

- **Boss-tier caps off:** `Cap bonus per vanilla boss` now adds to **earn/spend budget** as well as **Points Allowed** (+3 each by default), so e.g. level 71 + 6 bosses = 89 spendable.

# 1.4.8

- **Shard coin defaults (CJAYCRAFT):** EVA Mist/Ash/Jotunn ×3 (1500 / 3000 / 15000); MLZ heroic shards ×2 (800 / 1000 / 1500 / 2000 / 3000).

# 1.4.7

- **FIX:** **Points Earned** no longer stuck high (e.g. 142 at level 71): sets Talent Tree `PointsPerLevel` from config (default **1**), clears stale `BonusPoints` every server spawn, and only completes budget migration v2 when Talent Tree save APIs are ready.

# 1.4.6

- **Default heroic cap bonuses (CJAYCRAFT):** EVA Mist/Ash +8, Jotunn +16; MLZ Frigga/Balder +5, Kraken +6, Surtr/Ash Queen +8. Vanilla boss cap +3 unchanged.

# 1.4.5

- **Vanilla bosses raise cap, not earned:** disables Talent Tree +5 per boss earned; optional `Cap bonus per vanilla boss` (default 3) adds to **Points Allowed** when boss-tier caps are off.
- **Heroic cap tuning (CJAYCRAFT defaults):** EVA Mist/Ash +6, Jotunn +13 cap (not bonus points); MLZ Frigga/Balder +4, Kraken +5, Surtr/Ash Queen +6.
- **Migration v2 on spawn (server):** Jotunn old point key → cap key, clear stale Talent Tree bonus points, trim over-cap talents, refund over-budget Active Skills.

# 1.4.4

- **Boss-tier caps optional:** `Enable boss-tier caps` (default on for standalone). When off, skip Eikthyr–Fader gating — spend up to `Base talent cap` (100) from leveling. Heroic/EVA shard sales still raise that cap permanently; Prestige not required. Talent window hides Next Unlock / Current Progress in that mode.

# 1.4.3

- **SkillsReworked:** if a config cut leaves a player with **more spent Active Skill points than the new budget**, Talent Pace **refunds those Active Skills** (same idea as talent over-cap). **No** Rebirth cost, **no** talent-tree wipe, **no** Level/Prestige change. Optional skills-window button if auto refund is off.

# 1.4.2

- **FIX:** Talent window stats match the unspent counter on Talent Tree 3.0 — **Points Spent** / **Points Left** use the same budget as the game (includes unconfirmed draft picks). Shows **Reserved (unconfirmed picks)** when draft points are holding budget.

# 1.4.1

- **FIX:** SkillsReworked integration no longer spams HarmonyX warnings at load (`ItemCostService`, `ItemCosts.DisplayName`). Rebirth cost hints use silent reflection; pack SkillsReworked item names resolve via `M2Core.Content.ItemCosts.DisplayName`.

# 1.4.0

- **Talent Tree 3.0** dependency (`M2Valheim-TalentTree-3.0.0`). Cap line, Talent Effects, and Shardstone Effects buttons work with the 3.x window (Stats/Builds panels stay clickable).
- **MLZ heroic shards** section in default BepInEx cfg when generated fresh (pack still opts in via config).

# 1.3.22

- **FIX:** Cap description and Talent/Shardstone toggles were never drawn: 1.3.21 hid the overlay whenever the Builds/Stats *objects* existed (even while closed). Overlay stays on unless Stats/Builds is actually open. Logs restored so a missed Talent Tree hook is visible.

# 1.3.21

- **FIX:** Talent Tree cap text + Talent/Shardstone buttons show again (full-window overlay, not a clipped top-left band). Overlay no longer adds a Canvas on the Stats panel (that stopped Stats from opening). While **Stats** or **Builds** is open, the cap overlay hides so those panels are not covered.

# 1.3.20

- **MLZ heroic talent shards** (pack opt-in): `Cjayride_MLZShard_*` from MonsterLabZ heroics — sell to Haldor for +cap once per character (config per boss) and coins every sale. F1 `[MLZ heroic shards]`. Works like EVA Surtr shards.

# 1.3.19

- **FIX:** Talent Tree 2.3.x window UI — the cap hint strip is a top-left band (does not cover the header Stats button or unspent counter). Stats panel stays on Talent Tree’s layout parent; when open it sorts above the hint. Hooks `ApplyZOrder` so pan/zoom does not slip panels under the tree. Fallback anchor if `PointsText` moves.

# 1.3.18

- **FIX:** Valheim 1.0.30 — gating Talent Effects no longer logs a Harmony warning for `Patches.PlayerGetTotalFoodValuePatches.Prefix` (that hub is postfix-only). Food HP/stamina/Ironclad talent bonuses still respect the Talent Effects toggle.

# 1.3.16

- **UI:** Next unlock boss names — `The Elder` / `The Queen` (capitalized article), **Fader** without "the"; removed the `(removes all limits)` suffix on the last unlock line (uncap behavior unchanged).

# 1.3.15

- **FIX:** Temporary — skip Talent Tree item tooltip Prefixes so forge/inventory show real numbers: **block** (was 100-Blocking as orange), **weapon damage** (was 70% nerf cap as orange). Vanilla: orange = listed/base, yellow = your skill. Combat damage nerf unchanged. F1 `Tooltips` → **Restore vanilla item tooltips** (on by default). Off when Talent Tree fixes it.

# 1.3.14

- **SkillsReworked:** small **Rebirth cost** line under the Rebirth button on the skills window (reads server config: Level loss and/or items). Same cost is appended to the Yes/No confirm dialog. Hidden when the button says **Reset** (undoes pending spends, no Rebirth cost). Section `[Skills Reworked UI]` in config.

# 1.3.13

- **FIX:** Talent Effects / Shardstone Effects off no longer zeroes baseline weapon damage. The Talent Effects gate on Talent Tree's `Character.ApplyDamage` hub Prefix returned `false` when skipped, so Harmony skipped `Character.ApplyDamage` itself. Talent procs and shardstone skills stay gated; normal melee/weapon hits apply again.

# 1.3.12

- **FIX:** Talent Effects off now also gates **Bulwark Immolation** (and the rest of the Talent Tree `Player.Update` hub: Warden, Shield Charge, Battle Hardened, explosive-shot toggle, passives heartbeat) plus block-attack talent procs. Immolation was still lighting nearby creatures because it ticks on player update, not on `Character.Damage`.

# 1.3.11

- **FIX:** Talent / shardstone buttons now toggle immediately (text, color, config), show a center confirmation (`Talent effects disabled` / `enabled`), and save the F1 keys. Clicks were registering but the overlay only redrew on a Talent Tree refresh, so the buttons looked dead.

# 1.3.10

- Talent / shardstone / free-respec buttons are **half as wide**, with smaller label text.
- **FIX:** the overlay canvas now has a GraphicRaycaster, and the Stats panel no longer sits on top of the buttons while it is hidden (that was eating clicks).

# 1.3.9

- **Talent / shardstone effect buttons** under the Current Progress line on the Talent Tree window. `Talent Effects [enabled/disabled]` turns all Talent Tree combat and aura effects off (taming-safe; on by default). If EpicLoot is installed, `Shardstone Effects [enabled/disabled]` turns socketed shardstone bonuses off and leaves item enchants alone (on by default). Same keys in F1: `Enable talent effects` / `Enable shardstone effects`.

# 1.3.8

- **Parry put back a little**: the `Parry effect scale` default is now **0.55** (was 0.35). The 1.1.3 nerf landed harder than intended; 0.55 sits between the nerf and unscaled parry — a 2x parry becomes 1.55x (was 1.35x, vanilla 2x) and 3.5x becomes 2.375x. Regular block armor and the parry timing window are unchanged, and the key still goes to 1 for full vanilla parry.

# 1.2.7

- **Fixed the cryptic text**: the window text goes back to the game's own text rendering (the plain Unity text + the Talent Tree window's AveriaSansLibre font) that displayed correctly from the very first version. The `Valheim-AveriaSansLibre` TMP asset is a fallback atlas (CJK/emoji) and rendered plain letters as garbage — it is no longer used for this text at all.
- The text now **starts below the unspent points number** (its top is the bottom edge of the counter, not the top), left-aligned as before.
- Free respec button uses the same window font.

# 1.2.6

- **Fixed the unreadable text**: every line of the progress text is now its **own text row placed by its own math** — the lines can no longer stack on one baseline, no matter what the font reports. (The single text block relied on the font's line spacing; Valheim's `Valheim-AveriaSansLibre` is a fallback-style asset that can report zero line height, which mashed every line into one pile.)
- The font is now **validated before use**: it must contain the space and letter glyphs and report a real line height. If `Valheim-AveriaSansLibre` ever fails that check, the text falls back to the window's own font (with a line in the log saying so) instead of rendering unreadably.

# 1.2.5

- The talent window text moved **left, under the unspent-points counter** (it was centered under the title).
- The text now uses the game's own **Valheim-AveriaSansLibre** TMP font, with a black outline, larger size, and left-aligned lines — much easier to read.
- Rewritten for plain reading:
  `Current Progress: Bonemass` / `To Unlock Points: Kill Moder` / `Points Earned by XP: 47` / `Points Spent: 53` / `Points Allowed: 58` / `Kill Moder to Raise Limit to 72 Points`.
- The Free respec button sits under the text, left-aligned, label **Free respec (over talent limit)**.
- **Visibility hardened for SeneaL UI**: the text and the button live on their own canvas with `overrideSorting` at the window's sorting order **+1**, so SeneaL UI's own canvases (which use fixed orders in the 28000–32600 range) cannot bury them. The label and button are also clamped inside the window panel, so they can never be pushed off-screen by a resized window.

# 1.2.4

- **EVA shard rewards are off by default** (`Enable Haldor EVA surtr rewards` = false). The shard items only exist in the CJAYCRAFT modpack, which enables the feature in its own config; standalone installs no longer load the Haldor sell patch.
- **EVA Surtr shard prices are per boss, on every sale**: Svartalfar Queen (Mist) **500**, Hel Demon (Ash) **1000**, Jotunn (Deep) **5000** coins. One config key each; the flat first/repeat prices are gone.
- **Jotunn shard grants 15 talent points** on first sale per character (was 9). Mist / Ash shards still raise the talent limit by +9 each.
- **Auto trim over-cap nodes** (on by default): when a player has spent more talent points than the current cap allows, the outer nodes are removed from the tree and saved that way. Inner nodes are kept, points return when the cap rises, and the Free respec button still works.
- **The last boss removes all caps**: `Fader removes the cap` now defaults to **true**. `Queen removes the cap` is its own toggle (default false).
- Clearer Talent Tree window: current limit, points from level, points spent, and exactly how to unlock the next tier (kill the named boss, or sell the Jotunn shard for instant points).

# 1.2.3

- EVA Surtr shards at Haldor: first sale per boss type grants +9 talent limit (Mist/Ash) or +9 talent points (Deep). Repeat sales: 200 coins.

# 1.2.2

- Tighter caps mid/late (58 / 72 / 88 / 105 / 120) so over-leveled players cannot use their full talent budget until more bosses.

# 1.2.1

- Cap tiers for **the Queen** (165) and **the Fader** (200). No uncap unless `Queen or Fader removes the cap` is true.

# 1.2.0

- Point cap **on by default** with higher boss-tier limits (20 / 32 / 48 / 68 / 95 / 130).
- Talent window shows **multi-line cap details**: boss tier, level points, spent points, active limit, and next boss.
- **Free respec** button when spent points exceed the current cap (e.g. after a config change); no coin cost.

# 1.1.3

- Added a single **Parry effect scale** (default 0.35). It shrinks extra timed-block / parry power after other mods, so a 2x parry becomes 1.35x. Regular block armor and the parry window are unchanged.

# 1.1.2

- Re-checked against Valheim 1.0.21 (Unity 6000.0.75f1) with TalentTree 2.3.5 and BepInExPack 5.4.2360. The dedicated-server load of 1.1.1 already succeeded with zero failed plugins; this build keeps the same patch targets.
- Performance: the cap hint no longer Harmony-patches TalentWindow.Tick, so the talent window does not pay a postfix trampoline every frame. The line still updates on Refresh.
- Performance: remaining TypeByName scans at patch time now use the cached Talent Tree assembly. Boss-stage lookups are cached per player. Reflection invokes reuse argument arrays instead of allocating per call.

# 1.1.1

- Verified against the Unity 6 build of Valheim (6000.0.75f1). All patched game and Talent Tree (2.3.5) targets confirmed present in the installed assemblies.
- Fixed: the point cap could throw an internal error when trimming the Talent Tree cache, so the cap silently stopped applying. Tier values are now converted correctly.
- Fixed: the point cap no longer lifts itself for players who have only defeated Yagluth; it lifts on the Queen/Fader stage as intended.
- Performance: the Talent Tree window hint no longer rebuilds its label, layout, text, and colour every frame. It refreshes at most four times a second, and writes to the UI only when the text, colour, or layout actually changes.
- Performance: type lookups at startup now share a single cached assembly scan instead of scanning every loaded assembly twelve times.
- Performance: the damage-scaling path now reads the Talent Tree cache through bound delegates and reuses scratch collections, instead of reflection calls and fresh allocations per hit.
- Reduced allocations on the cap hint and cache-trim paths to cut per-open garbage collection pressure.

# 1.1.0

- Optional Talent Tree-only movement and damage scaling (off by default; scale keys default to 0.5). Point cap toggle lives under Caps and is off by default.
- BepInEx pack requirement is denikson-BepInExPack_Valheim-5.4.2360.

# 1.0.1

- The Talent Tree window shows the point cap and the boss that raises it. At the cap the line reads "Talent cap reached" and names the next boss.

# 1.0.0

- Boss-tier cap for Talent Tree points that apply. Outer nodes past the cap stay saved and turn back on after the next boss.
