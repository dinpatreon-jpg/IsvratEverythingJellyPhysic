using System;
using System.Globalization;
using System.IO;
using System.Collections.Generic;
using SbGroupSettings = HS2Studio.SoftBody.SbGroupSettings;
using BepInEx;
using HarmonyLib;
using BepInEx.Configuration;
using BepInEx.Logging;
using KKAPI.Chara;
using KKAPI.Utilities;
using UnityEngine;

namespace KK_BellyThighPhysics
{
    /// <summary>
    /// Adds soft-body style jiggle physics to belly, thighs, cheeks, biceps and
    /// pussy bones of characters. Works by applying a spring-damper offset on top
    /// of the final animated pose (after animator, body sliders, ABMX and vanilla
    /// DynamicBones), so it never fights the slider system and never touches mesh
    /// weights - safe for any character card and any uncensor.
    /// Settings are PER CHARACTER (like BreastPhysicsController) and are saved
    /// into the character card / studio scene.
    ///
    /// Not a plugin of its own: MeinaForge.MfPlugin boots this component on
    /// its own GameObject (see <see cref="Boot"/>). In Studio the settings
    /// live in the plugin's window (HS2Studio.SoftBody.IejQuick); the classic
    /// window below is for the main game, where that window does not exist.
    /// </summary>
    public class BellyThighPhysicsPlugin : MonoBehaviour
    {
        // The extended-data id (cards, scenes) and the Harmony id - not a
        // BepInEx plugin GUID.
        public const string GUID = "isvrat.kk.bellythighphysics";

        /// <summary>The bone-zone data id existing cards and scenes may carry
        /// (also EverythingJelly's). Read only where GUID's data is absent,
        /// cleared where this plugin writes its own.</summary>
        internal const string LegacyDataId = "maksim.kk.bellythighphysics";

        /// <summary>The global limits every bone zone's strength is tuned at.</summary>
        internal const float DefaultMaxOffset = 0.193f;
        internal const float DefaultAxisLimit = 10f;
        private const string PresetHeader = "IsvratEverythingJellyPhysic bone preset v";
        private const string OldPresetHeader = "EverythingJelly preset v";

        internal static MeinaForge.MfLog Log;

        internal static BellyThighPhysicsPlugin Instance;

        /// <summary>True when the classic EverythingJelly window is used (main
        /// game, or MeinaForge's window unavailable). False in Studio, where the
        /// Jelly tab of the MeinaForge window replaces it.</summary>
        internal static bool ClassicWindow = true;

        private static ConfigFile _bootConfig;
        private static MeinaForge.MfLog _bootLog;

        /// <summary>The bone zones' own config file (isvrat.kk.bellythighphysics.cfg).</summary>
        private ConfigFile Config;

        internal static BellyThighPhysicsPlugin Boot(GameObject host, ConfigFile config, MeinaForge.MfLog log, bool classicWindow)
        {
            _bootConfig = config;
            _bootLog = log;
            ClassicWindow = classicWindow;
            return host.AddComponent<BellyThighPhysicsPlugin>();
        }

        /// <summary>The GUI asks for a zone to be shown; the hotkey opens the window.</summary>
        internal static void ToggleWindow()
        {
            if (Instance == null) return;
            if (ClassicWindow)
            {
                Instance._showGui = !Instance._showGui;
                if (Instance._showGui) Instance.RefreshPresets();
            }
            else
            {
                // Only reached in Studio (ClassicWindow is false only when the
                // MeinaForge window runs); kept in its own method there.
                MeinaForge.ForgeHost.ToggleJellyTab();
            }
        }

        internal sealed class GroupSettings
        {
            public string Name;
            public ConfigEntry<bool> Enabled;
            public ConfigEntry<float> Weight;      // overall strength, 0..3
            public ConfigEntry<float> Elasticity;  // spring return force, 0..1
            public ConfigEntry<float> Dampening;   // wobble decay, 0..1
            public ConfigEntry<float> Stiffness;   // resistance to displacement, 0..1
            public ConfigEntry<float> Gravity;     // downward pull, 0..2
            public ConfigEntry<float> AxisX;       // per-axis gain, 0..2
            public ConfigEntry<float> AxisY;
            public ConfigEntry<float> AxisZ;
            public ConfigEntry<float> Extra;       // group-specific (Cheek: inward mult)
            /// <summary>The zone's settings for new characters
            /// ("key=value;...", written by 'Save as defaults'). Empty = the
            /// zone's standard.</summary>
            public ConfigEntry<string> Tissue;
        }

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> EnableOnNewCharacters;
        internal static ConfigEntry<KeyboardShortcut> GuiHotkey;

        internal static ConfigEntry<float> Gravity;
        internal static ConfigEntry<float> MaxOffset;
        internal static ConfigEntry<float> AxisLimitX;
        internal static ConfigEntry<float> AxisLimitY;
        internal static ConfigEntry<float> AxisLimitZ;
        internal static ConfigEntry<bool> UseColliders;
        internal static ConfigEntry<float> CollisionRadius;
        internal static ConfigEntry<float> ColliderSize;
        internal static ConfigEntry<bool> PupilMirror;
        internal static ConfigEntry<int> RevertMode;
        internal static ConfigEntry<bool> ForeignBackoff;
        internal static ConfigEntry<bool> FollowStudioSelection;
        internal static ConfigEntry<bool> SkipStudioFkBones;
        internal static ConfigEntry<bool> SwingIkJoints;
        internal static ConfigEntry<bool> BoneContact;

        /// <summary>Accessories ride the flesh on bone-driven limbs (mirrors the
        /// panel's "Accessories follow", set from the Studio side).</summary>
        internal static bool AccessoryCarry = true;
        internal static readonly string[] PupilSqueezeByNames = { "Lag", "Speed" };
        internal static ConfigEntry<bool> NippleFollow;

        // Defaults for new characters, indexed by (int)JiggleGroup.
        internal static GroupSettings[] Groups;

        internal static BellyThighPhysicsController SelectedChar;

        // Zones grouped by body area - one row per area, anatomically ordered.
        internal static readonly string[] ZoneRowNames = { "Head", "Torso", "Arms", "Legs", "Other" };
        internal static readonly int[][] ZoneRows =
        {
            // Everything on the head in one row, top down.
            new[] { (int)JiggleGroup.Hair, (int)JiggleGroup.Brows, (int)JiggleGroup.Eyes,
                    (int)JiggleGroup.Pupil, (int)JiggleGroup.Nose, (int)JiggleGroup.Ears,
                    (int)JiggleGroup.Cheek, (int)JiggleGroup.Mouth, (int)JiggleGroup.Lips,
                    (int)JiggleGroup.Chin, (int)JiggleGroup.Neck },
            new[] { (int)JiggleGroup.Breast, (int)JiggleGroup.Belly, (int)JiggleGroup.Pelvis,
                    (int)JiggleGroup.Back, (int)JiggleGroup.Butt, (int)JiggleGroup.Pussy },
            new[] { (int)JiggleGroup.Shoulder, (int)JiggleGroup.Biceps, (int)JiggleGroup.Elbow,
                    (int)JiggleGroup.Forearm, (int)JiggleGroup.Fingers },
            new[] { (int)JiggleGroup.Hips, (int)JiggleGroup.Thigh, (int)JiggleGroup.Knee,
                    (int)JiggleGroup.Calf },
            new[] { (int)JiggleGroup.Clothes },
        };

        private bool _showGui;
        private bool _showGeneral;
        private int _zone = (int)JiggleGroup.Belly;
        private Rect _windowRect = new Rect(120, 120, 460, 0);
        private Rect _generalRect = new Rect(600, 120, 430, 0);
        private Vector2 _charScroll;

        private string _presetName = "MyPreset";
        private Vector2 _presetScroll;
        private string[] _presetFiles = new string[0];
        private string _deleteArmed;
        private float _deleteArmedAt;

        internal static string PresetDir
        {
            get
            {
                return Path.Combine(Paths.GameRootPath, "UserData\\IsvratEverythingJellyPhysic\\Jelly");
            }
        }

