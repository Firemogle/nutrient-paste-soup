# Build references (RimWorld 1.7)

Place the following assemblies in this directory before building:

- `Assembly-CSharp.dll` — from your RimWorld 1.7 installation's `RimWorldWin64_Data/Managed`.
- `UnityEngine.CoreModule.dll` — from that same RimWorld 1.7 `Managed` directory.
- `0Harmony.dll` — from that same RimWorld 1.7 `Managed` directory.
- `PipeSystem.dll` — from the installed 1.7 version of Vanilla Nutrient Paste Expanded / PipeSystem.
- `VEF.dll` — from the installed 1.7 version of Vanilla Expanded Framework.

These are build-time references only and are not copied into the mod's output assembly directory.

**Use RimWorld 1.7 assemblies.** The `References` directory in the BioDeathrest repository contains RimWorld 1.6 references and must not be copied here for this project.

If you prefer to keep references elsewhere, override MSBuild properties:

- `ReferencesPath` (default: this directory)
- `RimWorldManagedPath` (default: `ReferencesPath`)
- `PipeSystemPath` (default: `ReferencesPath/PipeSystem.dll`)
- `VefPath` (default: `ReferencesPath/VEF.dll`)

The project outputs `NutrientPasteSoup.dll` to `1.7/Assemblies`.
