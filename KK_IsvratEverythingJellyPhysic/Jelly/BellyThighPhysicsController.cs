using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ExtensibleSaveFormat;
using KKAPI;
using KKAPI.Chara;
using KKAPI.Studio;
using UnityEngine;
using SbGroupSettings = HS2Studio.SoftBody.SbGroupSettings;
using SbStyle = HS2Studio.SoftBody.SbStyle;

namespace KK_BellyThighPhysics
{
    internal enum JiggleGroup
    {
        Belly = 0,
        Thigh = 1,
        Cheek = 2,
        Biceps = 3,
        Pussy = 4,
        Hair = 5,
        Eyes = 6,
        Neck = 7,
        Calf = 8,
        Chin = 9,
        Brows = 10,
        Lips = 11,
        Nose = 12,
        Forearm = 13,
        Ears = 14,
        Pupil = 15, // pupil size effects (pulse + squash), no bones
        Clothes = 16,
        Back = 17,
        Butt = 18,
        Mouth = 19,
        Breast = 20,
        Shoulder = 21,
        Hips = 22,
        Elbow = 23,
        Knee = 24,
        Fingers = 25,
        Pelvis = 26,  // hips / lower waist flesh, split out of Belly
    }

    internal static class Jiggle
    {
        public const int GroupCount = 27;
        // Save format 8: the "s" array (one stride per zone, Pelvis last) and
        // the per-zone tissue settings under the key "t". Cards of formats 6
        // and 7 load too; a zone or a key they lack keeps its defaults.
        public const int SettingsVersion = 8;
    }

    /// <summary>
    /// Per-character controller. Finds the target deform bones, owns this
    /// character's own physics settings (saved in the scene) and lets
    /// the static <see cref="JiggleDriver"/> apply a spring-damper offset right
    /// before rendering (after every other system has posed the skeleton).
    /// </summary>
    public class BellyThighPhysicsController : CharaCustomFunctionController
    {
        internal sealed class JiggleBone
        {
            public Transform Bone;
            // SkinContact's own colliders this bone skips (not a limb tip, or
            // on its own limb), judged once for the GameCols array they belong
            // to: the limb test walks the parents by name every call.
            public GCol[] SelfSkipFor;
            public bool[] SelfSkip;
            // An accessory node (a_n_*): -1 until judged (the name is read once).
            public int AccNode = -1;
            public JiggleGroup Group;
            public float Weight;         // per-bone amplitude multiplier inside its group
            public float LastAmp;        // self-test trace: the bone's gain this frame

            // Uncensor-only pussy bone (cf_J_Vagina_*): panty meshes are not
            // skinned to these, so they are paused while panties are worn.
            public bool IsUncensorPussy;

            public Vector3 Particle;     // simulated point, world space
            public Vector3 Velocity;     // world space
            public Vector3 BaseLocal;    // clean (game-authored) local position, no offset
            public Vector3 LastSetLocal; // local position we wrote last frame
            public bool HasLast;
            /// <summary>Local position captured at scan time, while nothing was
            /// applied, and never changed afterwards: the pose a hard repair puts
            /// the bone back to (HardRepair).</summary>
            public Vector3 ScanPristine;

            // --- Rotational joints ---------------------------------------
            // Limb joints must SWING, not slide: translating a joint bone pulls
            // the mesh apart between it and its parent (that is what stretched
            // the hands into blobs). These bones are driven by rotation instead,
            // which keeps every bone length intact.
            public bool Rotational;
            public Vector3 TipLocal;        // child position in this bone's space
            public Quaternion BaseLocalRot; // clean local rotation
            public Quaternion LastSetRot;   // rotation we wrote last frame
            /// <summary>The swung rotation the skin was drawn with this frame,
            /// taken off for the simulation and put back for the rigid parts
            /// (accessories) that render after it. RenderFrame says which frame.</summary>
            public Quaternion RenderRot;
            public int RenderFrame = -1;
            public float MaxAngle;          // per-zone swing limit, degrees
            /// <summary>Swing produced by the last simulation, as a local-space
            /// delta. Re-applied in LateUpdate on top of whatever the animator
            /// wrote - without this the animator wipes the swing every frame
            /// before the mesh is skinned and nothing moves at all.</summary>
            public Quaternion AppliedSwing;
            public bool HasSwing;

            /// <summary>Frames whose pose, or whose running state, was not a
            /// number (JellyTissue.Step). Debug log only.</summary>
            public int BadPoseFrames;
            /// <summary>The bone's swing envelopes, before the zone's
            /// strength (JellyTissue.Reach): x the wobble's mean square, y the
            /// mean square of the slow part's own swing (z unused).</summary>
            public Vector3 ReachMs;
            /// <summary>Running mean of that offset: the slow lag behind the
            /// body, drawn apart from the wobble (JellyTissue.Reach).</summary>
            public Vector3 ReachMean;
            /// <summary>What of that slow part holds still - its own running
            /// mean; the rest of it swings (JellyTissue.Reach).</summary>
            public Vector3 ReachHeld;
            /// <summary>Already queued for revert this frame. A flag instead of a
            /// list search: the search ran per bone per frame, i.e. quadratic in
            /// the bone count, on every character.</summary>
            public bool InDirtyList;
            // World-space offset produced by the last simulation. Re-applied in
            // LateUpdate on top of whatever the game wrote there, so bones the
            // game rewrites every frame (all body deform bones) keep the wobble.
            public Vector3 AppliedWorld;
            public bool HasApplied;

            // How many frames in a row our write was overwritten by somebody else.
            // Bones driven by Timeline, NodesConstraints or Studio FK behave like
            // this - the plugin backs off from them completely instead of fighting
            // (and corrupting their state).
            public int ForeignFrames;
            /// <summary>Who took this bone, for the GUI and the log.</summary>
            public string ForeignReason;
            public bool ForeignDriven;

            /// <summary>Total vertex weight this bone carries in the body/head
            /// mesh, measured at scan time. Zero means moving it deforms nothing -
            /// the one failure mode that looks exactly like working physics from
            /// every other angle.</summary>
            public float MeshWeight;

            // --- Carried offset ------------------------------------------
            /// <summary>Bone whose offset this one rides along with.
            ///
            /// Some parts must travel WITH their surroundings instead of wobbling
            /// on their own spring. Nipples are the clear case: their vertices
            /// hang off cf_s_bnip*, which are not children of the bust deform
            /// bones, so the breast moved and the nipple stayed - it popped out as
            /// a cone on the way up and sank into the breast on the way down.
            /// A separate spring per nipple would not fix that either: two springs
            /// with the same settings still drift apart by a frame or two, and on
            /// a nipple that is already visible.</summary>
            public JiggleBone CarrySource;
            public float CarryScale;
            /// <summary>True: no spring of its own, pure follower (nipples).
            /// False: own spring PLUS a share of the source's offset, which is how
            /// the crotch keeps up with the belly instead of being folded under
            /// it.</summary>
            public bool CarrySolo;
            /// <summary>Rest pose a pure follower is measured from.
            ///
            /// It is NOT re-read from the transform while an offset is applied. The
            /// generic path captures `bone.localPosition` as the clean base every
            /// frame, which is safe only because the ownership test can tell our
            /// value from the game's. Nipple bones are also written by the game's
            /// own nipple size / stand system in small increments, and against
            /// those the test is a coin flip: lose it once and our own offset
            /// becomes the new base, then grows every frame. That is a bone frozen
            /// far from where it belongs and stretched - with no spring state to
            /// reset, so nothing recovers it. A follower has no state worth
            /// preserving, so it gets an anchor that cannot accumulate instead.</summary>
            public Vector3 CarryBase;
            public bool HasCarryBase;

            // --- Tissue model (JellyTissue) -------------------
            /// <summary>Position along the zone's own bone chain, 0 = root,
            /// 1 = tip; -1 when the zone has no chain on this rig.</summary>
            public float ChainT = -1f;
            /// <summary>Side of the body: 0 left, 1 centre, 2 right. Coupling
            /// inside a zone never mixes the two sides.</summary>
            public int Bucket = 1;
            public bool HasPrevTarget;
            public Vector3 PrevTarget;
            public Vector3 TargetVel;
            public Vector3 TargetVelRaw;
            /// <summary>Time since the pose last changed (JellyTissue.Step: a
            /// pose updated every few frames is sampled at its own rate).</summary>
            public float SampleSpan;
            /// <summary>The last pose sample moved the bone.</summary>
            public bool SampleMoved;
            /// <summary>The time between the pose's last two changes, and the
            /// time since its last change (a stop does not restart it).</summary>
            public float SampleGap;
            public float SinceChange;
            /// <summary>Relative state after the last step, character axes.</summary>
            public Vector3 LocalX;
            public Vector3 LocalU;
            public float BraceLevel;

            // --- Joints (swing bones) ------------------------------------
            /// <summary>How the joint may bend: 0 free, 3 a finger joint (it
            /// bends around the knuckle line only, never sideways, and barely
            /// backwards).</summary>
            public int Hinge;
            /// <summary>Share of the zone's swing cap this joint gets.</summary>
            public float CapMul = 1f;
            /// <summary>Finger joints: index and little finger roots - the
            /// knuckle line is the axis every finger bends around.</summary>
            public Transform KnuckleA, KnuckleB;
            /// <summary>0 left, 1 right.</summary>
            public int Side;
            /// <summary>How far behind its straight line the drawn joint still
            /// sits this frame, degrees (the self-test's "hinge back").</summary>
            public float StopBackDeg;
            /// <summary>Knee and elbow flesh: the three joints of its limb (hip,
            /// knee, ankle / shoulder, elbow, wrist). The flesh may not slide
            /// along the limb - that reads as the joint stretching.</summary>
            public Transform LimbTop, LimbMid, LimbLow;
/// <summary>Debug mode (log): the swing shown last frame (degrees),
/// how straight the joint was (0..1) and the summed change of the
/// swing since the last summary.</summary>
public float DbgAngle, DbgStraight, DbgJitter;
            /// <summary>Debug mode: the bone's local position as the revert
            /// (start of the simulation) and the re-apply (LateUpdate) found
            /// it, and whether each took it for our own write (1) or
            /// somebody else's (0).</summary>
            public Vector3 DbgRevertCur, DbgReapplyCur, DbgSimCur;
            public float DbgRevertOurs, DbgReapplyOurs;
            /// <summary>What the bone held when the revert / the re-apply
            /// last looked at it (CleanPose).</summary>
            public Vector3 RevertSeen, ReapplySeen;
            public bool HasRevertSeen, HasReapplySeen;

            // --- Skin contact (bone engine) -------------------------------
            /// <summary>Skin vertices this bone carries, in its bind space - the
            /// flesh surface the contact is tested on (the bone itself sits
            /// centimetres inside: a belly bone is ~8 cm under the skin).</summary>
            public Vector3[] SampleBind;
            /// <summary>The skin's outward normal at each sample, in the same
            /// bind space (null when the mesh has none): which side of the
            /// skin a body stands on.</summary>
            public Vector3[] SampleNormalBind;
            public Matrix4x4 SampleBindpose;
            public Vector3 SampleCenterBind;
            public float SampleRadius;
            public bool HasSamples;
            /// <summary>How far the touching bodies hold this bone's flesh
            /// off its rest pose right now (world), SkinContact. The flesh's
            /// spring works around it (JellyTissue.Step).</summary>
            public Vector3 ContactHold;
        }

        /// <summary>One of the game's DynamicBoneColliders as a capsule, read
        /// once a frame (the same sources the mesh contact uses).</summary>
        internal sealed class GCol
        {
            public DynamicBoneCollider Db;
            public bool Tip;
            public Vector3 P0, P1, V0, V1;
            public float R;
            public int Frame = -1;
            public bool Ok;
            public bool HasPrev;

            public bool Update(int frame, float dt, float charScale)
            {
                if (Frame == frame) return Ok;
                // A speed only between consecutive frames: after frames without
                // a contact query (a pause, everyone off) the move of several
                // frames would read as one frame's.
                if (Frame != frame - 1) HasPrev = false;
                Frame = frame;
                Ok = false;
                if (Db == null || !Db.enabled || !Db.gameObject.activeInHierarchy) { HasPrev = false; return false; }
                var tr = Db.transform;
                float r = Db.m_Radius * Mathf.Abs(tr.lossyScale.x);
                if (r < 1e-5f) { HasPrev = false; return false; }
                Vector3 c0 = Db.m_Center, c1 = Db.m_Center;
                float half = Db.m_Height * 0.5f - Db.m_Radius;
                if (half > 0f)
                {
                    switch (Db.m_Direction)
                    {
                        case DynamicBoneCollider.Direction.X: c0.x -= half; c1.x += half; break;
                        case DynamicBoneCollider.Direction.Y: c0.y -= half; c1.y += half; break;
                        default: c0.z -= half; c1.z += half; break;
                    }
                }
                Vector3 p0 = tr.TransformPoint(c0), p1 = tr.TransformPoint(c1);
                if (HasPrev && dt > 0f)
                {
                    V0 = (p0 - P0) / dt;
                    V1 = (p1 - P1) / dt;
                    // A pose snap or a dragged character is not a push
                    // (faster than SbMain.BoneFastestMps, 3 m/s).
                    float lim = HS2Studio.SoftBody.SbMain.BoneFastestMps * charScale;
                    if (V0.sqrMagnitude > lim * lim) V0 = Vector3.zero;
                    if (V1.sqrMagnitude > lim * lim) V1 = Vector3.zero;
                }
                else { V0 = Vector3.zero; V1 = Vector3.zero; }
                P0 = p0; P1 = p1; R = r;
                HasPrev = true;
                Ok = true;
                return true;
            }
        }

        /// <summary>Simple sphere collider (own math - the game's
        /// DynamicBoneCollider.Collide only works when driven by a DynamicBone).</summary>
        internal struct OwnCol
        {
            public Transform Bone;
            public float Radius;
            /// <summary>Hands and forearms. Only these press into the character's
            /// OWN flesh - the torso/leg colliders would otherwise have the right
            /// thigh permanently shoving the left one (they sit centimetres apart),
            /// which pins the offset at the clamp and looks like broken physics.
            /// For other characters every collider is used.</summary>
            public bool IsLimbTip;
            /// <summary>Collider speed this frame (world), for the push.</summary>
            public Vector3 Vel;
            public Vector3 Prev;
            public bool HasPrev;
            public int VelFrame;
        }

        // name -> (group, weight)
        // Thigh weights are top-heavy on purpose: cf_s_thigh01 is the upper/inner
        // thigh where the soft tissue is; cf_s_thigh03 sits at the knee and only
        // rides along with a small share (CarryDefs), so knees stay solid. Pussy
        // bones beyond cf_j_kokan come from uncensors and are simply skipped when
        // not present.
        private static readonly object[][] BoneDefs =
        {
            // Belly: lower/front torso. The waist bones deform belly and lower
            // back alike (one bone drives both), so 'Back' takes the bones that
            // sit higher up the spine, where the back really is.
            // cf_s_waist01 sits at the PELVIS, not the belly: driven from the
            // Belly zone, the belly slider would move the hips. Belly takes the
            // actual abdomen.
            // MEASURED, not assumed (rig dump):
            //   cf_s_spine01  mesh 265  parents cf_j_spine01 < cf_j_hips   <- navel
            //   cf_s_waist02  mesh 602  parents cf_j_waist02 < cf_j_waist01 < cf_j_hips
            //   cf_s_waist01  mesh 255  parents cf_j_waist01 < cf_j_hips
            // cf_s_waist02 is both the heaviest bone of the lower torso and the one
            // hanging off the pelvis chain - so a Belly zone containing it moves the
            // hips no matter how low its weight, because it simply owns more mesh
            // than the navel bone does. Belly is the navel bone alone.
            new object[] { "cf_s_spine01",       JiggleGroup.Belly,  1.00f },

            new object[] { "cf_s_waist01",       JiggleGroup.Pelvis, 1.00f },
            new object[] { "cf_s_waist02",       JiggleGroup.Pelvis, 1.00f },

            new object[] { "cf_s_spine02",       JiggleGroup.Back,   1.00f },
            // Upper chest: a quarter, or its motion shows above the breasts.
            new object[] { "cf_s_spine03",       JiggleGroup.Back,   0.25f },

            new object[] { "cf_s_siri_L",        JiggleGroup.Butt,   1.00f },
            new object[] { "cf_s_siri_R",        JiggleGroup.Butt,   1.00f },

            // Breasts. The vanilla physics lives on the cf_d_bust* DynamicBone
            // chain (rotations) and BreastPhysicsController only tunes that
            // chain's parameters - neither writes these deform bones, and we only
            // write positions, so this layers on top instead of fighting it.
            // Weights grow TOWARDS THE TIP. The other way round would put the
            // biggest travel on the base bone: the whole breast would slide as one
            // lump at its root while the tip barely moves - "it shifts at one
            // point near the base". Soft tissue does the opposite, the far end
            // travels furthest, and the graded chain is what reads as jelly.
            new object[] { "cf_s_bust00_L",      JiggleGroup.Breast, 0.15f },
            new object[] { "cf_s_bust00_R",      JiggleGroup.Breast, 0.15f },
            new object[] { "cf_s_bust01_L",      JiggleGroup.Breast, 0.35f },
            new object[] { "cf_s_bust01_R",      JiggleGroup.Breast, 0.35f },
            new object[] { "cf_s_bust02_L",      JiggleGroup.Breast, 0.70f },
            new object[] { "cf_s_bust02_R",      JiggleGroup.Breast, 0.70f },
            new object[] { "cf_s_bust03_L",      JiggleGroup.Breast, 1.00f },
            new object[] { "cf_s_bust03_R",      JiggleGroup.Breast, 1.00f },

            new object[] { "cf_s_thigh01_L",     JiggleGroup.Thigh,  1.00f },
            new object[] { "cf_s_thigh01_R",     JiggleGroup.Thigh,  1.00f },
            // cf_s_thigh02 / 03 ride cf_s_thigh01 (CarryDefs, 70 / 30 %)
            // instead of three separate springs - those would drift out of phase,
            // each sit on its ceiling and bend the thigh into angular waves.

            new object[] { "cf_J_CheekLow_s_L",  JiggleGroup.Cheek,  1.00f },
            new object[] { "cf_J_CheekLow_s_R",  JiggleGroup.Cheek,  1.00f },
            new object[] { "cf_J_CheekUp_s_L",   JiggleGroup.Cheek,  0.45f },
            new object[] { "cf_J_CheekUp_s_R",   JiggleGroup.Cheek,  0.45f },

            new object[] { "cf_J_ChinLow",       JiggleGroup.Chin,   1.00f },
            new object[] { "cf_J_ChinTip_Base",  JiggleGroup.Chin,   1.00f },

            new object[] { "cf_s_arm01_L",       JiggleGroup.Biceps, 1.00f },
            new object[] { "cf_s_arm01_R",       JiggleGroup.Biceps, 1.00f },
            new object[] { "cf_s_arm02_L",       JiggleGroup.Biceps, 0.50f },
            new object[] { "cf_s_arm02_R",       JiggleGroup.Biceps, 0.50f },

            new object[] { "cf_j_kokan",         JiggleGroup.Pussy,  0.80f },
            new object[] { "cf_J_Vagina_root",   JiggleGroup.Pussy,  1.00f },
            new object[] { "cf_J_Vagina_B",      JiggleGroup.Pussy,  0.60f },
            new object[] { "cf_J_Vagina_F",      JiggleGroup.Pussy,  0.60f },
            new object[] { "cf_J_Vagina_L",      JiggleGroup.Pussy,  0.60f },
            new object[] { "cf_J_Vagina_R",      JiggleGroup.Pussy,  0.60f },
            // NOTE: the anus bones are deliberately NOT simulated: another
            // plugin (Better Penetration and friends drive exactly these) owns
            // them, and two owners of one bone fight. We step aside.

            // The Eyes zone moves these bones like any flesh bone; their wobble
            // also moves the pupils' texture offset (ApplyEyeUv in the driver).
            new object[] { "cf_J_Eye_tx_L",      JiggleGroup.Eyes,   1.00f },
            new object[] { "cf_J_Eye_tx_R",      JiggleGroup.Eyes,   1.00f },

            // Head bobble: deform head bone moves the head mesh (with face)
            // relative to the skeleton.
            new object[] { "cf_s_head",          JiggleGroup.Neck,   1.00f },

            // Where the limbs meet the body. These are the SKELETON roots of the
            // arm and the leg, so an offset here sways the whole limb, exactly
            // like the neck bone sways the whole head. Using the cf_s_ deform
            // bones instead only squashed the shoulder/hip mesh in place.
            // Safe to drive: Studio FK writes rotations only, and the animator
            // rewrites these every frame, which our base tracking follows.
            new object[] { "cf_j_arm00_L",       JiggleGroup.Shoulder, 1.00f },
            new object[] { "cf_j_arm00_R",       JiggleGroup.Shoulder, 1.00f },
            new object[] { "cf_s_shoulder02_L",  JiggleGroup.Shoulder, 0.80f },
            new object[] { "cf_s_shoulder02_R",  JiggleGroup.Shoulder, 0.80f },

            // Hips: the flesh at the hip (cf_s_leg, a leaf no solver reads) and,
            // the leg root itself. A swing folded into its own base would freeze
            // cf_j_thigh00; the ownership test in ReapplyStored and the swing
            // rail rule that out.
            new object[] { "cf_s_leg_L",         JiggleGroup.Hips,   1.00f },
            new object[] { "cf_s_leg_R",         JiggleGroup.Hips,   1.00f },
            // The leg root swings, like cf_j_arm00 does for the arm, so the whole
            // leg sways and not only the flesh at the hip. Rotation only (the
            // swing is laid on the joint's rotation and taken off before the
            // next pose is read), so IK and FK never see it.
            new object[] { "cf_j_thigh00_L",     JiggleGroup.Hips,   1.00f },
            new object[] { "cf_j_thigh00_R",     JiggleGroup.Hips,   1.00f },

            // Elbow / knee: the flesh around the joint only. The joint itself
            // (cf_j_forearm01, cf_j_leg01, the ankle cf_j_leg03) is bone and
            // never swings: a knee swung by a spring sat at its rail on every
            // brisk move and the kneecap flickered ("the top of the knee
            // shakes as if the textures were stuck").
            new object[] { "cf_s_elbo_L",        JiggleGroup.Elbow,  1.00f },
            new object[] { "cf_s_elbo_R",        JiggleGroup.Elbow,  1.00f },
            new object[] { "cf_s_elboback_L",    JiggleGroup.Elbow,  0.45f },
            new object[] { "cf_s_elboback_R",    JiggleGroup.Elbow,  0.45f },
            new object[] { "cf_s_kneeB_L",       JiggleGroup.Knee,   1.00f },
            new object[] { "cf_s_kneeB_R",       JiggleGroup.Knee,   1.00f },

            // Fingers: each finger's root joint, so the finger sways as a whole.
            new object[] { "cf_j_thumb01_L",     JiggleGroup.Fingers, 0.80f },
            new object[] { "cf_j_thumb01_R",     JiggleGroup.Fingers, 0.80f },
            new object[] { "cf_j_index01_L",     JiggleGroup.Fingers, 1.00f },
            new object[] { "cf_j_index01_R",     JiggleGroup.Fingers, 1.00f },
            new object[] { "cf_j_middle01_L",    JiggleGroup.Fingers, 1.00f },
            new object[] { "cf_j_middle01_R",    JiggleGroup.Fingers, 1.00f },
            new object[] { "cf_j_ring01_L",      JiggleGroup.Fingers, 0.90f },
            new object[] { "cf_j_ring01_R",      JiggleGroup.Fingers, 0.90f },
            new object[] { "cf_j_little01_L",    JiggleGroup.Fingers, 0.80f },
            new object[] { "cf_j_little01_R",    JiggleGroup.Fingers, 0.80f },
            // Middle joints: the finger whips root to tip. Hinges - they bend
            // only towards the palm, never sideways.
            new object[] { "cf_j_index02_L",     JiggleGroup.Fingers, 0.80f },
            new object[] { "cf_j_index02_R",     JiggleGroup.Fingers, 0.80f },
            new object[] { "cf_j_middle02_L",    JiggleGroup.Fingers, 0.80f },
            new object[] { "cf_j_middle02_R",    JiggleGroup.Fingers, 0.80f },
            new object[] { "cf_j_ring02_L",      JiggleGroup.Fingers, 0.75f },
            new object[] { "cf_j_ring02_R",      JiggleGroup.Fingers, 0.75f },
            new object[] { "cf_j_little02_L",    JiggleGroup.Fingers, 0.70f },
            new object[] { "cf_j_little02_R",    JiggleGroup.Fingers, 0.70f },

            // Calves: upper calf carries the muscle, cf_s_leg03 sits at the
            // ankle and is excluded so ankles stay solid.
            new object[] { "cf_s_leg01_L",       JiggleGroup.Calf,   1.00f },
            new object[] { "cf_s_leg01_R",       JiggleGroup.Calf,   1.00f },
            new object[] { "cf_s_leg02_L",       JiggleGroup.Calf,   0.50f },
            new object[] { "cf_s_leg02_R",       JiggleGroup.Calf,   0.50f },

            new object[] { "cf_J_Mayu_L",        JiggleGroup.Brows,  1.00f },
            new object[] { "cf_J_Mayu_R",        JiggleGroup.Brows,  1.00f },
            new object[] { "cf_J_MayuTip_s_L",   JiggleGroup.Brows,  0.70f },
            new object[] { "cf_J_MayuTip_s_R",   JiggleGroup.Brows,  0.70f },

            new object[] { "cf_J_MouthLow",      JiggleGroup.Lips,   1.00f },
            new object[] { "cf_J_Mouthup",       JiggleGroup.Lips,   0.70f },
            new object[] { "cf_J_Mouth_L",       JiggleGroup.Lips,   0.80f },
            new object[] { "cf_J_Mouth_R",       JiggleGroup.Lips,   0.80f },

            // Whole mouth: the base bones carry the entire mouth (lips, corners,
            // inner mouth) as one piece.
            new object[] { "cf_J_MouthBase_ty",  JiggleGroup.Mouth,  1.00f },
            new object[] { "cf_J_MouthBase_rx",  JiggleGroup.Mouth,  0.70f },

            new object[] { "cf_J_Nose_tip",      JiggleGroup.Nose,   1.00f },
            new object[] { "cf_J_NoseBridge_ty", JiggleGroup.Nose,   0.40f },

            // Forearm flesh (elbow to wrist), wrist bone excluded.
            new object[] { "cf_s_forearm01_L",   JiggleGroup.Forearm, 1.00f },
            new object[] { "cf_s_forearm01_R",   JiggleGroup.Forearm, 1.00f },
            new object[] { "cf_s_forearm02_L",   JiggleGroup.Forearm, 0.60f },
            new object[] { "cf_s_forearm02_R",   JiggleGroup.Forearm, 0.60f },

            // The ear base moves the WHOLE ear (incl. attached accessories, which
            // otherwise visually detach); lobe/top add only a light extra flex.
            new object[] { "cf_J_EarBase_ry_L",  JiggleGroup.Ears,   1.00f },
            new object[] { "cf_J_EarBase_ry_R",  JiggleGroup.Ears,   1.00f },
            new object[] { "cf_J_EarLow_L",      JiggleGroup.Ears,   0.35f },
            new object[] { "cf_J_EarLow_R",      JiggleGroup.Ears,   0.35f },
            new object[] { "cf_J_EarUp_L",       JiggleGroup.Ears,   0.35f },
            new object[] { "cf_J_EarUp_R",       JiggleGroup.Ears,   0.35f },
        };

        /// <summary>
        /// follower bone, source bone, share of the source's offset, solo.
        ///
        /// Resolved after the main pass, so the source is always simulated first
        /// (followers are appended at the end of the bone list).
        /// </summary>
        private static readonly object[][] CarryDefs =
        {
            // MEASURED (rig dump). The nipple chain and the breast tip deform bone
            // are SIBLINGS, both children of the joint cf_j_bust03_L:
            //   cf_s_bust03_L  mesh 283  parent cf_j_bust03_L
            //   cf_d_bnip01_L  mesh   0  parent cf_j_bust03_L
            //     +- cf_s_bnip01_L   mesh  64
            //     +- cf_s_bnip025_L  mesh  85
            //     +- cf_j_bnip02root_L -> cf_s_bnip02_L -> cf_j_bnip02_L  mesh 180
            // So the nipple inherits nothing from the bone that moves the breast
            // surface - the surface travelled and the nipple stayed, which is the
            // cone on the way up and the dent on the way down.
            //
            // Carry the chain ROOT, not the leaves. Driving individual cf_s_bnip*
            // bones moved parts of the nipple and not others, which sheared it into
            // the flat shelf seen on screen. One rigid piece is what is wanted.
            new object[] { "cf_d_bnip01_L",  "cf_s_bust03_L", 1.00f, true },
            new object[] { "cf_d_bnip01_R",  "cf_s_bust03_R", 1.00f, true },
            // The thigh on bones is one piece as well - its middle and its
            // knee end ride the upper thigh's offset in phase, fading towards the
            // knee, so the motion reaches down to the knee without a step. The
            // knee end 30 %: the knee flesh below it (cf_s_kneeB, the calf) has
            // springs of its own, and a bigger share sheared the knee.
            new object[] { "cf_s_thigh02_L", "cf_s_thigh01_L", 0.70f, true },
            new object[] { "cf_s_thigh02_R", "cf_s_thigh01_R", 0.70f, true },
            new object[] { "cf_s_thigh03_L", "cf_s_thigh01_L", 0.30f, true },
            new object[] { "cf_s_thigh03_R", "cf_s_thigh01_R", 0.30f, true },

            // Same relationship at the crotch: cf_j_kokan hangs off the JOINT
            // cf_j_waist02, not off cf_s_waist02 (mesh 602) which is what actually
            // deforms the surrounding flesh. So the crotch has to be carried too,
            // or everything around it moves and it does not.
            new object[] { "cf_j_kokan",       "cf_s_waist02", 0.70f, false },
            new object[] { "cf_J_Vagina_root", "cf_s_waist02", 0.70f, false },
            new object[] { "cf_J_Vagina_B",    "cf_s_waist02", 0.70f, false },
            new object[] { "cf_J_Vagina_F",    "cf_s_waist02", 0.70f, false },
            new object[] { "cf_J_Vagina_L",    "cf_s_waist02", 0.70f, false },
            new object[] { "cf_J_Vagina_R",    "cf_s_waist02", 0.70f, false },

            // Accessories on the limbs (bracelets, armbands, garters, anklets)
            // when that limb runs on BONES: the accessory node is not a child
            // of the flesh bones, so the flesh would move and the bracelet
            // stand still in it. It takes the same offset as its segment (the
            // limb zones move as one piece). On mesh the accessory follows
            // the skin instead (SbAccessoryFollow) and these stay at zero.
            new object[] { "a_n_arm_L",   "cf_s_arm01_L",     1.00f, true },
            new object[] { "a_n_arm_R",   "cf_s_arm01_R",     1.00f, true },
            new object[] { "a_n_elbo_L",  "cf_s_forearm01_L", 0.70f, true },
            new object[] { "a_n_elbo_R",  "cf_s_forearm01_R", 0.70f, true },
            new object[] { "a_n_wrist_L", "cf_s_forearm02_L", 1.00f, true },
            new object[] { "a_n_wrist_R", "cf_s_forearm02_R", 1.00f, true },
            new object[] { "a_n_leg_L",   "cf_s_thigh02_L",   1.00f, true },
            new object[] { "a_n_leg_R",   "cf_s_thigh02_R",   1.00f, true },
            new object[] { "a_n_knee_L",  "cf_s_thigh03_L",   0.80f, true },
            new object[] { "a_n_knee_R",  "cf_s_thigh03_R",   0.80f, true },
            new object[] { "a_n_ankle_L", "cf_s_leg02_L",     0.70f, true },
            new object[] { "a_n_ankle_R", "cf_s_leg02_R",     0.70f, true },
        };

        /// <summary>
        /// Followers matched by NAME FRAGMENT instead of an exact name, for bones
        /// that only exist on some rigs and are spelled differently on each.
        ///
        /// The anus bones come from the uncensor, not from the game - there is no
        /// such bone in Assembly-CSharp at all, so a fixed list cannot cover them.
        /// They are also deliberately never simulated: Better Penetration drives
        /// exactly these, and our spring fighting it is what made the anus pop out
        /// and stay out, unfixable by any reset. A pure follower has no spring and
        /// no state - it simply keeps the part travelling with the crotch flesh
        /// instead of being left behind while everything around it moves.
        /// </summary>
        private static readonly object[][] CarryNameDefs =
        {
            new object[] { "anus", "cf_j_kokan", 0.85f },
            new object[] { "anal", "cf_j_kokan", 0.85f },
        };

        /// <summary>Body root the current bone list was built from. Studio can
        /// rebuild a character's body after our scan (uncensor, clothes, scene
        /// load) - the old transforms are then dead and physics silently stops
        /// until the character is reloaded by hand. Comparing this catches it.</summary>
        internal GameObject ScannedBodyRoot;
        internal float LastValidateAt = -1000f;
        /// <summary>How many IK handles were active at scan time.</summary>
        internal int ScannedIkCount;

