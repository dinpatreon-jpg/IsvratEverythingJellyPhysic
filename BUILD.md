# IsvratEverythingJellyPhysic 2.0.0 — source code

The complete source of `KK_IsvratEverythingJellyPhysic_2.0.0.dll` (Koikatsu)
and `KKS_IsvratEverythingJellyPhysic_2.0.0.dll` (Koikatsu Sunshine). Both release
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
it renamed to `KK_IsvratEverythingJellyPhysic_2.0.0.dll` (the file name does not
matter to BepInEx). The build is deterministic: the same sources give the
same DLL, byte for byte.

Koikatsu Sunshine (Unity 2019, .NET 4.6; `KKS` is defined):

```
dotnet build -c Release -p:Game=KKS -p:KoikatsuDir="D:\Games\KoikatsuSunshine"
```

The output is `bin\Release\KKS\IsvratEverythingJellyPhysic.dll`, shipped as
`KKS_IsvratEverythingJellyPhysic_2.0.0.dll`.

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
| `tools/deadcode/` | reachability-based dead code removal (Roslyn from the .NET SDK): roots are what Unity, BepInEx, Harmony and KKAPI call by themselves, and the public `IsvratJelly` API other plugins call; see the header of its `Program.cs`. Modes: `--report`, `--apply`, `--writeonly` (fields never read), `--emptyifs`, `--tidy` (empty and bare blocks, locals never read with a pure initializer - run until it reports 0), `--unreachable`. It reports 0 everywhere on this source. |

The folder and namespace names `MeinaForge` / `HS2Studio.SoftBody` come from
the project the mesh engine is based on (MeinaForge). The saved data IDs are
`hs2.hs2studio.softbody` (mesh) and `isvrat.kk.bellythighphysics` (bones and
the scene; where a scene has none, `BellyThighPhysicsPlugin.LegacyDataId` -
EverythingJelly's - is read, and it is cleared when the plugin writes its own).
Character cards are never written (`OnCardBeingSaved` is empty in both
controllers) and never read on load.

## Code map

**Start-up.** `MeinaForge/MeinaForge/MfPlugin.cs` is the BepInEx plugin. It
boots the window host (`MfShell`), the mesh engine (`HS2Studio.SoftBody/SbMain`)
and the bone engine (`Jelly/BellyThighPhysicsPlugin`).
`[BepInIncompatibility(LegacyGuid)]` keeps a second copy under that GUID
from loading next to this one. Config files are never carried over from
other plugins or names: a missing file starts with the defaults.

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
   `RememberUpload`). A renderer's bones are read once a frame
   (`SbGame.BonesNow`: each read of `SkinnedMeshRenderer.bones` makes an
   array) and a mesh's bone weights once while it keeps its vertex count
   (`SbGame.BoneWeightOf`). A breast's soft contact solve sleeps
   (`SbVolume.SoftAsleep`) once 30 solves in a row had nothing to do
   (`SbContactSoft.Step` returned false) while nothing can touch it: no body
   surface or scene object near (`cSurfaceOn` / `cObjOn`, which keep only
   triangles near the breast) and no hand collider's box, grown by its
   radius and 2 cm, meeting the breast's hand box (`SoftCollidersNear`).
   Its state is at rest and waits as it is; the first solve with something
   near runs as always. The nipple is ordinary skin of the breast's soft
   contact: nothing moves it apart from the skin around it.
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
   (one inside: no deeper), plus 5 % of what the skin comes out ahead of
   the garment - its outward motion less the garment's own - (up to
   2 mm), plus `ClothOffsetM` faded in over the first 3 mm of the skin's
   motion (`ClothOffsetRampM`), whatever the flesh does. Proximity-bound
   tight garments also draw the skin back under them (`SkinUnderPullRange`,
   as far as the physics moved it + the same room, by what the garment
   triangle over the point misses of the skin's motion). A garment
   triangle holds only the skin it lies on (`BindSkinUnder`): of the
   triangles within the 10 mm gap a body point takes one whose corners'
   bound skin points stand, in the bind pose, nearest to the point's own
   bind position - within `SkinUnderPatchM` (15 mm) and within
   `ClothRideNearM` of the nearest such triangle; `SkinUnderPhases` ends
   with the count and the first ids of the points whose nearest triangle
   is on other skin. A thigh band's triangles otherwise hold the other
   leg's skin where the thighs meet (38 of 194 held points on the test
   scene), and that skin is drawn back under a garment that moves with
   another limb: the thigh's faceting reads 95-98 mm there, 15-18 mm with
   each band on its own leg. The room is for a
   garment behind its skin; one that rides its skin gets none on either
   side: taken from the skin's whole motion it lifts the points over every
   facet that faces the motion (on a breast pushed aside the nipple's
   steep facets, up to the whole room) and draws the skin in under a
   garment's rim. The floor's counts are
   logged 8 s after a build (`SbSkin.FloorStat`). These numbers are
   `SbSkin` statics (`ClothFloorKeep`, `ClothFloorBandM`,
   `ClothFloorInsideM`, `ClothFloorClearShare`, `ClothFloorClearM`,
   `ClothOffsetM`) written by `SbMain.ApplyClothFit` from
   `[SoftBody - Clothes]` - the Clothes page's **Through the body**
   (`IejQuick.ClothFitSection`), global for every character.
   A garment row moves by its body field and, close to the skin, by the
   skin it is bound to (`ClothBoundDelta`: the shown motion of the bound
   triangle's three corners less the field, by `ClothBoundShare` - whole up
   to 8 mm above the skin or 3 mm inside it, none from 25 mm above or 10 mm
   inside). A row is bound to its own skin: where two parts of the body
   press together in the pose the garment is built in (thigh against
   thigh), the nearest skin of that pose can be the other part's, and a
   stocking bound to the other leg's skin rides that leg. Of the body
   triangles within `ClothRideFarM` (25 mm) in the present pose the row
   takes the one nearest in the bind pose (`OwnSkinTriangle`; `BodyBind`
   is the body's bind vertices in the garment's bind space) when the
   plain nearest one is more than `ClothRideNearM` (8 mm) further away
   there; the build line counts them ("bound to their own skin past
   nearer skin"). The surfaces' normals do not tell the two parts apart
   near the line they meet along, and a fixed bind-pose distance does not
   either where the parts are close in the bind pose too (the thighs
   under the crotch, 24 mm).
   A tight garment is on its own skin whatever the flesh does: the
   field averages everything within Clothes reach, around a breast the
   still torso too, so by itself it carries a bra two thirds of the way of
   a breast pushed aside (reach 25 cm) and slides it 8-12 mm over the skin;
   the floors below measure a point from the plane of its bound triangle,
   and a point that slid off a nipple's triangles (about 1 mm wide, 30-45
   degrees steep) reads as inside the skin and is pushed out into a ridge
   over the nipple.
   The body field - the weighted sum over every body sample
   within Clothes reach (`SbClothRows.NbrStart/NbrLocal/NbrW`; one body
   point per 8 mm cell, past a reach of 12.8 cm one per reach /
   `ClothSampleSpan` 16, each weighed by the area it stands for,
   `sampleArea`, so the sums and the confidence stay the 8 mm grid's - a
   bra row reads about 140 samples at 7 cm and about 480 from 12.8 cm on)
   - is the bulk of a garment's cost. The garment field stage
   (`SbSkin.RunClothField`, in `ClothCompute` between the node and the
   push-out passes of `RunClothPrep`) makes both once a frame in one walk
   (`ClothRowsField`, then `ClothBoundDelta`) into
   `SbClothRows.Field/Delta`; the push-out (`ClothRowsPush`) and the follow
   (`ClothRowsFollow`) read them (`Ready`; `DeltaOn` says whether the
   fine contact was in them). The body is split
   into 64 areas of neighbouring points (`SbSkinApplier.ClothAreaOf`, six
   halvings along the longest side, `ClothAreasOf`); each row knows the
   areas it reads (`SbClothRows.Areas`: its samples and its three bound
   corners). `ClothAreasChanged` compares the body's motion and fine
   contact with what the stage last read (`ClothSeen*`, exact float
   compares) and a row whose areas did not change keeps its values from
   the run just before (`Primed`, `LastRun`); rows with nodes, the first
   run, and a contact switch walk every row. Chunks are cut by sample
   count (`_cfd*`). The per-garment perf line ends with the share of rows
   walked and the samples read.
   The ride has three guards. `ClothBoundShare` takes the distance to the
   bound point (`ClothFollowGap0`), not the height over the triangle's
   plane, which stays small beside the triangle. `ClothBoundFade` (build,
   `ClothBoundFadeOf`) takes the ride off cloth that bridges a crease: a
   garment edge whose two ends are bound to places on the body over
   1.5 times the edge apart (+1 mm) spans more skin than its own length
   - a top across a cleavage, cloth in a fold - and riding, it would take
   the whole difference of the two sides' motion on itself; the rows
   within 2.5 cm of such an edge go back to the field (0 at the edge,
   smoothstep to 1). A body-hugging garment has no such edge and no table
   (the test scene's top: 6130 edges, the largest ratio 1.13).
   `ClothRideKeep` lets the ride go in a pose that took the cloth off its
   skin: all of it while the row's distance to its bound point is within
   5 mm of the one it was bound at, none from 20 mm (`ClothRowsGapFade` /
   `ClothGapFade` give the excess); it scales `Delta` where it is read, in
   the follow and in the push-out, the rows keep it whole.
   The floor's hold (`ClothSkinFloor`) eases off over the outer third of
   its band (`ClothFloorBandM`) down to "not through the skin" at the edge:
   no step in the cloth along the line where the band ends. A garment
   hidden while it is displaced goes back to the game's shape at once
   (`ClothPrepare`, `RestoreApplierToOrigAndApply`): the follow does not
   run on a hidden garment, and shown again on a body at rest it would
   keep the swing it was hidden in.

**Contact tuning** (`SbMain.ApplyContactTune`, `[SoftBody - Contact]`
ThicknessMm / PassesThroughAtCm / GiveWay; the Contact page's **All parts**
group, GiveWay shown as Follows a hand, and Thickness under Fine tuning's
bone zones (`IejQuick.DrawContact`,
`ContactSection`; the page opens from the `ContactTile` of the home's Other
row, `ViewContact`). `ContactSection` draws four groups - `_contactKnobs`,
`_breastKnobs`, `_lowerKnobs`, `_backKnobs` - and, under a fold button
(`_contactFine`, this session only; its caption with the count of changed
rows is made again only when that count changes, `_fineCaptionKey`), Fine
tuning's `_fineAllKnobs`, `_fineBreastKnobs`, `_fineLowerKnobs`,
`_fineBoneKnobs`; `_contactEntries` holds all 32 for the reset; the groups
are named by the parts they act on, a caption "How bodies press" with
`ContactWhy` above them says the sliders are one setting for the scene and
act only with a part's Soft contact; `KnobRow` hands each row's short help
to `IejKit.TipAtCursor` over the whole row (`KnobTip`, the text kept per
row; while the slider does nothing - `_knobDimWhy`, from `ZoneDimWhy`: zone
off, Studio Soft Body, physics off, strength 0 %, contact or Soft contact
off - the reason is added and the row drawn dimmed), drawn by
`MfTheme.DrawTooltip` beside the pointer (its delay starts again while a
control is held, its size is kept per text), `_tipCandCursor`); saved with the scene as the
extras `ct` / `cd` / `cg` in `ForgeHost.ExportExtras`; StartsAtMm →
`ContactStartM`, extra `cs`): `ContactThickM` + `ContactStartM` are added
to every capsule in `SbChara.AddSources` (lattice push, lattice imprint,
breast capsule fallback; never below a tenth of the capsule) and in the bone
engine's `SkinContact`; `ContactStartM` also moves every surface a body
shows (`SbSurfaceSet.Skin`: each skinned vertex along its skinned bind
normal, `StartOf` capping a hand at 4 mm in and an arm, a calf, a foot or
the head at 8 - the breasts' soft contact, the lattice's surface contact and
imprint all take it there; below zero the body sinks in that far first,
above it every part moves out in full, up to 30 mm - inside the 4 cm the
surface fill and the receivers reach past the skin, `SbVolume` /
`SbLowerTissueVolume`);
`ContactDeepM` is the pass-through depth of `SbLowerTissue.ApplyContact` and
`SkinContact` (faded 0.7x-1.3x) and scales the lattice imprint
(`SbLowerTissueVolume.Imprint`, full to 5/7, gone at 9/7);
`ContactGiveWay` scales the lattice's push rate (18/s) and its step (1 cm
every 60th of a second), the bone engine's push in `SkinContact` (40/s, at
most 0.35 of the zone's limit every 60th of a second) and the bend's follow
(`BendFollowRate`, below).
The breasts take the same page in the whole-breast move
(`SbVolume.ContactShift`): Follows a hand is the rate the move follows the
touching bodies at (`ShiftFollowHz` × `ContactGiveWay`), Moves as a whole
switches it (`BendAmount`; 0 leaves the dent alone). The move is laid on
what is shown, each shell sample by its `MotionWeight`, so the breast
swings about its root; the dent is the soft contact's (`SbContactSoft`).
`BreastPass`
= the breast's HandPass / ArmPass × ContactDeepM / 0.07 (0.5..4) wherever a
breast's surface set (`SbSurfaceSet.Breast`), its hand box and its object
fill read them. `SpringBackTime` = 6 / Spring back multiplies the dent's
`NeedDownMs`, `FineDownMs` and `ReleaseMs` and divides its rebound
(`ReboundHz`, coarse and fine); `BounceZeta` maps Bounce onto the coarse
rebound's damping (0 → 1, 0.4 → its own 0.15, 1 → a third of it).
The rebound is the damped spring's exact course per axis
(`SbContactSoft.Rebound`: `SpringPrep` makes the pass's `SpringK` once,
`SpringApply` steps it), the same course at any frame rate. A dent asked
deeper than it stands is taken at once, and so is one asked while the skin
stands on the other side of its rest, over 120 degrees from the ask (swung
out after a release): the body is there, and on the spring the skin would
stand in it for the frames the spring takes to come round. A slide that
only turns along the skin stays on the spring.
At the standard values the breast keeps its own tuning.
The soft breast's press is described under **The breast's soft contact**
below.
`ForgeHost.ExtraEntries` lists every one of these entries, so
`JellySceneSettings` keeps the user's own value under a scene's. Clothes
reach (`ClothesReachM`, 0.02-0.25 m, `SbMain.ClothReachMaxM`) is a slider
written on release (`IejQuick.ClothReachSlider`) - it rebuilds every
character - and binds clothes only; `SbMain.ClothFollowMeters` reads it
alone.

