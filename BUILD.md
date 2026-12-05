# IsvratEverythingJellyPhysic 1.0 — source code

The complete source of `KK_IsvratEverythingJellyPhysic_1.0.dll`. The release
DLL is built from exactly these files.

Repository: https://github.com/dinpatreon-jpg/IsvratEverythingJellyPhysic

| File | What it is |
|---|---|
| `README.md` | the user guide: every control, setting and config entry |
| `TUTORIAL.md` | a step-by-step tutorial for users |
| `BUILD.md` | this file: how to build and check the DLL, and a map of the code |
| `AUDIT.txt` | the audit of the release DLL (see below) |
| `KK_IsvratEverythingJellyPhysic/` | the project: sources and tools |

## What it is

- **One managed .NET 3.5 assembly.** No native code: no P/Invoke, no
  `DllImport`, no function pointers, no embedded files.
- **Nothing that leaves the machine.** No networking of any kind: no
  `System.Net`, web, HTTP, sockets, WebSockets, pipes or `UnityWebRequest`/`WWW`.
- **Nothing loaded at runtime.** No `Assembly.Load*`, `Reflection.Emit`,
  code generation, `Type.GetType` by assembly name, `AppDomain` scans, process
  starts or registry access.
- **Optional integrations** (NodesConstraints, XUnity AutoTranslator) are found
  through BepInEx's own plugin list by GUID, only if they are already loaded.
- **Nothing an antivirus reads as a loader** (1.0.2, after Windows Defender
  flagged the DLL): no `unsafe` code (so no request to skip .NET
  verification), no unmanaged memory (`Marshal.AllocHGlobal`/`Copy`), no
  pinned pointers (`GCHandle`), no native function-pointer delegates, no file
  time stamping. The dead native-kernel path these came from is gone. The DLL
  carries its file details (company, description, copyright).

`tools/audit_dll.ps1` checks all of the above on any built DLL with Mono.Cecil
and prints every assembly and namespace the plugin references. Every release
build runs it and stops on any finding; `AUDIT.txt` is its output for the
release DLL.

## Requirements

- .NET SDK 6 or newer (`dotnet --version`). The project targets `net35`; the
  reference assemblies come from the NuGet package
  `Microsoft.NETFramework.ReferenceAssemblies.net35`.
- A Koikatsu install (with CharaStudio) that has:
  - BepInEx 5 (`BepInEx\core\BepInEx.dll`, `0Harmony.dll`);
  - KKAPI (`BepInEx\plugins\KKAPI.dll`);
  - BepisPlugins (`BepInEx\plugins\KK_BepisPlugins\ExtensibleSaveFormat.dll`).

  Built and tested against BepInEx 5.4.23.5, KKAPI 1.48.1,
  ExtensibleSaveFormat 21.1.4.1.

## Build

```
cd KK_IsvratEverythingJellyPhysic
dotnet build -c Release -p:KoikatsuDir="D:\Games\Koikatsu"
```

The output is `bin\Release\IsvratEverythingJellyPhysic.dll`. The release ships
it renamed to `KK_IsvratEverythingJellyPhysic_1.0.dll` (the file name does not
matter to BepInEx).

Check it:

```
powershell -ExecutionPolicy Bypass -File tools\audit_dll.ps1 bin\Release\IsvratEverythingJellyPhysic.dll "D:\Games\Koikatsu\BepInEx\core\Mono.Cecil.dll"
```

It ends with `RESULT: clean`, or lists what it found and exits with code 1.

## Layout

| Folder | What it is |
|---|---|
| `MeinaForge/MeinaForge/` | the plugin entry point (`MfPlugin`), the window host (`MfShell`), the drawing layer (`MfTheme`), config migration |
| `MeinaForge/HS2Studio.SoftBody/` | the mesh engine (tissue lattice, breast volume, contact, skinning) and the main window (`IejQuick`) |
| `MeinaForge/MeinaForge.Compatibility/` | small helpers for the .NET 3.5 runtime |
| `Jelly/` | the bone engine (27 zones) |
| `tools/audit_dll.ps1` | the DLL audit described above |
| `tools/glyph_sheet/` | renders every pictogram of the window to a PNG without Studio (`dotnet run -c Release glyphs.bin`, then `python sheet.py glyphs.bin sheet.png`) |
| `tools/deadcode/` | reachability-based dead code removal (Roslyn from the .NET SDK): roots are what Unity, BepInEx, Harmony and KKAPI call by themselves; see the header of its `Program.cs`. Modes: `--report`, `--apply`, `--writeonly` (fields never read), `--emptyifs`, `--tidy` (empty and bare blocks, locals never read with a pure initializer - run until it reports 0), `--unreachable`. After the source changes it should report 0 everywhere. |

