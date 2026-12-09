# TameRabbits

Tame the hares of the Mistlands with carrots. Wild hares flee from threats as they do in vanilla. Drop carrots inside an enclosure, then back away so the hares can calm down and eat.

Keep two tamed adults close together, calm, and fed with carrots to breed them. In Valheim 1.0.32, partners must be within 3 metres of each other. A pregnancy can start when there are fewer than **10 hares within 10 metres**, counting adults and kits. Gestation lasts 1 minute, and kits mature after 50 minutes. Pregnancies already underway can finish if the population reaches the threshold.

Kits are smaller than adult hares and inherit tameness as they grow. Existing hares use their native AI when their area loads with the mod. Taming progress and breeding data are stored on the same creatures across upgrades.

## Installation

Install BepInExPack for Valheim and import the ZIP into your mod manager, or copy `plugins/TameRabbits.dll` from the ZIP into `BepInEx/plugins`. In multiplayer, install TameRabbits on the host or dedicated server and all clients. The game simulates each hare on its current network owner, and all peers need the kit prefab to load it.

## Changelog

### 1.0.2 (2026-12-09)

- Restored normal movement and fleeing behavior for wild hares. Existing hares regain this behavior when their area loads and keep their taming and breeding progress.

### 1.0.1 (2026-12-07)

- Added carrot taming and breeding for Mistlands hares. Tamed pairs can produce kits that grow into tame adults.

## Building locally

Set `VALHEIM_DIR` to the Valheim installation and `BEPINEX_DIR` to your BepInEx profile directory. Run `make` to build and deploy the DLL or `make package` to build, test the breeding settings, and create the ZIP in `dist/`.
