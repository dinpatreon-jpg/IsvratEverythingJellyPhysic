# IsvratEverythingJellyPhysic 2.0.0 — tutorial

This tutorial takes you from installing the plugin to a scene where every
character moves the way you want. Each part is short; skip to what you need.
The full reference for every control is in [README.md](README.md).

1. [Install](#1-install)
2. [Your first soft character](#2-your-first-soft-character)
3. [The window in one minute](#3-the-window-in-one-minute)
4. [Less or more motion](#4-less-or-more-motion)
5. [Physics modes: breasts, butt, thighs](#5-physics-modes-breasts-butt-thighs)
6. [Breasts and butt: plugin or game](#6-breasts-and-butt-plugin-or-game)
7. [Legs and arms: one mode](#7-legs-and-arms-one-mode)
8. [Fine-tuning a zone](#8-fine-tuning-a-zone)
9. [Clothes and accessories](#9-clothes-and-accessories)
10. [Contact: bodies and hands press the flesh](#10-contact-bodies-and-hands-press-the-flesh)
11. [Several characters and FPS](#11-several-characters-and-fps)
12. [The same look on everyone](#12-the-same-look-on-everyone)
13. [Saving and sharing](#13-saving-and-sharing)
14. [Outside Studio](#14-outside-studio)
15. [Troubleshooting](#15-troubleshooting)

---

## 1. Install

You need Koikatsu or Koikatsu Sunshine with Studio and a normal mod setup
(HF Patch or BetterRepack): BepInEx 5, KKAPI (KKSAPI in Koikatsu Sunshine) and
BepisPlugins.

1. **Close the game.**
2. From the archive for your game, copy the DLL into the `BepInEx\plugins`
   folder of the game. That one file is the whole plugin.
   - Koikatsu: `IsvratEverythingJellyPhysic_KK_2.0.0.zip`,
     `BepInEx\plugins\KK_IsvratEverythingJellyPhysic_2.0.0.dll`;
   - Koikatsu Sunshine: `IsvratEverythingJellyPhysic_KKS_2.0.0.zip`,
     `BepInEx\plugins\KKS_IsvratEverythingJellyPhysic_2.0.0.dll`.
3. **Keep only one copy.** If any of these are in `BepInEx\plugins`, delete
   them: any other `KK_IsvratEverythingJellyPhysic_*.dll` or
   `KKS_IsvratEverythingJellyPhysic_*.dll` than the one you just copied, the
   folders `IsvratEverythingJellyPhysic` and
   `KK_IsvratEverythingJellyPhysic`, and the files `KK_MeinaJelly.dll`,
   `KK_MeinaForge.dll`, `MeinaForge.dll`, `KK_EverythingJelly.dll` and any
   loose `MFNative.dll`. Two copies of the plugin on one skeleton fight each
   other.
4. Start Studio.

To check that it loaded, open a scene with a character, select the character
and press **Ctrl+J**: the plugin's window opens.

To uninstall, delete the DLL (`KK_IsvratEverythingJellyPhysic_2.0.0.dll` or
`KKS_IsvratEverythingJellyPhysic_2.0.0.dll`). Scenes keep their saved data
and load fine without the plugin; the characters simply don't jiggle.

## 2. Your first soft character

1. **Load a scene where a character moves**: an animation, a pose sequence or
   a timeline. Soft flesh only shows when the body moves.
2. **Select the character** in Studio's **Workspace**.
3. Press **Ctrl+J**. The window shows "Physics is off for this character".
4. Click **Turn on** (or the **OFF** pill at the top right, which turns into
   **ON**).

That's it: breasts, butt, thighs, calves, arms and belly now sway as flesh,
and the smaller zones (back, face, neck, joints, fingers, pupils and more)
follow the motion with a little lag and bounce.

Physics is **off for every character by default** and you switch it on per
character. A character the plugin is off for gets no write of any kind.
Nothing is written into character cards, and a character you never switched
on leaves no data in the scene.

Every zone starts at the **standard**, which is strong on purpose: it is
easier to turn down what moves too much than to hunt for motion that isn't
there. The next part shows how to turn it down.

## 3. The window in one minute

The window always works on the character selected in the Workspace. It has
four views:

- **Home** — the character's **Strength** and a tile for every zone, grouped
  into areas (Head, Torso, Arms, Legs, Other).
- **A zone** — click a zone's *name* to open it: its engine, strength,
  physics mode and sliders.
- **Contact** — the **Contact** tile in the Other area opens it
  ([part 10](#10-contact-bodies-and-hands-press-the-flesh)).
- **⚙ Settings** — the gear at the top: breasts and butt (plugin or game),
  extras (Skirts follow, Accessories follow, Swing under IK, Clothes reach),
  performance, scene, window, log and repair.

The header has **‹** (back to Home), the **ON / OFF** pill for this
character, **⚙** and **✕** (close; Ctrl+J opens it again).

A zone tile has three parts:

| Part | Click it to |
|---|---|
| **Picture** | switch the zone on or off. Pink = on, grey = off, amber = on but paused (the character or the zone's engine is off, or Studio Soft Body has the character). |
| **Name** | open the zone. |
| **Bar** | set the zone's own strength (0–200 %). |

The small mark on a tile says which engine drives it: a **peach grid** is the
mesh engine, a **lilac bone** is the bone engine.

Two habits that save time: **hover** any control for a short explanation, and
**double-click** any slider to put it back to its standard value
(**Shift+drag** moves a slider in fine steps).

## 4. Less or more motion

Work from coarse to fine:

1. **Strength** on Home scales everything on this character (100 % = the
   standard). The round arrow next to it goes back to 100 %.
2. A **zone's bar** scales just that zone, on top of Strength. Strength x a
   zone's bar stops at 200 %: past that, the bar's % turns grey and its tip
   says why. In Studio the **Pelvis** bar sets the belly's strength (on the
   mesh they are one flesh ring).
3. An **area switch** (Head, Torso, Arms, Legs, Other) turns a whole area on
   or off at once; the zones keep their settings. "2 of 5 on" counts the
   zones that are on.
4. A **zone's picture** turns that one zone off.

**Back to default** under Strength (two clicks on the same character) puts
this character back to what a newly added one gets: every zone's sliders,
mode, strength and switch, and its Soft contact. Its physics stays on. Other
characters and the scene-wide settings (the Contact sliders, Clothes,
Performance, Window) stay as they are.

Strength stops at 200 %. 100 % is already the full standard motion (the
thighs, the butt, the belly and the upper arms carry a stronger base of
their own); above it every percent adds a little less than the one before,
so even 200 % stays round, with the limbs straight on their bones. A zone
(or a whole character) at 0 % is not computed at all: breasts and butt then
go back to the game's own physics.

## 5. Physics modes: breasts, butt, thighs

Open **Breasts**, **Butt** or **Thighs** (click the name on its tile). Under
**Physics mode** pick one. Each mode is its own physics, not a slider preset:

| Mode | Feel |
|---|---|
| **Soft** | On the breasts: soft, heavy flesh — slow, wide swings that ring out long, and it changes its shape as it moves. Butt and thighs: soft and loose, waves run through them; the widest swing. |
| **Standard** | The default. On the breasts: a heavy swing in firmer flesh that keeps its rounded shape. |
| **Realistic** | On the breasts: the strongest — heavy flesh that answers a move at once, swings furthest, squeezes and stretches, then settles in one or two swings. Butt and thighs: firm, settle fast. |
| **Game** | This part switched off: the game's own physics is back for breasts and butt (thighs simply don't move). |

A mode acts at once in both engines of the part. **Your sliders stay**:
switching modes, Game and back included, never moves them. Each mode has
its own slider defaults - the button under the sliders (**Sliders to Soft /
Standard / Realistic defaults**) brings all of them back, a double-click
one slider.

## 6. Breasts and butt: plugin or game

The game has its own jiggle for breasts and butt (DynamicBone). Two engines on
the same flesh fight each other, so only one moves a part at a time.

- **⚙ → Breasts and butt - plugin or game**: **Breasts** and **Butt** on =
  this plugin moves them, and the game's physics for that part is paused for
  this character. Off = the plugin leaves them alone and the game's physics
  works as without the plugin.
- The same switch is the picture on the zone's tile, and the mode **Game**.

Keep a part on the game's physics if you like the game's own look, or when
another mod drives those bones.

**Studio Soft Body** is left the characters it is switched on for: while it
has one, this plugin's physics stands paused for her (Home says **Paused -
Studio Soft Body has this character**), her settings kept. Disable her in
Studio Soft Body's panel (F9 by default) and the physics here starts again
by itself.

**BreastPhysicsController** tunes the game's own breast and butt physics.
Where this plugin moves the breasts or the butt, that physics stands still,
so BreastPhysicsController's settings wait (the zone page says so) and the
resting shape keeps the game's values. Switch **Breasts** or **Butt** off
here to have the game's physics with BreastPhysicsController's settings.

**KKPE**'s breast editor shapes the resting breast here as in the game,
its **Gravity** and **Force** included; the motion is this plugin's. A
Timeline track on them changes the resting shape as it plays, and the
breasts keep moving.

**FootShape** works together: its foot sculpt goes into this plugin's copy
of the body (and of tights or socks that follow the calves), so the foot
keeps its shape under the physics. A change at the ankle has the physics
build itself again half a second after the slider stops.

**ClothSim**: a garment it simulates is left to it.

## 7. Legs and arms: one mode

**Thighs**, **Calves**, **Upper arms** and **Forearms** work like breasts and
butt: one mode, no engine choice. The mesh simulates the flesh as a soft
lattice around the bone - it has volume, clothes follow it, and the thighs
take **Soft contact** (calves and arms take no contact) - and the joint zones
(**Hips**, **Knees**, **Shoulders**, **Elbows**) swing the limb itself.
Together they give the whole limb's swing and its flesh. Only if the mesh
engine is not running at all do these parts run on bones.

The flesh moves most in the middle of a limb and is held at the joints. A
thigh moves in full down to about 70 % of its length and calms to still at
the knee. At its top, behind and at the sides, the fold under the butt moves
with the cheek and the thigh; in front the groin's crease is held, and the
floor of the cleft and the perineum stay held like the crotch.

## 8. Fine-tuning a zone

Open a zone. Under **How it moves** are the sliders of the engine that drives
it. The most useful ones:

| Slider | What it does |
|---|---|
| **Speed** | How fast the flesh swings back and forth. |
| **Wobble** | How long it keeps wobbling after the body stops. |
| **Softness** (mesh) | Soft flesh changes shape as it swings, firm flesh moves as one piece. |
| **Up and down / Side to side / Front and back** | How freely the flesh gives way in that direction (50 = normal). |
| **One piece** | How much the zone's bones move together. |
| **Settles with gravity** | How far the flesh shifts toward the ground when the body leans or lies down. |
| **Landing kick** | A downward kick when a fall stops suddenly (landings, stomps, jumps). |

The mesh breasts also have **Keep shape**, **Squeeze into chest** and
**Sideways push**. Every mesh lattice (butt, thighs, calves, upper arms,
forearms, belly) has **Reach** and **Smooth skin**, the butt also **Pressed
in**. The **Fingers** have **Anatomy stop** (how firmly they are kept from
bending backwards). The **Pupil** zone has **Squeeze**, **Bulge**, **Squeeze
by** and **Jelly**; with **Squeeze by** on speed, the pupils' squeeze and
bulge also follow Home **Strength** (on lag, Strength reaches them through
the eyes' own motion).

A slider that differs from the standard (on breasts, butt and thighs: the
current mode's default) turns **pink**; the small tick on its track is that
value. Every change shows at once, even during an
animation. **Back to Standard** (on breasts, butt and thighs **Sliders to ...
defaults**, the current mode's) resets every slider of the zone and keeps its
strength; the **Touch** has its own button.

## 9. Clothes and accessories

Clothes follow the soft flesh by themselves. Breast garments, skirts,
everything on the butt and legs (tights, socks, shorts, panties, trousers)
and sleeves are bound to the skin under them, so layers stay in order
(tights stay under shorts) and the skin is kept under the cloth at any
strength. That hold spreads over two rings of the body mesh around a
garment, so no crease shows along its edge. Sleeves follow the arm's flesh
(**Upper arms** / **Forearms**).

The switches are in **⚙ → Extras**:

| Switch | What it does |
|---|---|
| **Skirts follow** | Skirts and other hanging garments move with the butt and thighs, so the flesh doesn't pass through them. Every character is built again after a change. |
| **Accessories follow** | Bracelets, armbands, garters and anklets ride the flesh of the arm or leg they sit on. |
| **Clothes reach** (slider, 2–25 cm) | How far from the soft flesh a garment still moves with it. Larger = fewer clip-throughs on loose garments (a skirt, a loose dress) and more work every frame (from 13 cm on about 3 times the standard 7 cm); the characters rebuild when you let go of the slider. Only clothes - contact has its own settings ([part 10](#10-contact-bodies-and-hands-press-the-flesh)). |

**Skin still shows through a garment?** Open the **Clothes** zone (click its
name). Under its sliders is **Through the body** - how garments keep off the
moving flesh, for every character:

| Slider | Standard | Use it when |
|---|---|---|
| **Offset** | 0 mm | Skin shows through tights, shorts or a jacket under strong shaking - try this first. The gap fades in with the motion, so a still body keeps the game's exact fit. |
| **Gap kept** | 90 % | The flesh comes too close before the garment gives way: raise it toward 100 %. |
| **Room on a swing** | 2 mm | Patches of skin come through a looser garment at the top of a swing. |
| **Room per swing** | 5 % | The same, growing with the size of the swing. |
| **Held up to** | 3 cm | A loose top or a skirt lets the flesh through (works within **Clothes reach**). |
| **Inside up to** | 1 cm | Tight clothes (tights, a tight waistband) sink into the moving flesh. |

**Back to the standard fit** puts all six back. They are saved in the config,
not in the scene.

What isn't covered: parts of a garment farther than *Held up to* from the
skin (a skirt's hem, a loose coat) hang free, and garment points right at the
edge of a simulated part may lag a little. If flesh still comes through at
very high strength, lower that zone's strength or its **Reach**.

## 10. Contact: bodies and hands press the flesh

Contact is **off by default**. It has its own page: **Home → Other →
Contact** - the tile's picture is the switch, its name opens the page
(every character; saved with the scene).

| Switch | What it does |
|---|---|
| **Contact** | The master switch for both engines: bodies press into each other's flesh - other characters, the character's own hands and arms on its own thighs, butt and belly, its own hands and thighs on its own breasts, and the scene's objects. |
| **Soft contact: breasts / butt / thighs / belly** | For this character, that mesh zone feels the touching body's real surface: fingers sink in as fingers, the flesh around the touch bends away with it and springs back when the body leaves. Off: that zone takes no contact. |
| **Same frame** | A touched character's mesh flesh is shown in the frame the body is there, not one frame later. Costs frame rate while a touch moves the flesh, nothing while it stands still; a character whose flesh takes longer than about 8 ms a frame is shown a frame later anyway, so a heavy touch doesn't hold up the frame (every character; kept in the config, not in the scene). |

Contact on its own is cheap; each **Soft contact** switch costs frame time.
With Contact off, nothing presses anything.

**A body still sinks into the flesh?** For breasts, butt, thighs and belly,
switch on that zone's **Soft contact**. The bone zones are pressed by the
game's own collider capsules of each character, which are often thinner
than the body you see: for them raise **Thickness** (Fine tuning - bone
zones).

Under the switches the page has the sliders. They are one setting for the
whole scene: every character uses them. A slider for the breasts or the
butt, thighs and belly acts only on a part whose **Soft contact** is on.
Rest the mouse on a slider: a short note beside the pointer tells what it
does and which parts it acts on. They come in four groups by the parts they
act on; the rarer ones are folded under **Fine tuning**.

**All parts**:

| Slider | Standard | Use it when |
|---|---|---|
| **Passes through at** | 7 cm | Bodies pressed hard together, or a hand pushed into a breast, pass through the flesh: raise it. Bodies that overlap a lot bend the flesh too much: lower it. |
| **Follows a hand** | x1 | The flesh clips on quick touches, or keeps a beat behind a moving hand: raise it (very high can make it twitch). On the breasts it is how fast the whole breast gets out of the way. |

**Breasts**:

| Slider | Standard | Use it when |
|---|---|---|
| **Dents before it moves** | 10 mm | A pressed breast slides away too soon and stays round: raise it (the skin dents deeper first). A hard press sinks into the skin: lower it a little. |
| **Flattens** | 50 % | A pressed breast moves as one round piece: raise it (the far side moves less, the flesh comes out around the hand). It squashes too much: lower it; 0 = it moves as one piece. |
| **Dent width** | x1 | A hard press leaves a narrow pit with creases around it: raise it (wider makes one smooth hollow). A fingertip should leave a sharper dent: lower it. |
| **Calm after a touch** | 0.08 | The breast bounces too long after a body lets it go: raise it (0.3 about three swings, 0.6 one). **Bounce** 0 sends it straight back whatever this says. |

**Butt, thighs, belly**:

| Slider | Standard | Use it when |
|---|---|---|
| **Bone guard** | 100 % | A strong touch folds a thigh, drags it off its bone or pushes the belly through to the back, or a body standing inside another sets the thighs and belly shaking: keep it high; lower it to let a touch go deeper and further. It holds only what a touch adds, never the swing. |
| **Swings back at** | 2.5 Hz | The butt, thighs or belly come back too lively or too slow after a touch: lower it, or raise it for a snappier return. Their dent comes back at this pace x **Spring back**. |
| **Calm after a touch** | 0.25 | More jelly: lower it. They wobble too long: raise it (0.45 = once past the rest and back). |

**Breasts, butt, thighs, belly**:

| Slider | Standard | Use it when |
|---|---|---|
| **Moves as a whole** | x1 | The flesh should only dent under a touch, not bend away around it: lower it (0 = the dent only). A breast should be pushed aside harder: raise it. |
| **Spring back** | x1 | The flesh stays dented a moment after a hand pulls away: raise it; it should stay dented longer: lower it. |
| **Bounce** | 0.4 | The flesh should come straight back after a touch: lower it. It should wobble back like jelly: raise it. On the breasts it also sets how much the whole breast swings back. |

**Back to the standard contact** puts every slider of the page back, Fine
tuning's too; a double-click puts one slider back. Each soft zone's own page
adds its **Touch** on top, for this character.

**Fine tuning** (the button under the groups; it tells how many of its
sliders differ from their standard). The standard values suit most scenes.
**Starts at** moves where the flesh starts to give way (all parts).

For a hard or a fast press on a breast:

| Slider | Standard | Use it when |
|---|---|---|
| **Side slip** | 8 mm | The skin creases or bunches beside a body pressed in hard: lower it. The body sinks in where the skin could still wrap around it: raise it. |
| **Deep follow** | 50 % | An arm or a thick object pressed in from the front or from below sinks in: raise it (a press near the chest stretches the skin there more). |
| **Moves up to** | 50 % | The whole breast should move further out of a hard press before it dents: raise it. |
| **Root gives** | 50 % | A press from above or the side sinks into the breast's root: raise it a little (too high bunches the skin at the root). |
| **Keeps up within** | 6 mm | A fast hand still sinks into the skin before the breast moves: lower it. The breast jerks away from a quick press: raise it. |
| **Thrown up to** | 5 mm | A slap throws the breast too far past the hand: lower it; 0 stops it with the hand. |

For the butt, thighs and belly: **Bend reach** (how far around the touch
the flesh bends) and **Bulge** (how much of the pressed-in flesh comes up
around it, x each part's **Touch → Bulge**: their product counts one to one
up to about 1, then softly towards 2; the breasts have only their **Touch →
Bulge**), and for a hard or a fast press:

| Slider | Standard | Use it when |
|---|---|---|
| **Finds a fast hand** | 3 cm | A fast hand falls into the flesh instead of pushing it: raise it. The flesh catches a limb standing in it from the far side: lower it. |
| **Bend follows at** | 40 /s | A quick press sinks in before the flesh moves: raise it. The flesh jerks: lower it. |
| **Holds after a touch** | 0.1 s | A resting hand makes the flesh flicker: raise it. The flesh stays bent after a fast swipe: lower it. |
| **Deep dent comes back** | 2 cm | A deep dent jumps back when the hand slips out: raise it. |
| **Pressed in up to** | 55 % | A thigh looks broken under a hard press: make it shallower. |
| **Dragged aside up to** | 60 % | The skin slides or tears under a sideways press: lower it. |
| **Pass-through scale** | x1 | A hard press sinks through the butt, thighs or belly too soon: raise it. Bodies standing in each other fight: lower it. |

For the bone zones: **Thickness** (a hand or a leg sinks into a bone zone's
flesh before it dents it), **Lets go over** (raise it a little to take the
jump out of a hand sinking past its middle or leaving), **Gives way per
step** (raise it when a fast hand sinks in) and **Carries speed** (lower it
when a slap flings the flesh).

**How the breast takes a hand** is on the Breasts page under its sliders,
**Touch** (this character, mesh breasts with Soft contact): **Moves away**
(the whole breast pushed aside, or a deeper dent: at the standard 68 a palm,
an arm or an object mostly moves the breast out from under it, a fingertip
mostly dents it), **Dent up to**,
**Bulge** (the rise around the dent), **Grip** (the skin dragged along by a moving hand), **Grip lets
go** and **Between fingers**. The Butt, Thighs and Belly pages have the same
**Touch** for their flesh: **Moves away** (how much it moves aside as a
whole), **Bulge**, **Grip** and **Grip lets go** - a hand sliding over the
butt drags its skin along as on the breasts.

## 11. Several characters and FPS

**⚙ → Performance → Speed** sets how much work the mesh flesh does, for every
character:

| Speed | Use it for |
|---|---|
| **Quality** | One or two characters, close-ups, renders: every part at its full rate, every frame. |
| **Balanced** (default) | Most scenes: about a third of Quality's cost. |
| **Fast** | Crowded scenes: about a tenth of the cost, with the least detail. |

Under it, **Now** shows the frame rate and what the selected character costs
this frame — switch the speed and watch it change.

On **Balanced** and **Fast** the flesh of a character that is not in a
close-up (its body smaller than the view's height) is solved every 2nd
frame; in a close-up, while it is touched and while a video records, every
frame.

The speed changes the cost and the detail of the motion, not its timing: the
flesh moves on the game's clock, so a scene plays alike at 30, 60 or
144 fps, in every speed and in a recorded video. A Timeline loop, scrub or
pause doesn't break it.

**Recording a video** (VideoExport, with or without Timeline): just record.
While a recorder captures frame by frame, the plugin solves every character
in every frame and shows it in that frame, so the video shows the motion you
see live, however slowly the frames are saved. **Quality** is worth it for
the final video: there it costs only rendering time.

The plugin also saves work by itself: characters share one thread budget,
the flesh of a character off screen is not simulated, and flesh that has
settled on a still body rests until something moves.

More tips for heavy scenes:

- Switch off **Thighs**, **Calves**, **Upper arms** and **Forearms** of
  background characters.
- Switch off the zones you don't see (an area switch is quickest).
- Keep **Contact** off unless the scene needs it.

## 12. The same look on everyone

Set up one character the way you like, then click **⚙ → Scene → Apply this
character to everyone** - twice: the first click says how many characters it
will change, the second (within 4 s, with the same character selected)
copies. Every other character whose physics is on gets this one's zone
settings and physics modes, strengths, zone switches, **Soft contact**
switches and **Touch**; a character whose physics is off stays as it is.
Each character keeps its own breast shape. Soft contact costs frame time on
every character it is copied to.

## 13. Saving and sharing

Save the scene as usual: everything is stored in it.

- **In each character** (in the scene; nothing goes into cards and a card's
  data is not read): the power switch, every zone's settings, strengths and
  switches, the physics modes, the **Soft contact** switches and the
  **Touch**. A character swapped for another card (Studio's **Change
  character**) keeps its settings; a character placed into a scene starts
  from the standard.
- **In the scene**: the extras (Contact, Skirts follow, Accessories follow,
  Swing under IK, Clothes reach and the Contact page's sliders). They hold
  only while that scene is open: your own settings come back when the scene
  is cleared, when a scene without them loads, and when the game closes; the
  config file keeps yours all along. Importing a scene doesn't change them.
  The bone engine's own settings (Max offset, axis limits, gravity) are
  never taken from a scene.
- **In the config** (`BepInEx\config\isvrat.kk.isvrateverythingjellyphysic.cfg`):
  the performance speed, **Same frame**, the window's size, the log switch
  and the Clothes page's **Through the body**. Change a `.cfg` only while
  the game is closed. Entries the plugin doesn't use are taken out of both
  of its `.cfg` files at start.

A scene saved with the plugin opens fine for someone who doesn't have it —
their characters just don't jiggle. A character you never switched on
carries no plugin data at all.

## 14. Outside Studio

In the main game (outside Studio) only the bone zones run, and every
character starts with them on (`[General] Enable on characters by default`
in `isvrat.kk.bellythighphysics.cfg`). **Ctrl+J** opens a
simple window there with the bone zones and their presets; its presets are
saved in `UserData\IsvratEverythingJellyPhysic\Jelly`. A preset keeps every
zone's settings, strengths and physics modes; loading it doesn't switch the
character on or off. To delete a preset, click **X**, then **Sure?**.

## 15. Troubleshooting

**Ctrl+J does nothing.** The window opens even with nothing selected (it then
asks for a character). In Studio, Ctrl+J waits while a text field has the
keyboard: click outside the field first. If nothing opens, check that the
DLL is in `BepInEx\plugins` and that no other plugin uses Ctrl+J (a second
shortcut can be set in the config: `[UI] OpenShortcut`).

**Nothing moves.** The character must be switched on (the pill says **ON**)
and the scene must have motion. Check that the zone is on (pink picture) and
its strength isn't 0. An amber picture means the zone is paused: the
character or the zone's engine is off, or Studio Soft Body has the character
(Home says so). If Home says **Mesh physics stopped after an error**, click
**Turn on** to start it again; to report it, switch on **Debug mode (log)**,
reproduce it and send the log.

**BreastPhysicsController's sliders do nothing.** This plugin moves that
character's breasts or butt. Switch **Breasts** or **Butt** off here to use
BreastPhysicsController on her; the other zones keep working.

**Breasts or butt move twice / jerk.** Another copy of the plugin or another
breast physics mod is driving the same bones. Remove the other copy (see
[Install](#1-install); a notice on screen at start names `KK_MeinaJelly.dll`,
`KK_MeinaForge.dll`, `MeinaForge.dll` or `KK_EverythingJelly.dll` if one is
left in) or set the part to **Game** in this plugin.

**Flesh comes through clothes.** Open the **Clothes** zone → **Through the
body** and raise **Offset** (see [part 9](#9-clothes-and-accessories)); for
tight clothes also **Inside up to**, for loose ones **Held up to** and
**Clothes reach**. Make sure **Skirts follow** is on for skirts. At a very
high strength, lower that zone's strength or its **Reach**.

**A hand or another body sinks into the flesh with Contact on.** For
breasts, butt, thighs and belly switch on the zone's **Soft contact**; for
the bone zones raise **Thickness** on the Contact page (Fine tuning); for bodies pressed
hard together also **Passes through at**, for quick touches **Follows a hand**
(see [part 10](#10-contact-bodies-and-hands-press-the-flesh)).

**Contact is a beat behind a moving hand** (fine frame by frame, behind
while the animation plays). On the Contact page raise **Follows a hand** (how
fast the flesh keeps up with the body) and **Spring back** (how fast it
comes back); **Same frame** shows a touched character's flesh in the same
frame as the body, at some frame rate while the touch moves (a touch that
stands still costs nothing). Also raise **Starts at** (Fine tuning - all
parts) above 0 (up to +30 mm: the flesh gives way before the hand arrives),
and on the breasts **Moves away** in their **Touch**.

**The breasts stand still while a Timeline plays.** A track on their game
values (KKPE's breast **Gravity** / **Force**) or on the nipples changes
only the resting shape; the motion and the contact keep going. If they still
stand still, turn on **Debug mode (log)**, play it and send the log.

**The flesh moves much less while a Timeline or VMD motion plays.** The
bones take a pose another plugin moves a few times slower than the frame
rate at its own rate, as one motion. If it still looks weak, turn on
**Debug mode (log)**, play it for 10 s and send the log (the line "pose
samples").

**Thighs swing too far on a hard shake.** Lower the **Thighs** strength or
their **Reach**; the **Realistic** mode is firmer and settles faster.

**A character stays deformed or a pose looks broken** (after an uncensor,
body swap or another tool changed the skeleton): **⚙ → Repair → Find bones**,
then **Fix pose**. Switching the character off and on also helps.
**Pause 10 s** stops the bone physics while you pose.

**Face zones don't move on some heads.** Many headmods hang the face mesh on
two root bones only, so the face zones have nothing to move there. The pupils
work on every head.

**The back or other bone zones barely move.** In
`BepInEx\config\isvrat.kk.bellythighphysics.cfg`, `[Advanced] Axis limit X /
Y / Z` should be 10 and `Max offset` 0.193 (with the game closed): every bone
zone is tuned on these values.

**Low FPS.** Try **Balanced** or **Fast** first (see
[part 11](#11-several-characters-and-fps)). To report it, switch on
**⚙ → Log → Debug mode (log)** and send the line "frame cost 10-20 s after
the build" from `BepInEx\LogOutput.log`; it appears 20 seconds after a
character is switched on and says what each part of a frame cost.

**Something looks wrong and you want to report it.** Switch on
**⚙ → Log → Debug mode (log)**, reproduce it, and send
`BepInEx\LogOutput.log`. With the switch off the plugin writes nothing to
the log.