The folder and namespace names `MeinaForge` / `HS2Studio.SoftBody` are kept
from the project the mesh engine is based on (MeinaForge 1.3.3). Saved data
IDs (`hs2.hs2studio.softbody`, `maksim.kk.bellythighphysics`) are kept as well,
so scenes saved with earlier versions still load.

## Code map

**Start-up.** `MeinaForge/MeinaForge/MfPlugin.cs` is the BepInEx plugin. It
boots the window host (`MfShell`), the mesh engine (`HS2Studio.SoftBody/SbMain`)
and the bone engine (`Jelly/BellyThighPhysicsPlugin`).

**A frame, mesh engine** (`HS2Studio.SoftBody/`):

1. `SbRig` (Harmony on the character's LateUpdate) reads the animated pose and
   hands each soft body part (`SbSkinRegion`) to `SbShellAsync`.
2. `SbShellAsync` solves the parts on background threads: the tissue lattice
   of thighs, calves and arms (`SbLowerTissue`, `SbLowerTissueVolume`), the
   breast/butt volume (`SbVolumeCore`), contact (`SbContact*`).
3. `SbSkin` maps the solved lattice back onto the skin vertices and uploads
   the mesh on the main thread; `SbAccessoryFollow` / `SbCloth` carry
   accessories and clothes along. A body (1.0.7) or garment (1.0.16) whose
   vertices did not change since its last upload is not uploaded again
   (`SameAsUploaded` / `RememberUpload`).
4. Clothes follow the skin bound to its triangles by proximity
   (`SbSkin.BuildForCloth` -> `BuildForClothSpatial`, runtime
   `ClothRowsFollow`): breast garments, skirts, every garment on the butt
   and legs and - 1.0.16 - sleeves. One region per garment and kind
   (`ClothSpatialKind`: 0 breasts, 1 butt and legs, 2 arms); the arm parts
   find a sleeve by its arm bones (`SbGame.IsArmClothBone`), and the
   breasts' and butt's regions leave points skinned half or more to those
   bones to the arms' region (`ArmOwnedVerts`). The three-nearest-points
   binding by bones is gone (1.0.16). It ends in the cloth floor
   (`ClothSkinFloor`, 1.0.15, 1.0.16): a garment point within 3 cm above
   the skin (or up to 1 cm inside it) keeps 90 % of its gap over the skin
   of the current pose (one inside: no deeper), plus 5 % of the skin's
   outward motion (up to 2 mm), whatever the flesh does. Proximity-bound
   tight garments also draw the skin back under them
   (`SkinUnderPullRange`, as far as the physics moved it + 2 mm). The
   floor's counts are logged 8 s after a build (`SbSkin.FloorStat`).

**A frame, bone engine** (`Jelly/`):

1. `BellyThighPhysicsController` (one per character) holds the zones, their
   bones (`BoneMap`, `CarryDefs`) and settings.
2. `JiggleDriver` (same file) steps every zone's bones once per frame: a
   damped spring per bone (`JellyTissue.Step`), driven by how the bone's rest
   point accelerates, then writes the offset on top of the animated pose and
   takes it off again before the next frame.
3. `JellyTissue` turns the zone settings (speed, mass, bounce, ...) into the
   spring and builds the levels (`Profile`; the window shows only the
   standard) and the physics styles (`StyleProfile`).

**Physics styles** (breasts, butt, thighs; `HS2Studio.SoftBody/SbStyle.cs`):
Soft / Standard / Realistic, and Game = the part switched off. A style is
the standard, its own tissue character and one amplitude ratio
(`SbStyle.Amplitude`), the same in both engines: mesh `SbRegions.StylePreset`
(breast amplitude through `SbStyle.BreastDrive`, lattice through
`TissueAmount`), bones `JellyTissue.StyleProfile` (`MotionAmount`).
`SbUI.QuickApplyStyle` sets both engines of the part. Saved as
`<part>.Physics Style` (mesh) and `zst` (bones); load-time level migrations
run only for saves that have no style. The breast's styles have a revision
(`SbStyle.BreastRevision`, saved as `mune.Style Revision` and `bsr`): a
breast saved under an older one takes its style's current settings on load -
Standard and Realistic, Soft only from before revision 3 (1.0.16: revision
4 - Standard is revision 3's Realistic, `SbRegions.StandardBreast`; Realistic
the strong one).

**Every Nth solve** (`SbSkin.EveryNthSolve`, 1.0.16): cloth with little
following, cloth shading and body tangents run every N frames counted in the
character's own solves (`SbChara.SolveTick`, `SolveStride`), never in
`Time.frameCount` - with Balanced/Fast strides the two could never meet.

**Normals snapshot** (`SbSkinnedNormals`, 1.0.16): `Snapshot` on the main
thread takes only the bone matrices; the fallback vertices' skin matrices
and their inverses (`SkinFallback`, managed `AffineInverse`) are made at the
start of `RunStages` / `RunSerial`, on the stages' thread.

**Engine of a part** (`SbUI.Jelly.cs`): `EngineIsMesh` shows the engine that
is on, otherwise the one remembered in `_preferBones`, per character and
zone (`EngineKey`). Set by the Mesh | Bones choice (`USetEngine`) and when a
zone is switched off (`USetZone`), so Game and back keeps the engine.

**Breast volume guards** (`SbVolume.Solve`): NaN or more than 2 m of motion →
`Motion.Reset`; a fold (`Motion.MinJ <= 0`) held for `FoldHoldS` with nothing
touching it → `Motion.Reset`, counted in `FoldResets` and logged by
`SbChara.LogFoldResets`. A folded breast does not rest (`RestCheck`);
`RestKey` folds every setting that shapes the settled breast, so a slider or
style wakes it.

**Frame cost in the log**: `SbChara.PollSettle` logs the clothes floor's
counts 8 s after a build, then measures from 10 to 20 s after it - when the
build's own work has settled - and logs "frame cost 10-20 s after the build"
(`PerfLine`): the mesh engine's main-thread segments (`PerfSeg`, timed in
`SbSkin.TickOwnerInner` and `FrameJobDispatch`), uploads, the wait for the
worker, the worker job, this character's `Update`, the plugin window
(`SbMain.PerfGuiMs`), the bone engine, garbage collections and the whole
frame.

