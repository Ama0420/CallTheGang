# Call The Gang

A Mount & Blade II: Bannerlord mod. **Tired of chasing bandits? Call them all into one big battle.**

When you meet a bandit party, pick the new dialog line and dare them to bring their brothers. Every bandit gang nearby rushes in and joins the same battle. Only outlaws answer the call: lords, armies, caravans and villagers never join.

- Game v1.3.4 - v1.3.15 and v1.4.5 - v1.5.7
- War Sails DLC supported (works without it too)
- No Harmony, no edited game files, nothing stored in your save
- Optional settings via Mod Configuration Menu (MCM)
- 14 languages

## Download

Players: please download the mod from the official pages, not from this repository.

- Nexus Mods: https://www.nexusmods.com/mountandblade2bannerlord/mods/14203
- Steam Workshop: https://steamcommunity.com/sharedfiles/filedetails/?id=3824799359

## Repository layout

| Path | What it is |
|---|---|
| `src/` | Main mod DLL (`BanditCallTheGang.dll`) |
| `src-mcm/` | Optional MCM settings page (`BanditCallTheGang.MCM.dll`), loaded only when MCM is installed |
| `Module/BanditCallTheGang/` | Module files: `SubModule.xml` and translations |

## Building

Requirements: .NET SDK and an installed copy of Bannerlord (game DLLs are referenced for compilation only and are not included here).

```
dotnet build BanditCallTheGang.csproj -c Release -p:GameFolder="<path to Bannerlord>"
dotnet build BanditCallTheGang.MCM.csproj -c Release -p:GameFolder="<path to Bannerlord>"
```

Copy both DLLs from `out/` to `Module/BanditCallTheGang/bin/Win64_Shipping_Client/`.

`SubModule.xml` here targets game v1.3.x. For game v1.4.5 - v1.5.7 the released build uses `DependentVersion="v1.4.5"` for the official modules; the code is the same.

## License

Source available, **all rights reserved**. You may read the code and build it for personal use. Reusing, redistributing or publishing it (including modified versions) requires the author's permission. See [LICENSE](LICENSE).

Mount & Blade II: Bannerlord is a trademark of TaleWorlds Entertainment. This project is not affiliated with TaleWorlds.
