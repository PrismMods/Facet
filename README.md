# Facet

Facet is a UI engine for Unity mods, built on UI Toolkit: windows, controls, theming, navigation and search, so that a mod's settings screen is a few calls bound to its own data. It works with Unity games that run on Mono; IL2CPP support is planned.

**Documentation: [prismmods.github.io/docs/facet](https://prismmods.github.io/docs/facet/)**

- [Install and Reference](https://prismmods.github.io/docs/facet/install/): get `Facet.0.2.dll`, reference it and ship it.
- [Use It from a Mod](https://prismmods.github.io/docs/facet/quickstart/): the first window.
- [Versions and Coexistence](https://prismmods.github.io/docs/facet/compatibility/)

## Install

Players do not install Facet by hand: a mod that uses it ships the DLL. To build and install the standalone Facet Gallery, see [Standalone Mod](https://prismmods.github.io/docs/facet/install/#standalone-mod).

## Build from Source

| Command | Purpose |
|---|---|
| `./test.sh` | Runs the offline tests (needs `mcs` and `mono`). |
| `dotnet build Facet/Facet.csproj -c Release` | Builds `Facet.0.2.dll`. No game installation is needed. |
| `./build.sh` | Runs the tests, builds, and installs the standalone mod into the game. |
| `./release.sh` | Runs the tests and writes `dist/Facet-ML.zip` and `dist/Facet-UMM.zip`. Publishes nothing. |

## Notes

- **Unofficial.** Facet is not made by or affiliated with 7th Beat Games.
- **Stability.** Mods and mod loaders can crash the game or make it unstable. After the game updates, uninstall your mod loader, then install it again once your mods support the new version.
- **Major AI use.** AI tools wrote much of this project's code and documentation. People direct, review and test the work.

## License

MIT. See [LICENSE](LICENSE).
