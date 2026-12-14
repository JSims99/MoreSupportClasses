# Performance

Source observations for the import baseline. No frame times, allocations or traffic rates were measured. Build duration does not measure gameplay performance.

| Path | Work to watch | Suggested comparison |
|---|---|---|
| `Common/Targeting/System.cs` | Each active client update scans NPC and player slots, testing hitboxes before comparing squared distances. Dedicated servers and menus skip this. | Same location with few entities and a crowded area. |
| `Common/UI/Party/Window.cs` | Roster and NPC filtering, visible row drawing and player debuff counts. | Same scene with party display hidden and visible, then vary visible rows. |
| `Common/Healing/OverTime.cs` | Each simulation update walks active effects. Dirty recipients are grouped for prediction updates. Remaining-healing queries can scan effects again. | One Benediction versus overlapping effects on one and several recipients. |
| `Common/Shielding/Collection.cs` | Expiry-ordered list with cached totals. Insertion and removing the first effect can shift entries. | Single shield versus stacked effects expiring or absorbing in succession. |
| `Common/Networking/BossTargets.cs` | Outside multiplayer clients, checks active NPCs every 15 ticks. Server broadcasts changes and refreshes every 120 ticks. | Stable boss target versus repeated target changes. |

## Proposed measurement procedure

Use the same build, world, zoom, resolution, mod list and player count. Warm up first. Observe a quiet minute and a matched minute with one variable changed. Repeat each case and record client FPS, noticeable stalls and reproduction steps. For multiplayer, distinguish client rendering issues from delayed server updates. Record CPU, allocations or packet counts only when measured with available local tools. Avoid timing runs while stopped at breakpoints.

Keep raw captures local. Summarize repeatable differences before proposing an optimization.
