using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HS2Studio.SoftBody;
using UnityEngine;

namespace KK_BellyThighPhysics
{
    /// <summary>
    /// SoftBody's parameter model for the Jelly bone zones.
    ///
    /// Every Jelly zone of a character carries an <see cref="SbGroupSettings"/> -
    /// the very settings object SoftBody uses. Only the parameters that have a
    /// real meaning for a bone are used; the window's bone pages show exactly
    /// those (IejQuick.BoneKnobs). Nothing is a dead control.
    ///
    /// The motion of one bone, in character axes, relative to its animated pose:
    ///
    ///     x'' + 2 sigma x' + omega^2 K x = - Inertia (dv_target + 2 sigma v_target) + loads
    ///
    /// integrated with the implicit trapezoid scheme SoftBody uses
    /// (SbResponseMath.StepOscillator), which is stable at any frame time.
    /// With default settings this is EXACTLY the EverythingJelly spring
    /// (v += k(T-P)h; v *= exp(-c h)): omega^2 = k, 2 sigma = c, Inertia = 1.
    /// That is why EverythingJelly cards convert without changing how they look.
    ///
    /// Everything here is plain math on plain types: the main game runs this code
    /// too, so it must not touch anything Studio-only (SbChara and friends).
    /// </summary>
    internal static class JellyTissue
    {
        // ------------------------------------------------------------------
        // Zone bases (from EverythingJelly's own code defaults)
        // ------------------------------------------------------------------

        /// <summary>
        /// Natural frequency (Hz) of each zone at neutral settings - MeinaForge's
        /// range (its flesh sits at 2-3 Hz), not EverythingJelly's ~1 Hz, which
        /// is what makes EverythingJelly's zones look like they move through water. Indexed
        /// by JiggleGroup. EverythingJelly values still convert exactly: they simply
        /// sit lower on the Speed / Softness sliders.
        /// </summary>
        private static readonly float[] BaseHzTable =
        {
            2.4f, // Belly
            2.6f, // Thigh
            3.4f, // Cheek
            2.8f, // Biceps
            2.6f, // Pussy
            1.6f, // Hair
            4.0f, // Eyes
            2.4f, // Neck
            3.0f, // Calf
            3.6f, // Chin
            4.2f, // Brows
            4.0f, // Lips
            4.5f, // Nose
            2.8f, // Forearm
            3.0f, // Ears
            3.0f, // Pupil (no bones)
            1.8f, // Clothes
            2.6f, // Back
            2.0f, // Butt
            3.8f, // Mouth
            2.2f, // Breast
            1.8f, // Shoulder
            1.8f, // Hips
            2.2f, // Elbow
            2.4f, // Knee
            3.0f, // Fingers
            2.2f, // Pelvis
        };

        /// <summary>Damping ratio at neutral Bounce: flesh rings a few times,
        /// faces a little less, joints settle quickly.</summary>
        private static readonly float[] BaseZetaTable =
        {
            0.15f, 0.15f, 0.20f, 0.15f, 0.15f, 0.12f, 0.20f, 0.20f, 0.15f,
            0.20f, 0.20f, 0.20f, 0.20f, 0.15f, 0.20f, 0.20f, 0.12f, 0.15f,
            0.15f, 0.20f, 0.15f, 0.35f, 0.35f, 0.35f, 0.35f, 0.35f, 0.15f,
        };

        internal static float BaseHz(int g)
        {
            return BaseHzTable[Mathf.Clamp(g, 0, BaseHzTable.Length - 1)];
        }

        /// <summary>Decay rate (1/s) at neutral Bounce = zeta * omega.</summary>
        internal static float BaseSigma(int g)
        {
            return BaseZetaTable[Mathf.Clamp(g, 0, BaseZetaTable.Length - 1)] * 2f * Mathf.PI * BaseHz(g);
        }

        /// <summary>
        /// The most a zone's flesh may be displaced (metres at character scale
        /// 1), whatever the global "Max offset" says. Real soft tissue: a belly
        /// or butt moves 1.5-2 cm, a thigh or biceps about 1 cm, a lip or nose
        /// a few millimetres. Ceilings of 5-10 cm would let the deform bones
        /// drag whole body parts off the skeleton - the pelvis slides sideways
        /// and the legs lean.
        /// </summary>
        private static readonly float[] CapTable =
        {
            0.018f, // Belly
            0.012f, // Thigh
            0.004f, // Cheek
            0.009f, // Biceps
            0.007f, // Pussy
            0.060f, // Hair
            0.006f, // Eyes
            0.005f, // Neck
            0.009f, // Calf
            0.003f, // Chin
            0.0025f, // Brows
            0.0025f, // Lips
            0.0015f, // Nose
            0.006f, // Forearm
            0.004f, // Ears
            1.0f,   // Pupil (no bones)
            0.060f, // Clothes
            0.007f, // Back
            0.020f, // Butt
            0.0025f, // Mouth
            0.025f, // Breast
            0.006f, // Shoulder
            0.006f, // Hips
            0.005f, // Elbow
            0.005f, // Knee
            0.003f, // Fingers
            0.009f, // Pelvis
        };

        /// <summary>Internal mobility of the breast (see Profile).</summary>
        internal const float BreastMobility = 15f;

        /// <summary>Every flesh ceiling +20 % (the face less, the belly none):
        /// at the base ceiling the pelvis and back sit on it at every level, so
        /// a stronger level would show no more motion there. Strands
        /// (hair, clothes) and the pupil keep theirs.</summary>
        internal static float Cap(int g)
        {
            float cap = CapTable[Mathf.Clamp(g, 0, CapTable.Length - 1)];
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Hair: case JiggleGroup.Clothes: case JiggleGroup.Pupil:
                    return cap;
                case JiggleGroup.Belly:
                    // The base ceiling.
                    return cap;
                default:
                    // x1.2 of the base; the face 1.2 x 0.7 x 0.8 x 1.15, in step
                    // with its amount, so its cheeks do not sit on the ceiling
                    // on a run (its drawn share is OffsetDrawGain).
                    return IsFace(g) ? cap * 1.2f * 0.7f * 0.8f * 1.15f : cap * 1.2f;
            }
        }

