# IsvratEverythingJellyPhysic 1.0 — source code

The complete source of `KK_IsvratEverythingJellyPhysic_1.0.dll` (Koikatsu)
and `KKS_IsvratEverythingJellyPhysic_1.0.dll` (Koikatsu Sunshine). Both release
DLLs are built from exactly these files; the few places where the games
differ are under `#if KKS`.

Repository: https://github.com/dinpatreon-jpg/IsvratEverythingJellyPhysic

| File | What it is |
|---|---|
| `README.md` | the user guide: every control, setting and config entry |
| `TUTORIAL.md` | a step-by-step tutorial for users |
| `BUILD.md` | this file: how to build and check the DLL, and a map of the code |
| `AUDIT.txt` | the audit of the Koikatsu release DLL (see below) |
| `AUDIT_KKS.txt` | the audit of the Koikatsu Sunshine release DLL |
| `KK_IsvratEverythingJellyPhysic/` | the project: sources and tools |

## What it is

- **One managed assembly** (.NET 3.5 for Koikatsu, .NET 4.6 for Koikatsu
  Sunshine). No native code: no P/Invoke, no
  `DllImport`, no function pointers, no embedded files.
- **Nothing that leaves the machine.** No networking of any kind: no
  `System.Net`, web, HTTP, sockets, WebSockets, pipes or `UnityWebRequest`/`WWW`.
- **Nothing loaded at runtime.** No `Assembly.Load*`, `Reflection.Emit`,
  code generation, `Type.GetType` by assembly name, `AppDomain` scans, process
  starts or registry access.
- **Optional integrations** (NodesConstraints, XUnity AutoTranslator) are found
  through BepInEx's own plugin list by GUID, only if they are already loaded.
- **Nothing an antivirus reads as a loader**: no `unsafe` code (so no request
  to skip .NET verification), no unmanaged memory (`Marshal.AllocHGlobal` /
  `Copy`), no pinned pointers (`GCHandle`), no native function-pointer
  delegates, no file time stamping. The DLL carries its file details
  (company, description, copyright).

`tools/audit/` checks all of the above on any built DLL with Mono.Cecil (the
copy in `BepInEx\core`) and prints every assembly and namespace the plugin references. Every release
build runs it on both DLLs and stops on any finding; `AUDIT.txt` and
`AUDIT_KKS.txt` are its output for the release DLLs.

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
- For the Koikatsu Sunshine DLL: the .NET Framework 4.6 reference assemblies
  (the targeting pack when it is installed, otherwise the SDK takes the NuGet
  package) and a Koikatsu Sunshine install (with CharaStudio) that has
  BepInEx 5, KKSAPI (`BepInEx\plugins\KKSAPI.dll`) and BepisPlugins
  (`BepInEx\plugins\KKS_BepisPlugins\KKS_ExtensibleSaveFormat.dll`). Built
  against BepInEx 5.4.23.2, KKSAPI 1.42.2, ExtensibleSaveFormat 20.0
  (BetterRepack R12).

## Build

```
cd KK_IsvratEverythingJellyPhysic
dotnet build -c Release -p:KoikatsuDir="D:\Games\Koikatsu"
```

The output is `bin\Release\IsvratEverythingJellyPhysic.dll`. The release ships
it renamed to `KK_IsvratEverythingJellyPhysic_1.0.dll` (the file name does not
matter to BepInEx). The build is deterministic: the same sources give the
same DLL, byte for byte.

Koikatsu Sunshine (Unity 2019, .NET 4.6; `KKS` is defined):

```
dotnet build -c Release -p:Game=KKS -p:KoikatsuDir="D:\Games\KoikatsuSunshine"
```

The output is `bin\Release\KKS\IsvratEverythingJellyPhysic.dll`, shipped as
`KKS_IsvratEverythingJellyPhysic_1.0.dll`.

Check it:

```
dotnet build tools\audit -c Release -p:CecilPath="D:\Games\Koikatsu\BepInEx\core\Mono.Cecil.dll"
dotnet tools\audit\bin\Release\net10.0\audit.dll bin\Release\IsvratEverythingJellyPhysic.dll
dotnet tools\audit\bin\Release\net10.0\audit.dll bin\Release\KKS\IsvratEverythingJellyPhysic.dll
```