        /// <summary>Number of active Studio IK handles on this character.</summary>
        internal int CountActiveIk()
        {
            try
            {
                var oci = ChaControl.GetOCIChar();
                if (oci == null || oci.listIKTarget == null) return 0;
                int n = 0;
                foreach (var ik in oci.listIKTarget)
                    if (ik != null && ik.active) n++;
                return n;
            }
            catch { return 0; }
        }

        private readonly List<JiggleBone> _bones = new List<JiggleBone>();
        // Guards against the same transform being driven twice (a second driver
        // would read the offset pose and remember it as "clean" - permanent
        // corruption). Clothes in KK carry a COPY of the body skeleton, so this
        // is a real risk.
        private readonly HashSet<Transform> _usedBones = new HashSet<Transform>();
        /// <summary>Transforms a DynamicBone of the character moves (see
        /// <see cref="CollectDynamicBoneDriven"/>): no zone takes them.</summary>
        private readonly HashSet<Transform> _dbDriven = new HashSet<Transform>();
        /// <summary>Zone bones of this scan left to a DynamicBone, for the
        /// setup note.</summary>
        private readonly List<string> _dbLeft = new List<string>();
        /// <summary>Every transform of the body+head skeleton, by identity. Hair
        /// and clothes walks skip these instead of guessing from bone names.</summary>
        private readonly HashSet<Transform> _bodySkeleton = new HashSet<Transform>();
        internal List<JiggleBone> Bones { get { return _bones; } }
        internal OwnCol[] Colliders { get; private set; }

        // --- Strength per zone (panel) ----------------------------------
        /// <summary>One strength per zone, on top of the zone's own settings
        /// (presets stay recognisable), and one for the whole character.
        /// Mesh regions use the strength of their zone. Saved with the
        /// character (key "zg": master, then one per zone).</summary>
        internal readonly float[] ZoneGain = NewGains();
        internal float MasterGain = 1f;

        /// <summary>Physics style per zone (SbStyle: 0 Soft, 1 Standard,
        /// 2 Realistic; Game is the zone switched off). Saved with the
        /// character, key "zst".</summary>
        internal readonly int[] ZoneStyle = NewStyles();

        private static int[] NewStyles()
        {
            var s = new int[Jiggle.GroupCount];
            for (int i = 0; i < s.Length; i++) s[i] = 1;
            return s;
        }

        private static float[] NewGains()
        {
            var g = new float[Jiggle.GroupCount];
            for (int i = 0; i < g.Length; i++) g[i] = 1f;
            return g;
        }

        /// <summary>SoftBody mesh region (0 breast ... 5 forearm, 6 belly) ->
        /// the zone whose strength it takes.</summary>
        internal static int ZoneOfRegion(int region)
        {
            switch (region)
            {
                case 0: return (int)JiggleGroup.Breast;
                case 1: return (int)JiggleGroup.Butt;
                case 2: return (int)JiggleGroup.Thigh;
                case 3: return (int)JiggleGroup.Calf;
                case 4: return (int)JiggleGroup.Biceps;
                case 6: return (int)JiggleGroup.Belly;
                default: return (int)JiggleGroup.Forearm;
            }
        }

        /// <summary>The top of the strength: the overall slider, each zone's
        /// and their product (GainOf) end at 200 %. The engines are tuned so
        /// that 100 % is already full and 200 % the most anyone needs.</summary>
        internal const float GainTop = 2f;

        internal float GainOf(int zone)
        {
            return Mathf.Min(GainTop, MasterGain * (zone >= 0 && zone < ZoneGain.Length ? ZoneGain[zone] : 1f));
        }

        internal float GainOfRegion(int region)
        {
            return GainOf(ZoneOfRegion(region));
        }

        private List<object> ExportGains()
        {
            var l = new List<object> { MasterGain };
            for (int i = 0; i < ZoneGain.Length; i++) l.Add(ZoneGain[i]);
            return l;
        }

        private void ImportGains(object raw)
        {
            var l = raw as System.Collections.IList;
            if (l == null || l.Count < 1) return;
            try
            {
                // Up to 200 % (GainTop): a scene saved higher loads at 200 %.
                MasterGain = Mathf.Clamp(Convert.ToSingle(l[0]), 0f, GainTop);
                for (int i = 0; i < ZoneGain.Length && i + 1 < l.Count; i++)
                    ZoneGain[i] = Mathf.Clamp(Convert.ToSingle(l[i + 1]), 0f, GainTop);
            }
            catch { }
        }

        internal void ResetGains()
        {
            MasterGain = 1f;
            for (int i = 0; i < ZoneGain.Length; i++) ZoneGain[i] = 1f;
        }

        /// <summary>The game's colliders on this character (contact sources).</summary>
        internal GCol[] GameCols = new GCol[0];

        /// <summary>Bones pushed by a contact in the last frame that had one,
        /// and when that was - for the window's live readout.</summary>
        internal int ContactHits;
        internal int ContactLastCount;
        internal float ContactLastAt = -100f;

        // Eye material UV state: the Eyes zone's wobble also moves the pupils'
        // texture offset (ApplyEyeUv).
        internal EyeLookMaterialControll[] EyeMats;
        internal Vector2[] EyeBase;
        internal Vector2[] EyeLastSet;
        internal Vector2[] EyeBaseScale;
        internal Vector2[] EyeLastSetScale;
        internal bool[] EyeHas;
        internal float[] EyeFlip; // -1 for the mirrored (R) eye material

        // Smoothed pupil size animation state (ease-in / ease-out): the size
        // change along X and Y and their rates.
        internal float PupilXSm;
        internal float PupilXVel;
        internal float PupilYSm;
        internal float PupilYVel;

        // Self-test: this frame's eye speed gauge (0..1), drawn eye offset (share
        // of its ceiling) and the size change laid on the eye texture along X and Y.
        internal float EyeWobNow;
        internal float EyeUvNow;
        internal float PupilXNow;
        internal float PupilYNow;

        // ---- Per-character settings (saved in the scene) ----
        public bool SimEnabled;
        /// <summary>Whether physics was running last frame - used to notice the
        /// moment it is switched off, so the pose can be rebuilt instead of frozen
        /// wherever the wobble happened to be.</summary>
        internal bool WasSimEnabled;
        internal readonly bool[] GroupOn = new bool[Jiggle.GroupCount];
        internal readonly float[] GroupAmp = new float[Jiggle.GroupCount];    // Weight (0..3)
        internal readonly float[] GroupStiff = new float[Jiggle.GroupCount];  // Elasticity (0..1)
        internal readonly float[] GroupDamp = new float[Jiggle.GroupCount];   // Dampening (0..1)
        internal readonly float[] GroupRigid = new float[Jiggle.GroupCount];  // Stiffness (0..1)
        internal readonly float[] GroupGrav = new float[Jiggle.GroupCount];   // Gravity (0..2)
        internal readonly float[] GroupAxisX = new float[Jiggle.GroupCount];  // per-axis gain (0..2)
        internal readonly float[] GroupAxisY = new float[Jiggle.GroupCount];
        internal readonly float[] GroupAxisZ = new float[Jiggle.GroupCount];
        internal readonly float[] GroupExtra = new float[Jiggle.GroupCount];  // group-specific (Cheek: inward mult)
        /// <summary>Per-zone collision switch - collisions are decided per body
        /// part, not globally.</summary>
        internal readonly bool[] GroupCollide = new bool[Jiggle.GroupCount];
        /// <summary>Largest offset actually applied per zone this frame - shown in
        /// the GUI so it is obvious whether the sim is producing anything.</summary>
        internal readonly float[] GroupMotion = new float[Jiggle.GroupCount];
        /// <summary>Largest offset EVER applied per zone since the last reset.
        /// The per-frame value is useless in a log export - the character is
        /// standing still at the moment the button is pressed, so every zone
        /// reads 0.0000 whether it works or not. This peak hold survives the
        /// wobble and is what a bone report can actually be judged on.</summary>
        internal readonly float[] GroupPeak = new float[Jiggle.GroupCount];
        /// <summary>Largest motion per zone since the last debug summary
        /// (Debug mode (log), JiggleDriver.DebugSummary).</summary>
        internal readonly float[] DebugPeak = new float[Jiggle.GroupCount];
        /// <summary>Largest cut of the reach gain per zone since the last debug
        /// summary (0 = the swing fits under the ceiling as it is).</summary>
        internal readonly float[] DebugReachCut = new float[Jiggle.GroupCount];
        /// <summary>The same two since the last Timeline debug line
        /// (SbChara.LogTimeline reads and clears them every 2 s while a
        /// timeline plays, AppendTimelineZones).</summary>
        internal readonly float[] TimelinePeak = new float[Jiggle.GroupCount];
        /// <summary>The same peaks of the joints' swings, in degrees (a zone
        /// may shift some bones and swing others).</summary>
        internal readonly float[] TimelinePeakDeg = new float[Jiggle.GroupCount];
        internal readonly float[] DebugPeakDeg = new float[Jiggle.GroupCount];

        /// <summary>A zone's peak as the log shows it: mm for the bones that
        /// shift, degrees for the joints that swing.</summary>
        internal static void AppendPeak(System.Text.StringBuilder sb, float m, float deg)
        {
            bool mm = m > 0f || !(deg > 0f);
            if (mm) sb.Append((m * 1000f).ToString("0.0")).Append(" mm");
            if (deg > 0f) sb.Append(mm ? " + " : "").Append(deg.ToString("0.00")).Append(" deg");
        }
        internal readonly float[] TimelineReachCut = new float[Jiggle.GroupCount];

        /// <summary>Debug mode, while a timeline plays: each moving zone's
        /// largest drawn swing since the last call and how far its reach
        /// scaled the swing down to fit under the zone's ceiling (x0.10 = to
        /// a tenth: the motion asked ten times the ceiling).</summary>
        internal void AppendTimelineZones(System.Text.StringBuilder sb)
        {
            bool any = false;
            for (int g = 0; g < Jiggle.GroupCount; g++)
            {
                float p = TimelinePeak[g];
                float pd = TimelinePeakDeg[g];
                float cut = TimelineReachCut[g];
                TimelinePeak[g] = 0f;
                TimelinePeakDeg[g] = 0f;
                TimelineReachCut[g] = 0f;
                if (!GroupOn[g] || GroupYield[g] || (!(p > 0f) && !(pd > 0f))) continue;
                sb.Append(any ? ", " : " | bone zones: ").Append(((JiggleGroup)g).ToString()).Append(' ');
                AppendPeak(sb, p, pd);
                if (cut > 0.005f) sb.Append(" x").Append((1f - cut).ToString("0.00"));
                any = true;
            }
        }
        private bool _settingsInitialized;


        /// <summary>Every transform referenced by one of this character's
        /// SkinnedMeshRenderers. A bone that is not in here moves nothing on
        /// screen no matter how well the simulation runs - which is exactly what
        /// happens when a body/uncensor swap leaves an orphaned duplicate of the
        /// skeleton behind and the name lookup picks the dead copy.</summary>
        internal readonly HashSet<Transform> SkinnedBones = new HashSet<Transform>();
        /// <summary>Transforms the BODY and HEAD meshes are skinned to - the flesh
        /// itself, as opposed to clothes/hair/accessories which carry their own
        /// copies of parts of the rig.</summary>
        internal readonly HashSet<Transform> CoreSkinBones = new HashSet<Transform>();
        /// <summary>Bone names that exist more than once in the hierarchy.</summary>
        private readonly Dictionary<string, int> _dupeNames = new Dictionary<string, int>();
        private bool _boneCapWarned;
        internal Dictionary<string, int> DupeNames { get { return _dupeNames; } }

        internal string CharaName
        {
            get
            {
                try
                {
                    var name = ChaControl.chaFile.parameter.fullname;
                    return string.IsNullOrEmpty(name) ? "(no name)" : name;
                }
                catch { return "(?)"; }
            }
        }

        // ---- SoftBody parameter model per zone ------------------

        /// <summary>SoftBody-style settings of every zone (see JellyTissue). The
        /// on/off switch stays in <see cref="GroupOn"/>; the Pupil page's
        /// sliders sit on the zone's own fields (GroupAmp Squeeze, GroupAxisX
        /// Bulge, GroupStiff Jelly, GroupAxisY Squeeze by).</summary>
        internal readonly SbGroupSettings[] Tissue = new SbGroupSettings[Jiggle.GroupCount];
        internal readonly JellyTissue.ZoneDyn[] Dyn = new JellyTissue.ZoneDyn[Jiggle.GroupCount];
        /// <summary>Last frame's mean rest point (MeanX) and mean displacement
        /// (MeanU) of each zone's bones per side (zone x 3), for the coupling
        /// inside a zone (PrepareTissue).</summary>
        internal readonly Vector3[] MeanX = new Vector3[Jiggle.GroupCount * 3];
        internal readonly Vector3[] MeanU = new Vector3[Jiggle.GroupCount * 3];
        internal readonly bool[] HaveMean = new bool[Jiggle.GroupCount * 3];
        private readonly Vector3[] _sumX = new Vector3[Jiggle.GroupCount * 3];
        private readonly Vector3[] _sumU = new Vector3[Jiggle.GroupCount * 3];
        private readonly int[] _cnt = new int[Jiggle.GroupCount * 3];
        internal readonly float[] ZoneBrace = new float[Jiggle.GroupCount];
        private readonly float[] _braceMax = new float[Jiggle.GroupCount];

        internal void EnsureTissue()
        {
            for (int g = 0; g < Jiggle.GroupCount; g++)
                if (Tissue[g] == null) Tissue[g] = JellyTissue.Clone(BellyThighPhysicsPlugin.ZoneDefault(g));
        }

        /// <summary>Once per frame, before the bones: the zone parameters and
        /// last frame's per-side means (coupling inside a zone lags one frame,
        /// which keeps the bones independent of their order in the list).</summary>
        internal void PrepareTissue(Transform charRoot, float dt)
        {
            EnsureTissue();
            for (int k = 0; k < _cnt.Length; k++)
            {
                if (_cnt[k] > 0)
                {
                    MeanX[k] = _sumX[k] / _cnt[k];
                    MeanU[k] = _sumU[k] / _cnt[k];
                    HaveMean[k] = _cnt[k] > 1;
                }
                else HaveMean[k] = false;
                _sumX[k] = Vector3.zero;
                _sumU[k] = Vector3.zero;
                _cnt[k] = 0;
            }
            float ease = dt > 0f ? 1f - Mathf.Exp(-dt / 0.15f) : 0f;
            for (int g = 0; g < Jiggle.GroupCount; g++)
            {
                ZoneBrace[g] += (_braceMax[g] - ZoneBrace[g]) * ease;
                _braceMax[g] = 0f;
                Dyn[g].BraceLevel = ZoneBrace[g];
                JellyTissue.Prepare(ref Dyn[g], g, Tissue[g], charRoot, dt);
            }
        }

        internal void AccumulateTissue(JiggleBone jb, int g, int bucket)
        {
            _sumX[bucket] += jb.LocalX;
            _sumU[bucket] += jb.LocalU;
            _cnt[bucket]++;
            if (jb.BraceLevel > _braceMax[g]) _braceMax[g] = jb.BraceLevel;
        }

        /// <summary>Chain position and body side of every bone. Run after each
        /// scan - both are properties of the rig, not of the settings.</summary>
        private void ComputeChains()
        {
            var byBone = new Dictionary<Transform, JiggleBone>();
            for (int i = 0; i < _bones.Count; i++)
                if (_bones[i].Bone != null) byBone[_bones[i].Bone] = _bones[i];

            var depth = new int[_bones.Count];
            var maxDepth = new int[Jiggle.GroupCount];
            for (int i = 0; i < _bones.Count; i++)
            {
                var jb = _bones[i];
                if (jb.Bone == null) continue;
                int d = 0;
                for (var t = jb.Bone.parent; t != null; t = t.parent)
                {
                    JiggleBone p;
                    if (byBone.TryGetValue(t, out p) && p.Group == jb.Group) d++;
                }
                depth[i] = d;
                int g = (int)jb.Group;
                if (d > maxDepth[g]) maxDepth[g] = d;
            }

            var root = ChaControl != null ? ChaControl.transform : null;
            float scale = root != null ? Mathf.Max(1e-3f, root.lossyScale.y) : 1f;
            for (int i = 0; i < _bones.Count; i++)
            {
                var jb = _bones[i];
                int g = (int)jb.Group;
                jb.ChainT = maxDepth[g] > 0 ? depth[i] / (float)maxDepth[g] : -1f;
                jb.Bucket = 1;
                if (jb.Bone != null && root != null)
                {
                    float x = root.InverseTransformPoint(jb.Bone.position).x / scale;
                    jb.Bucket = x < -0.012f ? 0 : x > 0.012f ? 2 : 1;
                }
                jb.HasPrevTarget = false;
            }
        }

        internal Dictionary<string, object> ExportTissue()
        {
            EnsureTissue();
            var d = new Dictionary<string, object>(StringComparer.Ordinal);
            for (int g = 0; g < Jiggle.GroupCount; g++)
                d[((JiggleGroup)g).ToString()] = JellyTissue.Write(Tissue[g]);
            return d;
        }

        private bool _styledSave;

        internal void ImportTissue(System.Collections.IDictionary d)
        {
            if (d == null) return;
            for (int g = 0; g < Jiggle.GroupCount; g++)
            {
                string key = ((JiggleGroup)g).ToString();
                if (!d.Contains(key)) continue;
                var zone = d[key] as System.Collections.IDictionary;
                if (zone == null) continue;
                var s = JellyTissue.Clone(BellyThighPhysicsPlugin.ZoneDefault(g));
                JellyTissue.Read(zone, s);
                // Saved before the drag setting: these are the old spring
                // values put through the conversion of their day (full drag,
                // no mass, the slowest speed), which this engine draws as flesh
                // sitting still at its ceiling. The zone's standard instead,
                // with the saved amount kept as a share of the old default.
                if (!zone.Contains("drag")) s = JellyTissue.FromLegacy(g, s.MotionAmount, 0f);
                // A breast saved with 90 % mobility or more lets its bones swing
                // apart; it moves as one piece instead.
                if ((JiggleGroup)g == JiggleGroup.Breast && s.InternalMobility >= 90f)
                    s.InternalMobility = JellyTissue.BreastMobility;
                // Older saves at Some / Many: the stronger levels. Never on
                // saves that carry styles - a styled zone (Soft sits at the Some
                // level) would be turned into Standard.
                if (!_styledSave) JellyTissue.UpgradeLevel(g, s);
                // Saved at Little / Some: up to the standard (Many).
                if (!_styledSave) JellyTissue.UpgradeToStandard(g, s);
                Tissue[g] = s;
            }
        }

        // ---- Hand-over to MeinaForge SoftBody -------------------

        /// <summary>Zones paused this frame because MeinaForge's SoftBody mesh
        /// physics drives the same flesh (Breast / Butt / Thigh). Not saved -
        /// recomputed every frame from the SoftBody state of this character.</summary>
        internal readonly bool[] GroupYield = new bool[Jiggle.GroupCount];

        // Typed as Component on purpose: SbChara is Studio code, and a field of
        // that type would make Mono load it together with this class - in the
        // main game too, where SoftBody never runs. Everything that names
        // SbChara sits in NoInlining methods reached only when SoftBody runs.
        private Component _softBody;
        private float _softBodyLookAt = -1000f;

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private HS2Studio.SoftBody.SbChara FindSoftBody()
        {
            if (_softBody == null && Time.unscaledTime - _softBodyLookAt > 1f)
            {
                _softBodyLookAt = Time.unscaledTime;
                _softBody = GetComponent<HS2Studio.SoftBody.SbChara>();
            }
            return _softBody as HS2Studio.SoftBody.SbChara;
        }

        /// <summary>Mesh part (0 breast, 1 butt, 2 thigh, 3 calf, 4 upper arm,
        /// 5 forearm) that owns a bone zone, or -1.</summary>
        internal static int SoftBodyRegionOf(int group)
        {
            switch ((JiggleGroup)group)
            {
                case JiggleGroup.Breast: return 0;
                case JiggleGroup.Butt: return 1;
                case JiggleGroup.Thigh: return 2;
                case JiggleGroup.Calf: return 3;
                case JiggleGroup.Biceps: return 4;
                case JiggleGroup.Forearm: return 5;
                default: return -1;
            }
        }

        /// <summary>True when SoftBody would currently drive this region for
        /// this character - character switch, global state and region switch.</summary>
        internal bool SoftBodyDrives(int region)
        {
            if (!MeinaForge.MfPlugin.SoftBodyRunning) return false;
            return SoftBodyDrivesForge(region);
        }

