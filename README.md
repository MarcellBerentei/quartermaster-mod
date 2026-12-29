# Quartermaster

A Meitou Client code mod for Kenshi.

The planned features are:

- A menu that collects items from storages in a selected plot.
- Squad loadout rules for items and quantities that should always be carried, such as ammunition.
- A uniform system for assigning clothing and equipment presets to squads or characters.

The first testable version adds:

- A Quartermaster panel with player squads.
- Per-squad loadout rules and uniform slots.
- A Restock command that refills configured items from the closest owned outpost storage.
- Uniform switching for configured worn equipment and weapons.
- A plot inventory list for the selected squad's closest owned outpost.
- JSON configuration in `mods\Quartermaster\quartermaster.json`.

## Build

Needs the .NET 11 SDK.

```powershell
.\build.ps1
```

The script builds the mod and copies `Quartermaster.dll`, `meitou.json`, and `quartermaster.json` into:

```text
<Kenshi>\mods\Quartermaster
```

Set `KENSHI_PATH` or pass `-KenshiPath` if Kenshi is not in Steam's default folder.

## Project layout

- `src\Quartermaster.csproj`: .NET project and Meitou reference package.
- `src\QuartermasterMod.cs`: mod entry point.
- `mod\meitou.json`: Meitou mod metadata and entry point.
- `build.ps1`: build and local install script.