It ends with `RESULT: clean`, or lists what it found and exits with code 1.

## Layout

| Folder | What it is |
|---|---|
| `MeinaForge/MeinaForge/` | the plugin entry point (`MfPlugin`), the window host (`MfShell`), the drawing layer (`MfTheme`), config migration |
| `MeinaForge/HS2Studio.SoftBody/` | the mesh engine (tissue lattice, breast volume, contact, skinning) and the main window (`IejQuick`) |
| `MeinaForge/MeinaForge.Compatibility/` | small helpers for the .NET 3.5 runtime |
| `Jelly/` | the bone engine (27 zones) |
| `tools/audit/` | the DLL audit described above (a small .NET program; needs the .NET 10 SDK, like `tools/deadcode/`) |
| `tools/glyph_sheet/` | renders every pictogram of the window to a PNG without Studio (`dotnet run -c Release glyphs.bin`, then `python sheet.py glyphs.bin sheet.png`) |
| `tools/deadcode/` | reachability-based dead code removal (Roslyn from the .NET SDK): roots are what Unity, BepInEx, Harmony and KKAPI call by themselves; see the header of its `Program.cs`. Modes: `--report`, `--apply`, `--writeonly` (fields never read), `--emptyifs`, `--tidy` (empty and bare blocks, locals never read with a pure initializer - run until it reports 0), `--unreachable`. It reports 0 everywhere on this source. |

