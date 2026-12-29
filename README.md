# Tap to Add

Tap to Add is a BepInEx 5 mod for the H3VR2 PC port [RETUBED](https://github.com/TimBuckrue/RETUBED).

Pick up just the cartridges you need. Hold the button you grabbed with and tap the other one to add a round to the stack in your hand.

Playtested on RETUBED 0.3.4 with H3VR2 v200609 using both hands and both regular and spawn-locked pockets.

## Install

1. Download `TapToAdd.dll` from the release assets or [build it from source](#build-from-source).
2. Close the game. In the RETUBED launcher's **Mods** tab, enable **Mods on**, choose **Install from PC**, and select the DLL.
3. Launch the game with the mod enabled.

For manual installation, place the DLL in `recompdata/mods/BepInEx/plugins/TapToAdd/` inside your RETUBED folder while the game is closed. When upgrading manually, replace the previous DLL.

To disable the mod, clear its checkbox in the **Mods** tab and restart the game. To remove it, select **Uninstall** in the launcher with the game closed.

## Controls

| How you grabbed | Keep holding | Tap to add one round |
| --- | --- | --- |
| Grabbed one cartridge with trigger | Trigger | Grip |
| Grabbed cartridges with grip | Grip | Trigger |

For example, to grab two shotgun shells, take one with trigger. Keep holding trigger and tap grip once while your hand is still over the pocket. Fully release and press the second button for each extra round. A short haptic pulse confirms each pickup. If both buttons were down when you grabbed, trigger takes priority. Release grip before the first tap.

You can add stackable cartridges from any pocket with compatible rounds. The game's limits determine which rounds fit together and how many you can hold. Spawn-locked pockets keep their supply when you take a round.

## Build from source

Run this from the repository folder in PowerShell, using your own RETUBED path.

```powershell
.\Build.ps1 -RetubedDir 'C:\Games\RETUBED'
```

The script uses RETUBED's bundled compiler and writes `dist/TapToAdd.dll`. For a numbered local build, pass `-Revision 1` to write the DLL under `dist/local-r1/`.

Run the grab gesture tests from the repository folder in PowerShell 7.

```powershell
Add-Type -Path (Resolve-Path src/TapGesture.cs, tests/GestureTests.cs).Path
[GestureTests]::Run()
```

## Credits

This plugin was created with the help of GPT-6.2 Sol.
