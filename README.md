# FritzBox

## Original project

- Original repository: https://svn.code.sf.net/p/mp-plugins/code/trunk/plugins/FritzBox/
- Original author(s): Horned_Reaper, Steve, Chefkoch
- Licence: No licence file was found in the original repository; all rights remain with the author.
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

FRITZ!Box Manager plugin for MediaPortal 1.39 (x86 and x64).

Ported to **MediaPortal 1.39** and built for **x86 and x64**. The plugin assembly is
AnyCPU, so the same DLL runs in both clients.

## Installation

Ready-made package: `dist/FritzBox-1.0.2.0-MP139.mpe1` - install it from MediaPortal Configuration via
*Extensions -> File -> Install package*.

## Building

Requirements: Visual Studio Build Tools (MSBuild) and a MediaPortal 1.39
installation (`C:\Program Files\Team MediaPortal\MediaPortal` for the 64-bit
client, the x86 installation path for the 32-bit client).

```
msbuild FritzBox/FritzBox.csproj /t:Rebuild /p:Configuration=Release /p:Platform=AnyCPU ^
  /p:MediaPortalInstallPath="C:\Program Files\Team MediaPortal\MediaPortal\"
```

## Status

* builds against MediaPortal 1.39 (Release) with 0 errors
* language files install to %Language%\FritzBox Manager (1.0.2.0)
* window 464554871 opens and renders the FRITZ!Box Manager layout in the MediaPortal 1.39 test client
* package passes release preflight and portable client smoke test

## Skins

The package ships only the plugin payload (DLL and language files) and no `%Skin%`
files. The maintained MediaPortal 1.39 skins carry this plugin's layouts and media.

Origin and licence: see `NOTICE.md`.

<!-- final-verification-screenshots -->
## Screenshots

Curated fullscreen screenshots from the MediaPortal 1.39 end-to-end verification (FritzBox, x64, 1920x1080, seeded test data):

| Skin | View | Screenshot |
| --- | --- | --- |
| Apollo | Interaction state | ![FritzBox - Apollo - Interaction state](Docs/screenshots/x64-Apollo-interact-02.png) |
| Apollo | Main window | ![FritzBox - Apollo - Main window](Docs/screenshots/x64-Apollo-main-01.png) |
| Ares | Interaction state | ![FritzBox - Ares - Interaction state](Docs/screenshots/x64-Ares-interact-02.png) |
| Ares | Main window | ![FritzBox - Ares - Main window](Docs/screenshots/x64-Ares-main-01.png) |