The folder and namespace names `MeinaForge` / `HS2Studio.SoftBody` come from
the project the mesh engine is based on (MeinaForge). The saved data IDs are
`hs2.hs2studio.softbody` (mesh) and `isvrat.kk.bellythighphysics` (bones;
where a card or scene has none, `BellyThighPhysicsPlugin.LegacyDataId` -
EverythingJelly's - is read, and it is cleared when the plugin writes its own).

## Code map

**Start-up.** `MeinaForge/MeinaForge/MfPlugin.cs` is the BepInEx plugin. It
boots the window host (`MfShell`), the mesh engine (`HS2Studio.SoftBody/SbMain`)
and the bone engine (`Jelly/BellyThighPhysicsPlugin`). While the plugin has
no config file, `CarryOverConfig` renames the one under `MfPlugin.LegacyGuid`
(or copies MeinaForge's / SoftBody's); `MoveConfigFile` does the same for
the bone engine's file under the legacy data id.
`[BepInIncompatibility(LegacyGuid)]` keeps a second copy under that GUID
from loading next to this one.

**A frame, mesh engine** (`HS2Studio.SoftBody/`):

1. `SbRig` (Harmony on the character's LateUpdate) reads the animated pose and
   hands each soft body part (`SbSkinRegion`) to `SbShellAsync`.
2. `SbShellAsync` solves the parts on background threads: the tissue lattice
   of thighs, calves and arms (`SbLowerTissue`, `SbLowerTissueVolume`), the
   breast/butt volume (`SbVolumeCore`), contact (`SbContact*`).
3. `SbSkin` maps the solved lattice back onto the skin vertices and uploads
   the mesh on the main thread; `SbAccessoryFollow` / `SbCloth` carry
   accessories and clothes along. A body or garment whose vertices did not
   change since its last upload is not uploaded again (`SameAsUploaded` /
   `RememberUpload`).
4. Clothes follow the skin bound to its triangles by proximity
   (`SbSkin.BuildForCloth` -> `BuildForClothSpatial`, runtime
   `ClothRowsFollow`): breast garments, skirts, every garment on the butt
   and legs, and sleeves. One region per garment and kind
   (`ClothSpatialKind`: 0 breasts, 1 butt and legs, 2 arms); the arm parts
   find a sleeve by its arm bones (`SbGame.IsArmClothBone`), and the
   breasts' and butt's regions leave points skinned half or more to those
   bones to the arms' region (`ArmOwnedVerts`). It ends in the cloth floor
   (`ClothSkinFloor`): a garment point within 3 cm above the skin (or up to
   1 cm inside it) keeps 90 % of its gap over the skin of the current pose
   (one inside: no deeper), plus 5 % of the skin's outward motion (up to
   2 mm), plus `ClothOffsetM` faded in over the first 3 mm of the skin's
   motion (`ClothOffsetRampM`), whatever the flesh does. Proximity-bound
   tight garments also draw the skin back under them (`SkinUnderPullRange`,
   as far as the physics moved it + the same room). The floor's counts are
   logged 8 s after a build (`SbSkin.FloorStat`). These numbers are
   `SbSkin` statics (`ClothFloorKeep`, `ClothFloorBandM`,
   `ClothFloorInsideM`, `ClothFloorClearShare`, `ClothFloorClearM`,
   `ClothOffsetM`) written by `SbMain.ApplyClothFit` from
   `[SoftBody - Clothes]` - the Clothes page's **Through the body**
   (`IejQuick.ClothFitSection`), global for every character.

**Contact tuning** (`SbMain.ApplyContactTune`, `[SoftBody - Contact]`
ThicknessMm / PassesThroughAtCm / GiveWay; the settings page's "Contact -
how bodies press", `IejQuick.ContactSection`; saved with the scene as the
extras `ct` / `cd` / `cg` in `ForgeHost.ExportExtras`): `ContactThickM` is
added to every capsule in `SbChara.AddSources` (lattice push, lattice
imprint, breast capsule fallback) and in the bone engine's `SkinContact`;
`ContactDeepM` is the pass-through depth of `SbLowerTissue.ApplyContact` and
`SkinContact` (faded 0.7x-1.3x) and scales the lattice imprint
(`SbLowerTissueVolume.Imprint`, full to 5/7, gone at 9/7);
`ContactGiveWay` scales the push rate (18/s) in both and the lattice's step
per frame (1 cm). Clothes reach (`ClothesReachM`, 0.02-0.25 m,
`SbMain.ClothReachMaxM`) is a slider written on release
(`IejQuick.ClothReachSlider`) - it rebuilds every character - and binds
clothes only.

**Thigh on the mesh** (`SbLowerTissue`, `SbStyle`): the thigh's share of
the lattice motion is `SbStyle.ThighGain` (x1.56), its skin ceiling
(`SkinLimitAt`) only `ThighCeilGain` (x1.2), both blended to 1 toward the
butt. `SkinLimitAt` joins the rise from the edge (`SkinSlope`, `SkinRamp`)
and the radius cap (`SkinRadiusShare` x `SkinRoundCap` 1.25) in a soft
minimum, rise·cap/√(rise² + cap²): a round swell with no corner where the
two meet, its middle as far out as a hard minimum would allow; the body's push is `ThighPushForward` / `ThighPushLateral` (0.45 /
1.25). Rest calming: after `RestDelay` s with `LastIntensity` below
`RestQuiet`, the thigh-owned nodes (`thighOwn`) get extra velocity damping
that ramps over `RestRamp` s up to `RestBrake` per second.

**Thigh on bones** (`BellyThighPhysicsController`, `JellyTissue`): drawn
gains `OffsetDrawGain` / `SideDrawGain` (sideways 1.2) /
`ForwardDrawGain`; the drawn ceiling is `groupClamp` x
`JellyTissue.DrawnCeiling` (1.3), soft knee from 70 %, and `ReapplyStored`
caps at `MaxOffset` x `GroupMaxScale` (thigh 1.3). `cf_s_thigh03_L/R`
ride the thigh at 30 % (`CarryDefs`).

**Joint swings** (`BellyThighPhysicsController`, `JellyTissue`): capped in
degrees (`SwingCap`), then drawn with `SwingDrawGain` (hips 1.3, shoulders
0.65, fingers 2) as q^gain about the swing's own axis
(`Quaternion.SlerpUnclamped`); the shoulder flesh (`cf_s_shoulder02`) has
`OffsetDrawGain` 0.5.

