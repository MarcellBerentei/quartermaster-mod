# Quatermaster

A Meitou Client code mod for Kenshi.

The planned features are:

- A menu that collects items from storages in a selected plot.
- Squad loadout rules for items and quantities that should always be carried, such as ammunition.
- A uniform system for assigning clothing and equipment presets to squads or characters.

This repository currently contains a minimal loader template. It does not add gameplay behavior yet.

## Build

Needs the .NET 11 SDK.

```powershell
.\build.ps1
```

The script builds the mod and copies `Quatermaster.dll` plus `meitou.json` into:

```text
<Kenshi>\mods\Quatermaster
```

Set `KENSHI_PATH` or pass `-KenshiPath` if Kenshi is not in Steam's default folder.

## Project layout

- `src\Quatermaster.csproj`: .NET project and Meitou reference package.
- `src\QuatermasterMod.cs`: mod entry point. Add systems, commands, UI and key actions here.
- `mod\meitou.json`: Meitou mod metadata and entry point.
- `build.ps1`: build and local install script.
