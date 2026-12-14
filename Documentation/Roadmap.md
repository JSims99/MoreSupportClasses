# Roadmap and issue map

[GitHub issues](https://github.com/JSims99/MoreSupportClasses/issues) reviewed 2026-12-14. Issues #1–21 were open. These are source relationships, not completion decisions or a proposed class release order. No issue or board edits were made.

| Issue | Current evidence |
|---|---|
| #1 Class types, #2 Priest | `SupportPlayer` registers classes and Priest Soul enables the [implemented Priest kit](ClassDesigns.md). Full issue acceptance remains unverified. |
| #3 Paladin, #4 Shaman, #5 Medic, #6 Cleric | Medic has an enum placeholder. No playable implementations found for these four. |
| #7 Swarm Surgeon, #8 Hardlight Paragon, #9 Alchemist, #10 Dark Occultist, #11 Life Druid, #12 Ensanguinator | Issue requests only. No corresponding class implementations found. |
| #13 Ability targeting, #19 target highlighting | Target resolution, persistent party selection and target glow exist. Verify eligibility and visual behavior separately. |
| #14 Class UI, #21 configuration | Hotbar, party window, settings and client config exist. Test persistence and layout. |
| #15 Armor, #16 weapons | No class armor implementation found. Testing items do not demonstrate a complete equipment set. |
| #17 Accessories, #18 abilities, #20 crafting and stations | Priest Soul, its anvil recipe and three active Priest abilities provide partial coverage. |

## Proposed next checks

1. Run the [single-player and multiplayer checks](Testing.md) against the packaged baseline. Include loadout persistence, entity reuse and shield hooks.
2. Compare observed behavior with the original issue descriptions and board tasks before proposing status changes. Record gaps without inferring acceptance from file names.
3. Use [performance comparisons](Performance.md) if a repeatable slowdown appears. Decide feature scope separately with the project owner.
