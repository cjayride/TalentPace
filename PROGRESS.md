# TalentPace 1.4.15 (2026-12-03) — SR level-up fanfare

**Goal:** Ding sound + sparkle VFX when SkillsReworked Level increases from XP; one config toggle under `[Skills Reworked UI]`, default on.

**Implementation:** `SkillsLevelUpFanfare.cs` patches `LevelProgressionService.AddXp` postfix (silent SR type resolve). Embedded `ding.wav`; `fx_GP_Activation` at player head (fallback `vfx_RockDestroyed`). Local player only.

**Build:** succeeded. `D:\AI-Agent-Projects\cjaycraft\Cjayride.TalentPace\bin\Release\net481\Cjayride.TalentPace.dll` v1.4.15.0