**ClothingHelper.** `SbRenderSync` keeps ClothingHelper's shadow proxy in
step with a deformed body. It is hooked in `SbMain.Start` (after every
plugin's Awake), and the proxy type is looked up only in the loaded
plugins' assemblies - not by `AccessTools.TypeByName`, whose scan of every
assembly makes HarmonyX log warnings about unrelated ones.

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

**Physics modes** (breasts, butt, thighs; `HS2Studio.SoftBody/SbStyle.cs`):
Soft / Standard / Realistic, and Game = the part switched off. A mode is
the standard, its own tissue character and one amplitude ratio
(`SbStyle.Amplitude`), the same in both engines: mesh `SbRegions.StylePreset`
(breast amplitude through `SbStyle.BreastDrive`, lattice through
`TissueAmount`; the breast's Standard is `SbRegions.StandardBreast`), bones
`JellyTissue.StyleProfile` (`MotionAmount`). `SbUI.QuickApplyStyle` sets both
engines of the part. The window switches modes through
`IejQuick.SwitchStyleKeepSliders`: it records the sliders of both engines
(`Knobs`), applies the mode (its hidden fields too: mass offset, root
firmness, rebound, response, tissue amount) and writes the slider values
back, so a mode never moves a slider; back from Game the zone comes on with
its own sliders. The reset button and a double-click take the mode's values
(`QuickKnobStyleReference`). Saved as `<part>.Physics Style` (mesh) and `zst`
(bones). The breast styles carry a revision number (`SbStyle.BreastRevision`,
saved as `mune.Style Revision` and `bsr`): a breast saved under a lower
revision takes its style's current settings when it loads.

**Every Nth solve** (`SbSkin.EveryNthSolve`): cloth with little following,
cloth shading and body tangents run every N frames counted in the
character's own solves (`SbChara.SolveTick`, `SolveStride`), never in
`Time.frameCount` - with Balanced/Fast strides the two would never meet.

**Normals snapshot** (`SbSkinnedNormals`): `Snapshot` on the main thread
takes only the bone matrices; the fallback vertices' skin matrices and their
inverses (`SkinFallback`, managed `AffineInverse`) are made at the start of
`RunStages` / `RunSerial`, on the stages' thread.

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

**Window**:

| File | Role |
|---|---|
| `MeinaForge/MeinaForge/MfShell.cs` | The host: open shortcut (Ctrl+J and *OpenShortcut*), the window's place and size, the character on screen (the one selected in the Workspace), input blocking under the window. |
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
(read every step). The window is English only. The main game (outside
Studio) has its own simple window in `Jelly/BellyThighPhysicsPlugin.cs`.

**Self-test.** `HS2Studio.SoftBody/SbSelfTest.cs`: commands read from the
config entry `[SoftBody - Diagnostics] SelfTestCmd` (see the README), only
while Debug mode (log) is on. The entry is hidden from ConfigurationManager
(`MeinaForge/MfConfigHidden.cs`) and emptied after each command; `dumpmesh`
and `capture` write into `UserData\IsvratEverythingJellyPhysic\SelfTest`
only (`SbSelfTest.OutFile`).

**Scene settings.** The bone engine's advanced settings and the Extras saved
in a scene (`JellySceneController`, key `g`) hold only while that scene is
open: `JellySceneSettings` notes the user's own values before a scene sets
them, sets them without saving the config, and puts the user's values back
on Clear, on a scene without them, and on quit. BepInEx saves every entry's
current value whenever any entry of a file changes, so right after such a
save (`SettingChanged`) `JellySceneSettings.WriteOwn` writes the file again
with the user's values swapped in silently (`SetSilently`, the entry's
private `_typedValue`, no change event) - a scene's values never reach the
config file. Import (merge) is skipped; the master switch is never taken
from a scene.

**Shared meshes.** The mesh engine writes only its own copy of a mesh
(`SbSoft.ResolveWritableMesh`): never the shared asset it was captured from,
and in place only into a mesh no other renderer draws (`DrawnByOthers`).
When a third party keeps putting the shared mesh back, or swaps in a mesh
another renderer draws, that renderer is left alone for 30 s (`Yield`).

**Conflicts.** `MfPlugin.FindConflicts` looks for other copies of the
plugin; a conflict is shown in an on-screen notice (`MfPlugin.OnGUI`), since
the log is written only in Debug mode.

## Threads

The mesh engine solves each character's body parts on background threads: one
lane per character, plus the shared worker threads (config `[Physics]
WorkerThreads`, by default the logical cores minus two, at most 14; 0 = no
parallel work). All of them run below the game's own priority. They only
touch the plugin's own arrays; Unity objects are read and written on the main
thread.
