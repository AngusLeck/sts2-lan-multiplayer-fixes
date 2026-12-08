# Slay the Spire 2 LAN Multiplayer: fixes

A patched build of [kmyuhkyuk's SlayTheSpire2.LAN.Multiplayer](https://github.com/kmyuhkyuk/SlayTheSpire2.LAN.Multiplayer) mod (Steam Workshop item 3823079996), based on Workshop version 1.11.0. It fixes four problems:

| Problem | Cause | Fix |
| --- | --- | --- |
| Blitz, Dread and Daily missing, Ascension back to 0, run history gone after enabling the mod | A game bug: the first modded launch copies your saves into a separate `modded/` profile on disk only. The next Steam Cloud sync sees those files aren't in the cloud and deletes them, leaving a blank profile. | Right after cloud sync, the mod copies your real progress, prefs and run history into the modded profile, writing progress through the game's save store so it reaches Steam Cloud and survives later syncs. It runs once per profile, only when the modded profile has less playtime, and keeps the replaced file as `progress.save.pre-lan-restore`. Dread is also force-enabled alongside Daily, Blitz and Custom. |
| Pasting an IPv6 address such as `[2403:5813::1]:33771` fails | `IPAddress.TryParse` accepts the bracketed form but drops the port, so the whole string, brackets and port included, was handed to ENet (`[…]:33771:33771`). | Accepts `1.2.3.4`, `1.2.3.4:port`, `2403::1`, `[2403::1]`, `[2403::1]:port`, `host`, `host:port` and `http://host:port`, and passes ENet a bare address. |
| LAN games never show up on a phone hotspot | Many carriers run IPv6-only mobile networks. On those hotspots a Mac's only IPv4 address is the `192.0.0.2/32` CLAT shim, so IPv4 broadcast just reaches yourself. | Discovery now also searches over IPv6 link-local multicast (`ff02::1`), which every IPv6 network carries. |
| LAN games don't show up on networks that block broadcast | Some routers and access points drop broadcast between clients. | Small IPv4 subnets (/23 and smaller) also get a direct unicast query to each address. |

Hosts now answer discovery with every address a peer can reach, and the joining game picks one on its own subnet. Older clients still get the old answer format, but discovery over IPv6 only works when **both** players run this build.

## Install (macOS)

Both players need this build. Subscribe to the original mod on the Steam Workshop first, so the game knows about it, then:

1. Quit Slay the Spire 2.
2. Either download `sts2-lan-fix.zip` from [Releases](../../releases), unzip it, and run `./install.sh`, or clone this repo and run `./install.sh`, which builds from source (needs the [.NET 9 SDK](https://dotnet.microsoft.com/download)).
3. Start the game. The log (`~/Library/Application Support/SlayTheSpire2/logs/godot.log`) should show `[LAN] Restored modded profile 1` the first time, if your modded profile had been wiped.

`install.sh` copies the build over the Workshop files and keeps the originals in `original-workshop-files/`. `./install.sh --restore` puts them back. Steam replaces the files whenever the original author publishes an update, so re-run `install.sh` after that (or switch to the official version if it includes these fixes).

Windows and Linux: build with `dotnet build -c Release -p:GameDir=<folder containing sts2.dll>` and copy the DLL, `package/SlayTheSpire2.LAN.Multiplayer.pck` and `package/mod_manifest.json` into the Workshop folder (`steamapps/workshop/content/2868840/3823079996`). Only macOS has been tested.

## Joining

- **Discovery:** host a LAN game on one machine. It appears in the other machine's join list within a couple of seconds.
- **By address:** type or paste the host's address into the LAN IP box, including IPv6 addresses copied from the host screen.

If the host doesn't appear in the list, look for `Searching for LAN games via …` on the joining machine and `Answered a LAN game search from …` on the host in `godot.log`. On macOS, the firewall must allow incoming connections for Slay the Spire 2. The game asks the first time you host.

## Source

This is the 1.11.0 Workshop DLL decompiled with [ILSpy](https://github.com/icsharpcode/ILSpy), because the original repository's public source stops at 1.6.3. The git history has three commits: the raw decompile, the changes needed to make it build, then the fixes, so `git diff HEAD~1` shows exactly what changed. The Godot source-generated members are present as decompiled code, so the project builds without the Godot source generators.

`package/SlayTheSpire2.LAN.Multiplayer.pck` is the original mod's resource pack (localization strings and the mod image), unchanged.

The build references the game's own assemblies (`sts2.dll`, `GodotSharp.dll`, `0Harmony.dll`, `Steamworks.NET.dll`) from your install. The default `GameDir` is the macOS Steam location. None of the game's files are in this repo.

## Credits and license

The original mod is by [kmyuhkyuk](https://github.com/kmyuhkyuk), licensed under the GNU GPL v3. This modified version is also GPL v3 (see [LICENSE.txt](LICENSE.txt)). It is not affiliated with Mega Crit or with the original author.