**Window** (rebuilt in 1.0.2):

| File | Role |
|---|---|
| `MeinaForge/MeinaForge/MfShell.cs` | The host: open shortcut (Ctrl+J and *OpenShortcut*; no toolbar button since 1.0.13), the window's place and size, the character on screen (the one selected in the Workspace), input blocking under the window. |
| `HS2Studio.SoftBody/IejQuick.cs` | The window: home (zone tiles), a zone (engine, strength, physics style, the sliders of that engine, back to the standard or the style) and settings. |
| `HS2Studio.SoftBody/IejKit.cs` | Its look: palette, switch, slider, segments, badges, cards. |
| `HS2Studio.SoftBody/IejGlyphs.cs` | Every picture as a signed distance field - pure math, so the same file renders to a PNG for checking. |
| `MeinaForge/MeinaForge/MfTheme.cs` | The drawing layer under it: UI scale, labels, rounded shapes, hover, scroll bar, tooltip. |
| `HS2Studio.SoftBody/SbUI.Jelly.cs` | The window's link to both engines (`SbUI.Quick*`): engine per zone, switches, levels, and what a zone's sliders write to (`QuickKnob*`). |
| `HS2Studio.SoftBody/SbUI.cs` | SoftBody's Studio side: registers the character behaviour, the global on/off switch. |
| `Jelly/JellyUI.cs` | The bone controller of the character on screen. |

Every slider is bound to the settings field its engine reads every frame:
bone zones `JellyTissue.Prepare`, mesh lattice `SbLowerTissueVolume` (a
settings hash re-configures the lattice on change), mesh breast `SbVolume`
(read every step). The window is English only; the old big window, its
pages, the preset library and the four-language text table were removed in
1.0.2. The main game (outside Studio) keeps its own simple window in
`Jelly/BellyThighPhysicsPlugin.cs`.

**Self-test.** `HS2Studio.SoftBody/SbSelfTest.cs`: commands read from the
config entry `[SoftBody - Diagnostics] SelfTestCmd` (see the README).

## Threads

The mesh engine solves each character's body parts on background threads: one
lane per character, plus the shared worker threads (config `[Physics]
WorkerThreads`, by default the logical cores minus two, at most 14; 0 = no
parallel work). All of them run below the game's own priority. They only
touch the plugin's own arrays; Unity objects are read and written on the main
thread.