        private void Awake()
        {
            Instance = this;
            Config = _bootConfig;
            Log = _bootLog;

            Enabled = Config.Bind("General", "Enabled", true,
                "The bone zones on or off for every character. In Studio the window's ON and Turn on switch them back on.");
            EnableOnNewCharacters = Config.Bind("General", "Enable on characters by default", true,
                "Main game: characters that carry no saved settings start with the bone zones on. " +
                "In Studio every character starts off until it is switched on in the window.");
            GuiHotkey = Config.Bind("General", "GUI hotkey", new KeyboardShortcut(KeyCode.J, KeyCode.LeftControl),
                "Opens the in-game settings window.");
            FollowStudioSelection = Config.Bind("General", "Follow Studio selection", true,
                "Classic window only: edit whichever character is selected in the Studio Workspace, like BreastPhysicsController does.");

            Gravity = Config.Bind("Advanced", "Gravity", 0f,
                new ConfigDescription("Constant downward pull. Keep at 0 so nothing sags at rest.", new AcceptableValueRange<float>(0f, 2f)));
            // Max offset and the axis limits are the base every bone zone's
            // strength is tuned on (belly, back, pelvis, face...): at 1 / 0.05
            // the soft zones move about ten times less and look still.
            MaxOffset = Config.Bind("Advanced", "Max offset", DefaultMaxOffset,
                new ConfigDescription("Global ceiling of bone displacement (game units), on top of each zone's own cap. The bone zones are tuned at 0.193, where only Hair reaches it; lower values cut every zone's motion.", new AcceptableValueRange<float>(0.005f, 0.2f)));
            // Same kind of multiplier as the per-zone axis gains, just applied to
            // every zone at once - so it gets the same 0..10 range.
            AxisLimitX = Config.Bind("Advanced", "Axis limit X", DefaultAxisLimit,
                new ConfigDescription("Sideways multiplier for ALL zones (character space), times each zone's own axis gain (the product is capped at 12). The bone zones are tuned at 10. 0 = locked.", new AcceptableValueRange<float>(0f, 10f)));
            AxisLimitY = Config.Bind("Advanced", "Axis limit Y", DefaultAxisLimit,
                new ConfigDescription("Up/down multiplier for ALL zones (character space), times each zone's own axis gain (the product is capped at 12). The bone zones are tuned at 10. 0 = locked.", new AcceptableValueRange<float>(0f, 10f)));
            AxisLimitZ = Config.Bind("Advanced", "Axis limit Z", DefaultAxisLimit,
                new ConfigDescription("Front/back multiplier for ALL zones (character space), times each zone's own axis gain (the product is capped at 12). The bone zones are tuned at 10. 0 = locked.", new AcceptableValueRange<float>(0f, 10f)));
            UseColliders = Config.Bind("Advanced", "Use body colliders", false,
                "Main-game window only: hands, forearms and feet dent the flesh of the zones whose " +
                "'Collide with bodies' is ticked on their tab (the tick lasts until the character reloads). " +
                "Zones that take 'Bone zones: contact' use that instead. Off by default.");
            CollisionRadius = Config.Bind("Advanced", "Collision radius", 0.015f,
                new ConfigDescription("With Use body colliders: radius of the simulated flesh particle used for collisions.", new AcceptableValueRange<float>(0.001f, 0.1f)));
            ColliderSize = Config.Bind("Advanced", "Collider size", 1.2f,
                new ConfigDescription("With Use body colliders: multiplier for the hand/forearm collider radii. Raise if hands don't reach the flesh.", new AcceptableValueRange<float>(0.25f, 2.5f)));
            RevertMode = Config.Bind("Advanced", "Offset revert timing", 0,
                new ConfigDescription(
                    "When the jiggle offset is taken back off the bones.\n" +
                    "0 = next frame (safest for rendering, but Timeline/NodesConstraints can copy the offset).\n" +
                    "1 = right after skinning (other tools never see it; if nothing moves, your setup skins later - use 0 or 2).\n" +
                    "2 = end of frame (after rendering).",
                    new AcceptableValueRange<int>(0, 2)));
            SkipStudioFkBones = Config.Bind("Advanced", "Skip Studio FK bones", false,
                "Leave bones controlled by Studio FK out of the simulation. Off by default: FK only writes " +
                "rotations while this plugin writes positions, so they do not actually conflict - and turning " +
                "this on disables a lot of physics in scenes saved with FK enabled.");
            BoneContact = Config.Bind("Contact", "Bone zones: contact", false,
                "The bone zones of the belly, pelvis, back, butt, breasts, crotch, thighs, calves and arms are " +
                "pushed by the bodies touching their skin - every part of the other characters and this " +
                "character's own hands, forearms and feet (the game's colliders) - and take their push, then " +
                "wobble back. Tested on the skin, not on the bone deep inside. While the mesh engine runs " +
                "(Studio) it owns the breasts, belly, butt, thighs, calves and arms: this acts on the back and the crotch.");
            SwingIkJoints = Config.Bind("Advanced", "Swing joints held by Studio IK", true,
                "Let the swinging joints (the hips and shoulders) swing while Studio IK " +
                "poses the limb. The swing only rotates the joint on top of the solved pose and comes off " +
                "before the next pose is read. Turn off to leave IK limbs exactly as posed (feet stay " +
                "planted to the millimetre).");
            // These change which bones are driven: the bone lists are built anew.
            EventHandler rebuildBones = (o, e) =>
            {
                var list = JiggleDriver.ActiveControllers;
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null) list[i].SetupBones();
            };
            SwingIkJoints.SettingChanged += rebuildBones;
            SkipStudioFkBones.SettingChanged += rebuildBones;
            ForeignBackoff = Config.Bind("Advanced", "Hand over contested bones", false,
                "Stop driving a bone entirely after another tool overwrites it 10 frames in a row. " +
                "Off by default: constraint tools rewrite bones every frame by design.");

            NippleFollow = Config.Bind("Advanced", "Nipples follow the breast", true,
                "Drives the cf_s_bnip* bones so the nipple travels with the breast tip. " +
                "Measured from the rig: the nipple chain is a SIBLING of the breast tip deform " +
                "bone, so without this the breast surface moves and the nipple stays behind.");
            NippleFollow.SettingChanged += rebuildBones;
            PupilMirror = Config.Bind("Advanced", "Pupil mirror R eye", true,
                "Flip the horizontal pupil wobble for the mirrored (right) eye material. Toggle if pupils move in opposite directions.");

            var rev = Config.Bind("General", "Defaults revision", 0,
                new ConfigDescription("Internal. Bumped by the plugin when the built-in zone defaults change; " +
                    "do not edit by hand.", null, new MeinaForge.ConfigurationManagerAttributes { Browsable = false }));
            _defaultsStale = rev.Value < DefaultsRevision;
            rev.Value = DefaultsRevision;

            if (_defaultsStale)
            {
                // Plain entries the zones depend on: back to the values in
                // code. The zone table is refreshed inside BindGroup; these
                // have to be listed by hand. BepInEx keeps whatever is in the
                // .cfg and never looks at a default again, so without this a
                // changed default would never reach an existing install.
                EnableOnNewCharacters.Value = true;
                NippleFollow.Value = true;
                MaxOffset.Value = DefaultMaxOffset;
                AxisLimitX.Value = DefaultAxisLimit;
                AxisLimitY.Value = DefaultAxisLimit;
                AxisLimitZ.Value = DefaultAxisLimit;
            }