        /// <summary>
        /// One switch per character for both engines. The character's master is
        /// SoftBody's (saved as character.Enabled, on unless switched off); the
        /// bone engine follows it. A card or a config default with the bones
        /// off would otherwise load with the whole bone half dead while the
        /// header says ON (it reads SoftBody's switch).
        /// </summary>
        internal void SyncMaster()
        {
            if (!MeinaForge.MfPlugin.SoftBodyRunning) return;
            bool on;
            if (SoftBodyMaster(out on) && SimEnabled != on) SimEnabled = on;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private bool SoftBodyMaster(out bool on)
        {
            var sb = FindSoftBody();
            on = sb != null && sb.PhysicsOn;
            return sb != null;
        }

        /// <summary>Switched on, but held by Studio Soft Body: the bones stand
        /// paused, and the scene still saves them as switched on.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private bool HeldByStudioSoftBody()
        {
            var sb = FindSoftBody();
            return sb != null && sb.CharacterEnabled && sb.StudioSoftBodyHolds;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private bool SoftBodyDrivesForge(int region)
        {
            var sb = FindSoftBody();
            if (sb == null || !sb.PhysicsOn || !HS2Studio.SoftBody.SbMain.GloballyEnabled) return false;
            var g = sb.GetGroupSettings(region);
            return g != null && g.Active;
        }

        /// <summary>A bone zone whose mesh part runs for this character pauses,
        /// so the flesh is never shaken by two engines at once.</summary>
        internal void RefreshSoftBodyYield()
        {
            bool takeover = MeinaForge.MfPlugin.SoftBodyRunning;
            for (int g = 0; g < Jiggle.GroupCount; g++)
            {
                int region = SoftBodyRegionOf(g);
                GroupYield[g] = takeover && region >= 0 && SoftBodyDrives(region);
            }
        }

        /// <summary>Load defaults from the global plugin config.</summary>
        internal void ApplyDefaults()
        {
            // In Studio the character's power switch is the mesh engine's
            // (SyncMaster); until that is known the character is off, so a
            // character the plugin is not switched on for gets nothing - not
            // even a paused DynamicBone during the load pause.
            bool meshOn;
            SimEnabled = MeinaForge.MfPlugin.SoftBodyRunning
                ? (SoftBodyMaster(out meshOn) && meshOn)
                : BellyThighPhysicsPlugin.EnableOnNewCharacters.Value;
            ResetGains();
            for (int i = 0; i < ZoneStyle.Length; i++) ZoneStyle[i] = 1;
            var groups = BellyThighPhysicsPlugin.Groups;
            for (int g = 0; g < Jiggle.GroupCount; g++)
            {
                GroupOn[g] = groups[g].Enabled.Value;
                GroupAmp[g] = groups[g].Weight.Value;
                GroupStiff[g] = groups[g].Elasticity.Value;
                GroupDamp[g] = groups[g].Dampening.Value;
                GroupRigid[g] = groups[g].Stiffness.Value;
                GroupGrav[g] = groups[g].Gravity.Value;
                GroupAxisX[g] = groups[g].AxisX.Value;
                GroupAxisY[g] = groups[g].AxisY.Value;
                GroupAxisZ[g] = groups[g].AxisZ.Value;
                GroupExtra[g] = groups[g].Extra.Value;
                GroupCollide[g] = false;
                Tissue[g] = JellyTissue.Clone(BellyThighPhysicsPlugin.ZoneDefault(g));
            }
        }

        /// <summary>Back to default (the window's button): what a character
        /// newly placed into the scene gets, with its power switch as it
        /// is.</summary>
        internal void BackToDefault()
        {
            bool on = SimEnabled;
            ApplyDefaults();
            SimEnabled = on;
            _settingsInitialized = true;
        }

        internal void CopySettingsFrom(BellyThighPhysicsController other)
        {
            SimEnabled = other.SimEnabled;
            MasterGain = other.MasterGain;
            Array.Copy(other.ZoneGain, ZoneGain, ZoneGain.Length);
            other.EnsureTissue();
            for (int g = 0; g < Jiggle.GroupCount; g++)
            {
                GroupOn[g] = other.GroupOn[g];
                GroupAmp[g] = other.GroupAmp[g];
                GroupStiff[g] = other.GroupStiff[g];
                GroupDamp[g] = other.GroupDamp[g];
                GroupRigid[g] = other.GroupRigid[g];
                GroupGrav[g] = other.GroupGrav[g];
                GroupAxisX[g] = other.GroupAxisX[g];
                GroupAxisY[g] = other.GroupAxisY[g];
                GroupAxisZ[g] = other.GroupAxisZ[g];
                GroupExtra[g] = other.GroupExtra[g];
                GroupCollide[g] = other.GroupCollide[g];
                Tissue[g] = JellyTissue.Clone(other.Tissue[g]);
            }
        }

        /// <summary>Serialize all per-character settings to a flat float array
        /// (Jiggle.SettingsVersion: 11 values per zone).</summary>
        internal float[] ExportSettingsArray()
        {
            var arr = new float[1 + Jiggle.GroupCount * 11];
            arr[0] = (SimEnabled || (MeinaForge.MfPlugin.SoftBodyRunning && HeldByStudioSoftBody())) ? 1f : 0f;
            for (int g = 0; g < Jiggle.GroupCount; g++)
            {
                arr[1 + g * 11] = GroupOn[g] ? 1f : 0f;
                arr[2 + g * 11] = GroupAmp[g];
                arr[3 + g * 11] = GroupStiff[g];
                arr[4 + g * 11] = GroupDamp[g];
                arr[5 + g * 11] = GroupRigid[g];
                arr[6 + g * 11] = GroupGrav[g];
                arr[7 + g * 11] = GroupAxisX[g];
                arr[8 + g * 11] = GroupAxisY[g];
                arr[9 + g * 11] = GroupAxisZ[g];
                arr[10 + g * 11] = GroupExtra[g];
                arr[11 + g * 11] = GroupCollide[g] ? 1f : 0f;
            }
            return arr;
        }

        /// <summary>Apply settings from a flat float array of any supported format version.</summary>
        internal void ImportSettingsArray(System.Collections.IList raw, int version)
        {
            int stride = version >= 6 ? 11 : version >= 5 ? 10 : version >= 4 ? 9 : version >= 3 ? 5 : 4;
            int savedGroups = Mathf.Min((raw.Count - 1) / stride, Jiggle.GroupCount);
            ApplyDefaults();
            SimEnabled = Convert.ToSingle(raw[0]) > 0.5f;
            for (int g = 0; g < savedGroups; g++)
            {
                GroupOn[g] = Convert.ToSingle(raw[1 + g * stride]) > 0.5f;
                GroupAmp[g] = Mathf.Clamp(Convert.ToSingle(raw[2 + g * stride]), 0f, 6f);
                if (stride >= 5)
                {
                    GroupStiff[g] = Mathf.Clamp01(Convert.ToSingle(raw[3 + g * stride]));
                    GroupDamp[g] = Mathf.Clamp01(Convert.ToSingle(raw[4 + g * stride]));
                    GroupRigid[g] = Mathf.Clamp01(Convert.ToSingle(raw[5 + g * stride]));
                }
                else
                {
                    // Old format stored raw spring constants - convert.
                    GroupStiff[g] = Mathf.Clamp01((Convert.ToSingle(raw[3 + g * stride]) - 10f) / 590f);
                    GroupDamp[g] = Mathf.Clamp01((Convert.ToSingle(raw[4 + g * stride]) - 1f) / 29f);
                    GroupRigid[g] = 0f;
                }
                if (stride >= 9)
                {
                    GroupGrav[g] = Mathf.Clamp(Convert.ToSingle(raw[6 + g * stride]), 0f, 2f);
                    GroupAxisX[g] = Mathf.Clamp(Convert.ToSingle(raw[7 + g * stride]), 0f, 10f);
                    GroupAxisY[g] = Mathf.Clamp(Convert.ToSingle(raw[8 + g * stride]), 0f, 10f);
                    GroupAxisZ[g] = Mathf.Clamp(Convert.ToSingle(raw[9 + g * stride]), 0f, 10f);
                }
                if (stride >= 10)
                    GroupExtra[g] = Mathf.Clamp01(Convert.ToSingle(raw[10 + g * stride]));
                if (stride >= 11)
                    GroupCollide[g] = Convert.ToSingle(raw[11 + g * stride]) > 0.5f;

                // The zone's EverythingJelly spring values, expressed in the
                // tissue model (same motion). Data saved with tissue settings
                // carries the tissue itself, which then overrides this.
                if (g != (int)JiggleGroup.Pupil)
                    Tissue[g] = JellyTissue.FromLegacy(g, GroupAmp[g], GroupRigid[g]);
            }
        }

        /// <summary>The scene the character loaded from had this plugin's
        /// data for it.</summary>
        private bool _hadOwnData;

        internal bool EverEnabled;
        /// <summary>This character's outfit is changing (CoordinateChanging):
        /// its bones stay in the game's pose until then, the others go on.</summary>
        internal float SuspendUntil;
        /// <summary>Its suspension ended: re-anchor on the pose it settled in.</summary>
        internal bool ReanchorPending;

        /// <summary>Nothing is written into a character's card: the settings
        /// belong to the scene (JellySceneController). A character placed into
        /// a scene starts from the standard, whatever its card carries.</summary>
        protected override void OnCardBeingSaved(GameMode currentGameMode) { }

        /// <summary>The character's bone-zone settings for the scene's data;
        /// null for a character the plugin was never switched on for, so the
        /// scene gets no block for it.</summary>
        internal Dictionary<string, object> ExportScene()
        {
            SyncMaster();
            if (SimEnabled) EverEnabled = true;
            if (!EverEnabled && !_hadOwnData) return null;
            var d = new Dictionary<string, object>();
            d["v"] = Jiggle.SettingsVersion;
            d["s"] = ExportSettingsArray();
            d["t"] = ExportTissue();
            d["zg"] = ExportGains();
            var styles = new List<object>();
            for (int i = 0; i < ZoneStyle.Length; i++) styles.Add(ZoneStyle[i]);
            d["zst"] = styles;
            d["bsr"] = SbStyle.BreastRevision;
            return d;
        }

        /// <summary>The settings a scene holds for this character (the block
        /// ExportScene wrote), or a copied character's source.</summary>
        internal void ImportScene(System.Collections.IDictionary d)
        {
            if (d == null) return;
            var data = new PluginData { version = Jiggle.SettingsVersion };
            foreach (System.Collections.DictionaryEntry e in d)
            {
                var key = e.Key as string;
                if (key == null) continue;
                if (key == "v") { try { data.version = Convert.ToInt32(e.Value); } catch { } }
                else data.data[key] = e.Value;
            }
            if (!TryLoadSettings(data)) ApplyDefaults();
            _settingsInitialized = true;
        }

        /// <summary>A scene saved before the settings moved into the scene's
        /// own data carries them inside each character's card data: read once
        /// from there, under the plugin's data id or the legacy one. The next
        /// save of the scene writes them into the scene's block.</summary>
        internal void ImportFromOldScene()
        {
            var data = GetExtendedData();
            if (data == null && ChaFileControl != null)
                data = ExtendedSave.GetExtendedDataById(ChaFileControl, BellyThighPhysicsPlugin.LegacyDataId);
            if (data == null) return;
            if (!TryLoadSettings(data)) ApplyDefaults();
            _settingsInitialized = true;
        }

        protected override void OnReload(GameMode currentGameMode, bool maintainState)
        {
            // Studio bakes the current bone transforms into its FK/IK data while a
            // character loads - stay off this character's skeleton until that
            // has settled, then anchor on its pose. Its own pause: the other
            // characters keep moving (a scene load stops all of them, through
            // StudioSaveLoadApi.SceneLoad and LoadInProgress).
            SuspendUntil = Mathf.Max(SuspendUntil, JiggleDriver.ClockNow + 3f);
            ReanchorPending = true;
            JiggleDriver.RestoreOne(this);

            // The standard is where a character starts: one placed into the
            // scene (its first reload, nothing given to it yet); its card is
            // not read. Any other reload in Studio keeps what the character
            // has - a swap for another card (Studio's ChangeChara) too, as in
            // the mesh engine (SbChara.OnReload). The scene's own data for it
            // (JellySceneController) comes before or after its first reload,
            // by the way the scene came in: Studio's Load spreads over frames
            // and the characters start first; Import, a copy and a direct
            // LoadScene call finish before the character's Start. And a
            // plugin may reload a character at any time. maintainState (KKAPI)
            // keeps it in every mode.
            bool keep = maintainState || currentGameMode == GameMode.Studio;
            if (!keep || !_settingsInitialized)
            {
                _hadOwnData = false;
                ApplyDefaults();
            }
            _settingsInitialized = true;
            SetupBones();
            // Head, hair and uncensor bodies finish loading asynchronously after
            // OnReload - rescan shortly after so late bones are picked up too.
            RestartRescan();
        }

        /// <summary>The delayed rescan from the start. Stopping the
        /// coroutines also stops a queued hard repair: it is queued again, or
        /// its flag would stay set and no repair would ever run again.</summary>
        private void RestartRescan()
        {
            bool repairPending = _hardRepairQueued;
            StopAllCoroutines();
            _hardRepairQueued = false;
            StartCoroutine(DelayedRescan());
            if (repairPending) RequestHardRepair();
        }

        private System.Collections.IEnumerator DelayedRescan()
        {
            for (int i = 0; i < 3; i++) yield return null;
            SetupBones();
            yield return new WaitForSeconds(2f);
            SetupBones();
            // Uncensor Selector can swap the body considerably later than the
            // character finishes loading; the periodic check catches it too, but
            // this makes the common case immediate.
            yield return new WaitForSeconds(4f);
            if (NeedsRescan()) SetupBones();
        }

        protected override void OnCoordinateBeingLoaded(ChaFileCoordinate coordinate, bool maintainState)
        {
            base.OnCoordinateBeingLoaded(coordinate, maintainState);
            CoordinateChanging();
        }

        /// <summary>
        /// An outfit change (the coordinate; BellyThighPhysicsPlugin hooks it
        /// before the game starts, KKAPI tells of it as it loads). The game
        /// rewrites the body while the outfit loads: the clothes' bones are
        /// different, KK_Pushup sets the bust per outfit, the deform bones get
        /// their shape back. Nothing of ours may be on the bones then: the
        /// plain revert takes our offsets off what the game wrote, the rescan
        /// then keeps that as the clean pose, and every change caves the flesh
        /// in a little further (a calf folding in on itself after a few). So:
        /// off the skeleton for 3 s, a rescan, and once the outfit has loaded
        /// the bones are rebuilt from the game's own shape data (HardRepair)
        /// and anchored on that.
        /// </summary>
        internal void CoordinateChanging()
        {
            // A character the plugin is off for has nothing of ours on its
            // bones (taken off when it was switched off): no pause, no repair,
            // only its bone list is read again for the new outfit.
            if (!SimEnabled && !WasSimEnabled) { RestartRescan(); return; }
            // Off this character's bones while the game rewrites them - its
            // own pause: the other characters keep moving.
            SuspendUntil = Mathf.Max(SuspendUntil, JiggleDriver.ClockNow + 3f);
            JiggleDriver.RestoreOne(this);
            // RestartRescan stops every coroutine, a pending repair of ours
            // included (the hook and KKAPI's event both come here): started
            // afresh, it fires 1.5 s after the last call - one repair a change.
            RestartRescan();
            StartCoroutine(RepairAfterCoordinate());
        }

        private System.Collections.IEnumerator RepairAfterCoordinate()
        {
            yield return new WaitForSeconds(1.5f);
            RequestHardRepair();
        }

        private bool TryLoadSettings(PluginData data)
        {
            try
            {
                _hadOwnData = data != null && data.data != null && data.data.Count > 0;
                if (data == null || !data.data.ContainsKey("s")) return false;
                var raw = data.data["s"] as System.Collections.IList;
                if (raw == null || raw.Count < 5) return false;

                // Older saves carry fewer groups and fewer fields per group -
                // read what's there, keep defaults for the rest.
                ImportSettingsArray(raw, data.version);
                // The zones' tissue settings themselves (key "t").
                object tissue;
                _styledSave = data.data.ContainsKey("zst");
                if (data.data.TryGetValue("t", out tissue))
                    ImportTissue(tissue as System.Collections.IDictionary);
                _styledSave = false;
                object gains;
                ResetGains();
                if (data.data.TryGetValue("zg", out gains)) ImportGains(gains);
                for (int i = 0; i < ZoneStyle.Length; i++) ZoneStyle[i] = 1;
                object styles;
                if (data.data.TryGetValue("zst", out styles) && styles is System.Collections.IList sl)
                {
                    for (int i = 0; i < ZoneStyle.Length && i < sl.Count; i++)
                    {
                        try { ZoneStyle[i] = Mathf.Clamp(Convert.ToInt32(sl[i]), 0, 2); } catch { }
                    }
                }
                // A breast saved under an older styles revision ("bsr") takes
                // its style's current settings - a Soft breast only below
                // revision 3, the last one that changed Soft.
                int breast = (int)JiggleGroup.Breast;
                object rev;
                int savedRevision = 0;
                if (data.data.TryGetValue("bsr", out rev))
                {
                    try { savedRevision = Convert.ToInt32(rev); } catch { savedRevision = 0; }
                }
                if (savedRevision < SbStyle.BreastRevision && (ZoneStyle[breast] != SbStyle.Soft || savedRevision < 3))
                {
                    EnsureTissue();
                    JellyTissue.Copy(JellyTissue.StyleProfile(breast, ZoneStyle[breast]), Tissue[breast]);
                }
                return true;
            }
            catch { return false; }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            JiggleDriver.Register(this);
        }

        private void OnDisable()
        {
            ReleaseGamePhysics();
            JiggleDriver.Unregister(this);
        }

        protected override void OnDestroy()
        {
            ReleaseGamePhysics();
            JiggleDriver.Unregister(this);
            base.OnDestroy();
        }

        // Either this plugin moves the breasts / butt or the game's
        // own DynamicBone does, never both. While the BONE zone runs (the mesh
        // engine pauses DynamicBone itself), the game's DynamicBone for that part
        // is paused; it gets its previous state back the moment the zone stops.
        private bool _pausedBust, _pausedHip, _bustWasOn = true, _hipWasOn = true;

        internal void UpdateGamePhysics()
        {
            if (ChaControl == null) return;
            bool on = SimEnabled && BellyThighPhysicsPlugin.Enabled != null && BellyThighPhysicsPlugin.Enabled.Value;
            int b = (int)JiggleGroup.Breast, h = (int)JiggleGroup.Butt;
            SetGamePhysicsPause(ref _pausedBust, ref _bustWasOn, on && GroupOn[b] && !GroupYield[b] && GainOf(b) > 0.0001f,
                ChaInfo.DynamicBoneKind.BreastL, ChaInfo.DynamicBoneKind.BreastR, "breast");
            SetGamePhysicsPause(ref _pausedHip, ref _hipWasOn, on && GroupOn[h] && !GroupYield[h] && GainOf(h) > 0.0001f,
                ChaInfo.DynamicBoneKind.HipL, ChaInfo.DynamicBoneKind.HipR, "butt");
        }

        internal void ReleaseGamePhysics()
        {
            SetGamePhysicsPause(ref _pausedBust, ref _bustWasOn, false,
                ChaInfo.DynamicBoneKind.BreastL, ChaInfo.DynamicBoneKind.BreastR, "breast");
            SetGamePhysicsPause(ref _pausedHip, ref _hipWasOn, false,
                ChaInfo.DynamicBoneKind.HipL, ChaInfo.DynamicBoneKind.HipR, "butt");
        }

        private void SetGamePhysicsPause(ref bool paused, ref bool wasOn, bool want,
            ChaInfo.DynamicBoneKind a, ChaInfo.DynamicBoneKind b, string what)
        {
            if (want == paused || ChaControl == null) return;
            try
            {
                if (want)
                {
                    var db = ChaControl.getDynamicBoneBust(a);
                    wasOn = db == null || db.enabled;
                    ChaControl.playDynamicBoneBust(a, false);
                    ChaControl.playDynamicBoneBust(b, false);
                    BellyThighPhysicsPlugin.Log?.LogInfo("[IsvratJelly] " + CharaName + ": the game's own " + what
                        + " physics (DynamicBone) is paused - this plugin's bone zone moves it (switch the zone off to give it back).");
                }
                else if (wasOn)
                {
                    ChaControl.playDynamicBoneBust(a, true);
                    ChaControl.playDynamicBoneBust(b, true);
                    BellyThighPhysicsPlugin.Log?.LogInfo("[IsvratJelly] " + CharaName + ": the game's own " + what + " physics (DynamicBone) is back.");
                }
            }
            catch (Exception e)
            {
                BellyThighPhysicsPlugin.Log?.LogInfo("[IsvratJelly] " + CharaName + ": could not switch the game's " + what + " DynamicBone: " + e.Message);
            }
            paused = want;
        }

        /// <summary>The head the face zones were fitted to (a head swap in the
        /// maker rescans).</summary>
        internal GameObject FittedHead;

        private static readonly JiggleGroup[] FaceFitGroups = { JiggleGroup.Cheek, JiggleGroup.Chin, JiggleGroup.Lips, JiggleGroup.Mouth, JiggleGroup.Nose, JiggleGroup.Brows, JiggleGroup.Ears };

        /// <summary>Name parts of each face zone, for heads that name their
        /// face bones differently (lower case).</summary>
        private static string[] FaceWords(JiggleGroup g)
        {
            switch (g)
            {
                case JiggleGroup.Cheek: return new[] { "cheek" };
                case JiggleGroup.Chin: return new[] { "chin" };
                case JiggleGroup.Lips: return new[] { "lip", "mouthup", "mouthlow", "mouth_l", "mouth_r" };
                case JiggleGroup.Mouth: return new[] { "mouthbase" };
                case JiggleGroup.Nose: return new[] { "nose" };
                case JiggleGroup.Brows: return new[] { "mayu", "brow" };
                case JiggleGroup.Ears: return new[] { "ear" };
                default: return new string[0];
            }
        }

        /// <summary>The bones the head's face mesh (cf_O_face) and brow mesh
        /// (cf_O_mayuge) hang on - read only.</summary>
        private void FaceSkinBones(out HashSet<Transform> face, out HashSet<Transform> brows)
        {
            face = new HashSet<Transform>();
            brows = new HashSet<Transform>();
            FittedHead = ChaControl != null ? ChaControl.objHead : null;
            if (FittedHead == null) return;
            foreach (var smr in FittedHead.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr == null || smr.bones == null) continue;
                HashSet<Transform> set = smr.name == "cf_O_face" ? face : smr.name == "cf_O_mayuge" ? brows : null;
                if (set == null) continue;
                foreach (var b in smr.bones) if (b != null) set.Add(b);
            }
        }

        private static bool IsFaceFit(JiggleGroup g)
        {
            return System.Array.IndexOf(FaceFitGroups, g) >= 0;
        }

        /// <summary>A face zone bone moves the face: the face mesh (brows: or
        /// the brow mesh) hangs on it or on a bone under it. Without a face
        /// mesh to judge by, everything counts.</summary>
        private static bool DrivesFace(Transform bone, JiggleGroup g, HashSet<Transform> face, HashSet<Transform> brows)
        {
            if (!IsFaceFit(g) || face.Count == 0) return true;
            if (face.Contains(bone) || Under(bone, face, 4)) return true;
            return g == JiggleGroup.Brows && (brows.Contains(bone) || Under(bone, brows, 4));
        }

        private static bool Under(Transform t, HashSet<Transform> set, int depth)
        {
            if (depth <= 0 || t == null) return false;
            for (int i = 0; i < t.childCount; i++)
            {
                var ch = t.GetChild(i);
                if (set.Contains(ch) || Under(ch, set, depth - 1)) return true;
            }
            return false;
        }

        /// <summary>A face zone none of whose usual bones moves the face takes
        /// the face mesh's own bones with a matching name (a head that names
        /// its cheek bone cf_J_CheekLow_L instead of cf_J_CheekLow_s_L, and so
        /// on). Up to six per zone.</summary>
        private int AdaptFaceByName(HashSet<Transform> face, HashSet<Transform> brows)
        {
            if (face.Count == 0) return 0;
            int added = 0;
            foreach (var g in FaceFitGroups)
            {
                bool has = false;
                for (int i = 0; i < _bones.Count && !has; i++) has = _bones[i].Group == g;
                if (has) continue;
                var words = FaceWords(g);
                int n = 0;
                var pool = g == JiggleGroup.Brows ? new HashSet<Transform>(face) { } : face;
                if (g == JiggleGroup.Brows) pool.UnionWith(brows);
                foreach (var b in pool)
                {
                    if (n >= 6) break;
                    if (b == null || _usedBones.Contains(b)) continue;
                    string ln = b.name.ToLowerInvariant();
                    if (ln.Contains("eye") || ln.Contains("move") || ln.Contains("cavity")) continue;
                    bool match = false;
                    foreach (var w in words) if (ln.Contains(w)) { match = true; break; }
                    if (!match) continue;
                    AddBone(b, g, 0.8f);
                    if (_usedBones.Contains(b)) { n++; added++; }
                }
            }
            return added;
        }

        /// <summary>
        /// True when the cached bone list no longer matches the live body, i.e.
        /// the body itself was rebuilt. A single missing bone is NOT enough: hair
        /// and clothes bones legitimately disappear on outfit changes, and treating
        /// that as stale would rescan twice a second, resetting every spring and
        /// leaving the soft zones (thighs, calves) looking dead.
        /// </summary>
        internal bool NeedsRescan()
        {
            if (ChaControl == null) return false;
            if (ChaControl.objHead != FittedHead && _bones.Count > 0) return true;
            if (_bones.Count == 0) return true;
            if (ScannedBodyRoot != ChaControl.objBodyBone) return true;
            // Scanned before the meshes existed: the duplicate-name resolution had
            // nothing to go on and may have picked dead copies of the bones.
            if (SkinnedBones.Count == 0) return true;
            // IK toggled since the last scan: the set of bones we must keep our
            // hands off just changed.
            if (CountActiveIk() != ScannedIkCount) return true;

            // A dead BODY bone means the body was rebuilt under us - Uncensor
            // Selector swaps the body after the character has loaded, which kills
            // our references and silently stops half the physics.
            // Hair and clothes bones are excluded: those legitimately disappear on
            // outfit changes, and rescanning for them looped twice a second and
            // reset every spring.
            for (int i = 0; i < _bones.Count; i++)
            {
                var g = _bones[i].Group;
                if (g == JiggleGroup.Hair || g == JiggleGroup.Clothes) continue;
                if (_bones[i].Bone == null) return true;
            }
            return false;
        }

        /// <summary>A hard repair waits for the next frame.</summary>
        private bool _hardRepairQueued;

        /// <summary>Ask for a hard repair on the next frame (cannot run mid-simulation).</summary>
        internal void RequestHardRepair()
        {
            if (_hardRepairQueued) return;
            _hardRepairQueued = true;
            StartCoroutine(HardRepairNextFrame());
        }

        private System.Collections.IEnumerator HardRepairNextFrame()
        {
            yield return null;
            _hardRepairQueued = false;
            HardRepair();
        }

        /// <summary>
        /// Hard repair. Asks the GAME to rebuild the deform bones from its own
        /// shape data, then re-anchors on that.
        ///
        /// This exists because a plain rescan simply
        /// records whatever pose is on the character right now - including a
        /// corrupted one. It would then defend that corrupted pose as if it were
        /// correct, and a broken character could not be fixed by any
        /// button. The game's own shape data is the only trustworthy reference.
        /// </summary>
        internal void HardRepair()
        {
            JiggleDriver.RevertAll();
            for (int i = 0; i < _bones.Count; i++)
            {
                var jb = _bones[i];
                if (jb.Bone == null) continue;
                // Undo everything we know about first.
                if (jb.Rotational) jb.Bone.localRotation = jb.BaseLocalRot;
                else jb.Bone.localPosition = jb.ScanPristine;
                jb.HasLast = false;
                jb.HasSwing = false;
                jb.HasApplied = false;
                jb.Velocity = Vector3.zero; jb.HasPrevTarget = false;
            }

            try
            {
                // The game rewrites every deform bone from the character's sliders.
                ChaControl.UpdateShapeBody();
                ChaControl.UpdateShapeFace();
            }
            catch { }

            SetupBones();
            // Off this character's bones while the rebuilt pose settles, then
            // anchored on it (also when the plugin was off meanwhile). Its own
            // pause: the other characters keep moving.
            SuspendUntil = Mathf.Max(SuspendUntil, JiggleDriver.ClockNow + 0.5f);
            ReanchorPending = true;
            JiggleDriver.RestoreOne(this);

            BellyThighPhysicsPlugin.Diag(CharaName + ": hard repair done");
        }

        internal void SetupBones()
        {
            // CRITICAL: put everything back to the clean pose BEFORE rescanning.
            // The rescan captures each bone's current local position as its clean
            // base - if a wobble offset is applied at that moment (e.g. the
            // delayed rescan fires while an animation plays), the displaced pose
            // would be remembered as "clean" forever. Body bones self-heal since
            // the game rewrites them, but face bones (cheeks!) would stay stuck
            // puffed out.
            JiggleDriver.RestoreForRescan(this);

            _bones.Clear();
            _usedBones.Clear();
            _bodySkeleton.Clear();
            Colliders = null;
            if (ChaControl == null) return;

            CollectDynamicBoneDriven();
            CollectSkinnedBones();

            var cand = new Dictionary<string, List<Transform>>();
            CollectBones(ChaControl.objBodyBone, cand, _bodySkeleton);
            CollectBones(ChaControl.objHeadBone, cand, _bodySkeleton); // cheeks live under the head
            if (cand.Count == 0) return;
            var lookup = ResolveBones(cand);

            // Face zones drive only bones the head's face mesh (brows:
            // or its brow mesh) actually hangs on. Heads are never changed:
            // rebinding the face and brow meshes of headmods would cost
            // characters their eyebrows. A face bone nothing on the face
            // hangs on stays still (it would only move the nose and eye lines
            // off a face that cannot move).
            HashSet<Transform> faceSkin, browSkin;
            FaceSkinBones(out faceSkin, out browSkin);
            int stillFace = 0;
            foreach (var def in BoneDefs)
            {
                Transform bone;
                if (!lookup.TryGetValue((string)def[0], out bone)) continue;
                var grp = (JiggleGroup)def[1];
                if (!DrivesFace(bone, grp, faceSkin, browSkin)) { stillFace++; continue; }
                AddBone(bone, grp, (float)def[2]);
            }
            int adapted = AdaptFaceByName(faceSkin, browSkin);
            if (adapted > 0 || stillFace > 0)
                BellyThighPhysicsPlugin.Log?.LogInfo("[IsvratJelly] " + CharaName + ": face zones fitted to this head by bone names - "
                    + adapted + " bone(s) found by name, " + stillFace + " face bone(s) the face mesh does not hang on left still.");
            // Uncensors name their crotch bones differently
            // (cf_J_Vagina_L.001 ... .005 on some bodies): every other
            // cf_J_Vagina* bone joins the Pussy zone too - except the ones the
            // uncensor's own DynamicBones move (AddBone leaves those to them).
            foreach (var kv in lookup)
            {
                if (kv.Value == null || !kv.Key.StartsWith("cf_J_Vagina", StringComparison.Ordinal) || _usedBones.Contains(kv.Value)) continue;
                AddBone(kv.Value, JiggleGroup.Pussy, kv.Key.IndexOf('.') >= 0 ? 0.45f : 0.6f);
            }

            // Neck fallback: some rigs may miss cf_s_head.
            bool haveNeck = false;
            for (int i = 0; i < _bones.Count; i++)
                if (_bones[i].Group == JiggleGroup.Neck) { haveNeck = true; break; }
            if (!haveNeck)
            {
                Transform headJ;
                if (lookup.TryGetValue("cf_j_head", out headJ))
                    AddBone(headJ, JiggleGroup.Neck, 1.00f);
            }

            SetupHairBones();
            SetupClothesBones();
            SetupCarriedBones(lookup);
            MarkStudioFkBones();
            MarkStudioIkBones();

            // Our own sphere colliders on hands/forearms - what actually presses
            // into bellies and thighs. Vanilla DynamicBoneColliders are not used
            // (their Collide() only works when driven by a DynamicBone).
            // Body colliders. Radii are large on purpose: our deform bones sit at
            // the skeleton core (the waist bone is ~6-8cm beneath the skin), so a
            // collider must reach through the flesh to touch them.
            // These collide with THIS character's flesh and, more importantly,
            // with other characters' flesh (see the sim loop).
            var cols = new List<OwnCol>();
            // Limb tips - these also dent the character's own flesh.
            AddOwnCollider(lookup, cols, "cf_j_hand_L", 0.08f, true);
            AddOwnCollider(lookup, cols, "cf_j_hand_R", 0.08f, true);
            AddOwnCollider(lookup, cols, "cf_j_forearm01_L", 0.055f, true);
            AddOwnCollider(lookup, cols, "cf_j_forearm01_R", 0.055f, true);
            AddOwnCollider(lookup, cols, "cf_j_foot_L", 0.05f, true);
            AddOwnCollider(lookup, cols, "cf_j_foot_R", 0.05f, true);
            // Body volumes - used only against OTHER characters.
            AddOwnCollider(lookup, cols, "cf_j_arm00_L", 0.06f, false);
            AddOwnCollider(lookup, cols, "cf_j_arm00_R", 0.06f, false);
            AddOwnCollider(lookup, cols, "cf_j_thigh00_L", 0.10f, false);
            AddOwnCollider(lookup, cols, "cf_j_thigh00_R", 0.10f, false);
            AddOwnCollider(lookup, cols, "cf_j_leg01_L", 0.075f, false);
            AddOwnCollider(lookup, cols, "cf_j_leg01_R", 0.075f, false);
            AddOwnCollider(lookup, cols, "cf_j_waist01", 0.11f, false);
            AddOwnCollider(lookup, cols, "cf_j_spine02", 0.11f, false);
            AddOwnCollider(lookup, cols, "cf_j_head", 0.09f, false);
            Colliders = cols.ToArray();
            BuildGameColliders();
            BuildFleshSamples();

            // Eye material controllers for pupil UV wobble.
            EyeMats = ChaControl.eyeLookMatCtrl;
            int n = EyeMats != null ? EyeMats.Length : 0;
            EyeBase = new Vector2[n];
            EyeLastSet = new Vector2[n];
            EyeBaseScale = new Vector2[n];
            EyeLastSetScale = new Vector2[n];
            EyeHas = new bool[n];
            EyeFlip = new float[n];
            for (int i = 0; i < n; i++)
            {
                // The R eye material is mirrored in UV space; detect it by the
                // controller's own eyeLR field rather than array order.
                var mat = EyeMats[i];
                string lr = mat != null ? mat.eyeLR.ToString() : "L";
                EyeFlip[i] = lr.EndsWith("R") ? -1f : 1f;
            }

            MeasureMeshWeights();
            ComputeChains();
            DumpRegionRig(lookup);

            ScannedBodyRoot = ChaControl.objBodyBone;
            ScannedIkCount = CountActiveIk();

            if (_dbLeft.Count > 0)
                SetupNote(CharaName + ": " + _dbLeft.Count + " zone bone(s) moved by the character's own DynamicBone are left to it: "
                    + string.Join(" ", _dbLeft.ToArray()));
            SetupNote(CharaName + ": " + _bones.Count + " bones, "
                + (Colliders != null ? Colliders.Length : 0) + " colliders, "
                + n + " eye materials");
            FlushSetupNotes();
        }

        /// <summary>
        /// Every transform a DynamicBone of the character moves: its root and
        /// everything under it but its exclusions. Such a DynamicBone puts
        /// those bones back to its own rest pose in Update and moves them in
        /// LateUpdate, every frame (an uncensor's crotch chains, which Better
        /// Penetration works with; hair; skirts). A zone writing them as well
        /// would take the DynamicBone's write for the rest pose and the
        /// DynamicBone ours, and the two would push each other forever, even
        /// in a still pose. So they stay the DynamicBone's, switched on or not
        /// (another plugin may switch it on at any time). The breast and butt
        /// physics are another component (DynamicBone_Ver02), paused while
        /// their zone runs, and do not count here.
        /// </summary>
        private void CollectDynamicBoneDriven()
        {
            _dbDriven.Clear();
            _dbLeft.Clear();
            DynamicBone[] dbs;
            try { dbs = ChaControl.GetComponentsInChildren<DynamicBone>(true); }
            catch { return; }
            for (int i = 0; i < dbs.Length; i++)
            {
                var db = dbs[i];
                if (db == null || db.m_Root == null) continue;
                AddDynamicBoneDriven(db.m_Root, db.m_Exclusions);
            }
        }

        private void AddDynamicBoneDriven(Transform t, List<Transform> exclusions)
        {
            if (exclusions != null && exclusions.Contains(t)) return;
            _dbDriven.Add(t);
            for (int i = 0; i < t.childCount; i++)
                AddDynamicBoneDriven(t.GetChild(i), exclusions);
        }

        /// <summary>What a scan found, logged once: the same findings again
        /// (the delayed rescans, a rescan after an outfit change that moved
        /// nothing we use) say nothing.</summary>
        private readonly System.Text.StringBuilder _setupSb = new System.Text.StringBuilder();
        private string _lastSetupLog;

        private void SetupNote(string msg)
        {
            _setupSb.Append(msg).Append('\n');
        }

        private void FlushSetupNotes()
        {
            string text = _setupSb.ToString();
            _setupSb.Length = 0;
            if (text == _lastSetupLog) return;
            _lastSetupLog = text;
            foreach (string line in text.Split('\n'))
                if (line.Length > 0) BellyThighPhysicsPlugin.Diag(line);
        }

        /// <summary>
        /// Wires up the followers from <see cref="CarryDefs"/>. A follower joins
        /// its source's zone, so it is switched on and off with it and shares its
        /// clamp - it is the same piece of flesh, after all.
        /// </summary>
        private void SetupCarriedBones(Dictionary<string, Transform> lookup)
        {
            _carried = 0;
            foreach (var def in CarryDefs)
            {
                // Nipple followers are gated behind a switch; everything else in
                // the table is unconditional.
                if (((string)def[0]).StartsWith("cf_d_bnip")
                    && !BellyThighPhysicsPlugin.NippleFollow.Value) continue;

                Transform follower;
                if (!lookup.TryGetValue((string)def[0], out follower) || follower == null) continue;

                Transform srcBone;
                if (!lookup.TryGetValue((string)def[1], out srcBone) || srcBone == null) continue;

                // The source has to be a bone we actually simulate, otherwise there
                // is no offset to ride.
                JiggleBone src = null;
                for (int i = 0; i < _bones.Count; i++)
                    if (ReferenceEquals(_bones[i].Bone, srcBone)) { src = _bones[i]; break; }
                if (src == null) continue;

                // CRITICAL CHECK, not an assumption. If the follower is already a
                // descendant of the source it inherits the offset through the
                // transform hierarchy, and adding it again would double the motion -
                // a nipple would pop out twice as far instead of sitting still on
                // the breast. The whole point of a carry is to bridge bones that
                // are NOT connected that way; whether KK's nipple bones hang off
                // the deform chain or off the joint chain is a property of the rig,
                // so it gets measured here rather than guessed.
                if (IsDescendantOf(follower, srcBone))
                {
                    SetupNote(CharaName + ": " + follower.name +
                        " is already a child of " + srcBone.name + " - carry not needed");
                    continue;
                }

                bool solo = (bool)def[3];
                if (solo)
                {
                    // Pure follower: a brand new entry in the source's zone.
                    int before = _bones.Count;
                    AddBone(follower, src.Group, src.Weight);
                    if (_bones.Count == before) continue; // already driven elsewhere
                    var jb = _bones[_bones.Count - 1];
                    jb.CarrySource = src;
                    jb.CarryScale = (float)def[2];
                    jb.CarrySolo = true;
                }
                else
                {
                    // Already simulated on its own - just add the ride-along.
                    for (int i = 0; i < _bones.Count; i++)
                    {
                        if (!ReferenceEquals(_bones[i].Bone, follower)) continue;
                        _bones[i].CarrySource = src;
                        _bones[i].CarryScale = (float)def[2];
                        _bones[i].CarrySolo = false;
                        break;
                    }
                }
                _carried++;
            }

            // Name-matched followers (uncensor anus bones).
            foreach (var def in CarryNameDefs)
            {
                string frag = (string)def[0];
                Transform srcBone;
                if (!lookup.TryGetValue((string)def[1], out srcBone) || srcBone == null) continue;
                JiggleBone src = null;
                for (int i = 0; i < _bones.Count; i++)
                    if (ReferenceEquals(_bones[i].Bone, srcBone)) { src = _bones[i]; break; }
                if (src == null) continue;

                foreach (var kv in lookup)
                {
                    var t = kv.Value;
                    if (t == null) continue;
                    string n = kv.Key;
                    if (!n.StartsWith("cf_") || n.ToLowerInvariant().IndexOf(frag) < 0) continue;
                    if (IsDescendantOf(t, srcBone)) continue; // already carried by the hierarchy

                    int before = _bones.Count;
                    AddBone(t, src.Group, src.Weight);
                    if (_bones.Count == before) continue;
                    var jb = _bones[_bones.Count - 1];
                    jb.CarrySource = src;
                    jb.CarryScale = (float)def[2];
                    jb.CarrySolo = true;
                    _carried++;
                }
            }

            SetupNote(CharaName + ": " + _carried +
                " bone(s) ride along with another zone's offset");
        }
        private int _carried;

        /// <summary>
        /// One-shot dump of the two regions that keep producing wrong guesses:
        /// the nipple chain and the crotch. For each bone it prints the parent
        /// chain and the vertex weight, which is exactly what decides whether a
        /// part follows its surroundings on its own or has to be carried.
        ///
        /// Written once per character, because guessing at rig topology has cost
        /// several rounds already: whether the nipple bones hang off the deform
        /// chain or off the joint chain, and what an uncensor calls its anus bones,
        /// are properties of the installed mods and cannot be derived from the
        /// game's own assembly.
        /// </summary>
        private void DumpRegionRig(Dictionary<string, Transform> lookup, bool force = false)
        {
            if (_rigDumped) return;
            _rigDumped = true;
            if (!force && !MeinaForge.MfLog.On) return;

            var weights = ComputeSkinWeights();
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== IsvratEverythingJellyPhysic rig dump: " + CharaName + " ===");

            foreach (var kv in lookup)
            {
                string n = kv.Key;
                string ln = n.ToLowerInvariant();
                bool want = ln.Contains("bnip") || ln.Contains("bust")
                         || ln.Contains("_leg") || ln.Contains("thigh")
                         || ln.Contains("elbo") || ln.Contains("knee")
                         || ln.Contains("shoulder")
                         || ln.Contains("kokan") || ln.Contains("anus") || ln.Contains("anal")
                         || ln.Contains("vagina") || ln.Contains("siri")
                         || ln.Contains("waist") || ln.Contains("spine");
                if (!want) continue;

                var t = kv.Value;
                if (t == null) continue;
                float w;
                weights.TryGetValue(t, out w);

                var chain = new System.Text.StringBuilder();
                var p = t.parent;
                for (int up = 0; up < 3 && p != null; up++, p = p.parent)
                    chain.Append(p.name).Append(up < 2 && p.parent != null ? " < " : "");

                sb.AppendLine(string.Format("  {0,-22} mesh {1,8:0.0}  parents: {2}", n, w, chain));
            }
            BellyThighPhysicsPlugin.Report(sb.ToString());
        }
        private bool _rigDumped;

        /// <summary>Rig dump on demand, for the report button - that one is asked
        /// for explicitly, so it ignores the diagnostic switch.</summary>
        internal void DumpRegionRigNow()
        {
            var cand = new Dictionary<string, List<Transform>>();
            var seen = new HashSet<Transform>();
            CollectBones(ChaControl.objBodyBone, cand, seen);
            CollectBones(ChaControl.objHeadBone, cand, seen);
            var lookup = ResolveBones(cand);
            // Asked for explicitly, so it writes regardless of the diagnostic
            // switch - and WITHOUT flipping that switch, which would write to the
            // config file on disk just to produce a log line.
            _rigDumped = false;
            DumpRegionRig(lookup, true);
        }

        private static bool IsDescendantOf(Transform child, Transform ancestor)
        {
            for (var t = child.parent; t != null; t = t.parent)
                if (ReferenceEquals(t, ancestor)) return true;
            return false;
        }

        /// <summary>Zones whose bones swing instead of sliding.</summary>
        internal static bool IsRotationalGroup(JiggleGroup g)
        {
            return g == JiggleGroup.Shoulder || g == JiggleGroup.Elbow
                || g == JiggleGroup.Knee || g == JiggleGroup.Fingers
                || g == JiggleGroup.Hips;
        }

        /// <summary>
        /// Base swing rail in degrees, before Weight and the per-axis slider widen
        /// it. A limb's real lag would exceed a 4-5 degree rail on any
        /// brisk move - the joint would sit in saturation permanently. In saturation
        /// `tanh` returns the rail whatever the input is, so turning the strength up
        /// adds no travel; it only makes the joint cross the same two extremes
        /// faster ("it does not move further, it just teleports between nearby
        /// points"). The rail is a safety limit and the motion has to live well
        /// inside it.
        /// </summary>
        private static float SwingLimit(JiggleGroup g)
        {
            switch (g)
            {
                case JiggleGroup.Fingers: return 15f;
                case JiggleGroup.Elbow:
                case JiggleGroup.Knee: return 11f;
                default: return 9f; // Shoulder, Hips
            }
        }

        /// <summary>
        /// Bones that slide even though their zone swings.
        ///
        /// A joint claimed by Studio IK cannot be swung at all - the solver reads
        /// bone positions, so rotating it feeds straight back in. With only joints
        /// in those zones, Hips and Knee did nothing whatsoever while any leg IK was
        /// active, which is most of the time in Studio. These deform bones are leaves
        /// that no solver reads, so the zone still deforms the flesh around the joint
        /// when the joint itself is off limits.
        /// </summary>
        private static readonly HashSet<string> AlwaysPositional = new HashSet<string>
        {
            "cf_s_shoulder02_L", "cf_s_shoulder02_R",
            "cf_s_leg_L", "cf_s_leg_R",
            "cf_s_elbo_L", "cf_s_elbo_R", "cf_s_elboback_L", "cf_s_elboback_R",
            "cf_s_kneeB_L", "cf_s_kneeB_R", "cf_s_thigh03_L", "cf_s_thigh03_R",
        };

        private void AddBone(Transform bone, JiggleGroup group, float weight)
        {
            if (bone == null || _usedBones.Contains(bone)) return;
            // A DynamicBone of the character moves this bone every frame
            // (CollectDynamicBoneDriven): it stays the DynamicBone's.
            if (_dbDriven.Contains(bone))
            {
                if (!_dbLeft.Contains(bone.name)) _dbLeft.Add(bone.name);
                return;
            }
            _usedBones.Add(bone);

            bool rotational = IsRotationalGroup(group) && !AlwaysPositional.Contains(bone.name);
            Vector3 tipLocal = Vector3.zero;
            if (rotational)
            {
                // Swing is defined by where the bone points, i.e. its first child.
                // Without one there is nothing to aim, so the bone is skipped.
                Transform tip = null;
                // Joints whose next joint is known aim at it: the first child
                // can be a deform or twist bone that sits right on the joint.
                string want = PreferredTip(bone.name);
                if (want != null)
                {
                    var t = FindDescendant(bone, want);
                    if (t != null && (t.position - bone.position).sqrMagnitude > 1e-8f) tip = t;
                }
                for (int i = 0; tip == null && i < bone.childCount; i++)
                {
                    var ch = bone.GetChild(i);
                    if (ch.localPosition.sqrMagnitude > 1e-8f) { tip = ch; break; }
                }
                if (tip == null) { _usedBones.Remove(bone); return; }
                tipLocal = bone.InverseTransformPoint(tip.position);
            }

            var added = new JiggleBone
            {
                Rotational = rotational,
                TipLocal = tipLocal,
                BaseLocalRot = bone.localRotation,
                LastSetRot = bone.localRotation,
                MaxAngle = SwingLimit(group),
                Bone = bone,
                Group = group,
                Weight = weight,
                IsUncensorPussy = group == JiggleGroup.Pussy && bone.name.StartsWith("cf_J_Vagina"),
                Particle = bone.position,
                Velocity = Vector3.zero,
                BaseLocal = bone.localPosition,
                ScanPristine = bone.localPosition,
                HasLast = false,
            };
            SetupHinge(added);
            _bones.Add(added);
        }

        /// <summary>The joint a swinging bone points at, by name (null: use the
        /// first child that is off the joint).</summary>
        private static string PreferredTip(string name)
        {
            if (name == null || name.Length < 3) return null;
            string sfx = name.Substring(name.Length - 2);
            if (sfx != "_L" && sfx != "_R") return null;
            string stem = name.Substring(0, name.Length - 2);
            switch (stem)
            {
                case "cf_j_thigh00": return "cf_j_leg01" + sfx;
                case "cf_j_leg01": return "cf_j_leg03" + sfx;
                case "cf_j_leg03": return "cf_j_toes" + sfx;
            }
            if (IsFingerJoint(name))
            {
                if (stem.EndsWith("01")) return stem.Substring(0, stem.Length - 2) + "02" + sfx;
                if (stem.EndsWith("02")) return stem.Substring(0, stem.Length - 2) + "03" + sfx;
            }
            return null;
        }

        private static bool IsFingerJoint(string name)
        {
            return name.StartsWith("cf_j_index") || name.StartsWith("cf_j_middle")
                || name.StartsWith("cf_j_ring") || name.StartsWith("cf_j_little");
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                var ch = root.GetChild(i);
                if (ch.name == name) return ch;
                var deep = FindDescendant(ch, name);
                if (deep != null) return deep;
            }
            return null;
        }

