using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using ExtensibleSaveFormat;
using HarmonyLib;
using KKAPI;
using KKAPI.Chara;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbChara : CharaCustomFunctionController
{
	private struct SbAppliedSettings
	{
		internal bool Valid;

		internal float JointPhysicsSoftness;

		internal float QuicknessOffset;

		internal float MassOffset;

		internal float RootFirmness;

		internal float TipLag;

		internal float MotionAmount;

		internal float RecoilLoss;

		internal float LargeMotionDamping;

		internal float SurfaceSoftnessRatio;

		internal float InternalContrast;

		internal float FiberSupport;

		internal float InternalMobility;

		internal float DirectionalSupport;

		internal float ReboundAmount;

		internal float VerticalCompliance;

		internal float HorizontalCompliance;

		internal float ForwardCompliance;

		internal float TissueViscosity;

		internal float ResponseSharpness;

		internal float Bounce;

		internal float Stretch;

		internal float Squash;

		internal float Sway;

		internal static SbAppliedSettings From(SbGroupSettings g)
		{
			SbAppliedSettings result = default(SbAppliedSettings);
			result.Valid = true;
			result.JointPhysicsSoftness = g.JointPhysicsSoftness;
			result.QuicknessOffset = g.QuicknessOffset;
			result.MassOffset = g.MassOffset;
			result.RootFirmness = g.RootFirmness;
			result.TipLag = g.TipLag;
			result.MotionAmount = g.MotionAmount;
			result.RecoilLoss = g.RecoilLoss;
			result.LargeMotionDamping = g.LargeMotionDamping;
			result.SurfaceSoftnessRatio = g.SurfaceSoftnessRatio;
			result.InternalContrast = g.InternalContrast;
			result.FiberSupport = g.FiberSupport;
			result.InternalMobility = g.InternalMobility;
			result.DirectionalSupport = g.DirectionalSupport;
			result.ReboundAmount = g.ReboundAmount;
			result.VerticalCompliance = g.VerticalCompliance;
			result.HorizontalCompliance = g.HorizontalCompliance;
			result.ForwardCompliance = g.ForwardCompliance;
			result.TissueViscosity = g.TissueViscosity;
			result.ResponseSharpness = g.ResponseSharpness;
			result.Bounce = g.Bounce;
			result.Stretch = g.Stretch;
			result.Squash = g.Squash;
			result.Sway = g.Sway;
			return result;
		}
	}

	private struct SbPendingSettingLog
	{
		internal bool Active;

		internal SbAppliedSettings Start;

		internal float OpenTime;
	}

	internal struct SbDbInitLocal
	{
		internal Vector3 Pos;

		internal Quaternion Rot;
	}

	[CompilerGenerated]
	private sealed class _003CDelayedBuild_003Ed__110 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public SbChara _003C_003E4__this;

		private int _003Ci_003E5__2;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CDelayedBuild_003Ed__110(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			_003C_003E1__state = -2;
		}

		private bool MoveNext()
		{
			int num = _003C_003E1__state;
			SbChara sbChara = _003C_003E4__this;
			switch (num)
			{
			default:
				return false;
			case 0:
				_003C_003E1__state = -1;
				_003Ci_003E5__2 = 0;
				goto IL_0059;
			case 1:
				_003C_003E1__state = -1;
				_003Ci_003E5__2++;
				goto IL_0059;
			case 2:
				{
					_003C_003E1__state = -1;
					break;
				}
				IL_0059:
				if (_003Ci_003E5__2 < 180)
				{
					_003C_003E2__current = null;
					_003C_003E1__state = 1;
					return true;
				}
				break;
			}
			if (sbChara._meshStableFrames < 60)
			{
				_003C_003E2__current = null;
				_003C_003E1__state = 2;
				return true;
			}
			if (sbChara._builtOnce)
			{
				SbMain.Log.LogInfo("[SoftBody] " + sbChara.name + " DelayedBuild: skipped, already built via another path");
				return false;
			}
			if (sbChara.PendingRebuild || sbChara._lastBuildFrame == Time.frameCount)
			{
				SbMain.Log.LogInfo("[SoftBody] " + sbChara.name + " DelayedBuild: skipped, left to the pending rebuild request");
				return false;
			}
			sbChara.TryBuildAll();
			return false;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	[CompilerGenerated]
	private sealed class _003CEmergencyDisableCoroutine_003Ed__220 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public SbChara _003C_003E4__this;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CEmergencyDisableCoroutine_003Ed__220(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			_003C_003E1__state = -2;
		}

		private bool MoveNext()
		{
			int num = _003C_003E1__state;
			SbChara sbChara = _003C_003E4__this;
			switch (num)
			{
			default:
				return false;
			case 0:
				_003C_003E1__state = -1;
				try
				{
					for (int i = 0; i < sbChara.Bulks.Count; i++)
					{
						SbBulkFrame.RestoreDrivenBonesToRestLocal(sbChara.Bulks[i]);
					}
					foreach (DynamicBone_Ver02 ownedDynamicBone in sbChara.OwnedDynamicBones)
					{
						if (ownedDynamicBone != null)
						{
							SbRig.TryReinitDynamicBone(ownedDynamicBone);
						}
					}
					sbChara._dbReturnDoneBeforeTeardown = true;
					sbChara._dbReturnDoneFrame = Time.frameCount;
				}
				catch (Exception ex)
				{
					SbMain.Log.LogInfo("[SoftBody] " + sbChara.name + " exception in emergency brake F0: " + ex.Message);
				}
				_003C_003E2__current = null;
				_003C_003E1__state = 1;
				return true;
			case 1:
				_003C_003E1__state = -1;
				try
				{
					sbChara.TeardownAll();
				}
				catch (Exception ex2)
				{
					SbMain.Log.LogInfo("[SoftBody] " + sbChara.name + " exception in emergency brake F1: " + ex2.Message);
				}
				_003C_003E2__current = null;
				_003C_003E1__state = 2;
				return true;
			case 2:
				_003C_003E1__state = -1;
				if (sbChara.BodySmr != null)
				{
					SbSoft.RestoreOriginal(sbChara.BodySmr);
				}
				sbChara.MarkRestoreDone();
				SbMain.Log.LogInfo("[SoftBody] " + sbChara.name + " emergency brake teardown done (spread over 3 frames, frame=" + Time.frameCount + "). Rebuild allowed only from the next frame on");
				return false;
			}
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	internal SbGroupSettings Mune = SbRegions.CreateStandard(0);

	internal SbGroupSettings Siri = SbRegions.CreateStandard(1);

	internal bool HasExtraPhysics;

	/// <summary>The character's one switch for every engine. Off until it is
	/// switched on in the panel: physics is applied only to the
	/// characters picked by hand, and the choice is saved with the scene.</summary>
	internal bool CharacterEnabled;

	/// <summary>Studio Soft Body has this character (SbStudioSoftBody): both
	/// engines stand paused for her, as if switched off, while
	/// CharacterEnabled - the user's switch, saved with the scene - stays as
	/// set.</summary>
	internal bool StudioSoftBodyHolds;

	/// <summary>Whether the engines run for this character: switched on and
	/// not held by Studio Soft Body.</summary>
	internal bool PhysicsOn => CharacterEnabled && !StudioSoftBodyHolds;

	internal readonly List<DynamicBone_Ver02> OwnedDynamicBones = new List<DynamicBone_Ver02>();

	internal readonly List<SbBulk> Bulks = new List<SbBulk>();

	internal SbRegionUnit MuneUnit;

	internal SbRegionUnit SiriUnit;

	internal SkinnedMeshRenderer BodySmr;

	internal readonly List<SkinnedMeshRenderer> ClothSmrs = new List<SkinnedMeshRenderer>();

	internal static readonly List<SbChara> LiveCharas = new List<SbChara>();

	internal bool ShellThreadingVerified;

	internal bool ShellBypassVerified;

	internal readonly SbShellAsyncJob AsyncJob = new SbShellAsyncJob();

	internal readonly SbSkinPipe Pipe = new SbSkinPipe();

	internal readonly SbCapsuleSnapshot AsyncCaps = new SbCapsuleSnapshot();

	internal float LiveSkinMs;

	internal float LiveChainMs;

	internal float LiveMorphMs;

	internal float LiveShellMs;

	internal float LiveXferMs;

	internal float LiveNrmMs;

	internal float LiveWriteMs;

	internal float LiveClothMs;

	internal float LiveTotalMs;

	internal int LiveFrames;

	internal float LiveApplyBodyMs;

	/// <summary>Frames whose body upload was skipped (unchanged).</summary>
	internal int LiveUploadSkips;

	/// <summary>Body uploads skipped as unchanged in this live window.</summary>
	internal int LiveUploadSkipsWin;

	internal float LiveApplyClothMs;

	internal float LiveFixedMs;

	internal float LiveJoinMs;

	internal int TargetDbTotal;

	internal int LiveFixedSteps;

	internal int LiveExceptionCount;

	internal int LiveResetCount;

	internal bool LiveVisible = true;

	internal float LastChainMs;

	internal float LastMorphMs;

	internal float JobLateSeconds;

	internal int LiveLateFrames;

	/// <summary>Frames skipped because the character is small on
	/// screen (half rate), and which of two frames it skips - characters are
	/// spread over both.</summary>
	internal int LiveFarSkips;

	internal int FarPhase;

	/// <summary>A body touched this character's mesh flesh in its last
	/// solve (SbSkin, after the join): solved every frame then, whatever the
	/// speed's stride, so a dent does not stand still every other frame
	/// under a moving hand.</summary>
	internal bool ContactLive;

	/// <summary>This frame's job is joined and shown at the frame's end
	/// (Contact > Same frame; SbSkin.FinishSameFrameJobs).</summary>
	internal bool SameFrameJob;

	/// <summary>The frame job's own time (ms), smoothed over a few jobs.</summary>
	internal float JobMsSmooth;

	/// <summary>Same frame waits for this character's job: on while its jobs
	/// take up to SbSkin.SameFrameFitMs, off past SbSkin.SameFrameOverMs (the
	/// gap keeps it from flipping frame by frame). A longer job is shown one
	/// frame later, as without Same frame, instead of holding the frame.</summary>
	internal bool SameFrameFits = true;

	/// <summary>The last result shown was the body as it already stood
	/// (its upload skipped as unchanged): a touch that stands still. Same
	/// frame does not wait for such a character; the first result that
	/// changes the flesh again is shown one frame later and the frame waits
	/// again from the next.</summary>
	internal bool LastResultStill;

	/// <summary>This character's solves so far and the frame stride
	/// of the last one - "every Nth" work (cloth shading, clothes
	/// with little following) counts these, not the game's frames.</summary>
	internal int SolveTick;

	internal int SolveStride = 1;

	private static int farPhases;

	internal int LiveJobs;

	internal float LiveJobQueueMs;

	internal float LiveJobSkinMs;

	internal float LiveJobSolveMs;

	internal float LiveJobMapMs;

	internal float LiveJobMs;

	internal float LiveJobMaxMs;

	internal float LiveApplyMs;

	internal float PeakSoftDispMm;

	internal float PeakLateUpdateMs;

	internal float PeakFixedUpdateMs;

	internal float LastLateUpdateMs;

	internal bool SoftRegionsAllDisabledHandled;

	internal float StagePureSkinMs;

	internal float StageShellSolveMs;

	internal float StageNormalTangentMs;

	internal float StageMeshWriteMs;

	internal float StageClothMs;

	internal float StageTransferMs;

	internal int StageFrameCount;

	internal float StageLateUpdateTotalMs;

	private bool _builtOnce;

	private bool _built;

	private float _retryTimer;

	private int _retryCount;

	private bool _retryExhausted;
    private int _exceptionCount;

	private bool _emergencyDisabled;
    private Mesh _lastObservedMesh;

	private int _meshStableFrames;
    private float _clothSyncTimer;

	// The body's blend shape weights and taken copies at the last check
	// (PollBodyShapes): rebuilt only once they held still between two.
	private float[] _shapesSeen;

	private int _shapesSeenStamp = -1;

	internal bool PendingRebuild;

	private SbAppliedSettings _appliedMune;

	private SbAppliedSettings _appliedSiri;

	private SbPendingSettingLog _pendingMuneLog;

	private SbPendingSettingLog _pendingSiriLog;
    private int _restoreDoneFrame = -1;

	private int _restoreBeginFrame = -1;
    private string _rebuildReason;

	private int _rebuildNotBeforeFrame;

	private int _rebuildWaitLimitFrame;

	private int _lastBuildFrame = -1;

	private int _loadMeshStable;

	private bool _rebuildMeshWait;

	private Mesh _loadMesh;
    private readonly SbShapeWatch _shapeWatch = new SbShapeWatch();

	private bool _loadShapeOn;

	private bool _shapeWatchOff;

	private int _shapeRebuilds;

	private float _shapeWindowAt;

	private float _shapeRebuildAt = -100f;
    private float _shapeBuiltLift;

	private float _shapeBuiltOut;

	private float _shapeBuiltDepth;

	private float _shapeSeenLift;

	private float _shapeSeenOut;

	private float _shapeSeenDepth;

	private float _shapeSeenAt;

	private static readonly string[] TorsoChainLowToHigh = new string[7] { "cf_J_LegUp00", "cf_J_Kosi01", "cf_J_Kosi02", "cf_J_Spine01", "cf_J_Spine02", "cf_J_Spine03", "cf_J_Neck" };
    private Vector3[] _savedAnchorPos;

	private Quaternion[] _savedAnchorRot;

	private Vector3[][] _savedBonePos;

	private Quaternion[][] _savedBoneRot;

	private bool _dbReturnDoneBeforeTeardown;

	private int _dbReturnDoneFrame = -1;

	/// <summary>The character has its settings: the standard its first reload
	/// gave it, or the ones a scene or a copy's source did.</summary>
	private bool _settingsGiven;

	private readonly SbCapsuleSnapshot contactSnapshot = new SbCapsuleSnapshot();

	private int contactSnapshotFrame = -1;
    private int breastContactOffFrames;

	private int breastContactOffLast = -1;

	internal SbGroupSettings Thigh = SbRegions.CreateStandard(2);

	/// <summary>Calves - the thigh's tissue model on the lower leg.</summary>
	internal SbGroupSettings Calf = SbRegions.CreateStandard(3);

	/// <summary>The same model on the upper arms and the forearms.</summary>
	internal SbGroupSettings UpperArm = SbRegions.CreateStandard(4);

	internal SbGroupSettings Forearm = SbRegions.CreateStandard(5);

	/// <summary>The belly: the same model on the lower torso, one ring from
	/// the ribs to the pelvis, held at both ends (SbGame.BellySegment).</summary>
	internal SbGroupSettings Belly = SbRegions.CreateStandard(6);

	/// <summary>The belly's lattice took the belly's bones (SbGame.IsBellyBone)
	/// from the lower-body lattices at the last build - their skin and their
	/// garments go with it.</summary>
	internal bool BellyOwnsSkin;

	internal readonly SbGroupSettings CalfActivity = new SbGroupSettings();

	internal readonly SbGroupSettings UpperArmActivity = new SbGroupSettings();

	internal readonly SbGroupSettings ForearmActivity = new SbGroupSettings();

	internal readonly SbGroupSettings BellyActivity = new SbGroupSettings();

	internal static readonly string[] SegmentPrefixes = new string[5] { null, "calf", "uparm", "forearm", "belly" };

	/// <summary>Settings of a limb segment (1 calf, 2 upper arm, 3 forearm).</summary>
	internal SbGroupSettings SegmentSettings(int segment)
	{
		return segment switch
		{
			2 => UpperArm,
			3 => Forearm,
			SbGame.BellySegment => Belly,
			_ => Calf,
		};
	}

	internal SbGroupSettings SegmentActivity(int segment)
	{
		return segment switch
		{
			2 => UpperArmActivity,
			3 => ForearmActivity,
			SbGame.BellySegment => BellyActivity,
			_ => CalfActivity,
		};
	}

	private void SetSegmentSettings(int segment, SbGroupSettings g)
	{
		switch (segment)
		{
		case 2:
			UpperArm = g;
			break;
		case 3:
			Forearm = g;
			break;
		case SbGame.BellySegment:
			Belly = g;
			break;
		default:
			Calf = g;
			break;
		}
	}

	private bool AnySegmentActive()
	{
		for (int i = 1; i <= SbGame.BellySegment; i++)
		{
			SbGroupSettings sbGroupSettings = SegmentSettings(i);
			if (sbGroupSettings != null && sbGroupSettings.Active)
			{
				return true;
			}
		}
		return false;
	}

	internal readonly List<SbSkinRegion> LowerRegions = new List<SbSkinRegion>();

	internal readonly SbGroupSettings LowerActivity = new SbGroupSettings();

	internal bool ExtraActive
	{
		get
		{
			bool active = false;
			QueryExtraActive(ref active);
			return active;
		}
	}

	internal bool WritesSuspended => _emergencyDisabled;

	internal bool CanStartBuildNow
	{
		get
		{
			if (_restoreDoneFrame == int.MaxValue)
			{
				if (_restoreBeginFrame >= 0)
				{
					return Time.frameCount - _restoreBeginFrame > 30;
				}
				return false;
			}
			if (_restoreDoneFrame >= 0)
			{
				return Time.frameCount > _restoreDoneFrame;
			}
			return true;
		}
	}

	private bool PendingRebuildDue
	{
		get
		{
			if (PendingRebuild && Time.frameCount >= _rebuildNotBeforeFrame && CanStartBuildNow && SbMain.GloballyEnabled)
			{
				if (_rebuildMeshWait && _loadMeshStable < 6)
				{
					return Time.frameCount >= _rebuildWaitLimitFrame;
				}
				return true;
			}
			return false;
		}
	}

	private static float ShapePosTol => 1E-05f * SbUnits.U;

	private void QueryExtraActive(ref bool active)
	{
		active = (Thigh != null && Thigh.Active) || (Siri != null && Siri.Active) || AnySegmentActive();
	}

	/// <summary>Strength of each mesh region (quick panel), read from the bone
	/// engine's per-area gains once a frame on the main thread - the solvers
	/// read it on worker threads.</summary>
	private readonly float[] _meshGain = new float[7] { 1f, 1f, 1f, 1f, 1f, 1f, 1f };

	private KK_BellyThighPhysics.BellyThighPhysicsController _gainSource;

	internal float MeshGain(int region)
	{
		return (region >= 0 && region < _meshGain.Length) ? _meshGain[region] : 1f;
	}

	/// <summary>True when this part's strength (zone x overall) is 0 - the
	/// part is then not computed at all.</summary>
	internal bool MeshGainZero(SbGroupSettings g)
	{
		if (g == null)
		{
			return false;
		}
		for (int i = 0; i < _meshGain.Length; i++)
		{
			if (GetGroupSettings(i) == g)
			{
				return _meshGain[i] <= 0.001f;
			}
		}
		return false;
	}

	private void RefreshMeshGains()
	{
		if (_gainSource == null)
		{
			_gainSource = GetComponent<KK_BellyThighPhysics.BellyThighPhysicsController>();
		}
		for (int i = 0; i < _meshGain.Length; i++)
		{
			_meshGain[i] = ((_gainSource != null) ? _gainSource.GainOfRegion(i) : 1f);
		}
	}

	private int _segSwitchAt;

	private bool _segSwitchPending;

	/// <summary>When to rebuild once the scene has settled after a load (0: no).</summary>
	private float _settleAt;

	/// <summary>Last time any character was (re)loaded - a scene loads its
	/// characters one after another.</summary>
	internal static float LastReloadAt = -100f;

	private float _postBuildAt = -1f;

	/// <summary>The "8 s after the build" line went out for this build; the
	/// frame cost is measured later, 10-20 s after it (2-8 s still carries
	/// the build's own garbage and first calls).</summary>
	private bool _floorLogged;

	private float _postBuildPeak;

	/// <summary>What a frame cost from 10 to 20 s after a build
	/// (its own "frame cost 10-20 s after the build" line): this character's mesh
	/// engine on the main thread, its worker job, the main thread waiting for
	/// that job, the bone engine (all characters) and the whole frame.</summary>
	private float _perfMainMs;

	private float _perfFrameMs;

	private float _perfBoneMs;

	private int _perfFrames;

	private float _perfJob0;

	private float _perfJoin0;

	/// <summary>Running totals (ms) of the worker job and of the main
	/// thread's wait for it, for the measure above.</summary>
	internal float PerfJobMs;

	internal float PerfJoinMs;

	/// <summary>Running totals of the main thread's parts: the contact
	/// capture (hands, bodies, scene objects), of it the scene objects, the
	/// uploads of body and clothes, and how many solves went through the
	/// frame job.</summary>
	internal float PerfContactMs;

	internal float PerfObjectsMs;

	internal float PerfApplyMs;

	internal int PerfFrameJobs;

	internal int PerfSolves;

	private float _perfContact0;

	private float _perfObjects0;

	private float _perfApply0;

	private int _perfFrameJobs0;

	private int _perfSolves0;

	/// <summary>The main thread's frame job in parts -
	/// 0 before the contact capture, 1 skin matrices and pose, 2 skin tables,
	/// 3 body shading snapshot, 4 clothes prepare, 5 hand-off to the worker -
	/// plus this character's Update, the window's peak, the garbage
	/// collections and what was allocated.</summary>
	internal readonly float[] PerfSeg = new float[6];

	private readonly float[] _perfSeg0 = new float[6];

	internal float PerfUpdateMs;

	private float _perfUpdate0;

	private float _perfGui0;

	private float _perfMainPeak;

	private int _perfGc0;

	private long _perfMem;

	private double _perfAllocKb;

	private bool _perfLogged;

	/// <summary>Debug mode, 20-30 s after a build: this character's ticks
	/// are read alone (SbAllocProbe.SampleAlone) - the main thread's and its
	/// worker job's heap growth with nothing else of the plugin running -
	/// beside the whole process's per frame, for the "heap 20-30 s after
	/// the build" line.</summary>
	internal bool HeapWindow;

	private double _heapMainKb;

	private double _heapJobKb;

	private int _heapTicks;

	private double _heapProcKb;

	private int _heapFrames;

	private long _heapMem;

	private int _heapGc0;

	internal void AddHeapAlone(long main, long job)
	{
		_heapMainKb += (double)Math.Max(0L, main) / 1024.0;
		_heapJobKb += (double)Math.Max(0L, job) / 1024.0;
		_heapTicks++;
	}

	/// <summary>Fold restarts of the breast volumes already logged.</summary>
	private int _foldLogged;

	/// <summary>Debug log of the breast volumes' starts again, once a
	/// second: what they were at the last look (-1: no look yet).</summary>
	private int _restartAsked = -1;

	private int _restartJump;

	private int _restartRunaway;

	private float _restartAt;

	private void PollSettle()
	{
		float unscaledTime = Time.unscaledTime;
		if (_settleAt > 0f && unscaledTime >= _settleAt && unscaledTime - LastReloadAt >= 2.5f)
		{
			if (PendingRebuild || _meshStableFrames < 30)
			{
				_settleAt = unscaledTime + 0.5f;
			}
			else
			{
				_settleAt = 0f;
				if (SbMain.GloballyEnabled && (Mune.Active || Siri.Active || ExtraActive))
				{
					SbMain.Log.LogInfo("[SoftBody] " + base.name + " the scene has settled: rebuilding once (what switching the parts off and on did by hand)");
					RequestRebuild("settle after load");
				}
			}
		}
		LogFoldResets();
		LogRestarts();
		LogTimeline();
		if (!(_postBuildAt >= 0f))
		{
			return;
		}
		// The windows after a build are the build's: a character the plugin
		// is off for, or one with nothing built, has none.
		if (!PhysicsOn || !_built)
		{
			_postBuildAt = -1f;
			return;
		}
		float num = 0f;
		for (int i = 0; i < LowerRegions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = LowerRegions[i];
			if (sbSkinRegion != null && sbSkinRegion.Shell != null)
			{
				num = Mathf.Max(num, sbSkinRegion.Shell.MaxDevMm);
			}
		}
		for (int j = 0; j < Bulks.Count; j++)
		{
			SbBulk sbBulk = Bulks[j];
			if (sbBulk != null && sbBulk.SoftMesh != null && sbBulk.SoftMesh.Shell != null)
			{
				num = Mathf.Max(num, sbBulk.SoftMesh.Shell.MaxDevMm);
			}
		}
		_postBuildPeak = Mathf.Max(_postBuildPeak, num);
		// Count what the cloth floor does from 2 s after the build on.
		if (unscaledTime - _postBuildAt > 2f && !SbSkin.FloorStatOn && unscaledTime - _postBuildAt <= 8f)
		{
			Array.Clear(SbSkin.FloorStat, 0, SbSkin.FloorStat.Length);
			SbSkin.FloorStatOn = true;
		}
		if (unscaledTime - _postBuildAt > 10f && unscaledTime - _postBuildAt <= 20f)
		{
			if (_perfFrames == 0)
			{
				_perfMainMs = (_perfFrameMs = (_perfBoneMs = 0f));
				_perfJob0 = PerfJobMs;
				_perfJoin0 = PerfJoinMs;
				_perfContact0 = PerfContactMs;
				_perfObjects0 = PerfObjectsMs;
				_perfApply0 = PerfApplyMs;
				_perfFrameJobs0 = PerfFrameJobs;
				_perfSolves0 = PerfSolves;
				Array.Copy(PerfSeg, _perfSeg0, PerfSeg.Length);
				_perfUpdate0 = PerfUpdateMs;
				_perfGui0 = SbMain.PerfGuiMs;
				_perfMainPeak = 0f;
				_perfGc0 = GC.CollectionCount(0);
				_perfMem = GC.GetTotalMemory(forceFullCollection: false);
				_perfAllocKb = 0.0;
			}
			_perfMainMs += LastLateUpdateMs;
			_perfMainPeak = Math.Max(_perfMainPeak, LastLateUpdateMs);
			long mem = GC.GetTotalMemory(forceFullCollection: false);
			if (mem > _perfMem)
			{
				_perfAllocKb += (double)(mem - _perfMem) / 1024.0;
			}
			_perfMem = mem;
			_perfFrameMs += Time.unscaledDeltaTime * 1000f;
			_perfBoneMs += KK_BellyThighPhysics.JiggleDriver.SimMs;
			_perfFrames++;
		}
		if (unscaledTime - _postBuildAt > 8f && !_floorLogged)
		{
			_floorLogged = true;
			bool counted = SbSkin.FloorStatOn;
			SbSkin.FloorStatOn = false;
			int[] f = SbSkin.FloorStat;
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " 8 s after the build: the mesh moved up to " + _postBuildPeak.ToString("F1") + " mm" + ((_postBuildPeak <= 0.01f) ? " (it stood still)" : "") + (counted ? ("; clothes floor (6 s): pushed out " + f[0] + " (" + f[2] + " of them inside the skin in the game's pose), already clear " + f[1] + ", skipped: corner not simulated " + f[3] + ", flat " + f[4] + ", out of reach " + f[5]) : ""));
		}
		if (unscaledTime - _postBuildAt > 20f && !_perfLogged)
		{
			_perfLogged = true;
			string perf = PerfLine();
			if (perf.Length != 0)
			{
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " frame cost 10-20 s after the build" + perf);
			}
		}
		HeapWindow = SbMain.DiagnosticLogEnabled && unscaledTime - _postBuildAt > 20f && unscaledTime - _postBuildAt <= 30f;
		if (HeapWindow)
		{
			long heap = GC.GetTotalMemory(forceFullCollection: false);
			if (_heapFrames == 0)
			{
				_heapGc0 = GC.CollectionCount(0);
				_heapProcKb = 0.0;
			}
			else if (heap > _heapMem)
			{
				_heapProcKb += (double)(heap - _heapMem) / 1024.0;
			}
			_heapMem = heap;
			_heapFrames++;
		}
		if (unscaledTime - _postBuildAt > (SbMain.DiagnosticLogEnabled ? 30f : 20f))
		{
			_postBuildAt = -1f;
			HeapWindow = false;
			if (_heapTicks > 0 && _heapFrames > 1)
			{
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " heap 20-30 s after the build, read alone in " + _heapTicks + " ticks (no other work of the plugin running): main thread " + (_heapMainKb / (double)_heapTicks).ToString("F1") + " KB + worker job " + (_heapJobKb / (double)_heapTicks).ToString("F1") + " KB per tick; whole process " + (_heapProcKb / (double)(_heapFrames - 1)).ToString("F0") + " KB per frame, garbage collections " + (GC.CollectionCount(0) - _heapGc0));
			}
		}
	}

	/// <summary>The frame cost measured after the build, ms per frame.</summary>
	private string PerfLine()
	{
		if (_perfFrames <= 0)
		{
			return "";
		}
		float n = _perfFrames;
		float frame = _perfFrameMs / n;
		return ", ms per frame (Performance " + SbPerfTune.ModeNames[SbPerfTune.Mode] + "): mesh main thread " + (_perfMainMs / n).ToString("F2") + " (peak " + _perfMainPeak.ToString("F1") + "; before the contact " + Seg(0, n) + ", contact capture " + ((PerfContactMs - _perfContact0) / n).ToString("F2") + " (scene objects " + ((PerfObjectsMs - _perfObjects0) / n).ToString("F2") + "), skin matrices and pose " + Seg(1, n) + ", skin tables " + Seg(2, n) + ", body shading snapshot " + Seg(3, n) + ", clothes prepare " + Seg(4, n) + ", hand-off to the worker " + Seg(5, n) + "; frame job on " + (PerfFrameJobs - _perfFrameJobs0) + " of " + (PerfSolves - _perfSolves0) + " solves in " + _perfFrames + " frames), uploads " + ((PerfApplyMs - _perfApply0) / n).ToString("F2") + ", waiting for the worker " + ((PerfJoinMs - _perfJoin0) / n).ToString("F2") + ", worker job " + ((PerfJobMs - _perfJob0) / n).ToString("F2") + ", this character's Update " + ((PerfUpdateMs - _perfUpdate0) / n).ToString("F2") + ", plugin window " + ((SbMain.PerfGuiMs - _perfGui0) / n).ToString("F2") + ", bones (all characters) " + (_perfBoneMs / n).ToString("F2") + ", garbage collections " + (GC.CollectionCount(0) - _perfGc0) + " (allocated " + (_perfAllocKb / (double)n).ToString("F0") + " KB per frame), whole frame " + frame.ToString("F1") + " (" + ((frame > 0f) ? (1000f / frame) : 0f).ToString("F0") + " fps)";
	}

	private string Seg(int i, float n)
	{
		return ((PerfSeg[i] - _perfSeg0[i]) / n).ToString("F2");
	}

	/// <summary>A breast volume started again because it stayed
	/// folded (SbVolume.FoldResets) - logged, so a "stuck" report can be
	/// matched against the log.</summary>
	private void LogFoldResets()
	{
		int total = 0;
		for (int i = 0; i < Bulks.Count; i++)
		{
			SbVolume v = Bulks[i]?.SoftMesh?.Shell?.Volume;
			if (v != null)
			{
				total += v.FoldResets;
			}
		}
		if (total < _foldLogged)
		{
			_foldLogged = total;
		}
		else if (total > _foldLogged)
		{
			_foldLogged = total;
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " a breast stayed folded into itself for half a second - started again from its shape (" + total + " since the build)");
		}
	}

	/// <summary>Debug mode: a breast started again several times in a
	/// second stands still and takes no contact for as long as that goes
	/// on - logged with what started it (asked: its tissue was set up
	/// again; a jump: the body moved half a metre or turned 60 degrees in
	/// a frame; a runaway: the solve blew up or stayed folded).</summary>
	private static bool _timelineLooked;

	private static Func<bool> _timelinePlaying;

	private bool _timelineSeen;

	private float _timelineLineAt;

	/// <summary>Timeline (when installed) is playing; read for the Debug
	/// log only. Its type is looked up once, in the assembly of its plugin
	/// - a search of every assembly would log the ones that cannot be read.</summary>
	private static bool TimelinePlaying()
	{
		if (!_timelineLooked)
		{
			_timelineLooked = true;
			try
			{
				if (BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue("com.joan6694.illusionplugins.timeline", out var info) && info != null && info.Instance != null)
				{
					Type t = info.Instance.GetType().Assembly.GetType("Timeline.Timeline", throwOnError: false);
					PropertyInfo pi = (t != null) ? t.GetProperty("isPlaying", BindingFlags.Public | BindingFlags.Static) : null;
					MethodInfo get = (pi != null) ? pi.GetGetMethod() : null;
					if (get != null)
					{
						_timelinePlaying = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), get);
					}
				}
			}
			catch
			{
				_timelinePlaying = null;
			}
		}
		try
		{
			return _timelinePlaying != null && _timelinePlaying();
		}
		catch
		{
			return false;
		}
	}

	/// <summary>Debug mode: a line when a Timeline starts or stops playing
	/// and every 2 s while it plays, of what this character's soft parts do
	/// - built or waiting for a rebuild, each part awake or resting (and what
	/// woke it), how fast it moves, what drives it, its restarts and its
	/// touches - so a part that stands still while a Timeline plays shows
	/// why in the log.</summary>
	private void LogTimeline()
	{
		if (!SbMain.DiagnosticLogEnabled)
		{
			_timelineSeen = false;
			return;
		}
		bool playing = TimelinePlaying();
		float now = Time.unscaledTime;
		if (playing != _timelineSeen)
		{
			_timelineSeen = playing;
			_timelineLineAt = now;
			JoinForSample("timeline line");
			SbMain.Log.LogInfo("[SoftBody][Timeline] " + base.name + (playing ? " Timeline started playing: " : " Timeline stopped: ") + SoftPartsState());
		}
		else if (playing && now - _timelineLineAt >= 2f)
		{
			_timelineLineAt = now;
			// The peaks are reset here and raised by the solve: no job may
			// run on them meanwhile.
			JoinForSample("timeline line");
			SbMain.Log.LogInfo("[SoftBody][Timeline] " + base.name + " playing: " + SoftPartsState());
		}
	}

	private string SoftPartsState()
	{
		StringBuilder sb = new StringBuilder();
		sb.Append(_built ? "built" : "not built").Append(PendingRebuild ? ", rebuild waiting" : "").Append(_emergencyDisabled ? ", stopped after an error" : "");
		for (int i = 0; i < Bulks.Count; i++)
		{
			SbBulk b = Bulks[i];
			SbVolume v = b?.SoftMesh?.Shell?.Volume;
			if (b == null || v == null || v.Motion == null || v.Core == null || v is SbLowerTissueVolume)
			{
				continue;
			}
			sb.Append(" | ").Append(b.GroupKey).Append(b.Suspended ? " suspended" : (SbUI.IsGroupDisabled(b) ? " off" : (v.Asleep ? " resting" : (v.CageRest ? " flesh resting, touch solved" : " awake"))));
			sb.Append(" (woke: ").Append(v.LastDisturb).Append("), moves ").Append((v.Motion.MaxSpeed * 1000f).ToString("F1")).Append(" mm/s, body drive ").Append(v.Core.InputPeak.ToString("F2"));
			sb.Append(", restarts asked ").Append(v.ResetRequested).Append(" jump ").Append(v.ResetTranslation + v.ResetRotation).Append(" runaway ").Append(v.ResetEmergency);
		}
		if (Mune != null && !Mune.Active)
		{
			sb.Append(" | breasts off for this character (the game's own breast bones move them)");
		}
		for (int j = 0; j < LowerRegions.Count; j++)
		{
			SbSkinRegion r = LowerRegions[j];
			SbLowerTissue lt = r?.LowerTissue;
			if (lt == null)
			{
				continue;
			}
			sb.Append(" | ").Append((r.Bulk != null) ? r.Bulk.GroupKey : "?").Append(lt.Asleep ? " resting" : " awake");
			sb.Append(", body acceleration ").Append(lt.LastIntensity.ToString("F2")).Append(" m/s2");
			// The flesh's answer to it: the largest swing of a node inside
			// the flesh since the last line (the skin over it moves by its
			// build share of that) and the largest share of its own room a
			// node took (the knee starts at 100%; the nodes with the
			// smallest rooms read highest).
			sb.Append(", flesh swings up to ").Append(SbUnits.LenToMm(lt.PeakDisplacement / SbSkin.LowerBindScale).ToString("F1")).Append(" mm inside (a node up to ").Append((lt.PeakRoomShare * 100f).ToString("F0")).Append("% of its room)");
			lt.PeakDisplacement = 0f;
			lt.PeakRoomShare = 0f;
			// How the flesh is held: the damping bracing adds under a strong
			// motion (x1 = none) and the tone's stiffening.
			sb.Append(", braced x").Append(lt.BraceDampingNow().ToString("F1")).Append(" damping, tone x").Append(lt.Tone.ToString("F2"));
			sb.Append(", touched nodes ").Append(lt.ContactNodes).Append(lt.BendActive ? ", bent" : "");
		}
		// The bone zones: each one's largest drawn swing and how far its
		// reach scaled it down (x0.10 = the motion asked ten times the
		// zone's ceiling, the swing parks at the ceiling).
		List<KK_BellyThighPhysics.BellyThighPhysicsController> jellies = KK_BellyThighPhysics.JiggleDriver.ActiveControllers;
		for (int k = 0; k < jellies.Count; k++)
		{
			if (jellies[k] != null && jellies[k].ChaControl == base.ChaControl)
			{
				jellies[k].AppendTimelineZones(sb);
				break;
			}
		}
		return sb.ToString();
	}

	private void LogRestarts()
	{
		if (!SbMain.DiagnosticLogEnabled)
		{
			_restartAsked = -1;
			return;
		}
		float now = Time.unscaledTime;
		if (_restartAsked >= 0 && now - _restartAt < 1f)
		{
			return;
		}
		int asked = 0;
		int jump = 0;
		int runaway = 0;
		for (int i = 0; i < Bulks.Count; i++)
		{
			SbVolume v = Bulks[i]?.SoftMesh?.Shell?.Volume;
			if (v != null)
			{
				asked += v.ResetRequested;
				jump += v.ResetTranslation + v.ResetRotation;
				runaway += v.ResetEmergency;
			}
		}
		if (_restartAsked >= 0 && asked >= _restartAsked && jump >= _restartJump && runaway >= _restartRunaway)
		{
			int a = asked - _restartAsked;
			int j = jump - _restartJump;
			int r = runaway - _restartRunaway;
			if (a + j + r >= 5)
			{
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " the breasts started again " + (a + j + r) + " times in " + (now - _restartAt).ToString("0.0") + " s (asked " + a + ", a jump of the body " + j + ", a runaway " + r + ") - while that goes on they stand still and take no contact");
			}
		}
		_restartAsked = asked;
		_restartJump = jump;
		_restartRunaway = runaway;
		_restartAt = now;
	}

	private void PollExtraRegions()
	{
		Thigh.CharacterOff = !PhysicsOn;
		bool calfChanged = false;
		for (int seg = 1; seg <= SbGame.BellySegment; seg++)
		{
			SbGroupSettings sbGroupSettings = SegmentSettings(seg);
			sbGroupSettings.CharacterOff = !PhysicsOn;
			if (sbGroupSettings.LastEnabled != sbGroupSettings.Active)
			{
				sbGroupSettings.LastEnabled = sbGroupSettings.Active;
				calfChanged = true;
			}
		}
		UpdateLowerActivity();
		// Segment switches come in bursts (an area switch, a preset for every
		// zone): one rebuild once they stop, not one per frame.
		if (_segSwitchPending && Time.frameCount - _segSwitchAt >= 10)
		{
			_segSwitchPending = false;
			if (SbMain.GloballyEnabled && _lastBuildFrame < _segSwitchAt)
			{
				RequestRebuild("Calf switch");
			}
		}
		if (Thigh.LastEnabled == Thigh.Active && !calfChanged)
		{
			return;
		}
		Thigh.LastEnabled = Thigh.Active;
		if (calfChanged)
		{
			// A segment lattice is built only while its segment is on. A build
			// that is still to come reads the new state anyway: a second one a
			// few frames after it would only rebuild the character in the
			// middle of the load.
			if (_built && !PendingRebuild)
			{
				_segSwitchAt = Time.frameCount;
				_segSwitchPending = true;
			}
			return;
		}
		if (SbMain.GloballyEnabled)
		{
			bool active = false;
			QueryExtraActive(ref active);
			if (_built && !PendingRebuild && active && LowerModelComplete())
			{
				SbMain.LogDetail("[SoftBody] " + base.name + " Thigh switch: no rebuild (the lower model stays; its tabs follow it each frame)");
			}
			else
			{
				RequestRebuild("Thigh switch");
			}
		}
	}

	private void BuildExtraRegions(SbOriginalMeshData original)
	{
		if (!ExtraActive)
		{
			return;
		}
		UpdateLowerActivity();
		// The belly's lattice owns the belly's bones while it is on; the
		// lower-body lattices leave their skin to it.
		bool bellyOwn = Belly != null && Belly.Active;
		BellyOwnsSkin = bellyOwn;
		SbLowerMeshInput input = SbSkin.LowerInput(original, bellyOwn);
		for (int i = 0; i < 2; i++)
		{
			SbSkinRegion sbSkinRegion = SbSkin.BuildLower(this, original, input, i == 0);
			if (sbSkinRegion != null)
			{
				LowerRegions.Add(sbSkinRegion);
			}
		}
		for (int seg = 1; seg <= SbGame.BellySegment; seg++)
		{
			SbGroupSettings sbGroupSettings = SegmentSettings(seg);
			if (sbGroupSettings == null || !sbGroupSettings.Active)
			{
				continue;
			}
			int sides = (SbGame.SegmentSided(seg) ? 2 : 1);
			for (int j = 0; j < sides; j++)
			{
				SbLowerMeshInput input2 = SbSkin.SegmentInput(input, seg, j == 0);
				SbSkinRegion sbSkinRegion2 = SbSkin.BuildLower(this, original, input2, j == 0, seg);
				if (sbSkinRegion2 != null)
				{
					LowerRegions.Add(sbSkinRegion2);
				}
			}
		}
		HasExtraPhysics = LowerRegions.Count > 0;
	}

	private void ReleaseExtraRegions()
	{
		LowerRegions.Clear();
	}

	private void SaveExtraRegions(Dictionary<string, object> data)
	{
		WriteGroup(data, "thigh", Thigh);
		for (int seg = 1; seg <= SbGame.BellySegment; seg++)
		{
			WriteGroup(data, SegmentPrefixes[seg], SegmentSettings(seg));
		}
	}

	private void LoadExtraRegions(Dictionary<string, object> data, bool keep)
	{
		if (!keep)
		{
			Thigh = SbRegions.CreateStandard(2);
			if (data != null && data.ContainsKey("thigh.Enabled"))
			{
				ReadGroup(data, "thigh", Thigh);
			}
			if (data == null || !data.ContainsKey("siri.Enabled"))
			{
				Siri = SbRegions.CreateStandard(1);
			}
			if (data != null && data.ContainsKey("siri.Enabled") && !data.ContainsKey("siri.Lower Model"))
			{
				SbRegions.ApplyLowerDefaults(Siri, thigh: false);
			}
			if (data != null && data.ContainsKey("thigh.Enabled") && !data.ContainsKey("thigh.Lower Model"))
			{
				SbRegions.ApplyLowerDefaults(Thigh, thigh: true);
			}
			// After the defaults above, which carry the older tissue map.
			SbRegions.UpgradeLimbMap(Thigh);
			SbRegions.UpgradeThighDirections(Thigh);
			for (int seg = 1; seg <= SbGame.BellySegment; seg++)
			{
				SbGroupSettings sbGroupSettings = SbRegions.CreateStandard(seg + 2);
				string pre = SegmentPrefixes[seg];
				if (data != null && data.ContainsKey(pre + ".Enabled"))
				{
					ReadGroup(data, pre, sbGroupSettings);
					SbRegions.UpgradeLimbMap(sbGroupSettings);
				}
				SetSegmentSettings(seg, sbGroupSettings);
			}
			// Older saves at Some / Many: the stronger levels.
			// Only saves without styles (no ".Physics Style"): a Soft
			// thigh would turn into Standard at every load while it still
			// showed Soft.
			if (data != null && data.ContainsKey("thigh.Enabled") && !data.ContainsKey("thigh.Physics Style"))
			{
				SbUI.UpgradeMeshLevel(Thigh, 2);
				SbUI.UpgradeMeshToStandard(Thigh, 2);
			}
			for (int seg2 = 1; seg2 <= SbGame.BellySegment; seg2++)
			{
				if (data != null && data.ContainsKey(SegmentPrefixes[seg2] + ".Enabled") && !data.ContainsKey(SegmentPrefixes[seg2] + ".Physics Style"))
				{
					SbUI.UpgradeMeshLevel(SegmentSettings(seg2), seg2 + 2);
					SbUI.UpgradeMeshToStandard(SegmentSettings(seg2), seg2 + 2);
				}
			}
		}
	}

	private void GetExtraSettings(int region, ref SbGroupSettings settings)
	{
		if (region == 2)
		{
			settings = Thigh;
		}
		if (region >= 3 && region <= SbGame.BellySegment + 2)
		{
			settings = SegmentSettings(region - 2);
		}
		if (region == 16)
		{
			settings = Mune;
		}
	}

	internal SbGroupSettings GetGroupSettings(int region)
	{
		SbGroupSettings settings = region switch
		{
			1 => Siri, 
			0 => Mune, 
			_ => null, 
		};
		GetExtraSettings(region, ref settings);
		return settings;
	}

	internal SbGroupSettings GetGroupSettings(bool isMune)
	{
		if (!isMune)
		{
			return Siri;
		}
		return Mune;
	}

	/// <summary>Debug mode's heap sample: waits for this character's worker
	/// job without counting the wait as the frame's own.</summary>
	internal void JoinForSample(string reason = "heap sample")
	{
		float live = LiveJoinMs;
		float perf = PerfJoinMs;
		JoinPendingShellJob(reason);
		LiveJoinMs = live;
		PerfJoinMs = perf;
	}

	internal void JoinPendingShellJob(string reason)
	{
		if (AsyncJob == null || !AsyncJob.Pending)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		bool hang;
		bool flag = SbShellAsync.Join(AsyncJob, out hang);
		float joinMs = (Time.realtimeSinceStartup - realtimeSinceStartup) * 1000f;
		LiveJoinMs += joinMs;
		PerfJoinMs += joinMs;
		if (!hang)
		{
			for (int i = 0; i < AsyncJob.Count; i++)
			{
				AsyncJob.Regions[i] = null;
			}
			AsyncJob.Count = 0;
		}
		if (hang)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " async shell job Join timed out (" + reason + "). Emergency-stopping the whole plugin");
			SbSkin.TriggerAsyncHangEmergencyStop(reason, AsyncJob.Error);
		}
		else if (!flag && AsyncJob.Error != null)
		{
			SbMain.LogThrottledException("SbShellAsync(" + reason + ")", AsyncJob.Error);
		}
	}

	internal void ResetLiveWindow()
	{
		LiveSkinMs = (LiveChainMs = (LiveMorphMs = (LiveShellMs = (LiveXferMs = (LiveNrmMs = (LiveWriteMs = (LiveClothMs = (LiveTotalMs = 0f))))))));
		LiveFrames = 0;
		LiveApplyBodyMs = (LiveApplyClothMs = 0f);
		LiveUploadSkipsWin = 0;
		LiveFixedMs = 0f;
		LiveFixedSteps = 0;
		LiveExceptionCount = 0;
		LiveResetCount = 0;
		LiveJoinMs = 0f;
		LiveLateFrames = (LiveJobs = 0);
		LiveJobQueueMs = (LiveJobSkinMs = (LiveJobSolveMs = (LiveJobMapMs = (LiveJobMs = (LiveJobMaxMs = (LiveApplyMs = 0f))))));
	}

	internal string DescribeSettingsLine()
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		stringBuilder.Append("[SoftBody][Settings] ").Append(base.name);
		AppendGroup(stringBuilder, " Mune", Mune, MuneUnit);
		AppendGroup(stringBuilder, " Siri", Siri, SiriUnit);
		stringBuilder.Append(" | ").Append(SbMain.DescribeLayerCfg());
		return stringBuilder.ToString();
	}

	private static void AppendGroup(StringBuilder sb, string label, SbGroupSettings g, SbRegionUnit unit)
	{
		if (g != null)
		{
			sb.Append(label).Append(g.Active ? "" : "(OFF)").Append(" massOffset=")
				.Append(g.MassOffset.ToString("F2"))
				.Append(" softness=")
				.Append(g.JointPhysicsSoftness.ToString("F0"))
				.Append(" quick=")
				.Append(g.QuicknessOffset.ToString("F2"))
				.Append(" bounce=")
				.Append(g.Bounce.ToString("F2"))
				.Append(" root=")
				.Append(g.RootFirmness.ToString("F2"))
				.Append(" tip=")
				.Append(g.TipLag.ToString("F2"))
				.Append(" surfaceRatio=")
				.Append(g.SurfaceSoftnessRatio.ToString("F2"))
				.Append(" internalContrast=")
				.Append(g.InternalContrast.ToString("F0"))
				.Append(" fiberSupport=")
				.Append(g.FiberSupport.ToString("F0"))
				.Append(" viscosity=")
				.Append(g.TissueViscosity.ToString("F1"))
				.Append(" response=")
				.Append(g.ResponseSharpness.ToString("F1"))
				.Append(" stretch=")
				.Append(g.Stretch.ToString("F2"))
				.Append(" squash=")
				.Append(g.Squash.ToString("F2"))
				.Append(" sway=")
				.Append(g.Sway.ToString("F2"));
		}
	}

	internal void AccumulateStageTimings(float pureSkinMs, float shellSolveMs, float normalTangentMs, float meshWriteMs, float clothMs, float transferMs)
	{
		StageLateUpdateTotalMs += LastLateUpdateMs;
		StagePureSkinMs += pureSkinMs;
		StageShellSolveMs += shellSolveMs;
		StageTransferMs += transferMs;
		StageNormalTangentMs += normalTangentMs;
		StageMeshWriteMs += meshWriteMs;
		StageClothMs += clothMs;
		StageFrameCount++;
		LiveSkinMs += pureSkinMs;
		LiveShellMs += shellSolveMs;
		LiveXferMs += transferMs;
		LiveNrmMs += normalTangentMs;
		LiveWriteMs += meshWriteMs;
		LiveClothMs += clothMs;
		LiveChainMs += LastChainMs;
		LiveMorphMs += LastMorphMs;
		LiveTotalMs += LastLateUpdateMs;
		LiveFrames++;
	}

	internal void ResetDiagnosticPeaks()
	{
		PeakSoftDispMm = 0f;
		PeakLateUpdateMs = 0f;
		PeakFixedUpdateMs = 0f;
		StagePureSkinMs = 0f;
		StageShellSolveMs = 0f;
		StageNormalTangentMs = 0f;
		StageMeshWriteMs = 0f;
		StageClothMs = 0f;
		StageFrameCount = 0;
		StageTransferMs = 0f;
		StageLateUpdateTotalMs = 0f;
	}

	internal void RequestResetJoints()
	{
		for (int i = 0; i < Bulks.Count; i++)
		{
			RequestResetJoints(Bulks[i]);
		}
	}

	internal void RequestResetJoints(SbBulk bulk)
	{
		if (bulk != null && bulk.SoftMesh != null)
		{
			SbGroupSettings sbGroupSettings = (bulk.IsMune ? Mune : Siri);
			if (sbGroupSettings != null && sbGroupSettings.Active)
			{
				bulk.SoftMesh.PendingReset = true;
			}
		}
	}

	protected override void Start()
	{
		base.Start();
		if (!LiveCharas.Contains(this))
		{
			LiveCharas.Add(this);
			FarPhase = farPhases++ % 6;
		}
		StartCoroutine(DelayedBuild());
	}

	private IEnumerator DelayedBuild()
	{
		//yield-return decompiler failed: Unexpected instruction in Iterator.Dispose()
		return new _003CDelayedBuild_003Ed__110(0)
		{
			_003C_003E4__this = this
		};
	}

	private Mesh CurrentBodyMesh()
	{
		SkinnedMeshRenderer skinnedMeshRenderer = SbGame.BodyRenderer(base.ChaControl);
		if (!(skinnedMeshRenderer != null))
		{
			return null;
		}
		return skinnedMeshRenderer.sharedMesh;
	}

	/// <summary>
	/// Studio Soft Body taking this character, or letting her go: on it, all
	/// this plugin put on her goes at once, as when she is switched off, and
	/// nothing is built until it lets go (PhysicsOn); its mesh on her renderer
	/// is never touched (SbStudioSoftBody). A character the plugin is not
	/// switched on for is not looked at.
	/// </summary>
	private void PollStudioSoftBody()
	{
		bool holds = CharacterEnabled && SbStudioSoftBody.Holds(base.ChaControl, (BodySmr != null) ? BodySmr : SbGame.BodyRenderer(base.ChaControl));
		if (holds == StudioSoftBodyHolds)
		{
			return;
		}
		StudioSoftBodyHolds = holds;
		if (holds)
		{
			SbMain.Log.LogInfo("[IsvratJelly] " + base.name + ": Studio Soft Body has this character - the physics here stands paused for her (mesh and bones) until Studio Soft Body lets her go");
			if (_built || Bulks.Count > 0 || SbRig.CountBulksForOwner(this) > 0 || HasExtraPhysics)
			{
				TeardownAll();
			}
			_built = false;
			RequestRebuild("Studio Soft Body has this character");
		}
		else if (CharacterEnabled)
		{
			SbStudioSoftBody.Sweep();
			SbMain.Log.LogInfo("[IsvratJelly] " + base.name + ": Studio Soft Body let her go - the physics here starts again");
			RequestRebuild("Studio Soft Body let go");
		}
	}

	private void PollGroupEnabledChanges()
	{
		if (Mune != null)
		{
			Mune.CharacterOff = !PhysicsOn;
		}
		if (Siri != null)
		{
			Siri.CharacterOff = !PhysicsOn;
		}
		PollOneGroupEnabled(isMune: true, Mune);
		PollOneGroupEnabled(isMune: false, Siri);
		PollExtraRegions();
	}

	private void PollOneGroupEnabled(bool isMune, SbGroupSettings g)
	{
		if (g == null || g.LastEnabled == g.Active)
		{
			return;
		}
		bool flag = (g.LastEnabled = g.Active);
		if (!SbMain.GloballyEnabled)
		{
			return;
		}
		if (_emergencyDisabled)
		{
			if (flag)
			{
				ClearEmergencyAndRebuild((isMune ? "Mune" : "Siri") + "-group OFF->ON");
			}
		}
		else
		{
			OnGroupEnabledChanged(isMune, flag);
		}
	}

	protected override void Update()
	{
		long at = Stopwatch.GetTimestamp();
		try
		{
			UpdateCore();
		}
		finally
		{
			PerfUpdateMs += (float)((double)(Stopwatch.GetTimestamp() - at) * 1000.0 / (double)Stopwatch.Frequency);
		}
	}

	private void UpdateCore()
	{
		base.Update();
		if (CharacterEnabled)
		{
			_everEnabled = true;
		}
		try
		{
			PollStudioSoftBody();
		}
		catch (Exception e0)
		{
			RecordExceptionAndMaybeEmergencyDisable("Update(Studio Soft Body check)", e0);
		}
		RefreshMeshGains();
		try
		{
			// Breasts and butt left on the bone engine go over to the
			// one mode (the mesh) before the toggle detection sees the change.
			SbUI.HandOneModeToMesh(this, _gainSource);
			PollGroupEnabledChanges();
		}
		catch (Exception e)
		{
			RecordExceptionAndMaybeEmergencyDisable("Update(group enable toggle detection)", e);
		}
		if (_emergencyDisabled)
		{
			if (PendingRebuildDue)
			{
				ClearEmergencyAndRebuild(_rebuildReason ?? "pending rebuild request");
			}
			if (_emergencyDisabled)
			{
				return;
			}
		}
		TrackLoadMesh();
		if (PendingRebuildDue)
		{
			ConsumePendingRebuild();
		}
		Mesh mesh = CurrentBodyMesh();
		if (mesh != null && mesh == _lastObservedMesh)
		{
			_meshStableFrames++;
		}
		else
		{
			_meshStableFrames = 0;
			_lastObservedMesh = mesh;
		}
		PollSettle();
		if (!SbMain.GloballyEnabled || (!Mune.Active && !Siri.Active && !ExtraActive) || !_builtOnce)
		{
			return;
		}
		if (_built)
		{
			try
			{
				PollSettingChanges();
				FlushPendingSettingLogs();
				PollRestShapeRebuild();
				PollShapeRebuild();
			}
			catch (Exception e2)
			{
				RecordExceptionAndMaybeEmergencyDisable("Update(settings change detection)", e2);
			}
		}
		if (_built && BodySmr != null)
		{
			try
			{
				if (SbSoft.CheckTopologyChanged(BodySmr, body: true))
				{
					TeardownAll();
					_built = false;
					_rebuildReason = "body mesh generation switch: " + SbSoft.LastTopologyChangeReason;
					SbMain.Log.LogInfo("[SoftBody] " + base.name + " body mesh generation switch detected (" + SbSoft.LastTopologyChangeReason + "). Discarded immediately (rebuild waits for the mesh to settle. retry count unchanged=" + _retryCount + "/" + 10 + ")");
				}
				else
				{
					_clothSyncTimer -= Time.deltaTime;
					if (_clothSyncTimer <= 0f)
					{
						_clothSyncTimer = 0.5f;
						PollBodyShapes();
						SbCloth.SyncForCharacter(this, base.ChaControl, waitUntilSettled: true);
					}
				}
				return;
			}
			catch (Exception e3)
			{
				RecordExceptionAndMaybeEmergencyDisable("Update(mesh diff handling)", e3);
				return;
			}
		}
		if (_built || _retryExhausted || PendingRebuild || _lastBuildFrame == Time.frameCount)
		{
			return;
		}
		_retryTimer -= Time.deltaTime;
		if (!(_retryTimer <= 0f))
		{
			return;
		}
		if (_meshStableFrames < 60)
		{
			_retryTimer = 1f;
			return;
		}
		_retryCount++;
		if (_retryCount > 10)
		{
			_retryExhausted = true;
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " build retry limit (" + 10 + "x) reached. No further automatic retries");
		}
		else
		{
			_retryTimer = Mathf.Min(60f, 5f * (float)_retryCount);
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " retry " + _retryCount + "/" + 10);
			_rebuildReason = "build retry " + _retryCount + "/" + 10;
			RebuildAll();
		}
	}

	internal void MarkSettingsApplied()
	{
		_appliedMune = SbAppliedSettings.From(Mune);
		_appliedSiri = SbAppliedSettings.From(Siri);
	}

	private void PollSettingChanges()
	{
		bool flag = HasAnyChange(_appliedMune, Mune);
		bool flag2 = HasAnyChange(_appliedSiri, Siri);
		if (flag || flag2)
		{
			if (flag && !_pendingMuneLog.Active)
			{
				_pendingMuneLog.Active = true;
				_pendingMuneLog.Start = _appliedMune;
				_pendingMuneLog.OpenTime = Time.unscaledTime;
			}
			if (flag2 && !_pendingSiriLog.Active)
			{
				_pendingSiriLog.Active = true;
				_pendingSiriLog.Start = _appliedSiri;
				_pendingSiriLog.OpenTime = Time.unscaledTime;
			}
			ApplyGroupStates();
		}
	}

	private void FlushPendingSettingLogs()
	{
		float unscaledTime = Time.unscaledTime;
		if (_pendingMuneLog.Active && unscaledTime - _pendingMuneLog.OpenTime >= 0.5f)
		{
			FlushOneSettingLog("Mune", ref _pendingMuneLog, Mune, MuneUnit);
		}
		if (_pendingSiriLog.Active && unscaledTime - _pendingSiriLog.OpenTime >= 0.5f)
		{
			FlushOneSettingLog("Siri", ref _pendingSiriLog, Siri, SiriUnit);
		}
	}

	private void FlushOneSettingLog(string label, ref SbPendingSettingLog pending, SbGroupSettings g, SbRegionUnit unit)
	{
		pending.Active = false;
		if (SbMain.DiagnosticLogEnabled)
		{
			string text = DescribeChanges(pending.Start, g);
			if (text != null)
			{
				SbMain.Log.LogInfo("[SoftBody] Settings change detected (0.5s coalescing): " + base.name + " " + label + " " + text);
				SbMain.Log.LogInfo(DescribeSettingsLine());
			}
		}
	}

	private static bool HasAnyChange(SbAppliedSettings a, SbGroupSettings g)
	{
		if (!a.Valid)
		{
			return true;
		}
		if (!Changed(a.JointPhysicsSoftness, g.JointPhysicsSoftness) && !Changed(a.QuicknessOffset, g.QuicknessOffset) && !Changed(a.MassOffset, g.MassOffset) && !Changed(a.RootFirmness, g.RootFirmness) && !Changed(a.TipLag, g.TipLag) && !Changed(a.MotionAmount, g.MotionAmount) && !Changed(a.RecoilLoss, g.RecoilLoss) && !Changed(a.LargeMotionDamping, g.LargeMotionDamping) && !Changed(a.SurfaceSoftnessRatio, g.SurfaceSoftnessRatio) && !Changed(a.InternalContrast, g.InternalContrast) && !Changed(a.FiberSupport, g.FiberSupport) && !Changed(a.InternalMobility, g.InternalMobility) && !Changed(a.DirectionalSupport, g.DirectionalSupport) && !Changed(a.ReboundAmount, g.ReboundAmount) && !Changed(a.VerticalCompliance, g.VerticalCompliance) && !Changed(a.HorizontalCompliance, g.HorizontalCompliance) && !Changed(a.ForwardCompliance, g.ForwardCompliance) && !Changed(a.TissueViscosity, g.TissueViscosity) && !Changed(a.ResponseSharpness, g.ResponseSharpness) && !Changed(a.Bounce, g.Bounce) && !Changed(a.Stretch, g.Stretch) && !Changed(a.Squash, g.Squash))
		{
			return Changed(a.Sway, g.Sway);
		}
		return true;
	}

	private static bool Changed(float oldV, float newV)
	{
		return Mathf.Abs(oldV - newV) >= 1E-05f;
	}

	private static string DescribeChanges(SbAppliedSettings a, SbGroupSettings g)
	{
		if (!HasAnyChange(a, g))
		{
			return null;
		}
		if (!a.Valid)
		{
			return "first apply";
		}
		StringBuilder stringBuilder = new StringBuilder();
		AppendIfChanged(stringBuilder, "JointPhysicsSoftness", a.JointPhysicsSoftness, g.JointPhysicsSoftness);
		AppendIfChanged(stringBuilder, "QuicknessOffset", a.QuicknessOffset, g.QuicknessOffset);
		AppendIfChanged(stringBuilder, "MassOffset", a.MassOffset, g.MassOffset);
		AppendIfChanged(stringBuilder, "MotionAmount", a.MotionAmount, g.MotionAmount);
		AppendIfChanged(stringBuilder, "RecoilLoss", a.RecoilLoss, g.RecoilLoss);
		AppendIfChanged(stringBuilder, "LargeMotionDamping", a.LargeMotionDamping, g.LargeMotionDamping);
		AppendIfChanged(stringBuilder, "SurfaceSoftnessRatio", a.SurfaceSoftnessRatio, g.SurfaceSoftnessRatio);
		AppendIfChanged(stringBuilder, "InternalContrast", a.InternalContrast, g.InternalContrast);
		AppendIfChanged(stringBuilder, "FiberSupport", a.FiberSupport, g.FiberSupport);
		AppendIfChanged(stringBuilder, "InternalMobility", a.InternalMobility, g.InternalMobility);
		AppendIfChanged(stringBuilder, "DirectionalSupport", a.DirectionalSupport, g.DirectionalSupport);
		AppendIfChanged(stringBuilder, "ReboundAmount", a.ReboundAmount, g.ReboundAmount);
		AppendIfChanged(stringBuilder, "VerticalCompliance", a.VerticalCompliance, g.VerticalCompliance);
		AppendIfChanged(stringBuilder, "HorizontalCompliance", a.HorizontalCompliance, g.HorizontalCompliance);
		AppendIfChanged(stringBuilder, "ForwardCompliance", a.ForwardCompliance, g.ForwardCompliance);
		AppendIfChanged(stringBuilder, "TissueViscosity", a.TissueViscosity, g.TissueViscosity);
		AppendIfChanged(stringBuilder, "ResponseSharpness", a.ResponseSharpness, g.ResponseSharpness);
		AppendIfChanged(stringBuilder, "RootFirmness", a.RootFirmness, g.RootFirmness);
		AppendIfChanged(stringBuilder, "TipLag", a.TipLag, g.TipLag);
		AppendIfChanged(stringBuilder, "Bounce", a.Bounce, g.Bounce);
		AppendIfChanged(stringBuilder, "Stretch", a.Stretch, g.Stretch);
		AppendIfChanged(stringBuilder, "Squash", a.Squash, g.Squash);
		AppendIfChanged(stringBuilder, "Sway", a.Sway, g.Sway);
		if (stringBuilder.Length <= 0)
		{
			return null;
		}
		return stringBuilder.ToString();
	}

	private static void AppendIfChanged(StringBuilder sb, string key, float oldV, float newV)
	{
		if (!(Mathf.Abs(oldV - newV) < 1E-05f))
		{
			if (sb.Length > 0)
			{
				sb.Append(", ");
			}
			sb.Append(key).Append(' ').Append(oldV.ToString("F3"))
				.Append("→")
				.Append(newV.ToString("F3"));
		}
	}

	internal void ApplyGroupStates()
	{
		ApplyGroupStates(MuneUnit, Mune);
		ApplyGroupStates(SiriUnit, Siri);
		MarkSettingsApplied();
	}

	private void ApplyGroupStates(SbRegionUnit unit, SbGroupSettings s)
	{
		if (unit != null && unit.Ready)
		{
			bool on = s.Enabled;
			ApplySoftMeshActive(unit.Left, on);
			ApplySoftMeshActive(unit.Right, on);
			ApplyTissueActive(unit.Left, s.Enabled);
			ApplyTissueActive(unit.Right, s.Enabled);
		}
	}

	private static void ApplyTissueActive(SbBulk bulk, bool enabled)
	{
		if (bulk != null && !enabled && bulk.Tissue != null)
		{
			bulk.Tissue.Ready = false;
		}
	}

	private void ApplySoftMeshActive(SbBulk bulk, bool on)
	{
		if (bulk != null && bulk.SoftMesh != null)
		{
			bool num = on && !bulk.SoftMesh.Active;
			if (bulk.SoftMesh.Active != on)
			{
				JoinPendingShellJob("ApplySoftMeshActive");
			}
			if (num)
			{
				RequestResetJoints(bulk);
			}
			SbSoftMesh.SetActive(bulk.SoftMesh, on);
		}
	}

	private void BeginRestore()
	{
		_restoreDoneFrame = int.MaxValue;
		_restoreBeginFrame = Time.frameCount;
	}

	private void MarkRestoreDone()
	{
		_restoreDoneFrame = Time.frameCount;
		_restoreBeginFrame = -1;
	}

	internal void RequestRebuild(string reason)
	{
		RequestRebuild(reason, nextFrame: false);
	}

	internal void RequestRebuild(string reason, bool nextFrame)
	{
		_rebuildReason = ((!PendingRebuild || string.IsNullOrEmpty(_rebuildReason) || reason.Contains(_rebuildReason)) ? reason : ((" + " + _rebuildReason + " + ").Contains(" + " + reason + " + ") ? _rebuildReason : (_rebuildReason + " + " + reason)));
		if (nextFrame)
		{
			_rebuildNotBeforeFrame = Math.Max(_rebuildNotBeforeFrame, Time.frameCount + 1);
			_rebuildMeshWait = true;
			_loadMesh = null;
			_loadMeshStable = 0;
			_rebuildWaitLimitFrame = Time.frameCount + 90;
		}
		if (!SbMain.GloballyEnabled)
		{
			PendingRebuild = true;
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " rebuild request (" + reason + ") deferred (global OFF. Handled when switched back ON)");
			return;
		}
		if (!CanStartBuildNow || _emergencyDisabled)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " rebuild request (" + reason + ") deferred (waiting for restore to original to finish. RestoreOriginal done frame=" + _restoreDoneFrame + ")");
		}
		PendingRebuild = true;
	}

	private void TrackLoadMesh()
	{
		if (!_rebuildMeshWait)
		{
			return;
		}
		Mesh mesh = CurrentBodyMesh();
		int num;
		if (mesh != null)
		{
			num = ((mesh == _loadMesh) ? 1 : 0);
			if (num != 0)
			{
				goto IL_0032;
			}
		}
		else
		{
			num = 0;
		}
		_loadMesh = mesh;
		goto IL_0032;
		IL_0032:
		bool flag = TrackLoadShape();
		if (((uint)num & (flag ? 1u : 0u)) != 0)
		{
			_loadMeshStable++;
		}
		else
		{
			_loadMeshStable = 0;
		}
	}

	private void CollectShapeWatch(List<DynamicBone_Ver02> dbs)
	{
		_shapeWatch.Clear();
		if (base.ChaControl == null)
		{
			return;
		}
		if (dbs == null)
		{
			dbs = new List<DynamicBone_Ver02>();
			DynamicBone_Ver02[] componentsInChildren = base.ChaControl.GetComponentsInChildren<DynamicBone_Ver02>(includeInactive: true);
			foreach (DynamicBone_Ver02 dynamicBone_Ver in componentsInChildren)
			{
				if (dynamicBone_Ver == null)
				{
					continue;
				}
				string text = SbGame.GroupKey(dynamicBone_Ver);
				bool flag = text == "Mune_L" || text == "Mune_R";
				if (flag || !(text != "Siri_L") || !(text != "Siri_R"))
				{
					SbGroupSettings sbGroupSettings = (flag ? Mune : Siri);
					if (sbGroupSettings != null && sbGroupSettings.Active)
					{
						dbs.Add(dynamicBone_Ver);
					}
				}
			}
		}
		if (dbs.Count == 0)
		{
			return;
		}
		Dictionary<Transform, int> dictionary = new Dictionary<Transform, int>();
		foreach (DynamicBone_Ver02 db in dbs)
		{
			if (db == null || db.Bones == null)
			{
				continue;
			}
			for (int j = 0; j < db.Bones.Count; j++)
			{
				Transform transform = db.Bones[j];
				if (!(transform == null))
				{
					dictionary.TryGetValue(transform, out var value);
					dictionary[transform] = value + 1;
				}
			}
		}
		List<Transform[]> list = new List<Transform[]>();
		List<Transform> list2 = new List<Transform>();
		foreach (DynamicBone_Ver02 db2 in dbs)
		{
			if (db2 == null || db2.Bones == null || db2.Root == null)
			{
				continue;
			}
			List<Transform> list3 = new List<Transform>();
			for (int k = 0; k < db2.Bones.Count; k++)
			{
				if (db2.Bones[k] != null)
				{
					list3.Add(db2.Bones[k]);
				}
			}
			if (list3.Count == 0)
			{
				continue;
			}
			Transform anchor = null;
			for (int l = 0; l < list3.Count; l++)
			{
				if (dictionary.TryGetValue(list3[l], out var value2) && value2 >= 2)
				{
					anchor = list3[l];
					break;
				}
			}
			if (anchor == null)
			{
				anchor = ((list3[0].parent != null) ? list3[0].parent : db2.Root);
			}
			list3.RemoveAll((Transform t) => t == anchor);
			if (list3.Count != 0)
			{
				list.Add(list3.ToArray());
				list2.Add(anchor);
			}
		}
		SkinnedMeshRenderer skinnedMeshRenderer = SbGame.BodyRenderer(base.ChaControl);
		_shapeWatch.Collect(list, list2, (skinnedMeshRenderer != null) ? skinnedMeshRenderer.bones : null, base.ChaControl.transform);
	}

	private bool TrackLoadShape()
	{
		try
		{
			if (!_loadShapeOn || _shapeWatch.Count == 0)
			{
				CollectShapeWatch(null);
				_loadShapeOn = _shapeWatch.Count > 0;
				return !_loadShapeOn;
			}
			return !_shapeWatch.Poll(ShapePosTol);
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " shape watch (load): " + ex.Message);
			_shapeWatch.Clear();
			_loadShapeOn = false;
			return true;
		}
	}

	private void NoteShapeBuilt()
	{
		_loadShapeOn = false;
		try
		{
			if (!_built)
			{
				_shapeWatch.Clear();
				return;
			}
			CollectShapeWatch(OwnedDynamicBones);
			if (_shapeWatch.Count > 0)
			{
				_shapeWatch.Poll(ShapePosTol);
				_shapeWatch.MarkBuilt();
			}
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " shape watch (build): " + ex.Message);
			_shapeWatch.Clear();
		}
	}

	private void PollShapeRebuild()
	{
		if (_shapeWatchOff || !_shapeWatch.HasBuilt || PendingRebuild)
		{
			return;
		}
		_shapeWatch.Poll(ShapePosTol);
		// Still for 50 ms (six frames at 120 fps) and two looks at least.
		if (_shapeWatch.StableUpdates < 2 || _shapeWatch.StableSeconds < 0.05f)
		{
			return;
		}
		string what;
		Transform transform = _shapeWatch.ChangedSinceBuilt(ShapePosTol, out what);
		if (transform == null)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (!(unscaledTime - _shapeRebuildAt < 1f))
		{
			if (unscaledTime - _shapeWindowAt > 30f)
			{
				_shapeWindowAt = unscaledTime;
				_shapeRebuilds = 0;
			}
			if (++_shapeRebuilds > 4)
			{
				_shapeWatchOff = true;
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " the body's shape bones keep changing (" + transform.name + " " + what + "): not built again for them until the next load");
			}
			else
			{
				_shapeRebuildAt = unscaledTime;
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " the body's shape bones changed since the build (" + transform.name + " " + what + ")");
				RequestRebuild("body shape change (bones)");
			}
		}
	}

	/// <summary>The body's blend shapes against the shape the soft parts
	/// were built on (SbSoft.Reblend): a weight or the shapes themselves
	/// changed (Pregnancy+'s belly size, its shape sliders), or another
	/// plugin reshaped the body where the physics moves it (SbSoft.UseSource,
	/// FootShape at the ankle) - built again on
	/// the new body once they held still from one check to the next
	/// (0.5 s), not while a slider is being dragged.</summary>
	private void PollBodyShapes()
	{
		SbOriginalMeshData orig = SbSoft.GetOriginal(BodySmr);
		Mesh mesh = (orig != null) ? orig.SharedOriginalRef : null;
		if (mesh == null || PendingRebuild)
		{
			return;
		}
		int n = mesh.blendShapeCount;
		float[] built = orig.BlendWeights;
		int stamp = SbSoft.ShapesStamp(BodySmr);
		bool changed = SbSoft.ShapesDirty(BodySmr) || ((built == null) ? (n > 0) : (built.Length != n));
		bool held = _shapesSeen != null && _shapesSeen.Length == n && _shapesSeenStamp == stamp;
		if (!held && (_shapesSeen == null || _shapesSeen.Length != n))
		{
			_shapesSeen = new float[n];
		}
		for (int i = 0; i < n; i++)
		{
			float w = BodySmr.GetBlendShapeWeight(i);
			if (!changed && w != built[i])
			{
				changed = true;
			}
			if (w != _shapesSeen[i])
			{
				held = false;
				_shapesSeen[i] = w;
			}
		}
		_shapesSeenStamp = stamp;
		if (changed && held)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " the body's shape changed since the build (its blend shapes, or another plugin reshaped it where the physics moves it): built again on the new shape");
			RequestRebuild("body blend shapes change");
		}
	}

	private void ConsumePendingRebuild()
	{
		PendingRebuild = false;
		_rebuildMeshWait = false;
		_loadMesh = null;
		SbSkin.ResetWorkerHangFatal("character rebuild: " + _rebuildReason);
		RebuildAll();
	}

	private void NoteRestShapeBuilt()
	{
		SbGroupSettings mune = Mune;
		if (mune != null)
		{
			_shapeBuiltLift = (_shapeSeenLift = mune.ShapeLiftDeg);
			_shapeBuiltOut = (_shapeSeenOut = mune.ShapeOutDeg);
			_shapeBuiltDepth = (_shapeSeenDepth = mune.ShapeDepthPct);
		}
	}

	private void PollRestShapeRebuild()
	{
		SbGroupSettings mune = Mune;
		if (mune != null && mune.Active)
		{
			float unscaledTime = Time.unscaledTime;
			if (mune.ShapeLiftDeg != _shapeSeenLift || mune.ShapeOutDeg != _shapeSeenOut || mune.ShapeDepthPct != _shapeSeenDepth)
			{
				_shapeSeenLift = mune.ShapeLiftDeg;
				_shapeSeenOut = mune.ShapeOutDeg;
				_shapeSeenDepth = mune.ShapeDepthPct;
				_shapeSeenAt = unscaledTime;
			}
			else if ((mune.ShapeLiftDeg != _shapeBuiltLift || mune.ShapeOutDeg != _shapeBuiltOut || mune.ShapeDepthPct != _shapeBuiltDepth) && !(unscaledTime - _shapeSeenAt < 0.7f) && !Input.GetMouseButton(0))
			{
				RequestRebuild("base shape change");
			}
		}
	}

	internal void RebuildAll()
	{
		if (_emergencyDisabled)
		{
			return;
		}
		_lastBuildFrame = Time.frameCount;
		_postBuildAt = Time.unscaledTime;
		_floorLogged = false;
		_postBuildPeak = 0f;
		_perfFrames = 0;
		_perfLogged = false;
		HeapWindow = false;
		_heapMainKb = (_heapJobKb = 0.0);
		_heapTicks = (_heapFrames = 0);
		if (!SbMain.GloballyEnabled)
		{
			PendingRebuild = true;
			return;
		}
		if (!CanStartBuildNow)
		{
			PendingRebuild = true;
			return;
		}
		try
		{
			TeardownAll();
			_built = false;
			TryBuildAllInner();
		}
		catch (Exception e)
		{
			RecordExceptionAndMaybeEmergencyDisable("RebuildAll", e);
		}
	}

	private void TryBuildAll()
	{
		if (_emergencyDisabled)
		{
			return;
		}
		_lastBuildFrame = Time.frameCount;
		_postBuildAt = Time.unscaledTime;
		_floorLogged = false;
		_postBuildPeak = 0f;
		_perfFrames = 0;
		_perfLogged = false;
		HeapWindow = false;
		_heapMainKb = (_heapJobKb = 0.0);
		_heapTicks = (_heapFrames = 0);
		try
		{
			TryBuildAllInner();
		}
		catch (Exception e)
		{
			RecordExceptionAndMaybeEmergencyDisable("TryBuildAll", e);
		}
	}

	private void TryBuildAllInner()
	{
		if (this == null || base.ChaControl == null)
		{
			return;
		}
		NoteRestShapeBuilt();
		_dbReturnDoneBeforeTeardown = false;
		_dbReturnDoneFrame = -1;
		if (!SbMain.GloballyEnabled)
		{
			PendingRebuild = true;
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " build request deferred (global OFF)");
			return;
		}
		int num = SbRig.CountBulksForOwner(this);
		if (!PhysicsOn)
		{
			// A character the plugin is not switched on for - or one Studio
			// Soft Body has - is left exactly as it is: no build, no
			// registration, no mesh restore, no colliders. Only what this
			// plugin put on it earlier goes.
			if (Bulks.Count > 0 || num > 0 || HasExtraPhysics)
			{
				TeardownAll();
			}
			SbRig.ClearOffCheck(this);
			_builtOnce = true;
			return;
		}
		if (Bulks.Count > 0 || num > 0 || HasExtraPhysics)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " stale data left at build start (bulk=" + Bulks.Count + "/registry=" + num + "). Force-releasing");
			TeardownAll();
		}
		OwnedDynamicBones.Clear();
		DynamicBone_Ver02[] componentsInChildren = base.ChaControl.GetComponentsInChildren<DynamicBone_Ver02>(includeInactive: true);
		List<DynamicBone_Ver02> list = new List<DynamicBone_Ver02>();
		List<DynamicBone_Ver02> list2 = new List<DynamicBone_Ver02>();
		int num2 = 0;
		SbRig.ClearOffCheck(this);
		DynamicBone_Ver02[] array = componentsInChildren;
		foreach (DynamicBone_Ver02 dynamicBone_Ver in array)
		{
			if (dynamicBone_Ver == null)
			{
				continue;
			}
			string text = SbGame.GroupKey(dynamicBone_Ver);
			switch (text)
			{
			case "Mune_L":
			case "Mune_R":
			case "Siri_L":
			case "Siri_R":
			{
				list2.Add(dynamicBone_Ver);
				bool flag = text.StartsWith("Mune", StringComparison.Ordinal);
				SbGroupSettings sbGroupSettings = (flag ? Mune : Siri);
				if (sbGroupSettings != null && !sbGroupSettings.Active)
				{
					num2++;
					SbRig.RegisterOffCheck(dynamicBone_Ver, this, flag);
				}
				else
				{
					OwnedDynamicBones.Add(dynamicBone_Ver);
					list.Add(dynamicBone_Ver);
				}
				break;
			}
			}
		}
		TargetDbTotal = list.Count + num2;
		if (list.Count > 0)
		{
			// Say it whenever the plugin pauses the game's physics.
			List<string> paused = new List<string>();
			foreach (DynamicBone_Ver02 db in list)
			{
				paused.Add(SbGame.GroupKey(db));
			}
			SbMain.Log.LogInfo("[IsvratJelly] " + base.name + ": the game's own DynamicBone is paused for " + string.Join(", ", paused.ToArray()) + " - this plugin moves them (untick \"Plugin breast/butt physics\" to give them back).");
		}
		if (list.Count == 0 && num2 > 0 && !ExtraActive)
		{
			if (BodySmr != null)
			{
				SbSoft.RestoreOriginal(BodySmr);
			}
			_builtOnce = true;
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " all groups OFF, not building (vanilla DynamicBone kept. Restored to original mesh)");
			return;
		}
		if (list.Count == 0 && !ExtraActive)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " target DynamicBone not found");
			_builtOnce = true;
			return;
		}
		BodySmr = SbGame.BodyRenderer(base.ChaControl);
		if (BodySmr == null)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " failed to get body mesh. Build aborted");
			_builtOnce = true;
			return;
		}
		SbMain.Log.LogInfo("[SoftBody] " + base.name + " build start (reason=" + (string.IsNullOrEmpty(_rebuildReason) ? "first/unspecified" : _rebuildReason) + " frame=" + Time.frameCount + ")");
		_rebuildReason = null;
		ResolveBulks(list);
		if (Bulks.Count == 0 && !ExtraActive)
		{
			_builtOnce = true;
			return;
		}
		SbSkinRegion[] array2 = new SbSkinRegion[Bulks.Count];
		SuspendAllBones();
		try
		{
			if (!SbSoft.BeginCapture(BodySmr, out var orig) || orig == null)
			{
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " cannot capture original mesh; build aborted");
				_builtOnce = true;
				return;
			}
			SbSoft.Reblend(BodySmr, orig);
			SbMain.LogDetail("[SoftBody] " + base.name + " orig capture source=" + SbSoft.LastCaptureSource);
			SbBindContext sbBindContext = BuildBindContext(isMune: true, orig);
			SbBindContext sbBindContext2 = BuildBindContext(isMune: false, orig);
			SbMain.LogDetail("[SoftBody] " + base.name + " compute-space split: topology=bind(region axes/center vertex/up_anat/geodesic distance/azimuth/spokes/rings/adjacency/link pair selection/influenced-vertex set membership) / distance=world(pure rest skin while Suspended)(link rest length/CoG depth/influence radius/weight/rest nearest-neighbor median/gradient ratio distance) / region basis to bone-local mapping=pure rotation via world+Gram-Schmidt. breast: " + sbBindContext.Debug + " / buttock: " + sbBindContext2.Debug);
			for (int j = 0; j < Bulks.Count; j++)
			{
				array2[j] = SbSkin.PrepareRegion(Bulks[j], BodySmr, Bulks[j].IsMune ? sbBindContext : sbBindContext2);
			}
			for (int k = 0; k < Bulks.Count; k++)
			{
				if (array2[k] != null)
				{
					SbBulkFrame.Build(Bulks[k], Bulks[k].IsMune ? sbBindContext : sbBindContext2);
				}
			}
			for (int l = 0; l < Bulks.Count; l++)
			{
				if (array2[l] != null && Bulks[l].Built)
				{
					SbSkin.BuildShell(Bulks[l], array2[l]);
				}
			}
			BuildExtraRegions(orig);
			SbSkin.FinalizeShellBinding(this);
		}
		finally
		{
			ResumeAllBones();
			SbSkin.ReleaseBuildCaches();
		}
		MuneUnit = BuildUnit(isMune: true, array2);
		SiriUnit = BuildUnit(isMune: false, array2);
		SbRig.SetTotalBulksForOwner(this, Bulks.Count);
		for (int m = 0; m < Bulks.Count; m++)
		{
			SbRig.Register(Bulks[m].Source, Bulks[m]);
		}
		_built = MuneUnit != null || SiriUnit != null || HasExtraPhysics;
		_builtOnce = true;
		if (_built)
		{
			_retryCount = 0;
			_retryExhausted = false;
		}
		NoteShapeBuilt();
		if (_built)
		{
			ApplyGroupStates();
			RequestResetJoints();
			for (int n = 0; n < Bulks.Count; n++)
			{
				SbBulk sbBulk = Bulks[n];
				SbRegionUnit sbRegionUnit = (sbBulk.IsMune ? MuneUnit : SiriUnit);
				sbBulk.HandlersReady = sbRegionUnit != null && sbRegionUnit.Ready && sbBulk.SoftMesh != null;
			}
			SbCloth.SyncForCharacter(this, base.ChaControl);
			if (SbMain.DiagnosticLogEnabled)
			{
				SbMain.Log.LogInfo(DescribeSettingsLine());
			}
			LogBuildSummary();
		}
	}

	private SbBindContext BuildBindContext(bool isMune, SbOriginalMeshData orig)
	{
		SbBindContext sbBindContext = new SbBindContext();
		StringBuilder stringBuilder = new StringBuilder();
		int num = (isMune ? 4 : 2);
		int num2 = (isMune ? 6 : 3);
		List<int> list = CollectTorsoChainPresent(orig);
		int num3 = -1;
		int num4 = -1;
		if (list.Count >= 2)
		{
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i] <= num)
				{
					num3 = list[i];
				}
			}
			if (num3 < 0)
			{
				num3 = list[0];
			}
			for (int num5 = list.Count - 1; num5 >= 0; num5--)
			{
				if (list[num5] >= num2)
				{
					num4 = list[num5];
				}
			}
			if (num4 < 0)
			{
				num4 = list[list.Count - 1];
			}
			if (num4 <= num3)
			{
				num3 = list[0];
				num4 = list[list.Count - 1];
			}
		}
		List<string> list2 = new List<string>();
		for (int j = 0; j < TorsoChainLowToHigh.Length; j++)
		{
			TryTorsoBoneOrigin(orig, TorsoChainLowToHigh[j], out var _, list2);
		}
		Vector3 originBind2 = Vector3.zero;
		Vector3 originBind3 = Vector3.zero;
		bool flag = num3 >= 0 && TryTorsoBoneOrigin(orig, TorsoChainLowToHigh[num3], out originBind2);
		bool flag2 = num4 >= 0 && TryTorsoBoneOrigin(orig, TorsoChainLowToHigh[num4], out originBind3);
		if (flag && flag2 && num4 > num3)
		{
			Vector3 vector = originBind3 - originBind2;
			if (vector.sqrMagnitude > 1E-12f)
			{
				sbBindContext.UpAnatBind = vector.normalized;
				sbBindContext.HasUp = true;
				stringBuilder.Append("up_anat(bind)=").Append(TorsoChainLowToHigh[num3]).Append("→")
					.Append(TorsoChainLowToHigh[num4])
					.Append(" length=")
					.Append((vector.magnitude * 1000f).ToString("F1"))
					.Append("(bind units x1000)")
					.Append(" dot(up_anat, bind(0,1,0))=")
					.Append(Vector3.Dot(sbBindContext.UpAnatBind, Vector3.up).ToString("F2"))
					.Append("(reference value)");
			}
		}
		stringBuilder.Append(" | torso bone candidates (prefix match + `_s` variants. Names present in the bones array)=[");
		for (int k = 0; k < list2.Count; k++)
		{
			if (k > 0)
			{
				stringBuilder.Append(",");
			}
			stringBuilder.Append(list2[k]);
		}
		stringBuilder.Append("] pair used=").Append((flag && flag2 && num4 > num3) ? (TorsoChainLowToHigh[num3] + "→" + TorsoChainLowToHigh[num4]) : "(could not be made)");
		if (!sbBindContext.HasUp)
		{
			stringBuilder.Append("up_anat(bind) could not be made from bones; using bind-space (0,1,0)").Append("(=mesh-local up direction. The HS2 body mesh is Y-up in bind) instead. World up is not used").Append(" [candidate bone presence: ")
				.Append(DescribeTorsoChainPresence(orig))
				.Append("]");
		}
		Vector3 centerBind;
		bool num6 = TrySideRegionBindCenter(isMune, isLeft: true, orig, out centerBind);
		Vector3 centerBind2;
		bool flag3 = TrySideRegionBindCenter(isMune, isLeft: false, orig, out centerBind2);
		if (num6 && flag3)
		{
			Vector3 vector2 = centerBind2 - centerBind;
			if (vector2.sqrMagnitude > 1E-12f)
			{
				sbBindContext.RightAnatBind = vector2.normalized;
				Vector3 lhs = Vector3.Cross(sbBindContext.RightAnatBind, sbBindContext.UpAnatBind);
				lhs -= Vector3.Dot(lhs, sbBindContext.UpAnatBind) * sbBindContext.UpAnatBind;
				if (lhs.sqrMagnitude > 1E-12f)
				{
					sbBindContext.ForwardAnatBind = lhs.normalized;
					sbBindContext.HasForward = true;
					stringBuilder.Append(" right_anat(bind)=mean bind origin of region bones (R-L)").Append(" forward_anat(bind)=Cross(right,up)");
				}
			}
		}
		if (!sbBindContext.HasForward)
		{
			stringBuilder.Append(" forward_anat(bind) could not be made; AnatZSign falls back to the hard-coded default");
		}
		sbBindContext.Debug = stringBuilder.ToString();
		return sbBindContext;
	}

	private static List<int> CollectTorsoChainPresent(SbOriginalMeshData orig)
	{
		List<int> list = new List<int>(TorsoChainLowToHigh.Length);
		for (int i = 0; i < TorsoChainLowToHigh.Length; i++)
		{
			if (TryTorsoBoneOrigin(orig, TorsoChainLowToHigh[i], out var _))
			{
				list.Add(i);
			}
		}
		return list;
	}

	private static bool TryTorsoBoneOrigin(SbOriginalMeshData orig, string chainName, out Vector3 originBind)
	{
		return TryTorsoBoneOrigin(orig, chainName, out originBind, null);
	}

	private static bool TryTorsoBoneOrigin(SbOriginalMeshData orig, string chainName, out Vector3 originBind, List<string> foundNames)
	{
		if (chainName == "cf_J_LegUp00")
		{
			Vector3 originBind2;
			bool flag = TryBoneBindOriginMatched(orig, "cf_J_LegUp00", "_L", out originBind2, foundNames);
			Vector3 originBind3;
			bool flag2 = TryBoneBindOriginMatched(orig, "cf_J_LegUp00", "_R", out originBind3, foundNames);
			if (flag && flag2)
			{
				originBind = (originBind2 + originBind3) * 0.5f;
				return true;
			}
			if (flag)
			{
				originBind = originBind2;
				return true;
			}
			if (flag2)
			{
				originBind = originBind3;
				return true;
			}
			originBind = Vector3.zero;
			return false;
		}
		return TryBoneBindOriginMatched(orig, chainName, null, out originBind, foundNames);
	}

	private static string DescribeTorsoChainPresence(SbOriginalMeshData orig)
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < TorsoChainLowToHigh.Length; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(",");
			}
			stringBuilder.Append(TorsoChainLowToHigh[i]).Append(TryTorsoBoneOrigin(orig, TorsoChainLowToHigh[i], out var _) ? "=yes" : "=no");
		}
		return stringBuilder.ToString();
	}

	private static bool TryBoneBindOriginMatched(SbOriginalMeshData orig, string prefix, string suffix, out Vector3 originBind, List<string> foundNames)
	{
		originBind = Vector3.zero;
		if (orig == null || orig.Bones == null || orig.Bindposes == null)
		{
			return false;
		}
		prefix = SbGame.BindBonePrefix(prefix);
		string text = ((suffix != null) ? (prefix + suffix) : prefix);
		Vector3 zero = Vector3.zero;
		int num = 0;
		Vector3 vector = Vector3.zero;
		bool flag = false;
		for (int i = 0; i < orig.Bones.Length && i < orig.Bindposes.Length; i++)
		{
			Transform transform = orig.Bones[i];
			if (transform == null)
			{
				continue;
			}
			string text2 = transform.name;
			if (text2 != null && text2.StartsWith(prefix, StringComparison.Ordinal) && (text2.Length <= prefix.Length || text2[prefix.Length] == '_') && (suffix == null || text2.EndsWith(suffix, StringComparison.Ordinal)))
			{
				Vector3 vector2 = SbBulkFrame.BoneOriginInBind(orig.Bindposes[i]);
				foundNames?.Add(text2);
				if (text2 == text)
				{
					vector = vector2;
					flag = true;
				}
				zero += vector2;
				num++;
			}
		}
		if (num == 0)
		{
			return false;
		}
		originBind = (flag ? vector : (zero / num));
		return true;
	}

	private bool TrySideRegionBindCenter(bool isMune, bool isLeft, SbOriginalMeshData orig, out Vector3 centerBind)
	{
		centerBind = Vector3.zero;
		SbBulk sbBulk = null;
		for (int i = 0; i < Bulks.Count; i++)
		{
			SbBulk sbBulk2 = Bulks[i];
			if (sbBulk2.IsMune == isMune && sbBulk2.IsLeft == isLeft)
			{
				sbBulk = sbBulk2;
				break;
			}
		}
		if (sbBulk == null)
		{
			return false;
		}
		List<string> names;
		HashSet<int> hashSet = SbSkin.FindRegionBoneIndices(sbBulk, orig.Bones, out names);
		if (hashSet.Count == 0)
		{
			return false;
		}
		Vector3 zero = Vector3.zero;
		int num = 0;
		foreach (int item in hashSet)
		{
			if (item >= 0 && item < orig.Bindposes.Length)
			{
				zero += SbBulkFrame.BoneOriginInBind(orig.Bindposes[item]);
				num++;
			}
		}
		if (num == 0)
		{
			return false;
		}
		centerBind = zero / num;
		return true;
	}

	private SbRegionUnit BuildUnit(bool isMune, SbSkinRegion[] regions)
	{
		SbBulk sbBulk = null;
		SbBulk sbBulk2 = null;
		SbSkinRegion leftRegion = null;
		SbSkinRegion rightRegion = null;
		for (int i = 0; i < Bulks.Count; i++)
		{
			SbBulk sbBulk3 = Bulks[i];
			if (sbBulk3.IsMune == isMune && sbBulk3.Built && sbBulk3.SoftMesh != null)
			{
				if (sbBulk3.IsLeft)
				{
					sbBulk = sbBulk3;
					leftRegion = regions[i];
				}
				else
				{
					sbBulk2 = sbBulk3;
					rightRegion = regions[i];
				}
			}
		}
		if (sbBulk == null || sbBulk2 == null)
		{
			if (sbBulk != null || sbBulk2 != null)
			{
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " " + (isMune ? "Mune" : "Siri") + " left/right pair incomplete; disabling this region");
			}
			return null;
		}
		return new SbRegionUnit
		{
			IsMune = isMune,
			Left = sbBulk,
			Right = sbBulk2,
			LeftRegion = leftRegion,
			RightRegion = rightRegion,
			Ready = true
		};
	}

	private void LogBuildSummary()
	{
		int num = ((BodySmr != null && BodySmr.sharedMesh != null) ? BodySmr.sharedMesh.vertexCount : 0);
		SbMain.Log.LogInfo("[SoftBody] " + base.name + " build summary: body mesh vertices=" + num + " garment SMRs=" + ClothSmrs.Count + " bulks=" + Bulks.Count + " UnitsPerMeter=" + SbUnits.U.ToString("F2") );
	}

	private void ResolveBulks(List<DynamicBone_Ver02> targetDbs)
	{
		Bulks.Clear();
		Dictionary<DynamicBone_Ver02, List<Transform>> dictionary = new Dictionary<DynamicBone_Ver02, List<Transform>>();
		Dictionary<Transform, int> dictionary2 = new Dictionary<Transform, int>();
		foreach (DynamicBone_Ver02 targetDb in targetDbs)
		{
			List<Transform> list = new List<Transform>();
			if (targetDb.Bones != null)
			{
				for (int i = 0; i < targetDb.Bones.Count; i++)
				{
					if (targetDb.Bones[i] != null)
					{
						list.Add(targetDb.Bones[i]);
					}
				}
			}
			dictionary[targetDb] = list;
			foreach (Transform item in list)
			{
				dictionary2.TryGetValue(item, out var value);
				dictionary2[item] = value + 1;
			}
		}
		foreach (DynamicBone_Ver02 targetDb2 in targetDbs)
		{
			List<Transform> list2 = dictionary[targetDb2];
			if (list2.Count == 0 || targetDb2.Root == null)
			{
				continue;
			}
			Transform anchor = null;
			for (int j = 0; j < list2.Count; j++)
			{
				if (dictionary2.TryGetValue(list2[j], out var value2) && value2 >= 2)
				{
					anchor = list2[j];
					break;
				}
			}
			if (anchor == null)
			{
				anchor = ((list2[0].parent != null) ? list2[0].parent : targetDb2.Root);
			}
			List<Transform> list3 = new List<Transform>(list2);
			list3.RemoveAll((Transform t) => t == anchor);
			if (list3.Count == 0)
			{
				continue;
			}
			string text = SbGame.GroupKey(targetDb2);
			SbBulk sbBulk = new SbBulk
			{
				Source = targetDb2,
				GroupKey = text,
				IsMune = text.StartsWith("Mune", StringComparison.Ordinal),
				IsLeft = text.EndsWith("_L", StringComparison.Ordinal),
				Owner = this,
				Anchor = anchor,
				DrivenBone = list3[0],
				AllBones = list3.ToArray()
			};
			Dictionary<Transform, SbDbInitLocal> dictionary3 = BuildDbInitLocalMap(targetDb2);
			sbBulk.RestBoneLocalPos = new Vector3[sbBulk.AllBones.Length];
			sbBulk.RestBoneLocalRot = new Quaternion[sbBulk.AllBones.Length];
			if (dictionary3.TryGetValue(anchor, out var value3))
			{
				sbBulk.RestAnchorLocalPos = value3.Pos;
				sbBulk.RestAnchorLocalRot = value3.Rot;
			}
			else
			{
				sbBulk.RestAnchorLocalPos = anchor.localPosition;
				sbBulk.RestAnchorLocalRot = anchor.localRotation;
			}
			for (int k = 0; k < sbBulk.AllBones.Length; k++)
			{
				if (dictionary3.TryGetValue(sbBulk.AllBones[k], out value3))
				{
					sbBulk.RestBoneLocalPos[k] = value3.Pos;
					sbBulk.RestBoneLocalRot[k] = value3.Rot;
				}
				else
				{
					sbBulk.RestBoneLocalPos[k] = sbBulk.AllBones[k].localPosition;
					sbBulk.RestBoneLocalRot[k] = sbBulk.AllBones[k].localRotation;
				}
			}
			Bulks.Add(sbBulk);
		}
	}

	private static Dictionary<Transform, SbDbInitLocal> BuildDbInitLocalMap(DynamicBone_Ver02 db)
	{
		Dictionary<Transform, SbDbInitLocal> dictionary = new Dictionary<Transform, SbDbInitLocal>();
		if (db == null)
		{
			return dictionary;
		}
		try
		{
			FieldInfo fieldInfo = AccessTools.Field(typeof(DynamicBone_Ver02), "Particles");
			if (fieldInfo == null)
			{
				return dictionary;
			}
			if (!(fieldInfo.GetValue(db) is IEnumerable enumerable))
			{
				return dictionary;
			}
			FieldInfo fieldInfo2 = null;
			FieldInfo fieldInfo3 = null;
			FieldInfo fieldInfo4 = null;
			foreach (object item in enumerable)
			{
				if (item == null)
				{
					continue;
				}
				if (fieldInfo2 == null)
				{
					Type type = item.GetType();
					fieldInfo2 = AccessTools.Field(type, "Transform");
					fieldInfo3 = AccessTools.Field(type, "InitLocalPosition");
					fieldInfo4 = AccessTools.Field(type, "InitLocalRotation");
					if (fieldInfo2 == null || fieldInfo3 == null || fieldInfo4 == null)
					{
						return dictionary;
					}
				}
				Transform transform = fieldInfo2.GetValue(item) as Transform;
				if (!(transform == null))
				{
					dictionary[transform] = new SbDbInitLocal
					{
						Pos = (Vector3)fieldInfo3.GetValue(item),
						Rot = (Quaternion)fieldInfo4.GetValue(item)
					};
				}
			}
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] Exception in DynamicBone_Ver02.Particles reflection (using current value): " + ex.Message);
		}
		return dictionary;
	}

	private void SuspendAllBones()
	{
		int count = Bulks.Count;
		_savedAnchorPos = new Vector3[count];
		_savedAnchorRot = new Quaternion[count];
		_savedBonePos = new Vector3[count][];
		_savedBoneRot = new Quaternion[count][];
		for (int i = 0; i < count; i++)
		{
			SbBulkFrame.Suspend(Bulks[i], out _savedAnchorPos[i], out _savedAnchorRot[i], out _savedBonePos[i], out _savedBoneRot[i]);
		}
	}

	private void ResumeAllBones()
	{
		if (_savedBonePos == null)
		{
			return;
		}
		for (int num = Bulks.Count - 1; num >= 0; num--)
		{
			if (num < _savedBonePos.Length)
			{
				SbBulkFrame.Resume(Bulks[num], _savedAnchorPos[num], _savedAnchorRot[num], _savedBonePos[num], _savedBoneRot[num]);
			}
		}
		_savedBonePos = null;
		_savedBoneRot = null;
	}

	private void BuildExtraClothes(SkinnedMeshRenderer clothSmr, ref bool applied, ref bool failed)
	{
		foreach (SbSkinRegion lowerRegion in LowerRegions)
		{
			SbClothBuildResult sbClothBuildResult = SbSkin.BuildForCloth(lowerRegion.Bulk, lowerRegion, clothSmr);
			applied |= sbClothBuildResult == SbClothBuildResult.Applied;
			failed |= sbClothBuildResult == SbClothBuildResult.Failed;
		}
	}

	internal SbClothBuildResult BuildClothFor(SkinnedMeshRenderer clothSmr)
	{
		if (!_built)
		{
			return SbClothBuildResult.Failed;
		}
		bool applied = false;
		bool failed = false;
		SuspendAllBones();
		try
		{
			for (int i = 0; i < Bulks.Count; i++)
			{
				SbBulk sbBulk = Bulks[i];
				if (!sbBulk.Built)
				{
					continue;
				}
				SbSkinRegion sbSkinRegion = FindBodyRegion(sbBulk);
				if (sbSkinRegion != null)
				{
					switch (SbSkin.BuildForCloth(sbBulk, sbSkinRegion, clothSmr))
					{
					case SbClothBuildResult.Applied:
						applied = true;
						break;
					case SbClothBuildResult.Failed:
						failed = true;
						break;
					}
				}
			}
		}
		finally
		{
			ResumeAllBones();
		}
		BuildExtraClothes(clothSmr, ref applied, ref failed);
		if (applied)
		{
			if (!ClothSmrs.Contains(clothSmr))
			{
				ClothSmrs.Add(clothSmr);
			}
			return SbClothBuildResult.Applied;
		}
		if (!failed)
		{
			return SbClothBuildResult.NotApplicable;
		}
		return SbClothBuildResult.Failed;
	}

	private SbSkinRegion FindBodyRegion(SbBulk bulk)
	{
		if (MuneUnit != null && MuneUnit.Left == bulk)
		{
			return MuneUnit.LeftRegion;
		}
		if (MuneUnit != null && MuneUnit.Right == bulk)
		{
			return MuneUnit.RightRegion;
		}
		if (SiriUnit != null && SiriUnit.Left == bulk)
		{
			return SiriUnit.LeftRegion;
		}
		if (SiriUnit != null && SiriUnit.Right == bulk)
		{
			return SiriUnit.RightRegion;
		}
		return null;
	}

	internal void TeardownAll()
	{
		try
		{
			JoinPendingShellJob("TeardownAll");
		}
		catch
		{
		}
		try
		{
			bool flag = _dbReturnDoneBeforeTeardown && _dbReturnDoneFrame >= 0 && Time.frameCount - _dbReturnDoneFrame < 2;
			if (_dbReturnDoneBeforeTeardown && !flag)
			{
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " emergency brake F0 handover flag is stale (set at frame=" + _dbReturnDoneFrame + " current frame=" + Time.frameCount + "), so treating it as invalid and doing the DB return as usual");
			}
			_dbReturnDoneBeforeTeardown = false;
			_dbReturnDoneFrame = -1;
			if (flag)
			{
				SbMain.Log.LogInfo("[SoftBody] " + base.name + " return to vanilla DynamicBone already done by emergency brake F0; skipped");
			}
			else
			{
				int num = 0;
				int num2 = 0;
				for (int i = 0; i < Bulks.Count; i++)
				{
					SbBulk sbBulk = Bulks[i];
					if (sbBulk == null)
					{
						continue;
					}
					try
					{
						SbBulkFrame.RestoreDrivenBonesToRestLocal(sbBulk);
						if (sbBulk.Source != null)
						{
							num++;
							if (SbRig.TryReinitDynamicBone(sbBulk.Source))
							{
								num2++;
							}
						}
					}
					catch (Exception ex)
					{
						SbMain.Log.LogInfo("[SoftBody] " + base.name + " " + (sbBulk.GroupKey ?? "?") + " exception in DB return (ignored, continuing teardown): " + ex.Message);
					}
				}
				if (num > 0)
				{
					SbMain.LogDetail("[SoftBody] " + base.name + " returned to vanilla DynamicBone before teardown: rest bone pose restored + particle reinit=" + num2 + "/" + num + "(succeeded)");
				}
			}
			for (int j = 0; j < Bulks.Count; j++)
			{
				if (Bulks[j].SoftMesh != null)
				{
					Bulks[j].SoftMesh.Shell = null;
				}
				Bulks[j].SoftMesh = null;
			}
			SbRig.ReleaseForCharacter(OwnedDynamicBones, this);
			SbRig.ClearOffCheck(this);
			Bulks.Clear();
			MuneUnit = null;
			SiriUnit = null;
			ReleaseExtraRegions();
			HasExtraPhysics = false;
			SbCloth.ReleaseForCharacter(this);
			for (int k = 0; k < ClothSmrs.Count; k++)
			{
				SbSkin.ReleaseRegionsForSmr(ClothSmrs[k]);
			}
			ClothSmrs.Clear();
			SbSkin.ReleaseRegionsForSmr(BodySmr);
		}
		catch (Exception ex2)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " exception in TeardownAll (ignored, continuing): " + ex2.Message);
		}
	}

	internal void TeardownForOff()
	{
		TeardownAll();
		_built = false;
		if (BodySmr != null)
		{
			SbSoft.RestoreOriginal(BodySmr);
		}
		MarkRestoreDone();
	}

	internal void OnGroupEnabledChanged(bool isMune, bool enabled)
	{
		if (!isMune)
		{
			_ = Siri;
		}
		else
		{
			_ = Mune;
		}
		string text = (isMune ? "Mune" : "Siri");
		if (!_built)
		{
			if (enabled)
			{
				RequestRebuild(text + "-group turned ON individually (recovery from unbuilt state)");
			}
			return;
		}
		SbMain.Log.LogInfo("[SoftBody] " + base.name + " " + text + "-group toggle=" + (enabled ? "ON" : "OFF") + " => full per-group teardown + rebuild (same path as master OFF)");
		RequestRebuild(text + "-group toggle=" + (enabled ? "ON" : "OFF"));
	}

	internal void ClearEmergencyAndRebuild(string reason)
	{
		_emergencyDisabled = false;
		_exceptionCount = 0;
		_retryExhausted = false;
		_retryCount = 0;
		_retryTimer = 0f;
		SbMain.Log.LogInfo("[SoftBody] " + base.name + " clearing emergency stop and rebuilding (trigger=" + reason + ")");
		RequestRebuild("recovery from emergency stop: " + reason);
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		LiveCharas.Remove(this);
		_dbReturnDoneBeforeTeardown = false;
		_dbReturnDoneFrame = -1;
		SbSoft.Destroying = true;
		try
		{
			TeardownAll();
			SbSoft.ReleaseAllForSmr(BodySmr);
			SbContactSurfaceRig.Forget(this);
			SbContactRig.Forget(this);
			SbContactRefineMesh.Forget(BodySmr);
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " exception in OnDestroy: " + ex.Message);
		}
		finally
		{
			SbSoft.Destroying = false;
		}
	}

	private void RecordExceptionAndMaybeEmergencyDisable(string where, Exception e)
	{
		_exceptionCount++;
		LiveExceptionCount++;
		_built = false;
		_builtOnce = true;
		if (_exceptionCount <= 3 || _exceptionCount % 20 == 0)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " " + where + ": exception (total #" + _exceptionCount + "): " + e);
		}
		if (_exceptionCount >= 20)
		{
			EmergencyDisableNow("exception count reached the limit (" + _exceptionCount + ")");
		}
	}

	private void EmergencyDisableNow(string reason)
	{
		if (!_emergencyDisabled)
		{
			_emergencyDisabled = true;
			_retryExhausted = true;
			PendingRebuild = false;
			_rebuildMeshWait = false;
			_loadMesh = null;
			BeginRestore();
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " " + reason + ". Emergency brake engaged. Tearing down over 3 frames");
			StartCoroutine(EmergencyDisableCoroutine());
		}
	}

	private IEnumerator EmergencyDisableCoroutine()
	{
		//yield-return decompiler failed: Unexpected instruction in Iterator.Dispose()
		return new _003CEmergencyDisableCoroutine_003Ed__220(0)
		{
			_003C_003E4__this = this
		};
	}

	/// <summary>The scene the character loaded from had this plugin's data
	/// for it.</summary>
	private bool _hadOwnData;

	/// <summary>The plugin was switched on for this character at some
	/// point in this session.</summary>
	private bool _everEnabled;

	/// <summary>Nothing is written into a character's card: the settings
	/// belong to the scene (JellySceneController). A character placed into
	/// a scene starts from the standard, whatever its card carries.</summary>
	protected override void OnCardBeingSaved(GameMode currentGameMode)
	{
	}

	/// <summary>The character's mesh settings for the scene's data; null for
	/// a character the plugin was never switched on for, so the scene gets no
	/// block for it.</summary>
	internal Dictionary<string, object> ExportScene()
	{
		if (CharacterEnabled)
		{
			_everEnabled = true;
		}
		if (!_everEnabled && !_hadOwnData)
		{
			return null;
		}
		Dictionary<string, object> d = new Dictionary<string, object>();
		WriteGroup(d, "mune", Mune);
		WriteGroup(d, "siri", Siri);
		SaveExtraRegions(d);
		d["character.Enabled"] = CharacterEnabled;
		return d;
	}

	/// <summary>The settings a scene holds for this character (the block
	/// ExportScene wrote), or a copied character's source.</summary>
	internal void ImportScene(IDictionary d)
	{
		if (d == null)
		{
			return;
		}
		Dictionary<string, object> data = new Dictionary<string, object>();
		foreach (DictionaryEntry e in d)
		{
			string key = e.Key as string;
			if (key != null)
			{
				data[key] = e.Value;
			}
		}
		ReadSettings(data, keep: false);
		_settingsGiven = true;
		RequestRebuild("settings from the scene", nextFrame: true);
	}

	/// <summary>A scene saved before the settings moved into the scene's own
	/// data carries them inside each character's card data: read once from
	/// there. The next save of the scene writes them into the scene's
	/// block.</summary>
	internal void ImportFromOldScene()
	{
		PluginData extendedData = GetExtendedData();
		if (extendedData == null || extendedData.data == null)
		{
			return;
		}
		ReadSettings(extendedData.data, keep: false);
		_settingsGiven = true;
		RequestRebuild("settings from an older scene", nextFrame: true);
	}

	/// <summary>Back to default (the window's button): the mesh settings a
	/// character newly placed into the scene gets, with its power switch as
	/// it is; its parts are built again from them.</summary>
	internal void BackToDefault()
	{
		bool on = CharacterEnabled;
		ReadSettings(null, keep: false);
		CharacterEnabled = on;
		_settingsGiven = true;
		RequestRebuild("back to default", nextFrame: true);
	}

	/// <summary>The mesh settings from a data block, or the standard for
	/// null; keep: what the character has now stays.</summary>
	private void ReadSettings(Dictionary<string, object> d, bool keep)
	{
		Mune = ReadReloadGroup(d, "mune", Mune, keep);
		Siri = ReadReloadGroup(d, "siri", Siri, keep);
		LoadExtraRegions(d, keep);
		if (!keep)
		{
			CharacterEnabled = d != null && ReadBool(d, "character.Enabled", fallback: false);
			_hadOwnData = d != null && d.Count > 0;
			MeshOnByDefault(d);
		}
	}

	private static void WriteGroupExtra(Dictionary<string, object> data, string prefix, SbGroupSettings g)
	{
		data[prefix + ".Lower Model"] = 1f;
		data[prefix + ".Lower Tone"] = g.LowerTone;
		data[prefix + ".Lower Deep Follow"] = g.LowerDeepFollow;
		for (int i = 0; i < 7; i++)
		{
			data[prefix + LowerMapKey(i)] = g.GetLowerMap(i);
		}
		data[prefix + ".Lower Map Middle"] = g.LowerMapMiddle;
		data[prefix + ".Tissue Follow"] = g.TissueFollow;
		data[prefix + ".Tissue Speed"] = g.TissueSpeed;
		data[prefix + ".Tissue Amount"] = g.TissueAmount;
		data[prefix + ".Tissue Impact"] = g.TissueImpact;
		data[prefix + ".Tissue Bracing"] = g.TissueBrace;
		data[prefix + ".Tissue Smoothness"] = g.TissueSmooth;
		data[prefix + ".Tissue Vertical"] = g.TissueVertical;
		data[prefix + ".Tissue Lateral"] = g.TissueLateral;
		data[prefix + ".Tissue Forward"] = g.TissueForward;
		data[prefix + ".Tissue Softness"] = g.TissueSoftness;
		data[prefix + ".Tissue Mobility"] = g.TissueMobility;
		data[prefix + ".Tissue Depth"] = g.TissueDepth;
		data[prefix + ".Tissue Anisotropy"] = g.TissueAniso;
		data[prefix + ".Physics Style"] = (float)g.Style;
		data[prefix + ".Keep Shape"] = g.KeepShape;
		data[prefix + ".Shape Squash"] = g.ShapeSquash;
		data[prefix + ".Shape Sway"] = g.ShapeSway;
		data[prefix + ".Inward Share"] = g.Inward;
		data[prefix + ".Reach"] = g.Reach;
		if (prefix != "p")
		{
			data[prefix + ".Contact"] = (g.ContactOn ? 1f : 0f);
			data[prefix + ".Contact Yield"] = g.ContactYield;
			// Touch (the breasts', and the butt's, thighs' and belly's).
			SbContactParams.Field[] fields = SbContactParams.Fields;
			foreach (SbContactParams.Field field in fields)
			{
				float num = field.Get(g.ContactPar);
				if (num != field.Standard)
				{
					data[prefix + ".Contact." + field.Key] = num;
				}
			}
		}
		if (prefix != "mune")
		{
			return;
		}
		data[prefix + ".Contact Objects"] = (g.ContactObjects ? 1f : 0f);
		data[prefix + ".Style Revision"] = (float)SbStyle.BreastRevision;
	}

	private static void ReadGroupExtra(Dictionary<string, object> data, string prefix, SbGroupSettings g)
	{
		// Style and its sliders (older saves: Current, neutral).
		g.Style = SbStyle.Clamp(Mathf.RoundToInt(ReadFloat(data, prefix + ".Physics Style", SbStyle.Standard)));
		g.KeepShape = Mathf.Clamp01(ReadFloat(data, prefix + ".Keep Shape", 0f));
		g.ShapeSquash = Mathf.Clamp(ReadFloat(data, prefix + ".Shape Squash", 1f), 0f, 1.5f);
		g.ShapeSway = Mathf.Clamp(ReadFloat(data, prefix + ".Shape Sway", 1f), 0f, 1.5f);
		g.Inward = Mathf.Clamp(ReadFloat(data, prefix + ".Inward Share", -1f), -1f, 1f);
		g.Reach = Mathf.Clamp(ReadFloat(data, prefix + ".Reach", 1f), 0.3f, 3f);
		if (prefix != "p")
		{
			g.ContactOn = ReadFloat(data, prefix + ".Contact", 0f) > 0.5f;
			g.ContactYield = Mathf.Clamp(ReadFloat(data, prefix + ".Contact Yield", 68f), 0f, 100f);
			g.ContactPar.ResetToStandard();
			SbContactParams.Field[] fields = SbContactParams.Fields;
			foreach (SbContactParams.Field field in fields)
			{
				string key = prefix + ".Contact." + field.Key;
				if (data.ContainsKey(key))
				{
					field.Set(g.ContactPar, ReadFloat(data, key, field.Standard));
				}
			}
		}
		if (prefix == "mune")
		{
			g.ContactObjects = ReadFloat(data, prefix + ".Contact Objects", 1f) > 0.5f;
		}
		g.LowerTone = Mathf.Clamp(ReadFloat(data, prefix + ".Lower Tone", g.LowerTone), 0f, 2f);
		g.LowerDeepFollow = Mathf.Clamp01(ReadFloat(data, prefix + ".Lower Deep Follow", g.LowerDeepFollow));
		for (int j = 0; j < 7; j++)
		{
			g.SetLowerMap(j, ReadFloat(data, prefix + LowerMapKey(j), g.GetLowerMap(j)));
		}
		g.LowerMapMiddle = Mathf.Clamp(ReadFloat(data, prefix + ".Lower Map Middle", 48f), 30.000002f, 66f);
		if (!data.ContainsKey(prefix + ".Tissue Follow"))
		{
			if (data.ContainsKey(prefix + ".Lower Model") && prefix != "mune")
			{
				g.TissueFromLowerModel1(prefix == "thigh");
			}
			else
			{
				g.SetTissue(SbLowerTissue.Defaults(prefix == "thigh"));
			}
			return;
		}
		g.TissueFollow = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Follow", 50f), 0f, 100f);
		g.TissueSpeed = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Speed", 0f), -1f, 1f);
		g.TissueAmount = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Amount", 1f), 0f, 5f);
		g.TissueImpact = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Impact", 1f), 0f, 3f);
		g.TissueBrace = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Bracing", 50f), 0f, 100f);
		g.TissueSmooth = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Smoothness", (prefix == "thigh") ? 0f : ((prefix == "siri") ? 50f : g.TissueSmooth)), 0f, 100f);
		g.TissueVertical = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Vertical", 50f), 0f, 100f);
		g.TissueLateral = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Lateral", 50f), 0f, 100f);
		g.TissueForward = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Forward", 50f), 0f, 100f);
		g.TissueSoftness = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Softness", 50f), 0f, 100f);
		g.TissueMobility = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Mobility", 50f), 0f, 100f);
		g.TissueDepth = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Depth", 50f), 0f, 100f);
		g.TissueAniso = Mathf.Clamp(ReadFloat(data, prefix + ".Tissue Anisotropy", 50f), 0f, 100f);
	}

	internal static void WriteGroup(Dictionary<string, object> d, string prefix, SbGroupSettings g)
	{
		WriteGroupExtra(d, prefix, g);
		d[prefix + ".Enabled"] = g.Enabled;
		d[prefix + ".Softness (Joint Physics)"] = g.JointPhysicsSoftness;
		d[prefix + ".Quickness Offset"] = g.QuicknessOffset;
		d[prefix + ".Root Firmness"] = g.RootFirmness;
		d[prefix + ".Tip Lag"] = g.TipLag;
		d[prefix + ".Motion Amount"] = g.MotionAmount;
		d[prefix + ".Bounce"] = g.Bounce;
		d[prefix + ".Recoil Loss"] = g.RecoilLoss;
		d[prefix + ".Large Motion Damping"] = g.LargeMotionDamping;
		d[prefix + ".Surface Softness Ratio"] = g.SurfaceSoftnessRatio;
		d[prefix + ".Internal Contrast"] = g.InternalContrast;
		d[prefix + ".Fiber Support"] = g.FiberSupport;
		d[prefix + ".Internal Mobility"] = g.InternalMobility;
		d[prefix + ".Directional Support"] = g.DirectionalSupport;
		d[prefix + ".Rebound Amount"] = g.ReboundAmount;
		d[prefix + ".Inertia Transfer"] = g.InertiaTransfer;
		WritePoseGravity(d, prefix, g);
		d[prefix + ".Shape Lift"] = g.ShapeLiftDeg;
		d[prefix + ".Shape Outward"] = g.ShapeOutDeg;
		d[prefix + ".Shape Depth"] = g.ShapeDepthPct;
		d[prefix + ".Rebound Profile Enabled"] = g.ReboundProfileEnabled;
		d[prefix + ".Rebound Root"] = g.ReboundRoot;
		d[prefix + ".Rebound Quarter"] = g.ReboundQuarter;
		d[prefix + ".Rebound Middle"] = g.ReboundMiddle;
		d[prefix + ".Rebound Outer"] = g.ReboundOuter;
		d[prefix + ".Rebound Tip"] = g.ReboundTip;
		d[prefix + ".Motion Profile Enabled"] = g.MotionProfileEnabled;
		d[prefix + ".Motion Root"] = g.MotionRoot;
		d[prefix + ".Motion Quarter"] = g.MotionQuarter;
		d[prefix + ".Motion Middle"] = g.MotionMiddle;
		d[prefix + ".Motion Outer"] = g.MotionOuter;
		d[prefix + ".Motion Tip"] = g.MotionTip;
		d[prefix + ".Following Root"] = g.FollowingRoot;
		d[prefix + ".Following Quarter"] = g.FollowingQuarter;
		d[prefix + ".Following Middle"] = g.FollowingMiddle;
		d[prefix + ".Following Outer"] = g.FollowingOuter;
		d[prefix + ".Following Tip"] = g.FollowingTip;
		d[prefix + ".Vertical Compliance"] = g.VerticalCompliance;
		d[prefix + ".Horizontal Compliance"] = g.HorizontalCompliance;
		d[prefix + ".Forward Compliance"] = g.ForwardCompliance;
		d[prefix + ".Material Variation"] = g.MaterialVariation;
		d[prefix + ".Local Viscoelasticity"] = g.LocalViscoelasticity;
		d[prefix + ".Contour Enabled"] = g.ContourEnabled;
		d[prefix + ".Tip Rounding"] = g.TipRounding;
		d[prefix + ".Tip Rounding Width"] = g.TipRoundingWidth;
		d[prefix + ".Crease Relaxation"] = g.CreaseRelaxation;
		d[prefix + ".Tissue Viscosity"] = g.TissueViscosity;
		d[prefix + ".Response Sharpness"] = g.ResponseSharpness;
		d[prefix + ".Stretch"] = g.Stretch;
		d[prefix + ".Squash"] = g.Squash;
		d[prefix + ".Sway"] = g.Sway;
		d[prefix + ".Joint Mass Offset"] = g.MassOffset;
	}

	protected override void OnReload(GameMode currentGameMode, bool maintainState)
	{
		// The card is not read: a character placed into the scene starts
		// from the standard (its first reload, nothing given to it yet). Any
		// other reload in Studio keeps what the character has. The scene's
		// own data for it (JellySceneController) comes before or after its
		// first reload, by the way the scene came in: Studio's Load spreads
		// over frames and the characters start first; Import, a copy and a
		// direct LoadScene call finish before the character's Start. And a
		// plugin may reload a character at any time; a character swapped for
		// another card (Studio's ChangeChara) is such a reload too and keeps
		// its settings, in both engines. maintainState (KKAPI) keeps them in
		// every mode.
		bool flag = maintainState || (_settingsGiven && currentGameMode == GameMode.Studio);
		ReadSettings(null, flag);
		_settingsGiven = true;
		bool emergencyDisabled = _emergencyDisabled;
		_emergencyDisabled = false;
		_exceptionCount = 0;
		_retryCount = 0;
		_retryExhausted = false;
		_retryTimer = 0f;
		_shapeWatchOff = false;
		_shapeRebuilds = 0;
		if (!maintainState)
		{
			_loadShapeOn = false;
		}
		if (emergencyDisabled)
		{
			SbMain.Log.LogInfo("[SoftBody] " + base.name + " OnReload(maintainState=" + maintainState + "): cleared the emergency stop flag");
		}
		if (!maintainState)
		{
			RequestRebuild("scene load (OnReload maintainState=false)", nextFrame: true);
			// The build right at load sees the scene still loading (pose,
			// animation, IK and the other characters not in place yet) and the
			// physics stood still until each part was switched off and on.
			// Do that switch once by itself when the scene has settled.
			_settleAt = Time.unscaledTime + 2.5f;
			LastReloadAt = Time.unscaledTime;
		}
	}

	/// <summary>An outfit change: the body's shape bones may move with it
	/// (KK_Pushup sets the bust per outfit), so the shape watch gets its
	/// builds back - after a few in a row it stops building until a load.</summary>
	protected override void OnCoordinateBeingLoaded(ChaFileCoordinate coordinate, bool maintainState)
	{
		base.OnCoordinateBeingLoaded(coordinate, maintainState);
		_shapeWatchOff = false;
		_shapeRebuilds = 0;
	}

	/// <summary>
	/// A character without data starts with every part on, breasts and
	/// butt too (the plugin takes them from the game's own physics the
	/// moment it is switched on for the character). Saved data always wins.
	/// </summary>
	private void MeshOnByDefault(Dictionary<string, object> data)
	{
		if (data == null || !data.ContainsKey("mune.Enabled"))
		{
			Mune.Enabled = true;
		}
		if (data == null || !data.ContainsKey("siri.Enabled"))
		{
			Siri.Enabled = true;
		}
		if (data == null || !data.ContainsKey("thigh.Enabled"))
		{
			Thigh.Enabled = true;
		}
		for (int seg = 1; seg <= SbGame.BellySegment; seg++)
		{
			if (data == null || !data.ContainsKey(SegmentPrefixes[seg] + ".Enabled"))
			{
				SegmentSettings(seg).Enabled = true;
			}
		}
	}

	internal static SbGroupSettings ReadReloadGroup(Dictionary<string, object> d, string prefix, SbGroupSettings current, bool maintainState)
	{
		if (maintainState && current != null)
		{
			return current;
		}
		bool flag = false;
		if (d != null)
		{
			foreach (string key in d.Keys)
			{
				if (key.StartsWith(prefix + ".", StringComparison.Ordinal))
				{
					flag = true;
					break;
				}
			}
		}
		SbGroupSettings sbGroupSettings = (flag ? new SbGroupSettings() : ((prefix == "mune") ? SbRegions.CreateStandard(0) : SbGroupSettings.CreateDefaults(breast: false)));
		sbGroupSettings.LastEnabled = current?.LastEnabled ?? false;
		if (flag)
		{
			ReadGroup(d, prefix, sbGroupSettings);
			if (!d.ContainsKey(prefix + ".Physics Style"))
			{
				// Older saves at Some / Many: the stronger levels.
				SbUI.UpgradeMeshLevel(sbGroupSettings, (prefix == "mune") ? 0 : ((prefix == "siri") ? 1 : (-1)));
				// Saved at Little / Some: up to the standard (Many).
				SbUI.UpgradeMeshToStandard(sbGroupSettings, (prefix == "mune") ? 0 : ((prefix == "siri") ? 1 : (-1)));
			}
			// A breast saved under an older styles revision takes its
			// style's current settings (its sliders with it) - a Soft breast
			// only below revision 3, the last one that changed Soft.
			float savedRevision = (prefix == "mune") ? ReadFloat(d, "mune.Style Revision", 0f) : 0f;
			if (prefix == "mune" && savedRevision < (float)SbStyle.BreastRevision && (sbGroupSettings.Style != SbStyle.Soft || savedRevision < 3f))
			{
				SbPresetSettings.Apply(SbPresetSettings.Capture(SbRegions.StylePreset(0, sbGroupSettings.Style)), sbGroupSettings);
			}
		}
		return sbGroupSettings;
	}

	internal static void ReadGroup(Dictionary<string, object> d, string prefix, SbGroupSettings g)
	{
		g.Enabled = ReadBool(d, prefix + ".Enabled", fallback: false);
		g.JointPhysicsSoftness = Mathf.Clamp(ReadFloat(d, prefix + ".Softness (Joint Physics)", g.JointPhysicsSoftness), 0f, 100f);
		g.QuicknessOffset = ReadFloat(d, prefix + ".Quickness Offset", g.QuicknessOffset);
		g.RootFirmness = Mathf.Clamp01(ReadFloat(d, prefix + ".Root Firmness", g.RootFirmness));
		g.TipLag = Mathf.Clamp01(ReadFloat(d, prefix + ".Tip Lag", g.TipLag));
		g.MotionAmount = Mathf.Clamp(ReadFloat(d, prefix + ".Motion Amount", 1f), 0f, 6f);
		g.Bounce = Mathf.Clamp01(ReadFloat(d, prefix + ".Bounce", g.Bounce));
		g.RecoilLoss = Mathf.Clamp01(ReadFloat(d, prefix + ".Recoil Loss", 0.5f));
		g.LargeMotionDamping = Mathf.Clamp(ReadFloat(d, prefix + ".Large Motion Damping", 0.7f), 0f, 3f);
		g.SurfaceSoftnessRatio = Mathf.Clamp(ReadFloat(d, prefix + ".Surface Softness Ratio", 1f), 0.3f, 3f);
		g.InternalContrast = Mathf.Clamp(ReadFloat(d, prefix + ".Internal Contrast", 60f), 0f, 100f);
		g.FiberSupport = Mathf.Clamp(ReadFloat(d, prefix + ".Fiber Support", 35f), 0f, 100f);
		g.InternalMobility = Mathf.Clamp(ReadFloat(d, prefix + ".Internal Mobility", 65f), 0f, 100f);
		g.DirectionalSupport = Mathf.Clamp(ReadFloat(d, prefix + ".Directional Support", 55f), 0f, 100f);
		g.ReboundAmount = Mathf.Clamp(ReadFloat(d, prefix + ".Rebound Amount", 1f), 0f, 2f);
		g.InertiaTransfer = Mathf.Clamp(ReadFloat(d, prefix + ".Inertia Transfer", 1f), 0.25f, 4f);
		ReadPoseGravity(d, prefix, g);
		g.ShapeLiftDeg = SbRestShape.Angle(ReadFloat(d, prefix + ".Shape Lift", g.ShapeLiftDeg));
		g.ShapeOutDeg = SbRestShape.Angle(ReadFloat(d, prefix + ".Shape Outward", g.ShapeOutDeg));
		g.ShapeDepthPct = SbRestShape.Depth(ReadFloat(d, prefix + ".Shape Depth", g.ShapeDepthPct));
		g.ReboundProfileEnabled = ReadBool(d, prefix + ".Rebound Profile Enabled", fallback: true);
		g.ReboundRoot = Mathf.Clamp(ReadFloat(d, prefix + ".Rebound Root", 1f), 0f, 1.5f);
		g.ReboundQuarter = Mathf.Clamp(ReadFloat(d, prefix + ".Rebound Quarter", 1f), 0f, 1.5f);
		g.ReboundMiddle = Mathf.Clamp(ReadFloat(d, prefix + ".Rebound Middle", 1f), 0f, 1.5f);
		g.ReboundOuter = Mathf.Clamp(ReadFloat(d, prefix + ".Rebound Outer", 0.85f), 0f, 1.5f);
		g.ReboundTip = Mathf.Clamp(ReadFloat(d, prefix + ".Rebound Tip", 0.65f), 0f, 1.5f);
		g.MotionProfileEnabled = ReadBool(d, prefix + ".Motion Profile Enabled", fallback: true);
		g.MotionRoot = Mathf.Clamp(ReadFloat(d, prefix + ".Motion Root", 1f), 0f, 2f);
		g.MotionQuarter = Mathf.Clamp(ReadFloat(d, prefix + ".Motion Quarter", 1f), 0f, 2f);
		g.MotionMiddle = Mathf.Clamp(ReadFloat(d, prefix + ".Motion Middle", 1f), 0f, 2f);
		g.MotionOuter = Mathf.Clamp(ReadFloat(d, prefix + ".Motion Outer", 1f), 0f, 2f);
		g.MotionTip = Mathf.Clamp(ReadFloat(d, prefix + ".Motion Tip", 1f), 0f, 2f);
		g.FollowingRoot = Mathf.Clamp(ReadFloat(d, prefix + ".Following Root", 1f), 0.5f, 2f);
		g.FollowingQuarter = Mathf.Clamp(ReadFloat(d, prefix + ".Following Quarter", 1f), 0.5f, 2f);
		g.FollowingMiddle = Mathf.Clamp(ReadFloat(d, prefix + ".Following Middle", 1f), 0.5f, 2f);
		g.FollowingOuter = Mathf.Clamp(ReadFloat(d, prefix + ".Following Outer", 1f), 0.5f, 2f);
		g.FollowingTip = Mathf.Clamp(ReadFloat(d, prefix + ".Following Tip", 1f), 0.5f, 2f);
		g.VerticalCompliance = Mathf.Clamp(ReadFloat(d, prefix + ".Vertical Compliance", 35f), 0f, 100f);
		g.HorizontalCompliance = Mathf.Clamp(ReadFloat(d, prefix + ".Horizontal Compliance", 69.96765f), 0f, 100f);
		g.ForwardCompliance = Mathf.Clamp(ReadFloat(d, prefix + ".Forward Compliance", 35f), 0f, 100f);
		g.MaterialVariation = Mathf.Clamp(ReadFloat(d, prefix + ".Material Variation", 65f), 0f, 100f);
		g.LocalViscoelasticity = Mathf.Clamp(ReadFloat(d, prefix + ".Local Viscoelasticity", 15.811388f), 0f, 100f);
		g.ContourEnabled = ReadBool(d, prefix + ".Contour Enabled", fallback: true);
		g.TipRounding = Mathf.Clamp(ReadFloat(d, prefix + ".Tip Rounding", 55f), 0f, 100f);
		g.TipRoundingWidth = Mathf.Clamp(ReadFloat(d, prefix + ".Tip Rounding Width", 45f), 0f, 100f);
		g.CreaseRelaxation = Mathf.Clamp(ReadFloat(d, prefix + ".Crease Relaxation", 30f), 0f, 100f);
		g.TissueViscosity = Mathf.Clamp(ReadFloat(d, prefix + ".Tissue Viscosity", 35f), 0f, 100f);
		g.ResponseSharpness = Mathf.Clamp(ReadFloat(d, prefix + ".Response Sharpness", 50f), 0f, 100f);
		g.Stretch = Mathf.Clamp(ReadFloat(d, prefix + ".Stretch", g.Stretch), 0f, 2f);
		g.Squash = Mathf.Clamp(ReadFloat(d, prefix + ".Squash", g.Squash), 0f, 2f);
		g.Sway = Mathf.Clamp(ReadFloat(d, prefix + ".Sway", g.Sway), 0f, 2f);
		g.MassOffset = ReadFloat(d, prefix + ".Joint Mass Offset", g.MassOffset);
		ReadGroupExtra(d, prefix, g);
	}

	internal static void WritePoseGravity(Dictionary<string, object> d, string prefix, SbGroupSettings g)
	{
		d[prefix + ".Pose Gravity Upright"] = g.PoseGravityUpright;
		d[prefix + ".Pose Gravity Inverted"] = g.PoseGravityInverted;
		d[prefix + ".Pose Gravity Forward"] = g.PoseGravityForward;
		d[prefix + ".Pose Gravity Back"] = g.PoseGravityBack;
		d[prefix + ".Pose Gravity Side"] = g.PoseGravitySide;
	}

	internal static void ReadPoseGravity(Dictionary<string, object> d, string prefix, SbGroupSettings g)
	{
		float load = ReadFiniteGravity(d, prefix + ".Gravity Loading", 0.65f, 3f);
		g.PoseGravityUpright = ReadPoseGravityValue(d, prefix, "Upright", load);
		g.PoseGravityInverted = ReadPoseGravityValue(d, prefix, "Inverted", load);
		g.PoseGravityForward = ReadPoseGravityValue(d, prefix, "Forward", load);
		g.PoseGravityBack = ReadPoseGravityValue(d, prefix, "Back", load);
		g.PoseGravitySide = ReadPoseGravityValue(d, prefix, "Side", load);
	}

	private static float ReadPoseGravityValue(Dictionary<string, object> d, string prefix, string pose, float load)
	{
		string key = prefix + ".Pose Gravity " + pose;
		if (!d.ContainsKey(key))
		{
			return load;
		}
		return ReadFiniteGravity(d, key, 0.65f, 6f);
	}

	private static float ReadFiniteGravity(Dictionary<string, object> d, string key, float fallback, float max)
	{
		float num = ReadFloat(d, key, fallback);
		if (!float.IsNaN(num) && !float.IsInfinity(num))
		{
			return Mathf.Clamp(num, 0f, max);
		}
		return fallback;
	}

	private static bool ReadBool(Dictionary<string, object> d, string key, bool fallback)
	{
		if (!d.TryGetValue(key, out var value))
		{
			return fallback;
		}
		if (!(value is bool))
		{
			return fallback;
		}
		return (bool)value;
	}

	private static float ReadFloat(Dictionary<string, object> d, string key, float fallback)
	{
		if (!d.TryGetValue(key, out var value))
		{
			return fallback;
		}
		if (value is float)
		{
			return (float)value;
		}
		if (value is double)
		{
			return (float)(double)value;
		}
		return fallback;
	}

	internal SbCapsuleSnapshot CaptureContactSnapshot(float dt)
	{
		if (Mune != null)
		{
			Mune.ContactPar.Objects = (Mune.ContactObjects ? 1f : 0f);
		}
		int all = 0;
		if (SbMain.MeshContact)
		{
			AddContactBits(Mune, 1, ref all);
		}
		BreastContactOffFrame((all & 1) != 0);
		// Soft contact is a zone's own switch: the butt's and the thighs' (one
		// lattice) and the belly's here, the breasts' above. Calves and arms
		// on the mesh take no contact (their bone zones, which press, run
		// only without the mesh engine).
		if (SbMain.MeshContact)
		{
			AddContactBits(Siri, 2, ref all);
			AddContactBits(Thigh, 2, ref all);
			AddContactBits(Belly, 2, ref all);
		}
		SbObjectScene.Tick();
		if (all == 0)
		{
			return null;
		}
		if (contactSnapshotFrame == Time.frameCount)
		{
			return contactSnapshot;
		}
		SbAllocProbe.Span partAt = SbAllocProbe.Open();
		if (MuneUnit != null)
		{
			if (MuneUnit.LeftRegion != null)
			{
				MuneUnit.LeftRegion.EnsureContactNormals();
			}
			if (MuneUnit.RightRegion != null)
			{
				MuneUnit.RightRegion.EnsureContactNormals();
			}
		}
		if (MuneUnit != null && SbContactMask.BreastOn(Mune))
		{
			SbVolume.SoftPrefetch(MuneUnit.LeftRegion);
			SbVolume.SoftPrefetch(MuneUnit.RightRegion);
		}
		SbAllocProbe.Close(SbAllocProbe.CapNormals, partAt);
		partAt = SbAllocProbe.Open();
		if (((uint)all & (1u)) != 0)
		{
			SbContactRefineMesh.Ensure(this);
		}
		SbAllocProbe.Close(SbAllocProbe.CapRefine, partAt);
		contactSnapshotFrame = Time.frameCount;
		contactSnapshot.Begin();
		contactSnapshot.Surfaces.Begin();
		// The bodies' own surfaces, for the zones whose skin lies on them: the
		// breasts and, with their Soft contact, the butt, thighs and belly.
		bool flag = SbContactMask.BreastOn(Mune) || (all & 2) != 0;
		for (int i = 0; i < LiveCharas.Count; i++)
		{
			SbChara sbChara = LiveCharas[i];
			if (sbChara == null || sbChara.ChaControl == null || !sbChara.ChaControl.gameObject.activeInHierarchy || !SbGame.BodyShown(sbChara.ChaControl))
			{
				continue;
			}
			partAt = SbAllocProbe.Open();
			SbContactRig sbContactRig = SbContactRig.For(sbChara);
			if (sbContactRig != null)
			{
				AddSources(sbContactRig.Game, sbChara == this, all);
			}
			SbAllocProbe.Close(SbAllocProbe.CapRigs, partAt);
			if (flag)
			{
				partAt = SbAllocProbe.Open();
				SbContactSurfaceRig sbContactSurfaceRig = SbContactSurfaceRig.For(sbChara);
				SbContactSurfaceRig.Frame frame = ((sbContactSurfaceRig != null && sbContactSurfaceRig.Count > 0) ? sbContactSurfaceRig.Capture(dt) : null);
				if (frame != null)
				{
					frame.BreastSoft = SbContactMask.BreastOn(sbChara.Mune);
					contactSnapshot.Surfaces.Add(frame, sbChara == this);
				}
				SbAllocProbe.Close(SbAllocProbe.CapSurfaces, partAt);
			}
		}
		if (flag && Mune.ContactPar.Objects >= 0.5f)
		{
			long objectsAt = Stopwatch.GetTimestamp();
			partAt = SbAllocProbe.Open();
			contactSnapshot.Surfaces.Objects = SbObjectScene.Capture(dt);
			SbAllocProbe.Close(SbAllocProbe.CapObjects, partAt);
			PerfObjectsMs += (float)((double)(Stopwatch.GetTimestamp() - objectsAt) * 1000.0 / (double)Stopwatch.Frequency);
			contactSnapshot.Surfaces.Receiver = ((base.ChaControl != null) ? base.ChaControl.GetInstanceID() : 0);
		}
		return contactSnapshot;
	}

	private void BreastContactOffFrame(bool on)
	{
		if (on)
		{
			breastContactOffFrames = 0;
		}
		else if (breastContactOffLast != Time.frameCount)
		{
			breastContactOffLast = Time.frameCount;
			if (breastContactOffFrames < 30)
			{
				breastContactOffFrames++;
			}
			if (breastContactOffFrames >= 30)
			{
				SbContactRefineMesh.Release(this);
			}
		}
	}

	/// <summary>A lower zone with its Soft contact on - the butt's or the
	/// thighs' (one lattice), the belly's: its skin lies on the touching
	/// bodies and on the scene's objects (SbObjectScene's reach).</summary>
	internal bool LowerSoftContact()
	{
		if (!SbMain.MeshContact)
		{
			return false;
		}
		return (Siri != null && Siri.Active && Siri.ContactOn) || (Thigh != null && Thigh.Active && Thigh.ContactOn) || (Belly != null && Belly.Active && Belly.ContactOn);
	}

	private static void AddContactBits(SbGroupSettings g, int bits, ref int all)
	{
		if (g != null && g.Active && g.ContactOn)
		{
			all |= bits;
		}
	}

	private void AddSources(List<SbContactSource> sources, bool own, int bits)
	{
		if (bits == 0)
		{
			return;
		}
		// Contact > Thickness and Starts at: every touching capsule that much
		// thicker - or thinner, the body sinking in that far first - never
		// below a tenth of itself.
		float thick = SbUnits.Len(SbMain.ContactThickM + SbMain.ContactStartM);
		for (int i = 0; i < sources.Count; i++)
		{
			SbContactSource sbContactSource = sources[i];
			int num = (own ? SbContactMask.Own(sbContactSource.Part, sbContactSource.Side) : SbContactMask.Other(sbContactSource.Part)) & bits;
			if (num != 0 && sbContactSource.Update())
			{
				contactSnapshot.Add(sbContactSource.P0, sbContactSource.P1, Mathf.Max(sbContactSource.R + thick, sbContactSource.R * 0.1f), sbContactSource.V0, sbContactSource.V1, num, SbContactMask.Half(sbContactSource.Part) & num, sbContactSource.Part == SbContactPart.Hand);
			}
		}
	}

	private void UpdateLowerActivity()
	{
		LowerActivity.Enabled = (Siri != null && Siri.Enabled) || (Thigh != null && Thigh.Enabled);
		LowerActivity.CharacterOff = !PhysicsOn;
		for (int seg = 1; seg <= SbGame.BellySegment; seg++)
		{
			SbGroupSettings sbGroupSettings = SegmentSettings(seg);
			SbGroupSettings sbGroupSettings2 = SegmentActivity(seg);
			sbGroupSettings2.Enabled = sbGroupSettings != null && sbGroupSettings.Enabled;
			sbGroupSettings2.CharacterOff = !PhysicsOn;
		}
	}

	private bool LowerModelComplete()
	{
		int expected = 2;
		for (int seg = 1; seg <= SbGame.BellySegment; seg++)
		{
			if (SegmentSettings(seg) != null && SegmentSettings(seg).Active)
			{
				expected += (SbGame.SegmentSided(seg) ? 2 : 1);
			}
		}
		if (LowerRegions.Count != expected || BodySmr == null)
		{
			return false;
		}
		SbSkinApplier applier = SbSkin.GetApplier(BodySmr);
		if (applier == null || !applier.Built)
		{
			return false;
		}
		bool flag = false;
		bool flag2 = false;
		foreach (SbSkinRegion lowerRegion in LowerRegions)
		{
			if (lowerRegion == null || lowerRegion.Bulk == null || lowerRegion.Shell == null || lowerRegion.LowerTissue == null || !applier.Regions.Contains(lowerRegion))
			{
				return false;
			}
			if (lowerRegion.Bulk.IsLeft)
			{
				flag = true;
			}
			else
			{
				flag2 = true;
			}
		}
		return flag && flag2;
	}

	private static string LowerMapKey(int i)
	{
		if (i >= 3)
		{
			return ".Lower Map B" + (i - 3);
		}
		return ".Lower Map A" + i;
	}
}