            Groups = new[]
            {
                //          name      on    weight elast  damp   stiff  axis X/Y/Z
                // Body zones (below the head): low elasticity = soft, slow,
                // heavy wobble instead of a tight snap.
                BindGroup("Belly",   true,  0.80f, 0.075f, 0.190f, 0f,  0.60f, 0.60f, 1.00f),
                BindGroup("Thigh",   true,  0.72f, 0.110f, 0.280f, 0f,  1.00f, 1.00f, 0.70f),
                BindGroup("Cheek",   true,  0.40f, 0.360f, 0.420f, 0f,  0.60f, 1.00f, 0.60f, 0.20f), // extra = inward mult
                BindGroup("Biceps",  true,  0.47f, 0.110f, 0.340f, 0f,  1.00f, 1.00f, 1.00f),
                BindGroup("Pussy",   true,  0.66f, 0.120f, 0.340f, 0f,  0.70f, 0.70f, 1.00f),
                BindGroup("Hair",    true,  0.75f, 0.120f, 0.160f, 0f,  0.50f, 1.00f, 0.60f),  // mostly up/down
                BindGroup("Eyes",    true,  0.50f, 0.450f, 0.420f, 0f,  1.00f, 1.00f, 0.15f),  // pupil UV wobble
                BindGroup("Neck",    true,  0.50f, 0.200f, 0.320f, 0f,  1.00f, 0.33f, 1.00f),  // Y toned down 3x
                BindGroup("Calf",    true,  0.53f, 0.120f, 0.300f, 0f,  1.00f, 1.00f, 0.70f),
                BindGroup("Chin",    true,  0.52f, 0.340f, 0.380f, 0f,  0.60f, 1.00f, 0.60f),
                BindGroup("Brows",   true,  0.35f, 0.380f, 0.420f, 0f,  0.60f, 1.00f, 0.40f),
                BindGroup("Lips",    true,  0.52f, 0.380f, 0.420f, 0f,  0.60f, 1.00f, 0.50f),
                BindGroup("Nose",    true,  0.25f, 0.420f, 0.460f, 0f,  0.60f, 1.00f, 0.30f),
                BindGroup("Forearm", true,  0.36f, 0.110f, 0.360f, 0f,  1.00f, 1.00f, 1.00f),
                BindGroup("Ears",    true,  0.12f, 0.260f, 0.280f, 0f,  1.00f, 1.00f, 0.60f),
                // Pupil: Weight = squeeze along the eyes' way, AxisX = bulge
                // across it, AxisY = what presses it (0 lag, 1 speed).
                BindGroup("Pupil",   true,  1.00f, 0.60f, 0.45f, 0f,  0.50f, 0f, 1.00f),
                // Clothes: only clothing pieces with own bones and no native DynamicBone.
                BindGroup("Clothes", true,  0.50f, 0.160f, 0.230f, 0f,  1.00f, 1.00f, 1.00f),
                BindGroup("Back",    true,  0.45f, 0.090f, 0.250f, 0f,  0.80f, 0.70f, 1.00f),
                // Butt and Breast are deliberately the jelliest zones: low
                // elasticity + low dampening = slow, heavy, long-settling wobble.
                BindGroup("Butt",    true,  1.10f, 0.055f, 0.120f, 0f,  0.85f, 1.00f, 1.00f),
                BindGroup("Mouth",   true,  0.15f, 0.340f, 0.400f, 0f,  0.70f, 1.00f, 0.70f),
                // Breast layers on top of the vanilla DynamicBone chain; soft
                // spring and light damping give the jelly feel without fighting it.
                BindGroup("Breast",  true,  0.90f, 0.060f, 0.130f, 0f,  1.00f, 1.00f, 1.00f),
                // Limb sockets: an offset at the arm/leg root sways the WHOLE limb,
                // so these stay soft and gentle - a little sway, not a dislocation.
                BindGroup("Shoulder",true,  0.55f, 0.140f, 0.340f, 0f,  1.00f, 1.00f, 1.00f),
                BindGroup("Hips",    true,  0.55f, 0.140f, 0.340f, 0f,  1.00f, 1.00f, 1.00f),
                BindGroup("Elbow",   true,  0.50f, 0.160f, 0.360f, 0f,  1.00f, 1.00f, 1.00f),
                BindGroup("Knee",    true,  0.35f, 0.160f, 0.360f, 0f,  1.00f, 1.00f, 1.00f),
                BindGroup("Fingers", true,  0.60f, 0.200f, 0.340f, 0f,  1.00f, 1.00f, 1.00f),
                // Pelvis: the flesh around cf_s_waist01, split out of Belly. Heavier
                // and slower than the belly - there is more of it and it is held by
                // bone on every side.
                BindGroup("Pelvis",  true,  0.70f, 0.070f, 0.200f, 0f,  0.70f, 0.55f, 0.90f),
            };

            VerifyGroupTable();

            CharacterApi.RegisterExtraBehaviour<BellyThighPhysicsController>(GUID);
            RefreshPresets();
            StartCoroutine(EndOfFrameRevert());

            // Loading a scene makes Studio copy bone transforms into its FK/IK
            // data. Physics must be off the skeleton while that happens, or the
            // offset is baked into the loaded pose permanently.
            try
            {
                KKAPI.Studio.SaveLoad.StudioSaveLoadApi.SceneLoad += (s, e) => JiggleDriver.SuspendFor(4f);
                // A copied character is cloned from the live transforms - offsets
                // included - so the clone starts out distorted and anchors itself
                // on that. Rebuild both from the game's data once the copy lands.
                KKAPI.Studio.SaveLoad.StudioSaveLoadApi.ObjectsCopied += (s, e) =>
                {
                    JiggleDriver.SuspendFor(2f);
                    StartCoroutine(RepairAfterDelay(1.5f));
                };
            }
            catch { /* not in Studio */ }

            PatchStudioBoneCopy();

            // Global (EXTENDED) settings travel with the scene, so a scene opens
            // looking the way it was saved. Every character's settings are in
            // the scene's data too; cards are never written.
            try { KKAPI.Studio.SaveLoad.StudioSaveLoadApi.RegisterExtraBehaviour<JellySceneController>(GUID); }
            catch (Exception e) { Log.LogWarning("[IsvratJelly] scene data unavailable: " + e.Message); }
        }

