# Impact Frames (BONELAB mod)

Anime / fighting-game style **impact frames** for BONELAB. When you land a really heavy hit on an NPC
(a hard punch, a shotgun blast that connects, a fast melee swing, a huge-damage shot or a killing blow),
the screen snaps to a rapid sequence of alternating **black and white frames**. The NPC you hit (and,
if you like, your own body) is drawn as a solid silhouette in the opposite color. A punchy impact sound
plays on the first frame, and a high-contrast black-and-white grade fades back to color afterwards.

> **Photosensitivity warning:** this mod produces rapid full-screen black/white flashes. If you are sensitive
> to flashing light, lower *Flash Intensity*, raise *Frame Duration*, reduce *Alternating Frames*, or don't use it.

## Requirements

| What | Version |
|---|---|
| BONELAB (PC / Steam or Oculus PC) | current patch (Patch 6) |
| [MelonLoader](https://github.com/LavaGang/MelonLoader) | 0.7.x (0.7.0 or newer) |
| [BoneLib](https://thunderstore.io/c/bonelab/p/gnonme/BoneLib/) | 3.x (built against 3.2.2) |

PCVR only. Like every MelonLoader code mod, this does not work on standalone Quest.

## Installation

The ready-to-use build is in `dist/ImpactFrames-1.0.0/`, laid out the same way as your game folder.

1. Install MelonLoader 0.7.x into BONELAB and start the game once so it creates its folders.
2. Install BoneLib: `BoneLib.dll` goes in `BONELAB/Mods/`.
3. Copy **`Mods/ImpactFrames.dll`** into **`BONELAB/Mods/`**.
   - Steam default: `C:\Program Files (x86)\Steam\steamapps\common\BONELAB\Mods\ImpactFrames.dll`
4. Optional: copy `UserData/ImpactFrames/Sounds/` into `BONELAB/UserData/ImpactFrames/Sounds/`.
   You can skip this because the mod writes these three default sounds there on first launch if they are missing.
5. Start BONELAB. The MelonLoader console should list **Impact Frames v1.0.0** and log `Impact Frames 1.0.0 loaded. Sounds: ...`

The finished folder looks like this:

```
BONELAB/
├── Mods/
│   ├── BoneLib.dll
│   └── ImpactFrames.dll
└── UserData/
    ├── MelonPreferences.cfg          ← settings live in the [ImpactFrames] section
    └── ImpactFrames/
        └── Sounds/
            ├── punch.wav
            ├── shotgun.wav
            └── impact.wav
```

To uninstall, delete `Mods/ImpactFrames.dll`. You can also delete `UserData/ImpactFrames/` if you want.

## In game

Open BoneMenu (in BONELAB's menu: **Preferences → BoneMenu**) and go to **Impact Frames**:

- **Enabled**: master switch.
- **Test Impact Frame**: fires a full-strength sequence so you can preview your settings.
- **Visuals / Detection / Sound** pages: every setting from the table below. Changes are saved immediately.
- **Sound → Reload Sound Files**: re-reads your WAV files without restarting the game.

## Settings

All settings are in `BONELAB/UserData/MelonPreferences.cfg` under `[ImpactFrames]`. You can also change them live in BoneMenu.

### Visuals

| Key | Default | Meaning |
|---|---|---|
| `Enabled` | `true` | Master switch. |
| `Silhouettes` | `true` | Draws the hit NPC as a solid silhouette in the opposite color of each frame. If off, you get plain full-screen flashes. |
| `PlayerSilhouette` | `true` | Also draws your own avatar as a silhouette. |
| `HighContrast` | `true` | Grayscale, high-contrast grade during the frames that fades back to color. |
| `FrameDuration` | `0.045` | Seconds each black/white frame is held (real time, 0.011–0.25). |
| `FrameCount` | `4` | Alternating frames for a minimum-strength hit (1–12). |
| `FlashIntensity` | `1.0` | Opacity of the black/white fill (0.1–1). |
| `ScaleWithPower` | `true` | Stronger hits get up to 3 extra frames, longer holds and a longer afterglow. |
| `AfterglowDuration` | `0.35` | Seconds for the B&W grade to fade back to color (0–3). |
| `ContrastAmount` | `0.65` | Strength of the contrast boost (0–1). |
| `Cooldown` | `0.35` | Minimum seconds between sequences, measured from the end of the last one. |

### Detection

| Key | Default | Meaning |
|---|---|---|
| `PunchEnabled` | `true` | Trigger on heavy punches. |
| `PunchThreshold` | `4.5` | Peak fist speed in m/s. Light jabs are about 1–3 m/s and full swings 5–9 m/s. |
| `ShotgunEnabled` | `true` | Trigger on shotgun blasts. |
| `ShotgunPelletThreshold` | `3` | Pellets from one shot that must hit NPCs (2–32). |
| `ShotgunDamageThreshold` | `0` | Optional total blast damage also required. `0` turns it off. |
| `ImpactEnabled` | `true` | Trigger on other powerful hits: fast melee swings, huge single-hit damage, heavy single bullets. |
| `MeleeThreshold` | `5.5` | Hand speed in m/s a held weapon must be swung at. |
| `RelativeDamageThreshold` | `0.5` | A single hit that does at least this fraction of the NPC's max health counts as powerful. |
| `RawDamageThreshold` | `0` | Fallback for when an NPC's max health can't be read: raw damage per hit. `0` turns it off. |
| `KillingBlows` | `true` | Trigger when your hit kills an NPC. |
| `IgnoreDeadNpcs` | `true` | Never trigger on bodies that are already dead. |

### Sound

| Key | Default | Meaning |
|---|---|---|
| `SoundEnabled` | `true` | Play impact sounds. |
| `SoundVolume` | `0.8` | 0–1. Harder hits play slightly louder and lower in pitch. |
| `PunchSound` | `punch.wav` | Sound for punches. |
| `ShotgunSound` | `shotgun.wav` | Sound for shotgun blasts. |
| `ImpactSound` | `impact.wav` | Sound for melee hits, heavy shots, killing blows and the test button. |
| `DebugLogging` | `false` | Logs every hit you land (type, damage, fist/swing speed) to the MelonLoader console to help you tune thresholds. |

**Custom sounds:** drop `.wav` files (PCM 8/16/24/32-bit or float, mono or stereo, up to 20 s) into
`UserData/ImpactFrames/Sounds/` and point the setting at them. Each sound setting accepts:

- a file name (relative to the Sounds folder) or an absolute path,
- several entries separated by `;`, picked at random each time (`punch.wav;punch2.wav`),
- a folder, in which case every `.wav` inside it is used at random.

If a file is missing or unreadable, a warning is logged and the built-in synthesized sound is used instead,
so the effect is never silent. Use **Reload Sound Files** in BoneMenu after you change files.

## How detection works

- **Every hit on an NPC** goes through `ImpactProperties.ReceiveAttack` (contact, melee and bullets)
  and `SubBehaviourHealth.TakeDamage`, both hooked with Harmony. Only hits whose NPC resolves to an `AIBrain` count.
- **Punches** need an empty hand near the hit point whose peak speed over the last 120 ms is at least
  `PunchThreshold`. Each hand then has to slow down below 45% of the threshold before it can trigger again,
  so one punch can't fire twice and resting your fist on an NPC does nothing.
- **Shotgun blasts**: piercing hits are grouped per trigger pull (the shot is finalized on your next trigger pull
  or 75 ms after its first pellet lands). A blast counts when enough pellets land. A single bullet that does
  huge damage counts as a *heavy shot* under `ImpactEnabled`.
- **Melee**: a hit from a held weapon while that hand is moving at `MeleeThreshold` or more.
- **Killing blows**: if an NPC dies within 0.35 s of your hit and that hit didn't already trigger a sequence.
- **No repeats**: duplicate callbacks for the same attack are dropped, nested callbacks are counted once,
  and a global cooldown keeps only the strongest pending hit.
- **Power** (0–1) comes from how far the hit exceeded its threshold (and from pellet count and damage).
  It sets the extra frames, hold length, afterglow, volume and pitch.

## How rendering works

- A head-locked sphere just past the camera's near plane fills the view with black or white
  (render queue 4000, depth test on, so world geometry stays hidden behind it).
- During the sequence, the NPC's renderers (and optionally your avatar's) temporarily get a single
  unlit silhouette material at queue 4001 in the opposite color. The original materials are restored afterwards.
- An optional global URP Volume with Color Adjustments (saturation −100 plus contrast) provides the B&W grade.
  Post-processing is enabled on your camera only while the grade is visible, then put back the way it was.
- Each subsystem (silhouettes, grade, sounds) turns itself off if the game's API doesn't match.
  When that happens it logs one warning, and the rest of the mod keeps working.

## Building from source

The project targets .NET 6 (compatible with MelonLoader 0.7.x). You need the .NET 6 SDK or newer.

### Option A: against your own BONELAB install (recommended)

This uses the real Il2Cpp assemblies MelonLoader generated on your machine. It requires that you have
launched the game once with MelonLoader and installed BoneLib.

```bash
dotnet build ImpactFrames/ImpactFrames.csproj -c Release -p:BonelabPath="C:\Program Files (x86)\Steam\steamapps\common\BONELAB"
```

Add `-p:CopyToGame=true` to copy the DLL straight into `BONELAB/Mods`.

### Option B: without the game (CI / Linux)

The game's Il2Cpp interop assemblies (`Il2CppSLZ.Marrow`, `UnityEngine.*`, URP, `Il2Cppmscorlib`) are generated
on each player's machine and can't be downloaded. `ReferenceStubs/` contains compile-only stand-ins with the same
assembly names, versions, namespaces and member signatures as the members this mod uses. Those signatures were
cross-checked against member references in released BONELAB mods (LabFusion, BoneLib). The stubs are only
compiled against. They are never shipped or loaded.

```bash
cd ImpactFrames
```

```bash
./tools/fetch-deps.sh
```

On Windows, run `tools\fetch-deps.ps1` instead. The script downloads MelonLoader 0.7.0 and BoneLib into `lib/deps`.

```bash
dotnet build -c Release
```

The output is `ImpactFrames/bin/Release/ImpactFrames.dll`.

## Project layout

```
ImpactFrames/
├── ImpactFrames.csproj
├── src/
│   ├── ImpactFramesMod.cs          MelonMod entry point, BoneLib hooks, update loop
│   ├── AssemblyInfo.cs             MelonInfo / MelonGame
│   ├── Settings/                   MelonPreferences config + BoneMenu pages
│   ├── Detection/                  Hit analysis (punch / shotgun / melee / heavy / kill), player + NPC tracking
│   ├── Patching/CombatPatches.cs   Harmony hooks on ImpactProperties.ReceiveAttack, SubBehaviourHealth.TakeDamage
│   ├── Effects/                    Frame director, screen shell, silhouettes, B&W grade, materials
│   ├── Audio/                      WAV loading, built-in sound synthesis, playback
│   └── Util/ImpactLog.cs
├── ReferenceStubs/                 compile-only game API stand-ins (Option B builds)
├── tools/fetch-deps.{sh,ps1}
└── dist/ImpactFrames-1.0.0/        prebuilt release, laid out like the game folder
```

## Known limitations and notes

- **Not tested in-game yet.** The build environment had no BONELAB install, so this DLL was compiled against the
  verified reference stubs (Option B). Every game, BoneLib and MelonLoader member it calls was checked against
  real released assemblies. However, nobody has seen it run in BONELAB. If something misbehaves, turn on
  `DebugLogging` and check the MelonLoader console. Rebuilding with Option A against your own game files is
  the strongest compatibility check.
- An NPC's max health is read by probing common field names. If that fails on some NPC type, the relative damage
  threshold can't apply to it. Punch, shotgun, melee and kill detection still work. You can set
  `RawDamageThreshold` as a fallback, using the damage numbers that `DebugLogging` prints.
- The B&W grade needs URP post-processing. If the game's URP API differs, only the grade turns off.
  The flashes and silhouettes keep working.
- Only the local player's hits trigger effects. In LabFusion multiplayer, other players' hits are ignored.
