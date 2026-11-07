using System.Reflection;

using BlackWall;

using MelonLoader;

[assembly: AssemblyTitle("BlackWall")]
[assembly: AssemblyDescription("A BlackWall netrunner ability for BONELAB: arm it at your temple, point, double-tap the trigger.")]
[assembly: AssemblyVersion(BlackWallMod.Version)]
[assembly: AssemblyFileVersion(BlackWallMod.Version)]
[assembly: MelonInfo(typeof(BlackWallMod), "BlackWall", BlackWallMod.Version, "BlackWall Mod")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]
[assembly: MelonAdditionalDependencies("BoneLib")]