        /// <summary>
        /// Studio snapshots bone transforms into its own data whenever IK/FK is
        /// synced (enabled, reset, scene loaded). IKInfo.CopyBone reads
        /// transform.position / localPosition - exactly the channel this plugin
        /// writes - so the jiggle offset would be baked into the IK guide pose for
        /// good. These prefixes take the offset off first, so Studio always
        /// snapshots the game's own clean pose.
        /// </summary>
        private void PatchStudioBoneCopy()
        {
            try
            {
                var harmony = new HarmonyLib.Harmony(GUID);
                var prefix = new HarmonyLib.HarmonyMethod(
                    typeof(BellyThighPhysicsPlugin).GetMethod(nameof(CleanPoseBeforeCopy),
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static));

                var ikInfo = AccessTools.Inner(typeof(Studio.OCIChar), "IKInfo");
                PatchIfFound(harmony, prefix, ikInfo, "CopyBone");
                PatchIfFound(harmony, prefix, ikInfo, "CopyBaseValue");

                var fkTarget = AccessTools.Inner(typeof(Studio.FKCtrl), "TargetInfo");
                PatchIfFound(harmony, prefix, fkTarget, "CopyBone");

                // Apply the offsets right after the game has finished posing every
                // character for this frame. Doing it from our own LateUpdate is a
                // coin flip - if ours happens to run before the animator, the write
                // is wiped and the joints flicker every other frame.
                var charLateUpdate = AccessTools.Method(typeof(Manager.Character), "LateUpdate");
                if (charLateUpdate != null)
                {
                    harmony.Patch(charLateUpdate, null, new HarmonyMethod(
                        typeof(BellyThighPhysicsPlugin).GetMethod(nameof(AfterCharacterUpdate),
                            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)));
                    _hasLateUpdateHook = true;
                }

                // An outfit change rewrites the body while it loads: off the
                // skeleton before the game starts on it, not after (a revert
                // after its write caves the flesh in: CoordinateChanging).
                var coordinate = new HarmonyMethod(
                    typeof(BellyThighPhysicsPlugin).GetMethod(nameof(BeforeCoordinateChange),
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static));
                foreach (var m in typeof(ChaControl).GetMethods(
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                {
                    if (m.Name != "ChangeCoordinateType" && m.Name != "ChangeCoordinateTypeAndReload") continue;
                    try { harmony.Patch(m, coordinate); }
                    catch (Exception e) { Log.LogWarning("[IsvratJelly] could not hook " + m.Name + ": " + e.Message); }
                }
            }
            catch (Exception e)
            {
                Log.LogWarning("[IsvratJelly] could not hook Studio bone copy: " + e.Message);
            }
        }

        /// <summary>Before the game changes a character's outfit (coordinate):
        /// nothing of ours on its bones while it rewrites them.</summary>
        private static void BeforeCoordinateChange(ChaControl __instance)
        {
            try
            {
                var c = __instance != null ? __instance.GetComponent<BellyThighPhysicsController>() : null;
                // A character without this plugin's controller has nothing of
                // ours on its bones: nothing to keep off, nobody else paused.
                if (c != null) c.CoordinateChanging();
            }
            catch { }
        }

        private static void PatchIfFound(HarmonyLib.Harmony harmony, HarmonyLib.HarmonyMethod prefix,
            Type type, string method)
        {
            if (type == null) return;
            var target = AccessTools.Method(type, method);
            if (target != null) harmony.Patch(target, prefix);
        }

        /// <summary>True when the reliable post-character-update hook is in place;
        /// our own LateUpdate then stops applying anything.</summary>
        private static bool _hasLateUpdateHook;

        private System.Collections.IEnumerator RepairAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            JiggleDriver.HardRepairAll();
        }

        private static int _reapplyErrorFrame = -1000;

        private static void AfterCharacterUpdate()
        {
            // Postfix on Manager.Character.LateUpdate: an exception escaping here
            // would kill the update of every character in the scene and every
            // other patch on that method - and MeinaForge now shares this process.
            try
            {
                JiggleDriver.ReapplyStored();
            }
            catch (Exception e)
            {
                JiggleDriver.ReportError(e);
                if (Time.frameCount - _reapplyErrorFrame > 300 && Log != null)
                {
                    _reapplyErrorFrame = Time.frameCount;
                    Log.LogError("[IsvratJelly] reapply failed: " + e);
                }
            }
        }

        private static void CleanPoseBeforeCopy()
        {
            JiggleDriver.SuspendFor(0.5f);
        }

        /// <summary>Revert mode 2: take the offset off after the frame is rendered.</summary>
        private System.Collections.IEnumerator EndOfFrameRevert()
        {
            var wait = new WaitForEndOfFrame();
            while (true)
            {
                yield return wait;
                try
                {
                    if (RevertMode.Value == 2)
                        JiggleDriver.RevertAll();
                    else
                        JiggleDriver.RevertSwingsAfterRender();
                }
                catch (Exception e)
                {
                    JiggleDriver.ReportError(e);
                }
            }
        }

        /// <summary>
        /// Diagnostic output. Always LogInfo, never LogMessage: Message is the level
        /// BepInEx surfaces on screen, and a per-character rig dump there buries the
        /// game under text. Written only in "Debug mode (log)", like every line
        /// (MeinaForge.MfLog).
        /// </summary>
        internal static void Diag(string msg)
        {
            if (Log != null) Log.LogInfo("[IsvratJelly] " + msg);
        }

        /// <summary>Output the user asked for (the report button) - in
        /// "Debug mode (log)" as well.</summary>
        internal static void Report(string msg)
        {
            if (Log != null) Log.LogInfo(msg);
        }

        /// <summary>
        /// The settings table is indexed by (int)JiggleGroup, so its order must
        /// match the enum exactly. Getting that wrong applies each zone's defaults
        /// to the wrong body part - silently, with no crash and no warning. One
        /// check at startup makes a future edit impossible to get wrong quietly.
        /// </summary>
        private void VerifyGroupTable()
        {
            if (Groups.Length != Jiggle.GroupCount)
            {
                Log.LogError("[IsvratJelly] settings table has " + Groups.Length +
                             " entries but there are " + Jiggle.GroupCount + " zones");
                return;
            }
            for (int i = 0; i < Groups.Length; i++)
            {
                string expected = ((JiggleGroup)i).ToString();
                if (Groups[i].Name != expected)
                    Log.LogError("[IsvratJelly] settings slot " + i + " is '" + Groups[i].Name +
                                 "' but zone " + i + " is '" + expected + "' - defaults land on the wrong zone");
            }
        }

        /// <summary>
        /// Bumped whenever the per-zone defaults in code change. BepInEx keeps the
        /// values already in the .cfg and never looks at the defaults again, so new
        /// defaults are invisible on any install that has run the plugin once - and
        /// "Reset to defaults" reads the config, so it restores the OLD numbers and
        /// looks broken. When the stored revision is behind, every zone entry is
        /// overwritten with the value from code.
        /// </summary>
        private const int DefaultsRevision = 5;
        private static bool _defaultsStale;

        /// <summary>A config description, left out of the config window when
        /// the entry is a service value (show = false).</summary>
        private static ConfigDescription Desc(string text, AcceptableValueBase range, bool show)
        {
            return show ? new ConfigDescription(text, range)
                : new ConfigDescription(text, range, new MeinaForge.ConfigurationManagerAttributes { Browsable = false });
        }

        private GroupSettings BindGroup(string name, bool enabled, float weight, float elasticity, float dampening, float stiffness,
            float axisX, float axisY, float axisZ, float extra = 0f)
        {
            var axisRange = new AcceptableValueRange<float>(0f, 10f);
            // A zone's motion is set on its page (the tissue below); the spring
            // values are kept for 'Save as defaults' and read only where a zone
            // uses them: the pupil (squeeze, jelly) and the cheeks (inward). The
            // others stay out of the config window.
            bool pupil = name == "Pupil", cheek = name == "Cheek";
            const string service = "Kept with 'Save as defaults'; this zone's motion is set on its page.";
            var g = new GroupSettings
            {
                Name = name,
                Enabled = Config.Bind(name, name + " enabled (default)", enabled, "Default for new characters."),
                Weight = Config.Bind(name, name + " weight (default)", weight,
                    Desc(pupil ? "How much the pupil squeezes along its way (default for new characters)." : service,
                        new AcceptableValueRange<float>(0f, 6f), pupil)),
                Elasticity = Config.Bind(name, name + " elasticity (default)", elasticity,
                    Desc(pupil ? "Pupil jelly: 0 eases into its shape, 1 passes it and back like jelly (default for new characters)." : service,
                        new AcceptableValueRange<float>(0f, 1f), pupil)),
                Dampening = Config.Bind(name, name + " dampening (default)", dampening,
                    Desc(service, new AcceptableValueRange<float>(0f, 1f), false)),
                Stiffness = Config.Bind(name, name + " stiffness (default)", stiffness,
                    Desc(service, new AcceptableValueRange<float>(0f, 1f), false)),
                Gravity = Config.Bind(name, name + " gravity (default)", 0f,
                    new ConfigDescription("Constant downward pull of this zone.", new AcceptableValueRange<float>(0f, 2f))),
                AxisX = Config.Bind(name, name + " axis X (default)", axisX,
                    new ConfigDescription("Sideways movement gain (character space), x Axis limit X; the product stops at 12 - at the tuned 10, values above 1.2 add nothing.", axisRange)),
                AxisY = Config.Bind(name, name + " axis Y (default)", axisY,
                    new ConfigDescription("Up/down movement gain (character space), x Axis limit Y; the product stops at 12 - at the tuned 10, values above 1.2 add nothing. On a swinging joint (hips, shoulders, fingers) it also widens the swing, up to 3.", axisRange)),
                AxisZ = Config.Bind(name, name + " axis Z (default)", axisZ,
                    new ConfigDescription("Front/back movement gain (character space), x Axis limit Z; the product stops at 12 - at the tuned 10, values above 1.2 add nothing.", axisRange)),
                Extra = Config.Bind(name, name + " extra (default)", extra,
                    Desc(cheek ? "How far the cheeks may go inwards, against their outward swing (default for new characters)." : service,
                        new AcceptableValueRange<float>(0f, 1f), cheek)),
                Tissue = Config.Bind(name, name + " tissue (default)", "",
                    "This zone's settings for new characters, written by 'Save as defaults'. " +
                    "Empty = the zone's standard."),
            };

            if (_defaultsStale)
            {
                g.Enabled.Value = enabled;
                g.Weight.Value = weight;
                g.Elasticity.Value = elasticity;
                g.Dampening.Value = dampening;
                g.Stiffness.Value = stiffness;
                g.AxisX.Value = axisX;
                g.AxisY.Value = axisY;
                g.AxisZ.Value = axisZ;
                g.Extra.Value = extra;
            }
            return g;
        }

        private void Update()
        {
            JiggleDriver.AdvanceClock();
            // NOTE: mode 0 deliberately does NOT revert here. The simulation runs
            // in onPreCull, and Koikatsu skins the meshes before that point - so
            // the offset has to survive into the next frame to ever be drawn. It
            // is taken off at the start of the next simulation instead.
            // In Studio the window waits while a text field has the keyboard.
            if (GuiHotkey.Value.IsDown() && (ClassicWindow || !MeinaForge.ForgeHost.TypingInField()))
                ToggleWindow();
        }

        /// <summary>The settings an open scene brought along go back to the
        /// user's own before the config is left for the next start.</summary>
        private void OnApplicationQuit()
        {
            try { JellySceneSettings.RestoreOwn(); }
            catch { }
        }

        internal void RefreshPresets()
        {
            try
            {
                if (!Directory.Exists(PresetDir)) { _presetFiles = new string[0]; return; }
                _presetFiles = Directory.GetFiles(PresetDir, "*.jelly.txt");
            }
            catch { _presetFiles = new string[0]; }
        }

        /// <summary>Changes whenever a zone default may have changed, so cached
        /// defaults (the window's 'modified' marks) are rebuilt.</summary>
        internal static int DefaultsRevisionCounter;

        private static readonly SbGroupSettings[] _zoneDefaults = new SbGroupSettings[Jiggle.GroupCount];
        private static int _zoneDefaultsRevision = -1;

        /// <summary>The zone's tissue settings for new characters (and the
        /// reference the window marks changes against). Treat as read-only -
        /// clone before giving it to a character.</summary>
        internal static SbGroupSettings ZoneDefault(int g)
        {
            if (_zoneDefaultsRevision != DefaultsRevisionCounter)
            {
                Array.Clear(_zoneDefaults, 0, _zoneDefaults.Length);
                _zoneDefaultsRevision = DefaultsRevisionCounter;
            }
            var s = _zoneDefaults[g];
            if (s == null)
            {
                // The standard is the "Many" level (the face keeps Some).
                // A default saved with "Save as defaults" wins - unless it was
                // a level below the standard.
                var gs = Groups[g];
                // A styled zone's standard is its Standard style.
                s = JellyTissue.StyleProfile(g, HS2Studio.SoftBody.SbStyle.Standard);
                if (gs.Tissue != null) JellyTissue.FromText(gs.Tissue.Value, s);
                JellyTissue.UpgradeToStandard(g, s);
                _zoneDefaults[g] = s;
            }
            return s;
        }

        /// <summary>This character's zones become the defaults for characters
        /// without Jelly data. Writes the classic values and the tissue.</summary>
        internal static void SaveAsDefaults(BellyThighPhysicsController c)
        {
            c.EnsureTissue();
            // The character's on/off is not a zone setting: copied here, "new
            // characters start with bone physics OFF" would be set by accident
            // and every new card would load with its bones dead.
            for (int i = 0; i < Groups.Length; i++)
            {
                Groups[i].Enabled.Value = c.GroupOn[i];
                Groups[i].Weight.Value = c.GroupAmp[i];
                Groups[i].Elasticity.Value = c.GroupStiff[i];
                Groups[i].Dampening.Value = c.GroupDamp[i];
                Groups[i].Stiffness.Value = c.GroupRigid[i];
                Groups[i].Gravity.Value = c.GroupGrav[i];
                Groups[i].AxisX.Value = c.GroupAxisX[i];
                Groups[i].AxisY.Value = c.GroupAxisY[i];
                Groups[i].AxisZ.Value = c.GroupAxisZ[i];
                Groups[i].Extra.Value = c.GroupExtra[i];
                Groups[i].Tissue.Value = JellyTissue.ToText(c.Tissue[i]);
            }
            DefaultsRevisionCounter++;
        }

        internal void ExportPreset(BellyThighPhysicsController c, string name)
        {
            try
            {
                foreach (var bad in Path.GetInvalidFileNameChars())
                    name = name.Replace(bad, '_');
                if (name.Length == 0) name = "preset";
                Directory.CreateDirectory(PresetDir);
                var arr = c.ExportSettingsArray();
                var parts = new string[arr.Length];
                for (int i = 0; i < arr.Length; i++)
                    parts[i] = arr[i].ToString("R", CultureInfo.InvariantCulture);
                var lines = new List<string> { PresetHeader + Jiggle.SettingsVersion, string.Join(",", parts) };
                // One line per zone with its tissue settings. EverythingJelly
                // itself reads only the first two lines.
                c.EnsureTissue();
                for (int g = 0; g < Jiggle.GroupCount; g++)
                    lines.Add("tissue " + ((JiggleGroup)g) + " " + JellyTissue.ToText(c.Tissue[g]));
                // The strengths (the character's, then one per zone) and the
                // style of every zone.
                var gains = new string[1 + c.ZoneGain.Length];
                gains[0] = c.MasterGain.ToString("R", CultureInfo.InvariantCulture);
                for (int g = 0; g < c.ZoneGain.Length; g++)
                    gains[g + 1] = c.ZoneGain[g].ToString("R", CultureInfo.InvariantCulture);
                lines.Add("gains " + string.Join(",", gains));
                var styles = new string[c.ZoneStyle.Length];
                for (int g = 0; g < styles.Length; g++)
                    styles[g] = c.ZoneStyle[g].ToString(CultureInfo.InvariantCulture);
                lines.Add("styles " + string.Join(",", styles));
                File.WriteAllLines(Path.Combine(PresetDir, name + ".jelly.txt"), lines.ToArray());
                RefreshPresets();
            }
            catch (Exception e) { Log.LogError("Preset export failed: " + e.Message); }
        }

        internal void ImportPreset(BellyThighPhysicsController c, string file)
        {
            try
            {
                var lines = File.ReadAllLines(file);
                // Presets with the older header load too.
                string head = lines.Length > 0 && lines[0].StartsWith(PresetHeader) ? PresetHeader
                    : lines.Length > 0 && lines[0].StartsWith(OldPresetHeader) ? OldPresetHeader : null;
                if (lines.Length < 2 || head == null) return;
                int version = int.Parse(lines[0].Substring(head.Length), CultureInfo.InvariantCulture);
                var parts = lines[1].Split(',');
                var arr = new float[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    arr[i] = float.Parse(parts[i], CultureInfo.InvariantCulture);
                // A preset brings the zones' settings. The character's power
                // switch stays as it is; so do its strengths and styles,
                // unless the preset carries its own (gains / styles lines).
                bool wasOn = c.SimEnabled;
                float master = c.MasterGain;
                var keptGains = (float[])c.ZoneGain.Clone();
                var keptStyles = (int[])c.ZoneStyle.Clone();
                c.ImportSettingsArray(arr, version);
                c.SimEnabled = wasOn;
                c.MasterGain = master;
                Array.Copy(keptGains, c.ZoneGain, keptGains.Length);
                Array.Copy(keptStyles, c.ZoneStyle, keptStyles.Length);
                for (int i = 2; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (line.StartsWith("gains "))
                    {
                        var gv = line.Substring(6).Split(',');
                        try
                        {
                            float m = Mathf.Clamp(float.Parse(gv[0], CultureInfo.InvariantCulture), 0f, BellyThighPhysicsController.GainTop);
                            var zg = new float[c.ZoneGain.Length];
                            for (int g = 0; g < zg.Length; g++)
                                zg[g] = g + 1 < gv.Length ? Mathf.Clamp(float.Parse(gv[g + 1], CultureInfo.InvariantCulture), 0f, BellyThighPhysicsController.GainTop) : 1f;
                            c.MasterGain = m;
                            Array.Copy(zg, c.ZoneGain, zg.Length);
                        }
                        catch (FormatException) { }
                        continue;
                    }
                    if (line.StartsWith("styles "))
                    {
                        var sv = line.Substring(7).Split(',');
                        try
                        {
                            var zs = new int[c.ZoneStyle.Length];
                            for (int g = 0; g < zs.Length; g++)
                                zs[g] = g < sv.Length ? Mathf.Clamp(int.Parse(sv[g], CultureInfo.InvariantCulture), 0, 2) : 1;
                            Array.Copy(zs, c.ZoneStyle, zs.Length);
                        }
                        catch (FormatException) { }
                        continue;
                    }
                    if (!line.StartsWith("tissue ")) continue;
                    int sp = line.IndexOf(' ', 7);
                    if (sp < 0) continue;
                    string zone = line.Substring(7, sp - 7);
                    for (int g = 0; g < Jiggle.GroupCount; g++)
                    {
                        if (((JiggleGroup)g).ToString() != zone) continue;
                        var t = JellyTissue.Clone(ZoneDefault(g));
                        if (JellyTissue.FromText(line.Substring(sp + 1), t)) c.Tissue[g] = t;
                    }
                }
            }
            catch (Exception e) { Log.LogError("Preset import failed: " + e.Message); }
        }

        /// <summary>
        /// End of the frame's logic, right before Unity skins the meshes: simulate
        /// and apply the offset so it shows up in this very frame. It is taken off
        /// again in onPreCull (right after skinning), so Timeline, Studio FK and
        /// NodesConstraints never see - and never bake in - the wobble.
        /// </summary>
        private int _hookRefreshTimer;

        private void LateUpdate()
        {
            // Constraint tools register their camera hooks when the user creates a
            // constraint - i.e. after ours. Re-registering moves us to the end of
            // the delegate list, so our simulation samples the pose after theirs.
            if (++_hookRefreshTimer >= 120)
            {
                _hookRefreshTimer = 0;
                JiggleDriver.RefreshCameraHook();
            }

            // Fallback: if no camera fired onPreCull for a couple of frames (hook
            // lost, headless pass, another plugin clearing the delegate), keep the
            // physics alive from here instead of silently dying.
            if (Time.frameCount - JiggleDriver.LastSimFrame > 2)
                JiggleDriver.Simulate("LateUpdate(fallback)");
            else if (!_hasLateUpdateHook)
                // Fallback only: with the Manager.Character.LateUpdate postfix in
                // place the offsets are applied there, strictly after the game has
                // posed the characters.
                JiggleDriver.ReapplyStored();
        }

        private GUIStyle _opaqueWindow;

        /// <summary>Window style with a fully opaque background - the default one
        /// is translucent and the scene behind it makes the text unreadable.</summary>
        private GUIStyle OpaqueWindow
        {
            get
            {
                if (_opaqueWindow == null)
                {
                    var tex = new Texture2D(1, 1, TextureFormat.RGB24, false);
                    tex.SetPixel(0, 0, new Color(0.16f, 0.16f, 0.17f, 1f));
                    tex.Apply();
                    tex.hideFlags = HideFlags.HideAndDontSave;
                    _opaqueWindow = new GUIStyle(GUI.skin.window);
                    _opaqueWindow.normal.background = tex;
                    _opaqueWindow.onNormal.background = tex;
                    _opaqueWindow.focused.background = tex;
                    _opaqueWindow.onFocused.background = tex;
                    _opaqueWindow.hover.background = tex;
                    _opaqueWindow.onHover.background = tex;
                    _opaqueWindow.active.background = tex;
                    _opaqueWindow.onActive.background = tex;
                    _opaqueWindow.normal.textColor = Color.white;
                    _opaqueWindow.onNormal.textColor = Color.white;
                    _opaqueWindow.border = new RectOffset(6, 6, 6, 6);
                    _opaqueWindow.padding = new RectOffset(10, 10, 22, 10);
                }
                return _opaqueWindow;
            }
        }

        private void OnGUI()
        {
            if (!_showGui || !ClassicWindow) return;
            _windowRect = GUILayout.Window(0x0BE111, _windowRect, DrawWindow,
                MeinaForge.MfPlugin.DisplayName + " - bone zones", OpaqueWindow);
            IMGUIUtils.EatInputInRect(_windowRect);
            if (_showGeneral)
            {
                _generalRect = GUILayout.Window(0x0BE112, _generalRect, DrawGeneralWindow,
                    MeinaForge.MfPlugin.DisplayName + " - global settings", OpaqueWindow);
                IMGUIUtils.EatInputInRect(_generalRect);
            }
        }

        /// <summary>Main window: the selected character and its jiggle zones.</summary>
        private void DrawWindow(int id)
        {
            ValidateSelection();
            GUILayout.BeginVertical();

            DrawSectionCharacter();
            GUILayout.Space(6);
            DrawSectionZone();
            GUILayout.Space(6);
            DrawSectionPresets();

            GUILayout.EndVertical();
            GUI.DragWindow();
        }

        /// <summary>1. Who is being edited, and is physics on at all.</summary>
        private void DrawSectionCharacter()
        {
            var sel = SelectedChar;

            GUILayout.BeginHorizontal(GUI.skin.box);
            Enabled.Value = GUILayout.Toggle(Enabled.Value, " Plugin ON (all characters)",
                GUILayout.ExpandWidth(true));
            _showGeneral = GUILayout.Toggle(_showGeneral, " EXTENDED", GUI.skin.button, GUILayout.Width(95));
            GUILayout.EndHorizontal();

            GUILayout.Label("Character being edited:");
            _charScroll = GUILayout.BeginScrollView(_charScroll, GUILayout.Height(78));
            var controllers = JiggleDriver.ActiveControllers;
            bool any = false;
            for (int i = 0; i < controllers.Count; i++)
            {
                var c = controllers[i];
                if (c == null || c.ChaControl == null) continue;
                any = true;
                bool isSel = ReferenceEquals(c, SelectedChar);

                // The selected character is shown by colour - clicking the name
                // selects it. One checkbox per row, and it means what it says:
                // physics on/off for that character.
                var oldColor = GUI.color;
                if (isSel) GUI.color = new Color(0.55f, 1f, 0.6f);

                GUILayout.BeginHorizontal();
                c.SimEnabled = GUILayout.Toggle(c.SimEnabled, "", GUILayout.Width(18));
                if (GUILayout.Button((isSel ? "> " : "  ") + c.CharaName, GUI.skin.label,
                        GUILayout.ExpandWidth(true)))
                    SelectedChar = c;
                GUILayout.Label(c.Bones.Count + "b", GUILayout.Width(38));
                GUILayout.EndHorizontal();

                GUI.color = oldColor;
            }
            if (!any) GUILayout.Label("No characters loaded.");
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("All characters ON"))
                SetPhysicsForAll(true);
            if (GUILayout.Button("All characters OFF"))
                SetPhysicsForAll(false);
            GUILayout.EndHorizontal();

            // Ticks/unticks every zone of the selected character - no hidden
            // global switch, just the same checkboxes you see on each zone.
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("All zones ON") && sel != null)
                SetAllZones(sel, true);
            if (GUILayout.Button("All zones OFF") && sel != null)
                SetAllZones(sel, false);
            GUILayout.EndHorizontal();

            if (!Enabled.Value)
                GUILayout.Label("! Plugin is off - nothing will move.");
            else if (sel != null && !sel.SimEnabled)
                GUILayout.Label("! Physics is off for this character (tick its name).");
        }