**The breast's soft contact** (`SbVolume.Solve`: `ContactBegin` →
the cage's steps, which feel no contact → `Motion.Shown` → `ContactShift` →
`ContactPro` → `SoftStep` → `SbContactSoft.Step`). First the whole breast
moves out of the way (`ContactShift`): `ShiftTarget` fits one translation
to the shell samples' needs (`SbSurfaceSet.LineNeed` on the breast before
the move), each less the dent it keeps first (need − K·tanh(need / K), K =
`ShiftKeepM`, Dents before it moves, 10 mm), the share taken growing with
the pressed area (`SoftForceA0Cm2`),
capped at `ShiftSpanMax` of the breast's depth through a tanh knee;
`ShiftFollow` holds it at `ShiftFollowHz` (40, a constant) a second (x Follows a hand), never
more than `ShiftLagM` (x `Frame.Units`) behind its target - a fast press
takes the breast along instead of sinking into the skin first - lets go at
once and swings back on the breast's own spring (`OwnZeta` through
`SbMain.BounceZeta`, at least `ShiftZetaMin`). The speed it hands the
breast is at most `ShiftPushSpeed` and the breast's modal ω x
`ShiftThrowM`, so a slap throws it no further than that past the hand (the
move, its hold and `ShiftLagM` are in metres, the bodies' speed
`cShiftBodyV` in m/s).
A body that passes through the breast (`ShiftPassed`: the hold dropped
while a sample of this frame or the last was past Passes through at -
`SbSurfaceSet.Query.NeedGate` below 1: the pass part of the gates
`LineNeed` used on it, without the thin body's `Chord` -
by more than the bodies' own speed, this frame's or the last's, could
take away in a frame) leaves the hold at its target and the swing back at
`ShiftCalmZeta` at least (`cShiftCalm`, until the breast is at rest or a
body pushes it again): without it the target would fall from the whole
hold to nothing in a frame and the breast swing through the hand at its
own small damping, each swing meeting the hand again - the pops of a hand pushed
through. `ShiftSquashFields` (Flattens, `ShiftFlatShare` σ, 0.5) shapes
the move before `ShiftMove`: along the press's way `cShiftSqDir` (set by
the first hold, turned toward the hold's way at the hold's pace - by
the angle between them (`TurnToward`), of which 1 −
e^(−dt·ShiftFollowHz·Follows a hand) is taken a step, so the angle left
falls alike at any frame rate and a press from the other side turns it
round; a straight blend of the two ways stands still for an opposite press
above 58 fps and flips in one frame below - turned with the pose as the hold
is, cleared at rest) each cage node lies a share ξ of the way from the
breast's far end (the furthest node along it: the chest, or the far flank)
to the pressed side (the soft centre, e^(−a/0.05 span), of the nearest
moving nodes). It moves the whole move less A·(1 − ξ²) along the way, A =
σ x the move along it, bent over a tanh knee past a fifth of that length -
the pressed side moves whole, so the dent under the body is unchanged, the
far side least; none while the move points back past rest. The spread field
`cShiftSp` that gives the volume back is (1 − σ') x the plain one less σ'
of its part along the way, plus σ' x 2ξ x the node's offset across the way
from the pressed side's centre (`ShiftFlatForward` 0.3 of its part along
the breast's axis kept), σ' = σ ramped in over the first twentieth of the
length of the move along the way, so the shape takes over without a step.
`ShiftAt` gives each node its move (the plain q + spread when there is no
flattening), `ShiftMove` each cage column its share, each node limited to
`ShiftRoomShare` of its room. `ShiftSpread` solves the spread that keeps
the volume and lays on `ShiftKeepVolume` (0.4) of it: given back whole it
widened the whole breast evenly (a 2 cm press from the front: the middle
ring 34 mm wider), a ball blown up under the hand; the pushed-in flesh shows
as the dent's rise instead. Then the dent (`StepIn`): line needs per
fine point (`LineNeeds`, at most `DeepShare` = Cp.Deep (Touch > Dent up to)
of the flesh's thickness there, `ThickAt`), the coarse need (`DepthNeed`: the
coarse point's depth inside the body to its nearest face, within
`DepthReachMm` - past a body's middle, where that face turns the skin's
way (`SbLowerTissue.FacesSkin`), to the face it came in through
(`ClosestFacing`), as the lattice's contact measures it; measured to the
nearest face, a hand sunk past half its thickness would read as shallow
and the skin around it would spring up round the hand - and `CoarseLine` of its fine points'
line need where that is deeper, the whole no deeper than the line rows'
limit, `DeepShare` of the flesh's thickness, through `SbSurfaceSet.Sat`:
past it the body stands in the skin, a capsule's need as a mesh's), the
coarse solve (`D`), then `FineLevel` on the kernel
exp(-r / (Cp.FineRhoMm x `WidthScale`)): per fine point a line row along
the line's inward direction and a beside row along the nearest body
face's normal (`OutOfBreast` keeps it from pointing out of the breast;
the row's direction turns to the new face by `Cp.DirBlend` per 60th of a
second of game time, 1 − (1 − DirBlend)^(60·dt), the same at any frame
rate).
`BesideRoom` holds a beside row to what its point may still give: no
deeper along its line than the line's limit and no further along the skin
than `SlipMm`; past either the row asks for less than nothing, so the
point comes back at the rows' own pace. Without it a body deeper than the
dent's limit carried the skin with its deep face and slid it sideways
toward the nearest face, neighbours disagreeing - the torn, folded skin
of a hard press. Then `Publish` (the rebound), `SlideSkin`, the rise
(`RiseStep`: of the pushed-in volume v, Cp.VolumeLocalMl x (1 − e^(−b·v /
VolumeLocalMl)) comes up around the dent, b = Touch > Bulge (Cp.SqueezeOut),
over Cp.VolumeWidthMm with Cp.VolumeSolid of it as the coarse solve's own
response - 200 ml / 22 mm / 0.25 at their standard; its spring is stepped exactly, `SpringApply` on a `SpringK` from `SpringPrep`, under-, critically
and over-damped in doubles - an explicit step at its damping would give
a different rise at every frame rate), the objects' hold (`ObjectHold`).
What runs on the team: `Blur` alternates two buffers (one copy back when
the pass count is odd); the rise's first refined level is computed point
by point on the team as `FirstLevel` does, the finer ones after it in
order; `SbContactRefineMesh.RingNormals` (main thread, while the fine
contact is on) builds the bent and the drawn ring normals on two threads
(`RingHalves`), each summed in ring order and smoothed as the one loop did
- all of it the same result to the bit. The exact skin of the refined
mesh (`SkinMidManaged`) runs on the team from `RingParMin` (512) vertices
when the refine levels are valid: `SkinOrder` lists the original parents
once, then each level's new vertices (kept while the level set stands),
`SkinPre` skins the parents in parallel and `SkinLevel` each level with
per-worker lanes (`skLaneA` / `skLaneB`) - the same result to the bit. The
ring around the touched keys is walked again only when they change
(`RingSame`: the same keys in the same order and the same zone triangles
mark the stored `ringKeys` / `ringTris` again). The Contact page's
breast sliders (**Breasts** and Fine tuning's breasts) write these statics
in `SbMain.ApplyContactTune`: Dents before it moves → `SbVolume.ShiftKeepM`,
Flattens → `ShiftFlatShare`, Dent width → `SbContactSoft.WidthScale` (the
fine kernel is rebuilt in `Step` when its width changes), Calm after a
touch → `ShiftZetaMin` (the floor of `OwnZeta`, scaled by Bounce through
`BounceZeta`: Bounce 0 is straight back whatever it says), Side slip → `SlipMm`, Deep follow → `CoarseLine`, Moves up
to → `SbVolume.ShiftSpanMax`, Root gives → `ShiftRoomShare`, Keeps up
within → `ShiftLagM`, Thrown up to → `ShiftThrowM`; `ShiftFollowHz` (40/s)
and `ShiftCalmZeta` (0.7, the least damping of the swing back after a body
passed through) are constants. `SbVolume.ContactKey` folds the sliders in,
so a moved slider wakes a resting breast. Saved with the scene as the
extras `cdk` / `cfl` / `cdw` / `csw` / `css` / `cdf` / `cmm` / `crg` /
`cku` / `cth` (`cbg` Bone guard) and listed in `ForgeHost.ExtraEntries`.
Flattens 0 is the move without the flattening, to the bit.

**Butt, thighs, belly** - the group's Swings back at and Calm after a touch and
Fine tuning's butt, thighs and belly (`ApplyContactTune` too; cfg
`LowerFindsFastCm` … `LowerSwingBack`, extras `lfr` / `lbk` / `lbh` /
`lsb` / `lgi` / `lga` / `lpt`): Finds a fast hand →
`SbLowerTissue.SurfaceReachM` (the reach of the surface search inside a
body and the held depth's step a frame), Bend follows at → `BendFollowRate`,
Holds after a touch → `BendHoldS`, Swings back at / Calm after a touch →
`SbMain.LowerSwingHz` / `LowerSwingZeta` (cfg `LowerSwingsBackHz` /
`LowerSwingBack`, standard `LowerSwingStdHz` 2.5 / `LowerSwingStdZeta`
0.25; a 0 stands for the standard and `SbMain.StandardIfZero` writes the
standard itself back at the bind and on every change (a scene's `lsh` / `lsz` too), so the
sliders start at 0.5 Hz / 0.05: the bend's way back, `BendBackHz` /
`BendBackZeta`, on a spring of its own as the whole breast's move; the
imprint comes back at `ImprintBackHz` = `BendBackHz` x Spring back / 6
(`BendSpringHz`, x1 at its standard), with `LatticeBackZeta`; both springs take
`SbLowerTissue.BackSteps` substeps - w x `BackPace` at the furthest the
swing can reach this frame (`BackReach`: d + speed / w, its energy's
bound) x the step at most 0.4, at most `MaxBackSteps`; a non-finite state
is cleared), Deep dent comes back → `BackStiffenM`
(the way back is √(1 + (d / BackStiffenM)²) times stiffer at depth d,
`BackPace`), Pressed in up to
→ `GuardIn`, Dragged aside up to → `GuardSide` (Bone guard's in and side
shares, and the bend's cap `BendCap` = min(1 − GuardIn·g, GuardSide / g)),
Pass-through scale → `LowerDeepScale` (`LowerDeepM` = `ContactDeepM` x it,
read wherever a lattice reads the pass-through depth: the push, the
imprint's fade, the bend's cap). `ImprintSteepMin` (0.5, a constant) is
the floor of the imprint's depth share under a steep face, and
`ImprintSteepMoreM` (6 mm) the most it goes past its own depth there: the
rim of a dent clears the face's slope, a deep press is not doubled.

**Bone zones** - Fine tuning's (cfg `BoneLetsGoOverS` / `BoneKeepsUp` /
`BoneCarriesSpeed`, extras `blg` / `bku` / `bcs`; statics in `SbMain`, read by
`BellyThighPhysicsController.SkinContact` and `GCol.Update`): Lets go over
→ `BoneLetGoS` (the hold eases to what is asked by keep = e^(−dt/BoneLetGoS)
a frame, the bone held against its own target speed while no body
touches; 0 = at once), Gives way per step → `BoneHoldStep` (the most of the zone's
limit the hold rises by every 60th of a second, x Follows a hand), Carries
speed → `BoneCarry` (the share of the body's speed given to the bone,
`LerpUnclamped` from its own target speed). `BoneFastestMps` (3 m/s, a
constant, x the character's scale): above it a collider's step counts as a
jump and carries no speed. At their standard every path is the one without them.

**Contact timing.** The mesh flesh is shown one frame after the body: in
`SbSkin.TickOwnerInner` each character joins last frame's worker job,
shows it (`ApplyPipelined`), captures this frame's pose and dispatches the
next job (`FrameJobDispatch`). Three things keep a touch from trailing
behind it. A touched character (`SbChara.ContactLive`, set after the join
from `AnyTouched`: any region's `SbVolume.Touched` - the breast's
`ContactBusy`, a lattice's contacted nodes or `BendActive`) is solved every
frame whatever the Performance stride (`StrideFar`). A frame is skipped
only while the next solve's span - the time skipped, this frame and the
next - stays within `SbClock.LongestLive`: past it the rest would be lost
and the flesh would move in slow motion (below about 20 fps every frame is
solved). Pressed in, the bend
follows its mark at Follows a hand's rate (`BendStep`), and the bone push at 40/s.
With **Same frame** (`[SoftBody - Contact]` SameFrame, `SbMain.ContactSameFrame`,
config only) a touched character's job is marked `SameFrameJob` at
dispatch, and `SbFrameEnd.LateUpdate` (execution order int.MaxValue, after
every character's LateUpdate) calls `SbSkin.FinishSameFrameJobs`: it joins
that job (`JoinPendingShellJob`; a worker hang ends it as on the normal
path), clears `Pipe.InFlight` / `Pipe.Applied` and shows it in the same
frame - the next tick finds no job to join and dispatches a new one. The
wait is the job's own time, paid only while a touch changes the flesh: a
result whose upload was skipped as the body already standing
(`SameAsUploaded`) sets `SbChara.LastResultStill`, and the next dispatch
is not marked while it is set (cleared on every result shown). A touch
that stands still then costs no wait; the first changed result after it
shows one frame later, and the frame waits again from the next. A job is
marked only while it fits (`SbChara.SameFrameFits`): `ApplyPipelined`
keeps the character's job time smoothed (`SbChara.JobMsSmooth`, a quarter
per result) and turns it off above `SbSkin.SameFrameOverMs` (8 ms) and on
again at `SameFrameFitMs` (5 ms) or less, so a slow character is shown a
frame later as without the switch instead of halving the frame rate. While
a recorder records every job is marked, still or not.

**Recording** (`SbClock`; Debug mode logs `[SoftBody][Rec]` when it starts
and stops, with its rate and how many frames it drew a second): a
frame-by-frame recorder (VideoExport) sets
`Time.captureFramerate`, and game time then steps by exactly 1 / fps a
frame however long the frame takes. `SbClock.Frame` (in `SbMain.Update`)
reads it once a frame into `SbClock.Capturing`, which the worker threads
read. While it is set every character's job is `SameFrameJob`, no
character skips a frame for its stride or for a late job (`FrameRateFirst`
in `TickOwnerInner`), the longest frame followed in full is
`SbClock.LongestCapture` (0.25 s) instead of `LongestLive` (0.1 s), the
lattice's drive smoothing stays at `DriveTauV` / `DriveTauA`, and
`MfNodesFollow`'s base follow runs on `SbClock.UnscaledDelta` (the
recorder's step). The bone engine's pauses (`SuspendUntil` after an outfit
change, `SuspendFor` at a load) and its reseed count
`JiggleDriver.ClockNow`, advanced once a frame by the recorder's step
(`BellyThighPhysicsPlugin.Update`), so they last as long in a recording
as live; its frame limit is `JiggleDriver.LongestFrame` (the same two
constants, read from `Time.captureFramerate`: the bone engine runs in the
main game too, where `SbMain` does not). The bone engine's joint swings are taken off at the end
of the frame (`RevertSwingsAfterRender`), and VideoExport draws the frame
once more after that: a camera drawing after the revert gets the swings
back for its drawing (`JiggleDriver.ReshowForLateRender` from
`OnPreCullReapply`, revert timing 0) and loses them after it
(`OnPostRenderRevert` on `Camera.onPostRender`, or `EndReshow` at the next
`ReapplyStored`), so the recorded accessories carry the swing the skin was
drawn with.

**Fixed substeps** (`SbVolume.GridSteps`, `SbVolumeCore.GridSteps` /
`InputSpan`, `SbLowerTissue.Step`): every mesh part advances in substeps of
one length, 1 / its rate (`SbPerfTune.VolumeRate` / `LatticeRate`, the
breast never under 30 Hz), whatever the frame took; the frame time only
says how many are due. The last substep runs up to one substep past the
frame's time (`gridAhead` / `stepAhead`), and the shape shown is read
between the last two states at the frame's own time
(`SbVolumeMotion.Shown` with `gridMix`; `SkinField` with `showMix`): the
flesh moves as smoothly as the frames and on time, and a frame that lies
inside a substep already run solves nothing (`SbVolumeCore.RebaseX` lays
the state on the body's new place for the next solve's contact). The
breast's drive reads the body's speed over the game time since its last
solve (`InputSpan`) and spends its change over the span stepped. Every
substep a frame's time needs is run, live as in a recording; only the
time past the longest frame followed (`SbClock.Longest`: 0.1 s live, a
hitch or a load) is let go, so `SbVolumeCore.Advance`,
`SbVolumeMotion.Prepare`, `SbLayeredSupport` and `SbMotionProfile` take
the span as given (the longest frame plus at most one substep;
`SbClock.LongestSpan` 0.5 s only guards a broken value). A touch leaves that grid alone: the soft
contact reads the breast as its motion left it and adds its own move and
dent to what is shown (`ContactShift`, `SoftStep`), so a touched breast
swings as an untouched one does. The thread check (`VerifyShellAgainstSingleThread`) keeps the
grid's state (`SbVolume.GridState`) across its two solves. Timers that
decide a state count game time: the breast rests after `RestHoldS` 0.75 s
settled, a lattice sleeps after `SleepHoldS` 0.75 s quiet. Shares
taken a frame are shares of a 60th of a second, compounded over the frames
between: the lattice's take of the pressing body's speed (`matchShare`),
the bone engine's (half) and its hinge stop's hold, and the caps of the
lattice's and the bone engine's push (scaled by the frame's time up to the
longest frame followed, no other ceiling). The bone engine's target speed
follows over `SmoothTau` as an exact exponential (`JellyTissue.Step`), taken
per pose change: a pose the same as last frame's right after it moved is no
new sample while it is younger than `JellyTissue.SampleHold` (50 ms) and
twice the last gap between changes (`JiggleBone.SinceChange` /
`SampleGap`); its speed, the 25 m/s² jerk cap and the brace are then taken
over the time since the last sample (`SampleSpan`), so a pose another
plugin moves 30 times a second acts at its own rate at any frame rate
(measured per frame, the cap would cut it to a fifth at 141 fps). A swing
joint's big-move test (`SimulateSwing`: the flesh point further than two
bone lengths from the tip snaps it) counts the tip's own travel as made in
1/60 s at most (`BigMoveSpan`, over the frame plus a stepped pose's wait),
so a waving hand's fingers are not snapped at 30 fps at half the speed
that snaps them at 60. Debug mode logs the
share of held frames and of capped samples every 5 s
(`JiggleDriver.LogPoseSamples`). The target's change of speed acts on the
flesh as a force over the frame (`kick` = dVel × Inertia / dt in the
spring's load), not as a jolt at the frame's start, and the damping law
(Rebound on the way back, large-motion damping) is read again at every
substep of the spring (`JellyTissue.Axis`, a quarter radian or less): a
modelled 3 Hz zone swings within about 3 % alike from 24 to 480 fps
(read once a frame with a jolt, up to 16 % less at 24-30 fps on linear
keys).
The pupil's spring takes substeps of at most an 80th of a second. The limb
measure of the contact surfaces (`SbContactSurfaceRig.MeasureLimbs`) runs
on game time, and a surface's speed (`Frame.InvDt`) is its step over that
frame's game time.

**Breast Touch** (`IejQuick.TouchSection` / `BuildTouchKnobs` / `AddTouch`,
on the mesh breast's page): six sliders on the character's
`SbGroupSettings.ContactYield` (`StandardContactYield` 68; the coupling of
the whole breast to a press: its stiffness is the breast's own
(`ModalOmega`²) × the pressed area / `SoftForceA0Cm2 · 4^((50 − yield)/50)`,
so the breast takes gain / (1 + gain) of a press as a whole and the dent
the rest; `SoftForceA0Cm2` 10 cm² gives gain 1 at 6 cm² at 68 - a 20 cm²
press of a palm or an object's end moves the breast three parts to one
dented, a fingertip's 2 cm² sinks in three parts to one move) and its
`ContactPar` fields Deep (the dent's soft cap, `Sat(need, Deep · ThickAt)`),
SqueezeOut, Grip, GripReleaseMs and RiseFinger (`SbContactParams.Find`).
`SbVolume.ContactRegions` reads them every frame; `SbChara.WriteGroupExtra`
saves them as `mune.Contact Yield` and `mune.Contact.<key>` when they differ
from standard; `SbUI.CopyZoneSettings` copies them (and the pupil's Jelly
and Squeeze by) for Apply to everyone. Apply to everyone
(`SbUI.QuickApplyToEveryone`) copies to the characters that are on
(`EveryoneOn`; `QuickEveryoneCount` counts them) and leaves every power
switch as it is; its button arms on the first click for 4 s
(`IejQuick._everyoneArmUntil`) and copies on the second.

**Lattice Touch** (`IejQuick.BuildLatticeTouchKnobs`, `TouchSection(...,
lattice: true)` on the Butt, Thighs, Belly and Pelvis pages, `LatticeTouchZone`):
the zone's `SbGroupSettings.ContactYield` and `ContactPar` SqueezeOut, Grip
and GripReleaseMs, saved for every prefix but `p` (`WriteGroupExtra` /
`ReadGroupExtra`, `<prefix>.Contact.<key>`). `SbLowerTissueVolume.TouchFromSettings`
(each soft solve) hands the butt's and the thighs' (the belly's for both on
the belly) to the lattice; a node takes the butt's by `ButtOwner`
(`SbLowerTissue.Zone`). Moves away scales the bend's amount
(`SbMain.MovesAway`: 68 → x1, 0 → none, 100 → x2), Bulge the bend's bulge (at
most 1). **Grip** (`GripTake` / `GripMark` / `GripStep`, as the breast's
`SbContactSoft.GripStep`, hands only as there): in `ContactEnd` each node a
hand presses gathers the hand's motion along the skin against its own (the
hand's speed `cHandVel / cHand`, from `ContactAt`'s `hand` - `SbSurfaceSet.THand`
of the hit triangle, `SbCapsuleSnapshot.IsHand` of a capsule; the node's
unfiltered pose speed `velPose` + `fwd·Velocity`, frame differences both) by
its hold, Grip × the hand's share of its touch and fade (`cHand / cW`, at most
1); a body, a thigh or a chair under the flesh drags nothing; held in full it keeps what it
has, otherwise it lets go at Grip lets go's rate; along the skin only, at
most `GripMaxM` 4 cm, a body over `GripMaxSpeedM` 1.2 m/s skipped as a jump.
`GripMark` spreads the held nodes' grip over `GripReachM` 5 cm (their mean,
weights (1 − r²/R²)², times the nearest one's weight) into each driven node's
bind frame; `GripStep` (with `BendStep` in `ComputeSkin`) has a node in reach
follow its mark at the bend's follow rate and any other let go. The grip is
its own field (`gripU`), laid on the skin with the bend (`SkinBend`) but not
in `bendU`: `DentOf` measures the dent on the bend alone, so the grip is
never taken again as a dent. `BendActive` holds the lattice awake while a
grip shows.

**Soft contact by the body's own surface** (butt, thighs, belly; the breasts
have their own, `SbContact*`): with a lower zone's Soft contact on,
`SbChara.CaptureContactSnapshot` captures every character's surface frames
(`SbContactSurfaceRig`, as for the breasts); per lattice and frame
`SbLowerTissueVolume.BuildSurface` fills an `SbSurfaceSet` with the triangles
within 4 cm of the zone's skin (receiver grid 3 cm, cells 1.2 cm; own body:
hands and arms only, `SbSurfaceSnapshot.LowerOwn`; another body: all of it,
`LowerOther`). `SbSurfaceSet.Fill` tests every triangle from its first
vertex, the triangle within its reach (`TriReach`): inside the box and near
the receiver's skin (`ReceiverNear`), or left out - a vertex a kept triangle
already skinned is tested where it is drawn (`V[map]`), a new one from its
main bone. Let through on the box alone, every triangle sharing a kept
vertex would keep its own and the set would spread over the whole body in
the zone's box: tens of thousands of triangles a frame for each lattice and
breast, the job's solve at tens of milliseconds a character.
`SbLowerTissue.ApplyContactSurface` asks each skin vertex's
nearest surface point within `SurfaceReachM` (3 cm; deeper is inside the
body, out of sight) - a vertex a body held inside it the frame before
(`SbLowerTissueVolume.surfHeld`, how deep) that deep and `SurfaceReachM`
more every 60th of a second, at most twice it (`HeldMore`: a press going
1.8 m/s deeper is kept down to 30 fps; six times it, at 10 fps, would
reach the far side of another character's thigh), up to the push's reach,
1.3x Passes through at:
the lattice (its room, `uLim`) and the bend give way less than
a pressing hand goes in, and skin left more than 3 cm behind the hand would
be lost to the push, the bend and the imprint at once, the flesh springing
back while the hand sinks through (the thighs, with the least room, first) -
and, if the vertex is inside and the surface faces the
skin (`FacesSkin`: the far side of a finger or a thigh is nearer to a vertex
past its middle, and a push toward it sends the skin out of the body's back,
flipping sides frame by frame), pushes its nodes along the surface normal.
A vertex inside whose nearest surface is that far side - buried past the
middle of a hand or a finger, 1.4 cm into a palm - is measured again from
the nearest surface that faces the skin (`SbSurfaceSet.ClosestFacing`,
within the same reach): the palm it went in through, and it is pushed back
out of that. Where no body held the vertex the reach is `SurfaceReachM`
for the facing side too: another character standing in this one has the
far side of its thigh or arm facing the skin a hand's breadth away, and
measured from there (as deep as Passes through at reaches) the skin was
pulled through its own leg - every vertex its own way, the jagged flanks
and flipped triangles of two bodies in one. Let go, the dent would stop at
half the hand's thickness, the lattice spring back under the hand and the
skin show through its back. Passes through at fades the push on the body's
own depth: the depth under the surface less what Contact > Starts at moved
it out (`SbSurfaceSet.VStart` per vertex, `StartAt` per triangle; the
capsules carry Starts at in their radius, so their paths and the bone
zones' `PressCapsule` take it off the same way). Measured under the moved
surface, Starts at +15 mm with Passes through at 2 cm would let go of a
hand before it touched the skin, and in full 11 mm in. The push goes
with ApplyContact's rate and step (`ContactBegin` / `ContactAt` /
`ContactEnd`). The push stops at the node's room (`uLim`; a node its
neighbours' edges carried past the room is left where they put it), and
`Step` holds every pushed node out to its contact plane through all passes
(`cIdx` / `cPlaneN` / `cPlaneD`): left to the passes, a pushed node was
pulled back toward its rest within the frame and pushed out again the next,
a sawtooth of up to a centimetre under a resting hand; pulled back to the
room, an inner node of a few millimetres' room under a dented outer layer was
carried out again by the passes every substep. After the skinning,
`ImprintSurface` lays the skin itself on the surface (the skin's thickness
off it, fading with depth as `Imprint`; past a hand's middle on the side
it faces, as the push). The capsules (`ApplyContact`,
`Imprint`) serve a frame without surface frames. Two characters pressed
together cost about 4 % of the frame over Contact alone.

**The way back, the hold and the bone guard** (butt, thighs, belly). The
bend's spring (`SbLowerTissue.BendStep`) comes back at `SbMain.BendBackHz`
/ `BendBackZeta` (Swings back at / Calm after a touch; standard 2.5 Hz
and 0.25 - about twice past the rest, as the whole breast), the drawn
imprint at `ImprintBackHz`, the bend's pace x Contact > Spring back / 6
(2.5 Hz at the standards), with `LatticeBackZeta` (0.75 − 0.75 ×
Bounce, at least 0.1; 0.45 at the standard): the dent pops back with the
flesh around it. Past the rest, the other way from the press, the bend
swings out no further than `BendOverM` (12 mm; `bendDir`, the way each
node was last pressed) and the imprint no further than `ImprintOverM`
(6 mm; `impDir` per vertex), its speed further out dropped: a spring let
go from a deep press swings a fifth to a half of it out. That is the pace
of the last centimetre: the spring stiffens with
the dent (`SbLowerTissue.BackPace`, ω × √(1 + (d / `BackStiffenM` 2 cm)²)
for d out of rest, in the world; damping scaled with it), so a deep dent
snaps most of the way back and settles at Spring back's own pace with
Bounce's wobble - a spring of one rate released from rest starts slowly
and crosses most of its way at one speed, read as a slow linear slide
at a low Spring back. Both spring toward the rest, not toward the body: a
body still in the dent holds the flesh on its surface (no further back
than its mark or its imprint, along it) and the flesh leaves with it at
its speed (the speed along it carried on), so a body pulled out slowly
takes the flesh with it and one pulled away fast lets it spring back. A touch's bend mark holds `BendHoldS` (0.1 s) once the touch is gone
(`bendHeld`, `bendHoldT`): the bend carried the skin out of the body, the
contact (measured on the bent skin) found nothing for a frame, the bend
sprang back in and found it again - the flicker under a resting hand. The
imprint keeps its drawn state (`impBack`, `impBackV`, world per skin
vertex): a body at least as deep as it is followed at once, a body leaving
through that spring (`ImprintToBind`, run while `impBackOn` too). Before
it takes the imprint, `GuardImprint` cuts it to `GuardKeep` (1.5) x Bone
guard's limits - along the bone's way with the flesh's own move, and
across it; never past its rest - where `BoneGuard` draws it at 98 % of the
limit anyway: a body pushed through the whole limb leaves a dent of the
depth the flesh can take to spring back from, not its own (a dent kept
at 166 mm on a thigh drawn at 40 would snap back through its rest in a
frame, its neighbours in three). After the spring step `ImprintEdges` holds
neighbours across each of the zone's skin edges (`SbLowerTissue.FoldA` /
`FoldB`, rows; edges leaving the zone skipped) within `ImprintSlope` (1.5)
x the edge's length (`PureSkinPosCache`), both ends moved half-way,
`ImprintEdgePasses` (4), the seam's rows (`WeldA` / `WeldB`) averaged after
each pass, a vertex it moved given its own `impDir`: a vertex the body
missed under a deep press - its nearest face turned away, a finger's side
instead of the palm - is carried down with its neighbours instead of
standing up out of the dent as a shard (a folded, dark triangle), and
neighbours let go at different depths come back together. A light touch's
neighbours are far closer: unchanged. The skin is then written
(`world`, `bindX/Y/Z`) from the limited state. The `[Shell]` line counts
faces the deformation turned over (`SbSkinnedNormals.FoldedFaces`, from
`FaceChunk`) since its last line. Then
`BoneGuard` (Contact > Bone guard, `SbMain.BoneGuard`, cfg `BoneGuard`)
measures what a touch adds to each vertex (the bend with the grip,
`SkinBend` × `unscale` turned by the skinning, and the drawn imprint,
`world − preImprint`) against its way to the lattice's axis at rest
(`guardE`, bind, nearest point of `Hip`-`Knee` × `unscale`: the thigh
bone, the spine under the belly), turned by its skinning. Along that way
a touch presses the vertex in until its drawn displacement (`world[]`)
stands at (1 − `GuardIn`·g) of the depth (`GuardIn` 0.45, Pressed in up
to) and carries it out until 0.6/g of it (`GuardRoom`: the room the swing
leaves of the limit; where none is left the touch adds nothing that way);
across the way - sideways - it is held within `GuardSide`/g of the depth
(0.6, Dragged aside up to), so the bend carries a limb along its bone but
never off it (a deep press can draw 15 cm of bend; measured along the way
alone, the sides of a limb would carry all of it). Each is rounded over
the last 30 % (`GuardRound`). The lattice's own swing is left whole
here, along the way and across it: it is one field over the part, and held
vertex by vertex, each on its own way to the bone, the sides of a strong
swing that go in and out stop at their limits while the flanks pass on -
the part stands out flat and angular. The correction goes into
`bindX/Y/Z` through the same cofactor inverse.
The shell's teleport check (`SbRig.CaptureAnchorSnapshot`: 8 m/s or
900°/s, then a reset x = target, v = 0 of every soft part of the
character) measures the anchor's frame step over at least
`TeleportMinDt` (a 60 fps frame): above 60 fps a small step (an
animation's loop seam) over the short frame would read as a jump and reset
the butt every loop while a Timeline plays (141 fps: an 8° step reads as
1100°/s). A pose updated less often than the screen stands exactly still
between its steps; the step is then taken over the time since the anchor
last moved (`SbAnchorSnapshot.HeldSec`, up to `TeleportHoldMax` 0.1 s -
longer is a stop), so a fast turn at 30 poses a second reads one speed at
30, 60 and 144 fps. Debug mode also writes `[SoftBody][Timeline]` lines (`SbChara.LogTimeline`:
Timeline's `isPlaying` found through its plugin's assembly) at play, every
2 s while it plays and at stop, with each part's state. The line says so
when the breasts are off for the character (`Mune.Active`): the game's own
breast bones move them. A lattice part
gives the body's acceleration it is driven by (`LastIntensity`, m/s²) and
the flesh's answer since the last line: its largest node swing inside the
flesh in mm (`SbLowerTissue.PeakDisplacement`, in lattice units, over
`SbSkin.LowerBindScale`; the skin over a node moves by its build share of
that) and the largest share of its own room
(`uLim`, counted on a node's displacement over the node beneath it, as
`Softness` reads it) a node took (`PeakRoomShare`; 100 % = at the room's
knee, where the flesh starts to stiffen; the surface layer's small rooms
read highest), and how
the flesh is held now: the factor bracing puts on a node's damping
(`BraceDampingNow`, x1 = not braced) and the tone's stiffening (`Tone`).
**Bracing** (`SbLowerTissue.UpdateActivity`): a strong, lasting motion of
the body (`Effort`, the drive's acceleration over 0.2 s up / 0.5 s down,
past `BraceStart` 5 m/s², full at `BraceFull` 11) adds `braceK` x
`Bracing` to every node's damping, `braceK` = `BraceMax` x (Tissue
Bracing / 100) ^ `BraceExp`, at most `BraceKMax` 2 (3x the damping): the
butt's standard (34, `SbRegions.NaturalButt`) braces to 2.1x, every other
lattice's (29, `NaturalThigh`: thighs, calves, arms, belly) to 1.9x.
Braced to 7-9x the flesh is overdamped: on a body moving at 10 m/s² it
would swing about half as far as unbraced, the harder the less (a model of
the fat layer, 1.8 Hz, ζ 0.17, room 15 mm: 16-26 mm against 37-41; braced
as it is, 35-40). The room itself is the swing's real limit: past it the
axis spring stiffens with (u / `uLim`)² (`Softness`) - in full on a node's
slow part (`kneeMean`, its displacement's mean over `KneeMeanTau` 0.4 s:
the sag, a held pose), at `KneeSwing` (0.35) of it on the swing around
that - and the large-motion damping grows with the slow part over
`largeRef` (≈ 2 `uLim`) and with the swing over `LargeSwingRoom` (1.4)
rooms (`LargeShare`). The whole knee on a swing is a wall at each end: on
a strong motion the flesh turns 1.3-4.5x as sharply as a sine (a knock),
the most along gravity, where the preload hardens it on the way down; with
the swing's knee 0.9-1.4x (2.2 on a slow sway hanging down), the sag at
rest the same, a dead stop from 0.8 m/s thrown 30-36 mm against 28-39
(model `kneesim5.py`: fat layer, sideways, along gravity, hanging). A node
a body touches (`touchNode`, `TouchOf`) keeps the whole knee and the
damping on its whole displacement, so a touch and a press are the whole
knee's. The same model's free swing of 29-144 mm stays at 20-47 mm
(1.3-3.1 rooms); `Amount` raises the room with the drive
(`LimitFollowsAmount`). Past the room the same dashpot holds a smaller
share of the stiffened spring (5 rooms out the swing is 3 times as fast
and a third as damped), so a node a hard stop throws there would come back
within a frame or two and ring - the skin twitches where flesh settles.
The swing's own stiffening (1 + `KneeSwing` x (swing / `uLim`)², the swing
counted from `kneeMean`) past `WallFree` (2.4: a swing of 2 rooms) adds
damping that grows with its root: `WallZeta` (1.5) of the spring's critical
damping for each unit of that root over 1 (`WallShare`, read once per
substep into `wallNow` from the swing of that substep; `wallC` in
`DampChain`, `wallStep` on a single layer). The slow part adds none (a sag
or a held pose past the room keeps its pace), nor does a node a body
touches (`TouchOf`). Model `wallsim2.py`: the fat layer's sine swings of
19-41 mm stay within 0.7 mm, a dead stop from 0.8 m/s throws it the same
27.8 mm and from 1.4 m/s 39.8 mm against 40.1, hanging in gravity it is
unchanged; a loose surface link (`Depth` 95, room 1.6 mm) thrown at 1-2 m/s
comes back at 5.1-7.3 mm a frame against 8.4-14.1 and passes its rest by
4.6-5.7 mm against 6.8-10.6. The
character's bone zones follow with each one's largest drawn swing and its
reach cut (`BellyThighPhysicsController.AppendTimelineZones`, from
`TimelinePeak` / `TimelineReachCut`; x0.10 = the motion asked ten times
the zone's ceiling). The 30 s `zones (peak, 30 s)` line keeps the same two
over its own span. A peak is in mm for the bones that shift and in degrees
for the joints that swing (`TimelinePeakDeg` / `DebugPeakDeg`, `AppendPeak`;
a zone with both shows both).

**The imprint, drawn** (`SbLowerTissueVolume.ImprintToBind`): the mesh
takes a lattice zone's skin from `DisplacementAtVertex`, which builds it
again from `bindX/Y/Z` with the skinning of the frame it is drawn in (the
solve runs ahead of the draw), not from the world skin `world[]` the
imprint is laid on. So the imprint, the difference `ImprintSurface` /
`Imprint` made to `world[]` (`preImprint` holds the skin before it), goes
into `bindX/Y/Z` through the inverse of each vertex's skinning (the 3×3
cofactor inverse of `AskinCache[j]`, vertices the imprint moved only).
Left in `world[]` alone it would reach `MorphD` and the peak readings but
never the mesh: the skin drawn under a hand would be the lattice's own (its
room, its ceiling) and the bend, the hand would sink into the flesh and a
touch would show as the push's small kick - where the breast, whose contact
residual (`cResidual`) `SbVolume.DisplacementAtVertex` adds itself, dents. The
imprint is whole on the butt too: **Pressed in** (`ButtInward`,
`ButtInwardLess`) keeps to the butt's own swing. Where a touch drives the
lattice it is not cut - `SbLowerTissue.touchNode` is 1 for a node a contact
asks to move (`ContactEnd`) and for one a body at rest holds off its rest
(the rest plane's `cPlaneD` above 0: the plane stands between the node and
its rest; whole from 2 mm of it), ½ one edge on (the flesh it carries in),
and fades over `TouchHoldTau` (0.25 s) once let go; `TouchShare` (in
`ComputeSkin`) gives each skin vertex its nodes' weighted mean (`SkinTouch`)
and `ButtInwardLess` cuts only `1 - SkinTouch` of the butt's share. Cut
there, the lattice under a hand would go in 60 % (Standard), the contact
would keep pushing from a skin still 40 % inside the hand and the imprint
close only its own share of the rest: the butt would hold the hand off
where the thighs dent. A held node left unmarked loses its touch under a
still hand, the cut and the knee come back until the skin is pushed again,
and the dent flips by a share of itself every other frame.
A node at rest on a body (`RestAt`) may come back toward it by the least
room of the skin it carries (`RestRoom`: `rMin`, over the vertices with
`RestMinWeight` 5 % of their weight on it or more), not the mean (`rGap /
rW`): under a fingertip or a hand's edge the nearest vertex stands at the
body while the mean is millimetres, and by the mean the node comes back
until that vertex is inside, is pushed out and comes back again; `DentOf`'s
rest dent takes the same room. The speed match in `ContactEnd` reads the
node's own speed as the grip does (`velPose` + `fwd·Velocity`, a frame
difference like the body's): against the smoothed pose speed, a frame
behind, a hand moving with the hips in a thrust reads as coming at the
flesh on every stroke.

