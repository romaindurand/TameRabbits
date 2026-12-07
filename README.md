# TameRabbits

Tame the hares of the Mistlands with carrots. Drop carrots inside an enclosure, then back away so the hares can calm down and eat. Taming uses the same feeding and progress rules as boars.

Keep two tamed adults close together, calm, and fed with carrots to breed them. TameRabbits uses the boar's breeding distances, pregnancy, and growth settings. Hares can start new pregnancies below twice the boar population limit. In Valheim 1.0.32, that means a threshold of **10 hares within 10 metres**, counting adults and kits. Pregnancies already underway can finish.

Kits are smaller than adult hares and inherit tameness as they grow. Existing Mistlands hares can be tamed when their area loads with the mod.

## Installation

Install BepInExPack for Valheim and import the ZIP into your mod manager, or copy `plugins/TameRabbits.dll` from the ZIP into `BepInEx/plugins`. In multiplayer, install TameRabbits on the host or dedicated server and all clients. The game simulates each hare on its current network owner, and all peers need the kit prefab to load it.

## Building locally

Set `VALHEIM_DIR` to the Valheim installation and `BEPINEX_DIR` to your BepInEx profile directory. Run `make` to build and deploy the DLL or `make package` to build, test the breeding settings, and create the ZIP in `dist/`.
