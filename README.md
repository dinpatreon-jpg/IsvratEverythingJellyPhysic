# IsvratEverythingJellyPhysic 1.0 — soft flesh for Koikatsu Studio

`KK_IsvratEverythingJellyPhysic_1.0.dll` (one file, managed C# only — no
native code) · BepInEx plugin · GUID `maksim.kk.isvrateverythingjellyphysic`

Makes a moving character's body soft: breasts, butt, thighs, calves and arms
sway as flesh, and 27 smaller zones (belly, pelvis, back, face, neck, joints,
fingers, pupils and more) follow the motion with a little lag and bounce.
Everything is set in **one window**, per character, and saved with the scene.

It has two engines:

| Engine | What it moves |
|---|---|
| **Mesh** | Breasts, butt, thighs, calves, upper arms and forearms. The skin itself is simulated as a soft lattice (breasts: a soft volume) around the bone. It has volume and contact, and clothes and accessories follow the flesh. |
| **Bones** | The 27 zones, and any of the six parts above when you choose bones for it. Their deform bones shift or swing a little after the body moves. Pupils pulse and squash on the eye texture. |

**New here?** [TUTORIAL.md](TUTORIAL.md) walks you through it step by step.
Plugin page: [isvrat.com](https://isvrat.com/plugins/jelly-physic/) · source
code: [GitHub](https://github.com/dinpatreon-jpg/IsvratEverythingJellyPhysic).

**Physics is off for every character by default.** You switch it on in the
window, character by character. The choice is saved with the scene.
A character it is off for is not touched at all (1.0.14): no mesh, bone,
material or physics setting of it is changed, nothing is added to it, and
nothing is written into its card or scene data.

**Breasts and butt keep the game's own physics** (DynamicBone) until you
switch **Breasts** / **Butt** to this plugin (**⚙ → Breasts and butt**, or
their zone tiles). Then this plugin moves them and the game's physics for
that part is paused; switch it back and the game's physics works in full.
Never both at once.

---

## Requirements

| What | Where it lives | Why it is needed |
|---|---|---|
| Koikatsu with Studio (`CharaStudio.exe`) | game folder | the window and the mesh engine work in Studio |
| BepInEx 5 | `BepInEx\core\` | plugin loader (any normal HF Patch / BetterRepack install has it) |
| KKAPI (Modding API) | `BepInEx\plugins\KKAPI.dll` | characters, Studio toolbar, saving |
| ExtensibleSaveFormat (part of BepisPlugins) | `BepInEx\plugins\KK_BepisPlugins\` | stores the settings in scenes and cards |

In the main game (outside Studio) only the bone zones run, in a simple
window opened with **Ctrl+J**.

## Installation

1. Close the game.
2. Copy `BepInEx\plugins\KK_IsvratEverythingJellyPhysic_1.0.dll` from the
   archive into the same folder of your game. That is the whole plugin: one
   managed .NET assembly, no native DLL.
3. Start Studio.

**Earlier test builds.** Remove any of these from `BepInEx\plugins` before you
start: the folders `IsvratEverythingJellyPhysic` and
`KK_IsvratEverythingJellyPhysic`, and the files `KK_MeinaJelly.dll`,
`KK_MeinaForge.dll`, `KK_EverythingJelly.dll` and any loose `MFNative.dll`
left from them. They are earlier builds of the same plugin, and two engines
on one skeleton fight each other. If one is left in, the plugin switches the
clashing part off and says so in `BepInEx\LogOutput.log`. Scenes saved with
the earlier builds load as before.

To uninstall, delete `KK_IsvratEverythingJellyPhysic_1.0.dll`. Scenes keep
their saved data. Without the plugin, the characters simply don't jiggle.

---

## Quick start

1. Load a scene where a character moves (an animation, a pose sequence, a
   timeline).
2. Select the character in the Studio **Workspace**.
3. Open the window: **Ctrl+J** (1.0.13: there is no toolbar button any more; a second shortcut can be set in the config, *OpenShortcut*).
4. Switch the character on: the **OFF** pill at the top right, or **Turn on**
   on the "Physics is off for this character" bar.
5. Every zone starts at the **standard**, which is strong on purpose: it is
   easier to turn down what moves too much than to hunt for motion that
   isn't there.
6. Turn down **Strength** (everything) and the bar of single zones where
   it moves more than you like. Clothes keep their gap over the skin at any
   strength (1.0.15), so this is a matter of taste.
7. For the same look on everyone: **⚙ → Apply this character to everyone**.
8. Save the scene. Everything is stored in it.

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
| **Mesh \| Bones** | Only on thighs, calves, upper arms and forearms: the engine of that part. **Mesh** simulates the flesh itself (lattice, contact, clothes follow); **Bones** swings the part's deform bones on springs. Only one drives the part at a time, and each keeps its own settings. A part switched off (style **Game**) comes back on the engine it ran on. **Breasts and butt have one mode** (1.0.16): the plugin's physics moves the whole part on its root and its flesh, with no engine choice - the bone engine alone moved them as one rigid piece, and both engines on one part would move it twice. A breast or butt saved on Bones takes this mode, with its style, when the scene or card loads. Only if the mesh engine is not running at all do they fall back to Bones. |
| **Strength** | The same as the tile's bar: how much this zone moves, 0–200 %. |
| **Physics style** | Only on **Breasts**, **Butt** and **Thighs** (1.0.11; reworked in 1.0.15; the breast styles made anew in 1.0.16). Every style is the standard with its own character of flesh and its own amount of motion, the same in both engines. **Soft** - soft, heavy flesh: the breast swings widest and slowest (its motion about 0.66x as fast, about 1.4x the standard's amount), follows the body late, rings out about 1.5x as long and changes its shape as it moves - it squeezes and spreads, sways to the sides; butt and thighs (about 1.4x) wobble in themselves. **Standard** - the default (every saved scene from before the styles starts here). For the breast (1.0.16, breast styles revision 4) it is what Realistic was before: the heavy swing of Soft, a little less of it (about 1.2x the old standard's amount), in firmer flesh - it moves as one piece on a firmer root, follows the body a little closer, brakes big swings and keeps its rounded shape (half of the flattening against the chest is taken out). **Realistic** - for the breast (revision 4) the strongest of the three, about 1.6x the old standard's amount: heavy flesh (the most mass) on a firm root that answers a move at once and swings furthest - big swings are not braked; it does not keep its shape - it squeezes on the way up and stretches on the way down, a wave runs through its inside, it turns hard at the ends - and then it settles in one or two swings, where Soft rings out long. Butt and thighs in Realistic are firm and settle fast (about 0.75x, in a few swings), the butt is pressed in only a little. **Game** - this part switched off: the game's own physics for breasts and butt is back (thighs: no motion). A style is taken the moment the mouse button goes down on it (1.0.15: before, a click whose release landed a little off was lost). The style sets both engines of the part and acts at once, on a resting breast too (1.0.16: a style clicked on a breast at rest changed its shape settings only once the body moved); every slider below starts from it, and the button under the sliders returns to it. |
| **How it moves** | The sliders of this engine (next section). The note on the right of the title is the zone's swing rate and the time it takes to calm down (bones), or "mesh flesh". |
| **Back to Standard / Soft / Realistic** | Puts every slider back to the zone's standard - on a styled part, to its style - and the strength stays. Greyed out ("... - nothing changed") while nothing differs. Butt and thighs saved as Soft or Realistic before 1.0.15 keep the values they were saved with until you press this button or pick the style again; breasts saved with older breast styles (before 1.0.16, and the earlier 1.0.16 builds) take the current style when the scene or card loads - Standard and Realistic always, Soft only from before the third revision (it has not changed since). |

A slider whose value differs from the standard turns **pink** (its picture
and its value); the small tick on the track is the standard value
(double-click the slider to go back to it).

**The standard** (1.0.7): there are no Little / Some / Many presets any more.
Every zone starts at the old **Many** - the strongest setting - and you turn
down what is too much. Exceptions: the face zones and the pupils keep their
old standard (Some), so the face moves as before; the mesh breasts' standard
is their old Some +25 % (their old Many was about three times Some). Zones
saved at Little or Some move to the standard when a scene loads; zones tuned
by hand stay as they were.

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

Where a slider below lists three level values (a / b / c, the old Little /
Some / Many), the standard is the last one; for the face and the pupils it
is the middle one.

**Speed** (slower ↔ faster, −1 … +1, middle 0)
: How fast the flesh swings back and forth. On bones the value shown is the
  real result in swings per second (it includes the zone's softness and
  weight from the level); one step from the middle to an end changes it by
  ×1.41. On mesh the value is the swing rate against the middle of the
  slider: ×0.71–×1.41 on the lattice parts, ×0.25–×4 on the breasts. The
  levels keep 0, except thighs, calves and breasts (−0.3, heavier) and
  pelvis, back, neck and crotch (+0.3, lighter).

**Wobble** (calms fast ↔ wobbles long, 0 … 1)
: How long the flesh keeps wobbling after the body stops. It does not change
  how fast it swings. On bones the value is the time a swing needs to fade
  to 1 % ("calm in 1.3 s"); every 0.2 to the right makes it about twice as
  long. On mesh it is shown as a percentage of the slider. Levels on bones:
  0.55 / 0.68 / 0.74 for flesh, 0.45 / 0.55 / 0.60 for joints; the pelvis
  and back stay at most 0.36 and the neck, belly and crotch at most 0.42,
  because they kept moving long after a stop.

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
  ankles are hinges and have no sideways slider. Levels on bones: up–down
  and sideways 55 / 60 / 63, front–back 46 / 50 / 52 (front–back is the
  direction the body moves in most, so it is held a little firmer); thighs
  have front–back 6 lower and sideways 6 higher; joints sit at 50 (sideways
  40).

**One piece** (parts move apart ↔ moves as one, 0 … 100 %)
: How much the bones of the zone move together. High: the zone moves as one
  body, all its parts in step, each by its own share (a long breast bends as
  one piece). Low: each part swings on its own spring and the outer parts
  lag behind the inner ones. On the mesh breast it is how strongly the inside
  of the breast follows its surface. Levels on bones: 8 / 4 / 2 %, except the
  breast at 85 % (on 92–98 % it bent like spaghetti). Limbs, back and pelvis
  always move as one piece and have no slider.

**Settles with gravity** (none ↔ a lot, 0 … 3)
: How far the flesh shifts towards the ground when the body leans, lies down
  or hangs upside down. A character standing upright keeps the game's exact
  pose. At 1, lying on the side shifts the flesh by about a third of the
  zone's reach. Levels: 0.65 / 0.85 / 0.95 for body flesh, half of that on
  the face, 0.6× on hair and clothes, 0 on joints (a joint that sags looks
  broken).

**Landing kick** (none ↔ strong, 0 … 3)
: Animations carry no landing shock. This finds the moments when a fall
  stops suddenly (landings, stomps, jumps) and gives the flesh a downward
  kick of that size. 0 = off. Levels on bones: 0.35 / 0.6 / 0.8 for body
  flesh.

**Pulse** (none ↔ strong, ×0 … ×3; Pupil zone)
: How much the pupils grow and shrink as the eyes move. The pupil's
  *movement* is the **Eyes** zone; with Eyes off, the pupils stay still too.

**Squash** (none ↔ strong, ×0 … ×2; Pupil zone)
: How much up and down eye motion squashes the pupils (and stretches them
  back).

Extra sliders of the mesh breasts (1.0.11):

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

Extra sliders of the mesh butt and thighs (1.0.11):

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
flesh and not as a moving part: the face at 25 %, the belly at 23 %, the
neck at 40 %, breasts on bones at 24 % with their side to side motion at
another 40 % of that, back and pelvis at 33 % (1.0.7). The mesh butt keeps
60 % of its inward motion - the skin pressed into the body by its own swing,
by contact pushes and by contact imprints (1.0.9); its outward motion is
unchanged. Breasts on the mesh
move at 25 % of their simulated motion (hands pressing them are not
affected). Thighs get 20 % more: bones
at 120 %, the mesh thigh's share of the lattice motion (and its ceiling)
x1.2, the butt part unchanged. **Strength** works on top of it.

The legs and arms on the mesh are held by their joints: the motion grows
smoothly from the knee, ankle, elbow, wrist and shoulder and is full only in
the middle of the limb, and no skin point moves more than about a third of
the limb's radius there. Strong shaking bends a limb in a soft curve; it no
longer folds into corners at the knee or ankle.

### ⚙ Settings

**Breasts and butt - plugin or game** (this character)

The game has its own jiggle for breasts and butt (DynamicBone). Two engines
on the same flesh fight each other, so only one moves a part:

| Switch | On | Off |
|---|---|---|
| **Breasts** | This plugin moves the breasts (mesh or bones, as chosen on the zone); the game's breast physics is paused for this character. | The plugin leaves the breasts alone; the game's physics works as without the plugin. |
| **Butt** | The same for the butt. | The same for the butt. |

Keep a part off for the game's own look, or when another mod drives those
bones. The switch is the same as the on/off of the zone's tile.

**Extras**, each on its own switch (they apply to every character; saved with
the scene and taken over from it when it loads):

| Switch | What it does |
|---|---|
| **Contact** | The master switch: bodies press into each other's flesh (other characters, and with **Own hands press** also this character's own hands). Mesh and bone zones. **Off by default** (1.0.16). Off: nothing presses anything - the two switches below do nothing even if ticked, and a dent still showing lets go at once. |
| **Own hands press** | This character's own hands and arms dent its own legs, butt and belly (a hand resting on the thigh); its own hands and thighs also dent its own breasts. Its own arms never press its own breasts (their contact shapes are thicker than the drawn arm, so they would squeeze a breast they do not touch). Needs **Contact**. |
| **Breast contact** | This character's mesh breasts get the fine contact: fingers sink in and the flesh is squeezed out around them. Needs **Contact**. Off: the breasts take no contact at all, and a dent still showing lets go at once. |
| **Skirts follow** | Skirts and other hanging garments move with the butt and thighs, so the flesh does not pass through them. Characters rebuild after a change (a second). |
| **Accessories follow** | Bracelets, armbands, garters and anklets ride the flesh of the arm or leg they sit on. |
| **Swing under IK** | Hips, knees, ankles, shoulders and elbows keep swinging while Studio IK poses the limb. Off: IK limbs stay exactly as posed. |
| **Clothes reach** (3 / 5 / 7 / 10 cm) | How far from the soft flesh a garment still moves with it. Larger = fewer clip-throughs (a skirt hanging off the butt), a little more work when a character is built. |

**Performance** (1.0.10; every character, saved in the config)

| Speed | What it does |
|---|---|
| **Quality** | Every part at its own rate (three substeps a frame), every frame - the full look. |
| **Balanced** (default) | About a third of Quality's cost of the mesh flesh: breasts 120 Hz, legs and arms 100 Hz with 3 constraint passes instead of 4 (two substeps), and the flesh is solved every 2nd frame unless the character is in a close-up. |
| **Fast** | About a tenth: one substep, 2 passes, every 3rd frame (every 2nd in a close-up). Softer, choppier flesh - for scenes with several characters. |

"Close-up" = the character's body is bigger than the view's height. Clothes
always move together with the flesh. The work done only every few frames -
garments that barely follow the body, the garments' shading, the body's
tangents - is counted in the character's own solved frames (1.0.16), so on
Balanced and Fast no garment falls behind (before, a big jacket could stop
following the breasts on Fast and the skin came through it).

Under it, **Now** shows the frame rate, what the selected character's mesh
flesh costs this frame (main thread + worker threads) and what the bone zones
of all characters cost together - switch the speed and watch it change.

**Scene**

- **Apply this character to everyone**: every character in the scene gets
  this one's zone settings, strengths, zone switches and power switch -
  1.0.16: the physics styles and every slider of the mesh parts too (each
  keeps its own breast shape: lift, outward, depth). Before, only a level
  was copied, and a breast at the new Standard copied nothing.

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
  strengths; which engine drives each part; the physics style of breasts,
  butt and thighs.
- **In the scene**: the Extras.
- **Nothing** for a character the plugin was never switched on for
  (1.0.14): its card and scene data stay as the game wrote them.

Settings that are not in the window live in `BepInEx\config\`:
`maksim.kk.isvrateverythingjellyphysic.cfg` (window, mesh engine) and
`maksim.kk.bellythighphysics.cfg` (bone engine). The main game's simple
window saves its bone presets in `UserData\IsvratEverythingJellyPhysic\Jelly`.

## Config entries worth knowing

| File · section · entry | Default | What it is |
|---|---|---|
| `…isvrateverythingjellyphysic.cfg` · UI · OpenShortcut | none | A second shortcut for the window (besides Ctrl+J). |
| `…isvrateverythingjellyphysic.cfg` · UI · UiScale / StrengthMax | 1 / 2 | The **Size** and **Strength up to** of the settings page. |
| `…isvrateverythingjellyphysic.cfg` · Physics · Performance | Balanced | **⚙ → Performance → Speed**: Quality / Balanced / Fast. |
| `…isvrateverythingjellyphysic.cfg` · Physics · MeshContact | false | **⚙ → Contact** for the mesh parts (1.0.16: off by default). |
| `…bellythighphysics.cfg` · Contact · Bone zones: contact | false | **⚙ → Contact** for the bone zones (1.0.16: off by default). |
| `…bellythighphysics.cfg` · General · GUI hotkey | Ctrl+J | Opens the window (Studio) or the simple window (main game). |
| `…bellythighphysics.cfg` · Advanced · Axis limit X / Y / Z | 1 / 1 / 1 | Multiply every bone zone's motion. Keep them at 1: at 10 every bone zone sits on its ceiling every frame, its offset only flips between two extremes and the zone looks dead. 1.0.3 puts them back to 1 once, when it first loads (the log says so). |
| `…bellythighphysics.cfg` · Advanced · Max offset | 0.05 | The hard ceiling of any bone displacement (also put back once by 1.0.3). |

Change a `.cfg` only while the game is closed: BepInEx keeps the values in
memory and writes them back over an edit made while it runs.

The window no longer has a language setting: it is in English (a
`[UI] Language` entry left in an older config does nothing).

---

## Tips and limits

- **Too much**: lower the strength of that zone, or its sliders.
- **Clothes over moving flesh** (1.0.15, 1.0.16): garments are bound to the
  skin's own triangles - breast garments, skirts, everything on the butt and
  legs (tights, socks, shorts, panties, trousers) and, with **Upper arms** /
  **Forearms** on the mesh, sleeves. All layers follow the same skin, so they
  stay in order by themselves (tights stay under shorts). On top of that:
  - every garment point within 3 cm of the skin keeps at least 90 % of the
    gap it has in the game's own pose, plus a little room as the skin moves
    outward (5 % of that motion, up to 2 mm). A point that already sits in
    the skin in the game's own pose (up to 1 cm) goes no deeper. It is the
    last step of the clothes' follow, so it holds at any strength;
  - under these garments the skin is also drawn back under the cloth, as far
    as the physics moved it;
  - a garment that barely follows the body is updated every frame while it
    moves more than 3 mm, otherwise every few frames; a garment whose shape
    did not change is not sent to the graphics card again.

  Not covered: points farther than 3 cm from the skin (a skirt's hem, a
  loose coat - they hang free) and garment points right at the edge of a
  simulated part. Fixed in 1.0.16: tights no longer come through shorts
  (shorts were bound by their bones, not by the skin), and the upper arm no
  longer comes through a sleeve (a sleeve followed no arm part before - the
  arm parts looked for the butt's garment bones).
- **Reporting low FPS**: 8 s after a character is built the log
  (`BepInEx\LogOutput.log`) has a "clothes floor" line, and 20 s after the
  build a "frame cost 10-20 s after the build" line with what every part of
  a frame cost (mesh main thread, uploads, waiting for the worker, worker
  job, plugin window, bones, garbage collections, whole frame). Send that
  line with the report.
- **Thighs, calves, arms** (1.0.15): their flesh moves evenly along the
  limb and all round it, a little more in the middle of the length. The old
  map gave one spot on one side of the thigh 1.6x the motion of the rest:
  on an up-down move the thigh swelled there into a small ball. Parts saved
  with the old map as it came get the even one when the scene loads; a map
  changed by hand is kept.
- **Motion doesn't grow above some strength**: every zone has a ceiling, and
  the flesh brakes smoothly before it. On very fast motion (running,
  jumping) the belly, pelvis, back, neck, eyes and most of the face already
  sit near their ceilings.
- **Breasts at rest** (1.0.7): once the body has been still for about a
  second, a leftover swing of the mesh breasts is damped out, so it can't
  go on forever. When they have settled on a still body with nothing near
  them, they rest: they keep their settled shape and skip the simulation,
  and the body mesh is not uploaded again while nothing on it changes.
  They wake in the same frame the body moves or tilts, a slider or style
  changes or a hand or another body comes close. A breast folded into
  itself never rests.
- **A breast stuck in one shape** (1.0.16): a breast whose volume folded
  into itself and stayed so for half a second with nothing touching it is
  started again from its shape (at most once a second), and the log says
  "a breast stayed folded into itself for half a second - started again
  from its shape". Such a fold also made the solver work harder every
  frame. Before, only switching the plugin off freed it.
- **Several characters** (1.0.9): what each character costs, and what is
  done about it:
  - characters share one thread budget (the logical cores minus two for
    the game), so three or four characters no longer start 30+ threads that
    slow each other down; since 1.0.10 every thread of the plugin also runs
    below the game's own priority, so under load the game's main and render
    threads go first;
  - a character small on screen runs its mesh flesh at half rate (see
    **⚙ → Performance**); one off screen is not simulated at all;
  - the breasts' fine contact needs a refined copy of the body mesh. While
    nothing has touched the breasts for 90 frames, that copy draws the
    original triangles and is not recomputed (this cost 3-6 ms of the main
    thread per character every frame, touched or not). The first frame a
    dent shows, the refined triangles come back.
- **Breast solver rate** (1.0.8): the mesh breasts are solved at 120 Hz,
  two substeps a frame instead of three - about a third less of their cost
  in moving scenes, for slightly softer motion. A hand pressing them still
  raises the rate while it acts.
- **Shorts, tights** (1.0.12): the flesh no longer pokes through them. The
  1.0.11 butt fix freed the skin near the midline wherever it counted as
  butt - by height alone, so the front crotch and the inner thigh tops too;
  now only the back (the cheeks). The Pussy zone rests under a bottom
  (shorts, skirt, trousers: they are not always skinned to the crotch bone)
  and its uncensor bones under panties or pantyhose. Since 1.0.13 pantyhose
  and socks follow the legs by proximity - bound to the skin's triangles,
  with the skin kept under them, as skirts are - so the calves no longer
  push through them either.
- **Butt** (1.0.11): the cheeks move fully and no longer flip between two
  places. The leg corner fix of 1.0.2-1.0.3 limited every skin point by its
  distance from the still skin, and the crotch midline counted as still -
  the cheeks next to the cleft got about 1 cm, hit it at every swing and
  flipped between its two ends, while the outer hip moved more than the
  cheeks. The butt is now held only right at the cleft, and its ceiling is a
  share of its size.
- **Headmods** (1.0.14): the plugin never changes a head's meshes. A face
  zone moves only bones the head's face mesh (for the brows also the brow
  mesh) really hangs on: its standard bones where the head has them,
  otherwise bones with the zone's word in their name (cheek, chin, lip,
  mouth, nose, mayu/brow, ear). Many headmods hang their face mesh on its two
  root bones only - the face bones are there, but no skin hangs on them - so
  on those heads the face zones have nothing to move and stay still (they no
  longer shift the nose and eye lines for nothing). Checked on the mods
  installed here (743 readable heads): 99 get all seven face zones (cheeks,
  chin, mouth, lips, nose, brows, ears), 55 get six, 187 get one to three
  (mostly the mouth), 402 get none. Of the 89 Evaan heads 4 get all seven,
  65 one to three, 20 none. 33 list entries point at head files their mod
  does not contain. The pupils (Eyes zone) work on every head: they move the
  eye texture, not a mesh. The log says per character: "face zones fitted to
  this head by bone names".
  1.0.11-1.0.13 rebound such faces and their brows to the face bones when a
  character loaded. That rebinding replaced the brow mesh with a copy, and
  with it some characters lost their brows - even characters the plugin was
  off for. It is gone in 1.0.14.
- **Uncensors** (1.0.11): of 72 uncensor bodies 70 use the game's own body
  skeleton and work like it. Cri Kupaa Plus adds bones with standard names
  that the mesh engine already sorts by name. Bodies with crotch bones named
  cf_J_Vagina_L.001 ... .005 get them in the Pussy zone. The Ningyo doll body has no lower
  legs and forearms - those parts simply stay without physics.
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

---

## For developers

- **Source and build:** the source code is on
  [GitHub](https://github.com/dinpatreon-jpg/IsvratEverythingJellyPhysic).
  Its `BUILD.md` says how to build the DLL (`dotnet build -c Release
  -p:KoikatsuDir=<game folder>`; .NET 3.5, Unity 5.6 references), how to
  audit it (`tools/audit_dll.ps1`) and where everything is in the code. The
  output is `IsvratEverythingJellyPhysic.dll`, the only file of the plugin.
  It is pure C#: no native code, no unsafe code, no unmanaged memory,
  nothing embedded, nothing that loads a library, no network access; the
  audit refuses a DLL that has any of that (`AUDIT.txt` is the release
  DLL's report).
- **Saved data IDs** never change: `hs2.hs2studio.softbody` (mesh) and
  `maksim.kk.bellythighphysics` (bones). Every scene saved so far is stored
  under them.
- **Self-test.** Set `[SoftBody - Diagnostics] SelfTestCmd` in the config.
  Commands are separated by `;`:
  - `state`;
  - `report N` (mesh and bone motion, faceting, swing rate, pupil, the
    thigh's motion by height band);
  - after a report: `dumptrace bust|butt|thigh` (one bone's offset frame by
    frame) and `dumpmesh Lower_L PATH` (every thigh vertex's motion, as CSV);
  - `level L`, `gain Z V`, `zone Z on|off`, `master on|off`;
  - `window list|settings|close`;
  - `capture PATH`.

  The results go to `BepInEx\LogOutput.log` as `[IsvratJelly][selftest]`
  lines.

## Credits

Made by Isvrat ([isvrat.com](https://isvrat.com)). The mesh physics of the
breasts, butt and thighs and the base of the window come from MeinaForge
1.3.3 - the source keeps its folder and namespace names (`MeinaForge`,
`HS2Studio.SoftBody`).
