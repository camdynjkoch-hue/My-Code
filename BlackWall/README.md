# BlackWall (BONELAB code mod)

A netrunner "BlackWall" ability for BONELAB, inspired by *Cyberpunk: Edgerunners*. Arm it by touching your right temple, point your right hand at an NPC, double-tap the trigger, and a red lightning bolt tears out of your hand and drops the target.

It's a standalone MelonLoader code mod: one DLL (`BlackWall.dll`), no asset bundle, no extra files. All visuals and sounds are generated at runtime.

## Controls

| Action | How |
| --- | --- |
| **Arm / disarm BlackWall** | Put your **right hand on the right side of your head** (temple / ear) and **press the trigger**. Do the same again to disarm. |
| **Attack** | While armed, **point your right hand at an NPC** and **press the trigger twice quickly** (within 0.4 s by default). |
| **Toggle without the gesture** | BoneMenu → **BlackWall** → **Toggle BlackWall Mode** |

- When your hand is lined up at your temple (disarmed), faint red arcs appear on it. That means the arm gesture is ready.
- While armed, the NPC you're aiming at gets a rotating red **lock-on marker**. After the first trigger tap the marker speeds up and a thin tether crackles toward it.
- If no living NPC is under your aim, the double tap **fires nothing**. You get a small fizzle sound and spark instead, so you know it didn't go off.
- If your right hand is holding something (a gun, a prop), the trigger belongs to that object and BlackWall ignores it.
- There's no energy system, no cooldown, and no custom animations.

## What happens on a hit

1. A thick red lightning bolt races from your hand to the target. It has a wide glow, forking branches, a dark "ghost" copy for a chromatic glitch, and a light on its tip. The bolt keeps tracking your hand and the NPC's body while it travels (about 0.1 s plus a little more per meter).
2. When it arrives, the NPC is defeated through the game's own systems:
   1. `PuppetMaster.Kill()`: the ragdoll goes limp and the AI registers its death.
   2. If the NPC is still alive 0.6 s later, its health component is used: hit points are set to 0 and its death or damage routine is called.
   3. If it's *still* alive 1.4 s later, the **Erase If Kill Fails** fallback despawns it with a glitch burst. This is on by default and can be turned off in BoneMenu.
3. Impact effect: two expanding shock rings, radial lightning, arcs crawling across the NPC's ragdoll for about 1.5 s, tall black "wall" slabs flashing behind it, a column of corrupted glitch bars, a spark burst, a red light flash and a deep distorted boom. The ragdoll also gets thrown back (**Impact Force**).

## Visual effects

- **Hand aura** (while armed): jagged red lightning arcs that hug the hand, reach outward and crawl forward along the aim. Also a dark offset "ghost" arc for a chromatic glitch, glowing red sparks that jitter like charged particles, black and red glitch bars that skip like corrupted scanlines, and a flickering red point light.
- **Atmosphere** (while armed): a global URP post-processing volume adds a dark red vignette, desaturation, lower exposure, a red filter and slight chromatic aberration. Firing and impacts add short distortion pulses (chromatic aberration plus lens distortion). It fades in and out with the mode, and the camera's settings are restored afterwards.
- **Sound**: crackling electrical hum, an ominous glitchy swell when arming, a zap on firing, a corrupted boom on impact, a power-down and a dry fizzle. All of it is synthesized in code.

### Performance

- Every effect is a pooled `LineRenderer` (plus a few point lights). Nothing is instantiated per shot. Unchanged values are never re-sent to the engine.
- Lightning geometry is computed in plain managed math rather than through IL2CPP `Vector3` calls.
- The NPC list is rescanned about once per second, and only while BlackWall is armed. When disarmed the mod does almost nothing.
- **Effects → Quality (0–2)** scales the arc, spark and glitch pool sizes (roughly 50 line renderers on Low, 150 on High, most of them hidden at any moment).

## Installation

