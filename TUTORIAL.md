# IsvratEverythingJellyPhysic — tutorial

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
   - Koikatsu: `IsvratEverythingJellyPhysic_1.0.zip`,
     `BepInEx\plugins\KK_IsvratEverythingJellyPhysic_1.0.dll`;
   - Koikatsu Sunshine: `IsvratEverythingJellyPhysic_KKS_1.0.zip`,
     `BepInEx\plugins\KKS_IsvratEverythingJellyPhysic_1.0.dll`.
3. **Keep only one copy.** If any of these are in `BepInEx\plugins`, delete
   them: the folders `IsvratEverythingJellyPhysic` and
   `KK_IsvratEverythingJellyPhysic`, and the files `KK_MeinaJelly.dll`,
   `KK_MeinaForge.dll`, `KK_EverythingJelly.dll` and any loose
   `MFNative.dll`. Two copies of the plugin on one skeleton fight each other.
4. Start Studio.

To check that it loaded, open a scene with a character, select the character
and press **Ctrl+J**: the plugin's window opens.

To uninstall, delete the DLL. Scenes keep their saved data and load fine
without the plugin; the characters simply don't jiggle.

## 2. Your first soft character

1. **Load a scene where a character moves**: an animation, a pose sequence or
   a timeline. Soft flesh only shows when the body moves.
2. **Select the character** in Studio's **Workspace**.
3. Press **Ctrl+J**. The window shows "Physics is off for this character".
4. Click **Turn on** (or the **OFF** pill at the top right, which turns into
   **ON**).

That's it: breasts, butt, thighs, calves and arms now sway as flesh, and the
smaller zones (belly, back, face, neck, joints, fingers, pupils and more)
follow the motion with a little lag and bounce.

Physics is **off for every character by default** and you switch it on per
character. A character you never switched on is not touched at all: nothing
of it is changed and nothing is written into its card or scene data.

Every zone starts at the **standard**, which is strong on purpose: it is
easier to turn down what moves too much than to hunt for motion that isn't
there. The next part shows how to turn it down.

## 3. The window in one minute

The window always works on the character selected in the Workspace. It has
three views:

- **Home** — the character's **Strength** and a tile for every zone, grouped
  into areas (Head, Face, Torso, Arms, Legs, Other).
- **A zone** — click a zone's *name* to open it: its engine, strength,
  physics mode and sliders.
- **⚙ Settings** — the gear at the top: breasts and butt (plugin or game),
  extras (contact, clothes), performance, scene and window options, repair.

The header has **‹** (back to Home), the **ON / OFF** pill for this
character, **⚙** and **✕** (close; Ctrl+J opens it again).

A zone tile has three parts:

| Part | Click it to |
|---|---|
| **Picture** | switch the zone on or off. Pink = on, grey = off, amber = on but paused (the character or the zone's engine is off). |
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
2. A **zone's bar** scales just that zone, on top of Strength.
3. An **area switch** (Head, Face, Torso, Arms, Legs, Other) turns a whole
   area on or off at once; the zones keep their settings. "2 of 5 on" counts
   the zones that are on.
4. A **zone's picture** turns that one zone off.

Need more than 200 %? **⚙ → Window → Strength up to** raises the limit of
every strength slider to 500 %. Above 200 % each zone's own ceiling still
holds the motion back, so the very top may look the same.

## 5. Physics modes: breasts, butt, thighs

Open **Breasts**, **Butt** or **Thighs** (click the name on its tile). Under
**Physics mode** pick one. Each mode is its own physics, not a slider preset:

| Mode | Feel |
|---|---|
| **Soft** | Soft, heavy flesh: swings widest and slowest, changes its shape as it moves and rings out long. |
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

## 7. Legs and arms: one mode

**Thighs**, **Calves**, **Upper arms** and **Forearms** work like breasts and
butt: one mode, no engine choice. The mesh simulates the flesh as a soft
lattice around the bone - it has volume and contact, and clothes follow it -
and the joint zones (**Hips**, **Knees & ankles**, **Shoulders**, **Elbows**)
swing the limb itself. Together they give the whole limb's swing and its
flesh. Only if the mesh engine is not running at all do these parts run on
bones.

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
**Sideways push**. The mesh butt and thighs have **Pressed in**, **Reach** and
**Smooth skin**. The **Pupil** zone has **Pulse** and **Squash**.

A slider that differs from the standard (on breasts, butt and thighs: the
current mode's default) turns **pink**; the small tick on its track is that
value. Every change shows at once, even during an
animation. **Back to Standard** (on breasts, butt and thighs **Sliders to ...
defaults**, the current mode's) resets every slider of the zone and keeps its
strength.

## 9. Clothes and accessories

Clothes follow the soft flesh by themselves. Breast garments, skirts,
everything on the butt and legs (tights, socks, shorts, panties, trousers)
and sleeves are bound to the skin under them, so layers stay in order
(tights stay under shorts) and the skin is kept under the cloth at any
strength. Sleeves follow the arm's flesh when **Upper arms** / **Forearms**
run on the mesh.

The switches are in **⚙ → Extras**:

| Switch | What it does |
|---|---|
| **Skirts follow** | Skirts and other hanging garments move with the butt and thighs, so the flesh doesn't pass through them. Characters rebuild for a second after a change. |
| **Accessories follow** | Bracelets, armbands, garters and anklets ride the flesh of the arm or leg they sit on. |
| **Clothes reach** (slider, 2–25 cm) | How far from the soft flesh a garment still moves with it. Larger = fewer clip-throughs on loose garments (a skirt, a loose dress), more work when a character is built; the characters rebuild when you let go of the slider. Only clothes - contact has its own settings ([part 10](#10-contact-bodies-and-hands-press-the-flesh)). |

**Skin still shows through a garment?** Open the **Clothes** zone (click its
name). Under its sliders is **Through the body** - how garments keep off the
moving flesh, for every character:

| Slider | Standard | Use it when |
|---|---|---|
| **Offset** | 0 mm | Skin shows through tights, shorts or a jacket under strong shaking - try this first (2–3 mm is usually enough). The gap fades in with the motion, so a still body keeps the game's exact fit. |
| **Gap kept** | 90 % | The flesh comes too close before the garment gives way: raise it toward 100 %. |
| **Room on a swing** | 2 mm | Patches of skin come through at the top of a swing. |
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

Contact is **off by default**. Turn it on in **⚙ → Extras → Contact**; it is
the master switch for both engines.

| Switch | What it does |
|---|---|
| **Contact** | Bodies press into each other's flesh: two characters close together push into each other instead of passing through. |
| **Own hands press** | The character's own hands and arms dent its own legs, butt and belly (a hand resting on the thigh); its own hands and thighs dent its own breasts. Needs Contact. |
| **Breast contact** | Fine contact on this character's mesh breasts: fingers sink in and the flesh is squeezed out around them. Needs Contact. |

Contact costs some performance, especially with several characters close
together. With Contact off, nothing presses anything and any dent still
showing lets go at once.

**A body still sinks into the flesh?** The bodies that press are the game's
own collider capsules of each character, and they are often thinner than the
body you see. Under the switches, **⚙ → Contact - how bodies press** has
three sliders for every character (saved with the scene):

| Slider | Standard | Use it when |
|---|---|---|
| **Thickness** | 0 mm | A hand or a leg sinks into the flesh before it dents it - try this first (5–10 mm is a good start). |
| **Passes through at** | 7 cm | Bodies pressed hard together pass through the flesh: raise it. Bodies that overlap a lot bend the flesh too much: lower it. |
| **Give way** | x1 | The flesh clips only on quick touches: raise it (very high can make it twitch). |

**Back to the standard contact** puts all three back.

## 11. Several characters and FPS

**⚙ → Performance → Speed** sets how much work the mesh flesh does, for every
character:

| Speed | Use it for |
|---|---|
| **Quality** | One or two characters, close-ups, renders: every part at its full rate, every frame. |
| **Balanced** (default) | Most scenes: about a third of Quality's cost; full rate in close-ups. |
| **Fast** | Crowded scenes: about a tenth of the cost, softer and choppier flesh. |

Under it, **Now** shows the frame rate and what the selected character costs
this frame — switch the speed and watch it change.

The plugin already saves work by itself: characters share one thread budget,
a character small on screen runs its flesh at half rate, one off screen is
not simulated, and breasts that have settled on a still body rest until
something moves.

More tips for heavy scenes:

- Switch off **Thighs**, **Calves**, **Upper arms** and **Forearms** of
  background characters.
- Switch off the zones you don't see (an area switch is quickest).
- Keep **Contact** off unless the scene needs it.

## 12. The same look on everyone

Set up one character the way you like, then click **⚙ → Scene → Apply this
character to everyone**. Every character in the scene gets this one's zone
settings and physics modes, strengths, zone switches and power switch. Each
character keeps its own breast shape.

## 13. Saving and sharing

Save the scene as usual: everything is stored in it.

- **In each character** (scene or card): the power switch, every zone's
  settings, strengths and switches, the engine of each part and the physics
  modes.
- **In the scene**: the extras (contact, clothes switches, Clothes reach,
  the contact sliders). They hold only
  while that scene is open: your own settings come back when the scene is
  cleared, when a scene without them loads, and when the game closes; the
  config file keeps yours all along. Importing a scene doesn't change them.
- **In the config** (`BepInEx\config\isvrat.kk.isvrateverythingjellyphysic.cfg`):
  the performance speed, the window's size and the Clothes page's **Through
  the body**. Change a `.cfg` only while the game is closed.

A scene saved with the plugin opens fine for someone who doesn't have it —
their characters just don't jiggle. A character the plugin was never switched
on for carries no plugin data at all.

## 14. Outside Studio

In the main game (outside Studio) only the bone zones run. **Ctrl+J** opens a
simple window there with the bone zones and their presets; its presets are
saved in `UserData\IsvratEverythingJellyPhysic\Jelly`. A preset keeps every
zone's settings, strengths and physics modes; loading it doesn't switch the
character on or off. To delete a preset, click **X**, then **Sure?**.

## 15. Troubleshooting

**Ctrl+J does nothing.** Select a character in the Workspace first. Check
that the DLL is in `BepInEx\plugins` and that no other plugin uses Ctrl+J (a
second shortcut can be set in the config: `[UI] OpenShortcut`).

**Nothing moves.** The character must be switched on (the pill says **ON**)
and the scene must have motion. Check that the zone is on (pink picture) and
its strength isn't 0. An amber picture means the zone is paused: the
character or the zone's engine is off.

**Breasts or butt move twice / jerk.** Another copy of the plugin or another
breast physics mod is driving the same bones. Remove the other copy (see
[Install](#1-install); a notice on screen at start names a copy of this
plugin left in) or set the part to **Game** in this plugin.

**Flesh comes through clothes.** Open the **Clothes** zone → **Through the
body** and raise **Offset** (see [part 9](#9-clothes-and-accessories)); for
tight clothes also **Inside up to**, for loose ones **Held up to** and
**Clothes reach**. Make sure **Skirts follow** is on for skirts. Sleeves
follow the arm only when the arm part runs on **Mesh**. At a very high
strength, lower that zone's strength or its **Reach**.

**A hand or another body sinks into the flesh with Contact on.** Raise
**⚙ → Contact - how bodies press → Thickness**; for bodies pressed hard
together also **Passes through at**, for quick touches **Give way** (see
[part 10](#10-contact-bodies-and-hands-press-the-flesh)).

**Thighs swing too far on a hard shake.** Lower the **Thighs** strength or
their **Reach**; the **Realistic** mode is firmer and settles in a few
swings. Once the body has been still for 0.6 s, the thighs are calmed by
themselves and come to a full stop.

**A character stays deformed or a pose looks broken** (after an uncensor,
body swap or another tool changed the skeleton): **⚙ → Repair → Find bones**,
then **Fix pose**. Switching the character off and on also helps.
**Pause 10 s** stops the bone physics while you pose.

**Face zones don't move on some heads.** Many headmods hang the face mesh on
two root bones only, so the face zones have nothing to move there. The pupils
work on every head.

**Bone zones look dead or stuck at their limit.** In
`BepInEx\config\isvrat.kk.bellythighphysics.cfg`, `[Advanced] Axis limit X /
Y / Z` must be 1 and `Max offset` 0.05 (with the game closed).

**Low FPS.** Try **Balanced** or **Fast** first (see
[part 11](#11-several-characters-and-fps)). To report it, switch on
**⚙ → Log → Debug mode (log)** and send the line "frame cost 10-20 s after
the build" from `BepInEx\LogOutput.log`; it appears 20 seconds after a
character is switched on and says what each part of a frame cost.

**Something looks wrong and you want to report it.** Switch on
**⚙ → Log → Debug mode (log)**, reproduce it, and send
`BepInEx\LogOutput.log`. With the switch off the plugin writes nothing to
the log.