**Butt and thighs, each by its switch** (`SbLowerTissueVolume.SoftGate`):
one lattice carries both, its Soft contact on while either switch is
(`SoftContact`). With one of the two off, each skin vertex takes the
contact by its zone - the butt's share (`SkinButtShare`) by the butt's
switch, the rest by the thighs' - through `SbLowerTissue.ContactGate` (the
fade of `ContactAt`, so a gated vertex asks its nodes for nothing) and the
`gate` of `ImprintSurface` / `Imprint`. Both on (or a lattice with one
switch: belly, calves): no gate.

**The contact line** (Debug mode, `[SoftBody][Contact]`, with `[Live]` every
30 s, `SbRig.LogLiveLines` → `SbLowerTissueVolume.TakeContactDiag`): per
lattice with its Soft contact on since the last line - frames with it on,
frames with the bodies' surfaces (and their most triangles), frames
touched and the most contacted nodes, the deepest skin vertex in a body
(`SbLowerTissue.LastDeepest`, faded as the push), the largest bend
(`SkinBend` in world) and the largest imprint (`ImprintToBind`). Peaks,
written by the solve (`NoteContact`) and read on the main thread.

**The bend** (`SbLowerTissue.BendMark` / `BendStep`, `[SoftBody - Contact]`
Bend / BendReachCm / BendBulge / BendBounce / SpringBackHz →
`SbMain.BendAmount` / `BendReachM` / `BendBulge` / `BendBounce` /
`BendSpringHz`; extras `cb` / `cbr` / `cbb` / `cbw` / `cbs`; the Contact page's Moves as a whole, Bounce and Spring back (its group Breasts, butt, thighs, belly; the slider shows SpringBackHz / 6), Fine tuning's Bend reach and Bulge): the lattice's own
contact is a push on the nodes under the touched skin, stopped at each
node's room and the skin's ceiling, and the imprint carries the rest - a
local pit, where a breast (a linear-elastic solve over its whole proxy,
`SbContactSoft`, coupled into its volume) bends away from an arm as a
whole. The bend is that whole: `ContactAt` also sums each node's full depth
in the body (`cDeep`, world, not the frame's rate-limited step), and
`BendMark`, at the end of a contact frame, gives each node that drives the
skin (`bendDriven`) its mark from the contacted nodes alone (`bendTouch`):
their dent's mean within Bend reach, weights (1 − r²/R²)², times the
nearest contacted node's weight (the bend fades out from the touch over the
reach) and the touch's coverage of the reach - the contacted weight over the
weight of every driven node in reach (`bendDisc`, built once per reach), as
a radius against 3 cm, so a fingertip bends a part of the reach and a palm
all of it - less Bulge times the same over twice the reach beyond the touch
(`bendDisc2`; the flesh pressed in comes up around it), times Bend, a
contacted node's own mark never past its own dent (past it its skin would be
inside the body), into the node's bind frame (`Mul`). A mean over the
contacted nodes alone: normalized over every driven node in reach, the
untouched ones would dilute the mark to the touched fraction, a palm's few
centimetres to a few millimetres. `BendStep` (from
`ComputeSkin`, every frame) moves each node's bend to its mark. While the
mark is further in than the bend it follows it straight, its speed zeroed:
a share 1 − e^(−rate·dt) of the way a frame at `BendFollowRate` 40/s × Give
way (at most `BendRateMax` 96.57/s, the rate that reaches the 0.8 in a 60th
of a second: the follow is the same above 60 fps), never more than
`BendFollowMax` 0.8 (two lattices pressing each other
each follow the other's dent, their gap changing by 1 − 2·share a frame;
below a share of 1 that pair still settles).
Otherwise it springs back toward its rest (the way back below:
`BendBackHz`, `BendBackZeta`, stiffer the further out by `BackPace`;
substeps keep ω·h ≤ 0.4), held on a mark still there. A frame
without a touch has zero marks, so it springs back. The bend is added
to the skin after the ceiling clamp and before the fold guard (both at
the end of `ComputeSkin`; the imprint is laid on after them, in
`SbLowerTissueVolume`), and kept apart per skin vertex (`SkinBend`,
`SkinBendOn`): the
lattice's U and its springs never see it (nothing fights it), and the
next frame's contact is measured on the skin as drawn before the imprint,
the bend in it (`SbLowerTissueVolume.SolveOwn`: `rawWorld` = `world`), as a
breast's contact is measured on its moved surface. A contacted node's dent
is then where the body is: its bend now in the world (`BendWorld`, the
spring's state through the inverse of the node's `Mul` map) plus what of
the body is still inside the bent skin (`DentOf`, `bendDent`, at most
Contact > Passes through at, and at most what Bone guard leaves the flesh
over the bone there: `BendCap` = the node's depth to the Hip-Knee axis at
rest, in the world through the node's map, times min(1 - 0.45g, 0.6/g),
the drawn skin's own limits, none at guard 0; every node's mark is held to
its own `BendCap` too). With the guard on the drawn skin alone, a body
deeper than the flesh can go (another character standing in this one)
would draw the bend out to Passes through at - 15 cm at a body 2.5 cm
deep - and the next contact, measured on the bent skin past the bone, would
lose the body and find it again frame after frame: flesh shaking without
end, a leg looking broken, skin torn between nodes. The bend keeps in front of a body pressing deeper, up to that
limit, and at rest settles where the mark asks no more: a
palm (coverage 1, Bend x1) with the skin on the body, a fingertip at its
coverage's share with the imprint closing the rest. The mark reads the
spring state the measured skin was drawn with (the same solve), so the
loop has no lag of its own. Measured on the skin without the bend, a body
deeper than the room and the hand's own thickness would be out of the
skin's reach (`SurfaceReachM` 3 cm): the dent would stop there and the
flesh let the hand through. `BendActive` keeps the lattice from sleeping while a bend shows
(asleep it would freeze); `Reset` clears it. Cost: driven × contacted
distance checks per lattice per contact frame, the spring a few flops per
node.

