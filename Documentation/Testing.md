# Build, debugging and testing

## Build from the mod root

Open the folder containing `MoreSupportClasses.csproj`. The parent ModSources directory must supply `tModLoader.targets` pointing to the local installation. Keep that file outside Git.

| VS Code task | Terminal equivalent | Purpose |
|---|---|---|
| MSC: Build and package | `dotnet build MoreSupportClasses.csproj` | Default build (Ctrl+Shift+B). Restores, builds Debug and packages the mod into the local tModLoader environment. |
| MSC: Compile only | `dotnet build MoreSupportClasses.csproj --no-restore -t:Compile` | Run after restore for C# diagnostics without replacing the installed package. |

Use **Terminal → Run Task** for either task. Check terminal output for packaging errors even if Problems is empty. If TML003 occurs, save your game and close tModLoader or disable the mod before repackaging. A successful compile alone does not update the playable mod.

## Attach the debugger

The existing [launch profiles](../Properties/launchSettings.json) resolve through MSBuild to `dotnet tModLoader.dll` (Terraria) and `dotnet tModLoader.dll -server` (TerrariaServer), both in the tModLoader installation directory. They use MSBuild variables. The portable VS Code configuration attaches to a running process so it needs no local Steam path.

1. Build and package in Debug. Start the client normally or run the server from its installation folder. Enable MSC and use a disposable character and world.
2. With the VS Code C# extension installed, select **Run and Debug → MSC: Attach to tModLoader client or server** and press F5. Pick the process running tModLoader.dll. Look for `-server` to distinguish a dedicated server from a client or build process.
3. Break in `AbilityLoadoutPlayer.Activate` for local input or `AbilityPackets.HandleCast` for multiplayer server requests. Cast while attached. Pausing a server can disrupt clients.
4. If a breakpoint stays hollow, confirm the process, mod version and matching Debug DLL/PDB in `bin/Debug/net8.0`. Check the Debug Console for symbol loading. Rebuild and reload before retrying. Live binding has not been verified.

## Retrieve logs

From the workspace in PowerShell, resolve the installation with the imported targets. This installation has a `tModLoader-Logs` folder with client, server, launch, environment and archived logs.

```powershell
$install = dotnet msbuild MoreSupportClasses.csproj -getProperty:tMLSteamPath
$logs = Join-Path $install 'tModLoader-Logs'
Get-ChildItem $logs -File | Sort-Object LastWriteTime -Descending
Get-Content (Join-Path $logs 'client.log') -Tail 100
Get-Content (Join-Path $logs 'server.log') -Tail 100
```

Check timestamps and collect the relevant session before restarting. Look for MoreSupportClasses, Shielding, exceptions and hook counts. Check `Launch.log` for startup failures and `Old` for earlier sessions. Collect remote server logs on that host. Share only redacted excerpts with timestamps. Remove account names, paths, addresses and identifiers. Keep dumps and logs outside Git.

## Chat commands

[Command source](../Common/Debug). Only `/classdebug` lacks a single-player restriction. The other three change test state or inspect it in single-player.

| Command | Effect |
|---|---|
| `/classdebug` | Reports Priest activation, bonuses and example calculations from base 100. |
| `/healthdebug 50` or `/healthdebug max` | Sets the living caller's HP. Numeric range is 1 through current maximum. |
| `/shielddebug` or `/shielddebug 10` | Shows resolved target shield and capacity. A positive amount consumes absorption and reports overflow without applying the remainder to HP. |
| `/debuffdebug list`, `/debuffdebug poison 5`, `/debuffdebug clear` | Lists, applies or clears test debuffs on a friendly target. Names are fire, poison, venom, frostburn, cursed, bleeding and ichor. Duration defaults to 10 seconds, range 1–3600. |

## Suggested single-player checks (pending)

1. Compare `/classdebug` before and after equipping [Priest Soul](ClassDesigns.md). Verify bonuses disappear when unequipped. Check bindings in Controls.
2. Set HP to 50, hold Alt and use Lesser Heal. Expect up to 53 HP with only Priest Soul, capped at max. Repeat at full health for feedback. Reduce HP again and observe Benediction over ten pulses. Account for natural regeneration.
3. Clear selection with X and move the cursor off entities. Cast Sanctom, inspect the shield, consume 10 with the debug command and compare remaining absorption. Repeat without damage and check expiry after 15 seconds. Separately test a real hit and brief poison, then clear test debuffs. Compare HP, shield and combat text.
4. Select a friendly NPC from the party window. Check selection over hover, Alt override, X clearing, an enemy rejection and a selected target beyond 400 pixels. Edit the hotbar with inventory open, swap abilities and verify assignments after rejoining. Check UI settings after reload.

## Suggested multiplayer checks (pending)

1. Run a dedicated server and two clients with matching mod builds. Equip Priest Soul on A. Invite B, accept, set roles and compare party rows. Use ordinary gameplay to lower B's HP.
2. A selects B within range and casts each ability separately. Compare B's actual HP and shields to A's display, including predictions, absorption and expiry. Watch both logs for duplicate effects. Repeat with a friendly NPC.
3. Test out-of-range casts and opposing PvP teams with both players hostile. Expect no support effect. Confirm Alt still targets A.
4. Disconnect or respawn B with active effects, then rejoin. Check stale selection, life state, roster and shield or prediction leftovers. Repeat with a late join and an NPC replacement if possible.

Record each result as pass, fail or untested with versions, commit, mode, reproduction steps and relevant log lines. See [development progress](DevelopmentProgress.md) for actual results.
