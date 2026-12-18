# Facet

Facet is a UI engine for Unity mods, built on UI Toolkit: one shared kit of windows, controls, theming, navigation and search, so that a mod's settings screens are a page of data and calls instead of a framework of its own. It ships as a standalone mod and targets any Unity game on Mono, and later IL2CPP.

**Documentation: [prismmods.github.io/docs/facet](https://prismmods.github.io/docs/facet/)**: installing and referencing it, a quick start, hosts and theming, every row and editor part, the undo history, and the whole 0.2 API.

## Install

Download `Facet-ML.zip` or `Facet-UMM.zip` (built by `./release.sh` into `dist/`) and unzip it into the game folder.

- **MelonLoader:** `Facet-ML.zip` holds `UserLibs/Facet.0.2.dll` and `Mods/Facet.Mod.dll`. Press F8 in game for the Gallery.
- **UnityModManager:** `Facet-UMM.zip` holds `Facet/` (`Facet.Mod.dll`, `Facet.0.2.dll`, `Info.json`), which goes under `Mods/` (or `UMMMods/` on the Mac/Steam layout).

## Use it from a mod

```csharp
static readonly Host Host = Host.Create("MyMod");

var surface = new Surface(Host, "MyModWindow", Layer.Window);
var window = new Window(surface.Root, "main", "My Mod", new Rect(120, 80, 480, 320));
Controls.Toggle(window.Body, "Enabled", Bind.To(() => Cfg.Enabled, v => Cfg.Enabled = v));
```

A mod also hands Facet the keyboard and the wheel once a frame: see [Use it from a mod](https://prismmods.github.io/docs/facet/quickstart/). `Facet.Mod/Gallery.cs` has one of every control, `Facet.Mod/GalleryParts.cs` one of every 0.2 part, and `Facet.Mod/GalleryEditor.cs` the editor parts, a page each.

## Coexistence

- The DLL name carries the version: `Facet.<major>.<minor>.dll`. Different minors load side by side.
- A patch release adds no public API; any new public member bumps the minor. A mod built against 0.2.0 runs on any 0.2.x.
- Ship `Facet.<major>.<minor>.dll` beside your mod, or depend on the standalone Facet mod. Never rename or merge it.

## Notes

- **Unofficial.** Facet isn't made by or affiliated with 7th Beat Games.
- **Stability.** Mods and mod loaders can crash the game or make it unstable. After the game updates, uninstall your mod loader, then install it again once your mods support the new version.
- **Major AI use.** AI tools wrote much of this project's code and documentation. People direct, review and test the work.