**The scene's objects for the lower zones, and its colliders**
(`SbLowerTissueVolume.BuildSurface`, `SbObjectScene.Capture` / `Rescan` /
`ScanColliders` / `Capsule` / `SceneColliders`, `SbChara.LowerSoftContact`,
`JiggleDriver.SceneGameCols`): the breasts take the scene's drawn objects
(`SbObjectScene`, the "Objects" of the contact parameters, on) through
`SbObjectFill.Fill` into their contact surface, and `BuildSurface` fills
the snapshot's objects into the lattice's surface set the same way (the
zone's box, the receiver grid keeps only the triangles near its skin; the
receiver's own id so an item or accessory of its own character presses it
only where `OwnOk` says: never an accessory), `surfaceOn` holds with
objects alone, and `Capture`'s reach takes in the body renderer's bounds of
every character with a lower zone's Soft contact on (`LowerSoftContact`)
besides the breasts' boxes. Colliders:
the game's `DynamicBoneCollider`s are no mesh, so `ScanColliders` (with
`Rescan`, and on its own every `RescanSec` for the bone engine) lists the
scene's - not `Inside`, not this plugin's own - and `Capsule` builds each
shape once (12 around, 4 rings a cap, the cylinder between, outward normals
given, cached by radius and ends) as an `SbObjectMesh` in the collider's own
space; `Capture` places each (`Rows` of its transform, the last frame's rows
for the velocity, as `Place`) as an item within reach. A collider on a
character counts only under a Studio item parented to it (its `Owner` and
`OwnOk` as the item's) or under an accessory (`ca_slot*`: `Owner` the
character, `OwnOk` false - an own accessory sits on its own flesh all the
time); the body's own colliders are the capsule snapshot's (`SbContactRig`),
its clothes' and hair's are left out. The accessories' renderers go the
same way in `Consider` (`Src.Acc`): an object of the character's that
presses the other characters, never its own (`Own`). Studio's own helpers
are none (`StudioHelper`, renderers and scene colliders alike): anything
on a `Camera` - `Studio.CameraControl`'s child `CameraTarget`, drawn at the
camera's focus (often on a breast) while `isControlNow`, i.e. while the
window is clicked, dragged or scrolled, and hidden again - and anything
under a `Studio.GuideObject` (the selected object's handles). As an object
the mark would push the flesh at every touch of the game window. The
camera's shield (`CameraControl.lstMapVanish`, each entry's `listRender`,
read by field name in `Shielded` with each `Rescan`) turns map parts' renderers
off while the camera looks through them: `Capture` keeps those
(`shielded`) with their box from the mesh and transform (`MeshBounds`),
so a wall presses the flesh wherever the camera is. The bone zones'
`SkinContact` presses the scene's own colliders too (`SceneColliders`, the
ones on no character; `SceneGameCols` wraps them as `GCol`s, rebuilt when
`SceneColsVersion` moves; `PressCapsule` is the one capsule test for both
loops), as another character's. Its own colliders a bone skips (no limb
tip, or on its own limb: `IsSameLimb`, `SameLimbRoot` - parent walks,
the latter by name, and `Transform.name` makes a new string each read)
are judged once per `GameCols` array (`JiggleBone.SelfSkip`,
`SelfSkipFor`), not per bone, collider and substep. The scan is a `FindObjectsOfType` every
`RescanSec`, nothing per frame but the placing of the colliders in reach.
A timed scan leaves out again a renderer it left out before while it is
what it was (`SbObjectScene.Rej`: left out, mesh unreadable or too large;
a full scan looks at every one again), and a scene object near no body is
looked at again every `StaggerSec` (a 15th of a second) spread over the
captures of that time (`StaggerNow`, on the smoothed frame time - the
recorder's step while recording - and counted in captures, `captureTick`,
not in `Time.frameCount`: a lone character solved every 2nd frame captures
on frames of one parity only, and half of the objects would never have
their turn).

