# License scope and third-party notices

[MIT License](LICENSE), Copyright (c) 2026 shiinaWhite, applies only to project-authored code, scripts and documentation that the project has the right to license. It does not establish ownership of third-party material.

The project MIT grant does **not** cover Silver Pines, its internal names and identifiers, extracted or derived game data, screenshots, trademarks, Unity, BepInEx, Harmony, Il2CppInterop, or other third-party material. In particular, `artifacts/catalog.json`, its gzip copy, the copy embedded in the plugin DLL, `tools/objectives190.json`, and game-derived facts in test data require their own rights assessment. Compression or conversion does not grant redistribution rights.

Silver Pines and its game content belong to their respective rights holders. The official [game website](https://www.silverpinesgame.com/) and [Steam store](https://store.steampowered.com/app/2333000/) identify Wych Elm and Team17. The project is unofficial and is not endorsed by them. The three player-supplied map screenshots retain underlying game artwork; no MIT rights are claimed over that artwork.

Build references are resolved from the user's own game/BepInEx installation. No game assemblies, original bundles, loader binaries or other mod source are distributed in this source tree. The packaged plugin contains project implementation, its embedded debug information and the derived Catalog; it does not bundle referenced dependency assemblies. Dependencies retain their own licenses:

- BepInEx `6.0.0-be.788`, commit `5b766a3b7f6c164d4798924a93f3acf4db769d06`: [LGPL 2.1 text](docs/licenses/BepInEx-LGPL-2.1.txt), [upstream source](https://github.com/BepInEx/BepInEx/tree/5b766a3b7f6c164d4798924a93f3acf4db769d06).
- HarmonyX `2.10.2` (`0Harmony.dll`): [MIT text](docs/licenses/HarmonyX-MIT.txt), [upstream source](https://github.com/BepInEx/HarmonyX/tree/v2.10.2).
- Il2CppInterop `1.5.3`, commit `dbda1cb353b0f4253345dc45136d170b9e50a5a0`: [LGPL 3.0 and incorporated GPL 3.0 text](docs/licenses/Il2CppInterop-LGPL-3.0-and-GPL-3.0.txt), [upstream source](https://github.com/BepInEx/Il2CppInterop/tree/dbda1cb353b0f4253345dc45136d170b9e50a5a0).
- Python build/test packages listed in `tools/requirements.txt` are installed separately and are not vendored here.

The project license does not replace the licenses or rights of its dependencies and game materials.

The LGPL libraries are loaded through external shared assemblies already on the user's computer. The project does not restrict replacement by interface-compatible modified libraries or reverse engineering to debug such modifications. Corresponding license texts accompany both release archives; no library code was merged into the plugin. Changing library versions may require rebuilding against a matching environment. The code may remain under MIT without relicensing these libraries or game materials.

Explicit official permission to redistribute the game-derived Catalog has not been obtained. The maintainer retains the embedded-Catalog design with this uncertainty acknowledged; this is not official authorization or legal clearance. See [data distribution and rights](docs/DISTRIBUTION.md).