        private static Transform FindUp(Transform t, string prefix)
        {
            for (var p = t != null ? t.parent : null; p != null; p = p.parent)
                if (p.name.StartsWith(prefix)) return p;
            return null;
        }

        /// <summary>What kind of joint a swing bone is and what it needs to know
        /// to bend like one (see JiggleDriver.HingeFrame).</summary>
        private static void SetupHinge(JiggleBone jb)
        {
            if (jb == null || jb.Bone == null) return;
            string n = jb.Bone.name;
            jb.Side = n.EndsWith("_R") ? 1 : 0;
            string sfx = jb.Side == 1 ? "_R" : "_L";
            if (!jb.Rotational)
            {
                // Knee and elbow flesh: find the limb it sits on.
                if (n.StartsWith("cf_s_kneeB_"))
                {
                    jb.LimbTop = FindUp(jb.Bone, "cf_j_thigh00_");
                    jb.LimbMid = FindDescendant(jb.LimbTop, "cf_j_leg01" + sfx);
                    jb.LimbLow = FindDescendant(jb.LimbMid, "cf_j_leg03" + sfx);
                }
                else if (n.StartsWith("cf_s_elbo"))
                {
                    jb.LimbTop = FindUp(jb.Bone, "cf_j_arm00_");
                    jb.LimbMid = FindDescendant(jb.LimbTop, "cf_j_forearm01" + sfx);
                    jb.LimbLow = FindDescendant(jb.LimbMid, "cf_j_hand" + sfx);
                }
                if (jb.LimbTop == null || jb.LimbMid == null || jb.LimbLow == null)
                    jb.LimbTop = jb.LimbMid = jb.LimbLow = null;
                return;
            }
            if (n.StartsWith("cf_j_thumb"))
            {
                jb.CapMul = 0.6f;
            }
            else if (IsFingerJoint(n))
            {
                Transform hand = FindUp(jb.Bone, "cf_j_hand_");
                if (hand != null)
                {
                    jb.KnuckleA = FindDescendant(hand, "cf_j_index01" + sfx);
                    jb.KnuckleB = FindDescendant(hand, "cf_j_little01" + sfx);
                }
                if (jb.KnuckleA != null && jb.KnuckleB != null)
                {
                    jb.Hinge = 3;
                    jb.CapMul = n.Contains("01_") ? 1f : 1.3f;
                }
            }
        }

        /// <summary>
        /// Bones that Studio IK solves for. Unlike FK (rotations only), the IK
        /// solver READS bone positions - moving a limb root while IK is on feeds
        /// straight back into the solver and the character shakes itself apart.
        /// Those bones are dropped from the simulation whenever IK is active, and
        /// picked back up on the next rescan once it is off.
        /// </summary>
        private void MarkStudioIkBones()
        {
            try
            {
                var oci = ChaControl.GetOCIChar();
                if (oci == null || oci.listIKTarget == null) return;

                var owned = new HashSet<Transform>();
                foreach (var ik in oci.listIKTarget)
                {
                    if (ik == null || !ik.active) continue;
                    if (ik.boneObject != null) owned.Add(ik.boneObject);
                    if (ik.targetObject != null) owned.Add(ik.targetObject);
                    // The whole chain above the effector is solved as well.
                    for (var t = ik.boneObject; t != null && t != ChaControl.transform; t = t.parent)
                        owned.Add(t);
                }
                if (owned.Count == 0) return;

                int hit = 0;
                for (int i = 0; i < _bones.Count; i++)
                {
                    if (_bones[i].Bone == null || !owned.Contains(_bones[i].Bone)) continue;
                    // A swinging joint only ROTATES, on top of the solved pose,
                    // and the swing is off again before the next pose is read -
                    // the solver never sees it. Moving a joint's position is what
                    // feeds back into IK, and that stays off limits.
                    if (_bones[i].Rotational && BellyThighPhysicsPlugin.SwingIkJoints != null
                        && BellyThighPhysicsPlugin.SwingIkJoints.Value) continue;
                    _bones[i].ForeignDriven = true;
                    _bones[i].ForeignReason = "Studio IK";
                    hit++;
                }

                if (hit > 0)
                    BellyThighPhysicsPlugin.Diag(CharaName + ": " + hit +
                        " bone(s) are solved by Studio IK - left alone");
            }
            catch { /* not in Studio */ }
        }

        /// <summary>
        /// Studio FK writes only localRotation (verified in IL:
        /// TargetInfo.Update sets localRotation, CopyBone reads localEulerAngles),
        /// while this plugin writes only localPosition - so the two do NOT
        /// conflict and FK bones are simulated normally.
        ///
        /// Skipping them is therefore opt-in. Unconditional, it would have a
        /// nasty side effect: loading a scene where FK was already enabled would
        /// mark those bones at scan time and kill a large part of the physics,
        /// while a freshly added character (FK enabled later, no rescan) kept
        /// working - "half the physics is dead only in saved scenes".
        /// </summary>
        private void MarkStudioFkBones()
        {
            if (!BellyThighPhysicsPlugin.SkipStudioFkBones.Value) return;
            try
            {
                var fk = ChaControl.GetComponentInChildren<Studio.FKCtrl>(true);
                if (fk == null) return;

                // listBones is private; TargetInfo exposes a public 'transform'.
                var field = typeof(Studio.FKCtrl).GetField("listBones",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var list = field != null ? field.GetValue(fk) as System.Collections.IEnumerable : null;
                if (list == null) return;

                var owned = new HashSet<Transform>();
                System.Reflection.PropertyInfo transformProp = null;
                foreach (var target in list)
                {
                    if (target == null) continue;
                    if (transformProp == null)
                        transformProp = target.GetType().GetProperty("transform");
                    if (transformProp == null) break;
                    var tr = transformProp.GetValue(target, null) as Transform;
                    if (tr != null) owned.Add(tr);
                }
                if (owned.Count == 0) return;

                int hit = 0;
                for (int i = 0; i < _bones.Count; i++)
                {
                    if (_bones[i].Bone == null || !owned.Contains(_bones[i].Bone)) continue;
                    _bones[i].ForeignDriven = true;
                    hit++;
                }

                if (hit > 0)
                    BellyThighPhysicsPlugin.Diag(CharaName + ": " + hit +
                        " bone(s) belong to Studio FK - left alone");
            }
            catch { /* not in Studio */ }
        }

        private static void AddOwnCollider(Dictionary<string, Transform> lookup,
            List<OwnCol> cols, string boneName, float radius, bool limbTip)
        {
            Transform bone;
            if (!lookup.TryGetValue(boneName, out bone)) return;

            cols.Add(new OwnCol { Bone = bone, Radius = radius, IsLimbTip = limbTip });
        }

        /// <summary>
        /// Gathers every transform under <paramref name="root"/> into a
        /// name -> candidates multimap. Candidates, not one winner: a rig can
        /// legitimately carry several transforms with the same name (uncensor and
        /// Better Penetration bodies bring their own copy of the skeleton), and
        /// which one is the live one can only be decided once the skinning of
        /// every mesh is known - see <see cref="ResolveBones"/>.
        /// The visited set matters: objHeadBone sits INSIDE objBodyBone, so a
        /// second walk would report every face bone as a duplicate of itself.
        /// </summary>
        private static void CollectBones(GameObject root,
            Dictionary<string, List<Transform>> cand, HashSet<Transform> skeleton)
        {
            if (root == null) return;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (skeleton != null && !skeleton.Add(t)) continue; // already walked

                List<Transform> list;
                if (!cand.TryGetValue(t.name, out list))
                {
                    list = new List<Transform>(1);
                    cand.Add(t.name, list);
                }
                list.Add(t);
            }
        }

        /// <summary>
        /// Picks one transform per bone name. The order of preference is the whole
        /// point: a bone the BODY mesh is skinned to beats a bone only some piece
        /// of clothing references, which beats a bone nothing is bound to at all.
        /// Driving the wrong copy is invisible in every other diagnostic - the
        /// simulation runs perfectly, the numbers look right, and the character
        /// simply does not move.
        /// </summary>
        private Dictionary<string, Transform> ResolveBones(Dictionary<string, List<Transform>> cand)
        {
            var lookup = new Dictionary<string, Transform>(cand.Count);
            _dupeNames.Clear();
            foreach (var kv in cand)
            {
                var list = kv.Value;
                if (list.Count == 1) { lookup.Add(kv.Key, list[0]); continue; }

                _dupeNames[kv.Key] = list.Count;

                Transform best = list[0];
                int bestRank = -1;
                for (int i = 0; i < list.Count; i++)
                {
                    int rank = CoreSkinBones.Contains(list[i]) ? 2
                             : SkinnedBones.Contains(list[i]) ? 1 : 0;
                    if (rank > bestRank) { bestRank = rank; best = list[i]; }
                }
                lookup.Add(kv.Key, best);
            }
            return lookup;
        }

        private void BuildGameColliders()
        {
            var list = new List<GCol>();
            try
            {
                var dbs = ChaControl.GetComponentsInChildren<DynamicBoneCollider>(true);
                for (int i = 0; i < dbs.Length; i++)
                {
                    var db = dbs[i];
                    if (db == null || db.m_Bound == DynamicBoneCollider.Bound.Inside) continue;
                    string n = db.name.ToLowerInvariant();
                    if (n.Contains("floor")) continue;
                    bool tip = n.Contains("hand") || n.Contains("wrist") || n.Contains("forearm")
                               || n.Contains("foot") || n.Contains("toe") || n.Contains("finger");
                    list.Add(new GCol { Db = db, Tip = tip });
                }
            }
            catch { }
            GameCols = list.ToArray();
        }

        /// <summary>Skin samples a flesh bone carries at most.</summary>
        internal const int MaxSamples = 24;

        /// <summary>Share of a skin point's weight on the breast's bones from
        /// which it is the breast's skin and no sample of the bone under it:
        /// a body in a breast stands in front of the breast's root, behind
        /// its skin, and that skin is the breast's to move.</summary>
        private const float BreastCarried = 0.15f;

        /// <summary>Up to 24 skin vertices per flesh bone (weight >= 0.35), from
        /// the body mesh - where the contact touches this bone's flesh - with
        /// the skin's normal there. Skin the breast carries (BreastCarried)
        /// is a sample of the breast's bones only.</summary>
        private void BuildFleshSamples()
        {
            try
            {
                var smr = ChaControl.rendBody as SkinnedMeshRenderer;
                if (smr == null || smr.sharedMesh == null || !smr.sharedMesh.isReadable) return;
                var mesh = smr.sharedMesh;
                var bones = smr.bones;
                var bp = mesh.bindposes;
                var bw = mesh.boneWeights;
                var verts = mesh.vertices;
                if (bones == null || bp == null || bw == null || verts == null || bw.Length != verts.Length) return;
                var norms = mesh.normals;
                if (norms != null && norms.Length != verts.Length) norms = null;
                var index = new Dictionary<Transform, int>();
                for (int i = 0; i < bones.Length && i < bp.Length; i++)
                    if (bones[i] != null && !index.ContainsKey(bones[i])) index[bones[i]] = i;
                var breastBone = new bool[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    string bn = bones[i] != null ? bones[i].name : null;
                    breastBone[i] = bn != null && (bn.IndexOf("bust", StringComparison.OrdinalIgnoreCase) >= 0
                                                   || bn.IndexOf("bnip", StringComparison.OrdinalIgnoreCase) >= 0);
                }
                var lists = new Dictionary<int, List<int>>();
                for (int b = 0; b < _bones.Count; b++)
                {
                    var jb = _bones[b];
                    jb.HasSamples = false;
                    int bi;
                    if (jb.Bone == null || jb.Rotational || jb.CarrySolo || !index.TryGetValue(jb.Bone, out bi)) continue;
                    if (!JellyTissue.IsContactZone((int)jb.Group)) continue;
                    if (!lists.ContainsKey(bi)) lists[bi] = new List<int>();
                }
                if (lists.Count == 0) return;
                for (int v = 0; v < bw.Length; v++)
                {
                    var w = bw[v];
                    float onBreast = BreastShare(breastBone, w.boneIndex0, w.weight0) + BreastShare(breastBone, w.boneIndex1, w.weight1)
                                     + BreastShare(breastBone, w.boneIndex2, w.weight2) + BreastShare(breastBone, w.boneIndex3, w.weight3);
                    bool breastSkin = onBreast >= BreastCarried;
                    TryAddSample(lists, breastBone, breastSkin, w.boneIndex0, w.weight0, v);
                    TryAddSample(lists, breastBone, breastSkin, w.boneIndex1, w.weight1, v);
                    TryAddSample(lists, breastBone, breastSkin, w.boneIndex2, w.weight2, v);
                    TryAddSample(lists, breastBone, breastSkin, w.boneIndex3, w.weight3, v);
                }
                for (int b = 0; b < _bones.Count; b++)
                {
                    var jb = _bones[b];
                    int bi;
                    List<int> l;
                    if (jb.Bone == null || !index.TryGetValue(jb.Bone, out bi) || !lists.TryGetValue(bi, out l) || l.Count == 0) continue;
                    int n = Mathf.Min(MaxSamples, l.Count);
                    jb.SampleBind = new Vector3[n];
                    jb.SampleNormalBind = norms != null ? new Vector3[n] : null;
                    Vector3 sum = Vector3.zero;
                    for (int k = 0; k < n; k++)
                    {
                        int at = l[(int)((long)k * l.Count / n)];
                        jb.SampleBind[k] = verts[at];
                        if (norms != null) jb.SampleNormalBind[k] = norms[at];
                        sum += jb.SampleBind[k];
                    }
                    jb.SampleBindpose = bp[bi];
                    jb.SampleCenterBind = sum / n;
                    Matrix4x4 m = jb.Bone.localToWorldMatrix * jb.SampleBindpose;
                    Vector3 cw = m.MultiplyPoint3x4(jb.SampleCenterBind);
                    float rad = 0f;
                    for (int k = 0; k < n; k++)
                        rad = Mathf.Max(rad, (m.MultiplyPoint3x4(jb.SampleBind[k]) - cw).magnitude);
                    jb.SampleRadius = rad;
                    jb.HasSamples = true;
                }
            }
            catch (Exception e)
            {
                BellyThighPhysicsPlugin.Diag(CharaName + ": flesh samples for contact not built: " + e.Message);
            }
        }

        private static void TryAddSample(Dictionary<int, List<int>> lists, bool[] breastBone, bool breastSkin, int bone, float weight, int v)
        {
            List<int> l;
            if (weight < 0.35f || bone < 0 || bone >= breastBone.Length) return;
            if (breastSkin && !breastBone[bone]) return;
            if (lists.TryGetValue(bone, out l)) l.Add(v);
        }

        private static float BreastShare(bool[] breastBone, int bone, float weight)
        {
            return bone >= 0 && bone < breastBone.Length && breastBone[bone] ? weight : 0f;
        }

        private void CollectSkinnedBones()
        {
            SkinnedBones.Clear();
            CoreSkinBones.Clear();
            if (ChaControl == null) return;
            // The body and head renderers are what "the character" visually IS.
            // Clothes, hair and accessories have their own copies of parts of the
            // rig, and a bone that only THEY reference moves cloth, not flesh.
            AddSkinBones(ChaControl.objBody, CoreSkinBones);
            AddSkinBones(ChaControl.objHead, CoreSkinBones);
            try
            {
                var smrs = ChaControl.gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++)
                {
                    var bs = smrs[i].bones;
                    if (bs == null) continue;
                    for (int b = 0; b < bs.Length; b++)
                        if (bs[b] != null) SkinnedBones.Add(bs[b]);
                }
            }
            catch { }
        }

        /// <summary>
        /// True when moving this transform actually deforms the character's flesh.
        /// The bone itself does not have to be a skinning bone: rotating a joint
        /// (cf_j_knee, cf_j_hips) moves everything below it, and the skinning bones
        /// are its children. Only a transform with no skinned descendant at all is
        /// a dead end.
        /// </summary>
        internal bool DrivesSkin(Transform t)
        {
            if (t == null) return false;
            if (CoreSkinBones.Count == 0) return true; // nothing to judge by
            if (CoreSkinBones.Contains(t)) return true;
            return HasSkinnedDescendant(t, 3);
        }

        private bool HasSkinnedDescendant(Transform t, int depth)
        {
            if (depth <= 0) return false;
            for (int i = 0; i < t.childCount; i++)
            {
                var ch = t.GetChild(i);
                if (CoreSkinBones.Contains(ch)) return true;
                if (HasSkinnedDescendant(ch, depth - 1)) return true;
            }
            return false;
        }

        /// <summary>
        /// Fills every bone's <see cref="JiggleBone.MeshWeight"/> (the total vertex
        /// weight it carries in the body/head meshes) and shouts in the log about
        /// zones that carry none. Runs at scan time so the diagnosis is in the log
        /// by itself - a failure this invisible must not depend on somebody
        /// thinking to press a report button.
        ///
        /// The last blind spot: a bone can be present in the skeleton, listed in
        /// the renderer's bone array, and still have NO vertices weighted to it.
        /// Bodies that went through Blender (custom uncensors, re-exported meshes)
        /// routinely lose the cf_s_* deform weights while keeping the bones. The
        /// simulation then runs perfectly and deforms absolutely nothing, which is
        /// indistinguishable from working physics in every other diagnostic.
        /// </summary>
        private void MeasureMeshWeights()
        {
            var weights = ComputeSkinWeights();
            if (weights.Count == 0) return;

            var zoneTotal = new float[Jiggle.GroupCount];
            var zoneBones = new int[Jiggle.GroupCount];
            for (int i = 0; i < _bones.Count; i++)
            {
                var jb = _bones[i];
                if (jb.Bone == null) continue;
                float w;
                weights.TryGetValue(jb.Bone, out w);
                // A joint carries no weight itself - the flesh hangs off its
                // children. Count those instead, or every rotational zone would
                // look broken.
                if (w <= 0f && jb.Rotational) w = DescendantWeight(jb.Bone, weights, 3);
                jb.MeshWeight = w;

                int g = (int)jb.Group;
                if (g == (int)JiggleGroup.Hair || g == (int)JiggleGroup.Clothes) continue;
                zoneTotal[g] += w;
                zoneBones[g]++;
            }

            var dead = new System.Text.StringBuilder();
            for (int g = 0; g < Jiggle.GroupCount; g++)
                if (zoneBones[g] > 0 && zoneTotal[g] < 1f)
                    dead.Append((JiggleGroup)g).Append(' ');

            if (dead.Length > 0)
            {
                SetupNote(CharaName +
                    ": these zones drive bones with NO vertex weight in the body mesh - " +
                    "the simulation runs but deforms nothing: " + dead);
            }
        }

        private static float DescendantWeight(Transform t, Dictionary<Transform, float> weights, int depth)
        {
            if (depth <= 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < t.childCount; i++)
            {
                var ch = t.GetChild(i);
                float w;
                weights.TryGetValue(ch, out w);
                sum += w + DescendantWeight(ch, weights, depth - 1);
            }
            return sum;
        }

        internal Dictionary<Transform, float> ComputeSkinWeights()
        {
            var res = new Dictionary<Transform, float>();
            if (ChaControl == null) return res;
            AddMeshWeights(ChaControl.objBody, res);
            AddMeshWeights(ChaControl.objHead, res);
            return res;
        }