**The other body as drawn** (`SbContactSurfaceRig.Frame.D` / `Dp`,
`SbSurfaceBody.Src`, `SbSoft.LastApplied`): a surface frame of the body
mesh skinned by its bones alone would be the undented body, so two
characters' breasts pressed together would each give way to the other's
whole shape and a gap of both dents would stand between them. `Capture`
therefore also copies the vertices
this plugin last laid on the renderer (`SbSoft.NoteApplied` in
`ApplyVerticesNormalsTangents`; for a worker job's result
`SbSoft.NoteUploaded` in `RememberUpload` with the main thread's copy,
`UploadedVerts` - the job's buffer is the next job's to write; cleared by
`RestoreOriginal`) less the mesh's own into `D` (this frame) and `Dp` (the
last), and `SbSurfaceSet.Fill` keeps them per body: `Skin`, the reach
pre-check and `Hit` add them to the bind position (the previous one too, so
the dent's own motion is in the velocity). The exception is a part that
gives way by a share below 1 (`SbSurfaceSnapshot.Shares`: another
character's breast, 0.5, while its breast contact is on - `Frame.BreastSoft`;
off, `BreastOtherFirm` makes it 1): it is seen undented (`Dented`), and
`SbContactSoft.HoldOut` scales a push out of such a surface by the share
(`TShare` of the hit triangle), so both breasts go halfway out of each
other's undented shape and meet at their surfaces. Seen dented, each would
follow the other's dent a frame late - the hold is a projection from the
base shape, the release a spring - and the pair would hunt. A lattice's push
is incremental and rate-limited, so against a drawn surface it converges
(the sum of two dents goes to the overlap by a factor 1 − 2·rate a frame).

**An object deep in the breast** (`SbContactSoft.SweepBuild` / `SweepAt`):
the skin's own normal finds no way out of a scene object pressed far in,
so each object near the breast (up to `ObjSweepMaxTags`) gets a sweep - its
triangles binned along the line from the object's point nearest the
breast's base (`ObjRoot`, the centroid of the held skin points) toward that
base - and a skin point under the object goes toward the base past the
object's root-most face on the point's line. The object is the skin's it
lies nearest to, as a body is in `LineNeed` (`SbOwnSkin.Share` at the
object's first face on that line, its depth under the point as the cover):
a bracelet on an arm lying across the top of the breast is the top's, and
the nipple in front of it, whose line to the base runs through the arm, is
not pulled through it; taken in part, the point goes that share of the way.

**Thigh on the mesh** (`SbLowerTissue`, `SbStyle`): the thigh's share of
the lattice motion is `SbStyle.ThighGain` (x1.56), its skin ceiling
(`SkinLimitAt`) only `ThighCeilGain` (x1.6), both blended to 1 toward the
butt. `SkinLimitAt` joins the rise from the edge (`SkinSlope`, `SkinRamp`)
and the radius cap (`SkinRadiusShare` x `SkinRoundCap` 1.25) in a soft
minimum, rise·cap/√(rise² + cap²): a round swell with no corner where the
two meet, its middle as far out as a hard minimum would allow; the body's push is `ThighPushForward` / `ThighPushLateral`
(0.8 / 1.2; the inner thigh is held at the crotch, so
an equal sideways push reads 20-30 % weaker). Along its bone a limb's flesh
takes `AlongPush` (0.25) of the push: `Step` takes the rest off along
`AxisY` by `limbFlesh` - a calf's and an arm's node whole, a thigh's by the
thigh's share of it (the butt bounces up and down in full), the belly
none. With the whole push along the bone a thigh's flesh goes up and down
the leg as far as it swings sideways (on the test scene 67 mm against 61 at
its strongest, 25 against 22 at 100 %) and an upper arm's along the arm four
to five times as far as across it (66 mm against 13-17): the leg's widest
part travels along the leg, the arm reads as still. The thigh's direction sliders
`SbRegions.ThighForward` / `ThighLateral` (45 / 55), softness 20 below the level's value (`SbRegions`, region 2;
calves 10 below, and x0.85 amount). The room (`uLim`), the large-motion
reference and the ceiling (`cap`) of every node x `RoomScale`:
`ThighRoom` 2 by the node's thigh share, `ButtRoom` 1.3 by its butt share,
`LimbRoom` 1.3 on the calves and the arms - measured on a 0.67 m/s drop
with a dead stop, the standard thigh (amount already at its clamp of 5)
peaked at 2.9 mm of skin and the strength slider could add nothing: the
push is several times what the room takes, only the room grows the
motion. No substep is longer than `MaxSubstep` (25 ms), whatever the perf
mode: one 60 ms substep sends the thigh a centimetre past its room. After a body jump `GroundSupport`
holds its means at g for `SupportHold` 0.1 s: the jump itself read as a
fall and a landing, and the poisoned means pulled the flesh for 5 s. Volume towards a joint (`hexSoft[]`,
`VolumeSoftAt`, filled in `Configure`, multiplied into the hex volume
compliance in the solve): 1 in the limb's middle, smoothstep from
`VolumeSoftFrom` (0.7 of the length) to `JointVolumeSoft` (20) at the knee
ring - on the calf and the arms at both end rings. The lattice conserves
volume (the hex constraints), so flesh pushed along the bone into the
pinned knee ring compressed the last rings and the volume constraint
popped them radially - the kneecap shimmer on a hard drop. With the volume
compliant there the flesh compresses instead; the end ring stays
`Pinned` and the mobility fade is not touched by it. An axially locked
limb with a radial bulge instead of the slide looks inflated and jumps
between states. The substep
keeps one length through any motion (`SbLowerTissue.Step`, the lattice
rate's, never above `MaxSubstep`): the passes are cut off, not converged,
so the resting shape depends a little on the substep, and a length that
changes from frame to frame shows as a tremble of the thin parts (an upper
arm in a fast loop: a jerk in two frames of three). The
hardening the passes read - the edges' lock (strain^8) and the axis spring's
softness (the room knee, the ceiling) - is read once per substep and blended
over the last substeps (`LockBlend` 0.15, `tune latlock`; 1 = afresh). Read
afresh at the kicked prediction it flipped stiff / soft on odd and even
substeps under a standing load (a hanging arm, 1.4 g: a 2-4 mm kick per
substep), the Gauss-Seidel passes over-corrected and a core node ran a
two-substep cycle of 1.5 mm for ever: the arm lattices rang at rest at 5
units/s with 10 ms substeps, 13 with 17 (as h^2), thighs and belly (no
load) not at all; blended, they rest at 0.001 and sleep, the running
amplitudes the same. The multipliers are not warm-started across
substeps: the lattice would then converge to the true, far softer XPBD
equilibrium (an arm sags to its cap) and the tuned look would be lost.
`latwave KEY NODE [S]` records one node at every phase of S substeps. Body
jumps (`PrepareFrame`: a node faster than 15 m/s over the frame - a speed,
so a fast arm is no jump at any frame rate - or dt over 0.25 s): only the
motion history is dropped, `Wake()`; the displacement stays (it is in the
bone's frame) - a `Reset()` would snap the part to rest at every timeline
loop. The frame after a dropped history takes the body's speed as it finds
it (`driveSeed`: the filtered speed is set, no acceleration comes of it) -
built up from zero, it would kick the flesh by the body's whole speed at
every loop seam and every resume from a pause. `Reset()` itself starts the motion history anew (`history`,
`comHistory`, `axisSoft`, `edgeLock`), so a part shown again after a while
hidden takes no drive from the pose before. Landing kick (`GroundSupport`): `LightTime` 0.1 s of
falling below `LightLevel` before a stop counts as a landing, the kick's
size at most g x that time, spread over `ImpactTime` 0.1 s; at 0.03 s both,
the start of an ordinary drop (and the frame after a loop's jump) fired it
on top of the flesh's own inertia. Skin shape (`SkinField`, `ShapeSmooth`
0.5, `ShapePasses` 2): `ComputeSkin` reads the outer layer's `U` through a
Laplacian smoothing over the lattice (ring above and below, node either
side; pinned nodes stay 0 and anchor it) - display only, the solve is not
touched. Rounding (`RoundField`, after those passes): each outer node
that stands off the middle of its two neighbours - round the ring, and
along the limb between the rings below and above - by more than
`RoundFrom` (0.06) of its rest spacing as the skin shows it (`ShownScale`:
the largest skin scale, the butt share's with the thigh's gain) is drawn
towards that middle, `ShapeSmooth`/2 of the way each pass for each of the
two lines, in full from `RoundFull` (0.18, smoothstep between), for
`RoundPasses` (24) at most; a pass with no such node ends it. It measures
the bend, not the difference of neighbours: a section's shift, the soft
side's bulge while the firm side stays, a swell that rises along the limb
all part neighbouring nodes but hardly bend them, and stay as the lattice
made them. Shared out pair by pair, by their difference, the bulge would be
smoothed into a shift of the whole section (in a thigh's middle 0.7-0.85
of a vertex's swing, with a third less motion) and the limb would read as
bent; given back as a gain on each ring, the gain would multiply the rings
the smoothing did not touch as well, and a thigh's knee end would swing
half again its own motion. Nothing taken is given back. A node a touch
drives (`touchNode`) keeps its dent (`RoundKeepsTouch`), as the node bent
and as a neighbour. The body's mesh is as coarse as the lattice (rows
43 mm apart on a thigh): drawn one to one, a node thrown against its
neighbours stands up as a ridge one row wide. The self-test's `latround`
prints its last frame; `tune roundpasses / roundfrom / roundtouch` set it
for a session.
Skin envelope
(`ComputeSkin`, state `skinMs`):
each skin vertex's motion is scaled down by its own envelope (mean square
over `SkinReachTau` 0.5 s, one solve entering at most at `SkinReachSpike` 3x
the envelope) to `SkinKnee` (0.7) of its ceiling before the knee rounds the
rest off; the ceiling is `SkinLimit` x the part's **Reach** x its amount
over the amount of 100 % where that is above 1 (`SkinFollow`, exponent
`SkinFollowsAmount` 1; `skinLimitScale` for the limb, `skinLimitScaleButt`
for the butt share of a vertex) - the node rooms and the drive follow the
amount, and a ceiling left behind would flatten the top of every swing.
A part's strength (`StrengthOf`: its own amount, at most 5, x the
window's strength, 0..`GainTop` 2, x its region's base `BaseBoost` -
thigh and butt 3, belly 1.5, upper arm 2, calf and forearm 1 - at most
`StrengthMax` 30) becomes the lattice's amount in `AmountOf`: 1 is
`AmountFull` (2) x `AmountStandard` (3); up to 5 a power that ends at
`AmountTop` (5) x `AmountStandard`; past it the amount goes on by the
power `AmountOverPow` (0.75) of how far past. The lattice's own swing
grows far slower than its amount - the knee and the large-motion damping
take more of a larger swing - and levels off from a strength of about 6:
on a hard Timeline loop (a rider's hips, 1.8 s) a thigh's skin swings 38,
43 and 48 mm at a strength of 2, 4 and 6 and no further at 10; with the
bases above, 41 mm at 100 % and 47 mm at 200 %. The skin shows the
lattice's motion one to one: a drawn swing multiplied above 100 % (by a
power of the strength, the skin's ceiling with it) would carry a section
a radius off its bone at the top of the range, and the limb would read as
broken. The ceiling follows the strength outwards and
along the surface only. The swing's motion in along the skin's own rest
normal is held at `SkinInShare` (0.45) of the vertex's distance from the
limb's axis (`SkinRadius`), times the ceiling's scale to the power
`SkinInFollow` (0.1): free up to `SkinKnee` of that depth, then the
ceiling's own knee into it (`SbLowerTissueVolume.InwardHeld`, after
`ButtInwardLess`, on the swing alone - the bend and `SkinTouch`'s share,
a touch's dent, stay whole). The vertex's whole swing is shortened by
that share, its direction kept: the side going in stays a round dome
under its rest shape, its flanks run straight into the side that swells,
and the section stays convex - an egg, longer with every percent. Taking
off the inward part alone, along each vertex's own normal, leaves the
flanks their whole motion along the surface, and the skin of the side
going in spreads over them into a flat cap wider than the limb with a
corner at its rim: two neighbouring vertices of a thigh's front come
35 mm apart sideways on a swing of about 65 mm (8 mm with the whole swing
shortened). Each
layer's node ceiling (`cap`) stops at `CapOfLength` (0.28) of the limb's
length: a ceiling that grows with the amount would pass the length of a
thin limb. A node's displacement is the lattice's own measure, not the
flesh's travel: the amount multiplies the rooms and the drive (15 times on
a free node at the standard, about 4 on a firm one - `AmountFirmExp`), and
the skin takes `SkinScale` of it (0.16-0.18 on an upper arm, whose nodes
at 170 mm show 26 mm). The ceiling is a hardening of a layer's spring
against the layer under it, read where a trial pass leaves the node and
blended over substeps (`LockBlend`): it slows a node thrown hard past it
and does not stop it (in a one-node model of the step a throw that a plain
spring carries to 2.5 ceilings ends at 1.6, one to 4 at 2.4). On an upper
arm the length share puts the ceiling (65 mm) under the free side's rooms
(62-94 mm at the standard), three layers stack, and a hard motion carries
its nodes most of the limb's length. A node's whole displacement therefore
meets a soft wall in `Step`: free up to `ReachFree` (0.6) of the limb's
length, and
from there bent over towards `ReachTop` (0.9) once a substep - one to one
where the bend starts, never reaching the top, a node that stays past
`ReachFree` drawn back a little more at every substep. Without the wall a
node of an upper arm travels the limb's own length on a hard motion at a
high strength, and the step's guard puts a lattice whose node passed the length
back to rest - a jump of the skin every few frames. The skin itself follows
its own ceiling: a soft
limb's swing fades towards the still edge instead of
sitting on the ceiling and flipping across it at every turn (the shake at
the knee on an up and down motion). The direction sliders below 50 scale
the skinned motion per bind axis (`DirShare`, blended butt/thigh by
`SkinButtShare`). Axial profile
(`AxialProfile`, per node `axial[]` in `Configure`): the push of the body's
motion along the limb, 0..1 - on the thigh full down to `DriveFadeStart`
(0.6) and smoothstep to nothing at the knee; on the calf and the arms
nothing at either joint and full from `JointFade` (0.3) in. It scales
`gainArr`, `impactArr` and `gravityArr` only; the room `uLim`, `largeRef`
and the ceiling `cap` follow the mobility (`AnatomicalMobility`,
`ThighFadeStart` 0.5 to `ThighFadeEnd` 1: the swing is widest in the
thigh's fleshy middle - moving in full further down, the knee end would
swing widest of all, behind the body, like a pendulum's weight), which
ends at the still ring
(`Pinned` below mobility 0.03). A
push flat along the limb with the room falling to a floor of 0.45 next to
the pinned knee ring would, on a hard drop, send the nodes above the knee
into several stops at once and shake them against the still ring; so there
is no rise stop, emergency clamp or rest brake: one node has one range (`uLim`, the `KneeSharp` knee) and one
ceiling (`cap`, the r^8 term `CeilStiff`); the skin has its ceiling
(`SkinLimitAt`) with its envelope. Bone engine: the joints themselves (`cf_j_leg01`,
`cf_j_leg03`, `cf_j_forearm01`) are not in the Knee and Elbow zones;
those zones move the flesh bones around the joint only.

**Belly on the mesh** (`SbLowerTissue`, `SbGame.BellySegment` 4,
`SbRegions.BellyRegion` 6): one more lattice segment, built like a calf or an
arm - axis `cf_s_spine02` -> `cf_s_waist02`, its skin the vertices skinned
mostly to `cf_s_spine01` / `cf_s_waist01` (`SbGame.IsBellyBone`), one whole
ring (`SbLowerTissue.FullRing`: both sides in one lattice, no cut and no hold
at the body's midline, `SegmentSided` false), 13 sections x 14 sectors x 2
layers, held at both ends by `JointHold` (0.25 of the length from the ribs
and from the pelvis). Its settings are a thigh's (`LowerDefaults(thigh)`)
slowed and smoothed in `SbRegions.Level` (speed -0.35, smoothness +10: one
heavy wave over the whole belly). The bone zones **Belly** and **Pelvis**
both hand over to it (`SbUI.OneModeZones`, `MeshRegionOf` -> region 6) while
the mesh engine runs, so nothing moves the belly twice; the thigh/butt
lattice leaves the belly bones alone when the belly owns them
(`SbChara.BellyOwnsSkin`, `SbSkin.LowerInput(bellyOwn)`), and the garments
over the belly follow it by the same bones (`SbSkin.ExtraRegionBone`, group
key `Belly`). The ring's skin ceiling: `SmoothAlongSurface(stillEdge)`
smooths the skin scale over the region and measures each vertex's distance
to the region's edge, from which the ceiling rises (`SkinLimitAt`). Along
the spine the belly's skin slides no further than `AlongSlope` (0.35) of
that distance (`skinEdgeDistance`; a soft limit in `ComputeSkin`, slide /
(1 + (slide / room)^4)^(1/4), self-test `tune alongslope`): the pelvis
under the belly stands still, and skin slid down by most of its distance
to it stands as a ledge on the hips. The ceiling grows with the part's
strength; this room is the distance itself and does not. A cut
piece of skin - a leg - has a still edge at the waist and the crotch
midline and holds its scale at zero there; a ring is held only at its two
ends, by its envelope. With the leg rule on the ring, the midline hold
pinned the navel and the zero edge diffused over the short ring: ceiling
1.7 mm and scale 0.05-0.25 at the navel, 1.5 mm of motion whatever the
sliders (a sweep of every tissue value changed nothing). With the ring rule:
ceiling 19 mm, scale ~1, the belly 17-19 mm at its peak on Running 1 with
a bell profile from the ribs to the pelvis (thighs 34-38, butt 29-37,
breasts 20-22, calves 14-15, upper arms 8-10, forearms 2-3). The arms
keep the leg rule (`ArmMode`).

**Lattice drive and sleep** (`SbLowerTissue.PrepareFrame`, `SleepNow`): the
drive is the body's acceleration read off the skin matrices by finite
differences, smoothed over `DriveTauV` / `DriveTauA` (a 60th of a second
and one and a half) at any frame rate, so 60 and 141 fps and a recording
move alike; live below 60 fps over at least `DriveFramesV` /
`DriveFramesA` frames (1 / 1.5) of the rate in use: uneven slow frames show
the body's acceleration no finer than that (raw at 25 fps the largest node
acceleration alternates 150, 130, 115, 155, 235, 90, 56 from frame to
frame). A lattice sleeps when no non-pinned node moves faster than
`SleepSpeed` (0.002 lattice units/s, 2 mm/s) and the drive is quiet for
`SleepHoldS` (0.75 s): a still body leaves the nodes
creeping at 0.4-1.1 mm/s (thighs 0.4, calves and arms 0.8-0.9, belly 1.1),
and asleep they are at most half a millimetre short of where they would
settle. At rest the thighs, calves and belly sleep; the breast volume sleeps
too (`SbVolume.DisturbedBy` reason 5 is a scene object within `RestReach` of
the rest box, not any object anywhere: 9.3 -> 0.6 ms per side at rest).

**Bone-engine reach as one vector** (`JellyTissue.Reach`): the drawn offset's
budget is one vector, not three axes - the slow part (the mean) and the
wobble share the room by their sizes, the slow part half of it at most
(`slowRoom = room x min(ReachMeanRoom, envSlow / (envSlow + env))`,
`wobbleRoom = room - max(slowRoom, |slow|)`). Per axis, the three budgets summed to 1.7x the room, the
belly rode its ceiling (33-39 mm under a 37 mm cap) and read as a teleport
from one side to the other.

**Self-test units** (`SbSelfTest`): body mesh vertices are metres, so their
deltas read in mm with `MeshMm` (1000); the lattice's own factor
(`LowerBindScale`) belongs only to lattice-unit quantities. `latnoise`,
`latceil`, `latround`, `latdrive`, `latdump`, `latwave`, `tune`,
`clothrow`, `skinheld`, `meshget` / `meshset`,
`boneget` / `boneset` are listed in the README.

**Thigh on bones** (`BellyThighPhysicsController`, `JellyTissue`): drawn
gains `OffsetDrawGain` / `SideDrawGain` (sideways 1.2) /
`ForwardDrawGain`; the drawn ceiling is `groupClamp` x
`JellyTissue.DrawnCeiling` (1.3), soft knee from 70 %, and `ReapplyStored`
caps at the hard limit (`MaxOffset` x `GroupMaxScale`, thigh 1.3, and the
zone's absolute ceiling, carried on by the strength: `ZoneCeiling`).
`cf_s_thigh03_L/R`
ride the thigh at 30 % (`CarryDefs`).

**Joint swings** (`BellyThighPhysicsController`, `JellyTissue`): capped in
degrees (`SwingLimitNow`: `SwingCap` x the bone's and the level's share,
and the bone's rail x the strength up to 2.5 times; above a strength of
100 % both go on slowly, by `JellyTissue.JointPast` - the power
`JointPastPow` (0.15) of the strength, x1.11 at 200 %: a joint is bone,
and a leg's root swung as far as the flesh's ceilings go carries the knee
centimetres aside). The strength does not touch the joint's spring: its
pace is the bone's own (`JellyTissue.BoneOmega`). Softened by the strength,
a leg's root would ring at 0.9 Hz at 200 % - near a riding loop's 0.56 Hz -
and swing like a pendulum from the hip, a third of a second behind the
body.
A strong motion lags a joint several times its limit, so the whole swing -
in degrees across the bone, in the character's axes - is scaled down to
fit as one vector (`JellyTissue.Reach` on the bone's `ReachMs` /
`ReachMean` / `ReachHeld`, room `ReachShare` x the limit) and then rounded
off by `SoftCeiling`. Rounded off at the limit alone it stands on the
limit and only its direction is left of the motion: the limb flips from
side to side inside a frame or two (the hips' drawn swing turns back
within two frames on 62-91 of the test loop's 360 frames at a high
strength). Then
it is drawn with `SwingDrawGain` (hips 0.7, shoulders
0.65, fingers 2) as q^gain about the swing's own axis
(`Quaternion.SlerpUnclamped`) and eased into, 1 - e^(-ease x dt) a frame
(11/s, shoulders 7/s); the shoulder flesh (`cf_s_shoulder02`) has
`OffsetDrawGain` 0.5. One-way joints have an anatomical stop on the state
itself (`SimulateSwing`, `HingeGive` 0.02 of the bone length, about one
degree): when the tip particle is behind the pose along the bending
direction (`HingeFrame`'s flex), its speed into the stop is taken out and
the part of the offset past the give is put back on the line in the same
frame - a finger always, a knee or elbow scaled by how straight it is. A
soft pull over several frames showed the finger bent back for all of them
(a body step is a bone length of lag in one frame); the drawn brake
(three quarters off a backwards swing) stays on top. The fingers' bending
direction comes from the hand itself: the knuckle line (index root to little
root) is the axis, and its cross product with the finger's direction points
to the palm on the left hand and to the back of the right (`HingeFrame`,
`jb.Side`); read off the fingers' own curl, an open hand had no stop and a
slightly bent one read either side, so fingers bent both ways.

**Pupils** (`ApplyEyeUv`, `SqueezeMax` 0.15, `BulgeMax` 0.15, `EyeSpeedFull`
0.6 m/s): the gauge is, by lag (the standard, `GroupAxisY` 0), the eyes' lag
before its drawn share - the drive, full at its ceiling `EyeUvMax` - and its
way; by speed (`GroupAxisY` 1), the eyes' target speed in the character's
frame (the eye plane), full at `EyeSpeedFull`, and the way they go. The gauge
is eased in and out (smoothstep), so small trembles barely press the pupil
and the press rounds off near the top. The pupil is pressed along the way by
the squeeze - by the axis shares of the way, so a slant presses both axes in
its measure - and widened across it by the bulge; both always follow their
mark through a slow spring (`PupilJellyHz` 2.5 Hz, four substeps a frame),
which smooths the eyes' quick bounces out. Jelly sets its damping
(`PupilDampStiff` 1 at 0, no overshoot; `PupilDampWobbly` 0.35 at 1, pressed
past the mark and back past round, like jelly). By lag the pupil is
round again as it passes its middle, by speed as the eyes slow down before a
turn. The size change along X and Y (never below -0.7) is laid on the
scale of the game's `EyeLookMaterialControll`: the game tiles the eye
texture by 1 + scale about the texture's middle, so a pupil 1 + size times
larger is (1 + scale) / (1 + size) − 1 (`PupilScale`; the character's pupil
width and height give the base, 0 at the standard 0.9). The material's
offset is not a texture offset but the gaze: the game adds it to the eye
angle (x, y, the length held to 1), maps that through the Wait ends to a
shift and multiplies it by Lerp(1, 5, scale) and `power`; the pupil stands
off the eye's middle by that shift / (1 + scale). `KeepGaze` sets the gaze
so this stays the same at the new scale - a size change alone would slide a
pupil that looks anywhere but straight. Koikatsu Sunshine lays the scale and
the shift the same way. Self-test `pupil X Y [s]` holds a size change, to
see which way the scale goes.

**ClothingHelper.** `SbRenderSync` keeps ClothingHelper's shadow proxy in
step with a deformed body. It is hooked in `SbMain.Start` (after every
plugin's Awake), and the proxy type is looked up only in the loaded
plugins' assemblies - not by `AccessTools.TypeByName`, whose scan of every
assembly makes HarmonyX log warnings about unrelated ones.

**Studio Soft Body.** `SbStudioSoftBody` stands this plugin aside for a
character Studio Soft Body (`org.codex.koikatsu.studiosoftbody`) has. That
plugin lays its own copy of her body mesh on the renderer (name ending
` [C2 external deformation research]`; garments ` [soft body garment
follow]`), deforms it and puts back the mesh it found when it lets go. Only
read, never changed: its `bodies` list (each entry's `Root` is her
ChaControl's transform, read at most 5 times a second by reflection - the
plugin is looked up in `Chainloader.PluginInfos` every 2 s until found) and
the names of the meshes on her renderers (once per mesh instance). A
version without that list falls back to the mesh names alone.
- `SbChara.PollStudioSoftBody` (every frame, only for a character switched
  on here) sets `StudioSoftBodyHolds`; `PhysicsOn` = `CharacterEnabled &&
  !StudioSoftBodyHolds` is what every pause reads: the groups'
  `CharacterOff`, `TryBuildAllInner` (nothing built), `SbSkin`'s owner
  tick, the window's zone state, and the bone engine through
  `BellyThighPhysicsController.SyncMaster`. On the flip she is torn down the
  same way as switched off, then rebuilt when it lets her go.
  `CharacterEnabled` stays as the user set it, and `ExportSettingsArray`
  still saves the bones as switched on while she is held.
- Every write path leaves a Studio Soft Body mesh alone: `CheckTopologyChanged`
  takes no copy of it, `RestoreOriginalInner` / `ScrubOwnDeformation` /
  `AdoptRefinedClone` write nothing into it, `SbRenderSync.SyncForBody`
  skips it.
- `SbStudioSoftBody.Keep`: a mesh of this plugin's (`OwnCopy`, a refined
  contact mesh) about to be destroyed while the renderer holds a Studio Soft
  Body copy may be the one it puts back, so it is parked instead.
  `Sweep` (every frame from `SbMain.Update`, and before a character it let
  go builds again) waits until the renderer holds something else: its own
  mesh put back means the game's original goes back in its place
  (`MfNodesFollow.MeshSwapped`, `SbRenderSync`), anything else means the
  parked mesh is destroyed.

**BreastPhysicsController.** `SbBreastPhysicsController` keeps the game's
own values in the rest shape of a part this plugin moves while
BreastPhysicsController (`com.snw.bepinex.breastphysicscontroller`) has its
own in that part's DynamicBone_Ver02. That plugin writes gravity and each
bone's damping, elasticity, stiffness, inert and rotation switch into the
breast (`Patterns[0].Params`, `ParticlePtns`, the particles, then
`ReSetupDynamicBoneBust(0)`) and butt (the particles only) DynamicBones of a
character it is enabled for, after a copy of the game's values
(`ParamCharaController.paramBackup`: `backupedBust` / `backupedHip`, `bust`
/ `hip` with `gravity` and `particles`) that it writes back when switched
off. Only read, never changed; the plugin is looked up in
`Chainloader.PluginInfos` every 2 s until found.
- The mesh engine skips a moved part's DynamicBone `LateUpdate`, so those
  values reach only `SbAuthoredShape.Apply` (the static rest solve) and
  `SbBulk.CapturePose` (the volume's gravity). A change of them changes
  the shape at rest and the gravity, which the tissue follows as it
  follows the body: nothing starts it again (`Tissue.Ready` goes false
  only for another chain of bones, i.e. another particle count). A
  Timeline track on them (KKPE's `leftBoobGravity` / `leftBoobForce` and
  the right ones) changes them every frame while it plays. Both read
  `SbBulk.GameGravity` / `GameElasticity` / `GameStiffness`, filled by
  `SbBreastPhysicsController.GameValues` at every `Apply`: a weighted sum
  of what the DynamicBone holds is compared first, and only a change reads
  again - the DynamicBone's own values, or the kept copy while
  `backupedBust` / `backupedHip` is set (`SbBulk.BpcOwn`, the zone page's
  note, a Debug log line on each change). The DynamicBone's `Force` goes on
  top of that gravity, as the game's particle update adds the two
  (`(Gravity + Force) * ObjectScale`); KKPE's breast editor writes it.
- `SbRig.TryReinitDynamicBone` (the hand-back of a part switched off here)
  keeps the gravity and each particle's damping, elasticity, stiffness,
  inert and rotation switch across the reinit and puts them back after it:
  `SetupParticles` / `setPtn` rebuild the particles from the pattern, which
  would drop values written into the particles alone (BreastPhysicsController's
  butt). With nothing else writing them the values are the pattern's, and
  putting them back changes nothing.

**Another plugin's shape of a mesh drawn here** (`IsvratJelly.SharedMesh`,
`SbSoft.SourceOf` / `UseSource`). Where the soft flesh runs, the renderer
draws this plugin's working copy (`SbMeshOwnership.OwnCopy`), made from
`SbOriginalMeshData.SharedOriginalRef`; a different mesh put on the renderer
is a new generation and the soft parts are built anew. A plugin that
reshapes the mesh (FootShape sculpts the feet into its own copy of the body
and of tights and socks) calls the public `IsvratJelly.SharedMesh` by
reflection instead (type name in assembly `IsvratEverythingJellyPhysic`,
main thread):
- `SourceOf(renderer)`: `SharedOriginalRef` while the renderer draws
  `OwnCopy`, else null - the mesh whose shape is shown, the one to sculpt.
- `Use(renderer, mesh)`: while `OwnCopy` is drawn, `mesh` (the same body:
  vertex count, bone weights, bind poses, triangle set - `SameBody`) becomes
  `SharedOriginalRef`, and every vertex whose position, normal or tangent
  differs from `BaseVertices` goes into `BaseVertices` / `Vertices` (the
  blend shape part kept) / `Normals` / `Tangents`, the applier's `WorkVerts`
  / `WorkNormals` / `WorkTangents` (`ForceFullWrite`) and `OwnCopy` itself
  (the first n0 vertices of a contact-refined copy); UVs likewise. A vertex
  the physics writes (`AffectedVertList`) is left on `OwnCopy` and sets
  `ShapesDirty` / `ShapesTaken`: the body rebuilds through
  `SbChara.PollBodyShapes` once the stamp held still for a check (0.5 s), a
  garment rebinds in `SbCloth.RebindChangedShapes` (`SbSoft.TakeSettledEdit`).
  Called again with the same mesh after its owner wrote it. False when
  `OwnCopy` is not drawn or the mesh is another body - the caller puts it
  on the renderer then; for the mesh this plugin was built on the kept data
  is brought up to date even so (a part switched off here and on again
  draws the owner's latest shape).
- `tools/deadcode` keeps the public members of public types in namespace
  `IsvratJelly` as roots (nothing in the plugin calls them).

**ClothSim.** A garment whose mesh name ends in `_cloth` (ClothSim's
simulated mesh, skinned to one bone it moves) is left out of
`SbGame.CollectClothes`, so it is never followed; ClothSim reads
`SharedMesh.SourceOf` for the garment's own mesh to put back.

**A frame, bone engine** (`Jelly/`):

1. `BellyThighPhysicsController` (one per character) holds the zones, their
   bones (`BoneMap`, `CarryDefs`) and settings.
2. `JiggleDriver` (same file) steps every zone's bones once per frame: a
   damped spring per bone (`JellyTissue.Step`; a target that is not a number
   skips the frame, a running state that holds one starts over from rest -
   `TargetVel` is a filter, and one such frame would otherwise keep a zone
   still for good), driven by how the bone's rest
   point accelerates, then writes the offset on top of the animated pose and
   takes it off again before the next frame. The spring's state is in the
   zone's own units, which every zone is tuned in. The axis gains (global
   axis limit x the zone's own, at most `MaxAxisGain` 12) scale the drawn
   offset, in character axes; the pose shift is a share of the drawn
   ceiling, so `Step` divides it by them. A strong motion then asks for
   several times the zone ceiling (`groupClamp`), so each bone has a reach
   gain per character axis (`JellyTissue.Reach`, state `JiggleBone.ReachMs`
   / `ReachMean` / `ReachHeld`): the drawn offset is split into its running
   mean over `ReachMeanTau` (0.4 s - the spring's slow lag behind the body)
   and the wobble around it; the mean square of the wobble over 0.5 s
   (`ReachTau`, `ReachMs.x`; one frame enters it at most at 3x the current
   envelope, `ReachSpike`, so a pose snap barely shrinks the motion after
   it) scales the wobble into its share of `ReachShare` (0.85) of the
   ceiling, so it keeps its shape. Compressed as a whole, the lag is the
   bulk of the offset and the bone shows a slow drift and no wobble. The
   slow part's size is what it holds still (`ReachHeld`, its own running
   mean over `ReachTau`) plus its swing around that (`ReachMs.y`, a mean
   square as the wobble's); the room is shared by the two sizes, the slow
   part `ReachMeanRoom` 0.5 of it at most. While the slow part is the
   smaller one both get the same gain and the drawn offset is a scaled
   copy of the state. The slow part's swing is scaled to its share; what
   it holds still is only rounded off within half the room (tanh), so a
   held pose shift is drawn the same with or without a swing. Rounded off
   as a whole, a steady stroke tens of times the room (a 4 Hz cheek under
   8 m/s2 asks for 120 mm against 2.5) makes a square wave of the slow
   part - a fifth of the stroke is in the running mean - and the flesh
   crosses the whole room inside a frame twice a stroke (per-frame trace
   of the zone: 8 of 12 mm in one frame; with the shares a sine at 0.8 of
   the room at 41, 60 and 144 fps). The direction sliders below 50 scale the drawn
   motion along their axis (`JellyTissue.DirectionShare`, smoothstep 0..50,
   none at 0). The envelope is measured
   before the zone's strength (`GainOf` x `JellyTissue.StandardStrength`,
   what 100 % stands for: the face 3, the eyes 2, any other zone 1 - a
   cheek's ceiling at its drawn share alone is 0.85 mm; the pupil's UV
   offset takes the sliders' own strength), which multiplies after it and
   scales the ceiling with the motion (`ZoneCeiling`): `groupClamp =
   min(hardLimit / drawShare, zoneLimit x strength)`, `hardLimit` being
   Max offset x the zone's share and its absolute ceiling, and `drawShare`
   the zone's `OffsetDrawGain` where that is below 1 - the hard limit holds
   the drawn offset, so a zone drawn at a share of its spring (the face
   27.5 %) reaches the whole of it (`drawnLimit` and the final guard hold
   the drawn value at `hardLimit`). The hard limit is where the anatomy
   ends at a strength of 100 %. A strength above 100 % that asks for more
   carries `groupClamp`, and `hardLimit` with it, on past it:
   `JellyTissue.PastLimit` - the limit x the power `PastLimitPow` (0.5) of
   how far past the strength asks, so every percent adds, each less than
   the one before (`ReapplyStored` and the followers' cap take the same
   number). Held at the limit, a zone that reached it would move the same
   at every strength from there on (eyes 7.3 / 7.4 mm and lips 9.0 / 9.1 mm
   at 100 / 200 % on a hard loop, the code's ceilings 8.5 and 10.2 mm);
   carried on, the ceilings there are 13.6 and 16.6 mm at 200 %. The joint
   flesh (knees, elbows, hips, shoulders: `JellyTissue.JointFlesh`) stays
   at its limit: it sits on a joint, and carried past it the limb reads as
   out of its socket.
   `JellyTissue.SoftCeiling` rounds the rest off
   towards the ceiling (as is up to 0.85, tanh above). A cut at
   the ceiling would turn a strong swing into a square wave (parked at one
   side, flipped across in a frame or two); a spring made stiffer near the
   ceiling, evaluated once a frame, would turn around inside one frame at
   Studio frame rates and buzz. A moving state is never corrected (no
   watchdog, no self-heal, no one-shot restart after a load: each of those
   would be a patch over a cause that is handled at its root - card data,
   joint swing, anchor capture - and each would read as a kick or a
   freeze). Every 8 s of `ClockNow` a bone resting at home (within 1 mm and
   slower than 5 mm/s against its target) is put exactly on it; a bone
   swinging through home keeps its swing. Debug
   mode logs the smallest reach gain of a zone's bones ("x0.25").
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
engines of the part. The breast's amount (`SbVolume` `Inertia`: its
Motion amount x the zone's and the overall strength x the mode's drive)
is `SbVolumeMotion.AmountOf`: as asked up to `AmountFree` (6, the slider's
top), past it `AmountFree` x the square root of how far past, so the
strength adds with every percent (`AmountTop` 24 bounds a value no setting
reaches). `BuildPose` draws the volume's displacement times the amount; an
amount above 1 is first cut by the swing (`ReferenceEnvelope` against the
breast's size), and then every node takes it only up to `RoundTop` (1.35,
a tanh top; plus `RoundFree` 2 under a small swing), the rest moving the
volume as a whole - `WholeShift`, the mean shift by mass and motion
weight, times each node's motion weight. The amount times every node's
own displacement multiplies the relief of the shape with the swing, and
under a large swing the breast stops being round; as a whole it keeps the
shape the volume gives it. `AppliedAmount` is the whole amount (the
contact reads the drawn swing from it). The window switches modes through
`IejQuick.SwitchStyleKeepSliders`: it records the sliders of both engines
(`Knobs`), applies the mode (its hidden fields too: mass offset, root
firmness, rebound, response, tissue amount) and writes the slider values
back, so a mode never moves a slider; back from Game the zone comes on with
its own sliders. The reset button and a double-click take the mode's values
(`QuickKnobStyleReference`). Saved as `<part>.Physics Style` (mesh) and `zst`
(bones). The breast styles carry a revision number (`SbStyle.BreastRevision`,
saved as `mune.Style Revision` and `bsr`): a breast saved under a lower
revision takes its style's current settings when it loads.

**Every Nth solve** (`SbSkin.EveryNthSolve`): cloth with little following and
cloth shading run every N frames counted in the
character's own solves (`SbChara.SolveTick`, `SolveStride`), never in
`Time.frameCount` - with Balanced/Fast strides the two would never meet.

**Normals snapshot** (`SbSkinnedNormals`): `Snapshot` on the main thread
takes only the bone matrices; the fallback vertices' skin matrices and their
inverses (`SkinFallback`, managed `AffineInverse`) are made at the start of
`RunStages` / `RunSerial`, on the stages' thread. The body keeps the
mesh's own tangents (`SbSkin.RunBodyNormals`): turned with the surface
they would have to be uploaded with every normal (1.5 ms a frame), and
turned on some frames only they step against the normals - a normal map
flickers while the flesh moves. A garment's tangents turn with its
normals, in one upload.

**Meshes with Read/Write off** (`MfUnity.Readable`): Unity refuses such a
mesh's arrays to scripts. Koikatsu Sunshine's Unity keeps a skinned mesh's
data in memory all the same and refuses in its managed layer only
(`Mesh.canAccess`): there the mesh, and this plugin's copy of it, is read
and written through the engine's own channel calls
(`GetAllocArrayFromChannelImpl`, `SetArrayForChannelImpl`,
`GetTrianglesImpl`, bound once as delegates; `LockedOpen` checks once per
mesh that its positions come out whole). Koikatsu's Unity refuses inside
the engine: such a garment stays out and the log names it once
(`SbSkin.BuildForCloth`). Every mesh read of `SbSoft` goes through
`MfUnity` (`Vertices`, `Normals`, `Tangents`, `Uv`, `Triangles`).

**Engine of a part** (`SbUI.Jelly.cs`): every part the mesh engine has
(`OneModeZones`: breasts, butt, thighs, calves, upper arms, forearms, and the
belly with the Pelvis zone) has one mode, the mesh, while the mesh engine
runs (`EngineIsMesh`); the bones drive such a part only when it does not run
at all. A part that comes in on the bone engine (a scene saved so, a copy,
the classic window) goes over to the mesh with its style
(`HandOneModeToMesh`, each frame from `SbChara.Update`).

**Breast volume guards** (`SbVolume.Solve`): NaN or more than 2 m of motion →
`Motion.Reset`; a fold (`Motion.MinJ <= 0`) held for `FoldHoldS` with nothing
touching it → `Motion.Reset`, counted in `FoldResets` and logged by
`SbChara.LogFoldResets`. `SbChara.LogRestarts` (Debug mode) looks at every
start again of the breast volumes once a second - `ResetRequested` (the
tissue set up again), `ResetTranslation` + `ResetRotation` (the body moved
0.5 m or turned 60° between two solves; below 15 solves a second the
limits are what 8 m/s and 900°/s cover in the solve's time, up to 150°,
so a run or a fast turn restarts nothing at a low frame rate), `ResetEmergency` (a runaway or a fold) -
and logs five or more in that second: a breast started again every frame
stands still and takes no contact. A folded breast does not rest (`RestCheck`);
`RestKey` folds every setting that shapes the settled breast, so a slider or
style wakes it.

**Log cadence** (Debug mode only): events (builds, teardowns, errors, the
self-test) are logged as they happen; the periodic lines are rare - `[Live]`,
`[Job]` (with `body=` / `cloth=` upload ms and `still=` uploads skipped as
unchanged), `[Contact]` and `[Cost]` every 30 s while a character has the
plugin on (`SbRig`; with none, `CostReset` starts the counters again with
no line; `[Cost]`: the plugin's own main-thread allocations per frame from `SbAllocProbe` around
`RunTickOwner` and the bone engine's `Simulate` - the heap counter is the
process's, so worker allocations in those windows count too - the breast
refinement's moving averages `StatExtend` / `StatApply` / `StatSkin` (and
`FineParts`: `ApplyFine` by its parts - collect, ring, faces, push,
normals, turn - and the touched keys, ring keys and ring faces; from
`RingParMin` (512) ring faces the faces, the ideal frames, the vertex skins
and the turns run on a contact helper team, `SbContactPar`, taken for the
call: `RingPrepare` first fills every lazy cache they read - the skins side
by side, the ideal frames level by level, parents first (`IdealLevels`) -
then the helpers each write only their own faces, keys and vertices, and
the normals' sums run alone in the triangle order, so the result is the
plain order's to the bit), the
mesh write and followers `SbSoft.CostWriteMs` / `CostFollowMs`, and the
breast soft contact solves run and asleep; then `[CostParts]`: per frame
the heap growth, time and calls of each part from `SbAllocProbe.Open` /
`Close` - the job wait, body write, contact capture and job start in
`TickOwnerInner`, the capture's normals, refinement, bone capsules, body
surfaces and scene objects in `CaptureContactSnapshot`, the worker's skin,
solve and map in `RunJobIn`, the breast soft solve around
`SbContactSoft.Step` - and that solve's stage averages, `SoftStageSum`:
the stages, "coarse" being the sum from the solve's start to stage 3,
then `SubMs` - the line needs' refine, surface, objects, smoothing and
merge, the after stage's couple, rebound, rise and object hold - and the
fine level's `FineStageMs` with its sweeps and active rows; each part's
longest single call in the window is appended as "(longest X ms)" from
2 ms up, `partPeak` / `PeakShownMs`; the `[Cost]` line also gives the
last scene-object list's time, `SbObjectScene.ScanMs`, made again every
`RescanSec`),
the "heap 20-30 s after the build" line per character (`SbChara.PollSettle`
opens `HeapWindow` in Debug mode only and then ends the post-build watch
at 30 s instead of 20; in it `SbAllocProbe.SampleAlone`, one frame in half
a second, has `RunTickOwner` wait for every character's worker job
(`SbChara.JoinForSample`, which leaves the join timers as they were)
before the tick and for the tick's own job right after it, so the main
thread's and the job's heap growth are the plugin's alone -
`AddHeapAlone` - beside the whole process's frame-to-frame growth), the `[Diag]` / `[Perf]` / `[Shell]` / GC
window every 60 s (`FinishDiagnosticWindow`), the bone engine's `hinges` and
`zones` summaries every 30 s (`DebugSummary`); what a bone scan found
(`SetupNote` / `FlushSetupNotes`) is written once and again only when it
changed, and a renderer's "restore to original" once, when there was
something of ours on it. Anything finer is the self-test's `report`.

**Frame cost in the log**: for a character the plugin builds (on and
built; any other has none of these windows), `SbChara.PollSettle` logs
the clothes floor's counts 8 s after a build, then measures from 10 to 20 s after it - when the
build's own work has settled - and logs "frame cost 10-20 s after the build"
(`PerfLine`): the mesh engine's main-thread segments (`PerfSeg`, timed in
`SbSkin.TickOwnerInner` and `FrameJobDispatch`), uploads, the wait for the
worker, the worker job, this character's `Update`, the plugin window
(`SbMain.PerfGuiMs`), the bone engine, garbage collections and the whole
frame.

**Window**:

| File | Role |
|---|---|
| `MeinaForge/MeinaForge/MfShell.cs` | The host: open shortcut (Ctrl+J and *OpenShortcut*), the window's place and size, the character on screen (the one selected in the Workspace), input blocking under the window (`MfInputBlocker.Tick`: a Studio text field is let go only on a press over the window). A drag holds the config's save-on-set (`ConfigHold`) and writes it once on release (`ConfigHoldRelease`). |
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
while Debug mode (log) is on. `report` also prints the engines' cost per
frame (`SbPerfProbe`: the lattice's prepare / contact / step / skin /
world and the breast's phases, Stopwatch ticks summed in
`SbLowerTissueVolume.SolveOwn` and `SbVolume.Solve`) and a zigzag count
per part and bone zone (frames in which a vertex or a bone reversed its
frame-to-frame motion by more than `ZigMm` 0.15 mm two frames running -
the flicker a centroid trace averages away); `tracebone NAME` traces one
positional bone for `dumptrace b` (drawn offset), `bRaw`, `bT` (target
drift), `bB` (rest pose vs scan anchor), `bP` (particle vs target), `bR` /
`bA` / `bS` (the bone as the revert, the re-apply and the simulation found
it), `bO` (axes ours at the revert / the re-apply, has-last), `bL` (now),
`bW` (last write); `zonebones Z` lists a zone's bones with their drawn
offset, the particle's distance from the target and the gain. `tune
latgain V` scales the lattice's push (`SbLowerTissue.GainScale`) for a
measurement. `softrec DIR` records every solve of the breasts' soft contact
into DIR (`soft_L.rec`, `soft_R.rec`, format MFSREC4, `SbVolume`
`SoftRecordFrame` with `SbContactSoft.RecordState`): what the solver was
given (the moved skin, the bodies' surface, the hand capsules, dt) and what
it answered (the dent, the push and its inner state per point); `softrec
off` closes the files. Two characters' breasts recording into one folder
share the file names: record one character at a time.

**Whose bone is it** (`BellyThighPhysicsController.CleanPose`, used by
`RevertAll` at the start of the simulation and by `ReapplyStored` in
LateUpdate): axis by axis. An axis still holding our last write (within
0.01 mm) is ours and our offset comes off it; an axis holding the same
value it held at that point last frame is someone else's absolute write
(the animator, a bone mod) and is the game's pose; anything else falls
back to the nearness test (closer to our write than to the pose we wrote
from = ours). A whole-vector test could not sort out three writers on one
bone: KKABMX writes `baseline + offset` absolutely in LateUpdate, we lay
our offset on that, and the Studio animator then rewrites the deform
bone's x and z (its clip carries no y) - the bone held our y on the
animator's x and z, and whether that counted as ours depended on the size
of the offset, so the elbow, knee and leg flesh flickered between two
rest poses after every move. `ForeignFrames` (the opt-in hand-over)
counts only frames where no axis is ours. Nothing checks that pose against
the scan afterwards: a guard that pinned a deform bone to its scan pose
whenever it sat more than three times the zone's reach away, and asked
for a hard repair at five times, fired on every running clip (the animator
moves `cf_s_*` bones by centimetres) - 28 repairs in 15 s of running, each
a rescan and a reset of every spring.

**An outfit change** (`BellyThighPhysicsController.CoordinateChanging`,
from KKAPI's `OnCoordinateBeingLoaded` and from a Harmony prefix on
`ChaControl.ChangeCoordinateType` / `ChangeCoordinateTypeAndReload` in
`BellyThighPhysicsPlugin.PatchStudioBoneCopy`; `SbChara.
OnCoordinateBeingLoaded`): while a coordinate loads the game rewrites the
body - the clothes' bones are new, KK_Pushup sets the bust per outfit, the
deform bones get their shape back from the sliders. An absolute write of
that kind landing between our apply and our revert is the one thing the
revert cannot sort out: the revert takes our offsets off what the game
wrote, the rescan a few frames later keeps that as the clean pose, and
every change caves the flesh in a little further - a calf folding in on
itself after a few outfit changes, reported from Studio. KKAPI's event
comes with the load, so the prefix goes first. For a character the plugin
has driven: its own pause (`SuspendUntil`, 3 s - `JiggleDriver.RestoreOne`
puts its clean pose back before the game starts, the frame loop keeps its
bones in the game's pose while it loads and anchors them on the settled
pose after it, `ReanchorPending` → `Reanchor`; the other characters keep
moving, the engine-wide `SuspendFor` is a scene load's alone - a
character's reload (`OnReload`, 3 s) and hard repair (`HardRepair`, 0.5 s)
pause only that character the same way, and Studio's FK/IK copy, which asks
`SuspendFor` once per bone, makes the skeleton clean once a frame
(`_suspendCleanFrame`) and only extends the pause after that), a rescan and,
1.5 s on, `RequestHardRepair` - the bones rebuilt from the game's own shape
data (`UpdateShapeBody`) and anchored on that, so whatever a change left is
undone by the next. A character the plugin never drove is not touched and
pauses nobody. Both paths call it; `RestartRescan` stops the pending
repair with the other coroutines and it is started afresh, so one repair
comes 1.5 s after the last call. The mesh engine's shape watch
(`SbShapeWatch`: the breast and butt DynamicBones' bones, their parents
up to the character and the skin bones under them; the nipple bones,
`*bnip*`, left out - their stand is a state the game, Studio's slider and
Timeline change at any time, and the soft parts follow it every frame)
builds again only for a scale more than 5 % off the built one
(`ShapeEditShare`: a shape edit; a squash another plugin plays on
`cf_d_siri` with the animation is carried by the bones, and a rebuild for
it once it holds still at a Timeline's stop would be a hitch). It
stops building after four shape-bone changes in 30 s until a load, gets its builds back on a
coordinate change (`SbChara.OnCoordinateBeingLoaded`), since a per-outfit
bust is such a change. A change is built once the bones have held still for
two updates and 50 ms (`SbShapeWatch.StableSeconds`), alike at any frame
rate.

**Hair and clothes chains** (`AddChains`): a transform counts as a bone
only if a mesh of the piece is skinned to it (`AddSkinBones`); the
piece's structure nodes (`cf_o_root`, `n_top_a`, a garment's named
pivots) are moved by the game by decimetres when it rebuilds the piece,
and a spring on them chased that and threw the garment about. The entry is hidden from ConfigurationManager
(`MeinaForge/MfConfigHidden.cs`) and emptied after each command; `dumpmesh`
and `capture` write into `UserData\IsvratEverythingJellyPhysic\SelfTest`
only (`SbSelfTest.OutFile`).

**Global bone limits.** `Max offset` (0.193) and `Axis limit X/Y/Z` (10)
are the base every zone's strength (`JellyTissue.OffsetDrawGain`, the axis
gains, the caps) is tuned on: the axis limit scales the motion directly, so
at 1 / 0.05 the torso zones move about ten times less. Defaults
`DefaultMaxOffset` / `DefaultAxisLimit`.

**Defaults revision.** `[General] Defaults revision` behind
`DefaultsRevision`: every zone default, `Enable on characters by default`,
`Nipples follow the breast`, `Max offset` and `Axis limit X/Y/Z` are set
back to the values in code, once (BepInEx never looks at a default again).
This is the only config migration.

**Scene settings.** Every character's settings live in the scene's data:
`JellySceneController.OnSceneSave` writes key `c` - the character's scene
key (`dicObjectCtrl`) to `{ "b": bones, "m": mesh }`, the blocks
`BellyThighPhysicsController.ExportScene` and `SbChara.ExportScene` return
(null, so no block, for a character the plugin was never switched on for).
A character's first `OnReload` gives it the standard (`ApplyDefaults` /
`ReadSettings(null)`); `OnSceneLoad` puts the scene's blocks onto the
loaded characters by key (`ApplyCharacters`, on Import too), and
`OnObjectsCopied` gives a copy its source's blocks. The two come in either
order: Studio's Load button spreads the load over frames and the
characters' `Start` (KKAPI calls `OnReload` from it) runs first, while
`Studio.ImportScene`, `Studio.Duplicate` and a direct `Studio.LoadScene`
call raise the scene event before it. So in Studio a reload keeps what the
character has (`_settingsInitialized` in the bone engine, `_settingsGiven`
in the mesh engine) - whatever a plugin reloads a character for, too; the
standard comes only at the first reload of a character nothing was given
to; a swap for another card (Studio's Change character) keeps the
settings in both engines. A scene without `c`
(the older layout) has the settings inside its characters' card data: read
once by `ImportFromOldScene` (plugin id, then the legacy id), written into
`c` on the next save. The Extras saved in a scene (key `x`) hold only while
that scene is open; the bone engine's own settings
are never written into a scene, and the key `g` older scenes carry is
ignored: `JellySceneSettings` notes the user's own values before a scene sets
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

**Blend shapes on the body.** The soft parts are built on the body as it
is drawn: the captured mesh with the renderer's blend shape weights now
(`SbSoft.Reblend`, at every build). A third party that puts a copy of the
working mesh on the body with blend shapes added - Pregnancy+ makes its
belly so: a copy of the renderer's mesh, a blend shape on it, the shape's
weight as the belly's size - has that copy taken as the original
(`SbSoft.TakeShapeCopy`): it is the same body (the same vertices outside
what the plugin moves, the same triangles, bone weights and bind poses),
the plugin's own deformation is scrubbed out of it, the working copy is
made from it again and the physics keeps running. `SbChara.PollBodyShapes`
(every 0.5 s) builds the character again once the weights and the taken
copies have held still between two checks, so a dragged slider is waited
out. A copy that is not the same body is a new body: torn down and built
anew.

**Bones a DynamicBone moves.** A game `DynamicBone` puts every transform it
simulates (its `m_Root` and everything under it but `m_Exclusions`) back to
its own rest pose in `Update` and moves it in `LateUpdate`, every frame.
A bone zone on the same bone would take that write for the rest pose
(`CleanPose`: not our value, so a new base) and the DynamicBone ours, and the
pair never settles, even in a still pose - an uncensor's `cf_J_Vagina_*`
chains, which Better Penetration works with, did exactly that. So
`CollectDynamicBoneDriven` (every `SetupBones`) gathers those transforms from
all `DynamicBone`s of the character, switched on or not (another plugin may
switch one on at any time), and `AddBone` leaves them to their DynamicBone;
the setup note lists the zone bones left so. The breast and butt physics is
`DynamicBone_Ver02`, another component, paused while its zone runs.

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

What a job reads is its own: the capsules and each body surface frame are
copied into the character's `AsyncCaps` when the job starts
(`SbCapsuleSnapshot.CopyFrom`, `SbContactSurfaceRig.Frame.CopyFrom`; a rig's
frames are a ring of three written in place, and a job may run on a few
frames with FrameRateFirst). What a job publishes for the main thread is
whole: a breast's reach for the scene objects is one of two boxes filled in
turn (`SbVolume.ObjectBox`). A body capsule's speed is its move by the game
time since its last update (`SbContactSource.Update`), whichever character
asks first in a frame; it reads zero only past the longest span a solve
takes (`SbClock.Longest`), so a recording's long frames keep it.
