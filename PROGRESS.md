# TalentPace 1.4.12 (2026-12-01) — drop Spendable line; Builds dialogs on top
**Goal:** Remove `Points Spendable now` (budget total, not remaining). Keep Builds Save/rename/confirm windows above the cap hint.
**Cause:** Line used `GetTotalPoints`. Save-tree `ValheimTextDialog` is not `IsBuildsPanelOpen`, so overlay stayed up at order +20.
**Fix:** Hint no longer prints Spendable. Overlay hides on text dialog / confirm; existing canvases sort above overlay.
**Build:** 0 W 0 E. `D:\AI-Agent-Projects\cjaycraft\Cjayride.TalentPace\bin\Release\net481\Cjayride.TalentPace.dll` v1.4.12.0