        private static void AddMeshWeights(GameObject root, Dictionary<Transform, float> into)
        {
            if (root == null) return;
            try
            {
                var smrs = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++)
                {
                    var smr = smrs[i];
                    var mesh = smr.sharedMesh;
                    var bones = smr.bones;
                    if (mesh == null || bones == null) continue;
                    var bw = mesh.boneWeights;
                    if (bw == null) continue;
                    for (int v = 0; v < bw.Length; v++)
                    {
                        var w = bw[v];
                        AddW(into, bones, w.boneIndex0, w.weight0);
                        AddW(into, bones, w.boneIndex1, w.weight1);
                        AddW(into, bones, w.boneIndex2, w.weight2);
                        AddW(into, bones, w.boneIndex3, w.weight3);
                    }
                }
            }
            catch { }
        }

        private static void AddW(Dictionary<Transform, float> into, Transform[] bones, int idx, float w)
        {
            if (w <= 0f || idx < 0 || idx >= bones.Length) return;
            var t = bones[idx];
            if (t == null) return;
            float cur;
            into.TryGetValue(t, out cur);
            into[t] = cur + w;
        }

        private static void AddSkinBones(GameObject root, HashSet<Transform> into)
        {
            if (root == null) return;
            try
            {
                var smrs = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                for (int i = 0; i < smrs.Length; i++)
                {
                    var bs = smrs[i].bones;
                    if (bs == null) continue;
                    for (int b = 0; b < bs.Length; b++)
                        if (bs[b] != null) into.Add(bs[b]);
                }
            }
            catch { }
        }

        /// <summary>
        /// Hairs normally come with their own DynamicBone physics - those are left
        /// alone. For hair pieces WITHOUT any DynamicBone we add our jiggle to
        /// their bone chains (weight grows with chain depth, so roots stay put).
        /// </summary>
        private void SetupHairBones()
        {
            var hairObjs = ChaControl.objHair;
            if (hairObjs == null) return;
            for (int h = 0; h < hairObjs.Length; h++)
            {
                var part = hairObjs[h];
                if (part == null) continue;
                if (part.GetComponentsInChildren<DynamicBone>(true).Length > 0) continue;
                var skinned = new HashSet<Transform>();
                AddSkinBones(part, skinned);
                AddChains(part.transform, 0, JiggleGroup.Hair, skinned);
            }
        }

        /// <summary>
        /// Clothes physics: most clothes are skinned to the BODY skeleton and
        /// already move with our body groups. This picks up clothing pieces that
        /// have their OWN extra bones (ribbons, dangling parts) but no native
        /// DynamicBone physics.
        /// </summary>
        private void SetupClothesBones()
        {
            var clothObjs = ChaControl.objClothes;
            if (clothObjs == null) return;
            for (int h = 0; h < clothObjs.Length; h++)
            {
                var part = clothObjs[h];
                if (part == null) continue;
                if (part.GetComponentsInChildren<DynamicBone>(true).Length > 0) continue;
                var skinned = new HashSet<Transform>();
                AddSkinBones(part, skinned);
                AddChains(part.transform, 0, JiggleGroup.Clothes, skinned);
            }
        }

        /// <summary>
        /// Walks a hair / clothes bone tree. Body-skeleton transforms are skipped
        /// but the walk CONTINUES through them: clothes prefabs carry a copy of the
        /// character skeleton and driving those twice corrupts the pose, yet hair
        /// hangs off exactly such bones.
        ///
        /// The check is by identity, not by name. Filtering on the "cf_j_/cf_s_"
        /// prefixes also matched hair bones - they follow the same convention -
        /// and, worse, aborted the whole subtree, which is what silently killed all
        /// hair physics.
        ///
        /// Only a transform some mesh of the piece is skinned to (skinned) is a
        /// bone. The piece's own structure - the part's root, the object
        /// nodes a top or a skirt hangs from (cf_o_root, n_top_a, the
        /// clothing's named pivots) - is not: the game moves those nodes by
        /// decimetres when it rebuilds the piece, so a spring on them chased
        /// a jumping target, sat on the zone's ceiling and threw the whole
        /// garment 3-5 cm back and forth on a standing character.
        /// </summary>
        private void AddChains(Transform t, int depth, JiggleGroup group, HashSet<Transform> skinned)
        {
            if (depth > 8) return;
            if (_bones.Count > 500)
            {
                // Never truncate silently: a character with very busy hair/clothes
                // would otherwise report "everything ok" while whole chains were
                // never picked up at all.
                if (!_boneCapWarned)
                {
                    _boneCapWarned = true;
                    BellyThighPhysicsPlugin.Diag(CharaName +
                        ": bone cap (500) reached - some hair/clothes chains are not simulated");
                }
                return;
            }

            bool isBodyBone = _bodySkeleton != null && _bodySkeleton.Contains(t);
            if (!isBodyBone && depth >= 2 && skinned.Contains(t) && t.GetComponent<Renderer>() == null)
                AddBone(t, group, Mathf.Clamp(0.30f + 0.35f * (depth - 2), 0.3f, 1f));

            for (int i = 0; i < t.childCount; i++)
                AddChains(t.GetChild(i), depth + 1, group, skinned);
        }
    }

    /// <summary>
    /// The settings a scene brings along hold only while that scene is open.
    /// The user's own values are noted before the first scene changes them and
    /// come back with a new scene, a scene without such settings, and when the
    /// game closes - so a scene never rewrites the user's config for good.
    /// A setting changed by hand while a scene is open is the user's own from
    /// then on.
    /// </summary>
    internal static class JellySceneSettings
    {
        private static readonly Dictionary<ConfigEntryBase, object> _own = new Dictionary<ConfigEntryBase, object>();
        private static readonly Dictionary<ConfigEntryBase, object> _sceneSet = new Dictionary<ConfigEntryBase, object>();

        /// <summary>Before a scene's settings go in: note the user's own.</summary>
        internal static void Remember(List<ConfigEntryBase> entries)
        {
            foreach (var e in entries)
            {
                if (e == null) continue;
                object set;
                if (_sceneSet.TryGetValue(e, out set) && !Equals(e.BoxedValue, set))
                    _own[e] = e.BoxedValue; // changed by hand since: the user's own now
                else if (!_own.ContainsKey(e))
                    _own[e] = e.BoxedValue;
            }
        }

        /// <summary>After a scene's settings went in: what the scene set.</summary>
        internal static void Record(List<ConfigEntryBase> entries)
        {
            foreach (var e in entries)
            {
                if (e == null) continue;
                _sceneSet[e] = e.BoxedValue;
                if (e.ConfigFile != null && _watched.Add(e.ConfigFile))
                    e.ConfigFile.SettingChanged += AfterSave;
            }
        }

        private static readonly HashSet<ConfigFile> _watched = new HashSet<ConfigFile>();
        private static bool _writingOwn;

        /// <summary>BepInEx saves the current value of every entry of a file
        /// when any one of them changes - with a scene open, the scene's
        /// values too, which would make them the user's own for good. Right
        /// after such a save the file is written again with the user's own
        /// values in their place.</summary>
        private static void AfterSave(object sender, SettingChangedEventArgs e)
        {
            if (_writingOwn || _own.Count == 0 || e == null || e.ChangedSetting == null) return;
            ConfigFile file = e.ChangedSetting.ConfigFile;
            if (file == null || !file.SaveOnConfigSet) return; // nothing was written
            WriteOwn(file);
        }

        /// <summary>The window's held save (MfShell.ConfigHoldRelease) writes
        /// every entry at once - with a scene open, the scene's values too:
        /// the user's own go back into the file right after it.</summary>
        internal static void AfterHeldSave(ConfigFile file)
        {
            if (!_writingOwn && _own.Count > 0 && file != null) WriteOwn(file);
        }

        private static void WriteOwn(ConfigFile file)
        {
            var swapped = new List<KeyValuePair<ConfigEntryBase, object>>();
            _writingOwn = true;
            try
            {
                foreach (var kv in _own)
                {
                    var entry = kv.Key;
                    object set;
                    if (entry.ConfigFile != file || !_sceneSet.TryGetValue(entry, out set)
                        || !Equals(entry.BoxedValue, set) || Equals(set, kv.Value)) continue;
                    if (SetSilently(entry, kv.Value)) swapped.Add(new KeyValuePair<ConfigEntryBase, object>(entry, set));
                }
                if (swapped.Count > 0) file.Save();
            }
            catch (Exception ex)
            {
                BellyThighPhysicsPlugin.Diag("own settings not written: " + ex.Message);
            }
            finally
            {
                foreach (var s in swapped) SetSilently(s.Key, s.Value);
                _writingOwn = false;
            }
        }

        /// <summary>Sets an entry's value without its change event (nothing
        /// reacts, nothing is saved): only around WriteOwn's save.</summary>
        private static bool SetSilently(ConfigEntryBase entry, object value)
        {
            try
            {
                var field = entry.GetType().GetField("_typedValue",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field == null || value == null || !field.FieldType.IsInstanceOfType(value)) return false;
                field.SetValue(entry, value);
                return true;
            }
            catch { return false; }
        }

        /// <summary>Runs an import without writing the config files: the
        /// scene's values are for this session only.</summary>
        internal static void Quietly(List<ConfigEntryBase> entries, Action import)
        {
            var files = new List<ConfigFile>();
            foreach (var e in entries)
                if (e != null && e.ConfigFile != null && e.ConfigFile.SaveOnConfigSet && !files.Contains(e.ConfigFile))
                    files.Add(e.ConfigFile);
            foreach (var f in files) f.SaveOnConfigSet = false;
            try { import(); }
            finally { foreach (var f in files) f.SaveOnConfigSet = true; }
        }

        /// <summary>The user's own values back (those not changed by hand
        /// since the scene set them).</summary>
        internal static void RestoreOwn()
        {
            if (_own.Count == 0) { _sceneSet.Clear(); return; }
            foreach (var kv in _own)
            {
                try
                {
                    object set;
                    if (_sceneSet.TryGetValue(kv.Key, out set) && Equals(kv.Key.BoxedValue, set)
                        && !Equals(kv.Key.BoxedValue, kv.Value))
                        kv.Key.BoxedValue = kv.Value;
                }
                catch { }
            }
            _own.Clear();
            _sceneSet.Clear();
            BellyThighPhysicsPlugin.Diag("the user's own global settings are back");
        }
    }

    /// <summary>
    /// Stores the panel's extras (contact, skirts, accessories, IK swing...)
    /// inside the studio scene, so a scene opens with the same ones it was
    /// saved with (for as long as it is open - see JellySceneSettings). The
    /// bone engine's own settings stay the user's: every bone zone is tuned
    /// on them, so a scene never brings its own. Every character's settings
    /// (both engines) are in the scene's data too, under the character's
    /// scene key ("c"); nothing is written into a character's card, and a
    /// character placed into a scene starts from the standard.
    /// </summary>
    public class JellySceneController : KKAPI.Studio.SaveLoad.SceneCustomFunctionController
    {
        protected override void OnSceneSave()
        {
            var data = new PluginData { version = 1 };
            if (MeinaForge.MfPlugin.ForgeRunning)
            {
                var x = MeinaForge.ForgeHost.ExportExtras();
                if (x != null) data.data["x"] = x;
            }
            data.data["c"] = ExportCharacters();
            SetExtendedData(data);
            if (ExtendedSave.GetSceneExtendedDataById(BellyThighPhysicsPlugin.LegacyDataId) != null)
                ExtendedSave.SetSceneExtendedDataById(BellyThighPhysicsPlugin.LegacyDataId, null);
            BellyThighPhysicsPlugin.Diag("panel settings written into the scene");
        }

        protected override void OnSceneLoad(KKAPI.Studio.SaveLoad.SceneOperationKind operation,
            KKAPI.Utilities.ReadOnlyDictionary<int, Studio.ObjectCtrlInfo> loadedItems)
        {
            var log = BellyThighPhysicsPlugin.Log;
            if (operation == KKAPI.Studio.SaveLoad.SceneOperationKind.Clear)
            {
                JellySceneSettings.RestoreOwn();
                return;
            }
            // Bone engine settings an older scene may carry ("g") are
            // not taken: the bone zones are tuned on the user's own.
            var data = GetExtendedData()
                ?? ExtendedSave.GetSceneExtendedDataById(BellyThighPhysicsPlugin.LegacyDataId);
            // The characters this operation brought in take the settings the
            // scene holds for them - on a merge (Import) too.
            try { ApplyCharacters(data, loadedItems); }
            catch (Exception e)
            {
                if (log != null) log.LogWarning("[IsvratJelly] character settings failed to load from the scene: " + e.Message);
            }
            // Another scene merged into this one: this scene's panel settings stay.
            if (operation == KKAPI.Studio.SaveLoad.SceneOperationKind.Import) return;
            try
            {
                object extras;
                if (!MeinaForge.MfPlugin.ForgeRunning || data == null || !data.data.TryGetValue("x", out extras)
                    || !(extras is System.Collections.IDictionary))
                {
                    JellySceneSettings.RestoreOwn();
                    BellyThighPhysicsPlugin.Diag("scene carries no panel settings - the user's own ones");
                    return;
                }
                var entries = MeinaForge.ForgeHost.ExtraEntries();
                // A setting the scene does not carry is the user's own, not
                // what the scene open before set.
                JellySceneSettings.Quietly(entries, JellySceneSettings.RestoreOwn);
                JellySceneSettings.Remember(entries);
                JellySceneSettings.Quietly(entries, () =>
                    MeinaForge.ForgeHost.ImportExtras((System.Collections.IDictionary)extras));
                JellySceneSettings.Record(entries);
                BellyThighPhysicsPlugin.Diag("panel settings taken from the scene (for as long as it is open)");
            }
            catch (Exception e)
            {
                if (log != null) log.LogWarning("[IsvratJelly] scene settings failed to load: " + e.Message);
            }
        }

        /// <summary>A copied character takes its source's settings (the copy
        /// itself loads as a new character: the standard).</summary>
        protected override void OnObjectsCopied(KKAPI.Utilities.ReadOnlyDictionary<int, Studio.ObjectCtrlInfo> copiedItems)
        {
            var studio = Studio.Studio.Instance;
            if (copiedItems == null || studio == null || studio.dicObjectCtrl == null) return;
            foreach (var kv in copiedItems)
            {
                Studio.ObjectCtrlInfo src;
                if (!studio.dicObjectCtrl.TryGetValue(kv.Key, out src)) continue;
                var one = ExportCharacter(src);
                if (one != null) ImportCharacter(kv.Value, one);
            }
        }

        /// <summary>Every character of the scene under its scene key: "b" the
        /// bone zones, "m" the mesh parts. A character the plugin was never
        /// switched on for gets no block.</summary>
        private static Dictionary<string, object> ExportCharacters()
        {
            var all = new Dictionary<string, object>();
            var studio = Studio.Studio.Instance;
            if (studio == null || studio.dicObjectCtrl == null) return all;
            foreach (var kv in studio.dicObjectCtrl)
            {
                var one = ExportCharacter(kv.Value);
                if (one != null) all[kv.Key.ToString()] = one;
            }
            return all;
        }

        private static Dictionary<string, object> ExportCharacter(Studio.ObjectCtrlInfo oci)
        {
            var ch = oci as Studio.OCIChar;
            if (ch == null || ch.charInfo == null) return null;
            var jc = ch.charInfo.GetComponent<BellyThighPhysicsController>();
            var sc = ch.charInfo.GetComponent<HS2Studio.SoftBody.SbChara>();
            var b = jc != null ? jc.ExportScene() : null;
            var m = sc != null ? sc.ExportScene() : null;
            if (b == null && m == null) return null;
            var one = new Dictionary<string, object>();
            if (b != null) one["b"] = b;
            if (m != null) one["m"] = m;
            return one;
        }

        private static void ImportCharacter(Studio.ObjectCtrlInfo oci, System.Collections.IDictionary one)
        {
            var ch = oci as Studio.OCIChar;
            if (ch == null || ch.charInfo == null || one == null) return;
            var jc = ch.charInfo.GetComponent<BellyThighPhysicsController>();
            var sc = ch.charInfo.GetComponent<HS2Studio.SoftBody.SbChara>();
            if (jc != null && one.Contains("b")) jc.ImportScene(one["b"] as System.Collections.IDictionary);
            if (sc != null && one.Contains("m")) sc.ImportScene(one["m"] as System.Collections.IDictionary);
        }

        /// <summary>The scene's settings onto the characters it loaded. A
        /// scene saved before the settings moved into the scene's own data has
        /// no "c" block: its characters read theirs once from the data inside
        /// their cards in the scene.</summary>
        private static void ApplyCharacters(PluginData data, KKAPI.Utilities.ReadOnlyDictionary<int, Studio.ObjectCtrlInfo> loadedItems)
        {
            if (loadedItems == null) return;
            object chars = null;
            if (data != null && data.data != null) data.data.TryGetValue("c", out chars);
            var dict = chars as System.Collections.IDictionary;
            int taken = 0;
            foreach (var kv in loadedItems)
            {
                var ch = kv.Value as Studio.OCIChar;
                if (ch == null || ch.charInfo == null) continue;
                if (dict != null)
                {
                    var key = kv.Key.ToString();
                    if (!dict.Contains(key)) continue;
                    ImportCharacter(ch, dict[key] as System.Collections.IDictionary);
                    taken++;
                    continue;
                }
                var jc = ch.charInfo.GetComponent<BellyThighPhysicsController>();
                var sc = ch.charInfo.GetComponent<HS2Studio.SoftBody.SbChara>();
                if (jc != null) jc.ImportFromOldScene();
                if (sc != null) sc.ImportFromOldScene();
                taken++;
            }
            BellyThighPhysicsPlugin.Diag("character settings from the scene: " + taken + (dict == null ? " (older scene: from the characters' card data)" : ""));
        }
    }

    /// <summary>
    /// Runs the spring simulation once per frame in Camera.onPreCull - i.e. after
    /// all LateUpdate calls (animator, body sliders, ABMX, vanilla DynamicBones)
    /// but before rendering. Writing the offset this late means nothing can fight
    /// us over the bone transform, and next frame the game rewrites the pose so
    /// offsets never accumulate.
    /// </summary>
    internal static class JiggleDriver
    {
        /// <summary>Clothes slot fully worn (0 top, 1 bottom, 3 panties,
        /// 5 pantyhose).</summary>
        private static bool Worn(ChaControl cc, int slot)
        {
            return cc.objClothes != null && cc.objClothes.Length > slot && cc.objClothes[slot] != null
                && cc.objClothes[slot].activeSelf && cc.fileStatus.clothesState[slot] == 0;
        }

        private static readonly List<BellyThighPhysicsController> Controllers = new List<BellyThighPhysicsController>();
        private static bool _hooked;
        private static int _lastFrame = -1;
        /// <summary>The frame the end-of-frame revert took the swings off in
        /// (RevertSwingsAfterRender), and a camera drawing after it with the
        /// swings on again (ReshowForLateRender) until its drawing is done
        /// (EndReshow).</summary>
        private static int _swingsOffFrame = -1;
        private static bool _swingsReshown;

        // A transform may be written by exactly one jiggle bone per frame. A
        // second writer would read the already-offset pose and remember it as the
        // clean base - corruption that survives even disabling the plugin.
        private static readonly HashSet<Transform> WrittenThisFrame = new HashSet<Transform>();

        // Bones/eyes currently carrying the offset. The offset is written late in
        // the frame (after every LateUpdate, just before skinning) and taken off
        // at the start of the next frame - so every other system, including
        // plugins that cache bone transforms (Better Penetration, PseudoMaker,
        // pregnancy mods), only ever sees the game's own clean pose and cannot
        // bake our wobble into its state.
        private static readonly List<BellyThighPhysicsController.JiggleBone> DirtyBones =
            new List<BellyThighPhysicsController.JiggleBone>();

        /// <summary>Start of frame: take the offset back off, but only where the
        /// value is still ours (if the game overwrote it, leave its value alone).</summary>
        private static void AddDirty(BellyThighPhysicsController.JiggleBone jb)
        {
            if (jb.InDirtyList) return;
            jb.InDirtyList = true;
            DirtyBones.Add(jb);
        }

        internal static void RevertAll()
        {
            for (int i = 0; i < DirtyBones.Count; i++)
            {
                var jb = DirtyBones[i];
                if (jb.Bone != null && jb.HasLast && jb.Rotational)
                {
                    // Swing bones: put the clean rotation back if ours survived.
                    float angOurs = Quaternion.Angle(jb.Bone.localRotation, jb.LastSetRot);
                    float angBase = Quaternion.Angle(jb.Bone.localRotation, jb.BaseLocalRot);
                    if (angOurs < 0.01f || angOurs < angBase * 0.5f)
                    {
                        if (_captureRender)
                        {
                            // What the skin was drawn with: put back after the
                            // simulation so accessories render the same swing.
                            jb.RenderRot = jb.Bone.localRotation;
                            jb.RenderFrame = Time.frameCount;
                        }
                        jb.Bone.localRotation = jb.BaseLocalRot;
                    }
                    jb.HasLast = false;
                    // MUST clear before continuing: left set, AddDirty would refuse
                    // the bone for the rest of the session, the joint would be
                    // reverted only once and the simulation would read a pose that
                    // still carries the previous swing - the swing compounding on
                    // itself instead of being rebuilt each frame.
                    jb.InDirtyList = false;
                    continue;
                }
                if (jb.Bone != null && jb.HasLast)
                {
                    // Is what we see still essentially OUR value?
                    //
                    // Exact equality is not enough. If anything nudges the bone
                    // even slightly, the check fails, the offset pose is taken for
                    // the game's new rest pose, and next frame's offset is added on
                    // top of it. That compounds every frame - invisible at weak
                    // settings, a runaway deformation at strong ones, and no state
                    // reset can undo it because the corruption lives in the base.
                    //
                    // So: it is ours whenever it is far closer to what we wrote
                    // than to the pose we wrote it from.
                    Vector3 curPos = jb.Bone.localPosition;
                    Vector3 clean;
                    int oursN = CleanPose(curPos, jb.LastSetLocal, jb.BaseLocal, jb.RevertSeen, jb.HasRevertSeen, out clean);
                    jb.RevertSeen = curPos;
                    jb.HasRevertSeen = true;
                    if (MeinaForge.MfLog.On)
                    {
                        jb.DbgRevertCur = curPos;
                        jb.DbgRevertOurs = oursN;
                    }
                    if (oursN == 3)
                    {
                        // Our value survived - the bone is ours to drive.
                        jb.Bone.localPosition = jb.BaseLocal;
                        jb.ForeignFrames = 0;
                    }
                    else
                    {
                        // Somebody else wrote this bone after us, in whole or
                        // in part. Their part is the truth now - kept; our
                        // offset comes off where it is still there. Handing
                        // the bone over for good is opt-in: NodesConstraints
                        // rewrites bones every frame by design, and backing off
                        // there would kill the physics entirely.
                        jb.Bone.localPosition = clean;
                        if (oursN == 0 && ++jb.ForeignFrames > 10 && BellyThighPhysicsPlugin.ForeignBackoff.Value)
                            jb.ForeignDriven = true;
                    }
                }
                jb.HasLast = false;
                jb.InDirtyList = false;
            }
            DirtyBones.Clear();
            // NOTE: eye materials are deliberately NOT reverted here. The game's
            // eye controller pushes its offset field into the material during its
            // own Update, so clearing the field at the start of the frame would
            // erase the pupil wobble before it ever reaches the material.
            // ApplyEyeUv does its own clean-base recovery instead.
        }

        /// <summary>
        /// Whose is the bone, axis by axis. Our last write was BaseLocal plus
        /// our offset; the bone now holds cur. An axis is still ours when it
        /// holds our write (within 0.01 mm) or lies far closer to it than to
        /// the pose we wrote from - then our offset comes off it. Any other
        /// axis was written by someone else, and that value is the game's
        /// pose on that axis. A whole-vector test could not tell the two
        /// apart: the Studio animator writes an elbow or leg deform bone's x
        /// and z every frame (its clip carries no y) on top of the bone mod
        /// (ABMX) that moved the bone by a fixed vector before our write, so
        /// the bone held our y on the animator's x and z - neither our write
        /// nor the game's pose. Taken for the game's pose, our y went on top
        /// of itself; taken for ours, it did not; which of the two won
        /// depended on the size of the offset, and the flesh flickered
        /// between the two rest poses for as long as the character stood
        /// still after a move.
        ///
        /// A value the bone held at this same point last frame (seen) is
        /// theirs whatever its distance from our write: the animator and a
        /// bone mod write the same absolute value every frame, and our
        /// offset passes through its negative on the way back, where the
        /// nearness test alone took the game's pose for our write (the knee
        /// flesh, bone mod 6 mm, jumped by that much on such frames). The
        /// nearness test is left for a value that is neither: a nudge on
        /// top of our write, or a pose in motion. Returns how many axes are
        /// ours (3 = all).
        /// </summary>
        private static int CleanPose(Vector3 cur, Vector3 lastSet, Vector3 baseLocal, Vector3 seen, bool hasSeen, out Vector3 clean)
        {
            clean = cur;
            int ours = 0;
            for (int c = 0; c < 3; c++)
            {
                float dO = Mathf.Abs(cur[c] - lastSet[c]);
                if (dO >= 1e-5f)
                {
                    if (hasSeen && Mathf.Abs(cur[c] - seen[c]) < 1e-5f) continue;
                    float dB = Mathf.Abs(cur[c] - baseLocal[c]);
                    if (dO >= dB * 0.5f) continue;
                }
                clean[c] = cur[c] - (lastSet[c] - baseLocal[c]);
                ours++;
            }
            return ours;
        }

        /// <summary>Set only around the revert at the start of the simulation:
        /// that revert records the swung joint rotations the skin was drawn with.</summary>
        private static bool _captureRender;

        /// <summary>Self-test switches. ShowSwings off = accessories drawn
        /// without the joint swing. ProbeDeg != 0 lays a fixed
        /// swing of that many degrees on ProbeBone, so the effect is visible in a
        /// still screenshot.</summary>
        internal static bool ShowSwings = true;
        internal static float ProbeDeg;
        internal static string ProbeBone = "cf_j_arm00_L";

        /// <summary>
        /// After the simulation: put the joint swings the skin was drawn with
        /// back on the joints. The swing goes on in LateUpdate, the skin is made
        /// from it, and the simulation takes it off again to read the clean pose -
        /// so rigid parts drawn after that (bracelets, armbands, anything an
        /// accessory hangs on the arm or leg) would be drawn without it and stand
        /// still while the arm swings through them. The value put back is the
        /// very one the skin got, so the accessory and the skin match exactly.
        /// The end-of-frame revert takes it off again before anything else reads
        /// it.
        /// </summary>
        internal static void ShowSwingsForRender()
        {
            if (!ShowSwings || !BellyThighPhysicsPlugin.Enabled.Value || IsSuspended) return;
            int frame = Time.frameCount;
            for (int ci = 0; ci < Controllers.Count; ci++)
            {
                var c = Controllers[ci];
                if (c == null || c.ChaControl == null || !c.SimEnabled) continue;
                var bones = c.Bones;
                for (int i = 0; i < bones.Count; i++)
                {
                    var jb = bones[i];
                    if (!jb.Rotational || jb.RenderFrame != frame) continue;
                    var bone = jb.Bone;
                    if (bone == null || jb.ForeignDriven || !c.GroupOn[(int)jb.Group]) continue;
                    // Still the clean pose we left there? (Nothing else wrote it.)
                    if (Quaternion.Angle(bone.localRotation, jb.BaseLocalRot) > 0.01f) continue;
                    bone.localRotation = jb.RenderRot;
                    jb.LastSetRot = jb.RenderRot;
                    jb.HasLast = true;
                    AddDirty(jb);
                }
            }
        }

        /// <summary>
        /// End of the frame, after every camera has drawn: take the joint swings
        /// off, so the game, Studio and other plugins read the clean pose until
        /// the next LateUpdate lays the swing on again. A camera drawing after
        /// this (a recorder's capture) gets them back for its drawing
        /// (ReshowForLateRender).
        /// </summary>
        internal static void RevertSwingsAfterRender()
        {
            _swingsOffFrame = Time.frameCount;
            for (int i = 0; i < DirtyBones.Count; i++)
            {
                var jb = DirtyBones[i];
                if (!jb.Rotational || !jb.HasLast || jb.Bone == null) continue;
                Quaternion now = jb.Bone.localRotation;
                float angOurs = Quaternion.Angle(now, jb.LastSetRot);
                float angBase = Quaternion.Angle(now, jb.BaseLocalRot);
                if (angOurs < 0.01f || angOurs < angBase * 0.5f)
                    jb.Bone.localRotation = jb.BaseLocalRot;
                // Stays in the dirty list: the next revert clears it as usual.
                jb.HasLast = false;
            }
        }


        // World-offset (in character space, meters) to eye-texture-UV conversion.
        // The conversion and the ceiling go together, so the Weight slider keeps
        // covering the same relative range; at ten times these the pupil slid
        // across most of the iris on an ordinary head turn, which read as a
        // twitch rather than as inertia.
        private const float EyeUvScale = 6f;
        private const float EyeUvMax = 0.0216f;
        // Share of the eye motion that is drawn: 1/32, every preset - the
        // eyes read as overdone at anything more.
        private const float EyeDrawScale = 0.03125f;
        // Pupils: the eyes' way (their target's speed in the character's frame,
        // in the eye plane) presses the pupil flat along it and widens it
        // across; both ease back as the motion slows, before a turn. The gauge
        // is full at EyeSpeedFull and eases in and out (smoothstep), so small
        // trembles barely press and the press rounds off at the top; at a full
        // gauge, Squeeze x1 presses the pupil by SqueezeMax of its size along
        // the way and Bulge x1 widens it by BulgeMax across.
        private const float EyeSpeedFull = 0.6f;
        private const float SqueezeMax = 0.15f;
        private const float BulgeMax = 0.15f;
        // The spring the pupil's size change follows its mark through (Jelly on
        // the Pupil tab sets its damping, PupilDampStiff at 0 .. PupilDampWobbly
        // at 1): slow enough to smooth the eyes' quick bounces out, so the
        // pupil eases into its shape and back.
        private const float PupilJellyHz = 2.5f;
        private const float PupilDampStiff = 1f;
        private const float PupilDampWobbly = 0.35f;
        // Self-test: hold the size change along X and Y until this time.
        internal static float PupilForceX;
        internal static float PupilForceY;
        internal static float PupilForceUntil = -1f;

        /// <summary>
        /// Absolute ceiling per zone, in game units, independent of the global
        /// Max offset slider. Without it, cranking that slider (it goes to 0.4)
        /// hands a finger root a 6 cm offset while the bone itself is ~2 cm long -
        /// the hand and the mouth simply fall apart. Small bones need small caps,
        /// no matter what the global says.
        /// </summary>
        private static readonly float[] GroupAbsoluteMax =
        {
            0.10f, // Belly
            0.10f, // Thigh
            0.020f, // Cheek
            0.08f, // Biceps
            0.05f, // Pussy
            0.20f, // Hair
            0.01f, // Eyes
            0.030f, // Neck
            0.08f, // Calf
            0.020f, // Chin
            0.012f, // Brows
            0.012f, // Lips
            0.010f, // Nose
            0.08f, // Forearm
            0.020f, // Ears
            1.00f, // Pupil (no bones)
            0.20f, // Clothes
            0.08f, // Back
            0.10f, // Butt
            0.010f, // Mouth
            0.10f, // Breast
            0.055f, // Shoulder (flesh bones; the joint swing is capped in degrees)
            0.055f, // Hips
            0.020f, // Elbow (flesh at the joint only; the joint is bone)
            0.015f, // Knee (the same: a kneecap that moves reads as the knee shaking)
            0.005f, // Fingers
            0.10f, // Pelvis
        };

        // Per-group scale of the global Max offset clamp: delicate zones get a
        // much tighter hard limit than flesh.
        /// <summary>Largest product of the global and the zone's own axis
        /// gain (10 x 10 would ask for a hundredfold motion).</summary>
        private const float MaxAxisGain = 12f;

        private static readonly float[] GroupMaxScale =
        {
            1.00f, // Belly
            1.30f, // Thigh - drawn past its ceiling (JellyTissue.DrawnCeiling 1.3)
            0.50f, // Cheek
            1.00f, // Biceps
            1.00f, // Pussy
            1.00f, // Hair
            0.15f, // Eyes
            0.50f, // Neck
            0.80f, // Calf
            0.50f, // Chin
            0.30f, // Brows
            0.40f, // Lips
            0.25f, // Nose
            0.80f, // Forearm
            0.50f, // Ears
            1.00f, // Pupil (no bones, unused)
            1.20f, // Clothes (dangling parts may swing wider)
            0.80f, // Back
            1.00f, // Butt
            0.40f, // Mouth
            1.00f, // Breast
            0.35f, // Shoulder - moves the whole arm, so the cap is tight
            0.35f, // Hips - moves the whole leg
            0.30f, // Elbow
            0.30f, // Knee
            0.15f, // Fingers - tiny bones, tiny cap
            1.00f, // Pelvis
        };

        /// <summary>
        /// A zone's ceilings at its strength. Returns how far past its hard
        /// limit the zone is drawn (1 = at it or under it).
        ///
        /// zoneLimit: the spring's own ceiling - the zone's (JellyTissue.Cap)
        /// x its amount over Some (1..2: Many reaches further), under the
        /// hard limit.
        ///
        /// groupClamp: the ceiling of the offset before its draw gain. The
        /// strength scales it with the motion: the slider sets the size of
        /// the motion, not only how soon it saturates. A zone drawn at a
        /// share of its spring (the face 27.5 %) is held at the hard limit
        /// over that share: held at the hard limit itself, its range would
        /// end at a quarter of it (a cheek at 5 mm under a 20 mm limit).
        ///
        /// The hard limit (hardBase: Max offset x the zone's share, and its
        /// absolute ceiling) is where the anatomy ends at a strength of
        /// 100 %. Up to it the ceiling follows the strength one to one. A
        /// strength above 100 % that asks for more carries the ceiling, and
        /// the hard limit with it, on past it (JellyTissue.PastLimit):
        /// every percent adds, each less than the one before - but not at a
        /// joint (JellyTissue.JointFlesh): the flesh round a knee, an elbow,
        /// a hip or a shoulder stops at its anatomy and only meets it more
        /// often with more strength (the soft ceiling rounds it off). Held at the
        /// limit, a zone that reached it would move the same at every
        /// strength from there on - the eyes and the lips already from
        /// 100 %.
        /// </summary>
        private static float ZoneCeiling(BellyThighPhysicsController c, int gi, float hardBase, float charScale,
            out float zoneLimit, out float groupClamp)
        {
            float capMul = c.Dyn[gi].CapMul > 0f ? c.Dyn[gi].CapMul : 1f;
            zoneLimit = Mathf.Min(hardBase, JellyTissue.Cap(gi) * capMul * charScale);
            float drawShare = Mathf.Min(1f, JellyTissue.OffsetDrawGain(gi));
            float top = hardBase / drawShare;
            float gain = c.GainOf(gi);
            float standard = JellyTissue.StandardStrength(gi);
            float asked = zoneLimit * (gain * standard);
            if (gain <= 1f || asked <= top || top <= 1e-9f || JellyTissue.JointFlesh(gi))
            {
                groupClamp = Mathf.Min(top, asked);
                return 1f;
            }
            groupClamp = JellyTissue.PastLimit(Mathf.Min(top, zoneLimit * standard) * gain, top);
            return Mathf.Max(1f, groupClamp / top);
        }

        /// <summary>
        /// A joint's swing limit this frame, degrees, before its draw gain.
        /// The rail (the bone's own, x the zone's axis slider) widens with
        /// the strength, up to 2.5 times - without that it would stay at a
        /// few degrees whatever the slider says: the first half of its
        /// travel would do nothing visible and the rest would press the
        /// joint against the rail. The zone's ceiling (JellyTissue.SwingCap
        /// x the bone's and the level's share) and the rail's 2.5 times are
        /// tuned to a strength of 100 %; above it both go on with the
        /// strength, slowly (JellyTissue.JointPast) - a joint is bone, and
        /// one swung as far as the flesh's ceilings go reads as broken.
        /// Widening the limit is safe; multiplying the measured angle by
        /// the strength is not (joints slam into the clamp and flicker).
        /// </summary>
        private static float SwingLimitNow(BellyThighPhysicsController.JiggleBone jb,
            BellyThighPhysicsController c, int gi, float amp)
        {
            float over = JellyTissue.JointPast(c.GainOf(gi));
            return Mathf.Min(
                jb.MaxAngle * Mathf.Clamp(c.GroupAxisY[gi], 0f, 3f) * Mathf.Clamp(amp, 0.4f, 2.5f * over),
                JellyTissue.SwingCap(gi) * jb.CapMul * (c.Dyn[gi].CapMul > 0f ? c.Dyn[gi].CapMul : 1f) * over);
        }

        /// <summary>Live list of controllers, for the GUI. Do not modify.</summary>
        internal static List<BellyThighPhysicsController> ActiveControllers { get { return Controllers; } }

        public static void Register(BellyThighPhysicsController c)
        {
            if (!Controllers.Contains(c)) Controllers.Add(c);
            if (!_hooked)
            {
                Camera.onPreCull += OnPreCullReapply;
                Camera.onPostRender += OnPostRenderRevert;
                _hooked = true;
            }
        }

        /// <summary>
        /// The simulation runs here, at the first camera of the frame. This is the
        /// only point that is AFTER everything that poses the skeleton: the
        /// animator, Studio FK/IK (which run via UniRx LateUpdate triggers),
        /// Timeline, NodesConstraints and folder constraints. Sampling the pose
        /// earlier - e.g. in LateUpdate - reads a pose those tools have not
        /// written yet, which is why the physics looked dead while they were
        /// driving the character.
        ///
        /// With the revert timing at 1 (right after skinning) the offset also
        /// comes off here, the earliest point - other tools never see it, but on
        /// some setups the mesh is skinned later and the wobble is invisible.
        /// </summary>
        private static void OnPreCullReapply(Camera cam)
        {
            if (Time.frameCount == _lastFrame)
            {
                ReshowForLateRender();
                return;
            }
            _lastFrame = Time.frameCount;

            Simulate("onPreCull");

            if (BellyThighPhysicsPlugin.RevertMode.Value == 1)
            {
                RevertAll();
                return;
            }
            try { ShowSwingsForRender(); }
            catch (Exception e)
            {
                ReportError(e);
                var log = BellyThighPhysicsPlugin.Log;
                if (log != null) log.LogError("[IsvratJelly] swing display failed: " + e);
            }
        }

        /// <summary>
        /// A camera drawing the frame once more after the end-of-frame revert -
        /// a recorder's capture (VideoExport draws the finished frame again at
        /// its end): the skin keeps the swing it was drawn with this frame, so
        /// the rigid parts get the swing back for this drawing as well and lose
        /// it again after it (EndReshow). Revert timing 0 only: the other
        /// timings take the offsets off as their own choice.
        /// </summary>
        private static void ReshowForLateRender()
        {
            if (_swingsReshown || _swingsOffFrame != _lastFrame || BellyThighPhysicsPlugin.RevertMode.Value != 0) return;
            try
            {
                ShowSwingsForRender();
                _swingsReshown = true;
            }
            catch (Exception e)
            {
                ReportError(e);
            }
        }

        private static void OnPostRenderRevert(Camera cam)
        {
            EndReshow();
        }

        /// <summary>Takes a re-shown swing off again (ReshowForLateRender):
        /// after the camera's drawing, or - should a drawing never finish -
        /// before the next LateUpdate lays the swing on.</summary>
        private static void EndReshow()
        {
            if (!_swingsReshown) return;
            _swingsReshown = false;
            try { RevertSwingsAfterRender(); }
            catch (Exception e) { ReportError(e); }
        }

        /// <summary>
        /// Runs in LateUpdate, after the game has rewritten its deform bones for
        /// this frame and just before Unity skins the meshes. Puts the offset from
        /// the last simulation back on top of the game's fresh pose - without this
        /// only bones nobody else touches (hair) would visibly wobble.
        /// </summary>
        internal static void ReapplyStored()
        {
            EndReshow();
            if (!BellyThighPhysicsPlugin.Enabled.Value || IsSuspended) return;

            // Walks every simulated bone, not just the ones still marked dirty:
            // the revert modes clear that list, and the re-apply must happen
            // regardless of when the offset was taken off.
            for (int ci = 0; ci < Controllers.Count; ci++)
            {
                var c = Controllers[ci];
                if (c == null || c.ChaControl == null || !c.SimEnabled) continue;
                var bones = c.Bones;
                for (int i = 0; i < bones.Count; i++)
                {
                    var jb = bones[i];
                    var bone = jb.Bone;
                    if (bone == null || jb.ForeignDriven) continue;
                    if (MeinaForge.MfLog.On && !jb.Rotational)
                    {
                        jb.DbgReapplyCur = bone.localPosition;
                        jb.DbgReapplyOurs = -1f;
                    }
                    // Belt and braces: never re-apply anything for a zone that is
                    // switched off, whatever the stored flags say.
                    if (!c.GroupOn[(int)jb.Group]) continue;

                    if (jb.Rotational)
                    {
                        // The animator rewrites joint rotations every frame, so the
                        // swing has to be laid on top of its fresh value here -
                        // otherwise it is gone before the mesh is skinned.
                        if (ProbeDeg != 0f && bone.name == ProbeBone)
                        {
                            jb.AppliedSwing = Quaternion.AngleAxis(ProbeDeg, Vector3.forward);
                            jb.HasSwing = true;
                        }
                        if (!jb.HasSwing) continue;
                        Quaternion nowRot = bone.localRotation;
                        // Ownership test, as for positions: never adopt our own
                        // swung pose as the animator's rest pose, or the swing
                        // stacks on itself every frame.
                        if (jb.HasLast)
                        {
                            float aOurs = Quaternion.Angle(nowRot, jb.LastSetRot);
                            float aBase = Quaternion.Angle(nowRot, jb.BaseLocalRot);
                            if (aOurs < 0.05f || aOurs < aBase * 0.5f) continue;
                        }
                        jb.BaseLocalRot = nowRot;
                        bone.localRotation = jb.AppliedSwing * nowRot;
                        jb.LastSetRot = bone.localRotation;
                        jb.HasLast = true;
                        AddDirty(jb);
                        continue;
                    }

                    if (!jb.HasApplied) continue;
                    if (jb.AppliedWorld.sqrMagnitude < 1e-12f) continue;

                    var parent = bone.parent;
                    Vector3 cur = bone.localPosition;
                    // Same ownership test as in RevertAll: if this is basically our
                    // own last write, do NOT adopt it as the game's rest pose -
                    // otherwise the offset gets baked in and compounds.
                    if (MeinaForge.MfLog.On) jb.DbgReapplyOurs = 0f;
                    if (jb.HasLast)
                    {
                        // Axis by axis, as in RevertAll: an axis that still
                        // holds our write keeps it, the others hold the
                        // game's fresh pose.
                        Vector3 clean;
                        int oursN = CleanPose(cur, jb.LastSetLocal, jb.BaseLocal, jb.ReapplySeen, jb.HasReapplySeen, out clean);
                        jb.ReapplySeen = cur;
                        jb.HasReapplySeen = true;
                        if (MeinaForge.MfLog.On) jb.DbgReapplyOurs = oursN;
                        if (oursN == 3) continue;
                        cur = clean;
                    }

                    jb.BaseLocal = cur;
                    Vector3 world = parent != null ? parent.TransformPoint(cur) : cur;
                    Vector3 fin = parent != null
                        ? parent.InverseTransformPoint(world + jb.AppliedWorld)
                        : world + jb.AppliedWorld;

                    // Same guard as in the simulation, measured in world units -
                    // and it has to be the SAME number. This path is what actually
                    // reaches the skinning, so a looser cap here silently overrode
                    // both the global Max offset slider and the character's scale
                    // (a half-size character got a full-size wobble).
                    Vector3 d = fin - cur;
                    Vector3 dWorld = parent != null ? parent.TransformVector(d) : d;
                    float chScale = c.ChaControl.transform.lossyScale.y;
                    if (chScale <= 0f) chScale = 1f;
                    float capW = Mathf.Min(
                        BellyThighPhysicsPlugin.MaxOffset.Value * chScale * GroupMaxScale[(int)jb.Group],
                        GroupAbsoluteMax[(int)jb.Group] * chScale);
                    float capZone, capOffset;
                    capW *= ZoneCeiling(c, (int)jb.Group, capW, chScale, out capZone, out capOffset);
                    float dm = dWorld.magnitude;
                    if (dm > capW && dm > 1e-9f) fin = cur + d * (capW / dm);

                    bone.localPosition = fin;
                    jb.LastSetLocal = fin;
                    jb.HasLast = true;
                    AddDirty(jb);
                }
            }
        }

        /// <summary>Re-register the camera hook so our handler runs after hooks
        /// added later (NodesConstraints registers its dispatcher when the first
        /// constraint is created).</summary>
        internal static void RefreshCameraHook()
        {
            if (!_hooked) return;
            Camera.onPreCull -= OnPreCullReapply;
            Camera.onPreCull += OnPreCullReapply;
        }

        public static void Unregister(BellyThighPhysicsController c)
        {
            Controllers.Remove(c);
        }

        /// <summary>Frame number of the last completed simulation, and where it
        /// ran from. Shown in the GUI - if the sim never runs, that is visible at
        /// a glance instead of being guessed at.</summary>
        internal static int LastSimFrame = -1;
        /// <summary>Frames the current step covers (1 from the camera hook, up
        /// to 3 from the LateUpdate fallback).</summary>
        internal static int StepFrames = 1;
        internal static string LastSimSource = "-";
        internal static string LastError = "";
        /// <summary>When <see cref="LastError"/> was last set. A one-off exception
        /// does not leave "ERROR:" in the GUI forever: it clears after 10 s of
        /// clean frames, so the indicator means "failing now".</summary>
        internal static float LastErrorTime = -1000f;

        internal static void ReportError(Exception e)
        {
            LastError = e.GetType().Name + ": " + e.Message;
            LastErrorTime = Time.unscaledTime;
        }

        // While suspended the bones are kept in the game's own clean pose.
        // Studio copies bone transforms into its FK/IK data when a scene or a
        // character is loaded (FKCtrl.CopyBone) - if our offset were applied at
        // that moment it would be baked into the saved FK pose for good, which is
        // exactly what "loaded with FK/IK on and everything stretched" was.
        private static float _suspendUntil;
        private static bool _needAnchorRefresh;

        /// <summary>The frame SuspendFor last made every skeleton clean (-1: none).</summary>
        private static int _suspendCleanFrame = -1;
        private static float _nextFullReseed;
        private static bool _wasEnabled = true;

        /// <summary>
        /// The bone engine's clock for its pauses and its reseed: real time,
        /// or the recorder's time while a frame-by-frame recorder holds the
        /// clock (Time.captureFramerate, VideoExport) - such a frame takes
        /// seconds to draw and save but stands for 1/fps of the scene, so a
        /// pause lasts as long in a recording as it does live. Advanced once
        /// a frame (BellyThighPhysicsPlugin.Update).
        /// </summary>
        internal static float ClockNow;

        internal static void AdvanceClock()
        {
            int fps = Time.captureFramerate;
            ClockNow += (fps > 0) ? 1f / fps : Time.unscaledDeltaTime;
        }

        /// <summary>The longest frame the bones follow in full: past it (a
        /// hitch, a load) the rest of the time is let go; a recorder's
        /// frames are followed in full (SbClock).</summary>
        internal static float LongestFrame => Time.captureFramerate > 0
            ? HS2Studio.SoftBody.SbClock.LongestCapture
            : HS2Studio.SoftBody.SbClock.LongestLive;

        internal static bool IsSuspended
        {
            get
            {
                if (ClockNow < _suspendUntil) return true;
                try { if (KKAPI.Studio.SaveLoad.StudioSaveLoadApi.LoadInProgress) return true; }
                catch { }
                return false;
            }
        }

        /// <summary>
        /// Rebuild every character's pose from the game's own data. Used when the
        /// plugin is switched off (otherwise a character mid-wobble would simply
        /// freeze in that pose) and after a character is copied (the clone is made
        /// from the live transforms, offsets and all, so it starts out distorted).
        /// </summary>
        internal static void HardRepairAll()
        {
            for (int i = 0; i < Controllers.Count; i++)
            {
                var c = Controllers[i];
                // Only characters this plugin drives, or was driving and has
                // not yet cleaned up after (switched off while hidden). A
                // character it is off for is not touched - no bone write, no
                // shape rebuild.
                if (c != null && c.ChaControl != null && (c.SimEnabled || c.WasSimEnabled)) c.RequestHardRepair();
            }
        }

        /// <summary>Keep hands off the skeleton for a while (scene / character load).</summary>
        internal static void SuspendFor(float seconds)
        {
            // seconds == 0 means "resume now".
            _suspendUntil = seconds <= 0f
                ? 0f
                : Mathf.Max(_suspendUntil, ClockNow + seconds);
            // Studio's FK/IK copy asks once per bone, dozens of times in one
            // frame: the skeleton was made clean at the first ask, and nothing
            // of ours goes back on while suspended (every write checks
            // IsSuspended) - the later asks only extend the pause.
            if (seconds > 0f && _suspendCleanFrame == Time.frameCount) return;
            _suspendCleanFrame = seconds > 0f ? Time.frameCount : -1;
            RevertAll();
            for (int i = 0; i < Controllers.Count; i++)
                if (Controllers[i] != null) RestoreController(Controllers[i]);
        }

        /// <summary>Main-thread time of the bone engine per frame (smoothed).</summary>
        internal static float SimMs;
        /// <summary>Self-test: all bone-engine time so far, ms (per-frame cost =
        /// the difference over a window / its frames).</summary>
        internal static double SimMsTotal;
        private static readonly System.Diagnostics.Stopwatch _simWatch = new System.Diagnostics.Stopwatch();

        private static float _poseSamplesAt;

        /// <summary>Debug mode, every 5 s, only when it happened: how often a
        /// moving bone's pose was not updated in a frame - a pose updated every
        /// few frames (some animation or pose plugin), which the bones take at
        /// its own rate (JellyTissue.SampleHold) - and how often the jerk cap
        /// (25 m/s2) cut a bone's speed-up, by how much on average.</summary>
        private static void LogPoseSamples()
        {
            float now = Time.unscaledTime;
            if (now - _poseSamplesAt < 5f) return;
            float span = now - _poseSamplesAt;
            _poseSamplesAt = now;
            int held = JellyTissue.SampleHeldFrames, moved = JellyTissue.SampleMovedFrames, cut = JellyTissue.CapFrames;
            float ask = JellyTissue.CapAskSum;
            JellyTissue.SampleHeldFrames = 0;
            JellyTissue.SampleMovedFrames = 0;
            JellyTissue.CapFrames = 0;
            JellyTissue.CapAskSum = 0f;
            if ((held <= 0 && cut <= 0) || span > 60f) return;
            float share = held / (float)Mathf.Max(1, held + moved);
            float cutShare = cut / (float)Mathf.Max(1, held + moved);
            BellyThighPhysicsPlugin.Diag("pose samples: " + (share * 100f).ToString("F0") + "% of moving bone frames had no new pose (the pose moves about every "
                + (1f / Mathf.Max(0.01f, 1f - share)).ToString("F1") + " frames, " + (1f / Mathf.Max(1e-4f, Time.unscaledDeltaTime)).ToString("F0")
                + " fps; taken at its own rate); the jerk cap cut " + (cutShare * 100f).ToString("F0") + "% of them, asked "
                + (cut > 0 ? ask / cut : 0f).ToString("F1") + "x the cap on average");
        }

        internal static void Simulate(string source)
        {
            LastSimSource = source;
            // The frames this step covers: one from the camera hook, the ones
            // it missed from the LateUpdate fallback (every third frame), so the
            // motion's speed does not depend on which of the two runs it.
            int gap = LastSimFrame >= 0 ? Time.frameCount - LastSimFrame : 1;
            StepFrames = gap < 1 ? 1 : (gap > 3 ? 3 : gap);
            LastSimFrame = Time.frameCount;
            long alloc = HS2Studio.SoftBody.SbAllocProbe.Begin();
            try
            {
                _simWatch.Reset();
                _simWatch.Start();
                SimulateInner();
                _simWatch.Stop();
                HS2Studio.SoftBody.SbAllocProbe.EndBones(alloc);
                if (MeinaForge.MfLog.On) DebugSummary();
                if (MeinaForge.MfLog.On) LogPoseSamples();
                SimMs += ((float)_simWatch.Elapsed.TotalMilliseconds - SimMs) * 0.05f;
                SimMsTotal += _simWatch.Elapsed.TotalMilliseconds;
                if (LastError.Length > 0 && Time.unscaledTime - LastErrorTime > 10f)
                    LastError = "";
            }
            catch (Exception e)
            {
                // Never let an exception kill the camera hook - that would stop
                // the physics for the rest of the session with no visible reason.
                ReportError(e);
                var log = BellyThighPhysicsPlugin.Log;
                if (log != null) log.LogError("[IsvratJelly] sim failed: " + e);
            }
        }

        private static float _nextDebugSummary;

        /// <summary>
        /// Debug mode (log): every 30 seconds, per character, how far each running
        /// bone zone moved (peak: flesh in mm, joints in degrees; "x0.25" = the
        /// swing was drawn at a quarter to fit under the ceiling) and, for knees,
        /// elbows, ankles and finger roots, the swing each joint shows, how straight
        /// it is and how much its swing changed per second - a twitching joint
        /// shows a large change at a small swing.
        /// </summary>
        private static void DebugSummary()
        {
            const float span = 30f;
            float now = Time.unscaledTime;
            if (now < _nextDebugSummary) return;
            _nextDebugSummary = now + span;
            var log = BellyThighPhysicsPlugin.Log;
            if (log == null) return;
            var sb = new System.Text.StringBuilder(1024);
            for (int ci = 0; ci < Controllers.Count; ci++)
            {
                var c = Controllers[ci];
                if (c == null || c.ChaControl == null || !c.SimEnabled) continue;
                sb.Length = 0;
                sb.Append("[IsvratJelly][debug] ").Append(c.ChaControl.name).Append(" zones (peak, 30 s):");
                for (int g = 0; g < Jiggle.GroupCount; g++)
                {
                    if (!c.GroupOn[g] || c.GroupYield[g]) continue;
                    sb.Append(' ').Append(((JiggleGroup)g).ToString()).Append('=');
                    BellyThighPhysicsController.AppendPeak(sb, c.DebugPeak[g], c.DebugPeakDeg[g]);
                    // The smallest reach gain of the zone's bones: how far a
                    // swing was scaled down to fit under the ceiling.
                    if (c.DebugReachCut[g] > 0.005f)
                        sb.Append(" x").Append((1f - c.DebugReachCut[g]).ToString("0.00"));
                    c.DebugPeak[g] = 0f;
                    c.DebugPeakDeg[g] = 0f;
                    c.DebugReachCut[g] = 0f;
                    // Frames in which a bone of the zone met a pose that was not
                    // a number (skipped: JellyTissue.Step keeps the state finite).
                    int bad = 0;
                    var zb = c.Bones;
                    for (int i = 0; i < zb.Count; i++)
                        if ((int)zb[i].Group == g) { bad += zb[i].BadPoseFrames; zb[i].BadPoseFrames = 0; }
                    if (bad > 0) sb.Append(" nan=").Append(bad);
                }
                log.LogInfo(sb.ToString());
                sb.Length = 0;
                bool any = false;
                sb.Append("[IsvratJelly][debug] ").Append(c.ChaControl.name).Append(" hinges:");
                var bones = c.Bones;
                for (int i = 0; i < bones.Count; i++)
                {
                    var jb = bones[i];
                    if (!jb.Rotational || jb.Hinge == 0 || jb.Bone == null) continue;
                    if (jb.Hinge == 3 && !jb.Bone.name.Contains("01_")) continue;
                    any = true;
                    sb.Append(' ').Append(jb.Bone.name)
                      .Append(" swing=").Append(jb.DbgAngle.ToString("0.00"))
                      .Append(" straight=").Append(jb.DbgStraight.ToString("0.00"))
                      .Append(" change/s=").Append((jb.DbgJitter / span).ToString("0.00"));
                    jb.DbgJitter = 0f;
                }
                if (any) log.LogInfo(sb.ToString());
            }
        }

        private static void SimulateInner()
        {
            // Safety: if no camera ran onPreCull since the last apply (paused
            // scene, screenshot pass), take the offset off before reading bases.
            _captureRender = true;
            try { RevertAll(); }
            finally { _captureRender = false; }

            // The switch is synced first (also for a hidden character and during
            // a load pause): the game's DynamicBone is paused only on a character
            // the plugin is switched on for.
            for (int i = 0; i < Controllers.Count; i++)
            {
                var gc = Controllers[i];
                if (gc == null) continue;
                gc.SyncMaster();
                gc.UpdateGamePhysics();
            }

            // Scene / character is loading: leave the skeleton completely alone so
            // Studio cannot copy our offset into its FK/IK data.
            if (IsSuspended)
            {
                for (int i = Controllers.Count - 1; i >= 0; i--)
                    if (Controllers[i] != null) RestoreController(Controllers[i]);
                _needAnchorRefresh = true;
                return;
            }

            // First frame after a load: the pose has settled, so re-anchor on it.
            // Anchors captured mid-load point at a transient pose and would fight
            // the real one forever.
            if (_needAnchorRefresh)
            {
                _needAnchorRefresh = false;
                for (int i = 0; i < Controllers.Count; i++)
                    if (Controllers[i] != null) Reanchor(Controllers[i]);
            }

            // Belt and braces: every few seconds a bone that rests at home is
            // put exactly on it, from the game's current pose, so no drift of
            // a resting state outlives this. A bone in motion is never touched.
            if (ClockNow >= _nextFullReseed)
            {
                _nextFullReseed = ClockNow + 8f;
                for (int i = 0; i < Controllers.Count; i++)
                {
                    var ctl = Controllers[i];
                    if (ctl == null || !ctl.SimEnabled) continue;
                    var list = ctl.Bones;
                    for (int b = 0; b < list.Count; b++)
                    {
                        var jbr = list[b];
                        if (jbr.Bone == null) continue;
                        Vector3 home = jbr.Rotational
                            ? jbr.Bone.TransformPoint(jbr.TipLocal)
                            : jbr.Bone.position;
                        // Only a bone already at home and still: within 1 mm and
                        // slower than 5 mm/s against its target, so the reset is
                        // invisible. A bone swinging through home keeps its swing.
                        Vector3 rel = jbr.HasPrevTarget ? (jbr.Velocity - jbr.TargetVel) : jbr.Velocity;
                        if ((jbr.Particle - home).sqrMagnitude < 1e-6f && rel.sqrMagnitude < 2.5e-5f)
                        {
                            // Keep moving with the target: a zero absolute speed
                            // on a moving character would be a kick every 8 s.
                            jbr.Particle = home;
                            jbr.Velocity = jbr.HasPrevTarget ? jbr.TargetVel : Vector3.zero;
                        }
                    }
                }
            }

            if (!BellyThighPhysicsPlugin.Enabled.Value)
            {
                for (int i = Controllers.Count - 1; i >= 0; i--)
                    if (Controllers[i] != null) RestoreController(Controllers[i]);

                // Turned off mid-wobble: restoring only puts back what we recorded,
                // which can be a displaced pose. Rebuild it from the game's data
                // once, so switching the plugin off always leaves a clean character.
                if (_wasEnabled)
                {
                    _wasEnabled = false;
                    HardRepairAll();
                }
                return;
            }

            _wasEnabled = true;
            WrittenThisFrame.Clear();

            float dt = Time.deltaTime * StepFrames;
            float longest = LongestFrame;
            if (dt > longest) dt = longest;

            float gravity = BellyThighPhysicsPlugin.Gravity.Value;
            float maxOffset = BellyThighPhysicsPlugin.MaxOffset.Value;
            float axX = BellyThighPhysicsPlugin.AxisLimitX.Value;
            float axY = BellyThighPhysicsPlugin.AxisLimitY.Value;
            float axZ = BellyThighPhysicsPlugin.AxisLimitZ.Value;
            bool useColliders = BellyThighPhysicsPlugin.UseColliders.Value;
            float collideRadius = BellyThighPhysicsPlugin.CollisionRadius.Value;
            float colliderSize = BellyThighPhysicsPlugin.ColliderSize.Value;

            for (int i = Controllers.Count - 1; i >= 0; i--)
            {
                var c = Controllers[i];
                if (c == null) { Controllers.RemoveAt(i); continue; }
                if (c.ChaControl == null || !c.ChaControl.visibleAll) continue;
                c.SyncMaster();
                if (!c.SimEnabled)
                {
                    // Just switched off: our offsets come off, and as a plain
                    // restore leaves whatever pose was on the bones (the flesh
                    // may have been displaced), the game rebuilds it once. After
                    // that nothing of ours is on the character: it is left alone.
                    if (c.WasSimEnabled)
                    {
                        RestoreController(c);
                        c.WasSimEnabled = false;
                        c.RequestHardRepair();
                    }
                    continue;
                }
                if (!c.WasSimEnabled)
                {
                    // Just switched on: the flesh starts from the pose it has now.
                    RestoreController(c);
                    c.WasSimEnabled = true;
                }
                c.EverEnabled = true;
                // Its outfit is changing: the game's pose until it has settled,
                // then anchored on that pose.
                if (ClockNow < c.SuspendUntil)
                {
                    RestoreController(c);
                    c.ReanchorPending = true;
                    continue;
                }
                if (c.ReanchorPending)
                {
                    c.ReanchorPending = false;
                    Reanchor(c);
                }
                c.RefreshSoftBodyYield();

                // Twice a second, make sure the bone list still points at the
                // character's live skeleton. After a scene load Studio can rebuild
                // the body, leaving us holding destroyed transforms - physics then
                // does nothing until the character is reloaded by hand, which is
                // exactly the "scene loads dead, swapping the character fixes it"
                // symptom.
                if (Time.unscaledTime - c.LastValidateAt > 0.5f)
                {
                    c.LastValidateAt = Time.unscaledTime;
                    if (c.NeedsRescan())
                    {
                        BellyThighPhysicsPlugin.Diag(c.CharaName + ": stale bones - rescanning");
                        c.SetupBones();
                        continue;
                    }
                }

                var charRoot = c.ChaControl.transform;
                float charScale = charRoot.lossyScale.y;
                // The character's rotation for this frame: nothing turns the
                // character while its bones are stepped.
                Quaternion rootRot = charRoot.rotation;
                Quaternion rootInv = Quaternion.Inverse(rootRot);
                if (charScale <= 0f) charScale = 1f;
                float clamp = maxOffset * charScale;
                float particleRadius = collideRadius * charScale;
                var colliders = c.Colliders;
                c.PrepareTissue(charRoot, dt);
                c.ContactHits = 0;
                bool boneContact = BellyThighPhysicsPlugin.BoneContact != null && BellyThighPhysicsPlugin.BoneContact.Value;

                Vector3 eyeLo = Vector3.zero;
                Vector3 eyeVel = Vector3.zero;
                int eyeCount = 0;
                for (int m = 0; m < Jiggle.GroupCount; m++) c.GroupMotion[m] = 0f;

                // Panties fully worn (slot 3, not shifted): pussy physics keeps
                // running through cf_j_kokan - panty meshes are skinned to that
                // vanilla bone, so flesh and underwear move TOGETHER. Only the
                // uncensor-specific cf_J_Vagina_* bones are paused, because
                // panties are not skinned to them and would be poked through.
                bool pantyOn = false;
                bool crotchCovered = false;
                try
                {
                    var cc = c.ChaControl;
                    pantyOn = Worn(cc, 3) || Worn(cc, 5);
                    // A bottom (shorts, skirt, trousers) is not always
                    // skinned to cf_j_kokan - the flesh would poke through shorts.
                    // Under one the whole Pussy zone rests (nothing to see).
                    crotchCovered = Worn(cc, 1);
                }
                catch { }

                var bones = c.Bones;
                for (int b = 0; b < bones.Count; b++)
                {
                    var jb = bones[b];
                    var bone = jb.Bone;
                    if (bone == null) continue;
                    if (!WrittenThisFrame.Add(bone)) continue; // already driven this frame
                    // Bone owned by another tool (Timeline / constraints / FK):
                    // hands off, it is not ours to move.
                    if (jb.ForeignDriven) continue;

                    int gi = (int)jb.Group;

                    if (!c.GroupOn[gi]) { RestoreBone(jb); continue; }
                    // MeinaForge's SoftBody owns this flesh right now.
                    if (c.GroupYield[gi]) { RestoreBone(jb); continue; }
                    if (jb.IsUncensorPussy && pantyOn) { RestoreBone(jb); continue; }
                    if (crotchCovered && jb.Group == JiggleGroup.Pussy) { RestoreBone(jb); continue; }
                    // Strength 0 = not computed at all (the bone
                    // goes back to the game's pose), not computed and zeroed.
                    if (c.GainOf(gi) <= 0.0001f) { RestoreBone(jb); continue; }

                    // SoftBody's parameter model (JellyTissue). The
                    // output gain is Motion amount x the bone's own weight x the
                    // root-to-tip motion curve; the spring itself is set up from
                    // the zone's settings inside JellyTissue.Step.
                    // Rigid limb segments ignore the per-bone weight: every
                    // deform bone of the segment gets the same offset.
                    float strength = c.GainOf(gi) * JellyTissue.StandardStrength(gi);
                    float boneShare = (c.Dyn[gi].Rigid ? 1f : jb.Weight) * JellyTissue.BoneGain(ref c.Dyn[gi], jb.ChainT);
                    float amp = boneShare * strength;
                    jb.LastAmp = amp;
                    int bucket = gi * 3 + jb.Bucket;

                    if (jb.Rotational)
                    {
                        SimulateSwing(jb, c, gi, dt, amp, charScale, charRoot, rootRot, rootInv);
                        continue;
                    }

                    if (jb.CarrySolo)
                    {
                        ApplyCarriedOnly(jb, c, gi, charScale, clamp);
                        continue;
                    }

                    var parent = bone.parent;

                    // The offset was taken off before this runs, so what is in the
                    // transform now is the game's own clean pose.
                    if (MeinaForge.MfLog.On) jb.DbgSimCur = bone.localPosition;
                    jb.BaseLocal = bone.localPosition;

                    // The pose in the transform is the game's own: CleanPose took
                    // our last write off it axis by axis. Nothing here second-guesses
                    // it against the scan - a guard pinning the bone to the scan pose
                    // whenever an animation moves a deform bone more than the zone's
                    // reach would fight every running clip: a repair and a rescan
                    // twice a second, each one a reset of every spring.


                    Vector3 target = parent != null ? parent.TransformPoint(jb.BaseLocal) : jb.BaseLocal;

                    // Character teleported / posed far away: snap, don't swing.
                    if ((jb.Particle - target).sqrMagnitude > 0.25f * charScale * charScale)
                    {
                        jb.Particle = target;
                        jb.Velocity = Vector3.zero; jb.HasPrevTarget = false;
                    }

                    // The zone's ceilings at its strength (ZoneCeiling): the
                    // spring's own, the offset's before its draw gain, and
                    // the hard limit that holds the drawn offset - the
                    // bone's at 100 %, carried on by a strength that asks
                    // for more.
                    float zoneLimit, groupClamp;
                    float hardLimit = Mathf.Min(clamp * GroupMaxScale[gi], GroupAbsoluteMax[gi] * charScale);
                    hardLimit *= ZoneCeiling(c, gi, hardLimit, charScale, out zoneLimit, out groupClamp);
                    // The axis gains: global limit x the zone's own, capped (10 x
                    // 10 would ask for a hundredfold offset). They scale the
                    // drawn offset; the state stays in the zone's own units,
                    // which every zone is tuned in.
                    Vector3 axisGain = new Vector3(
                        Mathf.Min(axX * c.GroupAxisX[gi], MaxAxisGain),
                        Mathf.Min(axY * c.GroupAxisY[gi], MaxAxisGain),
                        Mathf.Min(axZ * c.GroupAxisZ[gi], MaxAxisGain));
                    if (dt > 0f)
                    {
                        // Implicit (trapezoid) oscillator - stable at any frame
                        // time, no substep cap needed. With neutral settings it is
                        // the EverythingJelly explicit spring exactly (see JellyTissue).
                        JellyTissue.Step(jb, ref c.Dyn[gi], target, rootRot, rootInv, dt, charScale,
                            gravity + c.GroupGrav[gi], zoneLimit, axisGain,
                            c.MeanX[bucket], c.MeanU[bucket], c.HaveMean[bucket], Vector3.zero,
                            LimbAxis(jb));
                    }

                    // Push the particle out of every character's body colliders,
                    // so hands, legs and other CHARACTERS dent the flesh. A
                    // collider on the same limb as the bone is skipped (it would
                    // eject its own flesh permanently); everything else - including
                    // all other characters - collides.
                    if (!(boneContact && jb.HasSamples && JellyTissue.IsContactZone(gi)))
                        jb.ContactHold = Vector3.zero;
                    if (boneContact && jb.HasSamples && JellyTissue.IsContactZone(gi) && dt > 0f)
                    {
                        SkinContact(jb, c, bone, target, dt, charScale, zoneLimit);
                    }
                    else if (useColliders && c.GroupCollide[gi] && jb.Group != JiggleGroup.Eyes
                        && jb.Group != JiggleGroup.Pupil && jb.Group != JiggleGroup.Hair)
                    {
                        for (int ci = 0; ci < Controllers.Count; ci++)
                        {
                            var other = Controllers[ci];
                            if (other == null || other.Colliders == null) continue;
                            bool self = ReferenceEquals(other, c);
                            var ocols = other.Colliders;
                            for (int k = 0; k < ocols.Length; k++)
                            {
                                var oc = ocols[k];
                                if (oc.Bone == null || !oc.Bone.gameObject.activeInHierarchy) continue;
                                // Own body volumes never squeeze own flesh.
                                if (self && (!oc.IsLimbTip || IsSameLimb(bone, oc.Bone))) continue;

                                Vector3 center = oc.Bone.position;
                                if (oc.VelFrame != Time.frameCount)
                                {
                                    Vector3 v = oc.HasPrev && dt > 0f ? (center - oc.Prev) / dt : Vector3.zero;
                                    // A pose snap or a dragged character is not a push.
                                    if (v.sqrMagnitude > 9f * charScale * charScale) v = Vector3.zero;
                                    oc.Vel = v;
                                    oc.Prev = center;
                                    oc.HasPrev = true;
                                    oc.VelFrame = Time.frameCount;
                                    ocols[k] = oc;
                                }
                                float r = oc.Radius * colliderSize * charScale + particleRadius;
                                Vector3 d = jb.Particle - center;
                                float dsq = d.sqrMagnitude;
                                if (dsq < r * r && dsq > 1e-12f)
                                {
                                    // Soft contact. Put on the collider's surface in one
                                    // frame - centimetres at once - the flesh would read
                                    // against the zone ceiling as a teleport between
                                    // "pushed" and "free". So it is
                                    // pushed out over a few frames and takes the
                                    // pressing body's speed along the push (an
                                    // impulse), so it gives way, then springs back
                                    // and wobbles. At most half the zone's room every
                                    // 60th of a second, at any frame rate.
                                    float dist = Mathf.Sqrt(dsq);
                                    Vector3 nrm = d / dist;
                                    float pen = r - dist;
                                    float push = Mathf.Min(pen * (1f - Mathf.Exp(-25f * dt)), zoneLimit * 0.5f * dt * 60f);
                                    jb.Particle += nrm * push;
                                    float vn = Vector3.Dot(jb.Velocity - oc.Vel, nrm);
                                    if (vn < 0f) jb.Velocity -= nrm * vn;
                                }
                            }
                        }
                    }

                    if (dt > 0f)
                    {
                        // The zone's mean is taken from the flesh as the contact
                        // left it. Taken before, it held flesh the spring had just
                        // pulled in - by more on a longer frame - and every bone
                        // drawn towards that mean jumped after each long frame.
                        JellyTissue.Refresh(jb, rootInv);
                        c.AccumulateTissue(jb, gi, bucket);
                    }

                    Vector3 offset = jb.Particle - target;
                    // Internal mobility / tip rounding: drawn offset only.
                    offset = JellyTissue.Shape(ref c.Dyn[gi], jb, offset, rootRot,
                        c.MeanX[bucket], c.HaveMean[bucket]);
                    float mag = offset.magnitude;
                    // NOTHING here may move the particle. Correcting its position
                    // inside the loop makes it jitter: the spring pushes out, the
                    // correction pulls back, and the pair oscillates at frame rate -
                    // visible even with the character standing still. The state
                    // evolves freely;
                    // limits belong to the VISUAL offset only.

                    // Per-axis gains (see axisGain above), in character space;
                    // the torso's sideways share is a shape on top.
                    Vector3 lo = charRoot.InverseTransformDirection(offset);
                    lo.x *= axisGain.x * JellyTissue.LateralScale(gi);
                    lo.y *= axisGain.y;
                    lo.z *= axisGain.z;
                    // The direction sliders below 50: a share of the motion
                    // along that axis, down to none at 0 (JellyTissue.DirectionShare).
                    var dirs = c.Tissue[gi];
                    if (dirs != null)
                    {
                        lo.x *= JellyTissue.DirectionShare(dirs.HorizontalCompliance);
                        lo.y *= JellyTissue.DirectionShare(dirs.VerticalCompliance);
                        lo.z *= JellyTissue.DirectionShare(dirs.ForwardCompliance);
                    }

                    // Cheeks mostly puff OUTWARD: motion "into the face" is scaled
                    // by the per-character "Inward mult" slider (default 0.2 =
                    // 5x weaker). This covers sideways (toward the face center)
                    // AND upward motion - cheeks riding up ruins the face.
                    if (jb.Group == JiggleGroup.Cheek)
                    {
                        float inward = Mathf.Clamp01(c.GroupExtra[gi]);
                        float side = Mathf.Sign(charRoot.InverseTransformPoint(target).x);
                        if (side != 0f && lo.x * side < 0f)
                            lo.x *= inward;
                        if (lo.y > 0f)
                            lo.y *= inward;
                    }

                    // Crotch flesh should not swing far backward into the anus
                    // region - backward motion is limited to 40%.
                    if (jb.Group == JiggleGroup.Pussy && lo.z < 0f)
                        lo.z *= 0.4f;

                    // The belly rises more readily than it drops. Upwards the flesh
                    // has the soft space under the ribs to move into; downwards it
                    // is held by the pelvis and the skin is already under tension.
                    // Symmetric motion reads as a bouncing ball rather than as a
                    // soft belly.
                    if (jb.Group == JiggleGroup.Belly)
                        lo.y *= lo.y > 0f ? 1.30f : 0.60f;

                    // Reach: a strong motion asks for several times the
                    // ceiling. The bone's whole swing is scaled down to fit,
                    // as one vector, so it keeps its shape and its direction -
                    // cut at the ceiling it would park there and flip across
                    // (JellyTissue.Reach).
                    // Measured before the strength, which 'amp' adds below.
                    float least;
                    lo = JellyTissue.Reach(ref jb.ReachMs, ref jb.ReachMean, ref jb.ReachHeld, lo, boneShare,
                        JellyTissue.ReachShare * groupClamp / strength, dt, out least);
                    if (1f - least > c.DebugReachCut[gi]) c.DebugReachCut[gi] = 1f - least;
                    if (1f - least > c.TimelineReachCut[gi]) c.TimelineReachCut[gi] = 1f - least;

                    offset = charRoot.TransformDirection(lo);

                    // The eyes' wobble also moves the pupils' texture offset:
                    // collected here, applied after the loop.
                    // At the sliders' own strength: the eyes' standard
                    // (JellyTissue.StandardStrength) is for their bones.
                    if (jb.Group == JiggleGroup.Eyes)
                    {
                        eyeLo += lo * (boneShare * c.GainOf(gi));
                        eyeVel += charRoot.InverseTransformDirection(jb.TargetVel);
                        eyeCount++;
                    }

                    // Rest deadzone: once the wobble has died down below half a
                    // millimeter, stop touching the bone entirely so a character
                    // at rest keeps the bit-exact game pose (nothing broken,
                    // nothing sagging). Face zones operate at sub-millimeter
                    // scale, so their deadzone is much smaller.
                    bool faceZone = jb.Group == JiggleGroup.Eyes || jb.Group == JiggleGroup.Cheek
                        || jb.Group == JiggleGroup.Chin || jb.Group == JiggleGroup.Brows
                        || jb.Group == JiggleGroup.Lips || jb.Group == JiggleGroup.Nose
                        || jb.Group == JiggleGroup.Ears || jb.Group == JiggleGroup.Mouth;
                    // Kept small on purpose: a slowly moving character (e.g. driven
                    // by a folder constraint) produces sub-millimetre lag, and a
                    // coarse deadzone would swallow the whole effect.
                    float dead = faceZone ? 2.5e-9f : 1e-8f;
                    if (offset.sqrMagnitude * amp * amp < dead * charScale * charScale
                        && jb.Velocity.sqrMagnitude < 1e-8f * charScale * charScale)
                    {
                        // At rest the bone goes back to the game's pose, but the
                        // solver keeps tracking the target. Dropping that history
                        // here would make a resting bone start from zero every
                        // frame - it would never see any motion again, and the
                        // bone zones would stand completely still.
                        RestoreBoneAtRest(jb);
                        continue;
                    }

                    // Final safety clamp AFTER weight and axis gains (weight up to
                    // 3 and axis gains up to 2 could otherwise multiply past the
                    // group hard limit and spike the mesh).
                    Vector3 applied = offset * amp;

                    // Ride along with another bone's offset. Added in WORLD space,
                    // before the clamps below, so a follower can never be pushed
                    // past its own zone ceiling.
                    applied += CarriedOffset(jb, c);
                    float appliedMag = applied.magnitude;
                    // = the ceiling: a guard above it would cut the top of the swing
                    // flat, which reads as a dead stop. Soft: the first beat of a
                    // stronger motion, before the bone's reach has caught up, is
                    // rounded off towards it.
                    float appliedLimit = groupClamp;
                    if (appliedMag > 1e-9f)
                        applied *= JellyTissue.SoftCeiling(appliedMag, appliedLimit) / appliedMag;

                    // Exact share of the finished offset that is drawn. Before
                    // the slew limit, so the limit, the re-apply in LateUpdate and
                    // the followers all work on the drawn value. Halving the amount
                    // and the ceiling instead would compound to -55..-75 %.
                    applied *= JellyTissue.OffsetDrawGain(gi);
                    float upGain = JellyTissue.VerticalDrawGain(gi);
                    if (upGain != 1f)
                    {
                        // Up/down share only (character up axis).
                        Vector3 up = charRoot.up;
                        applied += up * (Vector3.Dot(applied, up) * (upGain - 1f));
                    }
                    // Forward/back and sideways in the character's axes; the
                    // thigh in its own: forward is where the face looks in the
                    // T-pose (the body mesh's bind space), whatever the leg's pose -
                    // the front of a sitting thigh faces up.
                    Vector3 fw = charRoot.forward, rt = charRoot.right;
                    if (jb.Group == JiggleGroup.Thigh && jb.HasSamples)
                    {
                        Matrix4x4 bindToWorld = bone.localToWorldMatrix * jb.SampleBindpose;
                        Vector3 legFw = bindToWorld.MultiplyVector(Vector3.forward);
                        Vector3 legRt = bindToWorld.MultiplyVector(Vector3.right);
                        if (legFw.sqrMagnitude > 1e-12f && legRt.sqrMagnitude > 1e-12f)
                        {
                            fw = legFw.normalized;
                            rt = legRt.normalized;
                        }
                    }
                    float fwdGain = JellyTissue.ForwardDrawGain(gi);
                    if (fwdGain != 1f)
                        applied += fw * (Vector3.Dot(applied, fw) * (fwdGain - 1f));
                    float sideGain = JellyTissue.SideDrawGain(gi);
                    if (sideGain != 1f)
                        applied += rt * (Vector3.Dot(applied, rt) * (sideGain - 1f));

                    // The drawn offset may be larger than the ceiling (a zone
                    // drawn above 1x): the slew and the final guard below grow
                    // with it, or they would cut its top flat - by the zone's
                    // DrawnCeiling (the thigh 30 %), never past the bone's hard
                    // limit (Max offset x the zone's share, and its absolute
                    // ceiling), which the re-apply (ReapplyStored) holds. Not by
                    // the whole draw gain: x1.56 x1.2 would carry the upper
                    // thigh twice its ceiling and break it at the knee. The top
                    // of such a zone is rounded off softly from 70 % of the
                    // drawn limit on - never cut there.
                    float drawGainMax = JellyTissue.OffsetDrawGain(gi)
                        * Mathf.Max(1f, Mathf.Max(upGain, Mathf.Max(fwdGain, sideGain)));
                    float drawnLimit = Mathf.Min(hardLimit, groupClamp * JellyTissue.DrawnCeiling(gi));
                    if (drawGainMax > 1f)
                    {
                        float drawnMag = applied.magnitude;
                        float knee = drawnLimit * 0.7f;
                        if (drawnMag > knee && drawnMag > 1e-9f)
                        {
                            float room = drawnLimit - knee;
                            float rounded = knee + room * (float)Math.Tanh((drawnMag - knee) / room);
                            applied *= rounded / drawnMag;
                        }
                    }

                    // Output slew: the drawn offset never jumps. A collider push,
                    // a frame hitch or a pose snap would show as a one-frame
                    // teleport of the flesh; capped at a
                    // speed real jiggle never reaches (a full-size swing at
                    // ~7 Hz), it is spread over a few frames and reads as motion.
                    if (jb.HasApplied && dt > 0f)
                    {
                        float maxStep = drawnLimit * 28f * dt;
                        Vector3 step = applied - jb.AppliedWorld;
                        float stepMag = step.magnitude;
                        if (stepMag > maxStep && stepMag > 1e-9f)
                            applied = jb.AppliedWorld + step * (maxStep / stepMag);
                    }

                    Vector3 finalLocal = parent != null
                        ? parent.InverseTransformPoint(target + applied)
                        : target + applied;

                    // FINAL GUARD. The offset is computed in world space and written
                    // in local space; a scaled-down parent (normal for face bones)
                    // turns millimetres into centimetres. Measure the local delta
                    // back in WORLD units and clamp it there - the bone's own local
                    // position says nothing about size, deform bones usually sit
                    // right on top of their parent.
                    Vector3 localDelta = finalLocal - jb.BaseLocal;
                    Vector3 worldDelta = parent != null
                        ? parent.TransformVector(localDelta) : localDelta;
                    float worldMag = worldDelta.magnitude;
                    if (worldMag > drawnLimit && worldMag > 1e-9f)
                        finalLocal = jb.BaseLocal + localDelta * (drawnLimit / worldMag);

                    bone.localPosition = finalLocal;

                    jb.LastSetLocal = finalLocal;
                    jb.HasLast = true;
                    jb.AppliedWorld = applied;
                    jb.HasApplied = true;
                    AddDirty(jb);

                    float motion = applied.magnitude;
                    if (motion > c.GroupMotion[gi]) c.GroupMotion[gi] = motion;
                    if (motion > c.GroupPeak[gi]) c.GroupPeak[gi] = motion;
                    if (motion > c.DebugPeak[gi]) c.DebugPeak[gi] = motion;
                    if (motion > c.TimelinePeak[gi]) c.TimelinePeak[gi] = motion;

                }

                if (c.ContactHits > 0)
                {
                    c.ContactLastCount = c.ContactHits;
                    c.ContactLastAt = Time.unscaledTime;
                }

                if (eyeCount > 0 && c.GroupOn[(int)JiggleGroup.Eyes])
                    ApplyEyeUv(c, eyeLo / eyeCount, eyeVel / eyeCount, charScale);
                else
                    RestoreEyeUv(c);
            }
        }

        /// <summary>Apply pupil lag as an additional eye texture UV offset plus a
        /// small grow/shrink pulse of the pupil while it trembles.</summary>
        private static void ApplyEyeUv(BellyThighPhysicsController c, Vector3 lo, Vector3 vel, float charScale)
        {
            var mats = c.EyeMats;
            if (mats == null || c.EyeHas == null || c.EyeHas.Length < mats.Length) return;

            Vector2 uv = new Vector2(lo.x, lo.y) * (EyeUvScale / charScale);
            float m = uv.magnitude;
            if (m > EyeUvMax) uv *= EyeUvMax / m;
            // The eyes' lag (the drive): how far the pupil stands off its
            // middle, before the drawn share below - driven from the dimmed
            // offset, the squeeze would shrink with every "eyes weaker" step.
            Vector2 drive = uv;
            // The eyes' drawn share (EyeDrawScale) - the pupil's MOVEMENT (the
            // drawn offset and its ceiling).
            uv *= EyeDrawScale;

            // What presses the pupil ("Squeeze by" on the Pupil tab). By lag,
            // the standard: the pupil stands off its middle and is pressed along
            // that way, round again as it passes the middle - as a Live2D rig
            // squishes the pupil toward the gaze, so it pulses with every bounce
            // of the eyes. By speed: pressed along the way the eyes go, round
            // again as they slow down before a turn.
            int pu = (int)JiggleGroup.Pupil;
            bool bySpeed = Mathf.RoundToInt(c.GroupAxisY[pu]) == 1;

            // The pupil's size: the sliders on the Pupil tab, x the zone's
            // Strength slider in the window - and, by speed, x Home Strength
            // too (GainOf); by lag Home Strength comes in through the eyes'
            // own lag already.
            bool pupilOn = c.GroupOn[pu];
            float pupilGain = (c.ZoneGain != null && pu < c.ZoneGain.Length) ? (bySpeed ? c.GainOf(pu) : c.ZoneGain[pu]) : 1f;
            float squeezeStrength = pupilOn ? c.GroupAmp[pu] * pupilGain : 0f;   // Squeeze (0..3)
            float bulgeStrength = pupilOn ? c.GroupAxisX[pu] * pupilGain : 0f;   // Bulge (0..2)
            float gauge, wx, wy;
            if (bySpeed)
            {
                // The eyes' target speed in the character's frame, in the eye
                // plane (x sideways, y up; depth presses nothing), 0..1 toward
                // EyeSpeedFull.
                Vector2 v2 = new Vector2(vel.x, vel.y) / Mathf.Max(charScale, 1e-3f);
                float vm = v2.magnitude;
                gauge = Mathf.Clamp01(vm / EyeSpeedFull);
                wx = vm > 1e-5f ? v2.x * v2.x / (vm * vm) : 0f;
                wy = vm > 1e-5f ? v2.y * v2.y / (vm * vm) : 0f;
            }
            else
            {
                // The lag, 0..1 of its ceiling (EyeUvMax), and its way.
                float dm = drive.magnitude;
                gauge = Mathf.Clamp01(dm / EyeUvMax);
                wx = dm > 1e-7f ? drive.x * drive.x / (dm * dm) : 0f;
                wy = dm > 1e-7f ? drive.y * drive.y / (dm * dm) : 0f;
            }
            // Eased in and out: small trembles barely press the pupil, and the
            // press rounds off near the top instead of hitting it.
            gauge = gauge * gauge * (3f - 2f * gauge);
            // The axis shares of the way: sideways presses X, up-and-down Y, a
            // slant both in its measure.
            float squeeze = gauge * SqueezeMax * squeezeStrength;
            float bulge = gauge * BulgeMax * bulgeStrength;
            // The size change along X and Y: pressed along the way, widened
            // across it. Never below -0.7 (the scale would run away).
            float ax = Mathf.Clamp(-squeeze * wx + bulge * wy, -0.7f, 2.7f);
            float ay = Mathf.Clamp(-squeeze * wy + bulge * wx, -0.7f, 2.7f);

            // The size change follows its mark through a slow spring
            // (PupilJellyHz), so the pupil eases into its shape and back. Jelly
            // (Pupil tab) is the damping: 0 eases in without passing the mark,
            // 1 is pressed past the mark and back past round, like jelly.
            float jelly = pupilOn ? Mathf.Clamp01(c.GroupStiff[pu]) : 0f;
            float sdt = Mathf.Min(Time.deltaTime * JiggleDriver.StepFrames, JiggleDriver.LongestFrame);
            if (sdt > 0f)
            {
                float w = 2f * Mathf.PI * PupilJellyHz;
                float zeta = Mathf.Lerp(PupilDampStiff, PupilDampWobbly, jelly);
                // Substeps of at most an 80th of a second, four at the least:
                // the spring's step stays short at any frame rate.
                int steps = Mathf.Max(4, Mathf.CeilToInt(sdt * 80f - 0.0001f));
                float h = sdt / steps;
                for (int step = 0; step < steps; step++)
                {
                    c.PupilXVel += (-w * w * (c.PupilXSm - ax) - 2f * zeta * w * c.PupilXVel) * h;
                    c.PupilXSm += c.PupilXVel * h;
                    c.PupilYVel += (-w * w * (c.PupilYSm - ay) - 2f * zeta * w * c.PupilYVel) * h;
                    c.PupilYSm += c.PupilYVel * h;
                }
                ax = Mathf.Clamp(c.PupilXSm, -0.7f, 2.7f);
                ay = Mathf.Clamp(c.PupilYSm, -0.7f, 2.7f);
            }
            else
            {
                c.PupilXSm = ax;
                c.PupilYSm = ay;
                c.PupilXVel = 0f;
                c.PupilYVel = 0f;
            }
            if (Time.unscaledTime < PupilForceUntil)
            {
                ax = PupilForceX;
                ay = PupilForceY;
            }
            c.EyeWobNow = gauge;
            c.EyeUvNow = uv.magnitude / EyeUvMax;
            c.PupilXNow = ax;
            c.PupilYNow = ay;

            for (int i = 0; i < mats.Length; i++)
            {
                var mat = mats[i];
                if (mat == null) continue;

                // The R eye material is mirrored in UV space - flip X so both
                // pupils shift the same visual direction.
                // rawFlip: is this the mirrored (R) eye material? Used for the sign
                // compensation below - it must NOT be affected by the user's
                // mirror preference, which only decides the wobble direction.
                float rawFlip = (c.EyeFlip != null && i < c.EyeFlip.Length) ? c.EyeFlip[i] : 1f;
                float flip = BellyThighPhysicsPlugin.PupilMirror.Value ? rawFlip : -rawFlip;
                Vector2 eyeUv = uv;
                eyeUv.x *= flip;

                Vector2 cur = mat.GetEyeTexOffset();
                Vector2 curS = mat.GetEyeTexScale();

                // If the eye look system did not rewrite the values since our
                // last write, recover the clean base so we never accumulate.
                Vector2 baseUv = cur;
                Vector2 baseS = curS;
                if (c.EyeHas[i])
                {
                    if ((cur - c.EyeLastSet[i]).sqrMagnitude < 1e-12f) baseUv = c.EyeBase[i];
                    if ((curS - c.EyeLastSetScale[i]).sqrMagnitude < 1e-12f) baseS = c.EyeBaseScale[i];
                }

                Vector2 finS;
                finS.x = PupilScale(baseS.x, ax);
                finS.y = PupilScale(baseS.y, ay);
                // The game lays the scale about the texture's middle itself; the
                // offset is the gaze, and the game multiplies the gaze's shift by
                // the scale - KeepGaze holds the pupil where it was.
                Vector2 fin = KeepGaze(mat, baseUv + eyeUv, baseS, finS);
                // CRITICAL: the game's SetEyeTexOffsetX negates the value for the
                // R eye before storing it, while GetEyeTexOffset returns the raw
                // field. Pre-negate so the stored field ends up as exactly `fin`
                // - otherwise the base-recovery check flips sign every frame and
                // the R pupil accumulates garbage (the "broken pupil" bug).
                mat.SetEyeTexOffsetX(rawFlip < 0f ? -fin.x : fin.x);
                mat.SetEyeTexOffsetY(fin.y);
                mat.SetEyeTexScaleX(finS.x);
                mat.SetEyeTexScaleY(finS.y);

                c.EyeBase[i] = baseUv;
                c.EyeLastSet[i] = fin;
                c.EyeBaseScale[i] = baseS;
                c.EyeLastSetScale[i] = finS;
                c.EyeHas[i] = true;
            }
        }

        /// <summary>The eye material's scale for a size change of the pupil
        /// (-0.7 .. 2.7). The game tiles the eye texture by 1 + scale, so a
        /// pupil (1 + size) times larger is that tiling divided by (1 + size).
        /// The character's pupil width and height give the base scale; at the
        /// standard 0.9 it is 0.</summary>
        private static float PupilScale(float baseScale, float size)
        {
            return (1f + baseScale) / (1f + size) - 1f;
        }

        /// <summary>
        /// The gaze value (the eye material's offset) that keeps the pupil where
        /// it stands while its scale goes from s0 to s1. The game turns gaze +
        /// eye angle (x, y; the length held to 1) into a texture shift
        /// Lerp(Wait ends, x) * power * Lerp(1, 5, scale) and tiles by
        /// 1 + scale about the texture's middle, so the pupil stands off the
        /// eye's middle by that shift / (1 + scale): a new scale alone would
        /// slide a pupil that looks anywhere but straight.
        /// </summary>
        private static Vector2 KeepGaze(EyeLookMaterialControll m, Vector2 field, Vector2 s0, Vector2 s1)
        {
            EyeLookCalc calc = m.script;
            if (calc == null || (s0 - s1).sqrMagnitude < 1e-12f) return field;
            float h = calc.GetAngleHRate(m.eyeLR);
            float v = calc.GetAngleVRate();
            Vector2 look = new Vector2(h + field.x, v + field.y);
            if (look.magnitude > 1f) look = look.normalized;
            Vector2 kept;
            kept.x = KeepGazeAxis(look.x, m.InsideWait, m.OutsideWait, s0.x, s1.x);
            kept.y = KeepGazeAxis(look.y, m.DownWait, m.UpWait, s0.y, s1.y);
            if (kept.magnitude > 1f) kept = kept.normalized;
            return new Vector2(kept.x - h, kept.y - v);
        }

        private static float KeepGazeAxis(float x, float waitLow, float waitHigh, float s0, float s1)
        {
            float span = waitHigh - waitLow;
            if (Mathf.Abs(span) < 1e-3f || 1f + s0 < 0.05f || 1f + s1 < 0.05f) return x;
            float shift = Mathf.Lerp(waitLow, waitHigh, (x + 1f) * 0.5f);
            shift *= Mathf.Lerp(1f, 5f, s0) * (1f + s1) / ((1f + s0) * Mathf.Lerp(1f, 5f, s1));
            return (shift - waitLow) / span * 2f - 1f;
        }

        private static void RestoreEyeUv(BellyThighPhysicsController c)
        {
            c.EyeWobNow = 0f;
            c.EyeUvNow = 0f;
            c.PupilXNow = 0f;
            c.PupilYNow = 0f;
            c.PupilXSm = 0f;
            c.PupilYSm = 0f;
            c.PupilXVel = 0f;
            c.PupilYVel = 0f;
            var mats = c.EyeMats;
            if (mats == null || c.EyeHas == null || c.EyeHas.Length < mats.Length) return;
            for (int i = 0; i < mats.Length; i++)
            {
                if (!c.EyeHas[i]) continue;
                var mat = mats[i];
                if (mat != null)
                {
                    Vector2 cur = mat.GetEyeTexOffset();
                    if ((cur - c.EyeLastSet[i]).sqrMagnitude < 1e-12f)
                    {
                        // Same sign compensation as in ApplyEyeUv: SetEyeTexOffsetX
                        // negates for the R eye internally.
                        float bx = c.EyeBase[i].x;
                        mat.SetEyeTexOffsetX(c.EyeFlip != null && i < c.EyeFlip.Length && c.EyeFlip[i] < 0f ? -bx : bx);
                        mat.SetEyeTexOffsetY(c.EyeBase[i].y);
                    }
                    Vector2 curS = mat.GetEyeTexScale();
                    if ((curS - c.EyeLastSetScale[i]).sqrMagnitude < 1e-12f)
                    {
                        mat.SetEyeTexScaleX(c.EyeBaseScale[i].x);
                        mat.SetEyeTexScaleY(c.EyeBaseScale[i].y);
                    }
                }
                c.EyeHas[i] = false;
            }
        }

        /// <summary>
        /// Lets a stored swing die out smoothly. Every early exit from the swing
        /// solver has to go through this: a bare `return` leaves the last swing
        /// applied by ReapplyStored for the rest of the session, which looks like
        /// a joint stuck in a strong pose that ignores every setting.
        /// </summary>
        private static void FadeSwing(BellyThighPhysicsController.JiggleBone jb, float dt)
        {
            if (!jb.HasSwing) return;
            jb.AppliedSwing = Quaternion.Slerp(jb.AppliedSwing, Quaternion.identity,
                1f - Mathf.Exp(-14f * dt));
            if (Quaternion.Angle(jb.AppliedSwing, Quaternion.identity) < 0.02f)
            {
                jb.AppliedSwing = Quaternion.identity;
                jb.HasSwing = false;
            }
        }

        /// <summary>Knee and elbow flesh: the direction of its limb at the joint
        /// (between the upper and the lower segment), or zero for any other
        /// bone and for a limb folded flat.</summary>
        private static Vector3 LimbAxis(BellyThighPhysicsController.JiggleBone jb)
        {
            if (jb.LimbTop == null || jb.LimbMid == null || jb.LimbLow == null) return Vector3.zero;
            Vector3 a = jb.LimbMid.position - jb.LimbTop.position;
            Vector3 b = jb.LimbLow.position - jb.LimbMid.position;
            if (a.sqrMagnitude < 1e-10f || b.sqrMagnitude < 1e-10f) return Vector3.zero;
            Vector3 s = a.normalized + b.normalized;
            return s.sqrMagnitude > 0.04f ? s.normalized : Vector3.zero;
        }

        /// <summary>The share of the source bone's offset this bone rides along
        /// with, or zero when the source produced nothing this frame.</summary>
        private static Vector3 CarriedOffset(BellyThighPhysicsController.JiggleBone jb,
            BellyThighPhysicsController c)
        {
            var src = jb.CarrySource;
            if (src == null || !src.HasApplied) return Vector3.zero;
            // "Accessories follow" switched off in the panel.
            if (!BellyThighPhysicsPlugin.AccessoryCarry && jb.Bone != null)
            {
                if (jb.AccNode < 0) jb.AccNode = jb.Bone.name.StartsWith("a_n_") ? 1 : 0;
                if (jb.AccNode == 1) return Vector3.zero;
            }
            // Source zone switched off or handed to another tool: nothing to ride.
            if (!c.GroupOn[(int)src.Group] || src.ForeignDriven) return Vector3.zero;
            return src.AppliedWorld * jb.CarryScale;
        }

        /// <summary>
        /// Pure follower: no spring, no state, just the source's offset laid on the
        /// game's own pose. Used for the nipple bones, which must sit on the breast
        /// surface rather than wobble next to it.
        /// </summary>
        private static void ApplyCarriedOnly(BellyThighPhysicsController.JiggleBone jb,
            BellyThighPhysicsController c, int gi, float charScale, float clamp)
        {
            var bone = jb.Bone;
            var parent = bone.parent;

            // Re-anchor on the game's pose whenever the bone is NOT holding our own
            // last write. An anchor refreshed only on frames with no offset at all
            // would be captured once and kept forever (the source's offset is
            // essentially never exactly zero): anything that moved the bone
            // afterwards (Better Penetration on the anus, a slider, a pose change)
            // would leave the follower pinned to a pose that no longer exists.
            Vector3 cur = bone.localPosition;
            bool stillOurs = jb.HasCarryBase && jb.HasApplied
                             && (cur - jb.LastSetLocal).sqrMagnitude < 1e-10f;
            if (!stillOurs)
            {
                jb.CarryBase = cur;
                jb.HasCarryBase = true;
            }
            jb.BaseLocal = jb.CarryBase;

            Vector3 applied = CarriedOffset(jb, c);
            if (applied.sqrMagnitude < 1e-12f)
            {
                jb.AppliedWorld = Vector3.zero;
                jb.HasApplied = false;
                return;
            }

            float groupClamp = Mathf.Min(clamp * GroupMaxScale[gi],
                                         GroupAbsoluteMax[gi] * charScale);
            float zoneLimit, zoneClamp;
            groupClamp *= ZoneCeiling(c, gi, groupClamp, charScale, out zoneLimit, out zoneClamp);
            float mag = applied.magnitude;
            if (mag > groupClamp)
                applied *= groupClamp / mag;

            Vector3 world = parent != null ? parent.TransformPoint(jb.CarryBase) : jb.CarryBase;
            Vector3 finalLocal = parent != null
                ? parent.InverseTransformPoint(world + applied)
                : world + applied;

            bone.localPosition = finalLocal;
            jb.LastSetLocal = finalLocal;
            jb.HasLast = true;
            jb.AppliedWorld = applied;
            jb.HasApplied = true;
            jb.Particle = bone.position;
            jb.Velocity = Vector3.zero; jb.HasPrevTarget = false;
            AddDirty(jb);
        }

        /// <summary>How far behind its pose a one-way joint may go before its
        /// stop holds it, as a fraction of the bone length (about one degree).
        /// Real knuckles have that much give; past it they stop.</summary>
        private const float HingeGive = 0.02f;

        /// <summary>
        /// Swing simulation for joint bones. The bone's tip chases a lagging
        /// particle and the bone is ROTATED to follow it, so the limb sways as a
        /// rigid piece and no mesh is ever stretched. The swing is capped in
        /// degrees, which is inherently safe no matter how the character is
        /// yanked around or how big the multipliers are.
        /// </summary>
        /// <summary>The time a joint tip's travel is counted over in the big-
        /// move test (SimulateSwing): a frame at 60 fps.</summary>
        private const float BigMoveSpan = 1f / 60f;

        private static void SimulateSwing(BellyThighPhysicsController.JiggleBone jb,
            BellyThighPhysicsController c, int gi, float dt, float amp,
            float charScale, Transform charRoot, Quaternion rootRot, Quaternion rootInv)
        {
            var bone = jb.Bone;

            // The bone is clean here (RevertAll ran first), so this IS the pose the
            // game meant. Nothing is written to the bone in this method - the swing
            // is only computed and stored; ReapplyStored lays it on top of the
            // animator's fresh rotation once per frame. Writing here as well would
            // make two writes per frame fight each other: the joints jitter and
            // lag.
            jb.BaseLocalRot = bone.localRotation;

            Vector3 pivot = bone.position;
            Vector3 tipWorld = bone.TransformPoint(jb.TipLocal);
            float boneLen = (tipWorld - pivot).magnitude;
            if (boneLen < 1e-5f) { FadeSwing(jb, dt); return; }

            // HARD SAFETY. The stored swing is a delta that gets laid on the
            // animator's pose every frame; if its base is ever captured while the
            // swing is still on the bone, the delta folds into itself and grows
            // without bound. Settings then have no visible effect at all - turning
            // the zone down does nothing, which is exactly how a "stuck strong"
            // joint behaves. Nothing legitimate ever exceeds the rail by this much.
            if (jb.HasSwing)
            {
                float stored = Quaternion.Angle(jb.AppliedSwing, Quaternion.identity);
                float rail = Mathf.Max(jb.MaxAngle * Mathf.Clamp(c.GroupAxisY[gi], 0f, 3f) * 3f + 3f,
                    SwingLimitNow(jb, c, gi, amp) * JellyTissue.SwingDrawGain(gi) * 1.5f + 3f);
                if (stored > rail)
                {
                    jb.AppliedSwing = Quaternion.identity;
                    jb.HasSwing = false;
                    jb.Particle = tipWorld;
                    jb.Velocity = Vector3.zero; jb.HasPrevTarget = false;
                    }
            }

            // Big move (teleport, scene load, pose change): snap, never swing.
            // The flesh point is last frame's and the tip this frame's, so the
            // tip's own travel is in the distance. It counts as travelled in
            // 1/60 s at most: taken whole, a waving hand's fingers would be
            // snapped at 30 fps (or with poses stepped 30 times a second) at
            // half the speed that snaps them at 60. The step's time is the
            // frame plus the wait since the pose last changed, while that wait
            // is a stepped pose's (JellyTissue.SampleHold) and not a stop.
            Vector3 bigMove = jb.Particle - tipWorld;
            if (jb.HasPrevTarget)
            {
                float stepSpan = dt + (jb.SinceChange < JellyTissue.SampleHold ? jb.SinceChange : 0f);
                if (stepSpan > BigMoveSpan)
                    bigMove += (tipWorld - jb.PrevTarget) * (1f - BigMoveSpan / stepSpan);
            }
            if (bigMove.sqrMagnitude > boneLen * boneLen * 4f)
            {
                jb.Particle = tipWorld;
                jb.Velocity = Vector3.zero; jb.HasPrevTarget = false;
            }

            // Strength must NOT multiply the measured angle: doing that rotates the
            // bone further than it actually lagged, so it slams into the degree
            // limit and flickers in and out of the clamp. Nor does it soften the
            // spring: a softer spring lags further behind the body, and a leg's
            // root swung late reads as a swing hanging from the hip - the knee
            // and the calf thrown back and forth after the body has stopped. The
            // joint's lag is the body's own motion on the joint's spring; above
            // 1 the strength only widens its ceiling a little (SwingLimitNow),
            // below 1 it fades the swing out, so Weight 0 - or Stiffness 1 -
            // really means "no motion".
            float swingFade = Mathf.Clamp01(amp);
            if (swingFade < 0.001f)
            {
                jb.AppliedSwing = Quaternion.identity;
                jb.HasSwing = false;
                return;
            }

            // Hinge joints: the axis they bend around and the way they bend.
            Vector3 hingeAxis, flexDir;
            float straight;
            HingeFrame(jb, c, pivot, (tipWorld - pivot) / boneLen, charRoot,
                out hingeAxis, out flexDir, out straight);

            if (dt > 0f)
            {
                // Same tissue oscillator as the flesh zones, on the tip point.
                // It is implicit, so it needs no 480 Hz substepping to keep
                // it from ringing.
                // Swinging joints take no part in the zone coupling: their state
                // is a tip point a bone length away, not flesh next to the others.
                JellyTissue.Step(jb, ref c.Dyn[gi], tipWorld, rootRot, rootInv, dt, charScale,
                    BellyThighPhysicsPlugin.Gravity.Value + c.GroupGrav[gi], boneLen * 0.5f,
                    Vector3.one,
                    Vector3.zero, Vector3.zero, false, hingeAxis, Vector3.zero);
            }

            // Anatomical stop. A finger bends one way only: it meets a stop
            // when its tip goes behind its pose. The stop is a one-sided contact on the state
            // itself, not a scale on the drawn angle: the speed into it is taken
            // out (the stop does not bounce) and the part of the offset past a
            // small give is put back on the line, in the frame it happens - a
            // soft pull loses: a body step is a bone length of lag in one
            // frame, and a pull that takes several frames shows the finger
            // bent back for all of them. A one-sided stop rests on its line and
            // does not buzz (unlike a sphere the particle is pinned to every
            // frame, which pumps energy at the apex). Along the bending direction
            // only, the sideways part of the swing is left to the hinge plane. The zone's Anatomy stop slider is its strength:
            // 100 holds the tip on the straight line with no give at all, lower
            // values take out less of the speed and of the offset and leave the
            // give, 0 ignores anatomy. The share taken out is per 60th of a
            // second, compounded over the frames in between, so the stop holds
            // alike at any frame rate (a full stop stays full).
            float stopK = (c.Tissue[gi] != null) ? Mathf.Clamp01(c.Tissue[gi].HingeStop / 100f) : 1f;
            jb.StopBackDeg = 0f;
            if (dt > 0f && flexDir != Vector3.zero && straight > 0f)
            {
                Vector3 off = jb.Particle - tipWorld;
                float back = -Vector3.Dot(off, flexDir);
                if (back > 0f)
                {
                    if (stopK > 0f)
                    {
                        float hold = 1f - Mathf.Pow(1f - Mathf.Clamp01(straight * stopK), dt * 60f);
                        float vIn = -Vector3.Dot(jb.Velocity - jb.TargetVel, flexDir);
                        if (vIn > 0f) jb.Velocity += flexDir * (vIn * hold);
                        float over = back - boneLen * HingeGive * (1f - stopK);
                        if (over > 0f)
                        {
                            jb.Particle += flexDir * (over * hold);
                            back -= over * hold;
                        }
                    }
                    jb.StopBackDeg = Mathf.Atan2(Mathf.Max(0f, back), boneLen) * Mathf.Rad2Deg;
                }
            }

            // A joint can only swing, so the DIRECTION is what matters. The
            // particle keeps its free trajectory; the bone length is applied when
            // reading the direction, not by shoving the particle onto a sphere
            // every frame (that pumps energy into the state right at the apex).
            // The one exception is the anatomical stop above, which only ever
            // moves it back to the straight line.
            Vector3 lagDir = jb.Particle - pivot;
            if (lagDir.sqrMagnitude < 1e-10f) { jb.Particle = tipWorld; FadeSwing(jb, dt); return; }
            // Direction only - the particle is never repositioned. Pinning it to a
            // sphere every frame is exactly the kind of in-loop correction that
            // makes joints buzz.
            Vector3 radial = lagDir.normalized;

            Vector3 restDir = (tipWorld - pivot).normalized;
            Vector3 swungDir = radial;

            // The physical lag angle, used as-is. The limit is a safety rail, not
            // a working range - staying off it is what keeps the motion smooth.
            float rawAngle = Vector3.Angle(restDir, swungDir);
            // The strength widens the limit a little (SwingLimitNow).
            float limit = SwingLimitNow(jb, c, gi, amp);

            // Brake: the outward swing speed is taken down
            // from 60 % of the limit on, so the joint slows down and turns around
            // instead of sitting on the limit.
            if (dt > 0f && limit > 1e-4f)
            {
                float reach = rawAngle / limit;
                Vector3 away = jb.Particle - tipWorld;
                float awayMag = away.magnitude;
                if (reach > 0.6f && awayMag > 1e-7f)
                {
                    Vector3 dir = away / awayMag;
                    float outward = Vector3.Dot(jb.Velocity - jb.TargetVel, dir);
                    if (outward > 0f)
                        jb.Velocity -= dir * (outward * (1f - Mathf.Exp(-40f * (reach - 0.6f) * dt)));
                }
            }

            // Reach: a strong motion lags the joint several times its
            // limit. The whole swing is scaled down to fit, as one vector
            // (JellyTissue.Reach, the flesh zones' own), so it keeps its
            // shape and its direction and passes through the rest pose on
            // its way across. Rounded off at the limit instead, it stands
            // on the limit and its direction is all that is left of the
            // motion: the limb flips from one side to the other inside a
            // frame or two (a leg's root by twice its limit, the whole leg
            // with it). The swing is taken in degrees across the bone, in
            // the character's axes.
            float drawnAngle = rawAngle;
            if (limit > 1e-4f && rawAngle > 1e-4f)
            {
                Vector3 across = swungDir - restDir * Vector3.Dot(swungDir, restDir);
                float acrossMag = across.magnitude;
                if (acrossMag > 1e-7f)
                {
                    float least;
                    Vector3 fitted = JellyTissue.Reach(ref jb.ReachMs, ref jb.ReachMean, ref jb.ReachHeld,
                        charRoot.InverseTransformDirection(across) * (rawAngle / acrossMag), 1f,
                        JellyTissue.ReachShare * limit, dt, out least);
                    if (1f - least > c.DebugReachCut[gi]) c.DebugReachCut[gi] = 1f - least;
                    if (1f - least > c.TimelineReachCut[gi]) c.TimelineReachCut[gi] = 1f - least;
                    Vector3 way = charRoot.TransformDirection(fitted);
                    way -= restDir * Vector3.Dot(way, restDir);
                    drawnAngle = Mathf.Min(way.magnitude, 170f);
                    if (drawnAngle > 1e-5f)
                    {
                        float turn = drawnAngle * Mathf.Deg2Rad;
                        swungDir = restDir * Mathf.Cos(turn) + way.normalized * Mathf.Sin(turn);
                    }
                    else
                    {
                        drawnAngle = 0f;
                        swungDir = restDir;
                    }
                }
            }

            // Soft ceiling: as it is up to ReachShare of the limit, the first
            // beat of a stronger motion rounded off towards it - no hard wall
            // for the swing to bounce off.
            float angle = limit > 1e-4f
                ? JellyTissue.SoftCeiling(drawnAngle, limit) * swingFade
                : 0f;

            // NOISE GATE. Below a fraction of a degree the lag direction is mostly
            // floating-point noise, and the rotation axis derived from it flips
            // from frame to frame - the joint buzzes while standing still. Fading
            // the angle out smoothly over that range removes the whole regime
            // instead of thresholding it (a threshold is a step, and steps buzz
            // too). Without it the shoulders jitter at settings that look far too
            // low to produce any motion at all.
            angle *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((rawAngle - 0.04f) / 0.20f));

            // No bending backwards: a finger, or a knee or elbow that is nearly
            // straight, keeps only a quarter of a swing that would over-extend it.
            // Both measures are smooth - how straight the joint is and how much
            // of the swing points backwards - so an idle limb breathing near
            // straight never switches the brake on and off (a switch there made
            // elbows and knees twitch in a still pose).
            if (flexDir != Vector3.zero && straight > 0f)
            {
                Vector3 swingMove = swungDir - restDir;
                float moveLen = swingMove.magnitude;
                if (moveLen > 1e-7f)
                {
                    float backwards = Mathf.SmoothStep(0f, 1f,
                        Mathf.Clamp01(-2f * Vector3.Dot(swingMove, flexDir) / moveLen));
                    angle *= 1f - 0.75f * backwards * straight;
                }
            }

            if (angle < 0.02f) { FadeSwing(jb, dt); return; }

            // Build the swing by interpolating the FULL rest->lag rotation rather
            // than by rebuilding it from an explicit angle and a normalized cross
            // product. Normalizing a near-zero cross product amplifies its noise
            // and can flip its sign; Slerp from identity is continuous and has no
            // such degenerate case.
            Quaternion full = Quaternion.FromToRotation(restDir, swungDir);
            Quaternion worldSwing = drawnAngle > 1e-4f
                ? Quaternion.Slerp(Quaternion.identity, full, Mathf.Clamp01(angle / drawnAngle))
                : Quaternion.identity;

            // The joint's draw gain (SwingDrawGain: hips and shoulders
            // narrower, fingers twice as wide). Applied to the finished,
            // already soft-saturated swing - not to the measured angle before
            // the limit, which would slam joints into the clamp - so it stays
            // smooth and exact: q^gain about the swing's own axis. Unclamped,
            // since Slerp clamps its factor to 0..1.
            float drawGain = JellyTissue.SwingDrawGain(gi);
            if (drawGain != 1f)
            {
                worldSwing = Quaternion.SlerpUnclamped(Quaternion.identity, worldSwing, drawGain);
                angle *= drawGain;
            }

            // Store the swing as a LOCAL delta so it can be laid on top of whatever
            // the animator writes next frame, regardless of how the parent moved.
            Quaternion parentRot = bone.parent != null ? bone.parent.rotation : Quaternion.identity;
            Quaternion newLocal = Quaternion.Inverse(parentRot) * (worldSwing * bone.rotation);
            Quaternion target = newLocal * Quaternion.Inverse(jb.BaseLocalRot);

            // Ease into the new swing instead of snapping to it: a joint rotation
            // is far more visible than a flesh offset, so any residual frame-to-
            // frame noise reads as shaking. A shoulder carries a hanging arm and
            // gets the slowest easing; a hip carries a leg that stands or kneels
            // on it, and a late leg reads as swinging from the hip, so it eases
            // like every other joint.
            float ease = jb.Group == JiggleGroup.Shoulder ? 7f : 11f;
            jb.AppliedSwing = jb.HasSwing
                ? Quaternion.Slerp(jb.AppliedSwing, target, 1f - Mathf.Exp(-ease * dt))
                : target;
            jb.HasSwing = true;

            float motion = angle;
            if (motion > c.GroupMotion[gi]) c.GroupMotion[gi] = motion;
            if (motion > c.GroupPeak[gi]) c.GroupPeak[gi] = motion;
            if (motion > c.DebugPeakDeg[gi]) c.DebugPeakDeg[gi] = motion;
            if (motion > c.TimelinePeakDeg[gi]) c.TimelinePeakDeg[gi] = motion;
            if (MeinaForge.MfLog.On)
            {
                float shown = Quaternion.Angle(jb.AppliedSwing, Quaternion.identity);
                jb.DbgJitter += Mathf.Abs(shown - jb.DbgAngle);
                jb.DbgAngle = shown;
                jb.DbgStraight = straight;
            }
        }

        /// <summary>
        /// The bending frame of a finger joint this frame (Hinge 3; the other
        /// joints have none). axis: the knuckle line it bends around (zero =
        /// free joint); the swing loses its component along it, so a finger
        /// never bends sideways. flex: the way the tip goes when the finger
        /// curls further. straight: 1 - a finger never bends backwards.
        /// </summary>
        private static void HingeFrame(BellyThighPhysicsController.JiggleBone jb, BellyThighPhysicsController c,
            Vector3 pivot, Vector3 dir, Transform charRoot, out Vector3 axis, out Vector3 flex, out float straight)
        {
            axis = Vector3.zero;
            flex = Vector3.zero;
            straight = 0f;
            if (jb.Hinge != 3) return;
            straight = 1f;
            // Fingers bend around the knuckle line (index root to little
            // root). The palm side follows from the hand itself: with the
            // finger pointing along dir and the knuckle line running from the
            // index to the little finger, their cross product points to the
            // palm on the left hand and to the back of the right one (checked
            // on the rig against the way curled fingers go, every finger, both
            // hands). Read off the fingers' own curl instead, a hand held open
            // has no curl to read and no stop, and a slightly bent one reads
            // either side: fingers bending both ways.
            if (jb.KnuckleA == null || jb.KnuckleB == null) return;
            Vector3 k = jb.KnuckleB.position - jb.KnuckleA.position;
            k -= dir * Vector3.Dot(k, dir);
            if (k.sqrMagnitude < 1e-12f) return;
            axis = k.normalized;
            Vector3 n = Vector3.Cross(dir, axis);
            flex = jb.Side == 1 ? -n : n;
        }

        /// <summary>
        /// Contact on the skin of a flesh bone. Its skin samples are tested
        /// against the game's collider capsules of every character - own
        /// hands, forearms and feet only, everything of the others - and the
        /// scene's own colliders.
        /// How far the bodies hold the flesh off its rest pose is read off
        /// the rest pose itself (the bone's target), never off the flesh as
        /// it wobbles or as the last frame pushed it: the samples are laid on
        /// the rest pose, moved out by the mean dent, and asked again, four
        /// times over. A body standing still asks for the same hold every
        /// frame at any frame rate, so the flesh lies still against it; read
        /// off the pushed flesh, the hold would lose its reason as soon as it
        /// worked, the spring would bring the flesh back in and the push
        /// start again - flesh twitching against a still hand, the harder the
        /// lower the frame rate.
        /// A body presses a sample from outside the skin only (the sample's
        /// normal): one that stands under the skin - an arm sunk into a soft
        /// breast, seen from the chest around it - pushes nothing outward.
        /// The hold follows what is asked at 40 a second at Follows a hand x1 and
        /// lets go at once. Flesh that lies on the body is kept that far out
        /// and keeps no speed into the body along the hold (it takes the
        /// body's own speed there: a slap sends it on, past the hand); flesh
        /// further out is free. While it is held the flesh's spring works
        /// around the hold (JellyTissue.Step), so held flesh lies still, and
        /// it comes back on that spring when the body leaves. The window's
        /// Contact sliders
        /// (SbMain) set it: every capsule is Thickness thicker, a body buried
        /// deeper than Passes through at (7 cm) passes through, Follows a hand
        /// scales the push rate.
        /// </summary>
        private static void SkinContact(BellyThighPhysicsController.JiggleBone jb, BellyThighPhysicsController c,
            Transform bone, Vector3 target, float dt, float charScale, float zoneLimit)
        {
            Matrix4x4 m = bone.localToWorldMatrix * jb.SampleBindpose;
            var samples = jb.SampleBind;
            int count = Mathf.Min(samples.Length, MaxSamples);
            var bindNormals = jb.SampleNormalBind;
            bool sided = bindNormals != null && bindNormals.Length == samples.Length;
            for (int si = 0; si < count; si++)
            {
                _samplePos[si] = m.MultiplyPoint3x4(samples[si]);
                _sampleNrm[si] = sided ? m.MultiplyVector(bindNormals[si]).normalized : Vector3.zero;
            }
            Vector3 center = m.MultiplyPoint3x4(jb.SampleCenterBind);
            int frame = Time.frameCount;
            Vector3 want = Vector3.zero, vSum = Vector3.zero;
            float hits = 0f;
            for (int pass = 0; pass < HoldPasses; pass++)
            {
                Vector3 pushSum = Vector3.zero, vPass = Vector3.zero;
                float wPass = 0f;
                int hitsPass = 0;
                PressAll(jb, c, bone, frame, dt, charScale, want, center, count, ref pushSum, ref vPass, ref wPass, ref hitsPass);
                if (pass == 0)
                {
                    vSum = vPass;
                    hits = wPass;
                }
                if (hitsPass == 0) break;
                // A poke with one sample moves this bone's flesh less than a press
                // with all of them: the bone carries the whole patch.
                want += pushSum / Mathf.Max(hitsPass, count * 0.34f);
            }
            Vector3 hold = jb.ContactHold;
            float wantMag = want.magnitude;
            // Contact > Lets go over: what is left this frame of a hold the
            // bodies no longer ask for (0 = none, let go at once).
            float letGo = HS2Studio.SoftBody.SbMain.BoneLetGoS;
            float keep = letGo > 0f ? Mathf.Exp(-dt / letGo) : 0f;
            if (wantMag > 1e-7f)
            {
                Vector3 dir = want / wantMag;
                float along = Mathf.Max(0f, Vector3.Dot(hold, dir));
                Vector3 off = hold - dir * along;
                if (along < wantMag)
                {
                    // At most Gives way per step (0.35) of the zone's room every 60th
                    // of a second, at any frame rate.
                    along += Mathf.Min((wantMag - along) * (1f - Mathf.Exp(-40f * HS2Studio.SoftBody.SbMain.ContactGiveWay * dt)),
                        zoneLimit * HS2Studio.SoftBody.SbMain.BoneHoldStep * dt * 60f);
                    hold = dir * along;
                    if (keep > 0f) hold += off * keep;
                }
                else
                {
                    Vector3 asked = dir * wantMag;
                    hold = keep > 0f ? asked + (hold - asked) * keep : asked;
                }
            }
            else hold = keep > 0f ? hold * keep : Vector3.zero;
            if (keep > 0f && hold.sqrMagnitude < 1e-14f) hold = Vector3.zero;
            jb.ContactHold = hold;
            float holdMag = hold.magnitude;
            if (holdMag <= 1e-7f) return;
            c.ContactHits++;
            Vector3 holdDir = hold / holdMag;
            float at = Vector3.Dot(jb.Particle - target, holdDir);
            if (at >= holdMag) return;
            jb.Particle += holdDir * (holdMag - at);
            // No body touching (a hold easing off, Lets go over): against
            // the bone's own target speed, not the world at rest.
            Vector3 vc = hits > 1e-6f ? vSum / hits : jb.TargetVel;
            // Contact > Carries speed: the share of the bodies' speed it takes
            // (the rest keeps the bone's own target's speed).
            float carry = HS2Studio.SoftBody.SbMain.BoneCarry;
            if (carry < 1f && hits > 1e-6f) vc = Vector3.LerpUnclamped(jb.TargetVel, vc, carry);
            float vn = Vector3.Dot(jb.Velocity - vc, holdDir);
            if (vn < 0f) jb.Velocity -= holdDir * vn;
        }

        /// <summary>Times the hold is asked of the rest pose in a frame
        /// (SkinContact): each time the samples still inside a body move
        /// out by their mean dent.</summary>
        private const int HoldPasses = 4;

        private const int MaxSamples = BellyThighPhysicsController.MaxSamples;

        private static readonly Vector3[] _samplePos = new Vector3[MaxSamples];
        private static readonly Vector3[] _sampleNrm = new Vector3[MaxSamples];

        /// <summary>Every capsule that may touch this bone's flesh against its
        /// samples (_samplePos, _sampleNrm), the flesh moved by flesh off its
        /// rest pose.</summary>
        private static void PressAll(BellyThighPhysicsController.JiggleBone jb, BellyThighPhysicsController c, Transform bone,
            int frame, float dt, float charScale, Vector3 flesh, Vector3 center, int count,
            ref Vector3 pushSum, ref Vector3 vSum, ref float vWeight, ref int hits)
        {
            float deep = HS2Studio.SoftBody.SbMain.ContactDeepM * charScale;
            // Thickness and Starts at (signed), never below a tenth of the capsule.
            float thick = (HS2Studio.SoftBody.SbMain.ContactThickM + HS2Studio.SoftBody.SbMain.ContactStartM) * charScale;
            // Starts at moves where the flesh starts to give way; Passes
            // through at is measured on the body's own depth (PressCapsule).
            float start = HS2Studio.SoftBody.SbMain.ContactStartM * charScale;
            Vector3 centerNow = center + flesh;
            for (int ci = 0; ci < Controllers.Count; ci++)
            {
                var other = Controllers[ci];
                if (other == null || other.GameCols == null || other.ChaControl == null) continue;
                bool self = ReferenceEquals(other, c);
                var cols = other.GameCols;
                bool[] skip = null;
                if (self)
                {
                    if (!ReferenceEquals(jb.SelfSkipFor, cols) || jb.SelfSkip == null || jb.SelfSkip.Length != cols.Length)
                    {
                        var judged = new bool[cols.Length];
                        for (int k = 0; k < cols.Length; k++)
                        {
                            var g = cols[k];
                            judged[k] = g == null || g.Db == null || !g.Tip
                                        || IsSameLimb(bone, g.Db.transform) || SameLimbRoot(bone, g.Db.transform);
                        }
                        jb.SelfSkip = judged;
                        jb.SelfSkipFor = cols;
                    }
                    skip = jb.SelfSkip;
                }
                for (int k = 0; k < cols.Length; k++)
                {
                    var g = cols[k];
                    if (g == null || g.Db == null) continue;
                    if (skip != null && skip[k]) continue;
                    PressCapsule(g, frame, dt, charScale, thick, start, deep, flesh, centerNow, count, jb.SampleRadius,
                        ref pushSum, ref vSum, ref vWeight, ref hits);
                }
            }
            // The scene's own colliders - the items' - press as another character's.
            var scene = SceneGameCols();
            for (int k = 0; k < scene.Length; k++)
            {
                var g = scene[k];
                if (g == null || g.Db == null) continue;
                PressCapsule(g, frame, dt, charScale, thick, start, deep, flesh, centerNow, count, jb.SampleRadius,
                    ref pushSum, ref vSum, ref vWeight, ref hits);
            }
        }

        /// <summary>One capsule against a flesh bone's skin samples (_samplePos
        /// moved by flesh): every sample inside it that it stands outside the
        /// skin of (its push goes against the sample's normal, _sampleNrm:
        /// full from 17 degrees into the skin, none along it or out of it)
        /// asks to be pushed out (the sums SkinContact takes; the body's
        /// speed there is summed with its weight).</summary>
        private static void PressCapsule(BellyThighPhysicsController.GCol g, int frame, float dt, float charScale,
            float thick, float start, float deep, Vector3 flesh, Vector3 center, int count, float sampleRadius,
            ref Vector3 pushSum, ref Vector3 vSum, ref float vWeight, ref int hits)
        {
            if (!g.Update(frame, dt, charScale)) return;
            float gr = Mathf.Max(g.R + thick, g.R * 0.1f);
            float t0;
            Vector3 q0 = ClosestOnSegment(center, g.P0, g.P1, out t0);
            if ((center - q0).sqrMagnitude > (gr + sampleRadius) * (gr + sampleRadius)) return;
            for (int si = 0; si < count; si++)
            {
                Vector3 p = _samplePos[si] + flesh;
                float t;
                Vector3 q = ClosestOnSegment(p, g.P0, g.P1, out t);
                Vector3 d = p - q;
                float dsq = d.sqrMagnitude;
                if (dsq >= gr * gr || dsq < 1e-12f) continue;
                float dist = Mathf.Sqrt(dsq);
                float pen = gr - dist;
                float own = pen - start;
                float fade = own <= deep * 0.7f ? 1f : own >= deep * 1.3f ? 0f
                    : 1f - (own - deep * 0.7f) / (deep * 0.6f);
                if (fade <= 0f) continue;
                Vector3 n = d / dist;
                Vector3 skin = _sampleNrm[si];
                if (skin.sqrMagnitude > 0.25f)
                {
                    float into = -Vector3.Dot(n, skin) / 0.3f;
                    if (into <= 0f) continue;
                    if (into < 1f) fade *= into * into * (3f - 2f * into);
                }
                pushSum += n * (pen * fade);
                vSum += Vector3.Lerp(g.V0, g.V1, t) * fade;
                vWeight += fade;
                hits++;
            }
        }

        private static BellyThighPhysicsController.GCol[] _sceneCols = new BellyThighPhysicsController.GCol[0];
        private static int _sceneColsVersion = -1;

        /// <summary>The scene's own colliders (the items', not a character's), as
        /// the characters' game colliders; the list comes from the mesh engine's
        /// object scan (SbObjectScene) and is rebuilt when it changes.</summary>
        private static BellyThighPhysicsController.GCol[] SceneGameCols()
        {
            var list = HS2Studio.SoftBody.SbObjectScene.SceneColliders();
            int ver = HS2Studio.SoftBody.SbObjectScene.SceneColsVersion;
            if (ver != _sceneColsVersion || list.Count != _sceneCols.Length)
            {
                _sceneColsVersion = ver;
                var arr = new BellyThighPhysicsController.GCol[list.Count];
                for (int i = 0; i < list.Count; i++)
                    arr[i] = new BellyThighPhysicsController.GCol { Db = list[i], Tip = true };
                _sceneCols = arr;
            }
            return _sceneCols;
        }

        /// <summary>True when both sit on the same arm or leg (the hand on its own
        /// forearm, the foot on its own calf): that pair touches all the time.</summary>
        private static bool SameLimbRoot(Transform bone, Transform col)
        {
            Transform root = null;
            for (var t = bone; t != null; t = t.parent)
            {
                string n = t.name;
                if (n.StartsWith("cf_j_shoulder_") || n.StartsWith("cf_j_arm00_") || n.StartsWith("cf_j_thigh00_"))
                {
                    root = t;
                    if (!n.StartsWith("cf_j_arm00_")) break;
                }
            }
            if (root == null) return false;
            for (var t = col; t != null; t = t.parent)
                if (ReferenceEquals(t, root)) return true;
            return false;
        }

        private static Vector3 ClosestOnSegment(Vector3 p, Vector3 a, Vector3 b, out float t)
        {
            Vector3 ab = b - a;
            float l2 = ab.sqrMagnitude;
            t = l2 > 1e-12f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2) : 0f;
            return a + ab * t;
        }

        /// <summary>True when a collider sits on the same limb as the jiggle bone
        /// (one is an ancestor of the other) - such a pair must not collide.</summary>
        private static bool IsSameLimb(Transform bone, Transform colliderBone)
        {
            for (var t = bone; t != null; t = t.parent)
                if (t == colliderBone) return true;
            for (var t = colliderBone; t != null; t = t.parent)
                if (t == bone) return true;
            return false;
        }

        /// <summary>One character back to its clean pose (its outfit changing).</summary>
        internal static void RestoreOne(BellyThighPhysicsController c)
        {
            if (c != null) RestoreController(c);
        }

        /// <summary>A character's bones anchored on the pose they are in now
        /// (after a load or its outfit change has settled): an anchor taken
        /// mid-change points at a passing pose and would fight the real one.</summary>
        private static void Reanchor(BellyThighPhysicsController ctrl)
        {
            var list = ctrl.Bones;
            for (int b = 0; b < list.Count; b++)
            {
                var jbn = list[b];
                if (jbn.Bone == null) continue;
                jbn.BaseLocal = jbn.Bone.localPosition;
                jbn.Particle = jbn.Bone.position;
                jbn.Velocity = Vector3.zero; jbn.HasPrevTarget = false;
            }
        }

        /// <summary>Restore the clean pose before a bone rescan captures it as base.</summary>
        internal static void RestoreForRescan(BellyThighPhysicsController c)
        {
            RestoreController(c);
        }

        /// <summary>Put every bone of a character back to its clean (game-authored) pose.</summary>
        private static void RestoreController(BellyThighPhysicsController c)
        {
            var bones = c.Bones;
            for (int b = 0; b < bones.Count; b++)
                RestoreBone(bones[b]);
            RestoreEyeUv(c);
        }

        /// <summary>Dead zone: the bone is put back exactly like RestoreBone,
        /// but the tissue solver's view of the target survives, so the next
        /// motion is seen from its first frame.</summary>
        private static void RestoreBoneAtRest(BellyThighPhysicsController.JiggleBone jb)
        {
            bool had = jb.HasPrevTarget;
            Vector3 prev = jb.PrevTarget, vel = jb.TargetVel, raw = jb.TargetVelRaw;
            RestoreBone(jb);
            if (had)
            {
                jb.HasPrevTarget = true;
                jb.PrevTarget = prev;
                jb.TargetVel = vel;
                jb.TargetVelRaw = raw;
                jb.Velocity = vel;
            }
        }

        private static void RestoreBone(BellyThighPhysicsController.JiggleBone jb)
        {
            var bone = jb.Bone;

            // BOTH stored deltas must die here: a delta left stored is what
            // ReapplyStored would lay back on the bone, and what a zone switched
            // on again would start from - the bone stuck in its last wobble.
            jb.HasApplied = false;
            jb.HasSwing = false;
            jb.ContactHold = Vector3.zero;
            // The delta itself, not just the flag: a leftover AppliedSwing is what
            // a re-enabled zone would start from, which brings the old pose back.
            jb.AppliedSwing = Quaternion.identity;
            jb.AppliedWorld = Vector3.zero;

            if (bone != null && jb.HasLast && jb.Rotational)
            {
                bone.localRotation = jb.BaseLocalRot;
                jb.HasLast = false;
                jb.Velocity = Vector3.zero; jb.HasPrevTarget = false;
                jb.Particle = bone.TransformPoint(jb.TipLocal);
                return;
            }
            if (bone != null && jb.HasLast)
                bone.localPosition = jb.BaseLocal;
            jb.HasLast = false;
            jb.Velocity = Vector3.zero; jb.HasPrevTarget = false;
            if (bone != null)
                jb.Particle = bone.position;
        }

        /// <summary>
        /// Dumps, per zone, what this character actually has: how many bones were
        /// found, which expected ones are missing, and who took the rest. Written
        /// to the BepInEx log so a "half the zones do nothing on THIS character"
        /// report can be answered with facts instead of guesses.
        /// </summary>
        internal static void LogBoneReport(BellyThighPhysicsController c)
        {
            if (c == null || BellyThighPhysicsPlugin.Log == null) return;

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== IsvratEverythingJellyPhysic bone report: " + c.CharaName + " ===");
            sb.AppendLine("physics on: " + c.SimEnabled + ", total bones: " + c.Bones.Count
                          + ", active Studio IK handles: " + c.CountActiveIk());
            sb.AppendLine("globals: maxOffset " + BellyThighPhysicsPlugin.MaxOffset.Value.ToString("0.000")
                          + ", limits " + BellyThighPhysicsPlugin.AxisLimitX.Value.ToString("0.0")
                          + "/" + BellyThighPhysicsPlugin.AxisLimitY.Value.ToString("0.0")
                          + "/" + BellyThighPhysicsPlugin.AxisLimitZ.Value.ToString("0.0")
                          + " | W=Weight E=Elasticity D=Dampening S=Stiffness G=Gravity");

            sb.AppendLine("skinned transforms: " + c.SkinnedBones.Count
                          + " (body/head mesh: " + c.CoreSkinBones.Count + ")"
                          + ", duplicate bone names: " + c.DupeNames.Count
                          + " | peak = largest offset ever produced (mm / deg), 0 = the sim never moved this zone"
                          + " | mesh = total vertex weight the body/head mesh gives this zone's bones, 0 = moving them deforms nothing");
            if (c.DupeNames.Count > 0)
            {
                var dl = new System.Text.StringBuilder("  duplicated: ");
                foreach (var kv in c.DupeNames)
                {
                    if (dl.Length > 400) { dl.Append("..."); break; }
                    dl.Append(kv.Key).Append("x").Append(kv.Value).Append(' ');
                }
                sb.AppendLine(dl.ToString());
            }

            var weights = c.ComputeSkinWeights();

            for (int g = 0; g < Jiggle.GroupCount; g++)
            {
                int found = 0, foreign = 0, dead = 0, unskinned = 0, dup = 0;
                float zoneWeight = 0f;
                var weak = new System.Text.StringBuilder();
                string owners = "";
                var names = new System.Text.StringBuilder();
                var bones = c.Bones;
                for (int i = 0; i < bones.Count; i++)
                {
                    if ((int)bones[i].Group != g) continue;
                    found++;
                    if (bones[i].Bone == null) { dead++; continue; }
                    if (bones[i].ForeignDriven)
                    {
                        foreign++;
                        if (owners.Length == 0) owners = bones[i].ForeignReason ?? "another tool";
                    }
                    // A bone the flesh is not bound to can wobble all it likes -
                    // nothing on screen follows it. This is the difference a
                    // settings dump cannot show.
                    if (!c.DrivesSkin(bones[i].Bone)) unskinned++;
                    int dn;
                    if (c.DupeNames.TryGetValue(bones[i].Bone.name, out dn)) dup += dn;

                    float bw = bones[i].MeshWeight;
                    zoneWeight += bw;
                    // Rotational zones drive joints; the flesh hangs off their
                    // children, so a zero on the joint itself means nothing.
                    if (bw < 1f && !bones[i].Rotational && weak.Length < 120)
                        weak.Append(bones[i].Bone.name).Append(' ');
                    if (names.Length < 200)
                        names.Append(bones[i].Bone.name).Append(' ');
                }

                string state = !c.GroupOn[g] ? "OFF"
                    : found == 0 ? "NO BONES"
                    : foreign == found ? "all taken by " + owners
                    : foreign > 0 ? foreign + "/" + found + " taken by " + owners
                    : dead > 0 ? dead + " destroyed bones"
                    : unskinned == found ? "DRIVES NO FLESH"
                    : unskinned > 0 ? unskinned + "/" + found + " drive no flesh"
                    : dup > 0 ? "ok (" + dup + " dup names)"
                    : "ok";

                // The numbers matter as much as the bones: two characters with an
                // identical rig behave differently only because their per-zone
                // settings differ (older saved values, a preset, manual tuning).
                sb.AppendLine(string.Format(
                    "  {0,-9} {1,2}b {2,-26} W{3:0.00} E{4:0.00} D{5:0.00} S{6:0.00} G{7:0.00} XYZ {8:0.0}/{9:0.0}/{10:0.0} peak {11:0.0000} mesh {12,8:0.0}{13}",
                    ((JiggleGroup)g), found, state,
                    c.GroupAmp[g], c.GroupStiff[g], c.GroupDamp[g], c.GroupRigid[g], c.GroupGrav[g],
                    c.GroupAxisX[g], c.GroupAxisY[g], c.GroupAxisZ[g], c.GroupPeak[g],
                    zoneWeight, weak.Length > 0 ? "  NO WEIGHT: " + weak : ""));

                // A zone that deforms nothing is a dead end unless something
                // NEARBY does carry weight - so print the neighbourhood, not just
                // the verdict. That is the difference between "it is broken" and
                // "drive this bone instead".
                if (found > 0 && zoneWeight < 1f && g != (int)JiggleGroup.Hair
                    && g != (int)JiggleGroup.Clothes && g != (int)JiggleGroup.Pupil)
                {
                    for (int i = 0; i < bones.Count; i++)
                    {
                        if ((int)bones[i].Group != g || bones[i].Bone == null) continue;
                        var line = new System.Text.StringBuilder("      ");
                        line.Append(bones[i].Bone.name).Append(" -> ");
                        var t = bones[i].Bone.parent;
                        for (int up = 0; up < 3 && t != null; up++, t = t.parent)
                        {
                            float pw;
                            weights.TryGetValue(t, out pw);
                            line.Append(t.name).Append('(').Append(pw.ToString("0")).Append(") ");
                        }
                        line.Append(" | siblings: ");
                        var par = bones[i].Bone.parent;
                        if (par != null)
                            for (int s = 0; s < par.childCount && s < 8; s++)
                            {
                                var sib = par.GetChild(s);
                                float sw;
                                weights.TryGetValue(sib, out sw);
                                if (sw > 0f) line.Append(sib.name).Append('(').Append(sw.ToString("0")).Append(") ");
                            }
                        sb.AppendLine(line.ToString());
                    }
                }
            }
            BellyThighPhysicsPlugin.Report(sb.ToString());

            // Fresh window for the next export: peaks are meaningless if they
            // still carry a wobble from ten minutes ago.
            for (int g = 0; g < Jiggle.GroupCount; g++) c.GroupPeak[g] = 0f;
        }

        /// <summary>Number of bones this character handed over to other tools.</summary>
        internal static int CountForeign(BellyThighPhysicsController c)
        {
            int n = 0;
            var bones = c.Bones;
            for (int i = 0; i < bones.Count; i++)
                if (bones[i].ForeignDriven) n++;
            return n;
        }

        /// <summary>Take handed-over bones back (e.g. after removing a constraint
        /// or a Timeline track that used to drive them).</summary>
        internal static void ReclaimForeign(BellyThighPhysicsController c)
        {
            var bones = c.Bones;
            for (int i = 0; i < bones.Count; i++)
            {
                bones[i].ForeignDriven = false;
                bones[i].ForeignFrames = 0;
            }
        }
    }
}