        internal static void SetAllZones(BellyThighPhysicsController c, bool on)
        {
            for (int i = 0; i < Jiggle.GroupCount; i++)
                c.GroupOn[i] = on;
        }

        internal static void SetPhysicsForAll(bool on)
        {
            var all = JiggleDriver.ActiveControllers;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null) all[i].SimEnabled = on;
        }

        /// <summary>2. Which body part, and its settings.</summary>
        private void DrawSectionZone()
        {
            var sel = SelectedChar;
            for (int row = 0; row < ZoneRows.Length; row++)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(ZoneRowNames[row], GUILayout.Width(52));
                var ids = ZoneRows[row];
                var names = new string[ids.Length];
                int active = -1;
                for (int i = 0; i < ids.Length; i++)
                {
                    names[i] = Groups[ids[i]].Name;
                    if (sel != null && !sel.GroupOn[ids[i]]) names[i] = "(" + names[i] + ")";
                    if (ids[i] == _zone) active = i;
                }
                int picked = GUILayout.SelectionGrid(active, names, ids.Length);
                if (picked >= 0 && ids[picked] != _zone) _zone = ids[picked];
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("(name) = that zone is switched off");

            GUILayout.Space(6);
            DrawGroupTab(_zone);
        }

        /// <summary>3. Presets of the selected character.</summary>
        private void DrawSectionPresets()
        {
            GUILayout.Label("— Presets (all zones of the selected character) —");
            GUILayout.BeginHorizontal();
            _presetName = GUILayout.TextField(_presetName, GUILayout.ExpandWidth(true));
            if (GUILayout.Button("Save", GUILayout.Width(60)) && SelectedChar != null)
                ExportPreset(SelectedChar, _presetName);
            if (GUILayout.Button("Refresh", GUILayout.Width(64)))
                RefreshPresets();
            GUILayout.EndHorizontal();

            if (_presetFiles.Length == 0)
            {
                GUILayout.Label("No presets yet - type a name and press Save.");
                return;
            }

            _presetScroll = GUILayout.BeginScrollView(_presetScroll, GUILayout.Height(78));
            for (int i = 0; i < _presetFiles.Length; i++)
            {
                var file = _presetFiles[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label(Path.GetFileName(file).Replace(".jelly.txt", ""), GUILayout.ExpandWidth(true));
                if (GUILayout.Button("Load", GUILayout.Width(56)) && SelectedChar != null)
                    ImportPreset(SelectedChar, file);
                // Delete asks twice: the first click arms the button for a
                // few seconds ("Sure?"), the second deletes the file.
                bool armed = _deleteArmed == file && Time.realtimeSinceStartup - _deleteArmedAt < 3f;
                if (GUILayout.Button(armed ? "Sure?" : "X", GUILayout.Width(armed ? 52 : 26)))
                {
                    if (!armed)
                    {
                        _deleteArmed = file;
                        _deleteArmedAt = Time.realtimeSinceStartup;
                    }
                    else
                    {
                        _deleteArmed = null;
                        try { File.Delete(file); } catch { }
                        RefreshPresets();
                        GUILayout.EndHorizontal();
                        break;
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
        }

        /// <summary>Separate window for everything that is NOT a per-zone setting.</summary>
        private void DrawGeneralWindow(int id)
        {
            GUILayout.BeginVertical();
            DrawGeneralTab();
            GUILayout.Space(6);
            if (GUILayout.Button("Close"))
                _showGeneral = false;
            GUILayout.EndVertical();
            GUI.DragWindow();
        }

        private void ValidateSelection()
        {
            var list = JiggleDriver.ActiveControllers;

            // Follow the Workspace selection in Studio, the way BreastPhysics-
            // Controller does - picking the character in the tree is what people
            // expect to switch these settings.
            if (FollowStudioSelection.Value)
            {
                try
                {
                    if (KKAPI.Studio.StudioAPI.InsideStudio)
                    {
                        foreach (var ociChar in KKAPI.Studio.StudioAPI.GetSelectedCharacters())
                        {
                            if (ociChar == null || ociChar.charInfo == null) continue;
                            for (int i = 0; i < list.Count; i++)
                            {
                                if (list[i] != null && list[i].ChaControl == ociChar.charInfo)
                                {
                                    SelectedChar = list[i];
                                    break;
                                }
                            }
                            break; // only the first selected character
                        }
                    }
                }
                catch { /* not in studio / API shape changed - fall through */ }
            }

            if (SelectedChar != null && (SelectedChar.ChaControl == null || !list.Contains(SelectedChar)))
                SelectedChar = null;
            if (SelectedChar == null)
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null && list[i].ChaControl != null) { SelectedChar = list[i]; break; }
        }

        private void DrawGeneralTab()
        {
            GUILayout.Label("— Master —");
            EnableOnNewCharacters.Value = GUILayout.Toggle(EnableOnNewCharacters.Value, " New characters start with physics ON");

            GUILayout.Space(8);
            GUILayout.Label("— Global limits (apply on top of every zone) —");
            MaxOffset.Value = Slider("Max offset", MaxOffset.Value, 0.005f, 0.2f, "0.000", Def(MaxOffset));
            Gravity.Value = Slider("Gravity", Gravity.Value, 0f, 2f, "0.00", Def(Gravity));
            GUILayout.Label("Multiplies every zone's own X/Y/Z gain (the zones are tuned at 10; lower = less motion):");
            AxisLimitX.Value = Slider("All zones X", AxisLimitX.Value, 0f, 10f, "0.00", Def(AxisLimitX));
            AxisLimitY.Value = Slider("All zones Y", AxisLimitY.Value, 0f, 10f, "0.00", Def(AxisLimitY));
            AxisLimitZ.Value = Slider("All zones Z", AxisLimitZ.Value, 0f, 10f, "0.00", Def(AxisLimitZ));

            GUILayout.Space(8);
            GUILayout.Label("— Compatibility —");
            GUILayout.Label("sim: " + JiggleDriver.LastSimSource +
                            "  frame " + JiggleDriver.LastSimFrame +
                            (JiggleDriver.IsSuspended ? "   [SUSPENDED - loading]" : "") +
                            (JiggleDriver.LastError.Length > 0 ? "\nERROR: " + JiggleDriver.LastError : ""));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Pause physics 10s (safe posing)"))
                JiggleDriver.SuspendFor(10f);
            if (GUILayout.Button("Resume now"))
                JiggleDriver.SuspendFor(0f);
            GUILayout.EndHorizontal();
            // NOTE: there is no "Re-apply after constraints" toggle in the
            // UI. Since the offsets are applied from a postfix on
            // Manager.Character.LateUpdate they always land after everything else,
            // so such a switch would control nothing.
            ForeignBackoff.Value = GUILayout.Toggle(ForeignBackoff.Value,
                " Hand over bones other tools keep rewriting");
            if (MeinaForge.MfLog.Entry != null)
                MeinaForge.MfLog.Entry.Value = GUILayout.Toggle(MeinaForge.MfLog.Entry.Value,
                    " Debug mode (log) - off: nothing is written to the log, reports included");
            GUILayout.Label("Offset revert timing - keep 0. Modes 1 and 2 take the\n" +
                            "offset off before the mesh is skinned, so the physics\n" +
                            "is computed but never drawn.");
            RevertMode.Value = GUILayout.SelectionGrid(RevertMode.Value,
                new[] { "0 normal", "1 experimental", "2 experimental" }, 3);
            if (RevertMode.Value != 0)
            {
                GUILayout.Label("! Mode " + RevertMode.Value + " usually makes the physics invisible.");
                if (GUILayout.Button("Set back to 0 (normal)"))
                    RevertMode.Value = 0;
            }

            GUILayout.Space(8);
            GUILayout.Label("— Collisions (master switch; pick zones on their tabs) —");
            UseColliders.Value = GUILayout.Toggle(UseColliders.Value, " Allow body collisions at all");
            if (UseColliders.Value)
            {
                CollisionRadius.Value = Slider("Flesh radius", CollisionRadius.Value, 0.001f, 0.1f, "0.000", Def(CollisionRadius));
                ColliderSize.Value = Slider("Collider size", ColliderSize.Value, 0.25f, 2.5f, "0.00", Def(ColliderSize));
                DrawColliderDebug();
            }

            GUILayout.Space(8);
            GUILayout.Label("— Selected character —");
            if (SelectedChar != null)
            {
                int foreign = JiggleDriver.CountForeign(SelectedChar);
                if (foreign > 0)
                    GUILayout.Label(foreign + " bone(s) are driven by another tool\n" +
                                    "(Timeline / node constraint / FK) - physics released them.\n" +
                                    "'Re-claim bones' takes them back once that tool is gone.");
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Rescan bones") && SelectedChar != null)
                SelectedChar.SetupBones();
            if (GUILayout.Button("Repair pose") && SelectedChar != null)
                SelectedChar.HardRepair();
            if (GUILayout.Button("Re-claim bones") && SelectedChar != null)
                JiggleDriver.ReclaimForeign(SelectedChar);
            if (GUILayout.Button(new GUIContent("Bone report -> log", "Needs Debug mode (log) below")) && SelectedChar != null)
            {
                JiggleDriver.LogBoneReport(SelectedChar);
                SelectedChar.DumpRegionRigNow();
            }
            if (GUILayout.Button("Reset to defaults") && SelectedChar != null)
                SelectedChar.BackToDefault();
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            FollowStudioSelection.Value = GUILayout.Toggle(FollowStudioSelection.Value,
                " Follow the Workspace selection");
        }

        /// <summary>Live collider reach readout - shows whether hand colliders can
        /// actually touch the flesh bones of the selected character.</summary>
        private static void DrawColliderDebug()
        {
            var c = SelectedChar;
            if (c == null || !UseColliders.Value) return;
            var cols = c.Colliders;
            var bones = c.Bones;
            if (cols == null || cols.Length == 0)
            {
                GUILayout.Label("Collider debug: NO colliders found on this character!");
                return;
            }

            float charScale = c.ChaControl != null ? c.ChaControl.transform.lossyScale.y : 1f;
            if (charScale <= 0f) charScale = 1f;
            GUILayout.Label("Collider debug (dist -> nearest flesh bone / reach):");
            for (int k = 0; k < cols.Length; k++)
            {
                var oc = cols[k];
                if (oc.Bone == null) continue;
                float best = float.MaxValue;
                string bestName = "-";
                for (int b = 0; b < bones.Count; b++)
                {
                    var jb = bones[b];
                    if (jb.Bone == null) continue;
                    if (jb.Group != JiggleGroup.Belly && jb.Group != JiggleGroup.Thigh
                        && jb.Group != JiggleGroup.Pussy && jb.Group != JiggleGroup.Calf
                        && jb.Group != JiggleGroup.Butt && jb.Group != JiggleGroup.Back) continue;
                    float d = (jb.Bone.position - oc.Bone.position).magnitude;
                    if (d < best) { best = d; bestName = jb.Bone.name; }
                }
                float reach = oc.Radius * ColliderSize.Value * charScale + CollisionRadius.Value * charScale;
                GUILayout.Label("  " + oc.Bone.name + " -> " + bestName + ": "
                    + best.ToString("0.000") + " / " + reach.ToString("0.000")
                    + (best <= reach ? "  TOUCHING" : ""));
            }
        }

        private void DrawGroupTab(int gi)
        {
            var c = SelectedChar;
            if (c == null)
            {
                GUILayout.Label("No character loaded. Load a character first.");
                GUILayout.FlexibleSpace();
                return;
            }

            if (gi == (int)JiggleGroup.Pupil)
            {
                DrawPupilTab(c);
                return;
            }

            var g = Groups[gi];
            int boneCount = 0;
            var bones = c.Bones;
            for (int i = 0; i < bones.Count; i++)
                if ((int)bones[i].Group == gi) boneCount++;

            int foreign = 0;
            string foreignOwner = "another tool";
            for (int i = 0; i < bones.Count; i++)
                if ((int)bones[i].Group == gi && bones[i].ForeignDriven)
                {
                    foreign++;
                    if (bones[i].ForeignReason != null) foreignOwner = bones[i].ForeignReason;
                }

            GUILayout.BeginHorizontal(GUI.skin.box);
            c.GroupOn[gi] = GUILayout.Toggle(c.GroupOn[gi], " " + g.Name + " physics",
                GUILayout.ExpandWidth(true));
            GUILayout.Label(boneCount + " bones", GUILayout.Width(70));
            GUILayout.EndHorizontal();

            // Which bones this zone actually drives. Without this the only way to
            // tell what a zone does is to move a slider and guess from the mesh -
            // which is how "Belly moves the pelvis" took three rounds to pin down.
            if (boneCount > 0)
            {
                var names = new System.Text.StringBuilder();
                for (int i = 0; i < bones.Count && names.Length < 180; i++)
                    if ((int)bones[i].Group == gi && bones[i].Bone != null)
                        names.Append(bones[i].Bone.name).Append(' ');
                GUILayout.Label(names.ToString());
            }
            int dead = 0;
            for (int i = 0; i < bones.Count; i++)
                if ((int)bones[i].Group == gi && bones[i].Bone == null) dead++;

            int unskinned = 0;
            for (int i = 0; i < bones.Count; i++)
                if ((int)bones[i].Group == gi && bones[i].Bone != null
                    && !c.DrivesSkin(bones[i].Bone)) unskinned++;

            GUILayout.Label("live motion: " + c.GroupMotion[gi].ToString("0.0000") +
                            "   peak: " + c.GroupPeak[gi].ToString("0.0000") +
                            (c.GroupMotion[gi] > 0.0001f ? "  (physics is running)" : "  (idle)"));
            if (unskinned > 0 && boneCount > 0)
                GUILayout.Label("! " + unskinned + " of " + boneCount + " bone(s) deform no flesh -\n" +
                                "they move nothing on screen. Press 'Rescan bones' in Global.");
            if (dead > 0)
                GUILayout.Label(dead + " bone(s) were destroyed (body swapped) -\n" +
                                "press 'Rescan bones' in Global.");
            if (foreign > 0)
                GUILayout.Label("! " + foreign + " of " + boneCount + " bone(s) are driven by " + foreignOwner +
                                "\nand were released - that tool owns them.");
            if (boneCount == 0)
                GUILayout.Label(gi == (int)JiggleGroup.Hair
                    ? "0 bones = this hair already has its own physics."
                    : "0 bones = this character's rig has none for this zone.");

            GUILayout.Space(4);
            c.GroupCollide[gi] = GUILayout.Toggle(c.GroupCollide[gi],
                " Collide with bodies (hands, other characters)");
            if (c.GroupCollide[gi] && !UseColliders.Value)
                GUILayout.Label("! Collisions are off globally - EXTENDED > Collisions.");

            // The zone runs on SoftBody's parameter model. This
            // classic window (main game) shows its main controls; the Studio
            // window shows all of them.
            c.EnsureTissue();
            var t = c.Tissue[gi];
            var d = ZoneDefault(gi);
            GUILayout.Space(6);
            GUILayout.Label("Motion (SoftBody model - every setting is in the Studio window)");
            t.MotionAmount = Slider("Amount", t.MotionAmount, 0f, 6f, "0.00", d.MotionAmount);
            t.JointPhysicsSoftness = Slider("Softness", t.JointPhysicsSoftness, 0f, 100f, "0", d.JointPhysicsSoftness);
            t.QuicknessOffset = Slider("Speed", t.QuicknessOffset, -1f, 1f, "0.00", d.QuicknessOffset);
            t.Bounce = Slider("Bounce", t.Bounce, 0f, 1f, "0.00", d.Bounce);
            t.ResponseSharpness = Slider("Follow body", t.ResponseSharpness, 0f, 100f, "0", d.ResponseSharpness);
            t.InertiaTransfer = Slider("Inertia", t.InertiaTransfer, 0.25f, 4f, "0.00", d.InertiaTransfer);
            t.TissueViscosity = Slider("Drag", t.TissueViscosity, 0f, 100f, "0", d.TissueViscosity);
            c.GroupGrav[gi] = Slider("Gravity", c.GroupGrav[gi], 0f, 2f, "0.00", Def(g.Gravity));
            float hz, zeta, settle;
            JellyTissue.Readout(gi, t, out hz, out zeta, out settle);
            GUILayout.Label(hz.ToString("0.00") + " Hz   damping ratio " + zeta.ToString("0.00") + "   settles in ~" + settle.ToString("0.0") + " s");

            GUILayout.Space(4);
            GUILayout.Label("Direction (1.00 = normal, 0 = locked)");
            c.GroupAxisX[gi] = Slider("Sideways X", c.GroupAxisX[gi], 0f, 10f, "0.00", Def(g.AxisX));
            c.GroupAxisY[gi] = Slider("Up/down Y", c.GroupAxisY[gi], 0f, 10f, "0.00", Def(g.AxisY));
            c.GroupAxisZ[gi] = Slider("Front/back Z", c.GroupAxisZ[gi], 0f, 10f, "0.00", Def(g.AxisZ));

            if (gi == (int)JiggleGroup.Cheek)
            {
                GUILayout.Space(4);
                GUILayout.Label("Cheeks puff out freely; moving INTO the face\n" +
                                "(sideways or up) is scaled by this:");
                c.GroupExtra[gi] = Slider("Inward mult", c.GroupExtra[gi], 0f, 1f, "0.00", Def(g.Extra));
            }

            GUILayout.Space(6);
            GUILayout.Label("Amount: overall strength.  Softness / Speed: the swing period.\n" +
                            "Bounce: how long the wobble lasts.  Follow body: how firmly it is held.\n" +
                            "Gravity: constant sag of this zone.  'def' resets one slider.");

            DrawCommonGroupButtons(c);
        }

        /// <summary>Pupil tab: size effects of the pupil (movement itself is on the Eyes tab).</summary>
        private void DrawPupilTab(BellyThighPhysicsController c)
        {
            int gi = (int)JiggleGroup.Pupil;
            var g = Groups[gi];
            GUILayout.BeginHorizontal(GUI.skin.box);
            c.GroupOn[gi] = GUILayout.Toggle(c.GroupOn[gi], " Pupil size effects", GUILayout.ExpandWidth(true));
            GUILayout.EndHorizontal();
            GUILayout.Label("Size only. Pupil MOVEMENT lives on the Eyes zone.");
            GUILayout.Space(6);
            c.GroupAmp[gi] = Slider("Squeeze", c.GroupAmp[gi], 0f, 3f, "0.00", Def(g.Weight));
            c.GroupAxisX[gi] = Slider("Bulge", c.GroupAxisX[gi], 0f, 2f, "0.00", Def(g.AxisX));
            c.GroupStiff[gi] = Slider("Jelly", c.GroupStiff[gi], 0f, 1f, "0.00", Def(g.Elasticity));

            GUILayout.Space(4);
            GUILayout.Label("Squeeze by:");
            int by = (Mathf.RoundToInt(c.GroupAxisY[gi]) == 1) ? 1 : 0;
            by = GUILayout.SelectionGrid(by, PupilSqueezeByNames, 2);
            c.GroupAxisY[gi] = by;

            PupilMirror.Value = GUILayout.Toggle(PupilMirror.Value, " Mirror R eye (toggle if pupils move in opposite directions)");

            GUILayout.Space(6);
            GUILayout.Label("Squeeze: the pupil is pressed flat - by Lag, along the way it stands\n" +
                            "off its middle (round again as it passes the middle); by Speed,\n" +
                            "along the way the eyes go (round again as they slow before a turn).\n" +
                            "Bulge: how much it widens across the way meanwhile.\n" +
                            "Jelly: the size change follows through a spring - pressed past\n" +
                            "the mark, back past round (0 = at the mark at once, 1 = a long wobble).");

            DrawCommonGroupButtons(c);
        }

        private void DrawCommonGroupButtons(BellyThighPhysicsController c)
        {
            GUILayout.Space(10);
            if (GUILayout.Button("Copy this character's settings to all characters"))
            {
                var list = JiggleDriver.ActiveControllers;
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null && !ReferenceEquals(list[i], c))
                        list[i].CopySettingsFrom(c);
            }
            if (GUILayout.Button("Save this character's settings as defaults"))
                SaveAsDefaults(c);
            GUILayout.FlexibleSpace();
        }

        private static float Slider(string label, float value, float min, float max, string format, float defaultValue)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(100));
            value = GUILayout.HorizontalSlider(value, min, max, GUILayout.ExpandWidth(true));
            GUILayout.Label(value.ToString(format), GUILayout.Width(48));
            if (GUILayout.Button("def", GUILayout.Width(34)))
                value = defaultValue;
            GUILayout.EndHorizontal();
            return value;
        }

        private static float Def(ConfigEntry<float> entry)
        {
            return (float)entry.DefaultValue;
        }
    }
}