        /// <summary>Largest swing of a joint, degrees. A joint that swings more
        /// stops reading as flesh and starts reading as a limb moving on its own.</summary>
        internal static float SwingCap(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Fingers: return 6f;
                case JiggleGroup.Elbow: return 3f;
                case JiggleGroup.Shoulder: return 2.5f;
                case JiggleGroup.Hips: return 2.5f;
                case JiggleGroup.Knee: return 4f; // ankles x1.6
                default: return 2f;
            }
        }

        private static readonly float[] _standardAmount = new float[Jiggle.GroupCount];

        /// <summary>The zone's motion amount at the Some level (cached).</summary>
        internal static float StandardAmount(int g)
        {
            if (g < 0 || g >= _standardAmount.Length) return 1f;
            if (_standardAmount[g] <= 0f)
                _standardAmount[g] = Mathf.Max(1e-3f, Profile(g, 1).MotionAmount / LevelStrength(g, 1));
            return _standardAmount[g];
        }

        /// <summary>
        /// Little moves 20 % more and Some and Many 50 % more than their base
        /// settings (L: Little takes the second column, Some and Many the
        /// third). The face and the pupils keep their strength.
        /// It is part of the level's amount, and StandardAmount is measured
        /// without it, so the zone's ceiling (ZoneDyn.CapMul) grows by the same
        /// factor - a zone on its ceiling shows the extra motion too.
        /// </summary>
        internal static float LevelStrength(int g, int level)
        {
            if (IsFace(g) || (JiggleGroup)g == JiggleGroup.Pupil) return 1f;
            return L(Mathf.Clamp(level, 0, 2), 1.2f, 1.5f);
        }

        /// <summary>Every zone starts at, and resets to, its standard: Many.
        /// The face and the pupil keep Some (their strength stays lower).</summary>
        internal static int StandardLevel(int g)
        {
            return IsFace(g) || (JiggleGroup)g == JiggleGroup.Pupil ? 1 : 2;
        }

        /// <summary>A zone saved at Little or Some (not tuned by hand)
        /// moves to the standard, Many. Face zones are left as they are.</summary>
        internal static bool UpgradeToStandard(int g, SbGroupSettings s)
        {
            if (s == null || StandardLevel(g) != 2) return false;
            int mask = LevelMask(g, s);
            if (mask == 0 || (mask & 4) != 0) return false;
            Copy(Profile(g, 2), s);
            return true;
        }

        /// <summary>A zone saved at Some or Many with the level's settings but
        /// without LevelStrength in the amount gets the level's full amount, so
        /// such a scene shows the level as it is. A zone tuned by hand stays as
        /// it is. True when it changed.</summary>
        internal static bool UpgradeLevel(int g, SbGroupSettings s)
        {
            if (s == null) return false;
            var cur = Write(s);
            for (int level = 1; level <= 2; level++)
            {
                float k = LevelStrength(g, level);
                if (k == 1f) continue;
                var p = Profile(g, level);
                float amount = p.MotionAmount;
                p.MotionAmount = Mathf.Clamp(amount / k, 0f, 6f);
                bool same = true;
                foreach (var kv in Write(p))
                {
                    object v;
                    if (!cur.TryGetValue(kv.Key, out v) || Mathf.Abs(Convert.ToSingle(v) - Convert.ToSingle(kv.Value)) > 0.002f)
                    {
                        same = false;
                        break;
                    }
                }
                if (same)
                {
                    s.MotionAmount = amount;
                    return true;
                }
            }
            return false;
        }

        /// <summary>Multiplier on the finished swing of a joint: hips 0.7 (a
        /// leg stands or kneels on its root; swung wider, the whole leg reads
        /// as swinging from the hip, the knee and the foot thrown about),
        /// shoulders 0.65 (it carries the whole arm), fingers x2 (short,
        /// quick bones lag little, and at x1 their sway does not show).
        /// Changing the amount and cap instead would not scale evenly: the
        /// lag grows faster than the amount.</summary>
        internal static float SwingDrawGain(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Hips: return 0.7f;
                case JiggleGroup.Shoulder: return 0.65f;
                case JiggleGroup.Fingers: return 2f;
                default: return 1f;
            }
        }

        /// <summary>Breast, thigh and butt have a physics style
        /// (HS2Studio.SoftBody.SbStyle: 0 Soft, 1 Standard, 2 Realistic).</summary>
        internal static bool HasStyle(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Breast: case JiggleGroup.Thigh: case JiggleGroup.Butt:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The zone's settings in a physics style: the
        /// standard, the style's tissue character, and its amplitude
        /// (SbStyle.Amplitude, the same as on the mesh) in the motion amount -
        /// the bone swing is linear in it.</summary>
        internal static SbGroupSettings StyleProfile(int g, int style)
        {
            var s = Profile(g, StandardLevel(g));
            style = SbStyle.Clamp(style);
            if (!HasStyle(g)) return s;
            bool breast = (JiggleGroup)g == JiggleGroup.Breast;
            // The breast's Standard has its own tissue character (below);
            // butt and thighs keep the bare standard.
            if (style == SbStyle.Standard && !breast) return s;
            s.MotionAmount = Mathf.Clamp(s.MotionAmount * SbStyle.Amplitude(style, breast), 0f, 6f);
            if (style == SbStyle.Soft)
            {
                switch ((JiggleGroup)g)
                {
                    case JiggleGroup.Breast:
                        // As on the mesh (SbRegions.Soft):
                        // soft and heavy on a loose root - about 0.75x the
                        // frequency, a swing rings out about 1.4x as long, big
                        // swings unbraked, its bones wobble apart.
                        s.JointPhysicsSoftness = Mathf.Clamp(s.JointPhysicsSoftness + 10f, 0f, 100f);
                        s.QuicknessOffset = Mathf.Clamp(s.QuicknessOffset - 0.25f, -1f, 1f);
                        s.MassOffset = Mathf.Clamp(s.MassOffset + 0.6f, -2f, 4f);
                        s.Bounce = Mathf.Clamp01(s.Bounce + 0.08f);
                        s.LargeMotionDamping = 0f;
                        s.InternalMobility = 50f;
                        s.RootFirmness = 0f;
                        s.ReboundAmount = Mathf.Clamp(s.ReboundAmount * 1.15f, 0f, 2f);
                        break;
                    case JiggleGroup.Butt:
                        s.InternalMobility = Mathf.Max(s.InternalMobility, 98f);
                        s.Bounce = Mathf.Clamp01(s.Bounce - 0.06f);
                        s.LargeMotionDamping = Mathf.Clamp(s.LargeMotionDamping + 0.2f, 0f, 3f);
                        break;
                    default:
                        s.JointPhysicsSoftness = Mathf.Clamp(s.JointPhysicsSoftness + 8f, 0f, 100f);
                        s.Bounce = Mathf.Clamp01(s.Bounce - 0.05f);
                        break;
                }
                return s;
            }
            if (!breast)
            {
                // Realistic butt and thighs: firm, settle in a few swings.
                s.TissueImpact = s.TissueImpact * 0.6f;
                s.Bounce = Mathf.Clamp01(s.Bounce - 0.08f);
                s.LargeMotionDamping = Mathf.Clamp(s.LargeMotionDamping + 0.3f, 0f, 3f);
                return s;
            }
            if (style == SbStyle.Standard)
            {
                // As on the mesh (SbRegions.StandardBreast): the heavy swing
                // of Soft, a little less of it, its bones moving as one piece -
                // about 0.85x the frequency, a swing rings a little longer than
                // the bare standard's, big swings braked a little.
                s.JointPhysicsSoftness = Mathf.Clamp(s.JointPhysicsSoftness + 4f, 0f, 100f);
                s.QuicknessOffset = Mathf.Clamp(s.QuicknessOffset - 0.15f, -1f, 1f);
                s.MassOffset = Mathf.Clamp(s.MassOffset + 0.4f, -2f, 4f);
                s.Bounce = Mathf.Clamp01(s.Bounce + 0.04f);
                s.LargeMotionDamping = Mathf.Clamp(s.LargeMotionDamping + 0.1f, 0f, 3f);
                s.TissueImpact = s.TissueImpact * 0.8f;
                s.ReboundAmount = Mathf.Clamp(s.ReboundAmount * 1.05f, 0f, 2f);
                s.ForwardCompliance = Mathf.Clamp(s.ForwardCompliance - 5f, 0f, 100f);
                return s;
            }
            // As on the mesh (SbRegions.Realistic): the strong
            // one - heavy, quicker to answer than the standard, swings
            // furthest (amplitude 1.6), big swings unbraked, a hard turn at
            // the ends on a firmer root, settles in one or two swings.
            s.JointPhysicsSoftness = Mathf.Clamp(s.JointPhysicsSoftness + 6f, 0f, 100f);
            s.QuicknessOffset = Mathf.Clamp(s.QuicknessOffset + 0.15f, -1f, 1f);
            s.MassOffset = Mathf.Clamp(s.MassOffset + 0.8f, -2f, 4f);
            s.Bounce = Mathf.Clamp01(s.Bounce - 0.12f);
            s.LargeMotionDamping = 0f;
            s.RootFirmness = Mathf.Clamp01(s.RootFirmness + 0.25f);
            s.TissueImpact = s.TissueImpact * 1.2f;
            s.ReboundAmount = Mathf.Clamp(s.ReboundAmount * 1.25f, 0f, 2f);
            return s;
        }

        /// <summary>Two zone settings are the same (the window's "standard" check).</summary>
        internal static bool SameSettings(SbGroupSettings a, SbGroupSettings b)
        {
            if (a == null || b == null) return false;
            var x = Write(a);
            var y = Write(b);
            foreach (var kv in x)
            {
                object v;
                if (!y.TryGetValue(kv.Key, out v) || Mathf.Abs(Convert.ToSingle(v) - Convert.ToSingle(kv.Value)) > 0.002f)
                    return false;
            }
            return true;
        }

        /// <summary>What a zone's strength of 100 % stands for, on top of
        /// its settings: the face three times its drawn share, the eyes
        /// twice. It scales the motion and its ceiling together, as the
        /// strength slider does - at the share alone a cheek's ceiling is
        /// under a millimetre (a brow's half of one), and the face reads as
        /// still next to a body whose flesh moves a centimetre.</summary>
        internal static float StandardStrength(int g)
        {
            if ((JiggleGroup)g == JiggleGroup.Eyes) return 2f;
            return IsFace(g) ? 3f : 1f;
        }

        /// <summary>Share of a flesh zone's finished offset that is drawn
        /// - exact, unlike scaling its amount and ceiling, which
        /// compound.</summary>
        internal static float OffsetDrawGain(int g)
        {
            // The face: 0.275 (a quarter and a tenth of it again, set by
            // eye); the lips (mouth corners and lip edges) twice that - at
            // the face's share they would not show.
            if ((JiggleGroup)g == JiggleGroup.Lips) return 0.55f;
            if (IsFace(g)) return 0.275f;
            // Belly (the navel bone): drawn in full.
            if ((JiggleGroup)g == JiggleGroup.Belly) return 1f;
            // Neck: 60 % less.
            if ((JiggleGroup)g == JiggleGroup.Neck) return 0.4f;
            // Breast: 0.288 of its spring.
            if ((JiggleGroup)g == JiggleGroup.Breast) return 0.288f;
            // Thigh: 1.56, so the motion keeps its punch.
            if ((JiggleGroup)g == JiggleGroup.Thigh) return 1.56f;
            // Pelvis (the lower belly as it reads on screen): 0.6 - at a third,
            // with its short ring, it hardly moves at all. Back: 0.433 (a
            // third reads too still next to the belly and the pelvis).
            if ((JiggleGroup)g == JiggleGroup.Pelvis) return 0.6f;
            if ((JiggleGroup)g == JiggleGroup.Back) return 1.3f / 3f;
            // Shoulder flesh (cf_s_shoulder02): half, like its joint swing.
            if ((JiggleGroup)g == JiggleGroup.Shoulder) return 0.5f;
            return 1f;
        }

        /// <summary>Extra share of the drawn up/down motion: the
        /// belly another 20 % less up and down.</summary>
        internal static float VerticalDrawGain(int g)
        {
            return (JiggleGroup)g == JiggleGroup.Belly ? 0.8f : 1f;
        }

        /// <summary>Extra share of the drawn forward/back motion: the
        /// belly's forward/back 20 % less on top; the thigh's forward/back
        /// (where the face looks in the T-pose) 35 % less, as on the
        /// mesh.</summary>
        internal static float ForwardDrawGain(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Belly: return 0.8f;
                case JiggleGroup.Thigh: return 0.65f;
                default: return 1f;
            }
        }

        /// <summary>Extra share of the drawn sideways motion: the breast
        /// swings side to side the most - 60 % less on top of its draw gain, so
        /// sideways it moves 0.4x as far as up/down and forward.
        /// Exact on the finished offset, so the nipple (carried from the tip's
        /// drawn offset) moves with it. The thigh sideways 20 % more, as on
        /// the mesh (SbLowerTissue.ThighPushLateral).</summary>
        internal static float SideDrawGain(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Breast: return 0.4f;
                case JiggleGroup.Thigh: return 1.2f;
                default: return 1f;
            }
        }

        /// <summary>How far past its ceiling a zone's drawn offset may reach
        /// (the bone engine's drawn limit = ceiling x this, never above the
        /// bone's hard limit). The thigh 30 %, with its top rounded off
        /// softly: its draw gains (x1.56, sideways x1.2 on top) would
        /// otherwise carry the upper thigh about twice its ceiling, and the
        /// thigh sheared against the hip and the knee and broke there.
        /// Every other zone is drawn at or below 1x and stays at its
        /// ceiling.</summary>
        internal static float DrawnCeiling(int g)
        {
            return (JiggleGroup)g == JiggleGroup.Thigh ? 1.3f : 1f;
        }

        /// <summary>Sideways share of the drawn offset. The middle of the torso
        /// carries the skeleton's line: a pelvis or spine ring shifted sideways is
        /// the whole body bending, not flesh moving - so it barely does.</summary>
        internal static float LateralScale(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Pelvis: case JiggleGroup.Belly: case JiggleGroup.Back:
                case JiggleGroup.Pussy: case JiggleGroup.Neck:
                    return 0.25f;
                default:
                    return 1f;
            }
        }

        /// <summary>Limb segments: the bone stays straight and the flesh around
        /// it moves as one piece (one offset for every deform bone of the
        /// segment on that side) - no arcs, no snakes.</summary>
        internal static bool IsRigidLimb(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Thigh: case JiggleGroup.Calf:
                case JiggleGroup.Biceps: case JiggleGroup.Forearm:
                case JiggleGroup.Back: case JiggleGroup.Pelvis:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Flesh zones that take contact on their skin (bone engine).</summary>
        internal static bool IsContactZone(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Belly: case JiggleGroup.Pelvis: case JiggleGroup.Back:
                case JiggleGroup.Butt: case JiggleGroup.Breast: case JiggleGroup.Thigh:
                case JiggleGroup.Calf: case JiggleGroup.Biceps: case JiggleGroup.Forearm:
                case JiggleGroup.Pussy: case JiggleGroup.Hips:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Hinges: no sideways swing at all.</summary>
        internal static bool IsHinge(int g)
        {
            return (JiggleGroup)g == JiggleGroup.Knee;
        }

        // ------------------------------------------------------------------
        // Settings objects
        // ------------------------------------------------------------------

        /// <summary>Settings that reproduce the zone's code default motion. Every
        /// parameter sits at its neutral point (no effect), except where the
        /// zone's own numbers go.</summary>
        internal static SbGroupSettings Neutral()
        {
            var s = new SbGroupSettings();
            s.Enabled = true;
            s.JointPhysicsSoftness = 50f;
            s.QuicknessOffset = 0f;
            s.MassOffset = 0f;
            s.MotionAmount = 1f;
            s.RootFirmness = 0f;
            s.ResponseSharpness = 50f;
            s.InertiaTransfer = 1f;
            s.Bounce = 0.5f;
            s.ReboundAmount = 1f;
            s.LargeMotionDamping = 0f;
            s.ReboundProfileEnabled = true;
            s.ReboundRoot = s.ReboundQuarter = s.ReboundMiddle = s.ReboundOuter = s.ReboundTip = 1f;
            s.VerticalCompliance = 50f;
            s.HorizontalCompliance = 50f;
            s.ForwardCompliance = 50f;
            s.InternalMobility = 100f;
            s.MaterialVariation = 0f;
            s.LocalViscoelasticity = 0f;
            s.MotionProfileEnabled = true;
            s.MotionRoot = s.MotionQuarter = s.MotionMiddle = s.MotionOuter = s.MotionTip = 1f;
            s.FollowingRoot = s.FollowingQuarter = s.FollowingMiddle = s.FollowingOuter = s.FollowingTip = 1f;
            s.PoseGravityUpright = 0f;
            s.PoseGravityInverted = 0f;
            s.PoseGravityForward = 0f;
            s.PoseGravityBack = 0f;
            s.PoseGravitySide = 0f;
            s.ContourEnabled = false;
            s.TipRounding = 0f;
            s.TipRoundingWidth = 45f;
            s.TissueSmooth = 0f;
            s.TissueImpact = 0f;
            s.TissueBrace = 0f;
            // Classic Jelly: the flesh is dragged by the body's own speed.
            s.TissueViscosity = 100f;
            return s;
        }

        /// <summary>
        /// Old EverythingJelly zone values (spring constants) -> this model.
        /// Converted one to one they gave the zone full drag on a massless
        /// spring at the slowest speed: the flesh is dragged by the body's
        /// speed, sits displaced at its ceiling and its wobble is scaled away
        /// under it - a belly that stands still (seen on a card saved by the
        /// older plugin). The zone gets its standard; the old amount is kept
        /// as a share of the old default amount.
        /// </summary>
        internal static SbGroupSettings FromLegacy(int g, float weight, float rigid)
        {
            var s = Clone(BellyThighPhysicsPlugin.ZoneDefault(g));
            float def = (float)BellyThighPhysicsPlugin.Groups[g].Weight.DefaultValue;
            float share = def > 1e-4f ? weight * (1f - Mathf.Clamp01(rigid)) / def : 1f;
            s.MotionAmount = Mathf.Clamp(s.MotionAmount * Mathf.Clamp(share, 0f, 3f), 0f, 6f);
            return s;
        }

        internal static bool IsFace(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Cheek: case JiggleGroup.Eyes: case JiggleGroup.Chin:
                case JiggleGroup.Brows: case JiggleGroup.Lips: case JiggleGroup.Nose:
                case JiggleGroup.Ears: case JiggleGroup.Mouth:
                    return true;
                default:
                    return false;
            }
        }

        internal static bool IsJoint(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Shoulder: case JiggleGroup.Hips: case JiggleGroup.Elbow:
                case JiggleGroup.Knee: case JiggleGroup.Fingers:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Picks a level's value: Little takes the first, Some and Many
        /// the second (Many adds ManyMore on top, same timing).</summary>
        private static float L(int level, float little, float more)
        {
            return level <= 0 ? little : more;
        }

        /// <summary>Many = Some with this much more motion and ceiling. Joints
        /// get less: their swing grows faster than the amount (x1.3 gives +70 %).</summary>
        internal const float ManyMore = 1.5f;
        internal const float ManyMoreJoint = 1.15f;

        /// <summary>Many's extra for a zone (the neck and the eyes stay at
        /// their Some strength).</summary>
        private static float ManyGain(int g, bool joint)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Neck: case JiggleGroup.Eyes: return 1f;
            }
            return joint ? ManyMoreJoint : ManyMore;
        }

        /// <summary>
        /// The zone at one of the three built-in levels, in the spirit of
        /// MeinaForge's own defaults: soft, slow, long-settling, slightly
        /// overshooting flesh that shifts with the pose. The window has no
        /// presets: every zone uses its StandardLevel (Many; the
        /// face and pupil Some). Built from the zone's own base (its code
        /// defaults), so every zone keeps its character - a nose stays a nose.
        /// Face zones get less pose shift, limb joints none (a joint that sags
        /// reads as a broken limb) and a shorter aftershock.
        /// </summary>
        internal static SbGroupSettings Profile(int g, int level)
        {
            level = Mathf.Clamp(level, 0, 2);
            var gs = BellyThighPhysicsPlugin.Groups[g];
            bool face = IsFace(g);
            bool joint = IsJoint(g);
            bool strands = (JiggleGroup)g == JiggleGroup.Hair || (JiggleGroup)g == JiggleGroup.Clothes;
            var s = Neutral();

            // MeinaForge feel: driven by the body's accelerations (starts, stops,
            // steps), not dragged by its speed; 2-4 Hz; light damping, so it
            // bounces a few times. Sliders sit at their neutral points for Some.
            float classAmount = joint ? 0.5f : 0.6f;
            // x1.2 on every level; the belly at the base amount; the face at
            // 1.2 x 0.7 x 0.8 x 1.38 (of which OffsetDrawGain is drawn);
            // breasts on bones at 1.2 x 0.7 x 0.8 x 0.7 x 0.7. (Hips get 0.7,
            // shoulders 0.65 of the drawn swing: SwingDrawGain.)
            float boost = (JiggleGroup)g == JiggleGroup.Belly ? 1f
                : (JiggleGroup)g == JiggleGroup.Breast ? 1.2f * 0.7f * 0.8f * 0.7f * 0.7f
                : face ? 1.2f * 0.7f * 0.8f * 1.38f
                : 1.2f;
            s.MotionAmount = Mathf.Clamp((float)gs.Weight.DefaultValue * classAmount * boost * L(level, 1.45f, 1.9f)
                * (level >= 2 ? ManyGain(g, joint) : 1f) * LevelStrength(g, level), 0f, 6f);
            s.JointPhysicsSoftness = L(level, 64f, 72f);
            s.QuicknessOffset = 0f;
            s.MassOffset = L(level, 0.4f, 0.6f);
            // Legs and breasts heavier (slower, more mass), the torso
            // flesh around them lighter on its feet. The belly stays as it is.
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Thigh: case JiggleGroup.Calf: case JiggleGroup.Breast:
                    s.QuicknessOffset = Mathf.Clamp(s.QuicknessOffset - 0.3f, -1f, 1f);
                    s.MassOffset = Mathf.Clamp(s.MassOffset + 0.4f, -2f, 4f);
                    break;
                case JiggleGroup.Pelvis: case JiggleGroup.Back:
                case JiggleGroup.Neck: case JiggleGroup.Pussy:
                    s.QuicknessOffset = Mathf.Clamp(s.QuicknessOffset + 0.3f, -1f, 1f);
                    s.MassOffset = Mathf.Clamp(s.MassOffset - 0.3f, -2f, 4f);
                    break;
            }
            s.ResponseSharpness = 50f;
            s.InertiaTransfer = 1f;
            s.TissueViscosity = joint ? L(level, 12f, 9f) : L(level, 3f, 2f);
            s.Bounce = joint ? L(level, 0.55f, 0.6f) : L(level, 0.68f, 0.74f);
            s.ReboundAmount = L(level, 1.3f, 1.4f);
            s.LargeMotionDamping = joint ? L(level, 0.7f, 0.6f) : L(level, 0.25f, 0.18f);
            float comp = L(level, 60f, 63f);
            s.VerticalCompliance = joint ? 50f : comp;
            s.HorizontalCompliance = joint ? 40f : comp;
            // Forward/back stiffer than the rest: it is the direction the body
            // moves in most, and a belly thrown back and forth reads as jumps.
            s.ForwardCompliance = joint ? 50f : L(level, 50f, 52f);
            if ((JiggleGroup)g == JiggleGroup.Thigh)
            {
                // Thighs: less forward/back, more sideways.
                s.ForwardCompliance -= 6f;
                s.HorizontalCompliance += 6f;
            }
            s.InternalMobility = L(level, 96f, 98f);
            // The breast moves as ONE piece. Each of its four deform bones
            // has its own spring; at 92-98 % internal mobility they would swing on
            // their own and bend the breast like spaghetti - the base ahead of the tip,
            // the tip trailing. At 15 % every bone follows its side's mean motion
            // with its own share (0.15 / 0.35 / 0.7 / 1, the tip most), all in
            // phase, so a long (melon) breast bends as one body too.
            if ((JiggleGroup)g == JiggleGroup.Breast) s.InternalMobility = BreastMobility;
            s.MaterialVariation = L(level, 45f, 50f);
            s.LocalViscoelasticity = L(level, 5f, 4f);
            s.RootFirmness = L(level, 0.2f, 0.15f);
            s.ContourEnabled = true;
            s.TipRounding = L(level, 15f, 12f);
            s.TipRoundingWidth = 45f;
            s.TissueSmooth = L(level, 35f, 30f);
            s.TissueImpact = face || joint || strands ? 0f : L(level, 0.6f, 0.8f);
            s.TissueBrace = L(level, 8f, 5f);

            float pose = joint ? 0f : face ? 0.5f : strands ? 0.6f : 1f;
            s.PoseGravityUpright = L(level, 0.4f, 0.45f) * pose;
            float shift = L(level, 0.85f, 0.95f) * pose;
            s.PoseGravityInverted = shift;
            s.PoseGravityForward = shift;
            s.PoseGravityBack = shift;
            s.PoseGravitySide = shift;

            s.MotionProfileEnabled = true;
            s.MotionRoot = L(level, 0.8f, 0.78f);
            s.MotionQuarter = 0.95f;
            s.MotionMiddle = L(level, 1.08f, 1.1f);
            s.MotionOuter = L(level, 1.2f, 1.25f);
            s.MotionTip = L(level, 1.3f, 1.38f);
            s.FollowingRoot = 1f;
            s.FollowingQuarter = L(level, 1.02f, 1.03f);
            s.FollowingMiddle = L(level, 1.06f, 1.08f);
            s.FollowingOuter = L(level, 1.12f, 1.15f);
            s.FollowingTip = L(level, 1.18f, 1.22f);
            s.ReboundProfileEnabled = true;
            s.ReboundRoot = 0.9f;
            s.ReboundQuarter = 1f;
            s.ReboundMiddle = L(level, 1.08f, 1.1f);
            s.ReboundOuter = L(level, 1.15f, 1.2f);
            s.ReboundTip = L(level, 1.2f, 1.26f);

            // The torso flesh settles like the rest. Bounce sets the decay
            // directly (32^(0.5 - bounce)): at 0.74 the pelvis (what the user
            // sees as the belly), the back and the neck would ring about 3x
            // longer than at 0.42 and keep moving long after the body stopped.
            // Same strength, a shorter ring. The eyes too: at the face's bounce
            // they trembled long after the head stopped, and the pupils pulse
            // with them.
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Pelvis: case JiggleGroup.Back: case JiggleGroup.Neck:
                case JiggleGroup.Belly: case JiggleGroup.Pussy: case JiggleGroup.Eyes:
                    // A short aftershock: pelvis and back 0.36, eyes 0.45, the others 0.42.
                    s.Bounce = Mathf.Min(s.Bounce,
                        (JiggleGroup)g == JiggleGroup.Pelvis || (JiggleGroup)g == JiggleGroup.Back ? 0.36f
                        : (JiggleGroup)g == JiggleGroup.Eyes ? 0.45f : 0.42f);
                    s.ReboundAmount = Mathf.Clamp(s.ReboundAmount * 0.7f, 0f, 2f);
                    s.LargeMotionDamping = Mathf.Clamp(s.LargeMotionDamping + 0.5f, 0f, 3f);
                    break;
            }
            return s;
        }

        /// <summary>The pupil's Jelly and Squeeze by (0 lag, 1 speed) on every
        /// level - part of its standard like squeeze and bulge.</summary>
        internal const float PupilJellyStandard = 0.6f;
        internal const float PupilSqueezeByStandard = 0f;

        /// <summary>Pupil size effects at a level (squeeze, bulge).</summary>
        internal static void PupilProfile(int level, out float squeeze, out float bulge)
        {
            // Squeeze along the eyes' way and bulge across it. Many gets x1.5
            // as for the other zones, so the pupil's Some and Many stay apart.
            squeeze = L(level, 1f, 1.3f) * (level >= 2 ? ManyMore : 1f);
            bulge = L(level, 0.5f, 0.6f) * (level >= 2 ? ManyMore : 1f);
        }

        private static readonly Dictionary<string, object>[] _levelCache = new Dictionary<string, object>[Jiggle.GroupCount * 3];

        /// <summary>Every built-in level these settings match, as bits (1 =
        /// Little, 2 = Some, 4 = Many). The neck and the eyes are the same at
        /// Some and Many, so they match both - the caller picks the
        /// one the rest of the character is at (the first match alone would
        /// read a Many character as custom).</summary>
        internal static int LevelMask(int g, SbGroupSettings s)
        {
            if (s == null) return 0;
            int mask = 0;
            var cur = Write(s);
            for (int level = 0; level < 3; level++)
            {
                // Profiles depend only on the zones' code defaults - built once.
                int key = g * 3 + level;
                var p = _levelCache[key];
                if (p == null) p = _levelCache[key] = Write(Profile(g, level));
                bool same = true;
                foreach (var kv in p)
                {
                    object v;
                    if (!cur.TryGetValue(kv.Key, out v)
                        || Mathf.Abs(Convert.ToSingle(v) - Convert.ToSingle(kv.Value)) > 0.002f)
                    {
                        same = false;
                        break;
                    }
                }
                if (same) mask |= 1 << level;
            }
            return mask;
        }

        /// <summary>Self-test: read / write one tissue value by its text key
        /// ("soft", "speed", "amount", ...). False when the key is unknown.</summary>
        internal static bool GetField(SbGroupSettings s, string key, out float value)
        {
            for (int i = 0; i < Fields.Length; i++)
                if (Fields[i].Key == key) { value = Fields[i].Get(s); return true; }
            value = 0f;
            return false;
        }

        internal static bool SetField(SbGroupSettings s, string key, float value)
        {
            for (int i = 0; i < Fields.Length; i++)
                if (Fields[i].Key == key) { Fields[i].Set(s, Mathf.Clamp(value, Fields[i].Min, Fields[i].Max)); return true; }
            return false;
        }

        internal static void Copy(SbGroupSettings from, SbGroupSettings to)
        {
            var d = Write(from);
            Read(d, to);
            to.Enabled = from.Enabled;
        }

        internal static SbGroupSettings Clone(SbGroupSettings from)
        {
            var s = Neutral();
            Copy(from, s);
            return s;
        }

        // ------------------------------------------------------------------
        // Serialization (character / scene data, presets, config defaults)
        // ------------------------------------------------------------------

        private sealed class Field
        {
            public string Key;
            public float Min, Max;
            public Func<SbGroupSettings, float> Get;
            public Action<SbGroupSettings, float> Set;
        }

        private static Field F(string key, float min, float max, Func<SbGroupSettings, float> get, Action<SbGroupSettings, float> set)
        {
            return new Field { Key = key, Min = min, Max = max, Get = get, Set = set };
        }

        private static float B(bool v) { return v ? 1f : 0f; }

        /// <summary>Every field the Jelly model uses. Short stable keys - this is
        /// the on-disk format, never rename a key.</summary>
        private static readonly Field[] Fields =
        {
            F("soft", 0f, 100f, s => s.JointPhysicsSoftness, (s, v) => s.JointPhysicsSoftness = v),
            F("speed", -1f, 1f, s => s.QuicknessOffset, (s, v) => s.QuicknessOffset = v),
            F("mass", -2f, 4f, s => s.MassOffset, (s, v) => s.MassOffset = v),
            F("amount", 0f, 6f, s => s.MotionAmount, (s, v) => s.MotionAmount = v),
            F("root", 0f, 1f, s => s.RootFirmness, (s, v) => s.RootFirmness = v),
            F("follow", 0f, 100f, s => s.ResponseSharpness, (s, v) => s.ResponseSharpness = v),
            F("inertia", 0.25f, 4f, s => s.InertiaTransfer, (s, v) => s.InertiaTransfer = v),
            F("bounce", 0f, 1f, s => s.Bounce, (s, v) => s.Bounce = v),
            F("rebound", 0f, 2f, s => s.ReboundAmount, (s, v) => s.ReboundAmount = v),
            F("largeDamp", 0f, 3f, s => s.LargeMotionDamping, (s, v) => s.LargeMotionDamping = v),
            F("rbOn", 0f, 1f, s => B(s.ReboundProfileEnabled), (s, v) => s.ReboundProfileEnabled = v > 0.5f),
            F("rb0", 0f, 1.5f, s => s.ReboundRoot, (s, v) => s.ReboundRoot = v),
            F("rb1", 0f, 1.5f, s => s.ReboundQuarter, (s, v) => s.ReboundQuarter = v),
            F("rb2", 0f, 1.5f, s => s.ReboundMiddle, (s, v) => s.ReboundMiddle = v),
            F("rb3", 0f, 1.5f, s => s.ReboundOuter, (s, v) => s.ReboundOuter = v),
            F("rb4", 0f, 1.5f, s => s.ReboundTip, (s, v) => s.ReboundTip = v),
            F("vert", 0f, 100f, s => s.VerticalCompliance, (s, v) => s.VerticalCompliance = v),
            F("horiz", 0f, 100f, s => s.HorizontalCompliance, (s, v) => s.HorizontalCompliance = v),
            F("fwd", 0f, 100f, s => s.ForwardCompliance, (s, v) => s.ForwardCompliance = v),
            F("mobility", 0f, 100f, s => s.InternalMobility, (s, v) => s.InternalMobility = v),
            F("material", 0f, 100f, s => s.MaterialVariation, (s, v) => s.MaterialVariation = v),
            F("visco", 0f, 100f, s => s.LocalViscoelasticity, (s, v) => s.LocalViscoelasticity = v),
            F("mpOn", 0f, 1f, s => B(s.MotionProfileEnabled), (s, v) => s.MotionProfileEnabled = v > 0.5f),
            F("m0", 0f, 2f, s => s.MotionRoot, (s, v) => s.MotionRoot = v),
            F("m1", 0f, 2f, s => s.MotionQuarter, (s, v) => s.MotionQuarter = v),
            F("m2", 0f, 2f, s => s.MotionMiddle, (s, v) => s.MotionMiddle = v),
            F("m3", 0f, 2f, s => s.MotionOuter, (s, v) => s.MotionOuter = v),
            F("m4", 0f, 2f, s => s.MotionTip, (s, v) => s.MotionTip = v),
            F("f0", 0.5f, 2f, s => s.FollowingRoot, (s, v) => s.FollowingRoot = v),
            F("f1", 0.5f, 2f, s => s.FollowingQuarter, (s, v) => s.FollowingQuarter = v),
            F("f2", 0.5f, 2f, s => s.FollowingMiddle, (s, v) => s.FollowingMiddle = v),
            F("f3", 0.5f, 2f, s => s.FollowingOuter, (s, v) => s.FollowingOuter = v),
            F("f4", 0.5f, 2f, s => s.FollowingTip, (s, v) => s.FollowingTip = v),
            F("pgU", 0f, 6f, s => s.PoseGravityUpright, (s, v) => s.PoseGravityUpright = v),
            F("pgI", 0f, 6f, s => s.PoseGravityInverted, (s, v) => s.PoseGravityInverted = v),
            F("pgF", 0f, 6f, s => s.PoseGravityForward, (s, v) => s.PoseGravityForward = v),
            F("pgB", 0f, 6f, s => s.PoseGravityBack, (s, v) => s.PoseGravityBack = v),
            F("pgS", 0f, 6f, s => s.PoseGravitySide, (s, v) => s.PoseGravitySide = v),
            F("contour", 0f, 1f, s => B(s.ContourEnabled), (s, v) => s.ContourEnabled = v > 0.5f),
            F("tip", 0f, 100f, s => s.TipRounding, (s, v) => s.TipRounding = v),
            F("tipW", 0f, 100f, s => s.TipRoundingWidth, (s, v) => s.TipRoundingWidth = v),
            F("smooth", 0f, 100f, s => s.TissueSmooth, (s, v) => s.TissueSmooth = v),
            F("impact", 0f, 3f, s => s.TissueImpact, (s, v) => s.TissueImpact = v),
            F("brace", 0f, 100f, s => s.TissueBrace, (s, v) => s.TissueBrace = v),
            F("drag", 0f, 100f, s => s.TissueViscosity, (s, v) => s.TissueViscosity = v),
            F("stop", 0f, 100f, s => s.HingeStop, (s, v) => s.HingeStop = v),
        };

        internal static Dictionary<string, object> Write(SbGroupSettings s)
        {
            var d = new Dictionary<string, object>(StringComparer.Ordinal);
            for (int i = 0; i < Fields.Length; i++)
                d[Fields[i].Key] = Fields[i].Get(s);
            return d;
        }

        /// <summary>Reads what is there; missing keys keep their current value.
        /// Values are clamped - a hand-edited or foreign file cannot push the
        /// solver out of its range.</summary>
        internal static void Read(IDictionary d, SbGroupSettings s)
        {
            if (d == null) return;
            for (int i = 0; i < Fields.Length; i++)
            {
                var f = Fields[i];
                if (!d.Contains(f.Key)) continue;
                try
                {
                    float v = Convert.ToSingle(d[f.Key], CultureInfo.InvariantCulture);
                    if (float.IsNaN(v) || float.IsInfinity(v)) continue;
                    f.Set(s, Mathf.Clamp(v, f.Min, f.Max));
                }
                catch { }
            }
        }

        /// <summary>One line, "key=value;key=value" - config defaults and preset files.</summary>
        internal static string ToText(SbGroupSettings s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < Fields.Length; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(Fields[i].Key).Append('=')
                  .Append(Fields[i].Get(s).ToString("R", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        internal static bool FromText(string text, SbGroupSettings s)
        {
            if (string.IsNullOrEmpty(text)) return false;
            var d = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                float v;
                if (float.TryParse(part.Substring(eq + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                    d[part.Substring(0, eq).Trim()] = v;
            }
            if (d.Count == 0) return false;
            Read(d, s);
            return true;
        }

        // ------------------------------------------------------------------
        // Per-frame zone parameters
        // ------------------------------------------------------------------

        /// <summary>Everything the solver needs for one zone this frame,
        /// computed once per zone (not per bone).</summary>
        internal struct ZoneDyn
        {
            public bool Valid;
            public float Omega;       // rad/s at neutral axis, before per-bone factors
            public float Sigma;       // decay rate, 1/s
            public float Amount;      // output gain
            public float Inertia;     // input scale
            public float KX, KY, KZ;  // per-axis stiffness factors, character axes
            public float RootKX, RootKY, RootKZ;  // their square roots (the frequency factors)
            public float Rebound;     // 0..2, 1 = neutral
            public float LargeDamp;   // 0..3
            public float Coherence;   // 0 = bones independent, 1 = move as one
            public float MatVar;      // 0..1 root-tip stiffness spread
            public float LocalVisc;   // 0..1
            public float RootFirm;    // 0..1
            public bool MotionProfile;
            public bool ReboundProfile;
            public float SmoothTau;   // s
            public float Impact;      // 0..3
            public float Brace;       // 0..1
            public Vector3 PoseShift; // static shift in units of the zone limit, character axes
            public bool Contour;
            public float TipRound;    // 0..1
            public float TipWidth;    // 0..1
            /// <summary>Ceiling multiplier: the zone's amount over the Some
            /// level's, 1..2 (Many moves more AND reaches further).</summary>
            public float CapMul;
            public float BraceLevel;  // smoothed motion intensity 0..1
            public float Drag;        // 0 = inertia only (SoftBody), 1 = classic Jelly drag
            public bool Rigid;        // limb segment: one offset per side
            public bool LockX;        // hinge: no sideways motion
            public SbGroupSettings S;
        }

        /// <summary>Exact numbers behind the readout pills of the zone page.</summary>
        internal static void Readout(int g, SbGroupSettings s, out float hz, out float zeta, out float settle)
        {
            float omega = OmegaOf(g, s);
            float sigma = SigmaOf(g, s);
            hz = omega / (2f * Mathf.PI);
            zeta = sigma / Mathf.Max(1e-4f, omega);
            settle = 4.6f / Mathf.Max(1e-3f, sigma);
        }

        private static float MassFactor(SbGroupSettings s)
        {
            return Mathf.Pow(2f, Mathf.Clamp(s.MassOffset, -2f, 4f) * 0.5f);
        }

        internal static float OmegaOf(int g, SbGroupSettings s)
        {
            float soft = Mathf.Clamp01(s.JointPhysicsSoftness / 100f);
            float f = BaseHz(g)
                      * Mathf.Exp(0.85f * (0.5f - soft))
                      * Mathf.Pow(2f, 0.5f * Mathf.Clamp(s.QuicknessOffset, -1f, 1f))
                      / Mathf.Sqrt(MassFactor(s))
                      * Mathf.Pow(4f, (Mathf.Clamp(s.ResponseSharpness, 0f, 100f) - 50f) / 100f);
            return Mathf.Clamp(f, 0.1f, 12f) * 2f * Mathf.PI;
        }

        internal static float SigmaOf(int g, SbGroupSettings s)
        {
            float sigma = BaseSigma(g)
                          * Mathf.Pow(32f, 0.5f - Mathf.Clamp01(s.Bounce))
                          / Mathf.Sqrt(Mathf.Sqrt(MassFactor(s)));
            return Mathf.Clamp(sigma, 0.05f, 60f);
        }

        private static float Compliance(float c)
        {
            // 50 = neutral; 0 = 4x stiffer, 100 = 4x softer along that axis.
            return Mathf.Pow(4f, (50f - Mathf.Clamp(c, 0f, 100f)) / 50f);
        }

        internal static void Prepare(ref ZoneDyn z, int g, SbGroupSettings s, Transform charRoot, float dt)
        {
            z.S = s;
            z.Valid = s != null;
            if (s == null) return;
            z.Omega = OmegaOf(g, s);
            z.Sigma = SigmaOf(g, s);
            z.Amount = Mathf.Clamp(s.MotionAmount, 0f, 6f);
            z.CapMul = Mathf.Clamp(z.Amount / StandardAmount(g), 1f, 3.2f);
            z.Inertia = Mathf.Clamp(s.InertiaTransfer, 0.25f, 4f);
            z.KX = Compliance(s.HorizontalCompliance);
            z.KY = Compliance(s.VerticalCompliance);
            z.KZ = Compliance(s.ForwardCompliance);
            z.Rebound = Mathf.Clamp(s.ReboundAmount, 0f, 2f);
            z.LargeDamp = Mathf.Clamp(s.LargeMotionDamping, 0f, 3f);
            z.Coherence = 1f - Mathf.Clamp01(s.InternalMobility / 100f);
            z.MatVar = Mathf.Clamp01(s.MaterialVariation / 100f);
            z.LocalVisc = Mathf.Clamp01(s.LocalViscoelasticity / 100f);
            z.RootFirm = Mathf.Clamp01(s.RootFirmness);
            z.MotionProfile = s.MotionProfileEnabled;
            z.ReboundProfile = s.ReboundProfileEnabled;
            float sm = Mathf.Clamp01(s.TissueSmooth / 100f);
            z.SmoothTau = 0.08f * sm * Mathf.Sqrt(sm);
            z.Impact = Mathf.Clamp(s.TissueImpact, 0f, 3f);
            z.Brace = Mathf.Clamp01(s.TissueBrace / 100f);
            z.Contour = s.ContourEnabled;
            z.Drag = Mathf.Clamp01(s.TissueViscosity / 100f);
            z.Rigid = IsRigidLimb(g);
            z.LockX = IsHinge(g);
            z.TipRound = Mathf.Clamp01(s.TipRounding / 100f);
            z.TipWidth = Mathf.Clamp01(s.TipRoundingWidth / 100f);

            // Pose gravity. Measured against standing upright, so a standing
            // character keeps the game's exact pose (that is the rest pose the
            // flesh was authored in) and only a different pose shifts it.
            Vector3 down = charRoot != null ? charRoot.InverseTransformDirection(Vector3.down) : Vector3.down;
            if (down.sqrMagnitude > 1e-6f) down.Normalize();
            Vector3 delta = down - Vector3.down;
            float side = delta.x * Mathf.Clamp(s.PoseGravitySide, 0f, 6f);
            float vert = delta.y * Mathf.Clamp(s.PoseGravityInverted, 0f, 6f);
            float fb = delta.z * Mathf.Clamp(delta.z >= 0f ? s.PoseGravityForward : s.PoseGravityBack, 0f, 6f);
            z.PoseShift = new Vector3(side, vert, fb) * 0.35f;
            // Upright: the weight hangs on the tissue and tensions it vertically.
            float upright = Mathf.Max(0f, -down.y);
            z.KY *= 1f + 0.5f * Mathf.Clamp(s.PoseGravityUpright, 0f, 6f) * upright;

            if (z.Brace > 0f)
            {
                float k = 1f + 2f * z.Brace * z.BraceLevel;
                z.KX *= k; z.KY *= k; z.KZ *= k;
            }
            z.RootKX = Mathf.Sqrt(z.KX);
            z.RootKY = Mathf.Sqrt(z.KY);
            z.RootKZ = Mathf.Sqrt(z.KZ);
        }

        // ------------------------------------------------------------------
        // Per-bone factors
        // ------------------------------------------------------------------

        internal static float Curve(float t, float a, float b, float c, float d, float e)
        {
            // Same monotone Hermite through 5 points as SoftBody's profiles
            // (SbReboundProfile.Evaluate), copied so the main game never loads
            // SoftBody types.
            t = Mathf.Clamp01(t) * 4f;
            int seg = Math.Min(3, (int)t);
            float u = t - seg;
            float p0 = seg == 0 ? a : seg == 1 ? b : seg == 2 ? c : d;
            float p1 = seg == 0 ? b : seg == 1 ? c : seg == 2 ? d : e;
            float m0 = seg == 0 ? 0f : seg == 1 ? Tangent(b - a, c - b) : seg == 2 ? Tangent(c - b, d - c) : Tangent(d - c, e - d);
            float m1 = seg == 0 ? Tangent(b - a, c - b) : seg == 1 ? Tangent(c - b, d - c) : seg == 2 ? Tangent(d - c, e - d) : 0f;
            float u2 = u * u, u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * p0 + (u3 - 2f * u2 + u) * m0 + (-2f * u3 + 3f * u2) * p1 + (u3 - u2) * m1;
        }

        private static float Tangent(float l, float r)
        {
            return l * r <= 0f ? 0f : 2f * l * r / (l + r);
        }

        /// <summary>Output gain of one bone: Motion amount, the root-to-tip motion
        /// curve and root support. Bones without a chain position get the zone
        /// value as is.</summary>
        internal static float BoneGain(ref ZoneDyn z, float t)
        {
            float gain = z.Amount;
            if (t < 0f || z.S == null || z.Rigid) return gain;
            var s = z.S;
            if (z.MotionProfile)
                gain *= Mathf.Max(0f, Curve(t, s.MotionRoot, s.MotionQuarter, s.MotionMiddle, s.MotionOuter, s.MotionTip));
            if (z.RootFirm > 0f)
                gain *= Mathf.Lerp(1f - 0.7f * z.RootFirm, 1f, t);
            return gain;
        }

        /// <summary>Frequency of one bone: following curve, root support and
        /// material spread along the chain.</summary>
        private static float BoneOmega(ref ZoneDyn z, float t)
        {
            float w = z.Omega;
            if (t < 0f || z.S == null) return w;
            var s = z.S;
            if (z.MotionProfile)
                w *= Mathf.Sqrt(Mathf.Max(0.05f, Curve(t, s.FollowingRoot, s.FollowingQuarter, s.FollowingMiddle, s.FollowingOuter, s.FollowingTip)));
            if (z.RootFirm > 0f)
                w *= 1f + 0.5f * z.RootFirm * (1f - t);
            if (z.MatVar > 0f)
                w *= Mathf.Pow(2f, z.MatVar * (0.5f - t) * 1.5f);
            return w;
        }

        private static float BoneRebound(ref ZoneDyn z, float t)
        {
            float r = z.Rebound;
            if (t >= 0f && z.ReboundProfile && z.S != null)
            {
                var s = z.S;
                r *= Mathf.Max(0f, Curve(t, s.ReboundRoot, s.ReboundQuarter, s.ReboundMiddle, s.ReboundOuter, s.ReboundTip));
            }
            return Mathf.Clamp(r, 0f, 2f);
        }

        // ------------------------------------------------------------------
        // The solver step
        // ------------------------------------------------------------------

        /// <summary>How long a pose the same as last frame's, right after it
        /// moved, waits at most as no new sample (Step) before it counts as
        /// stopped: a pose updated more than 20 times a second moves on within
        /// it. It waits no longer than twice the pose's last gap, so a pose that
        /// changed every frame and stops is taken as stopped a frame later.</summary>
        internal const float SampleHold = 0.05f;

        /// <summary>Debug mode: frames a moving bone's pose was not updated
        /// (SampleHeldFrames) against frames it was (SampleMovedFrames), and
        /// the samples the jerk cap cut (CapFrames, CapAskSum: how many times
        /// the cap they asked for), for the line the driver logs
        /// (JiggleDriver.LogPoseSamples).</summary>
        internal static int SampleHeldFrames;

        internal static int SampleMovedFrames;

        internal static int CapFrames;

        internal static float CapAskSum;

        /// <summary>
        /// Advances one bone's flesh point by dt. Reads and writes the same world
        /// state the rest of the engine uses (Particle / Velocity), so collisions,
        /// the watchdogs and RestoreBone keep working untouched. Nothing here
        /// corrects the position: the state evolves freely, all limits stay on
        /// the drawn offset (rule 1 of ARCHITECTURE.md).
        /// </summary>
        /// <param name="limit">Zone ceiling in world units (for the large-motion
        /// damping and the pose shift).</param>
        /// <param name="axisGain">The axis gains the offset is drawn with, per
        /// character axis. The state stays in the zone's own units (every
        /// zone is tuned in them); only the pose shift, a share of the DRAWN
        /// ceiling, is divided by them here.</param>
        internal static void Step(BellyThighPhysicsController.JiggleBone jb, ref ZoneDyn z, Vector3 target,
            Quaternion rot, Quaternion inv, float dt, float charScale, float constantPull, float limit,
            Vector3 axisGain,
            Vector3 meanX, Vector3 meanU, bool haveMean, Vector3 hingeAxis, Vector3 slideAxis)
        {
            if (!z.Valid || dt <= 0f) return;
            // A pose that is not a number (one such frame while a character
            // loads is enough) must not enter the target filter: TargetVel is a
            // running state, and once it holds NaN every later frame inherits
            // it - the oscillator's own guard would put the spring on its
            // target every frame and the bone would stand exactly still (a 0.0
            // peak in the log). Such a frame is skipped; a state that already
            // holds one starts over from rest.
            if (!IsFinite(target)) { jb.BadPoseFrames++; return; }
            if (jb.HasPrevTarget && (!IsFinite(jb.TargetVel) || !IsFinite(jb.Velocity)
                || !IsFinite(jb.Particle) || !IsFinite(jb.PrevTarget)))
            {
                jb.HasPrevTarget = false;
                jb.BadPoseFrames++;
            }
            float t = jb.ChainT;

            // Target kinematics. First frame (or after a reset): no history, so
            // the point simply starts at rest on the target.
            if (!jb.HasPrevTarget)
            {
                jb.HasPrevTarget = true;
                jb.PrevTarget = target;
                jb.TargetVel = Vector3.zero;
                jb.TargetVelRaw = Vector3.zero;
                jb.SampleSpan = 0f;
                jb.SinceChange = 0f;
                jb.SampleGap = SampleHold;
                jb.SampleMoved = false;
                jb.Particle = target;
                jb.Velocity = Vector3.zero;
                jb.ContactHold = Vector3.zero;
                return;
            }

            // The pose is a sample of the body's motion. One the same as last
            // frame's, right after it moved, is no new sample yet: a pose
            // updated at a lower rate than the frame rate (every few frames)
            // moves in steps. Its speed and the jerk cap below are taken over
            // the time since the pose last changed, so such a pose acts as at
            // its own rate whatever the frame rate - measured per frame, a pose
            // moved 30 times a second reads as one blow and three stops at 141
            // fps, and the cap cuts its motion to a fifth. Changed every frame,
            // it is the frame's own step. Still for longer than SampleHold or
            // twice its last gap, it has stopped.
            jb.SampleSpan += dt;
            jb.SinceChange += dt;
            bool samePose = target.x == jb.PrevTarget.x && target.y == jb.PrevTarget.y && target.z == jb.PrevTarget.z;
            bool noSample = samePose && jb.SampleMoved && jb.SinceChange < SampleHold
                && jb.SinceChange < 2f * jb.SampleGap + 1e-5f;
            float span = jb.SampleSpan;
            Vector3 rawVel = jb.TargetVelRaw;
            Vector3 vel = jb.TargetVel;
            Vector3 dVel = Vector3.zero;
            bool counting = MeinaForge.MfLog.On;
            if (noSample)
            {
                if (counting) SampleHeldFrames++;
            }
            else
            {
                if (counting && jb.SampleMoved) SampleMovedFrames++;
                jb.SampleSpan = 0f;
                jb.SampleMoved = !samePose;
                if (!samePose)
                {
                    jb.SampleGap = jb.SinceChange;
                    jb.SinceChange = 0f;
                }
                rawVel = (target - jb.PrevTarget) / span;
                // The target's speed follows the bones over SmoothTau of game
                // time, alike at any frame rate.
                float alpha = z.SmoothTau > 1e-4f ? 1f - Mathf.Exp(-span / z.SmoothTau) : 1f;
                vel = Vector3.Lerp(jb.TargetVel, rawVel, alpha);
                dVel = vel - jb.TargetVel;
                // Jerk cap: no body part speeds up faster than ~25 m/s2 (a hard
                // landing). Dragging a character with the gizmo, a pose snap or a
                // jumpy animation asks for far more; spread over a few frames it
                // is still felt, but as motion, not as a blow.
                float maxDv = 25f * charScale * span;
                if (dVel.sqrMagnitude > maxDv * maxDv)
                {
                    if (counting) { CapFrames++; CapAskSum += dVel.magnitude / Mathf.Max(1e-7f, maxDv); }
                    dVel = dVel.normalized * maxDv;
                    vel = jb.TargetVel + dVel;
                }
            }

            // Relative state at the end of last frame, in character axes (rot:
            // the character's rotation this frame, inv its inverse).
            Vector3 x = inv * (jb.Particle - jb.PrevTarget);
            Vector3 u = inv * (jb.Velocity - jb.TargetVel);

            // Inertia: the target changed velocity, the flesh did not. The
            // change came about over the frame (the pose is read once a frame,
            // its speed goes evenly from one read to the next), so in the
            // target's frame it is a force -dVel / dt on the flesh for that
            // frame (kick, into the spring's load below). Taken as one jolt at
            // the frame's start, the swing would differ with the frame rate:
            // up to 16 % between 30 and 141 fps on a timeline's linear keys.
            Vector3 kick = inv * (dVel * (z.Inertia / dt));

            // Landing impact: an upward deceleration spike (feet hitting the
            // ground) the animation itself does not carry. Adds a downward kick.
            if (z.Impact > 0f)
            {
                float upKick = dVel.y - 8f * charScale * span;
                if (upKick > 0f)
                    u += inv * (Vector3.down * (upKick * z.Impact * 0.6f));
            }

            // Internal coupling: viscous drag on the motion of this bone
            // relative to the rest of its zone (same side).
            // Only ever takes energy out: the pull towards the side's mean motion
            // is applied when it slows this bone down. The mean is last frame's,
            // and a lagged two-way coupling that could also push would keep
            // joints moving in a still pose.
            if (z.LocalVisc > 0f && haveMean)
            {
                Vector3 damped = u - (u - meanU) * (1f - Mathf.Exp(-z.LocalVisc * 25f * dt));
                if (damped.sqrMagnitude < u.sqrMagnitude) u = damped;
            }
            // Hinge: no motion along the joint's axis. A swing joint passes its
            // own axis (knee, elbow, ankle, finger); flesh in a hinge zone is
            // locked sideways in character space.
            Vector3 hinge = hingeAxis.sqrMagnitude > 0.25f ? (inv * hingeAxis).normalized
                : (z.LockX ? Vector3.right : Vector3.zero);
            // Knee and elbow flesh: no slide along the limb either (it reads as
            // the joint stretching up and down); what is left is the way the
            // kneecap or elbow points. Made square to the hinge so the two
            // removals do not undo each other.
            Vector3 slide = Vector3.zero;
            if (slideAxis.sqrMagnitude > 0.25f)
            {
                slide = inv * slideAxis;
                if (hinge != Vector3.zero) slide -= hinge * Vector3.Dot(slide, hinge);
                slide = slide.sqrMagnitude > 1e-4f ? slide.normalized : Vector3.zero;
            }
            if (hinge != Vector3.zero)
            {
                x -= hinge * Vector3.Dot(x, hinge);
                u -= hinge * Vector3.Dot(u, hinge);
                kick -= hinge * Vector3.Dot(kick, hinge);
            }
            if (slide != Vector3.zero)
            {
                x -= slide * Vector3.Dot(x, slide);
                u -= slide * Vector3.Dot(u, slide);
                kick -= slide * Vector3.Dot(kick, slide);
            }

            float omega = BoneOmega(ref z, t);
            float rebound = BoneRebound(ref z, t);
            // x is only rotated into character axes, not scaled: it is in world
            // units, like the zone ceiling (which already includes charScale).
            float limitLocal = Mathf.Max(1e-5f, limit);
            Vector3 drive = inv * (vel * (-2f * z.Sigma * z.Inertia * z.Drag));
            Vector3 pull = inv * (Vector3.down * constantPull * charScale);
            // The pose shift is a share of the drawn ceiling: through axis
            // gains of 10 it would otherwise sit at ten times the ceiling,
            // and a lying or bent pose would park the flesh there.
            Vector3 shift = new Vector3(
                z.PoseShift.x / Mathf.Max(1f, axisGain.x),
                z.PoseShift.y / Mathf.Max(1f, axisGain.y),
                z.PoseShift.z / Mathf.Max(1f, axisGain.z)) * limitLocal;

            // Flesh a body holds off its rest pose (ContactHold) rests on
            // that hold: the spring works around it. Worked around the rest
            // pose, it would pull held flesh in every frame - by an amount
            // that grows with the frame time - for the contact to put it
            // back out: flesh against a still hand would never stand still,
            // and everything read off it between the two (the zone's mean)
            // would jump with every long frame. The hold has no part along
            // an axis the flesh is locked on.
            Vector3 hold = inv * jb.ContactHold;
            if (hinge != Vector3.zero) hold -= hinge * Vector3.Dot(hold, hinge);
            if (slide != Vector3.zero) hold -= slide * Vector3.Dot(hold, slide);
            float xx = x.x - hold.x, ux = u.x, xy = x.y - hold.y, uy = u.y, xz = x.z - hold.z, uz = u.z;
            Axis(ref xx, ref ux, omega * z.RootKX, ref z, rebound, limitLocal, drive.x + pull.x - kick.x, shift.x, dt);
            Axis(ref xy, ref uy, omega * z.RootKY, ref z, rebound, limitLocal, drive.y + pull.y - kick.y, shift.y, dt);
            Axis(ref xz, ref uz, omega * z.RootKZ, ref z, rebound, limitLocal, drive.z + pull.z - kick.z, shift.z, dt);

            x = new Vector3(xx, xy, xz) + hold;
            u = new Vector3(ux, uy, uz);
            if (hinge != Vector3.zero)
            {
                x -= hinge * Vector3.Dot(x, hinge);
                u -= hinge * Vector3.Dot(u, hinge);
            }
            if (slide != Vector3.zero)
            {
                x -= slide * Vector3.Dot(x, slide);
                u -= slide * Vector3.Dot(u, slide);
            }

            // Brace: how hard the body is moving right now (feeds next frame);
            // a frame with no new pose keeps the last sample's.
            if (!noSample)
            {
                float accel = dVel.magnitude / Mathf.Max(1e-4f, span * charScale);
                float level = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 15f, accel));
                jb.BraceLevel = level;
            }

            jb.PrevTarget = target;
            jb.TargetVel = vel;
            jb.TargetVelRaw = rawVel;
            jb.Particle = target + rot * x;
            jb.Velocity = vel + rot * u;
            jb.LocalX = x;
            jb.LocalU = u;
        }

        /// <summary>The bone's state in character axes (LocalX, LocalU) read
        /// off its flesh point again, after the contact moved it: the zone's
        /// mean is taken from the flesh as the frame leaves it.</summary>
        internal static void Refresh(BellyThighPhysicsController.JiggleBone jb, Quaternion inv)
        {
            if (!jb.HasPrevTarget) return;
            Vector3 x = inv * (jb.Particle - jb.PrevTarget);
            Vector3 u = inv * (jb.Velocity - jb.TargetVel);
            if (!IsFinite(x) || !IsFinite(u)) return;
            jb.LocalX = x;
            jb.LocalU = u;
        }

        // ------------------------------------------------------------------
        // Reach: a zone's swing under its ceiling
        // ------------------------------------------------------------------
        //
        // With the axis gains a strong motion asks for several times the
        // zone's ceiling. Cut at the ceiling, the swing turns into a square
        // wave: the flesh parks at one side and flips to the other in a
        // frame or two. Made stiffer near the ceiling instead, the spring
        // turns around inside one frame at Studio frame rates and buzzes.
        // So each bone's whole swing is scaled down, as one vector, by
        // its own envelope: it keeps its shape (a sine stays a sine) and
        // its direction (the biggest axis stays the biggest), and
        // only the first beat of a stronger motion, before the envelope has
        // caught up, is rounded off by the soft ceiling.
        //
        // The envelope is the swing's mean square over half a second, not its
        // peak: a pose snap or a loop restart is one big frame, and a held
        // peak of it would shrink the bone's whole motion to a few percent
        // for a second after. One frame enters it at most at three times the
        // current envelope. It is measured before the zone's strength, which
        // scales the swing and the ceiling together after it - so the
        // strength slider changes the size of the motion at any setting.
        //
        // The swing is split in two before that. The spring's state lags the
        // body by centimetres on any slow move, and through the axis gains
        // that lag is the bulk of the drawn offset. Compressed as a whole, the
        // bone showed that slow lag and hardly any wobble: the pelvis drifted
        // to and fro, the belly stood still. So the slow part (a running mean
        // over ReachMeanTau) and the wobble around it - the flesh's own
        // motion - each get a share of the room: by their sizes, the slow
        // part half of it at most. While the slow part is the smaller of the
        // two, both are scaled alike and the drawn offset is a scaled copy
        // of the state; a slow part that outgrows the wobble stops at half
        // the room and the wobble keeps the other half.
        //
        // The slow part's size is taken in two: what it holds still (its own
        // running mean) and its swing around that (a mean square, as the
        // wobble's). Its swing is scaled down to its share, like the wobble;
        // what it holds still is not scaled, only rounded off within half
        // the room. Rounded off as a whole, a steady stroke many times the
        // room turns the slow part into a square wave (a fifth of the stroke
        // is in the running mean, tens of times half the room): the flesh
        // stands at one side and crosses to the other inside a frame, the
        // whole room at once, twice a stroke.
        //
        // One vector, not three axes. Per axis, each axis could reach the
        // room on its own: three at once added up to 1.7x the room, and the
        // slow part on top. The sum rode the ceiling for most of a running
        // cycle (the belly's drawn offset sat at 33-39 mm under a 37 mm
        // ceiling) while its direction swung round it - the belly and the
        // pelvis read as a teleport between two extremes - and an axis the
        // body hardly moved along (sideways, x1.4 through its gain) came out
        // as the biggest one. As one vector the drawn offset stays a scaled
        // copy of the state: its peak at the room, its proportions the
        // body's.

        /// <summary>Share of the ceiling a bone's steady swing reaches; above
        /// it the soft ceiling rounds the drawn offset off.</summary>
        internal const float ReachShare = 0.85f;
        private const float ReachTau = 0.5f;
        private const float ReachSpike = 3f;
        private const float ReachMeanTau = 0.4f;
        /// <summary>Share of the room the slow part of the swing may take.</summary>
        private const float ReachMeanRoom = 0.5f;

        internal static bool IsFinite(Vector3 v)
        {
            return !(float.IsNaN(v.x) || float.IsInfinity(v.x) || float.IsNaN(v.y) || float.IsInfinity(v.y)
                     || float.IsNaN(v.z) || float.IsInfinity(v.z));
        }

        /// <summary>One frame of a bone's reach: lo (character axes) scaled so
        /// its wobble - lo x scale around its running mean, as one vector -
        /// and its slow part each stay within their share of the room; ms.x
        /// is the wobble's mean square, ms.y the mean square of the slow
        /// part's swing around what it holds still (held), mean the slow
        /// part. least = the wobble's gain.</summary>
        internal static Vector3 Reach(ref Vector3 ms, ref Vector3 mean, ref Vector3 held, Vector3 lo, float scale, float room, float dt, out float least)
        {
            least = 1f;
            // The envelope is a running state too: one bad frame would stay in it.
            if (!IsFinite(ms) || !IsFinite(mean) || !IsFinite(held))
            {
                ms = Vector3.zero; mean = Vector3.zero; held = Vector3.zero;
            }
            if (!IsFinite(lo)) return Vector3.zero;
            if (scale <= 1e-6f || room <= 0f) return lo;
            float alpha = dt > 0f ? 1f - Mathf.Exp(-dt / ReachTau) : 0f;
            float alphaMean = dt > 0f ? 1f - Mathf.Exp(-dt / ReachMeanTau) : 0f;
            Vector3 d = lo * scale;
            Vector3 mn = mean + (d - mean) * alphaMean;
            if (!IsFinite(mn)) mn = Vector3.zero;
            mean = mn;
            Vector3 ac = d - mn;
            float m = ms.x;
            float v = ms.y;
            // Peak of a sine with this mean square: the wobble, and the slow
            // part's own swing.
            float env = Mathf.Sqrt(2f * m);
            float envSwing = Mathf.Sqrt(2f * v);
            // The slow part's size: what it holds still and its swing.
            float envSlow = held.magnitude + envSwing;
            float both = envSlow + env;
            float meanRoom = ReachMeanRoom * room;
            // Its share of the room, by its size - half of it at most.
            float slowRoom = both > 1e-12f ? room * Mathf.Min(ReachMeanRoom, envSlow / both) : 0f;
            float slowGain = envSwing > slowRoom ? slowRoom / envSwing : 1f;
            // Rounded off softly within half the room (what it holds still,
            // and the first beat of a swing its envelope has yet to catch).
            Vector3 scaled = mn * slowGain;
            float scaledMag = scaled.magnitude;
            Vector3 slow = scaledMag > 1e-9f
                ? scaled * (meanRoom * (float)Math.Tanh(scaledMag / meanRoom) / scaledMag)
                : Vector3.zero;
            // The wobble gets the rest of the room - at least half of it.
            float wobbleRoom = room - Mathf.Max(slowRoom, slow.magnitude);
            float gain = env > wobbleRoom ? wobbleRoom / env : 1f;
            float spike = Mathf.Max(ReachSpike * env, wobbleRoom);
            m += (Mathf.Min(ac.sqrMagnitude, spike * spike) - m) * alpha;
            if (float.IsNaN(m) || float.IsInfinity(m)) m = 0f;
            ms.x = m;
            Vector3 swing = mn - held;
            float spikeSlow = Mathf.Max(ReachSpike * envSwing, meanRoom);
            v += (Mathf.Min(swing.sqrMagnitude, spikeSlow * spikeSlow) - v) * alpha;
            if (float.IsNaN(v) || float.IsInfinity(v)) v = 0f;
            ms.y = v;
            held += swing * alpha;
            least = gain;
            return (slow + ac * gain) / scale;
        }

        /// <summary>A direction slider's share of the drawn motion along its
        /// axis: 0 = none at all, 50 and above = all of it. Above 50 the
        /// slider only frees the spring along that axis.</summary>
        internal static float DirectionShare(float slider)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(slider / 50f));
        }

        /// <summary>The power a ceiling goes on by past its limit (PastLimit):
        /// the square root - a strength that asks for four times the limit
        /// gets twice the limit.</summary>
        internal static float PastLimitPow = 0.5f;

        /// <summary>A ceiling the strength asks for (asked) against the limit
        /// it is tuned to (top): as asked up to the limit, and past it the
        /// limit times the power PastLimitPow of how far past. It grows with
        /// every percent of the strength, each adding less than the one
        /// before, and stands still nowhere.</summary>
        internal static float PastLimit(float asked, float top)
        {
            if (asked <= top) return asked;
            if (top <= 0f) return top;
            return top * Mathf.Pow(asked / top, PastLimitPow);
        }

        /// <summary>The flesh round a joint - the knee, the elbow, the hip's
        /// and the shoulder's - whose hard limit is the anatomy at every
        /// strength (BellyThighPhysicsController.ZoneCeiling).</summary>
        internal static bool JointFlesh(int g)
        {
            switch ((JiggleGroup)g)
            {
                case JiggleGroup.Knee:
                case JiggleGroup.Elbow:
                case JiggleGroup.Hips:
                case JiggleGroup.Shoulder:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The power a joint's swing ceilings go on by with a
        /// strength above 100 % (JointPast). A joint is the skeleton, not
        /// flesh: at the square root the flesh's ceilings take, a leg's root
        /// would swing 1.4 times as far at 200 %, the knee carried
        /// centimetres aside, and the leg would read as out of its
        /// socket.</summary>
        internal static float JointPastPow = 0.15f;

        /// <summary>How much wider a joint's swing ceilings stand at a
        /// strength (gain, 1 = 100 %): 1 up to 100 %, then the power
        /// JointPastPow of it - every percent adds, a little.</summary>
        internal static float JointPast(float gain)
        {
            return gain > 1f ? Mathf.Pow(gain, JointPastPow) : 1f;
        }

        /// <summary>Drawn offset size m under the ceiling: as it is up to
        /// ReachShare of it, then rounded off towards it, never cut
        /// flat.</summary>
        internal static float SoftCeiling(float m, float ceiling)
        {
            float knee = ReachShare * ceiling;
            if (m <= knee) return m;
            float room = ceiling - knee;
            return knee + room * (float)Math.Tanh((m - knee) / room);
        }

        private static void Axis(ref float x, ref float u, float omega, ref ZoneDyn z, float rebound,
            float limit, float drive, float shift, float dt)
        {
            if (dt <= 0f) return;
            // A static shift (pose gravity) is a constant load omega^2 * shift.
            float load = drive + omega * omega * shift;
            // The damping depends on the state - swinging back or out, how far
            // out - so it is read again at every substep the spring takes (a
            // quarter radian of its swing or less): the same swing at any
            // frame rate. Read once a frame, a 30 fps frame would keep the
            // damping of a swing's start for a tenth of a 3 Hz swing.
            int n = Math.Max(1, Math.Min(64, (int)Math.Ceiling(dt * omega * 4f)));
            float h = dt / n;
            float back = rebound < 1f ? 1f + 3f * (1f - rebound) : Mathf.Max(0.4f, 1f - 0.6f * (rebound - 1f));
            for (int i = 0; i < n; i++)
            {
                float sigma = z.Sigma;
                // Rebound amount: the swing BACK towards rest is damped more (less
                // than 1) or less (more than 1). Damping never goes below 40% of the
                // base, so energy is always taken out - this cannot run away.
                if (x * u < 0f) sigma *= back;
                // Large-motion damping grows with the square of the excursion.
                if (z.LargeDamp > 0f)
                {
                    float r = x / limit;
                    sigma += z.LargeDamp * omega * 0.5f * r * r;
                }
                float zeta = Mathf.Clamp(sigma / Mathf.Max(1e-4f, omega), 0.01f, 4f);
                Oscillate(ref x, ref u, omega, zeta, load, h);
            }
        }

        /// <summary>x'' + 2 zeta w x' + w^2 x = a, implicit trapezoid with
        /// substeps (SoftBody's SbResponseMath.StepOscillator, copied for the
        /// same reason as <see cref="Curve"/>).</summary>
        private static void Oscillate(ref float position, ref float velocity, float omega, float zeta, float a, float dt)
        {
            if (dt <= 0f) return;
            double w = Math.Max(0.0, omega);
            double c = 2.0 * Math.Max(0.0, zeta) * w;
            int n = Math.Max(1, Math.Min(64, (int)Math.Ceiling(dt * w * 4.0)));
            double h = dt / n;
            double x = position, v = velocity;
            double den = 1.0 + 0.5 * h * c + 0.25 * h * h * w * w;
            for (int i = 0; i < n; i++)
            {
                double vn = ((1.0 - 0.5 * h * c - 0.25 * h * h * w * w) * v - h * w * w * x + h * a) / den;
                x += 0.5 * h * (v + vn);
                v = vn;
            }
            if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(v) || double.IsInfinity(v))
            {
                x = 0.0; v = 0.0;
            }
            position = (float)x;
            velocity = (float)v;
        }

        /// <summary>
        /// The drawn offset after the zone's coupling: Internal mobility pulls
        /// the bone towards how its side of the zone moves as a whole, and tip
        /// rounding does the same for the tips only. Works on the DRAWN offset,
        /// never on the state.
        /// </summary>
        internal static Vector3 Shape(ref ZoneDyn z, BellyThighPhysicsController.JiggleBone jb, Vector3 offsetWorld,
            Quaternion rot, Vector3 meanX, bool haveMean)
        {
            if (!haveMean) return offsetWorld;
            float blend = z.Rigid ? 1f : z.Coherence;
            float t = jb.ChainT;
            if (z.Contour && z.TipRound > 0f && t >= 0f)
            {
                float start = 1f - Mathf.Max(0.05f, z.TipWidth);
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, 1f, t));
                blend = Mathf.Max(blend, z.TipRound * w);
            }
            if (blend <= 0f) return offsetWorld;
            Vector3 mean = rot * meanX;
            return Vector3.Lerp(offsetWorld, mean, Mathf.Clamp01(blend));
        }
    }
}
