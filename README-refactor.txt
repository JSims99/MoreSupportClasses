Step 33.20.3 — Shared entity and targeting logic
Baseline: tested Step 33.20.2 ZIP.

Changed files:
Common/Abilities/Healing.cs
Common/Abilities/Shielding.cs
Common/Entities/EntityInfo.cs
Common/Healing/OverTime.cs
Common/Healing/System.cs
Common/Shielding/System.cs
Common/Targeting/Resolution.cs
Common/Targeting/Selection.cs
Common/Targeting/System.cs
Common/UI/Party/Window.cs
Common/UI/TargetGlow.cs

Centralized health reads, recipient eligibility, slot lookup and PvP relationships. Healing abilities now reject invalid/hostile targets before checking range. Dedicated servers skip mouse targeting. Hover and selection priority unchanged. No shield hooks, effect timings, item names or assets changed. Entity slot reuse and network authority remain future work.

Build and test in tModLoader; no compiler available in this environment.