1. Install **MelonLoader 0.6.x** for BONELAB (the version the BONELAB modding community uses with BoneLib 3.x).
2. Install **[BoneLib 3.x](https://bonelab.thunderstore.io/package/gnonme/BoneLib/)**. `BoneLib.dll` goes in `BONELAB/Mods`.
3. Copy **`dist/BlackWall.dll`** into `BONELAB/Mods`.
4. Launch the game. The MelonLoader console should show:
   ```
   BlackWall 1.0.0 loaded. Arm: right hand to the right side of your head + trigger. ...
   ```
   The first time you arm it, it also logs which trigger input, NPC lookup and shader it bound to. Include those lines in any bug report.

Settings live in BoneMenu → **BlackWall**, and are saved to `UserData/MelonPreferences.cfg` under `[BlackWall]`.

## Settings

| Page | Setting | Default | What it does |
| --- | --- | --- | --- |
| BlackWall | Enabled | on | Master switch |
| Targeting | Max Range | 60 m | Max targeting distance |
| Targeting | Aim Assist Angle | 9° | Cone used when the exact ray misses. Widened automatically up close. |
| Targeting | Aim Mode (0–2) | 0 | 0 = controller forward (point like a gun), 1 = hand forward, 2 = from your eye through your hand |
| Targeting | Aim Pitch Offset | 0° | Tilts the aim ray up (+) or down (−) |
| Targeting | Require Line Of Sight | on | Aim assist ignores NPCs behind walls. A direct hit on a visible body always counts. |
| Targeting | Target Marker | on | Lock-on marker |
| Targeting | Erase If Kill Fails | on | Despawn fallback (see above) |
| Targeting | Impact Force | 7 | Ragdoll throw strength (0 = none) |
| Gestures | Head Touch Radius | 0.16 m | Size of the temple zone |
| Gestures | Double Tap Window | 0.4 s | Max time between the two attack taps |
| Effects | Quality (0–2) | 1 | Effect density |
| Effects | Post Processing | on | Red vignette, desaturation and distortion pulses |
| Effects | Sounds / Volume | on / 0.8 | Procedural audio |

**If the lock-on marker isn't on what you're pointing at**, your controller's "forward" axis differs from what the mod expects. Try **Aim Mode 2** (eye-through-hand, works with any controller) or adjust **Aim Pitch Offset**.

## Building from source

Requirements: the [.NET SDK](https://dotnet.microsoft.com/download) (6.0 or newer).

```bash
dotnet build BlackWall/BlackWall.csproj -c Release
```

The output is `BlackWall/bin/Release/net6.0/BlackWall.dll`, and it's also copied to `BlackWall/dist/`.

The project picks its references automatically:

- **BONELAB installed** (the path in `BonelabPath` exists and has been launched once with MelonLoader): it compiles against your real `MelonLoader/net6`, `MelonLoader/Il2CppAssemblies` and `Mods/BoneLib.dll`. **This is the recommended way.** The compiler then checks every API call against your exact game version. Pass your path if it isn't the default Steam one:
  ```bash
  dotnet build BlackWall/BlackWall.csproj -c Release -p:BonelabPath="D:\SteamLibrary\steamapps\common\BONELAB" -p:CopyToGame=true
  ```
- **No BONELAB** (CI, Linux, this repo's prebuilt DLL): it compiles against MelonLoader and Il2CppInterop from NuGet plus the **reference stubs** in `BlackWall/stubs/`. These are signature-only stand-ins for the few Unity, URP and BoneLib members the mod uses, declared with the same assembly names, type names and Il2CppInterop signatures as the real ones, so the compiled IL binds to the real game assemblies at runtime. Stubs are never shipped or loaded by the game.

## How it stays compatible

BONELAB's own classes (`AIBrain`, `PuppetMaster`, `BaseController`, `Hand`, `RigManager`) move and get renamed between game patches. BlackWall doesn't bind to any of them at compile time:

- The player rig is read from `BoneLib.Player` (`RigManager`, `RightHand`, `RightController`, `Head`) and handled as plain Unity components.
- The trigger is read from `BaseController.GetPrimaryInteractionButton()`, falling back to the `_primaryInteractionButton` / `_primaryAxis` members.
- NPCs are found as `Il2CppSLZ.Marrow.AI.AIBrain` (or any IL2CPP type named `AIBrain`) through whichever `FindObjectsOfType` overload exists. Their ragdoll rigidbodies are collected once, and their `PuppetMaster` comes from the brain or is searched for in the NPC's hierarchy.
- Death state is read from `AIBrain.isDead` and `PuppetMaster.isDead` / `isAlive` / `isKilling` / `state`, whichever exist.

Each of these logs what it bound to. Each subsystem (effects, post-processing, audio, targeting, kill) runs isolated: if a game update breaks one, it logs the error once, switches itself off after repeated failures, and the rest keeps working.

## Limitations

- **Not tested in-game.** This build was compiled and its math and audio code were exercised outside the game, but it hasn't been run inside BONELAB. The first in-game run is the real test. Watch the MelonLoader console for `BlackWall:` warnings and report them.
- **Single player only.** It's not synced over Fusion/multiplayer: kills and effects happen locally.
- **No haptics.** BONELAB's haptics API isn't stable enough to call blind. Feedback is visual and audio.
- **Effect shaders.** The look depends on which built-in shader the game exposes. `Universal Render Pipeline/Particles/Unlit` (preferred) gives additive glow. If only a fallback shader is available, effects still render but can look flatter. The chosen shader is logged.
- **Post-processing** needs the main camera to use URP post-processing. If the game's camera setup differs, only the atmosphere is lost.
- The temple zone uses BONELAB's physics head and hand. If arming is hard to trigger, raise **Head Touch Radius**.

## Project layout

```
BlackWall/
  BlackWall.csproj          Build (real-game or stub references, auto-detected)
  manifest.json             Thunderstore manifest
  dist/BlackWall.dll        Prebuilt mod
  src/
    BlackWallMod.cs         MelonMod entry point
    Core/                   Controller (gestures, firing, hits), settings + BoneMenu, player refs
    Input/TriggerReader.cs  Trigger input with edge detection
    Targeting/              NPC registry, hand-aim targeting, kill pipeline
    Effects/                Materials, lightning generator, aura, beam, impact, sparks, glitch, marker, post-processing, audio
    Util/                   Managed vector math, RNG, reflection helpers, logging, subsystem guards
  stubs/                    Compile-time reference stubs (never shipped)
```
