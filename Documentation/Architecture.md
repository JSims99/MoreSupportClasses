# Architecture

The SDK project imports `../tModLoader.targets`. Its imported tML targets supply .NET 8, C# 12, references and post-build packaging. `MoreSupportClasses.cs` routes incoming mod packets to `AbilityPackets.Handle`. Paths below are relative to the mod root.

## Follow a cast

1. `Content/Priest/Souls/PriestSoul.cs` registers the class and bonuses on equip. `Common/Players/SupportPlayer.cs` resets effects each update and applies Holy damage after equipment. `Common/Damage` defines Holy.
2. `Common/Input/Keybinds.cs` passes local input to `Common/Abilities/Loadout.cs`. The player saves four IDs under `SupportLoadoutV1`. Reassigning an existing ability swaps slots. Loading rejects malformed lengths and clears duplicate or unknown IDs. A physical slot maps through the catalog to a legacy ability code.
3. `Common/Targeting/Resolution.cs` prefers Alt self-cast, then persistent selection, then hover, then self. An invalid selected lookup clears selection and returns no target for that cast. Hover chooses the closest center among hitboxes under the mouse, including NPCs and other players. Dedicated servers skip mouse targeting.
4. `Common/Abilities/System.cs` dispatches single-player casts locally. Multiplayer sends the mapped code and target to `Common/Networking/AbilityPackets.cs`. The server checks sender, Priest status, player life tokens and request spacing before dispatch. The six-tick request guard limits traffic. It does not define gameplay cooldowns.
5. Both paths call the Priest ability definitions. Shared validation checks recipient eligibility before squared center distance. `Common/Entities/EntityInfo.cs` requires positive health and an available player or friendly NPC. Two hostile players are enemies unless they share a nonzero team. Party membership alone does not decide eligibility.

## State and ownership

| System | Implementation |
|---|---|
| Healing | `Common/Healing/System.cs` calculates and applies healing. The server sends approved player healing to the owner, which clamps to missing HP and synchronizes life. NPC healing runs on the server in multiplayer. |
| Timed healing | `Common/Healing/OverTime.cs` schedules pulses in single-player or on the server. Clients receive remaining-healing predictions for display. |
| Shields | `Common/Shielding/Collection.cs` orders effects by expiry and tracks capacity and remaining absorption. Player and NPC damage hooks cover direct hits, regeneration damage and combat text. Multiplayer interception runs on the owning client for players and the server for NPCs. `ShieldPackets.cs` synchronizes state for observers. |
| Lifetimes | `Common/Entities/Lifecycle.cs` invalidates effects and selection on player life transitions and NPC spawn or kill. `ConnectionState.cs` tracks player lives. Verify slot reuse and late packets at runtime. |
| Party | `Common/Networking/PartyPackets.cs` handles invitations, rosters and role labels. `BossTargets.cs` tracks boss targeting counts. Roles are separate from equipped classes. |
| Presentation | `Common/UI` draws the party window, hotbar, target glow and combat text. Client-side `UIConfig` and `UIOptions` handle layout, colors, accessibility and migration from legacy MSC_UI.json. Character loadouts persist separately. |

See [Testing](Testing.md) for runtime checks. Hook installation and network consistency require live verification.
