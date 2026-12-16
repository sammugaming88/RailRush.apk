# Rail Rush — complete build (Unity 6 LTS, URP, Android)

A three-lane endless subway runner, built entirely from code: no imported art, no
prefabs, no authored scene. One bootstrap component builds the world, the runner,
the camera, the HUD and every menu at runtime. All textures and all audio are
generated procedurally at startup.

## Open and run

1. Unity Hub → **Add project from disk** → select this folder (`RailRush`).
   Open with **Unity 6 LTS**; accept the upgrade prompt if your patch differs.
2. Menu **RailRush → 1. Setup Project**. This creates and assigns the URP pipeline
   asset, writes `Assets/_RailRush/Scenes/Main.unity`, registers it in Build
   Settings and applies the Android player settings (IL2CPP, ARM64, landscape).
3. Open the scene and press **Play**.

## Controls

| Action | Touch | Editor keyboard |
| --- | --- | --- |
| Change lane | swipe left / right | ← → or A / D |
| Jump | swipe up | ↑ or W or Space |
| Slide | swipe down | ↓ or S |
| Menus, buttons | tap | mouse click / Enter |
| Pause | pause button, top right | Esc |
| Back | Android back | Esc |

## What is in the game

- **Run loop** — start, run, die, results, retry, all without a scene reload.
- **Three lanes**, jump, slide, fast-fall, speed ramp from 14 to 30 m/s.
- **Obstacles** — striped barrier (jump), overhead gantry (slide), concrete block
  (dodge), parked train (dodge), oncoming train (dodge, it moves).
- **Power-ups** — coin magnet (8 s), jetpack (5.5 s, flies over everything),
  score x2 (10 s), each with an on-screen timer bar.
- **Coins** in lines along the track; the magnet pulls them in.
- **Missions** — three concurrent goals that persist between runs and pay coins.
- **Characters** — five runners, unlocked with coins, colours swap instantly.
- **Menus** — main menu, character select, settings (sound, music, graphics,
  reset), pause, game over with best score and mission bonus.
- **Save** — JSON profile in `Application.persistentDataPath`: coins, best score,
  best distance, unlocks, settings and mission progress.
- **Audio** — synthesised coin, jump, land, crash, power-up, button, unlock and
  mission sounds plus an eight second music loop. Both channels can be muted.

## Project layout

```
Assets/_RailRush/
  Scripts/Core/      GameManager, GameSettings, SaveSystem, MissionSystem,
                     PowerUpController, AudioService, ProceduralTextures,
                     MaterialLibrary, MeshBuilder, CharacterCatalog, SimplePool,
                     GameBootstrap
  Scripts/Controls/  SwipeInput (swipe, tap, back; new Input System or legacy)
  Scripts/Player/    PlayerController, PlayerRig, PlayerRigBuilder,
                     ProceduralRunAnimator
  Scripts/World/     TrackGenerator, TrackChunk, Hazard, CoinPickup, PowerUpPickup
  Scripts/Camera/    CameraRig
  Scripts/UI/        ScreenManager, HudController, UiTheme, UiButton
  Editor/            RailRushSetup (URP + scene + Android), BuildAndroid (APK/AAB)
```

## Tuning

Every gameplay number is a public field in `Scripts/Core/GameSettings.cs`: lane
width, lane-change time, start/max speed, ramp, gravity, jump impulse, slide time,
player box, chunk length, pool size, safe start distance, power-up durations,
magnet radius, oncoming train speed, train chance, scoring.

## Updating the repo that Cloud Build uses

Unity Cloud Build does not read a ZIP - it clones a git repository. The build log
shows it checking out:

```
https://github.com/sammugaming88/Rail-Rush.APK.git   (branch main)
```

So the fixed files only reach the build once they are committed there:

```
git clone https://github.com/sammugaming88/Rail-Rush.APK.git
cd Rail-Rush.APK
# copy this package's Assets, ProjectSettings, Packages and README.md over the repo
git add -A
git commit -m "Fix Unity 6.7 build: remove OverlapBox, add scene, statics cleanup"
git push origin main
```

Verify before pushing - this must print `0`:

```
git show HEAD:Assets/_RailRush/Scripts/Player/PlayerController.cs | grep -c OverlapBox
```

A running APK identifies itself: the Console logs `[RailRush] BUILD 1.2.0 ...` at
startup and the main menu shows `v1.2.0` in the bottom-right corner.

## Unity Cloud Build

The project ships a committed scene (`Assets/_RailRush/Scenes/Main.unity`) and
`ProjectSettings/EditorBuildSettings.asset`, so a headless build has something to
open. `Editor/BuildHooks.cs` runs before every build and re-applies the Android
player settings (IL2CPP, ARM64, landscape, GLES3) and the scene registration, so
no menu item is needed. If your build target asks for a custom build method, use
`RailRush.EditorTools.CloudBuildEntry.BuildAndroidApk`.

`Scripts/Core/AutoBoot.cs` creates the bootstrap object at runtime if the scene
ever loads without one, so a lost script reference cannot produce a black screen.

## Building the APK

- **RailRush → 2. Build Android APK (ARM64)** → `Builds/RailRush.apk`
- **RailRush → 3. Build Android AAB for Play Store** → `Builds/RailRush.aab`

The APK is debug-signed, which is fine for sideloading. For Play, create a
keystore and enable **Custom Keystore** in Player Settings → Publishing Settings.

## Unity version compatibility

Built and verified against Unity 6 LTS and Unity 6000.7 (Cloud Build). The project
does not use any physics query API, so it is unaffected by the removal of the
`Physics.OverlapBox(..., Collider[] results, ...)` overload in newer 6.x releases:
collision is a bounds intersection driven by `TrackGenerator.CheckOverlaps`.
`Object.FindFirstObjectByType` is likewise avoided (it is deprecated in 6.7) in
favour of `FindAnyObjectByType`.

Unity 6.7 adds an informational warning (UAL0010) for types that hold static
members. Every such type in this project (GameManager, MaterialLibrary,
ProceduralTextures, CharacterCatalog, MissionSystem, TrackChunk, UiButton,
UiTheme, MeshBuilder, ScreenManager) is annotated with
`[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]`, guarded by
`#if UNITY_6000_7_OR_NEWER` so the project still compiles on older 6.x editors.
The caches check for destroyed objects before reuse, so keeping the statics alive
across a domain-reload-disabled play session is safe.

## Asset policy

All geometry, textures, animation and audio are generated in code, so nothing here
is taken from another game. Do not decompile or extract assets from a third-party
APK — reference gameplay and mood only, and bring in original or licensed art when
you replace the primitives.
