# IsvratEverythingJellyPhysic 2.0.0 — soft flesh for Koikatsu and Koikatsu Sunshine Studio

`KK_IsvratEverythingJellyPhysic_2.0.0.dll` for Koikatsu,
`KKS_IsvratEverythingJellyPhysic_2.0.0.dll` for Koikatsu Sunshine (one file each,
managed C# only — no native code) · BepInEx plugin · GUID
`isvrat.kk.isvrateverythingjellyphysic`

Makes a moving character's body soft: breasts, belly, butt, thighs, calves
and arms sway as flesh, and the smaller zones (back, face, neck, joints,
fingers, pupils and more) follow the motion with a little lag and bounce.
Everything is set in **one window**, per character, and saved with the scene.

**New here?** [TUTORIAL.md](TUTORIAL.md) walks you through it step by step.
Plugin page: [isvrat.com](https://isvrat.com/plugins/jelly-physic/) · source
code: [GitHub](https://github.com/dinpatreon-jpg/IsvratEverythingJellyPhysic).

It has two engines:

| Engine | What it moves |
|---|---|
| **Mesh** | Breasts, belly, butt, thighs, calves, upper arms and forearms. The skin itself is simulated as a soft lattice (breasts: a soft volume) around the bone. It has volume and contact, and clothes and accessories follow the flesh. |
| **Bones** | The smaller zones - back, face, neck, joints, fingers, hair and more - and breasts, belly, butt, thighs, calves and arms only while the mesh engine is not running. Their deform bones shift or swing a little after the body moves. Pupils pulse and squash on the eye texture. |

**Physics is off for every character by default.** You switch it on in the
window, character by character. The choice is saved with the scene. A
character it is off for is not touched at all: no mesh, bone, material or
physics setting of it is changed and nothing is added to it; a character it
was never switched on for gets nothing in the scene either. Character cards
are never written or read: every character placed into a scene starts from
the standard settings.

**Every part and zone is on** once the character is switched on, breasts
and butt too: this plugin moves them and the game's own physics
(DynamicBone) for that part is paused. Switch **Breasts** / **Butt** back
to the game (**⚙ → Breasts and butt**, or their zone tiles) and the game's
physics works in full. Never both at once.

---

## Requirements

| What | Where it lives | Why it is needed |
|---|---|---|
| Koikatsu or Koikatsu Sunshine with Studio (`CharaStudio.exe`) | game folder | the window and the mesh engine work in Studio |
| BepInEx 5 | `BepInEx\core\` | plugin loader (any normal HF Patch / BetterRepack install has it) |
| KKAPI (Modding API) - KKSAPI in Koikatsu Sunshine | `BepInEx\plugins\KKAPI.dll` / `KKSAPI.dll` | characters, Studio, saving |
| ExtensibleSaveFormat (part of BepisPlugins) | `BepInEx\plugins\KK_BepisPlugins\` / `KKS_BepisPlugins\` | stores the settings in scenes |

In the main game (outside Studio) only the bone zones run, in a simple
window opened with **Ctrl+J**.

## Installation

1. Close the game.
2. Take the archive for your game:
   - Koikatsu: `IsvratEverythingJellyPhysic_KK_2.0.0.zip` - copy
     `BepInEx\plugins\KK_IsvratEverythingJellyPhysic_2.0.0.dll` into the same
     folder of your game;
   - Koikatsu Sunshine: `IsvratEverythingJellyPhysic_KKS_2.0.0.zip` - copy
     `BepInEx\plugins\KKS_IsvratEverythingJellyPhysic_2.0.0.dll` into the same
     folder of your game.

   That is the whole plugin: one managed .NET assembly, no native DLL. Each
   file is for its own game only.
3. Start Studio.

**Only one copy.** If any of these are in `BepInEx\plugins`, remove them:
the folders `IsvratEverythingJellyPhysic` and
`KK_IsvratEverythingJellyPhysic`, any `KK_` / `KKS_IsvratEverythingJellyPhysic_*.dll`
other than the one you copied, and the files `KK_MeinaJelly.dll`,
`KK_MeinaForge.dll`, `MeinaForge.dll`, `KK_EverythingJelly.dll` and any loose
`MFNative.dll`. They are other copies of this plugin, and two engines on one
skeleton fight each other. If `KK_MeinaJelly.dll`, `KK_MeinaForge.dll` /
`MeinaForge.dll` or `KK_EverythingJelly.dll` is left in, the plugin switches
the clashing part off and says so in a notice on screen at start (with an
**OK** button), naming the file to remove.

To uninstall, delete the DLL (`KK_...` or `KKS_IsvratEverythingJellyPhysic_2.0.0.dll`). Scenes keep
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
| get less or more motion | Coarse to fine: **Strength** on Home (everything on this character) → a zone's **bar** (that zone, on top of Strength) → an **area switch** (a whole area off, its zones keep their settings) → a zone's **picture** (one zone off). Strength ends at 200 %. |
| give breasts, butt or thighs another feel | Click the zone's name → **Physics mode**: Soft, Standard, Realistic or Game. Your sliders stay. |
| keep the game's own breast or butt physics | **⚙ → Breasts and butt** off for that part, or its mode **Game**. |
| make one zone swing slower, longer or freer one way | Open it → **How it moves**: Speed, Wobble, Up and down / Side to side / Front and back. A slider that differs from the standard is pink; double-click it to go back. |
| keep clothes over the moving flesh | **⚙ → Extras**: Skirts follow, Accessories follow, Clothes reach. Skin still shows through a garment: the **Clothes** zone page → **Through the body**, **Offset** first. |
| let bodies and hands press the flesh | **Home → Other → Contact** (off by default): the tile's picture is the switch, its name opens the page - **Soft contact** for breasts, butt, thighs and belly, and how bodies press. A body still sinks in: that zone's **Soft contact**; for the bone zones **Thickness** first. Behind a moving hand: **Follows a hand**, **Spring back**, **Same frame**. How the breast takes a hand: the Breasts page → **Touch**. |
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
explanation (it waits while you drag a slider); on every slider a
double-click puts it back to its standard value, and Shift+drag moves it in
fine steps. A slider that does nothing right now - its zone is off, the
character's physics is off or its strength is 0 %, Studio Soft Body has the
character, contact or the part's Soft contact is off - is drawn dimmed, and
its explanation ends with the reason. Hovering over the window leaves a
Studio text field you are typing in alone; a click in the window ends that
typing.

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
| **Strength** | 0–200 % | How much everything on this character moves, on top of the zones' own strengths. 100 % = the standard, already full and juicy (the thighs, the butt, the upper arms and the belly carry a stronger base of their own), so 200 % is rarely needed. Every percent adds motion, a little less each, and the shapes stay round and the limbs straight on their bones up to 200 %. The round arrow puts it back to 100 %. |
| **Back to default** | two clicks | Puts this character back to what a newly added one gets: every zone's sliders, physics mode, strength and on/off switch, and its soft contact. Its physics stays on; other characters and the scene-wide settings (the Contact sliders, Clothes, Performance, Window) stay as they are. It works while this character's physics is on; a second click on the same character within 4 s confirms. |
| **Area switch** (Head, Torso, Arms, Legs, Other) | switch | Turns every zone of the area on or off at once (settings are kept). "2 of 5 on" counts the zones that are on. |
| **Zone tile — picture** | click | The zone's on/off switch. Pink = on; grey = off; amber = on but paused, because this character's physics or the zone's engine is off, or Studio Soft Body has this character. |
| **Zone tile — name** | click | Opens the zone. |
| **Zone tile — bar** | 0–200 % | The zone's own strength (double-click: 100 %). **Strength** x the bar stops at 200 %: past that the bar adds nothing, and its value turns grey. On the mesh the **Pelvis** bar sets the belly's strength (one ring of flesh). |
| **Zone tile — mark** | — | The engine that drives the zone: **peach grid** = mesh, **lilac bone** = bones. |
| **Contact tile** (in Other) | click | The picture switches **Contact** for every character (bodies press each other's flesh; off by default); the name opens the Contact page - see [The Contact page](#the-contact-page). |

The pictures follow one rule: the zone's own part is solid, the body around
it is a faint line (a solid thigh over a line of the lower leg, a solid
elbow on a line arm).

### A zone

| Control | What it does |
|---|---|
| **Picture and switch** | The zone on or off; the line under the name says what drives it now (mesh, bones, paused, off). |
| **One mode** | Breasts, belly, butt, thighs, calves, upper arms and forearms have no engine choice: the mesh moves the flesh of the whole part - breasts and butt also swing on their root; the belly is one ring of flesh from the ribs to the pelvis, held at both and moving most at the navel (the **Belly** and **Pelvis** zones both hand over to it); a limb's flesh moves most in its middle and is held at the joints, while the **Hips** and **Shoulders** zones swing the limb itself and the **Knees** and **Elbows** zones move the flesh at the joint. Both engines on one part would move it twice. Only if the mesh engine is not running at all do these parts run on bones. |
| **BreastPhysicsController's settings wait while this is on** | Only on **Breasts** and **Butt**, when BreastPhysicsController is enabled for the character (see *BreastPhysicsController* in [Tips and limits](#tips-and-limits)). |
| **Strength** | The same as the tile's bar: how much this zone moves, 0–200 % (on the mesh the Pelvis page sets the belly's). |
| **Physics mode** | Only on **Breasts**, **Butt** and **Thighs** (see below). |
| **How it moves** | The sliders of this engine (next section). The note on the right of the title is the zone's swing rate and the time it takes to calm down (bones), or "mesh flesh". |
| **Back to Standard** / **Sliders to ... defaults** | Puts every slider back to the zone's standard - on breasts, butt and thighs, to the defaults of the current physics mode - and the strength stays. Greyed out ("... - nothing changed", "Sliders at ... defaults") while nothing differs. |
| **Through the body** | Only on **Clothes**: how garments keep off the moving flesh, for every character (see *The Clothes page* below). |

**Physics modes.** Each mode is its own physics, not a set of slider
values: its own character of flesh (mass, root, rebound, how the flesh turns
at the ends) and its own amount of motion, the same in both engines:

- **Soft** - soft, heavy flesh. The breast swings slowest and wide (about
  1.2x the motion of Standard), follows the body late, rings out long and
  changes its shape as it moves: it squeezes and spreads and sways to the
  sides. Butt and thighs wobble in themselves (about 1.4x the motion of
  Standard).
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
  the motion of Standard, in a few swings); the butt's own swing presses
  it in only a little.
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

| Slider | Bones | Mesh: butt, thighs, calves, arms, belly | Mesh: breasts |
|---|---|---|---|
| Speed | ✓ | ✓ | ✓ |
| Wobble | ✓ | ✓ | ✓ |
| Softness | | ✓ | ✓ |
| Up and down | ✓ | ✓ | ✓ |
| Side to side | ✓ (not Knees) | ✓ | ✓ |
| Front and back | ✓ | ✓ | ✓ |
| One piece | zones with several bones that are not limbs or joints | | ✓ |
| Settles with gravity | not joints | | ✓ |
| Landing kick | body flesh (not face, joints, hair, clothes) | ✓ | |
| Anatomy stop | Fingers only | | |

The **Pupil** zone has its own sliders, **Squeeze**, **Bulge**, **Jelly** and
**Squeeze by**. While the eyes move, each pupil shifts a little (the Eyes zone) and is
pressed flat - a sideways motion narrows it, an up-and-down one flattens it;
pressed or not, it keeps its middle. **By lag** (the standard, as a Live2D
rig squishes the pupil toward the gaze) it is pressed along the way it
stands off its middle and is round again as it passes the middle, so it
pulses with every bounce of the eyes; **by speed** it is pressed along the
way the eyes go and is round again as they slow down before a turn. Bulge is
how much it widens across the way meanwhile, and Jelly lets the size change
overshoot - pressed past the mark, back past round - like jelly.

**Speed** (slower ↔ faster, −1 … +1, middle 0)
: How fast the flesh swings back and forth. On bones the value shown is the
  real result in swings per second (it includes the zone's softness and
  weight); one step from the middle to an end changes it by ×1.41. On mesh
  the value is the swing rate against the middle of the slider: ×0.71–×1.41
  on the lattice parts, ×0.25–×4 on the breasts. On bones the standard is 0,
  except thighs, calves and breasts (−0.3, heavier) and pelvis, back, neck
  and crotch (+0.3, lighter).

**Wobble** (calms fast ↔ wobbles long, 0 … 1)
: How long the flesh keeps wobbling after the body stops. It does not change
  how fast it swings. On bones the value is the time a swing needs to fade
  to 1 % ("calm in 1.3 s"); every 0.2 to the right makes it about twice as
  long. On mesh it is shown as a percentage of the slider. Standard on
  bones: 0.74 for flesh, the face too, 0.60 for joints; the pelvis and back
  at most 0.36, the eyes at most 0.45 and the neck, belly and crotch at most
  0.42, so they calm down soon after a stop.

**Softness** (firm ↔ soft, 0 … 100; mesh only)
: Soft flesh changes its shape while it swings — waves run through it and it
  swings a little wider and slower; firm flesh keeps its shape and moves as
  one piece. On bones the same feel comes from **Speed** and **One piece**.

**Up and down / Side to side / Front and back** (firmer ↔ freer, 0 … 100, middle 50)
: How much of the motion in that direction of the character's body is
  drawn, and how freely the flesh gives way that way. Below 50 only a share
  of the motion in that direction is drawn, down to none at all at 0 - so a
  direction can be shut off (bones and the mesh butt, thighs, calves, arms
  and belly; the spring is also held firmer that way, four times at 0). 50 =
  all of it. Above 50 all of it is drawn and the flesh is softer that way
  (four times at 100: it swings wider and slower there). The fingers' swing
  is never cut: their sliders only make it firmer or freer that way (four
  times at either end), and on **Hips** and **Shoulders** the limb's own
  swing is only firmer or freer. Along its bone the flesh
  of a mesh limb (thighs, calves, arms) takes a quarter of the body's push
  at any setting: it swings across the bone and hardly slides along it,
  while the butt bounces up and down in full. The mesh breast keeps its
  own range: about 7x firmer at 0, and above the middle it softens ever
  faster (about 55x at 100), so small steps are enough there. The value
  reads "all of it", "about 30%, firmer" or "all, freer +20%"; on the mesh
  breasts and the fingers "neutral", "x2.0 firmer" or "x2.0 freer". The
  **Knees** zone has no sideways slider: its flesh moves only the way the
  kneecap points. Standard on bones: up–down
  and sideways 63, front–back 52 - front–back is the
  direction the body moves in most, so it is held a little firmer; thighs
  have front–back 6 lower and sideways 6 higher; joints sit at 50 (sideways
  40).

**One piece** (parts move apart ↔ moves as one, 0 … 100 %)
: How much the bones of the zone move together. High: the zone moves as one
  body, all its parts in step, each by its own share (a long breast bends as
  one piece). Low: each part swings on its own spring and the outer parts
  lag behind the inner ones. On the mesh breast it is how strongly the inside
  of the breast follows its surface. Standard on bones: 2 %, the breast 85 %.
  Limbs, back and pelvis always move as one piece and have no slider.

**Anatomy stop** (ignored ↔ never bends back, 0 … 100 %; Fingers zone)
: How firmly the fingers are kept from bending backwards, the way real ones
  cannot. 0 = ignored; 100 = never - the swing stops at the straight line.
  Standard 100 %.

**Settles with gravity** (none ↔ a lot, 0 … 3)
: How far the flesh shifts towards the ground when the body leans, lies down
  or hangs upside down. A character standing upright keeps the game's exact
  pose. At 1, lying on the side shifts the flesh by about a third of the
  zone's reach. Standard: 0.95 for body flesh, less on the face, 0.6× on hair
  and clothes, 0 on joints (a joint that sags looks broken).

**Landing kick** (none ↔ strong, 0 … 3)
: Animations carry no landing shock. This finds the moments when a fall
  stops suddenly (landings, stomps, jumps) and gives the flesh a downward
  kick of that size. 0 = off. Standard on bones: 0.8 for body flesh. On the
  mesh a fall is a fall only after a tenth of a second of falling, and the
  kick is never more than that fall could give: a brisk start of a downward
  move, or the jump of a timeline loop, is not a landing and gets no kick.

**Squeeze** (none ↔ strong, ×0 … ×3; Pupil zone)
: How much the pupils are pressed flat while the eyes move (**Squeeze by**
  sets what presses them). The pupil's *movement* is the **Eyes** zone; with
  Eyes off, the pupils stay still too.

**Bulge** (none ↔ strong, ×0 … ×2; Pupil zone)
: How much the pupils widen across the eyes' way while they are pressed
  along it.

**Squeeze by** (lag ↔ speed; Pupil zone)
: What presses the pupils: their lag (the standard) or the eyes' speed - see
  the Pupil zone above.

**Jelly** (stiff ↔ wobbly, 0 … 1; Pupil zone)
: How the pupils' size change follows its mark: always through a soft
  spring, so the pupils ease into their shape and back. 0 eases in without
  passing the mark; toward 1 they are pressed past it and back past round,
  like jelly. Standard 0.6.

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

Extra sliders of the mesh lattice parts (butt, thighs, calves, arms, belly):

**Pressed in** (butt; barely ↔ fully, 0 … 100 %)
: How much of the butt's inward motion from its own swing is kept - the
  skin pressed into the body as the butt swings. A touch with Soft contact
  dents the butt fully, as it does the thighs: the hand's imprint and the
  flesh it pushes in are the touching body's. Outward motion stays as it is.
  Soft: 100 %, Standard: 60 %, Realistic: 45 %.

**Reach** (short ↔ far, ×0.3 … ×3)
: How far the skin may move before it is braked softly. Lower = calm and
  never far off; higher = bigger swings. A part's strength carries this
  ceiling with it, so a stronger part is never cut flat at it.

**Smooth skin** (fine ripples ↔ smooth, 0 … 100)
: How much sudden moves are smoothed where the motion is strong: higher =
  calmer, a smaller quick response; lower = sharper, finer ripples run over
  the flesh.

Some zones are always drawn at a share of what their spring moves, so they
read as flesh and not as a moving part: the face at 82.5 % (the eyes at
55 %; the lips - mouth corners and lip edges - at 165 %), the neck at 40 %,
breasts on
bones at 28.8 % with their side to side motion at another 40 % of that, the
back at 43 %, the pelvis (the lower belly as it reads on screen) at 60 %,
the shoulder flesh at 50 %. The belly on bones is drawn in full side to
side, its up and down and its forward and back motion at 80 %.
A hard shake that would carry a bone zone past its ceiling is drawn
smaller as a whole, each bone's swing as one, so it keeps swinging
with the shape of the motion instead of hanging on the ceiling and
flipping across. A bone zone's strength scales its motion and its ceiling
together up to the bone's hard limit; above 100 % it carries the ceiling
on past that limit, each percent adding less - except the flesh round a
knee, an elbow, a hip or a shoulder, which stops at its anatomy.
Breasts on the mesh move at 30 % of their simulated motion (hands pressing
them are not affected). Thighs are drawn larger: bones at 156 % with a
ceiling 30 % wider, the mesh thigh's share of the lattice motion x1.56 with
its skin ceiling x1.6, the butt part unchanged. Ordinary motion shows the
extra strength; a hard shake stops at the ceiling, and near it the motion
is rounded off softly instead of being cut flat. The knee end of the thigh's bones rides
along with only 30 % of the thigh's motion - the knee and the calf have
their own springs. So under strong shaking the thigh bends in a soft curve,
keeps its thickness and does not break at the knee. Fingers swing twice as
wide as their spring, hips at 70 %, shoulders at 65 %. **Strength** works on top of it.

The thigh moves in its own directions: front is where the face looks in
the T-pose, the sides are the sides of the legs in the T-pose, whatever the
leg's pose now. On the mesh the body's motion pushes the thigh's flesh
0.8x front to back and 1.2x to the sides (the inner side of the thigh is
held towards the crotch, which takes some of the sideways motion off the
skin), and along the leg a quarter of it, as every limb's flesh. The
standard thigh is soft (softness 51) with its full amount, the standard
calf softness 46. The skin reads the flesh through a smoothing over the
lattice (two passes, half-way to the neighbours each), with more passes
where a strong swing bends the lattice's field, so a hard motion stays
round. Where the thigh meets the butt, behind and at the sides, the butt's
and the thigh's motion overlap, so the fold under the cheek moves with
both; in front the groin's crease is held, and the floor of the cleft is
held like the crotch.
Along the leg the thigh's flesh moves fully down to about 70 % of its
length and fades to still at the knee; the push of the body's motion along
the leg fades out from about 72 % of the length. Towards the knee the flesh
also gives way in volume: the last third of the thigh compresses, as the
thin flesh over a joint does, so flesh pushed down the leg has room there
and the rings above the knee stay calm on a hard drop; the knee itself
stays where it is. The calf and the arms do the same at both of their
joints. Towards the end of its room the flesh
grows firmer, which holds its sag and keeps a blow inside the room; a
swing gets a third of that firming and is slowed on its way out instead,
so the flesh turns round at the end of a swing as roundly as a wave
rather than knocking against a wall. Its sag, a held pose, and a touch or
a press keep the full firming. A jump of the body - a timeline loop
starting over, a pose set - keeps the flesh as it was, without a reset to
rest. On bones the thigh's
front–back motion is drawn at 65 % and its sideways motion at 120 %.

The flesh on the knee and the elbow moves only the way the kneecap or the
elbow points, never up and down along the limb (that would read as the
joint stretching). The joints themselves - knee, ankle, elbow - are bone
and never swing.

The legs and arms on the mesh are held by their joints: on the calves and
arms the motion grows smoothly from the knee, ankle, elbow, wrist and
shoulder and is full only in the middle of the limb (the thigh's fades out
over the last third before the knee), and each skin point's swing has a
soft ceiling set by its distance from the still edge and by the limb's
thickness there (**Reach** and the part's strength scale it). Strong
shaking bends a limb in a soft curve; it does not fold into corners at the
knee or ankle.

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
| **Room on a swing** | 0–10 mm | 2 mm | The most extra room a garment gets while the skin under it swings out ahead of it; the skin held under tights and shorts keeps the same room. A garment that sits on its skin (a bra, tights, a swimsuit) moves with that skin and takes none - its fit stays the game's. Higher = no patches of skin through a looser garment at the top of a swing. |
| **Room per swing** | 0–50 % | 5 % | The share of what the skin swings out ahead of the garment added as that room, up to *Room on a swing*. |
| **Held up to** | 1–7 cm | 3 cm | Garment points up to this far above the skin are kept off it; farther ones (a skirt's hem, a loose coat) hang free. The hold eases off over the last third of that distance, so the cloth has no step where it ends. Raise it when a loose top or a skirt lets the flesh through. Works within **⚙ → Extras → Clothes reach**. |
| **Inside up to** | 0–3 cm | 1 cm | Garment points that already sit inside the skin in the game's own pose (tights, a tight waistband) are kept from sinking deeper - up to this depth. Raise it when tight clothes sink into moving flesh. |

### The Breasts page: Touch

With the breasts on the mesh, their zone page has one more section under
its sliders, **Touch**: how the breast takes a hand or a body pressed into
it. It is this character's (saved with her in the scene) and works with
**Contact** and the breasts' **Soft contact** on (the caption says when that
is off). A slider that differs from its standard is pink; double-click it
to go back, or **Back to the standard touch** for all six.

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Moves away** | 0–100 | 68 | How much a press moves the whole breast out of the way rather than denting it. At 68 a light press dents the skin (Contact → **Dents before it moves**), a deeper one from a palm, an arm or an object's end takes the breast along more and more, and a fingertip mostly dents it. Higher = the breast moves aside more; lower = it stays where it is and takes the touch as a deeper dent. Contact → **Follows a hand** and **Moves as a whole** act on top for every character. |
| **Dent up to** | 30–100 % | 62 % | How deep the skin dents at most, as a share of the breast's thickness under the touch. A deeper press rounds off there: the dent goes no deeper. |
| **Bulge** | x0–x3 | x1 | How much of the flesh a touch pushes in comes up around the dent - it has to go somewhere. Higher = a fuller rise around the hand; 0 = a dent with no rise around it. |
| **Grip** | x0–x2 | x1 | How much a hand pressed in drags the skin along as it moves, rather than sliding over it. 0 = it slides. |
| **Grip lets go** | 0–500 ms | 120 ms | How long the skin a hand dragged takes to slip back once the hand lets go or moves off. Lower = it keeps close to the hand; higher = it trails behind. |
| **Between fingers** | x0–x3 | x2 | How much the flesh wells up between and around the fingers of a hand pressed in. |

### The Butt, Thighs and Belly pages: Touch

With the butt, thighs or belly on the mesh, their zone page has the same
**Touch** section, for the sliders that zone's flesh takes. It is this
character's, saved with her in the scene, and works with **Contact** and
that zone's **Soft contact** on. **Apply to everyone** copies it with the
rest of the zone. The Pelvis page shows the belly's Touch (one flesh).

A Touch slider's tip ends with what it needs (Contact and that part's Soft
contact); most tips on the Contact page end with the parts the slider acts
on.

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Moves away** | 0–100 | 68 | How much a press moves this flesh as a whole out of the way rather than denting it alone, as a breast moves away: x Contact → **Moves as a whole** for this character (68 = x1, 100 = x2, 0 = the dent only). |
| **Bulge** | x0–x3 | x1 | How much of the flesh pressed in comes up around the touch: x Contact → **Bulge** for this character. |
| **Grip** | x0–x2 | x1 | How much a hand pressed in drags the skin along as it moves, as on the breasts: the skin under the hand goes with it (up to 4 cm), the skin around it less, over 5 cm. Only a hand drags it - not a body, a thigh or a chair the flesh lies on. 0 = the hand slides over the skin. |
| **Grip lets go** | 0–500 ms | 120 ms | How long the skin a hand dragged takes to slip back once the hand lets go or moves off. |

**Dent up to** and **Between fingers** are the breasts' alone: there the
lattice's room and the skin's imprint set how deep the flesh dents.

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
| **Skirts follow** | Skirts and other hanging garments move with the butt and thighs, so the flesh does not pass through them. Characters rebuild after a change (a second). |
| **Accessories follow** | Bracelets, armbands, garters and anklets ride the flesh of the arm or leg they sit on. |
| **Swing under IK** | The **Hips** and **Shoulders** zones keep swinging the limb while Studio IK poses it. Off: IK limbs stay exactly as posed. |
| **Clothes reach** (slider, 2–25 cm, standard 7 cm) | How far from the soft flesh a garment still moves with it. Larger = fewer clip-throughs (a skirt hanging off the butt, a loose dress) and more work every frame: each garment point follows the flesh within this distance, so the cost grows with its square up to 13 cm (about 3 times 7 cm) and no further - past it the body is read on a coarser grid. With several garments on, keep it near the standard unless a loose garment needs more. The characters rebuild when you let go of the slider. Only clothes: it has nothing to do with contact. |

### The Contact page

**Home → Other → Contact** (every character; saved with the scene like the
Extras and taken over from it when it loads). The tile's picture is the
switch; the page has it again, the **Soft contact** of each mesh zone (the
selected character's own, saved with her) and the sliders below.

| Switch | What it does |
|---|---|
| **Contact** | The master switch: bodies press into each other's flesh - other characters, this character's own hands and arms on its own legs, butt and belly (its own hands and thighs on its own breasts; its own arms never press its own breasts: their shapes are thicker than the drawn arm, and a swinging breast would hit a wall by the armpit), and the scene's objects (below). Mesh and bone zones. **Off by default.** Off: nothing presses anything - the rows below do nothing. |
| **Soft contact: breasts** | The mesh breasts take the fine contact: fingers sink in and the flesh is squeezed out around them. Two characters' soft breasts pressed together each give way halfway and meet at their surfaces (each sees the other's undented shape). Everything else of another character presses as it is drawn, its own dents included. Off: the breasts take no contact at all, and a dent still showing lets go at once. |
| **Soft contact: butt / thighs / belly** | The zone's skin lies on the touching body's own surface - a palm dents as a palm, fingers as fingers, not as the game's round capsules - and the flesh gives way under it as the breasts do: the whole dent, the flesh around the touch bending away with it (**Moves as a whole**, below), and all of it springs back when the body leaves. Butt and thighs are one piece of flesh, each switch its own part of it: the butt's skin takes contact by the butt's switch, the thighs' by the thighs', blended where they meet. Off: that zone takes no contact. Each costs a little while a body is near it. |
| **Objects** (no switch of its own) | Always on with Soft contact: the breasts, butt, thighs and belly also lie on the scene's objects - the items as they are drawn, the items' and the accessories' colliders, and the other characters' accessories (a toy, a strap, a held thing). The bone zones take the items' colliders too. A character's own accessories never press its own flesh (they sit on it all the time). Studio's own helpers are no objects: the camera's target mark (drawn at the camera's focus while you move the camera) and the move / turn / scale handles of a selected object never press anything. The walls the camera's shield hides while you look through them keep pressing: hidden only for the view. |
| **Same frame** | A touched character's mesh flesh is shown in the frame the body is there. The mesh flesh is solved on worker threads while the frame goes on and is shown one frame later; with this on, the frame waits for a touched character's flesh instead. Costs frame rate while a touch changes the flesh, nothing otherwise: a touch that stands still shows the same flesh frame after frame and the frame does not wait for it; the first change after it shows one frame later, and the frame waits again from the next. The frame waits only for a character whose flesh takes about 5 ms or less (over the last few frames); one that takes more than 8 ms is shown one frame later as with the switch off, until it is quick again - the switch never costs half the frame rate. While a recorder (VideoExport) records, every character is shown in its own frame, this switch on or off. Every character, saved in the config (a scene does not bring it). **Off by default.** |

**The sliders** (they act while **Contact** is on)

The sliders are one setting for the whole scene: every character uses them
(a scene saves and brings them). A slider for the breasts or for the butt,
thighs and belly acts only on a part whose **Soft contact** is on, **Bone
guard** and its two limits included. Rest the
mouse on a slider: a short note beside the pointer tells what it does and
which parts it acts on.

The page shows the sliders most scenes need in four groups, by the parts
they act on - **All parts**, **Breasts**, **Butt, thighs, belly** and
**Breasts, butt, thighs, belly**; the rarer ones are folded under **Fine
tuning** (its button tells how many of them differ from their standard). A
slider that differs from its standard is pink; a double-click puts it back;
**Back to the standard contact** puts them all back, Fine tuning's too.

**All parts**

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Passes through at** | 2–25 cm | 7 cm | A body sunk deeper than this into the flesh passes through it instead of pushing it, as in the game; the push fades out between 0.7x and 1.3x of it, measured from the body's own surface (**Starts at** does not take from it). Every part: the bone zones, the butt, thighs and belly, and the breasts by the same share - at 7 cm a hand passes through a breast from 4.5 cm deep, at 2 cm from 1.4 cm, from 17 cm on from 11 cm (the breasts change no further above about 17 cm). Higher = deep presses (bodies pressed hard together, a hand pushed into a breast) still push the flesh; lower = bodies that overlap a lot leave the flesh alone. |
| **Follows a hand** | x0.25–x4 | x1 | How fast the flesh gets out of a touching body's way and keeps up with it while it moves. Every part: the bone zones, the butt, thighs and belly, and the whole breast's move out of the way. Higher = keeps up with quicker touches, less clipping; very high can make the flesh twitch. |

A hand pressed into the butt moves the flesh around it, not a pit alone: the
whole dent is laid on the skin under the touch and fades out around it over
**Bend reach** (Fine tuning) - as a breast bends away from an arm - as far as the touch is
wide: a palm bends the whole reach, a fingertip a part of it. Pressed in,
the flesh follows the body at **Follows a hand**'s rate and keeps in front of it
however deep it goes, as a breast does - up to **Passes through at**, and
never past what **Bone guard** leaves the flesh over the bone. When the body
leaves, the flesh as a whole swings back at **Swings back at** with **Calm
after a touch**, and the dent comes back at **Swings back at** x **Spring
back** with **Bounce** - a deep dent snaps most of the way back first; a
body pulled out slowly takes the flesh with it - and a resting hand's bend
holds steady. A body standing inside another pushes only where its
arms or hands lie in the flesh; where it fills the body it passes through,
as in the game. **Bone guard** keeps the body's shape under any touch.

**Breasts** (with **Soft contact: breasts**)

A press first dents the breast's skin; past **Dents before it moves** the
whole breast starts to move out of its way as well, the more the deeper the
press (each character's **Touch → Moves away** sets how much). The move
squeezes the breast between the hand and what is behind it (**Flattens**):
the side the hand presses moves, the far side moves less, and the flesh
comes out around the hand instead of the whole breast swelling up. The
pushed-in flesh rises around the dent (**Touch → Bulge**). It settles
against a body standing still instead of shaking, and its nipple is part of
its skin and dents with it.

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Dents before it moves** | 2–20 mm | 10 mm | How deep a press dents the breast before the whole breast starts to move out of its way. Higher = the flesh squishes more under a hand and the breast moves less; lower = the breast slides away sooner and keeps its round shape. Each character's **Touch → Dent up to** still caps the dent: if a hard press starts to sink into the skin, lower this a little. |
| **Flattens** | 0–100 % | 50 % | How much a press squeezes the breast instead of carrying it as one piece: the side the hand presses moves the whole move, the far side - the chest under a press from the front, the other flank under one from the side - moves less (at 50 % a push from the side moves the far flank about half as far as the near one), and the flesh comes out around the hand. The dent under the hand stays as it is. 0 = the whole breast moves as one piece. |
| **Dent width** | x0.5–x2.5 | x1 | How wide the dent under a touch is. Wider = a hard press makes one smooth hollow instead of a narrow pit with steep walls - far fewer creases and tears; narrower = a fingertip leaves a smaller, sharper dent. |
| **Calm after a touch** | 0.05–1 | 0.08 | How calm the whole breast is once a body lets it go - the least damping of its swing back. Low = its own wobble, several swings over a second or two; 0.3 = about three; 0.6 = one; 1 = straight back. **Bounce** scales it: at Bounce 0 the breast goes straight back whatever this says. |

**Butt, thighs, belly**

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Bone guard** | 0–100 % | 100 % | Keeps the body's shape under a touch: the flesh is not pressed in past 55 % of its depth over the bone (the thigh bone, the spine under the belly; **Pressed in up to** in Fine tuning), nor carried out by a touch past 60 % of it or dragged sideways past **Dragged aside up to** (60 %), rounded off so it flattens against the limit - a leg never looks broken or slides off its bone, a belly never goes through to the back. The flesh as a whole bends no further either, so a body standing inside another neither folds it nor sets it shaking. Lower lets a touch go deeper and further (50 % = in to 78 %, out and sideways to 120 %); 0 = no guard. The butt, thighs and belly with their Soft contact on, and only what a touch adds. The flesh's own jiggle is not held - a limb's flesh stays near the bone by itself (a firm muscle under the fat, the shape rounded by bend); where the jiggle alone stands past a touch's limit, a touch adds nothing further that way. |
| **Swings back at** | 0.5–8 Hz | 2.5 Hz | How fast the butt, thighs and belly swing back as a whole once a body lets them go, on a spring of their own, as the whole breast does: 2.5 Hz is a lively jelly return; higher = snappier. Their dent comes back at this pace x **Spring back**. Needs their Soft contact. |
| **Calm after a touch** | 0.05–1 | 0.25 | The damping of that swing back: low = a jelly wobble, several swings past the rest; 0.25 = about twice; 0.45 = once past it and back; 1 = straight back. Past its rest the flesh swings out about a centimetre at most, however deep the press was. Needs their Soft contact. |

**Breasts, butt, thighs, belly** (each with its Soft contact)

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Moves as a whole** | x0–x2 | x1 | How much the flesh moves aside as a whole around a touch, not only a dent under it: x1 the whole dent (the skin under the touch comes to lie on the body), above it the flesh around bends further. 0 = the local dent only. The breasts: how stiffly a touch pushes the whole breast aside (x1 its own). Each character's **Touch → Moves away** acts on top. |
| **Spring back** | x0.17–x2.5 | x1 | How fast a dent comes back once the body leaves. Lower = it stays dented longer after a hand pulls away; higher = it springs back sooner. The breasts' dent; on the butt, thighs and belly their dent comes back at **Swings back at** x this. A deep dent comes back faster first. (In the config: `SpringBackHz`, 6 = x1.) |
| **Bounce** | 0–1 | 0.4 | How a dent comes back once the body leaves: 0 straight to its rest, 0.4 the standard (the breasts' own rebound; on the butt, thighs and belly once past the rest and back), 1 a long wobble, like jelly. On the breasts it also scales the whole breast's swing back (**Calm after a touch**): 0 sends it straight back. Pressed in, the flesh follows the body straight. |

**Fine tuning** (folded; all at their standard leave the flesh as it is)

All parts:

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Starts at** | −15…+30 mm | 0 | Where the flesh starts to give way, from the touching body's surface: at it (0), before the body arrives (+, by that much for every part, hands included - the earliest give-way, against a quick hand that would otherwise sink in), or only once the body has sunk in that far (−) - for a dent that shows a centimetre before the body is there; a thin part sinks in no deeper than it has (a hand 4 mm, an arm, a calf, a foot or the head 8). Every part, the breasts included: the body's surface itself moves. |

The breasts under a hard or a fast press. A body pressed in deeper than
both can take - deeper than **Moves up to** lets the breast go and than the
dent may go (each character's **Touch → Dent up to**) - sinks into the skin
there: the skin stays at its limit around it and slides along it no further
than **Side slip**, instead of being dragged after it and torn. A fast press
does not get ahead of the breast by more than **Keeps up within**: past it
the breast goes along with the hand at once instead of letting it sink into
the skin first. A slap throws the breast on past the hand by no more than
**Thrown up to**, and it comes back onto it. A hand pushed on past **Passes
through at** passes into the breast; the breast comes back under it at once
and settles there, it does not swing to and fro through the hand. Past the
middle of a hand or a finger the dent still measures the hand from the side
it came in by, so the skin around a deep hand stays down instead of
springing up round it.

The butt, thighs and belly under a hard press. The dent goes no deeper
than **Pressed in up to** lets the flesh go over its bone; a body pushed on
through the limb sinks into the skin there, and once it leaves, the dent
comes back from the depth the flesh took, not from the body's. Neighbouring
skin stays together: the walls of a dent stay smooth, so a vertex the hand
missed is carried down with the rest instead of standing out of the dent,
and the skin let go comes back as one piece.

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Side slip** | 0–20 mm | 8 mm | How far the skin may slide sideways along a pressing body to get out of its way, at any depth (a light touch rarely slides this far). Lower = the skin keeps its place and a body deeper than the dent passes into it cleanly; 0 = a body pressing from the side passes into the skin; higher = the skin wraps further around the body, with more creases. |
| **Deep follow** | 0–100 % | 50 % | How much the wide part of the dent follows a body pressed in deeper than it is thick (an arm, a thick object). 0 = only the narrow dent goes deeper; higher = the area around sinks with it - a softer, wider dent - so a hard press from the front or from below wraps smoother. A press near the chest (from above) stretches the skin there more. |
| **Moves up to** | 20–90 % | 50 % | How far the whole breast may move out of a press, as a share of its depth; a body pressed further sinks into the skin. Higher = a hard press pushes the breast further first. |
| **Root gives** | 20–80 % | 50 % | How much of its room the flesh near the chest and at the breast's edge may move with the breast. Higher = the root follows a press from above or the side and less of the body sinks in; too high bunches the skin at the root. |
| **Keeps up within** | 2–30 mm | 6 mm | How far a fast press may get ahead of the whole breast before it takes the breast along at once. Lower = a fast hand sinks into the skin less; higher = the breast follows a quick press softer, at **Follows a hand**'s pace. A slow press never gets this far ahead. |
| **Thrown up to** | 0–60 mm | 5 mm | How far a slap or a fast push may throw the whole breast on past the hand before it comes back onto it. 0 = it stops with the hand; higher = a fast hit sends it further. A slow push throws it less than this anyway. |

The butt, thighs and belly: how far the bend reaches and how much of the
pressed-in flesh comes up around the touch, and how they take a press that
is too fast or too deep.

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Bend reach** | 3–20 cm | 8 cm | How far around the touch the flesh bends. Butt, thighs, belly; a breast bends as a whole. |
| **Bulge** | 0–100 % | 30 % | How much the flesh pressed in comes up around the touch - it has to go somewhere. Butt, thighs, belly, x each character's **Touch → Bulge** on their pages (the product counts one to one up to about 1 and never more than 2); the breasts' is their own **Touch → Bulge**. |
| **Finds a fast hand** | 1.5–4.5 cm | 3 cm | How deep inside a body the flesh still finds it when the body came that far in one 60th of a second, and how much deeper a held body may go in that time. Higher = a fast hand is caught instead of falling in; too high can catch the far side of another character's limb standing in the flesh. |
| **Bend follows at** | 10–80 /s | 40 /s | How fast the flesh as a whole follows a pressing body, and how fast it takes hold of it, a second (x **Follows a hand**). Higher = less of a fast press sinks in; lower = softer, it trails the hand. |
| **Holds after a touch** | 0.03–0.3 s | 0.1 s | How long the flesh keeps its bend once a touch is lost for a moment. Longer = a hand found only every other frame holds the flesh still; shorter = the flesh lets go sooner after a fast swipe. |
| **Deep dent comes back** | 0.5–10 cm | 2 cm | The depth past which a dent comes back faster than its own pace (**Swings back at** x **Spring back**). Lower = a deep dent snaps back; higher = it comes back evenly, calmer when a hand slips in or out. |
| **Pressed in up to** | 80–30 % | 55 % | How far a touch may press the flesh in, as a share of its depth over the bone at full **Bone guard** (a lower Bone guard lets it go deeper still). Shallower = a hard press stands in the skin sooner and a leg never looks broken; deeper = deeper dents toward the bone. Butt, thighs and belly with Soft contact. |
| **Dragged aside up to** | 30–120 % | 60 % | How far a touch may drag the flesh aside, as a share of its depth over the bone at full **Bone guard** (divided by a lower Bone guard). Lower = less sliding and tearing under a sideways press; higher = the flesh slides further round a hand. Butt, thighs and belly with Soft contact. |
| **Pass-through scale** | x0.5–x2 | x1 | **Passes through at** on the butt, thighs and belly, x the one in **All parts**. Higher = the flesh keeps a hard press outside longer, up to **Bone guard**; lower = a deep hand sinks in cleanly sooner. |

The bone zones. They are pressed by the game's own collider capsules of each
character (hands, arms, legs and the rest), not by the body you see. Where a
capsule is thinner than the drawn body, the body sinks into the flesh before
its capsule touches it - that is the clipping **Thickness** takes out. A
part with Soft contact feels the body itself and needs none of it.

| Slider | Range | Standard | What it does |
|---|---|---|---|
| **Thickness** | 0–30 mm | 0 | Extra thickness of every touching body for the bone zones: their flesh gives way before the drawn body reaches it. The first slider to try when a hand or a leg sinks into a bone zone's flesh. The breasts, butt, thighs and belly with Soft contact feel the bodies' real surfaces and do not use it. |
| **Lets go over** | 0–0.3 s | at once | How long a bone zone takes to let go of a body that stops pressing, or that sinks past its middle. 0 = at once; higher = the flesh eases back instead of jumping. |
| **Gives way per step** | x0.1–x1.5 | x0.35 | The most of a bone zone's room the flesh gives way by every 60th of a second. Higher = it keeps up with a fast or hard press (**Follows a hand** speeds up the rest); lower = a softer start. |
| **Carries speed** | 0–100 % | 100 % | How much of a pressing body's speed the flesh takes. Lower = a slap or a fast push flings the flesh less far past the hand; 0 = it keeps the bone's own speed. |

**Log** (saved in the config)

| Switch | What it does |
|---|---|
| **Debug mode (log)** | Writes the plugin's log to `BepInEx\LogOutput.log`: start-up, the characters and bones it finds, problems, the detailed traces of both engines and, every 30 seconds per character, how far each bone zone moved and how each knee, elbow, ankle and finger swings (a twitching joint shows a large change per second at a small swing) and how the butt's, thighs' and belly's Soft contact went (touched, how deep, how far the flesh bent and the skin was laid on the body) - a lot of text, for finding a problem. **Off by default**: the plugin writes nothing to the log at all, reports included. The same switch is `[General] Debug mode (log)` in `isvrat.kk.isvrateverythingjellyphysic.cfg` and in the classic window's general settings. |

**Performance** (every character, saved in the config)

| Speed | What it does |
|---|---|
| **Quality** | Every part at its own rate, every frame - the full look. |
| **Balanced** (default) | About a third of Quality's cost of the mesh flesh: breasts 120 Hz, legs and arms 100 Hz with 3 constraint passes instead of 4, and the flesh is solved every 2nd frame unless the character is in a close-up or touched. |
| **Fast** | About a tenth: 60 Hz with one constraint pass, every 2nd frame (every frame in a close-up or while touched). Softer flesh - for scenes with several characters. |

The rate is the physics' own clock: the flesh moves in steps of 1/rate of
a second of game time whatever the frame rate, so a speed changes the cost
and the detail of the motion, and the frame rate changes nothing in it (see
*Same motion at any frame rate* in [Tips and limits](#tips-and-limits)).
"Close-up" = the character's body is bigger than the view's height. Clothes
always move together with the flesh: the work done only every few frames -
garments that barely follow the body and the garments' shading - is counted
in the character's own solved frames, so on Balanced and Fast no garment
falls behind. Below about 20 fps every frame is solved in every mode, so
the flesh never runs in slow motion.

Under it, **Now** shows the frame rate, what the selected character's mesh
flesh costs this frame (main thread + worker threads) and what the bone zones
of all characters cost together - switch the speed and watch it change.

**Scene**

- **Apply this character to everyone**: every other character whose physics
  is on gets this one's zone settings and physics modes, every slider of the
  mesh parts and the **Touch** of every part, strengths, zone switches and
  **Soft contact** switches (each costs a little while a body is near it).
  A character whose physics is off is left as it is, and nobody's power
  switch changes. Each character keeps its own breast shape (lift, outward,
  depth). It takes two clicks: the first says how many characters it will
  change, a second on the same character within 4 s copies.

**Window**

- **Size** 80 / 100 / 120 / 140 %: the size of this window.

**Repair** (bone engine)

- **Find bones** (this character): finds the skeleton again, after an
  uncensor or a body swap.
- **Fix pose** (this character): the game rebuilds every deform bone from
  its own data — the cure for a character that stays deformed.
- **Pause 10 s**: the bone physics of every character stops for 10
  seconds, for posing.

---

## What is saved

- **For each character, in the scene**: the power switch; the mesh parts
  and their settings, each part's **Touch** and the **Soft contact**
  switches; the bone zones, their settings, strengths and on/off switches;
  the physics mode of breasts, butt and thighs. Nothing goes into character
  cards, and a card's data is not read: a character placed into a scene
  starts from the standard settings; one changed to another card in Studio
  keeps its settings; a copied character takes its source's.
- **In the scene**: the Extras (with Clothes reach) and the Contact page's
  **Contact** switch and sliders (the **Soft contact** switches are saved
  with each character, **Same frame** in the config). A scene's values hold
  only while that scene is open: your own come back when the scene is
  cleared, when a scene without them loads, and when the game closes. The config keeps yours all the time,
  also when another setting is saved while the scene is open. Importing a
  scene leaves them as they are. The bone engine's advanced settings (Max
  offset, gravity, axis limits, colliders) always stay yours: every bone
  zone is tuned on them, so a scene never brings its own.
- **In the config**: the performance speed, the window's size, the log
  switch, the Contact page's **Same frame** and
  the Clothes page's **Through the body** (every character, every scene).
  A slider's value is written to the config once you let it go, not at
  every step of the drag.
- **Nothing** for a character the plugin was never switched on for: the
  scene gets no block for it.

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
| `…isvrateverythingjellyphysic.cfg` · UI · OpenShortcut | none | A second shortcut that opens and closes the window (besides Ctrl+J); it waits while you type in a text field. |
| `…isvrateverythingjellyphysic.cfg` · UI · UiScale | 1 | **⚙ → Window → Size**: the size of the whole window. |
| `…isvrateverythingjellyphysic.cfg` · Physics · Performance | Balanced | **⚙ → Performance → Speed**: Quality / Balanced / Fast. Changed in the plugin settings (F1), it applies at once. |
| `…isvrateverythingjellyphysic.cfg` · Physics · MeshContact | false | **Home → Other → Contact** for the mesh parts. The window's switch sets it and `Bone zones: contact` together and reads on while either is on. |
| `…isvrateverythingjellyphysic.cfg` · Physics · WorkerThreads | cores − 2 (max 14) | Threads for the heavy work; 0 = no parallel work. |
| `…isvrateverythingjellyphysic.cfg` · Layers · MorphEnabled | true | false = the mesh parts show the game's own skin; the bone zones still move. |
| `…isvrateverythingjellyphysic.cfg` · General · Debug mode (log) | false | **⚙ → Log → Debug mode (log)**. |
| `…isvrateverythingjellyphysic.cfg` · Diagnostics · LiveLogPath | `BepInEx\SoftBody_live.log` | With Debug mode (log) on, the plugin's log also goes to this file (empty = no file). Read at start. |
| `…isvrateverythingjellyphysic.cfg` · Clothes · OffsetMm / GapKept / RoomMm / RoomShare / HeldUpToCm / InsideUpToCm | 0 / 0.9 / 2 / 0.05 / 3 / 1 | The Clothes page's **Through the body**: Offset, Gap kept, Room on a swing, Room per swing, Held up to, Inside up to. |
| `…isvrateverythingjellyphysic.cfg` · Physics · ClothesReachM | 0.07 | **⚙ → Extras → Clothes reach** in metres (0.02–0.25). A scene with its own value uses it while it is open. |
| `…isvrateverythingjellyphysic.cfg` · Contact · ThicknessMm / PassesThroughAtCm / GiveWay | 0 / 7 / 1 | the Contact page's **All parts** (Passes through at, Follows a hand; every part, the breasts included) and Fine tuning's bone zones (Thickness). A scene with its own values uses them while it is open. |
| `…isvrateverythingjellyphysic.cfg` · Contact · StartsAtMm / Bend / BendReachCm / BendBulge / BendBounce / SpringBackHz / BoneGuard | 0 / 1 / 8 / 0.3 / 0.4 / 6 / 1 | the Contact page's **Breasts, butt, thighs, belly** (Moves as a whole = Bend, Spring back = SpringBackHz / 6, Bounce), **Bone guard** and Fine tuning's **Starts at**, **Bend reach** and **Bulge**. A scene with its own values uses them while it is open. |
| `…isvrateverythingjellyphysic.cfg` · Contact · BreastDentsBeforeMovingMm / BreastFlattens / BreastDentWidth / BreastSwingBack (Calm after a touch) / BreastSideSlipMm / BreastDeepFollow / BreastMovesUpTo / BreastRootGives / BreastKeepsUpMm / BreastThrownUpToMm | 10 / 0.5 / 1 / 0.08 / 8 / 0.5 / 0.5 / 0.5 / 6 / 5 | the Contact page's **Breasts** (the first four) and Fine tuning's breasts (the rest). A scene with its own values uses them while it is open. |
| `…isvrateverythingjellyphysic.cfg` · Contact · LowerFindsFastCm / LowerBendKeepsUp / LowerHoldsAfterS / LowerSnapBackCm / LowerPressedInUpTo / LowerDraggedAsideUpTo / LowerPassesThrough / LowerSwingsBackHz / LowerSwingBack | 3 / 40 / 0.1 / 2 / 0.45 / 0.6 / 1 / 2.5 / 0.25 | the Contact page's **Butt, thighs, belly** (Swings back at, Calm after a touch = LowerSwingBack) and Fine tuning's butt, thighs and belly (LowerBendKeepsUp = Bend follows at, LowerPassesThrough = Pass-through scale; PressedInUpTo is the share the flesh keeps, 0.45 = pressed in up to 55 %; a 0 in LowerSwingsBackHz or LowerSwingBack stands for the standard and is written back as it). A scene with its own values uses them while it is open. |
| `…isvrateverythingjellyphysic.cfg` · Contact · BoneLetsGoOverS / BoneKeepsUp / BoneCarriesSpeed | 0 / 0.35 / 1 | Fine tuning's bone zones (BoneKeepsUp = Gives way per step). A scene with its own values uses them while it is open. |
| `…isvrateverythingjellyphysic.cfg` · Contact · SameFrame | false | the Contact page's **Same frame**. Kept in the config only. |
| `…bellythighphysics.cfg` · Contact · Bone zones: contact | false | **Home → Other → Contact** for the bone zones of the belly, pelvis, back, butt, breasts, crotch, thighs, calves and arms; while the mesh engine runs (Studio), the back and the crotch. |
| `…bellythighphysics.cfg` · General · GUI hotkey | Ctrl+J | Opens the window (Studio) or the simple window (main game). In Studio it waits while a text field has the keyboard. |
| `…bellythighphysics.cfg` · Advanced · Axis limit X / Y / Z | 10 / 10 / 10 | Multiply every bone zone's motion (0–10, times the zone's own axis gain; the product is capped at 12). Every zone's strength is tuned at 10: lower values make the bone zones barely move. |
| `…bellythighphysics.cfg` · Advanced · Max offset | 0.193 | The hard ceiling of a bone's displacement at a strength of 100 % (0.005–0.2; a strength above 100 % carries the ceiling on, except on the flesh round the joints); the zones are tuned at 0.193. |
| `…bellythighphysics.cfg` · Advanced · Swing joints held by Studio IK | true | **⚙ → Extras → Swing under IK** (the hips and shoulders). |
| `…bellythighphysics.cfg` · General · Enable on characters by default | true | Main game only: characters with no saved settings start with the bone zones on. In Studio every character starts off. |
| `…bellythighphysics.cfg` · Advanced · Use body colliders / Collision radius / Collider size | false / 0.015 / 1.2 | The main game's simple window only: hands, forearms and feet dent the zones ticked there. |

In the file the mesh engine's sections are written with a prefix:
`[SoftBody - Physics]`, `[SoftBody - Clothes]`, `[SoftBody - Contact]`,
`[SoftBody - Layers]`, `[SoftBody - Diagnostics]`; `[UI]` and `[General]`
have none. At start the plugin takes keys it does not use out of both
files (with **Debug mode (log)** on, the log names them).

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
    as the physics moved it; the hold fades out over two rings of the body
    mesh around the garment, so a strap, a stocking top or a leg opening
    leaves no crease in the skin;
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
  job, plugin window, bones, garbage collections, whole frame). Every half
  minute, while a character has the plugin on, come a `[Job]` line (the worker and the mesh uploads per
  character) and a `[Cost]` line (what the plugin's own main-thread work
  allocates, the breast refinement's and the mesh write's cost - the fine
  contact's share by its parts and how much of the skin it touched -, the
  breast soft contact solves run and asleep), followed by a `[CostParts]`
  line (each part of a frame on its own: memory, time and how often, and
  the breast soft contact's stages and their parts). From 20 to 30 s after a build a "heap
  20-30 s after the build" line per character: the plugin's own memory
  read alone - twice a second the plugin waits for its worker jobs so
  that nothing else of it runs while it reads (those frames take a little
  longer) - set against the whole process's per frame. Let the scene run
  at least 35 s after it is built and send those lines with the report.
- **Thighs, calves, arms**: their flesh moves evenly along the limb and all
  round it, a little more in the middle of the length. Where the flesh is
  thin (towards the knee, the ankle, the elbow) it swings within its own
  smaller range, so it stays calm on a fast up and down motion.
- **Butt**: the cheeks move fully; the butt is held only right at the cleft,
  and its reach is a share of its size.
- **Motion doesn't grow on a hard shake**: every zone has a ceiling. A
  motion that would carry the flesh past it is drawn smaller as a whole,
  so the swing keeps its shape and never parks at the ceiling. Strength
  raises the ceiling with the motion: a mesh part's skin ceiling rises
  with its strength above 100 %, a bone zone's one to one up to the bone's
  hard limit (Max offset and the zone's own absolute limit) and on past it
  above 100 %, each percent adding less than the one before - except the
  flesh round a knee, an elbow, a hip or a shoulder, which stops at its
  anatomy.
- **Same motion at any frame rate**: the physics runs on the game's clock
  in steps of its own (1/rate of a second, **⚙ → Performance**), so a
  swing, a rest, a hold and a return take the same time at any frame rate,
  in every Performance mode and in a frame-by-frame recording. The flesh
  shown in a frame lies between the last two steps at that frame's own
  time, so it moves as smoothly as the frames do. Every step a frame's time
  needs is run; only a very long frame (a hitch, a load) lets the rest of
  its time go. While a body touches the breasts, their solve follows the
  frames in short steps, so the contact is measured and shown frame by
  frame and plays alike at any frame rate too. A Timeline loop starting
  over is a jump of the body: the flesh keeps its state and goes on from
  there; a paused Timeline is a still body.
- **Recording (VideoExport, Timeline)**: a frame-by-frame recorder sets the
  game's clock to its own frame rate, however long each frame takes to
  draw and save. The plugin follows that clock, and while it records it
  solves every character every frame (no half rate for a small one), waits
  for a solve that is not done instead of showing the last one, and shows
  every character's flesh in the frame its body is in (as **Same frame**
  does for a touched one). The bone zones' joint swings show on the
  accessories in the recorded frames as they do live, and their pause
  after an outfit change lasts as long in the video as it does live. The
  recorded motion is the live motion, at any recording frame rate. With
  **Debug mode (log)** on, the log marks where a recording started and
  stopped (`[SoftBody][Rec]`).
- **Breasts at rest**: once the body has been still for about a second, a
  leftover swing of the mesh breasts is damped out, so it can't go on
  forever. When they have settled on a still body with nothing near them,
  they rest: they keep their settled shape and skip the simulation, and the
  body mesh is not uploaded again while nothing on it changes. They wake in
  the same frame the body moves or tilts, a slider or mode changes or a
  hand or another body comes close. A breast folded into itself never rests.
- **Butt, thighs, calves, arms and belly at rest**: once the flesh has
  settled on a still body with nothing touching it (for three quarters of a
  second), the mesh lattice rests: it keeps its settled shape, sag
  included, and skips the simulation. It wakes in the same frame the body
  accelerates, tilts or is touched.
- **A breast stuck in one shape**: a breast whose volume folded into itself
  and stayed so for half a second with nothing touching it is started again
  from its shape (at most once a second), and the log says "a breast stayed
  folded into itself for half a second - started again from its shape".
- **Several characters**: what each character costs, and what is done about
  it:
  - characters share one thread budget (the logical cores minus two for
    the game), and every thread of the plugin runs below the game's own
    priority, so under load the game's main and render threads go first;
  - on Balanced and Fast a character small on screen runs its mesh flesh
    at half rate (see **⚙ → Performance**; not while it is touched or a
    recorder records); one off screen is not simulated at all;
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
  crotch bones named cf_J_Vagina_L.001 ... .005 join the Pussy zone.
  Crotch bones the uncensor moves with its own dynamic bones (the ones
  Better Penetration works with) stay the uncensor's: the Pussy zone moves
  only the others, so on such a body the uncensor's own physics does most of
  the jiggle there. Two physics on one bone push each other forever, even in
  a still pose. The
  Ningyo doll body has no lower legs and forearms - those parts simply stay
  without physics.
- **Hair** that has the game's own hair physics (dynamic bones) is left to
  the game - like every bone of the character a dynamic bone moves. The Hair zone moves only hair pieces without it. The same goes
  for **Clothes**: only pieces with their own extra bones and no dynamic
  bones.
- **A part or zone at 0 %** is not computed: the breasts and the butt go
  back to the game's own physics (as with their switch off), every other
  part and zone stands still.
- **Forearms on the mesh** hardly move at the wrist; the arm above sways.
- **The bone zones (back, neck, face... - in the main game also the belly
  and pelvis) barely move**: check `Axis limit X/Y/Z` and `Max offset` (see
  *Config entries*) - the zones are tuned at 10 and 0.193.
- **A pose that looks broken** after another tool changed the skeleton:
  **⚙ → Repair → Fix pose**, or switch the character off and on.
- **The mesh engine writes only its own copy** of a body or garment mesh,
  never a mesh that other characters may draw too. If another tool keeps
  putting the shared mesh back, or swaps in a mesh other characters use,
  that part's mesh physics pauses for 30 seconds and then tries again.
- **Studio Soft Body** (`KoikatsuStudioSoftBody.dll`, another soft-breast
  plugin): a character it is switched on for is left to it. Both plugins on
  one body mesh would undo each other's work, so while it has her, this
  plugin's physics stands paused for her - mesh and bones - and her settings
  are kept (a scene saved then keeps her switched on). Home says
  **Paused - Studio Soft Body has this character** and her zones turn amber.
  Disable her in Studio Soft Body's panel (F9 by default) and the physics
  here starts again by itself; characters it doesn't have work as usual
  next to hers. Nothing of Studio Soft Body is changed: this plugin only
  reads which characters it has and which body meshes are its copies. A
  mesh of this plugin's that Studio Soft Body took as the one to put back
  is kept until it lets go, and then the game's own mesh goes back in its
  place. Studio Soft Body switched on for a character this plugin is moving
  may wait for its next check (about a second) before it takes her body; if
  her breasts stay still with it, disable and enable her there once. With
  **Debug mode (log)** on, the log says when Studio Soft Body is found and
  when it takes and lets go of each character.
- **BreastPhysicsController** (`BreastPhysicsController.dll`, a plugin that
  tunes the game's own breast and butt physics per character): this plugin
  is the main one. Where it moves the breasts or the butt, the game's
  physics for that part stands still, so BreastPhysicsController's settings
  for it do nothing there. The rest shape and gravity of that part keep the
  game's own values (the ones BreastPhysicsController keeps aside while it
  is enabled), so its settings neither bend the resting breast nor restart
  its motion when you change them. The zone page says
  **BreastPhysicsController's settings wait while this is on**. Switch
  **Breasts** (or **Butt**) off here and the game's physics runs again with
  BreastPhysicsController's settings, the butt's included. Nothing of
  BreastPhysicsController is changed: this plugin only reads the game's
  values it keeps aside. With **Debug mode (log)** on, the log says when it
  is found and when it puts its own values into a character's part.
- **KKPE** (Studio posing): the values of its breast editor shape the resting
  breast here as they do in the game - **Gravity** and **Force** included -
  while the motion is this plugin's. A Timeline track on them (**Left/Right
  Boob Gravity** or **Force**) changes the resting shape as it plays; the
  breasts keep moving and taking contact. So does a track on the nipples:
  their stand is followed as it is, without building anything again.
- **FootShape** (foot shape plugin): works together. Where this plugin draws
  the body, or tights and socks that follow the soft calves, FootShape's
  sculpt goes into this plugin's copy of the mesh: the foot keeps its shape
  under the physics, and a FootShape slider shows its change at once. A
  change at the ankle, where the calves' soft flesh reaches, has the
  character's physics build itself again half a second after the slider
  stops (one short settle).
- **ClothSim**: a garment ClothSim simulates is left to it - this plugin does
  not move that garment with the flesh while it carries ClothSim's mesh.

## Troubleshooting

| Problem | What to do |
|---|---|
| **Ctrl+J does nothing** | The window opens even with nothing selected (it then asks for a character). If nothing opens, check that the DLL is in `BepInEx\plugins`, that no other plugin uses Ctrl+J (a second shortcut: `[UI] OpenShortcut`) and that no text field has the keyboard (the shortcut waits while you type). |
| **Nothing moves** | The character must be on (the pill says **ON**) and the scene must have motion. The zone must be on (pink picture) with its strength above 0; an amber picture means it is paused - the character or the zone's engine is off. |
| **Breasts or butt move twice or jerk** | Another copy of this plugin or another breast physics mod drives the same bones. Remove the other copy (see [Installation](#installation); a notice at start names `KK_MeinaJelly.dll`, `KK_MeinaForge.dll` / `MeinaForge.dll` or `KK_EverythingJelly.dll` if one is left in) or set the part to **Game**. |
| **BreastPhysicsController's sliders do nothing** | This plugin moves that character's breasts or butt, and the game's physics BreastPhysicsController tunes stands still there. To use BreastPhysicsController on her, switch **Breasts** (or **Butt**) off here; the rest of this plugin's zones keep working. |
| **Home says "Paused - Studio Soft Body has this character"** | Studio Soft Body is switched on for her, so this plugin stands aside (see *Studio Soft Body* in [Tips and limits](#tips-and-limits)). To have this plugin's physics on her, disable her in Studio Soft Body's panel (F9 by default); her settings here are kept. |
| **Home says "Mesh physics stopped after an error"** | A worker job of the mesh engine stopped answering, so the mesh physics stopped for every character; the characters themselves stay on and keep their settings. **Turn on** starts it again. If it comes back, switch on **⚙ → Log → Debug mode (log)**, reproduce it and send `BepInEx\LogOutput.log` (the line "worker thread not responding"). |
| **Skin shows through clothes** | The Clothes page → **Through the body**: raise **Offset** (2–3 mm is usually enough); tight clothes sinking in → **Inside up to**; a loose top or skirt → **Held up to** and **⚙ → Extras → Clothes reach**. Skirts need **Skirts follow** on; sleeves follow only when the arm parts run on the mesh. Still through at a very high strength: lower that zone's strength or its **Reach**. |
| **One garment does not follow the flesh while the others do** | Its mod was made with **Read/Write Enabled** off on the mesh, so its points are closed to plugins. In Koikatsu Sunshine the plugin reads such a mesh all the same. In Koikatsu it cannot: the garment stays as the game draws it, and the log (Debug mode) names it. The mod's author can switch **Read/Write Enabled** on in the mesh's import settings in Unity. |
| **A hand or another body sinks into the flesh with Contact on** | For breasts, butt, thighs and belly switch on the zone's **Soft contact** (the Contact page): its skin then lies on the body itself. For the bone zones, raise **Thickness** in the Contact page's Fine tuning (the game's colliders are thinner than the body you see; 5–10 mm is a good start). Bodies pressed hard together pass through: raise **Passes through at**. Clipping only on quick touches: raise **Follows a hand**. These act on the breasts too; for them also **Starts at** above 0 (the breast starts to give way before the hand arrives). The flesh takes a hand in instead of being pressed by it (butt, thighs, belly): check the scene's Contact page - **Passes through at** near 2 cm lets a hand sink through from 1.4 cm, **Moves as a whole** 0 leaves only the skin's imprint around the hand, **Follows a hand** 0.25 is the slowest; standard is 7 cm, 1, 1. These are kept in the scene. |
| **A pressed breast moves too much and stays round, like a ball** | The Contact page's **Breasts**: raise **Dents before it moves** (the skin dents deeper before the breast moves) and **Flattens** (the far side moves less, the flesh comes out around the hand); each character's **Touch → Moves away** lower moves it less still. The dent's rise around the hand is **Touch → Bulge**. |
| **Contact is a beat behind a moving hand** (fine frame by frame, behind while the animation plays) | The flesh follows a moving body at **Follows a hand**'s rate and comes back at **Spring back**'s rate (the Contact page): raise them. The mesh flesh is shown one frame after the body - its work runs on worker threads while the frame goes on; **Same frame** on the Contact page shows a touched character in the same frame, at some frame rate while the touch moves the flesh. On the breasts, **Grip lets go** (Breasts page → **Touch**) lower keeps the dragged skin closer to the hand. On the breasts these act too - **Follows a hand** on how fast the whole breast gets out of the way - and **Starts at** above 0 (up to +30 mm) has them give way before the hand arrives; per character **Moves away** (**Touch**) higher pushes the whole breast aside sooner. |
| **The breasts stand still while a Timeline plays** (or a hand goes through them while it plays and not frame by frame) | A track on the breasts' game values (KKPE's breast **Gravity** / **Force**, a DynamicBone's values) or on the nipples changes only their resting shape: the motion and the contact keep going. If they still stand still, switch on **⚙ → Log → Debug mode (log)**, play the Timeline, stop it and send `BepInEx\LogOutput.log`: the `[SoftBody][Timeline]` lines (at start, every 2 s while it plays, at stop) say per part whether it is awake or resting, what woke it, how fast it moves, what drives it, how far it swings (and how much of its room that is), how much a strong motion braces it and how often it started again, and for the bone zones how far each swings and how much its ceiling scaled the swing down; a line "the breasts started again … times" says what starts them over. |
| **The butt goes stiff while a Timeline plays, or the body hitches when it stops** | An animation's small loop seam is never taken for a "teleport" that sets the butt back to rest, at any frame rate, and a squash another plugin plays on the butt's shape bones (a few %) is followed every frame; the soft parts are built again only for a real shape edit. If it still happens, switch on **⚙ → Log → Debug mode (log)**, play and stop the Timeline and send `BepInEx\LogOutput.log`: look for "teleport detected" and "the body's shape bones changed". |
| **The flesh moves much less while a Timeline or a motion plugin (VMD) plays than with the game's own animation** | The bone zones take the body's pose at the rate it changes: a pose another plugin moves 30 or 60 times a second while the game draws more frames is taken as one motion at that rate, not as a jolt and a stop every few frames, which the bones' limit on sudden speed-ups (25 m/s², the hardest landing) would cut. If it still looks weak, switch on **⚙ → Log → Debug mode (log)**, play it for 10 s and send `BepInEx\LogOutput.log`: the line "pose samples: …" says how often the pose moves and how often that limit cut a bone's speed-up. |
| **Thighs swing too far on a hard shake** | Lower the **Thighs** strength or their **Reach**; **Realistic** is firmer and settles in a few swings. |
| **A part at its top strength shows no more motion, or its flesh trembles on a hard motion** | Every part's skin has a ceiling: **Reach** on the butt, thighs, calves, arms and belly (carried further by the part's strength above 100 %), the hard limit (Max offset and the zone's own absolute limit) on the bone zones, which a strength above 100 % carries on (not on the flesh round the joints). Up to 100 % a bone zone at its hard limit shows no more with more strength; above 100 % every percent adds, each less than the one before. Flesh that trembles is thrown to its ceiling and back harder than a frame can show: lower the part's strength, or its **Reach**, until the swing is smooth. The breasts move with this plugin only where they are switched on for the character: switched off, the game's own breast bones move them and no slider here reaches them. With **⚙ → Log → Debug mode (log)** on, the `[SoftBody][Timeline]` lines in `BepInEx\LogOutput.log` give each part's swing while a Timeline plays and say when the breasts are off. |
| **A zone keeps wobbling too long** | Its **Wobble** slider: lower = calms sooner. |
| **A Pregnancy+ belly** | Works together: the Pregnancy+ belly stays drawn and the soft belly is built on it. After you change its size or shape, the character's physics builds itself again on the new belly half a second after the slider stops (one short settle). |
| **FootShape's foot shape** | Works together: the sculpt stays under the physics (see *FootShape* in [Tips and limits](#tips-and-limits)). |
| **A character stays deformed or a pose looks broken** (after an uncensor, a body swap or another tool changed the skeleton) | **⚙ → Repair → Find bones**, then **Fix pose**. Switching the character off and on also helps. **Pause 10 s** stops the bone physics while you pose. |
| **Face zones don't move on some heads** | Many headmods hang the face mesh on two root bones only, so the face zones have nothing to move there (see *Headmods* above). The pupils work on every head. |
| **Back, neck, face or other bone zones barely move** (in the main game also belly and pelvis) | In `isvrat.kk.bellythighphysics.cfg`, `[Advanced] Axis limit X / Y / Z` should be 10 and `Max offset` 0.193 (with the game closed), or use the **def** buttons next to these sliders in the main game's simple window (its general settings). |
| **Low FPS** | **⚙ → Performance → Speed**: Balanced or Fast. Clothed characters: **⚙ → Extras → Clothes reach** near its standard 7 cm (13–25 cm cost about 3 times as much every frame). While a touch moves the flesh: the Contact page's **Same frame** off (the frame then does not wait for the touched flesh; a touch that stands still costs nothing either way). To report it, switch on **⚙ → Log → Debug mode (log)** and send the line "frame cost 10-20 s after the build" from `BepInEx\LogOutput.log` (20 s after a character is switched on). |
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
  `isvrat.kk.bellythighphysics` (bones and the scene's block). Scenes with
  EverythingJelly's bone data load with their settings.
- **Self-test.** Only with **Debug mode (log)** on: set
  `[SoftBody - Diagnostics] SelfTestCmd` from a tool that sets plugin config
  (the entry is not shown in the settings window and empties itself after
  each command; with the log off a command does nothing). Commands are
  separated by `;`:
  - `state`;
  - `report N` (mesh and bone motion, faceting, swing rate, pupil, the
    thigh's motion by height band, each engine's cost per frame, and a
    zigzag count: frames in which a part or a bone zone flickered);
  - after a report: `dumptrace bust|butt|thigh` (one bone's offset frame by
    frame; `tracebone NAME` first, then `dumptrace b`, for any other bone)
    and `dumpmesh Lower_L NAME` (every thigh vertex's motion, as CSV);
    `zonebones Z` (a zone's bones and how far each is drawn);
  - `level L`, `gain Z V`, `zone Z on|off`, `master on|off`;
  - a mesh part's values: `meshget R [filter]` / `meshset R Key Name V`
    (R: 0 breasts, 1 butt, 2 thighs, 3 calves, 4 upper arms, 5 forearms,
    6 belly; the key as it is saved, e.g. `Tissue Softness`); a bone zone's:
    `boneget Z [key]` / `boneset Z key V`;
  - a lattice part's state: `latnoise [PART]` (its fastest nodes right now),
    `latceil [PART]` (its skin ceiling, its growth above 100 %, its
    inward share, scale,
    swing envelope and raw field by section), `latround [PART]` (the
    rounding of its drawn field: what the skin shows of a node's move, the
    nodes a touch drives, and last frame's bends past the rounding's start
    (a node counts once round its ring and once along the limb), the
    most bent of them and the passes run; then the widest shift of a whole section across its bone, as
    a share of the section's radius, its ring, and what it is drawn
    at - last frame, and at its widest since the last report), `latdrive PART [N]` (N
    frames of its drive - frame time,
    substep length and count, largest node acceleration, fastest node - as
    CSV), `latdump [PART]` (every node: layer, room, cap,
    displacement, softness, speed, load - as CSV), `latwave PART NODE [S]`
    (one node at every phase of S substeps - as CSV); `tune KEY V` (lathz,
    latiter, volhz, latgain, latgrav, latover, latcap, latreach,
    lattop, latlock, foldguard, skinunder, bonepast, skinin, roundtop,
    roundpasses, roundfrom, roundtouch, sectionknee, sectionpow,
    alongpush, jointpast, boostthigh, boostbutt, boostcalf, boostuparm,
    boostfore, boostbelly, musbelly, muscmob: the
    lattices' rates and scales, the skin's fold guard and its hold under the
    garments, the power a bone zone's ceiling goes on by past its hard
    limit, the share of a limb's thickness its skin may swing in by, the
    most of a breast's amount every point takes alike, the rounding's
    passes, the bend it starts at (in full from three times that) and
    whether a touched node keeps its dent, how far a whole section swings
    off its bone freely (a share of its radius, 0 = no hold) and the power
    it goes on by past that, the share of the body's push a limb's flesh
    takes along its bone, the power a joint's swing ceiling rises by above
    100 %, a region's base at 100 % (thigh, butt, calf, upper arm, forearm,
    belly), the mobility of a muscle's belly and of the muscle layer under
    the fat (a rebuild), until the game
    closes);
  - a garment's follow: `clothrow GARMENT V [V…]` (a garment vertex: its
    move, its row's share of the follow, its gap to the skin, the body
    field, what riding its skin adds, and the skin vertices it is bound to
    with their own moves) and `skinheld` (each worn garment: how many skin
    vertices it holds under it, by body part);
  - `contact on|off` and `soft mune|siri|thigh|belly on|off` (Contact and a
    zone's Soft contact, every character);
  - `window list|settings|close`;
  - `pupil X Y [S]` (hold the pupils' size change along X and Y, -0.7 … 2.7,
    for S seconds);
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
