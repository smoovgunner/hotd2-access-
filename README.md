# HOTD2 Access

Screen reader support and lock-on aiming for **THE HOUSE OF THE DEAD 2: Remake** (Steam), so blind players can play it with NVDA.

**Made and tested with the free demo.** The full game hasn't been tested yet.

It reads the menus, settings, popups and the Trunk, and adds a lock-on that keeps the crosshair on the most dangerous zombie while you fire. It never targets civilians, shoots thrown axes and barrels out of the air first, and can lock onto pickups, crates with items inside, and chains or locks. Speech stays quiet during play unless you ask. Controller only.

Built by Claude (Anthropic) together with **smoovgunner**, a blind player who tested it by ear.

## Download and install

Players: get the ready-made zip (BepInEx included) from this repository's Releases page. Unzip it, run `Install.bat`, and read `README.txt` for every control.

## What's in this repository

- `src/`: the mod's C# source (a BepInEx 5 Mono plugin).
- `package/`: the installer scripts and the player readme that ship in the release zip.

## Building

Requirements: .NET SDK 6 or newer, and the game installed with **BepInEx 5.4.23.2 (x64)**.

```
cd src
dotnet build -c Release
```

If the game isn't in the default Steam folder, add `-p:GameDir="D:\path\to\THE HOUSE OF THE DEAD 2 Remake"`.

Copy `bin\Release\net472\HotdAccess.dll` and NVDA's 64-bit `nvdaControllerClient.dll` into `BepInEx\plugins\HotdAccess\`.

## How it works

| File | What it does |
|---|---|
| `Plugin.cs` | Entry point and a self-restoring runner object; NVDA speech and the `BepInEx\HotdAccess-history.log` log; menu reading (follows the EventSystem selection and value changes); popups; the Trunk; pickup names; the controller-disconnected notice; options tab names; the continue screen (credits left, Y / Triangle to continue). |
| `LockOn.cs` | Finds zombies (`CR_Enemy`), bosses, thrown weapons, pickups (`CR_Collectible`), crates holding items and chains; ranks threats; checks the line of fire for civilians; moves the crosshair onto the target each frame. |

## Contributing

Suggestions and pull requests are welcome. Please describe what you tested and on which part of the game, and include an excerpt of `HotdAccess-history.log` for bug fixes.

## License

MIT. See [LICENSE](LICENSE). THE HOUSE OF THE DEAD 2: Remake belongs to its developers and publisher; this is an unofficial fan mod for accessibility. BepInEx and NVDA's controller client are separate projects under their own licenses (LGPL 2.1).
