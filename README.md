# IsvratEverythingJellyPhysic 1.0 — soft flesh for Koikatsu and Koikatsu Sunshine Studio

`KK_IsvratEverythingJellyPhysic_1.0.dll` for Koikatsu,
`KKS_IsvratEverythingJellyPhysic_1.0.dll` for Koikatsu Sunshine (one file each,
managed C# only — no native code) · BepInEx plugin · GUID
`isvrat.kk.isvrateverythingjellyphysic`

Makes a moving character's body soft: breasts, butt, thighs, calves and arms
sway as flesh, and the smaller zones (belly, pelvis, back, face, neck, joints,
fingers, pupils and more) follow the motion with a little lag and bounce.
Everything is set in **one window**, per character, and saved with the scene.

**New here?** [TUTORIAL.md](TUTORIAL.md) walks you through it step by step.
Plugin page: [isvrat.com](https://isvrat.com/plugins/jelly-physic/) · source
code: [GitHub](https://github.com/dinpatreon-jpg/IsvratEverythingJellyPhysic).

It has two engines:

| Engine | What it moves |
|---|---|
| **Mesh** | Breasts, butt, thighs, calves, upper arms and forearms. The skin itself is simulated as a soft lattice (breasts: a soft volume) around the bone. It has volume and contact, and clothes and accessories follow the flesh. |
| **Bones** | The smaller zones - belly, pelvis, back, face, neck, joints, fingers, hair and more - and breasts, butt, thighs, calves and arms only while the mesh engine is not running. Their deform bones shift or swing a little after the body moves. Pupils pulse and squash on the eye texture. |

**Physics is off for every character by default.** You switch it on in the
window, character by character. The choice is saved with the scene. A
character it is off for is not touched at all: no mesh, bone, material or
physics setting of it is changed, nothing is added to it, and nothing is
written into its card or scene data.

**Breasts and butt keep the game's own physics** (DynamicBone) until you
switch **Breasts** / **Butt** to this plugin (**⚙ → Breasts and butt**, or
their zone tiles). Then this plugin moves them and the game's physics for
that part is paused; switch it back and the game's physics works in full.
Never both at once.

---

## Requirements

| What | Where it lives | Why it is needed |
|---|---|---|
| Koikatsu or Koikatsu Sunshine with Studio (`CharaStudio.exe`) | game folder | the window and the mesh engine work in Studio |
| BepInEx 5 | `BepInEx\core\` | plugin loader (any normal HF Patch / BetterRepack install has it) |
| KKAPI (Modding API) - KKSAPI in Koikatsu Sunshine | `BepInEx\plugins\KKAPI.dll` / `KKSAPI.dll` | characters, Studio, saving |
| ExtensibleSaveFormat (part of BepisPlugins) | `BepInEx\plugins\KK_BepisPlugins\` / `KKS_BepisPlugins\` | stores the settings in scenes and cards |

In the main game (outside Studio) only the bone zones run, in a simple
window opened with **Ctrl+J**.

## Installation

1. Close the game.
2. Take the archive for your game:
   - Koikatsu: `IsvratEverythingJellyPhysic_1.0.zip` - copy
     `BepInEx\plugins\KK_IsvratEverythingJellyPhysic_1.0.dll` into the same
     folder of your game;
   - Koikatsu Sunshine: `IsvratEverythingJellyPhysic_KKS_1.0.zip` - copy
     `BepInEx\plugins\KKS_IsvratEverythingJellyPhysic_1.0.dll` into the same
     folder of your game.

   That is the whole plugin: one managed .NET assembly, no native DLL. Each
   file is for its own game only.
3. Start Studio.

**Only one copy.** If any of these are in `BepInEx\plugins`, remove them:
the folders `IsvratEverythingJellyPhysic` and
`KK_IsvratEverythingJellyPhysic`, and the files `KK_MeinaJelly.dll`,
`KK_MeinaForge.dll`, `KK_EverythingJelly.dll` and any loose `MFNative.dll`.
They are other copies of this plugin, and two engines on one skeleton fight
each other. If one is left in, the plugin switches the clashing part off and
says so in a notice on screen at start (with an **OK** button), naming the
file to remove.

To uninstall, delete the DLL (`KK_...` or `KKS_IsvratEverythingJellyPhysic_1.0.dll`). Scenes keep
their saved data. Without the plugin, the characters simply don't jiggle.

---

## Quick start

1. Load a scene where a character moves (an animation, a pose sequence, a
   timeline).
2. Select the character in the Studio **Workspace**.
3. Open the window: **Ctrl+J** (a second shortcut can be set in the config,
   *OpenShortcut*).
4. Switch the character on: the **OFF** pill at the top right, or **Turn on**
   on the "Physics is off for this character" bar.
5. Every zone starts at its **standard**, which is strong on purpose: it is
   easier to turn down what moves too much than to hunt for motion that
   isn't there.
6. Turn down **Strength** (everything) and the bar of single zones where
   it moves more than you like. Clothes keep their gap over the skin at any
   strength, so this is a matter of taste.
7. For the same look on everyone: **⚙ → Apply this character to everyone**.
8. Save the scene. Everything is stored in it.

## Common tasks

The short version of the [tutorial](TUTORIAL.md); the sections below
describe every control in full.

| To… | Do this |
|---|---|
| check that it loaded | Open a scene, select a character in the Workspace, press **Ctrl+J**: the window opens. |
| get less or more motion | Coarse to fine: **Strength** on Home (everything on this character) → a zone's **bar** (that zone, on top of Strength) → an **area switch** (a whole area off, its zones keep their settings) → a zone's **picture** (one zone off). Above 200 %: **⚙ → Window → Strength up to**. |
| give breasts, butt or thighs another feel | Click the zone's name → **Physics mode**: Soft, Standard, Realistic or Game. Your sliders stay. |
| keep the game's own breast or butt physics | **⚙ → Breasts and butt** off for that part, or its mode **Game**. |
| make one zone swing slower, longer or freer one way | Open it → **How it moves**: Speed, Wobble, Up and down / Side to side / Front and back. A slider that differs from the standard is pink; double-click it to go back. |
| keep clothes over the moving flesh | **⚙ → Extras**: Skirts follow, Accessories follow, Clothes reach. Skin still shows through a garment: the **Clothes** zone page → **Through the body**, **Offset** first. |
| let bodies and hands press the flesh | **⚙ → Extras → Contact** (off by default), then Own hands press and Breast contact. A body still sinks in: **⚙ → Contact - how bodies press**, **Thickness** first. |
| keep FPS up with several characters | **⚙ → Performance → Speed**: Balanced or Fast; switch off the zones and areas you don't see; keep Contact off unless the scene needs it. |
| give everyone the same look | Set one character up, then **⚙ → Scene → Apply this character to everyone**. |
| keep it | Save the scene. A scene saved with the plugin opens fine without it - the characters just don't jiggle. |
| use it in the main game | **Ctrl+J** opens a simple window with the bone zones and their presets. |

Something wrong? See [Troubleshooting](#troubleshooting).

---

## The window

The window works on the character selected in the Workspace (with several
selected, it keeps showing the one it showed before). It has three views:
**Home**, **a zone**, and **⚙ Settings**. Hover any control for a short
explanation; on every slider a double-click puts it back to its standard
value, and Shift+drag moves it in fine steps.

### Header

| Control | What it does |
|---|---|
| **‹** (zone and settings views) | Back to Home. |
| **ON / OFF** pill | This character's physics, both engines at once. Off keeps every setting. The line under the header is pink while it is on, grey while it is off. |
| **⚙** (Home) | Opens the settings. |
| **✕** | Closes the window (Ctrl+J opens it again). |

### Home

| Control | Range | What it does |
|---|---|---|
| **Strength** | 0–200 % (up to 500 %, see *Strength up to*) | How much everything on this character moves, on top of the zones' own strengths. 100 % = the standard. The round arrow puts it back to 100 %. |
| **Area switch** (Head, Face, Torso, Arms, Legs, Other) | switch | Turns every zone of the area on or off at once (settings are kept). "2 of 5 on" counts the zones that are on. |
| **Zone tile — picture** | click | The zone's on/off switch. Pink = on; grey = off; amber = on but paused, because this character's physics or the zone's engine is off. |
| **Zone tile — name** | click | Opens the zone. |
| **Zone tile — bar** | 0–200 % | The zone's own strength (double-click: 100 %). |
| **Zone tile — mark** | — | The engine that drives the zone: **peach grid** = mesh, **lilac bone** = bones. |

The pictures follow one rule: the zone's own part is solid, the body around
it is a faint line (a solid thigh over a line of the lower leg, a solid
elbow on a line arm).

### A zone

| Control | What it does |
|---|---|
| **Picture and switch** | The zone on or off; the line under the name says what drives it now (mesh, bones, paused, off). |
| **One mode** | Breasts, butt, thighs, calves, upper arms and forearms have no engine choice: the mesh moves the flesh of the whole part - breasts and butt also swing on their root; a limb's flesh moves most in its middle and is held at the joints, while the **Hips**, **Knees & ankles**, **Shoulders** and **Elbows** zones swing the limb itself. Both engines on one part would move it twice. Only if the mesh engine is not running at all do these parts run on bones. |
| **Strength** | The same as the tile's bar: how much this zone moves, 0–200 %. |
| **Physics mode** | Only on **Breasts**, **Butt** and **Thighs** (see below). |
| **How it moves** | The sliders of this engine (next section). The note on the right of the title is the zone's swing rate and the time it takes to calm down (bones), or "mesh flesh". |
| **Back to Standard** / **Sliders to ... defaults** | Puts every slider back to the zone's standard - on breasts, butt and thighs, to the defaults of the current physics mode - and the strength stays. Greyed out ("... - nothing changed", "Sliders at ... defaults") while nothing differs. |
| **Through the body** | Only on **Clothes**: how garments keep off the moving flesh, for every character (see *The Clothes page* below). |

**Physics modes.** Each mode is its own physics, not a set of slider
values: its own character of flesh (mass, root, rebound, how the flesh turns
at the ends) and its own amount of motion, the same in both engines:

- **Soft** - soft, heavy flesh. The breast swings widest and slowest,
  follows the body late, rings out long and changes its shape as it moves:
  it squeezes and spreads and sways to the sides. Butt and thighs wobble in
  themselves (about 1.4x the motion of Standard).
- **Standard** - the default. The breast has a heavy swing in firmer flesh:
  it moves as one piece on a firm root, follows the body closely, brakes big
  swings and keeps its rounded shape (half of the flattening against the
  chest is taken out).
- **Realistic** - for the breast the strongest of the three (about 1.3x the
  motion of Standard): heavy flesh on a firm root that answers a move at
  once and swings furthest, without braking. It does not keep its shape - it
  squeezes on the way up and stretches on the way down, a wave runs through
  its inside, it turns hard at the ends - and then it settles in one or two
  swings. Butt and thighs in Realistic are firm and settle fast (about 0.75x
  the motion of Standard, in a few swings); the butt is pressed in only a
  little.
- **Game** - this part switched off: the game's own physics for breasts and
  butt is back (thighs: no motion).

A mode is taken the moment the mouse button goes down on it. It changes
both engines of the part and acts at once, on a resting breast too. **The
sliders stay where you put them**: switching modes, Game and back included,
never moves them. Each mode has its own slider defaults - the button under
the sliders brings all of them back, a double-click one slider.

A slider whose value differs from the standard (on breasts, butt and
thighs: the current mode's default) turns **pink** (its picture and its
value); the small tick on the track is that value (double-click the slider
to go back to it).

**The standard.** Every zone starts at its standard, which is strong on
purpose - you turn down what is too much. The face zones and the pupils have
a gentler standard, so the face moves subtly.

### The sliders

Each slider writes straight into the settings its engine reads every frame,
so the change shows at once, even during an animation. Which sliders a zone
has depends on its engine:

| Slider | Bones | Mesh: thighs, calves, arms, butt | Mesh: breasts |
|---|---|---|---|
| Speed | ✓ | ✓ | ✓ |
| Wobble | ✓ | ✓ | ✓ |
| Softness | | ✓ | ✓ |
| Up and down | ✓ | ✓ | ✓ |
| Side to side | ✓ (not knees & ankles) | ✓ | ✓ |
| Front and back | ✓ | ✓ | ✓ |
| One piece | zones with several bones that are not limbs or joints | | ✓ |
| Settles with gravity | not joints | | ✓ |
| Landing kick | body flesh (not face, joints, hair, clothes) | ✓ | |

The **Pupil** zone has its own two sliders, **Pulse** and **Squash**.

**Speed** (slower ↔ faster, −1 … +1, middle 0)
: How fast the flesh swings back and forth. On bones the value shown is the
  real result in swings per second (it includes the zone's softness and
  weight); one step from the middle to an end changes it by ×1.41. On mesh
  the value is the swing rate against the middle of the slider: ×0.71–×1.41
  on the lattice parts, ×0.25–×4 on the breasts. The standard is 0, except
  thighs, calves and breasts (−0.3, heavier) and pelvis, back, neck and
  crotch (+0.3, lighter).

**Wobble** (calms fast ↔ wobbles long, 0 … 1)
: How long the flesh keeps wobbling after the body stops. It does not change
  how fast it swings. On bones the value is the time a swing needs to fade
  to 1 % ("calm in 1.3 s"); every 0.2 to the right makes it about twice as
  long. On mesh it is shown as a percentage of the slider. Standard on
  bones: 0.74 for flesh (face 0.68), 0.60 for joints; the pelvis and back at
  most 0.36 and the neck, belly and crotch at most 0.42, so they calm down
  soon after a stop.

**Softness** (firm ↔ soft, 0 … 100; mesh only)
: Soft flesh changes its shape while it swings — waves run through it and it
  swings a little wider and slower; firm flesh keeps its shape and moves as
  one piece. On bones the same feel comes from **Speed** and **One piece**.

**Up and down / Side to side / Front and back** (firmer ↔ freer, 0 … 100, middle 50)
: How freely the flesh gives way in that direction of the character's body.
  50 = normal; on bones and on the mesh lattice parts it is held four times
  firmer that way at 0 and four times softer at 100 (it swings wider and
  slower that way). The mesh breast has a wider range: about 7x firmer at
  0, and above the middle it softens ever faster (about 50x at 100), so
  small steps are enough there. The value reads "normal",
  "freer +20 %" or "firmer 30 %" — the distance from the middle. Knees and
  ankles are hinges and have no sideways slider. Standard on bones: up–down
  and sideways 63, front–back 52 (face: 60 and 50) - front–back is the
  direction the body moves in most, so it is held a little firmer; thighs
  have front–back 6 lower and sideways 6 higher; joints sit at 50 (sideways
  40).

**One piece** (parts move apart ↔ moves as one, 0 … 100 %)
: How much the bones of the zone move together. High: the zone moves as one
  body, all its parts in step, each by its own share (a long breast bends as
  one piece). Low: each part swings on its own spring and the outer parts
  lag behind the inner ones. On the mesh breast it is how strongly the inside
  of the breast follows its surface. Standard on bones: 2 % (face 4 %), the
  breast 85 %. Limbs, back and pelvis always move as one piece and have no
  slider.

**Settles with gravity** (none ↔ a lot, 0 … 3)
: How far the flesh shifts towards the ground when the body leans, lies down
  or hangs upside down. A character standing upright keeps the game's exact
  pose. At 1, lying on the side shifts the flesh by about a third of the
  zone's reach. Standard: 0.95 for body flesh, less on the face, 0.6× on hair
  and clothes, 0 on joints (a joint that sags looks broken).

**Landing kick** (none ↔ strong, 0 … 3)
: Animations carry no landing shock. This finds the moments when a fall
  stops suddenly (landings, stomps, jumps) and gives the flesh a downward
  kick of that size. 0 = off. Standard on bones: 0.8 for body flesh.

**Pulse** (none ↔ strong, ×0 … ×3; Pupil zone)
: How much the pupils grow and shrink as the eyes move. The pupil's
  *movement* is the **Eyes** zone; with Eyes off, the pupils stay still too.

**Squash** (none ↔ strong, ×0 … ×2; Pupil zone)
: How much up and down eye motion squashes the pupils (and stretches them
  back).

Extra sliders of the mesh breasts:

**Keep shape** (may go flat ↔ keeps round, 0 … 100 %)
: How much of the breast's backward squash toward the chest is taken out of
  what you see. It still swings, sways and bounces - it just does not go flat.
  Standard: 50 %; Soft and Realistic: 0.

**Squeeze into chest** (barely ↔ fully, ×0 … ×1.5)
: How hard the body's forward and back moves press the breast into the chest
  (×1 = all of it). Soft: ×1.15, Standard: ×0.85, Realistic: ×1.4.

**Sideways push** (barely ↔ fully, ×0 … ×1.5)
: How much of the body's side-to-side motion the breast takes in. Soft: ×1.15,
  Standard: ×1, Realistic: ×1.3.

Extra sliders of the mesh butt and thighs:

**Pressed in** (butt; barely ↔ fully, 0 … 100 %)
: How much of the butt's inward motion is kept - the skin pressed into the
  body by its own swing, by contact pushes and by contact imprints. Outward
  motion stays as it is. Soft: 100 %, Standard: 60 %, Realistic: 45 %.

**Reach** (short ↔ far, ×0.3 … ×3)
: How far the skin may move before it is braked softly. Lower = calm and
  never far off; higher = bigger swings.

**Smooth skin** (fine ripples ↔ smooth, 0 … 100)
: How evenly neighbouring skin moves: higher = no creases or edges, lower =
  finer ripples run over the flesh.

Some zones are always drawn smaller than their spring moves, so they read as
flesh and not as a moving part: the face at 25 % (the lips - mouth corners
and lip edges - at 50 %), the belly at 70 %, the neck at 40 %, breasts on
bones at 28.8 % with their side to side motion at another 40 % of that, the
back at 33 %, the pelvis (the lower belly as it reads on screen) at 60 %,
the shoulder flesh at 50 %.
Breasts on the mesh move at 30 % of their simulated motion (hands pressing
them are not affected). Thighs are drawn larger: bones at 156 %, the mesh
thigh's share of the lattice motion x1.56, the butt part unchanged. Their
ceilings grow less, so the extra strength shows in ordinary motion while a
hard shake stops at the ceiling: the mesh thigh's skin ceiling is x1.2 and
the thigh's bone ceiling 30 % wider, and near it the motion is rounded off
softly instead of being cut flat. The knee end of the thigh's bones rides
along with only 30 % of the thigh's motion - the knee and the calf have
their own springs. So under strong shaking the thigh bends in a soft curve,
keeps its thickness and does not break at the knee. Fingers swing twice as
wide as their spring, hips 1.3 times, shoulders at 65 %. **Strength** works on top of it.

The thigh moves less front to back and more to the sides, in its own
directions: front is where the face looks in the T-pose, the sides are the
sides of the legs in the T-pose, whatever the leg's pose now. On the mesh the
body's motion pushes the thigh's flesh 0.45x front to back and 1.25x to the
sides, and front–back is held only 1.5x firmer than the middle - a spring
much firmer one way than the others makes the lattice move in edges. On bones
the thigh's front–back motion is drawn at 65 % and its sideways motion at
120 %.

The flesh on the knee and the elbow moves only the way the kneecap or the
elbow points, never up and down along the limb (that would read as the
joint stretching). A knee or elbow near straight brakes a swing that would
bend it backwards; the brake fades in smoothly as the joint straightens, so
a still limb near straight does not twitch.

The legs and arms on the mesh are held by their joints: the motion grows
smoothly from the knee, ankle, elbow, wrist and shoulder and is full only in
the middle of the limb, and no skin point moves more than about a third of
the limb's radius there. Strong shaking bends a limb in a soft curve; it does
not fold into corners at the knee or ankle.

### The Clothes page: through the body

The **Clothes** zone page has one more section under its sliders, **Through
the body**: how garments keep off the soft flesh that moves under them. It
works on the garments the mesh engine carries (breast garments, skirts,
everything on the butt and legs, sleeves on mesh arms), for every character,
and is saved in the config. A slider that differs from its standard is pink;
double-click it to go back, or **Back to the standard fit** for all six.

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Offset** | 0–6 mm | 0 | Extra gap a garment keeps above the flesh while the flesh moves under it. It fades in with the motion (full once the skin under it has moved 3 mm), so a still body keeps the game's exact fit. The first fix when skin shows through tights, shorts or a jacket under strong shaking. |
| **Gap kept** | 50–100 % | 90 % | How much of its own gap above the skin a garment keeps while the flesh moves. 100 % = the gap it has in the pose stays as it is; lower lets the flesh come closer before the garment gives way. |
| **Room on a swing** | 0–10 mm | 2 mm | The most extra room a garment gets while the skin under it swings outward; the skin held under tights and shorts keeps the same room. Higher = no patches of skin through the fabric at the top of a swing. |
| **Room per swing** | 0–50 % | 5 % | The share of the skin's outward swing added as that room, up to *Room on a swing*. |
| **Held up to** | 1–7 cm | 3 cm | Garment points up to this far above the skin are kept off it; farther ones (a skirt's hem, a loose coat) hang free. Raise it when a loose top or a skirt lets the flesh through. Works within **⚙ → Extras → Clothes reach**. |
| **Inside up to** | 0–3 cm | 1 cm | Garment points that already sit inside the skin in the game's own pose (tights, a tight waistband) are kept from sinking deeper - up to this depth. Raise it when tight clothes sink into moving flesh. |

### ⚙ Settings

**Breasts and butt - plugin or game** (this character)

The game has its own jiggle for breasts and butt (DynamicBone). Two engines
on the same flesh fight each other, so only one moves a part:

| Switch | On | Off |
|---|---|---|
| **Breasts** | This plugin moves the breasts; the game's breast physics is paused for this character. | The plugin leaves the breasts alone; the game's physics works as without the plugin. |
| **Butt** | The same for the butt. | The same for the butt. |

Keep a part off for the game's own look, or when another mod drives those
bones. The switch is the same as the on/off of the zone's tile.

**Extras**, each on its own switch (they apply to every character; saved with
the scene and taken over from it when it loads):

| Switch | What it does |
|---|---|
| **Contact** | The master switch: bodies press into each other's flesh (other characters, and with **Own hands press** also this character's own hands). Mesh and bone zones. **Off by default.** Off: nothing presses anything - the two switches below do nothing even if ticked, and a dent still showing lets go at once. |
| **Own hands press** | This character's own hands and arms dent its own legs, butt and belly (a hand resting on the thigh); its own hands and thighs also dent its own breasts. Its own arms never press its own breasts (their contact shapes are thicker than the drawn arm, so they would squeeze a breast they do not touch). Needs **Contact**. |
| **Breast contact** | This character's mesh breasts get the fine contact: fingers sink in and the flesh is squeezed out around them. Needs **Contact**. Off: the breasts take no contact at all, and a dent still showing lets go at once. |
| **Skirts follow** | Skirts and other hanging garments move with the butt and thighs, so the flesh does not pass through them. Characters rebuild after a change (a second). |
| **Accessories follow** | Bracelets, armbands, garters and anklets ride the flesh of the arm or leg they sit on. |
| **Swing under IK** | Hips, knees, ankles, shoulders and elbows keep swinging while Studio IK poses the limb. Off: IK limbs stay exactly as posed. |
| **Clothes reach** (slider, 2–25 cm, standard 7 cm) | How far from the soft flesh a garment still moves with it. Larger = fewer clip-throughs (a skirt hanging off the butt, a loose dress), more work when a character is built. The characters rebuild when you let go of the slider. Only clothes: it has nothing to do with contact. |

**Contact - how bodies press** (every character; saved with the scene like
the Extras; they act while **Contact** is on)

The bodies that press the flesh are the game's own collider capsules of each
character (hands, arms, legs and the rest), not the body you see. Where a
capsule is thinner than the drawn body, the body sinks into the flesh before
its capsule touches it - that is the clipping these sliders take out. A
slider that differs from its standard is pink; **Back to the standard
contact** puts all three back.

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Thickness** | 0–30 mm | 0 | Extra thickness of every touching body: the flesh gives way before the drawn body reaches it. The first slider to try when a hand or a leg sinks into the flesh. Mesh legs, butt and arms, and the bone zones; the breasts' fine contact feels the real body surface and does not need it. |
| **Passes through at** | 2–25 cm | 7 cm | A body sunk deeper than this into the flesh passes through it instead of pushing it, as in the game; the push fades out between 0.7x and 1.3x of it. Higher = deep presses (bodies pressed hard together) still dent; lower = bodies that overlap a lot leave the flesh alone. |
| **Give way** | x0.25–x4 | x1 | How fast the flesh gets out of a touching body's way. Higher = less clipping on quick touches; very high can make the flesh twitch. |

**Log** (saved in the config)

| Switch | What it does |
|---|---|
| **Debug mode (log)** | Writes the plugin's log to `BepInEx\LogOutput.log`: start-up, the characters and bones it finds, settings carried over, problems, the detailed traces of both engines and, every 2 seconds per character, how far each bone zone moved and how each knee, elbow, ankle and finger swings (a twitching joint shows a large change per second at a small swing) - a lot of text, for finding a problem. **Off by default**: the plugin writes nothing to the log at all, reports included. The same switch is `[General] Debug mode (log)` in `isvrat.kk.isvrateverythingjellyphysic.cfg` and in the classic window's general settings. |

**Performance** (every character, saved in the config)

| Speed | What it does |
|---|---|
| **Quality** | Every part at its own rate (three substeps a frame), every frame - the full look. |
| **Balanced** (default) | About a third of Quality's cost of the mesh flesh: breasts 120 Hz, legs and arms 100 Hz with 3 constraint passes instead of 4 (two substeps), and the flesh is solved every 2nd frame unless the character is in a close-up. |
| **Fast** | About a tenth: one substep, 2 passes, every 3rd frame (every 2nd in a close-up). Softer, choppier flesh - for scenes with several characters. |

"Close-up" = the character's body is bigger than the view's height. Clothes
always move together with the flesh: the work done only every few frames -
garments that barely follow the body, the garments' shading, the body's
tangents - is counted in the character's own solved frames, so on Balanced
and Fast no garment falls behind.

Under it, **Now** shows the frame rate, what the selected character's mesh
flesh costs this frame (main thread + worker threads) and what the bone zones
of all characters cost together - switch the speed and watch it change.

**Scene**

- **Apply this character to everyone**: every character in the scene gets
  this one's zone settings and physics modes, every slider of the mesh parts,
  strengths, zone switches and power switch. Each character keeps its own
  breast shape (lift, outward, depth).

**Window**

- **Size** 80 / 100 / 120 / 140 %: the size of this window.
- **Strength up to** 200–500 %: how far every strength slider goes. Above
  200 % the engines' own ceilings still hold the motion back, so the very top
  may look the same.

**Repair** (bone engine, this character)

- **Find bones**: finds the skeleton again, after an uncensor or a body
  swap.
- **Fix pose**: the game rebuilds every deform bone from its own data — the
  cure for a character that stays deformed.
- **Pause 10 s**: the bone physics stops for 10 seconds, for posing.

---

## What is saved

- **In each character** (scene or card): the power switch; the mesh parts
  and their settings, breast contact; the bone zones, their settings and
  strengths; which engine drives each part; the physics mode of breasts,
  butt and thighs.
- **In the scene**: the Extras (with Clothes reach and the **Contact - how
  bodies press** sliders) and the bone engine's advanced settings
  (Max offset, gravity, axis limits, colliders). A scene's values hold only
  while that scene is open: your own come back when the scene is cleared,
  when a scene without them loads, and when the game closes. The config
  keeps yours all the time, also when another setting is saved while the
  scene is open. Importing a scene leaves them as they are, and a scene never
  switches the bone engine off.
- **In the config**: the performance speed, the window's size and
  *Strength up to*, the log switch and the Clothes page's **Through the
  body** (every character, every scene).
- **Nothing** for a character the plugin was never switched on for: its card
  and scene data stay as the game wrote them.

Settings that are not in the window live in `BepInEx\config\`:
`isvrat.kk.isvrateverythingjellyphysic.cfg` (window, mesh engine) and
`isvrat.kk.bellythighphysics.cfg` (bone engine). The main game's simple
window saves its bone presets in `UserData\IsvratEverythingJellyPhysic\Jelly`.
A preset holds every zone's settings, strengths and physics modes; loading one
leaves the character's power switch as it is. **X** deletes a preset after
a second click (**Sure?**).

## Config entries worth knowing

| File · section · entry | Default | What it is |
|---|---|---|
| `…isvrateverythingjellyphysic.cfg` · UI · OpenShortcut | none | A second shortcut for the window (besides Ctrl+J). |
| `…isvrateverythingjellyphysic.cfg` · UI · UiScale / StrengthMax | 1 / 2 | The **Size** and **Strength up to** of the settings page. |
| `…isvrateverythingjellyphysic.cfg` · Physics · Performance | Balanced | **⚙ → Performance → Speed**: Quality / Balanced / Fast. |
| `…isvrateverythingjellyphysic.cfg` · Physics · MeshContact | false | **⚙ → Contact** for the mesh parts. |
| `…isvrateverythingjellyphysic.cfg` · Physics · WorkerThreads | cores − 2 (max 14) | Threads for the heavy work; 0 = no parallel work. |
| `…isvrateverythingjellyphysic.cfg` · Clothes · OffsetMm / GapKept / RoomMm / RoomShare / HeldUpToCm / InsideUpToCm | 0 / 0.9 / 2 / 0.05 / 3 / 1 | The Clothes page's **Through the body**: Offset, Gap kept, Room on a swing, Room per swing, Held up to, Inside up to. |
| `…isvrateverythingjellyphysic.cfg` · Physics · ClothesReachM | 0.07 | **⚙ → Extras → Clothes reach** in metres (0.02–0.25). A scene with its own value uses it while it is open. |
| `…isvrateverythingjellyphysic.cfg` · Contact · ThicknessMm / PassesThroughAtCm / GiveWay | 0 / 7 / 1 | **⚙ → Contact - how bodies press**: Thickness, Passes through at, Give way. Mesh and bone zones. A scene with its own values uses them while it is open. |
| `…bellythighphysics.cfg` · Contact · Bone zones: contact | false | **⚙ → Contact** for the bone zones. |
| `…bellythighphysics.cfg` · General · GUI hotkey | Ctrl+J | Opens the window (Studio) or the simple window (main game). |
| `…bellythighphysics.cfg` · Advanced · Axis limit X / Y / Z | 1 / 1 / 1 | Multiply every bone zone's motion. Keep them at 1: at 10 every bone zone sits on its ceiling every frame, its offset only flips between two extremes and the zone looks dead. |
| `…bellythighphysics.cfg` · Advanced · Max offset | 0.05 | The hard ceiling of any bone displacement. |

In the file the mesh engine's sections are written with a prefix:
`[SoftBody - Physics]`, `[SoftBody - Clothes]`, `[SoftBody - Contact]`.

Change a `.cfg` only while the game is closed: BepInEx keeps the values in
memory and writes them back over an edit made while it runs.

The window is in English.

---

## Tips and limits

- **Too much**: lower the strength of that zone, or its sliders.
- **Clothes over moving flesh**: garments are bound to the skin's own
  triangles - breast garments, skirts, everything on the butt and legs
  (tights, socks, shorts, panties, trousers) and, with **Upper arms** /
  **Forearms** on the mesh, sleeves. All layers follow the same skin, so
  they stay in order by themselves (tights stay under shorts). On top of
  that:
  - every garment point within 3 cm of the skin keeps at least 90 % of the
    gap it has in the game's own pose, plus a little room as the skin moves
    outward (5 % of that motion, up to 2 mm), plus the **Offset** while the
    flesh moves. A point that already sits in the skin in the game's own
    pose (up to 1 cm) goes no deeper. These are the standards of the Clothes
    page's **Through the body** sliders. It is the last step of the clothes'
    follow, so it holds at any strength;
  - under these garments the skin is also drawn back under the cloth, as far
    as the physics moved it;
  - a garment that barely follows the body is updated every frame while it
    moves more than 3 mm, otherwise every few frames; a garment whose shape
    did not change is not sent to the graphics card again.

  Not covered: points farther than *Held up to* from the skin (a skirt's
  hem, a loose coat - they hang free) and garment points right at the edge
  of a simulated part. The Pussy zone rests under a bottom (shorts, skirt,
  trousers) and its uncensor bones under panties or pantyhose.
- **Reporting low FPS**: switch on **⚙ → Log → Debug mode (log)**; then 8 s
  after a character is built the log (`BepInEx\LogOutput.log`) has a
  "clothes floor" line, and 20 s after the
  build a "frame cost 10-20 s after the build" line with what every part of
  a frame cost (mesh main thread, uploads, waiting for the worker, worker
  job, plugin window, bones, garbage collections, whole frame). Send that
  line with the report.
- **Thighs, calves, arms**: their flesh moves evenly along the limb and all
  round it, a little more in the middle of the length.
- **Butt**: the cheeks move fully; the butt is held only right at the cleft,
  and its reach is a share of its size.
- **Motion doesn't grow above some strength**: every zone has a ceiling, and
  the flesh brakes smoothly before it. On very fast motion (running,
  jumping) the belly, pelvis, back, neck, eyes and most of the face already
  sit near their ceilings.
- **Breasts at rest**: once the body has been still for about a second, a
  leftover swing of the mesh breasts is damped out, so it can't go on
  forever. When they have settled on a still body with nothing near them,
  they rest: they keep their settled shape and skip the simulation, and the
  body mesh is not uploaded again while nothing on it changes. They wake in
  the same frame the body moves or tilts, a slider or mode changes or a
  hand or another body comes close. A breast folded into itself never rests.
- **Thighs at rest**: once the body has been still for 0.6 s, the mesh
  thigh's flesh is braked more and more over the next 0.6 s, so its last
  small swings die out and it comes to a full stop instead of trembling on.
  The first swings after a stop stay as they are, the butt keeps its own
  swing, and the brake lets go the moment the body moves again.
- **A breast stuck in one shape**: a breast whose volume folded into itself
  and stayed so for half a second with nothing touching it is started again
  from its shape (at most once a second), and the log says "a breast stayed
  folded into itself for half a second - started again from its shape".
- **Several characters**: what each character costs, and what is done about
  it:
  - characters share one thread budget (the logical cores minus two for
    the game), and every thread of the plugin runs below the game's own
    priority, so under load the game's main and render threads go first;
  - a character small on screen runs its mesh flesh at half rate (see
    **⚙ → Performance**); one off screen is not simulated at all;
  - the breasts' fine contact needs a refined copy of the body mesh. While
    nothing has touched the breasts for 90 frames, that copy draws the
    original triangles and is not recomputed. The first frame a dent shows,
    the refined triangles come back.
- **Headmods**: the plugin never changes a head's meshes. A face zone moves
  only bones the head's face mesh (for the brows also the brow mesh) really
  hangs on: its standard bones where the head has them, otherwise bones with
  the zone's word in their name (cheek, chin, lip, mouth, nose, mayu/brow,
  ear). Many headmods hang their face mesh on its two root bones only - the
  face bones are there, but no skin hangs on them - so on those heads the
  face zones have nothing to move and stay still. The pupils (Eyes zone)
  work on every head: they move the eye texture, not a mesh. The log says
  per character: "face zones fitted to this head by bone names".
- **Uncensors**: bodies that use the game's own body skeleton work like it.
  Bones with standard names that an uncensor adds are sorted by name, and
  crotch bones named cf_J_Vagina_L.001 ... .005 join the Pussy zone. The
  Ningyo doll body has no lower legs and forearms - those parts simply stay
  without physics.
- **Hair** that has the game's own hair physics (dynamic bones) is left to
  the game. The Hair zone moves only hair pieces without it. The same goes
  for **Clothes**: only pieces with their own extra bones and no dynamic
  bones.
- **Breasts on the mesh at 0 %** keep about 1 mm of motion. Bone zones at
  0 % stand perfectly still.
- **Forearms on the mesh** hardly move at the wrist; the arm above sways.
- **The bone zones (face, belly, joints...) look dead or stuck at their
  limit**: check `Axis limit X/Y/Z` and `Max offset` (see *Config
  entries*) - they must be 1 and 0.05.
- **A pose that looks broken** after another tool changed the skeleton:
  **⚙ → Repair → Fix pose**, or switch the character off and on.
- **The mesh engine writes only its own copy** of a body or garment mesh,
  never a mesh that other characters may draw too. If another tool keeps
  putting the shared mesh back, or swaps in a mesh other characters use,
  that part's mesh physics pauses for 30 seconds and then tries again.

## Troubleshooting

| Problem | What to do |
|---|---|
| **Ctrl+J does nothing** | Select a character in the Workspace first. Check that the DLL is in `BepInEx\plugins` and that no other plugin uses Ctrl+J (a second shortcut: `[UI] OpenShortcut`). |
| **Nothing moves** | The character must be on (the pill says **ON**) and the scene must have motion. The zone must be on (pink picture) with its strength above 0; an amber picture means it is paused - the character or the zone's engine is off. |
| **Breasts or butt move twice or jerk** | Another copy of this plugin or another breast physics mod drives the same bones. Remove the other copy (see [Installation](#installation); a notice at start names a copy of this plugin left in) or set the part to **Game**. |
| **Skin shows through clothes** | The Clothes page → **Through the body**: raise **Offset** (2–3 mm is usually enough); tight clothes sinking in → **Inside up to**; a loose top or skirt → **Held up to** and **⚙ → Extras → Clothes reach**. Skirts need **Skirts follow** on; sleeves follow only when the arm parts run on the mesh. Still through at a very high strength: lower that zone's strength or its **Reach**. |
| **A hand or another body sinks into the flesh with Contact on** | **⚙ → Contact - how bodies press**: raise **Thickness** (the game's colliders are thinner than the body you see; 5–10 mm is a good start). Bodies pressed hard together pass through: raise **Passes through at**. Clipping only on quick touches: raise **Give way**. |
| **Thighs swing too far on a hard shake** | Lower the **Thighs** strength or their **Reach**; **Realistic** is firmer and settles in a few swings. |
| **A zone keeps wobbling too long** | Its **Wobble** slider: lower = calms sooner. |
| **A character stays deformed or a pose looks broken** (after an uncensor, a body swap or another tool changed the skeleton) | **⚙ → Repair → Find bones**, then **Fix pose**. Switching the character off and on also helps. **Pause 10 s** stops the bone physics while you pose. |
| **Face zones don't move on some heads** | Many headmods hang the face mesh on two root bones only, so the face zones have nothing to move there (see *Headmods* above). The pupils work on every head. |
| **Bone zones look dead or stuck at their limit** | In `isvrat.kk.bellythighphysics.cfg`, `[Advanced] Axis limit X / Y / Z` must be 1 and `Max offset` 0.05 (with the game closed). |
| **Low FPS** | **⚙ → Performance → Speed**: Balanced or Fast. To report it, switch on **⚙ → Log → Debug mode (log)** and send the line "frame cost 10-20 s after the build" from `BepInEx\LogOutput.log` (20 s after a character is switched on). |
| **Anything else to report** | Switch on **⚙ → Log → Debug mode (log)**, reproduce it and send `BepInEx\LogOutput.log`. With the switch off the plugin writes nothing to the log. |

---

## For developers

- **Source and build:** the source code is on
  [GitHub](https://github.com/dinpatreon-jpg/IsvratEverythingJellyPhysic).
  Its `BUILD.md` says how to build the DLL (`dotnet build -c Release
  -p:KoikatsuDir=<game folder>`; .NET 3.5, Unity 5.6 references - for
  Koikatsu Sunshine add `-p:Game=KKS`; .NET 4.6, Unity 2019 references), how
  to audit it (`tools/audit/`, a small .NET program) and where everything is
  in the code. The output is `IsvratEverythingJellyPhysic.dll`, the only file
  of the plugin; both games build from the same source.
  It is pure C#: no native code, no unsafe code, no unmanaged memory,
  nothing embedded, nothing that loads a library, no network access; the
  audit refuses a DLL that has any of that (`AUDIT.txt` is the release
  DLL's report; in the source, `AUDIT_KKS.txt` is the Koikatsu Sunshine
  DLL's).
- **Saved data IDs:** `hs2.hs2studio.softbody` (mesh) and
  `isvrat.kk.bellythighphysics` (bones). Cards and scenes with
  EverythingJelly's bone data load with their settings.
- **Self-test.** Only with **Debug mode (log)** on: set
  `[SoftBody - Diagnostics] SelfTestCmd` from a tool that sets plugin config
  (the entry is not shown in the settings window and empties itself after
  each command; with the log off a command does nothing). Commands are
  separated by `;`:
  - `state`;
  - `report N` (mesh and bone motion, faceting, swing rate, pupil, the
    thigh's motion by height band);
  - after a report: `dumptrace bust|butt|thigh` (one bone's offset frame by
    frame) and `dumpmesh Lower_L NAME` (every thigh vertex's motion, as CSV);
  - `level L`, `gain Z V`, `zone Z on|off`, `master on|off`;
  - `window list|settings|close`;
  - `capture NAME` (the screen, as a PNG).

  `dumpmesh` and `capture` write only into
  `UserData\IsvratEverythingJellyPhysic\SelfTest` (of a path, the file name
  alone is taken). The results go to `BepInEx\LogOutput.log` as
  `[IsvratJelly][selftest]` lines.

## Credits

Made by Isvrat ([isvrat.com](https://isvrat.com)). The mesh physics of the
breasts, butt and thighs and the base of the window come from MeinaForge -
the source keeps its folder and namespace names (`MeinaForge`,
`HS2Studio.SoftBody`).
