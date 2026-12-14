using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbRig
{
	private sealed class SbOffCheckEntry
	{
		internal SbChara Owner;

		internal bool IsMune;

		internal DynamicBone_Ver02 Db;

		internal Quaternion[] Rot = new Quaternion[8];

		internal int CaptureFrame = -1;

		internal float LastSampleTime = -100f;
	}

	private static readonly Dictionary<DynamicBone_Ver02, SbBulk> _bulks = new Dictionary<DynamicBone_Ver02, SbBulk>();

	/// <summary>The parts as a live view, taken once: the frame loops walk it
	/// without a new collection each time.</summary>
	private static readonly Dictionary<DynamicBone_Ver02, SbBulk>.ValueCollection _bulkValues = _bulks.Values;

	private static readonly Dictionary<Transform, SbAnchorSnapshot> _anchorSnapshots = new Dictionary<Transform, SbAnchorSnapshot>();

	private static bool _harmonyPrefixExceptionLogged;

	private static readonly List<Transform> _anchorScratch = new List<Transform>();

	private static bool _reinitResolveLogged;

	private static readonly Dictionary<DynamicBone_Ver02, SbOffCheckEntry> _offCheck = new Dictionary<DynamicBone_Ver02, SbOffCheckEntry>();

	private static readonly List<SbOffCheckEntry> _offCheckList = new List<SbOffCheckEntry>();

	private static readonly Dictionary<SbChara, int> _offDbDone = new Dictionary<SbChara, int>();

	private static int _offDbDoneFrame = -1;

	private static readonly Dictionary<SbChara, int> _totalBulksPerOwner = new Dictionary<SbChara, int>();

	private static readonly Dictionary<SbChara, int> _processedThisFrame = new Dictionary<SbChara, int>();

	private static readonly HashSet<SbChara> _tickedThisFrame = new HashSet<SbChara>();

	private static int _lastProcessFrame = -1;

	private static readonly List<SbChara> _fallbackScratch = new List<SbChara>();

	private static float _diagTimer10;


	private static float _diagTimerLive;

	private static float _liveLastRealtime = -1f;

	private static int _liveLastFrame = -1;

	private static long _gcLastBytes = -1L;

	private static readonly List<SbChara> _ownerScratch = new List<SbChara>();

	private static readonly StringBuilder _liveSb = new StringBuilder(256);

	private static bool _liveLengthVerified;

	private static float _frameEndMs;

	private static int _frameEndFrames;

	private static readonly List<SbChara> _teleportOwners = new List<SbChara>();

	private static readonly List<SbAnchorSnapshot> _teleportSnapshots = new List<SbAnchorSnapshot>();

	internal static void CopyBulksTo(List<SbBulk> dest)
	{
		if (dest == null)
		{
			return;
		}
		dest.Clear();
		foreach (SbBulk value in _bulkValues)
		{
			dest.Add(value);
		}
	}

	internal static void InitHarmony(Harmony harmony)
	{
		MethodInfo original = AccessTools.Method(typeof(DynamicBone_Ver02), "LateUpdate");
		HarmonyMethod prefix = new HarmonyMethod(typeof(SbRig), "LateUpdatePrefix");
		HarmonyMethod postfix = new HarmonyMethod(typeof(SbRig), "LateUpdatePostfix");
		harmony.Patch(original, prefix, postfix);
		SbMain.Log.LogInfo("[SoftBody] Prefix installed on DynamicBone_Ver02.LateUpdate");
	}

	internal static void Register(DynamicBone_Ver02 db, SbBulk bulk)
	{
		if (!(db == null) && bulk != null)
		{
			_bulks[db] = bulk;
		}
	}

	internal static void ReleaseForCharacter(IEnumerable<DynamicBone_Ver02> dbs, SbChara owner)
	{
		List<Transform> list = new List<Transform>();
		if (dbs != null)
		{
			foreach (DynamicBone_Ver02 db in dbs)
			{
				if (!(db == null) && _bulks.TryGetValue(db, out var value))
				{
					_bulks.Remove(db);
					if (value.Anchor != null && !list.Contains(value.Anchor))
					{
						list.Add(value.Anchor);
					}
				}
			}
		}
		for (int i = 0; i < list.Count; i++)
		{
			Transform transform = list[i];
			bool flag = false;
			foreach (SbBulk value2 in _bulkValues)
			{
				if (value2.Anchor == transform)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				_anchorSnapshots.Remove(transform);
			}
		}
		_anchorScratch.Clear();
		foreach (KeyValuePair<Transform, SbAnchorSnapshot> anchorSnapshot in _anchorSnapshots)
		{
			if (anchorSnapshot.Key == null)
			{
				_anchorScratch.Add(anchorSnapshot.Key);
			}
		}
		for (int j = 0; j < _anchorScratch.Count; j++)
		{
			_anchorSnapshots.Remove(_anchorScratch[j]);
		}
		_anchorScratch.Clear();
		if (owner != null)
		{
			_totalBulksPerOwner.Remove(owner);
			_processedThisFrame.Remove(owner);
			_tickedThisFrame.Remove(owner);
		}
	}

	internal static int CountBulksForOwner(SbChara owner)
	{
		if (owner == null)
		{
			return 0;
		}
		int num = 0;
		foreach (SbBulk value in _bulkValues)
		{
			if (value.Owner == owner)
			{
				num++;
			}
		}
		return num;
	}

	private static readonly FieldInfo ParticlesField = AccessTools.Field(typeof(DynamicBone_Ver02), "Particles");

	private struct KeptParticle
	{
		internal bool RotationCalc;

		internal float Damping;

		internal float Elasticity;

		internal float Stiffness;

		internal float Inert;
	}

	private static readonly List<KeptParticle> _keptParticles = new List<KeptParticle>();

	/// <summary>
	/// The gravity and each particle's damping, elasticity, stiffness, inert
	/// and rotation switch, as the DynamicBone has them before it is handed
	/// back: its reinit rebuilds the particles from its pattern, which would
	/// drop values another plugin wrote into the particles alone
	/// (BreastPhysicsController's butt values). Put back after the reinit
	/// (PutBackParticleValues), so the DynamicBone returns as it was.
	/// </summary>
	private static bool KeepParticleValues(DynamicBone_Ver02 db, out Vector3 gravity)
	{
		gravity = db.Gravity;
		_keptParticles.Clear();
		if (!(ParticlesField?.GetValue(db) is List<DynamicBone_Ver02.Particle> list))
		{
			return false;
		}
		for (int i = 0; i < list.Count; i++)
		{
			DynamicBone_Ver02.Particle p = list[i];
			_keptParticles.Add((p == null) ? default(KeptParticle) : new KeptParticle
			{
				RotationCalc = p.IsRotationCalc,
				Damping = p.Damping,
				Elasticity = p.Elasticity,
				Stiffness = p.Stiffness,
				Inert = p.Inert
			});
		}
		return true;
	}

	private static void PutBackParticleValues(DynamicBone_Ver02 db, Vector3 gravity)
	{
		if (!(ParticlesField?.GetValue(db) is List<DynamicBone_Ver02.Particle> list) || list.Count != _keptParticles.Count)
		{
			return;
		}
		db.Gravity = gravity;
		for (int i = 0; i < list.Count; i++)
		{
			DynamicBone_Ver02.Particle p = list[i];
			if (p != null)
			{
				KeptParticle k = _keptParticles[i];
				p.IsRotationCalc = k.RotationCalc;
				p.Damping = k.Damping;
				p.Elasticity = k.Elasticity;
				p.Stiffness = k.Stiffness;
				p.Inert = k.Inert;
			}
		}
	}

	internal static bool TryReinitDynamicBone(DynamicBone_Ver02 db)
	{
		if (db == null)
		{
			return false;
		}
		bool kept = KeepParticleValues(db, out var keptGravity);
		try
		{
			return ReinitDynamicBone(db);
		}
		finally
		{
			if (kept)
			{
				PutBackParticleValues(db, keptGravity);
			}
			_keptParticles.Clear();
		}
	}

	private static bool ReinitDynamicBone(DynamicBone_Ver02 db)
	{
		Type typeFromHandle = typeof(DynamicBone_Ver02);
		string[] array = new string[5] { "SetupParticles", "ResetPosition", "InitLocalPosition", "InitTransforms", "ResetParticlesPosition" };
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = new StringBuilder();
		bool flag = false;
		MethodInfo methodInfo = AccessTools.Method(typeFromHandle, "ResetPosition");
		flag = methodInfo != null && methodInfo.GetParameters().Length == 0;
		List<string> list = new List<string>();
		HashSet<string> hashSet = new HashSet<string>();
		bool flag2 = false;
		foreach (string text in array)
		{
			if (flag && !flag2 && (text == "InitLocalPosition" || text == "InitTransforms"))
			{
				continue;
			}
			MethodInfo methodInfo2 = AccessTools.Method(typeFromHandle, text);
			if (methodInfo2 == null || methodInfo2.GetParameters().Length != 0)
			{
				continue;
			}
			list.Add(text);
			try
			{
				methodInfo2.Invoke(db, null);
				hashSet.Add(text);
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append("→");
				}
				stringBuilder.Append(text);
			}
			catch (Exception ex)
			{
				if (stringBuilder2.Length > 0)
				{
					stringBuilder2.Append(",");
				}
				stringBuilder2.Append(text).Append("(").Append(ex.GetBaseException().Message)
					.Append(")");
				if (text == "ResetPosition")
				{
					flag2 = true;
				}
			}
		}
		bool flag3 = list.Count > 0;
		for (int j = 0; j < list.Count; j++)
		{
			string text2 = list[j];
			if (!hashSet.Contains(text2) && (!(text2 == "ResetPosition") || !hashSet.Contains("InitLocalPosition") || !hashSet.Contains("InitTransforms")))
			{
				flag3 = false;
			}
		}
		if (!_reinitResolveLogged)
		{
			_reinitResolveLogged = true;
			SbMain.Log.LogInfo("[SoftBody] DynamicBone reinit sequence (details on the first run only): ran=" + ((stringBuilder.Length > 0) ? stringBuilder.ToString() : "(none could be resolved)") + " all succeeded=" + (flag3 ? "yes" : "no") + ((stringBuilder2.Length > 0) ? (" / exception=" + stringBuilder2) : "") + (flag2 ? " / ResetPosition threw => fell through to InitLocalPosition/InitTransforms" : "") + " | reference: vanilla is Awake=InitNodeParticle->SetupParticles->InitLocalPosition->InitTransforms, OnEnable=ResetParticlesPosition");
		}
		else if (!flag3)
		{
			SbMain.Log.LogInfo("[SoftBody] DynamicBone reinit did not fully succeed: ran=" + ((stringBuilder.Length > 0) ? stringBuilder.ToString() : "(none)") + ((stringBuilder2.Length > 0) ? (" / exception=" + stringBuilder2) : ""));
		}
		if (flag3)
		{
			return true;
		}
		try
		{
			if (db.enabled)
			{
				db.enabled = false;
				db.enabled = true;
				return true;
			}
			return false;
		}
		catch (Exception ex2)
		{
			SbMain.Log.LogInfo("[SoftBody] Could not reinitialize DynamicBone even with the enabled toggle: " + ex2.Message);
			return false;
		}
	}

	private static bool LateUpdatePrefix(DynamicBone_Ver02 __instance)
	{
		try
		{
			return LateUpdatePrefixInner(__instance);
		}
		catch (Exception ex)
		{
			if (!_harmonyPrefixExceptionLogged)
			{
				_harmonyPrefixExceptionLogged = true;
				SbMain.Log.LogInfo("[SoftBody] Exception in LateUpdatePrefix (falling back to pass-through from now on, logged only this once): " + ex);
			}
			return true;
		}
	}

	internal static void RegisterOffCheck(DynamicBone_Ver02 db, SbChara owner, bool isMune)
	{
		if (!(db == null) && !(owner == null))
		{
			SbOffCheckEntry sbOffCheckEntry = new SbOffCheckEntry
			{
				Owner = owner,
				IsMune = isMune,
				Db = db
			};
			_offCheck[db] = sbOffCheckEntry;
			_offCheckList.Add(sbOffCheckEntry);
		}
	}

	internal static void ClearOffCheck(SbChara owner)
	{
		for (int num = _offCheckList.Count - 1; num >= 0; num--)
		{
			SbOffCheckEntry sbOffCheckEntry = _offCheckList[num];
			if (!(sbOffCheckEntry.Owner != owner))
			{
				if (sbOffCheckEntry.Db != null)
				{
					_offCheck.Remove(sbOffCheckEntry.Db);
				}
				_offCheckList.RemoveAt(num);
			}
		}
	}

	private static void LateUpdatePostfix(DynamicBone_Ver02 __instance)
	{
		try
		{
			if (!SbMain.DiagnosticLogEnabled || __instance == null || _offCheck.Count == 0)
			{
				return;
			}
			string text = SbGame.GroupKey(__instance);
			if (text != "Mune_L" && text != "Mune_R" && text != "Siri_L" && text != "Siri_R")
			{
				return;
			}
			SbChara sbChara = null;
			SbOffCheckEntry value2;
			if (_bulks.TryGetValue(__instance, out var value))
			{
				sbChara = value.Owner;
			}
			else if (_offCheck.TryGetValue(__instance, out value2))
			{
				sbChara = value2.Owner;
			}
			if (sbChara == null)
			{
				return;
			}
			int frameCount = Time.frameCount;
			if (_offDbDoneFrame != frameCount)
			{
				_offDbDoneFrame = frameCount;
				_offDbDone.Clear();
			}
			_offDbDone.TryGetValue(sbChara, out var value3);
			value3++;
			_offDbDone[sbChara] = value3;
			if (value3 < sbChara.TargetDbTotal)
			{
				return;
			}
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			for (int i = 0; i < _offCheckList.Count; i++)
			{
				SbOffCheckEntry sbOffCheckEntry = _offCheckList[i];
				if (sbOffCheckEntry.Owner != sbChara || sbOffCheckEntry.Db == null || realtimeSinceStartup - sbOffCheckEntry.LastSampleTime < 1f)
				{
					continue;
				}
				sbOffCheckEntry.LastSampleTime = realtimeSinceStartup;
				List<Transform> bones = sbOffCheckEntry.Db.Bones;
				if (bones != null)
				{
					int num = Mathf.Min(bones.Count, sbOffCheckEntry.Rot.Length);
					for (int j = 0; j < num; j++)
					{
						sbOffCheckEntry.Rot[j] = ((bones[j] != null) ? bones[j].localRotation : Quaternion.identity);
					}
					sbOffCheckEntry.CaptureFrame = frameCount;
				}
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("LateUpdatePostfix(OffCheck)", e);
		}
	}

	internal static void OffCheckCompare()
	{
		if (!SbMain.DiagnosticLogEnabled || _offCheckList.Count == 0)
		{
			return;
		}
		int frameCount = Time.frameCount;
		for (int i = 0; i < _offCheckList.Count; i++)
		{
			SbOffCheckEntry sbOffCheckEntry = _offCheckList[i];
			if (sbOffCheckEntry.CaptureFrame != frameCount || sbOffCheckEntry.Db == null)
			{
				continue;
			}
			sbOffCheckEntry.CaptureFrame = -1;
			List<Transform> bones = sbOffCheckEntry.Db.Bones;
			if (bones == null)
			{
				continue;
			}
			int num = Mathf.Min(bones.Count, sbOffCheckEntry.Rot.Length);
			float num2 = 0f;
			int num3 = -1;
			for (int j = 0; j < num; j++)
			{
				if (!(bones[j] == null))
				{
					float num4 = Quaternion.Angle(sbOffCheckEntry.Rot[j], bones[j].localRotation);
					if (num4 > num2)
					{
						num2 = num4;
						num3 = j;
					}
				}
			}
			bool flag = _bulks.ContainsKey(sbOffCheckEntry.Db);
			SbMain.Log.LogInfo("[SoftBody][OffCheck] " + ((sbOffCheckEntry.Owner != null) ? sbOffCheckEntry.Owner.name : "?") + " " + sbOffCheckEntry.Db.Comment + " diff=" + num2.ToString("F3") + "°(bones=" + num + ((num3 >= 0 && bones[num3] != null) ? (" max=" + bones[num3].name) : "") + ", DB.enabled=" + sbOffCheckEntry.Db.enabled + ", bulk registered=" + flag + ", reference point=after LateUpdate of all target DBs)" + ((num2 < 0.001f && !flag) ? " OK" : " differs (cause undetermined)"));
		}
	}

	internal static void SetTotalBulksForOwner(SbChara owner, int count)
	{
		if (!(owner == null))
		{
			_totalBulksPerOwner[owner] = count;
		}
	}

	private static bool LateUpdatePrefixInner(DynamicBone_Ver02 __instance)
	{
		// Only a part this plugin registered is looked at: every other
		// DynamicBone of the scene (a character the plugin is off for) goes
		// on untouched, without even a bone name read.
		if (__instance == null || !SbMain.GloballyEnabled || !_bulks.ContainsKey(__instance))
		{
			return true;
		}
		string text = SbGame.GroupKey(__instance);
		switch (text)
		{
		default:
			if (!(text == "Siri_R"))
			{
				return true;
			}
			break;
		case "Mune_L":
		case "Mune_R":
		case "Siri_L":
			break;
		}
		if (!SbMain.GloballyEnabled)
		{
			return true;
		}
		if (!_bulks.TryGetValue(__instance, out var value))
		{
			return true;
		}
		if (value.Owner != null && value.Owner.WritesSuspended)
		{
			return true;
		}
		if (!value.Built || !value.HandlersReady || !(value.Owner != null) || value.Suspended || SbUI.IsGroupDisabled(value))
		{
			CaptureAnchorSnapshot(value);
		}
		// At strength 0 the part is the game's again (DynamicBone runs).
		bool num = value.Built && value.HandlersReady && value.Owner != null && !SbUI.IsGroupDisabled(value) && !value.Owner.MeshGainZero(value.Settings);
		if (value.Owner != null)
		{
			NotifyBulkProcessed(value.Owner, deferToFrameEnd: true);
		}
		return !num;
	}

	private static void NotifyBulkProcessed(SbChara owner, bool deferToFrameEnd)
	{
		BeginFrameIfNeeded();
		_processedThisFrame.TryGetValue(owner, out var value);
		value++;
		_processedThisFrame[owner] = value;
		if (!deferToFrameEnd && _totalBulksPerOwner.TryGetValue(owner, out var value2) && value2 > 0 && value == value2)
		{
			RunTickOwner(owner);
		}
	}

	private static void BeginFrameIfNeeded()
	{
		int frameCount = Time.frameCount;
		if (frameCount != _lastProcessFrame)
		{
			_lastProcessFrame = frameCount;
			_processedThisFrame.Clear();
			_tickedThisFrame.Clear();
		}
	}

	private static void RunTickOwner(SbChara owner)
	{
		if (owner == null || !_tickedThisFrame.Add(owner))
		{
			return;
		}
		// Debug mode's heap sample: no worker job of any character runs
		// while this tick is read, and its own job is waited for at once.
		long alone = -1L;
		if (owner.HeapWindow && SbAllocProbe.SampleAlone())
		{
			for (int i = 0; i < SbChara.LiveCharas.Count; i++)
			{
				SbChara c = SbChara.LiveCharas[i];
				if (c != null)
				{
					c.JoinForSample();
				}
			}
			alone = GC.GetTotalMemory(forceFullCollection: false);
		}
		long alloc = SbAllocProbe.Begin();
		try
		{
			if (!owner.WritesSuspended)
			{
				foreach (SbBulk bulk in owner.Bulks)
				{
					if (bulk != null && bulk.Built && bulk.HandlersReady && !bulk.Suspended && !SbUI.IsGroupDisabled(bulk))
					{
						if (bulk.Source == null || !bulk.Source.isActiveAndEnabled)
						{
							SbAuthoredShape.GamePose(bulk);
						}
						else
						{
							SbAuthoredShape.Apply(bulk);
						}
						CaptureAnchorSnapshot(bulk);
					}
				}
			}
			SbSkin.TickOwner(owner);
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbSkin.TickOwner", e);
		}
		SbAllocProbe.EndSoft(alloc);
		if (alone >= 0)
		{
			long main = GC.GetTotalMemory(forceFullCollection: false);
			owner.JoinForSample();
			owner.AddHeapAlone(main - alone, GC.GetTotalMemory(forceFullCollection: false) - main);
		}
	}

	internal static void LateUpdateFallback()
	{
		if (!SbMain.GloballyEnabled)
		{
			return;
		}
		BeginFrameIfNeeded();
		for (int i = 0; i < SbChara.LiveCharas.Count; i++)
		{
			SbChara sbChara = SbChara.LiveCharas[i];
			if (sbChara != null && sbChara.HasExtraPhysics)
			{
				RunTickOwner(sbChara);
			}
		}
		if (_processedThisFrame.Count > 0)
		{
			_fallbackScratch.Clear();
			foreach (KeyValuePair<SbChara, int> item in _processedThisFrame)
			{
				if (!(item.Key == null) && item.Value > 0 && !_tickedThisFrame.Contains(item.Key))
				{
					_fallbackScratch.Add(item.Key);
				}
			}
			for (int j = 0; j < _fallbackScratch.Count; j++)
			{
				RunTickOwner(_fallbackScratch[j]);
			}
			_fallbackScratch.Clear();
		}
		for (int k = 0; k < SbChara.LiveCharas.Count; k++)
		{
			SbChara sbChara2 = SbChara.LiveCharas[k];
			if (!(sbChara2 == null) && sbChara2.Bulks.Count != 0 && !_tickedThisFrame.Contains(sbChara2))
			{
				ChaControl chaControl = sbChara2.ChaControl;
				if (!(chaControl == null) && chaControl.gameObject.activeInHierarchy)
				{
					RunTickOwner(sbChara2);
				}
			}
		}
	}

	/// <summary>The shortest time a teleport's speed is measured over: a
	/// frame at 60 fps (CaptureAnchorSnapshot).</summary>
	private const float TeleportMinDt = 1f / 60f;

	/// <summary>The longest stand-still that still counts as a pose waiting
	/// for its next update (a source of 10 poses a second and up); longer,
	/// the body has stopped (CaptureAnchorSnapshot).</summary>
	private const float TeleportHoldMax = 0.1f;

	/// <summary>The anchor's pose this frame against the last; a jump of
	/// more than 8 m/s or 900°/s asks for a shell reset (a pose load,
	/// Timeline's start, a scene change). The speed is the frame's step over
	/// at least TeleportMinDt: a teleport is a jump in one step, and above
	/// 60 fps one frame's small step - an animation's loop seam, a pose
	/// source updating less often than the screen - divided by the short
	/// frame would read as a jump and reset the butt to rest every loop
	/// while a Timeline plays (141 fps: an 8° seam reads as 1100°/s). A pose
	/// updated less often than the screen moves in steps with exact stand-
	/// stills between them: its step is taken over the time since the pose
	/// last moved (up to TeleportHoldMax), so a fast turn at 30 poses a
	/// second reads the same speed at 30, 60 and 144 fps and resets nothing
	/// at the higher rates.</summary>
	private static void CaptureAnchorSnapshot(SbBulk bulk)
	{
		if (bulk.Anchor == null)
		{
			return;
		}
		if (!_anchorSnapshots.TryGetValue(bulk.Anchor, out var value))
		{
			value = new SbAnchorSnapshot();
			_anchorSnapshots[bulk.Anchor] = value;
		}
		int frameCount = Time.frameCount;
		if (value.LastCaptureFrame == frameCount || Time.timeScale <= 0f)
		{
			return;
		}
		value.LastCaptureFrame = frameCount;
		if (!value.Init)
		{
			value.PrevPos = bulk.Anchor.position;
			value.PrevRot = bulk.Anchor.rotation;
			value.CurrPos = value.PrevPos;
			value.CurrRot = value.PrevRot;
			value.HeldSec = 0f;
			value.Init = true;
		}
		else
		{
			value.PrevPos = value.CurrPos;
			value.PrevRot = value.CurrRot;
			value.CurrPos = bulk.Anchor.position;
			value.CurrRot = bulk.Anchor.rotation;
			bool still = value.CurrPos.x == value.PrevPos.x && value.CurrPos.y == value.PrevPos.y && value.CurrPos.z == value.PrevPos.z && value.CurrRot.x == value.PrevRot.x && value.CurrRot.y == value.PrevRot.y && value.CurrRot.z == value.PrevRot.z && value.CurrRot.w == value.PrevRot.w;
			float held = ((value.HeldSec <= TeleportHoldMax) ? value.HeldSec : 0f);
			value.HeldSec = (still ? (value.HeldSec + Time.deltaTime) : 0f);
			if (!still && !SbUI.IsGroupDisabled(bulk))
			{
				float num = Mathf.Max(TeleportMinDt, Time.deltaTime + held);
				float num2 = SbUnits.LenToM((value.CurrPos - value.PrevPos).magnitude) / num;
				float num3 = Quaternion.Angle(value.PrevRot, value.CurrRot) / num;
				if (num2 > 8f || num3 > 900f)
				{
					value.TeleportPending = true;
					value.TeleportSpeedMps = num2;
					value.TeleportAngSpeedDps = num3;
				}
			}
		}
		value.StepsExpected = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(0.0001f, Time.deltaTime) / Mathf.Max(0.0001f, Time.fixedDeltaTime)));
	}

	internal static void NoteFrameEnd(float ms)
	{
		_frameEndMs += ms;
		_frameEndFrames++;
	}

	private static void LogLiveLines()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		int frameCount = Time.frameCount;
		float num = 0f;
		if (_liveLastRealtime >= 0f && realtimeSinceStartup > _liveLastRealtime)
		{
			num = (float)(frameCount - _liveLastFrame) / (realtimeSinceStartup - _liveLastRealtime);
		}
		_liveLastRealtime = realtimeSinceStartup;
		_liveLastFrame = frameCount;
		int owners = 0;
		for (int i = 0; i < _ownerScratch.Count; i++)
		{
			SbChara sbChara = _ownerScratch[i];
			if (!(sbChara == null))
			{
				owners++;
				int num2 = Mathf.Max(1, sbChara.LiveFrames);
				int num3 = Mathf.Max(1, sbChara.LiveFixedSteps);
				StringBuilder liveSb = _liveSb;
				liveSb.Length = 0;
				liveSb.Append("[SoftBody][Live] ").Append(sbChara.name).Append(" fps=")
					.Append(num.ToString("F0"))
					.Append(" rst=")
					.Append(sbChara.LiveResetCount)
					.Append(" ex=")
					.Append(sbChara.LiveExceptionCount)
					.Append(" LU=")
					.Append((sbChara.LiveTotalMs / (float)num2).ToString("F1"))
					.Append("(sk")
					.Append((sbChara.LiveSkinMs / (float)num2).ToString("F1"))
					.Append(" ch")
					.Append((sbChara.LiveChainMs / (float)num2).ToString("F1"))
					.Append(" mo")
					.Append((sbChara.LiveMorphMs / (float)num2).ToString("F1"))
					.Append(" sh")
					.Append((sbChara.LiveShellMs / (float)num2).ToString("F1"))
					.Append(" xf")
					.Append((sbChara.LiveXferMs / (float)num2).ToString("F1"))
					.Append(" nr")
					.Append((sbChara.LiveNrmMs / (float)num2).ToString("F1"))
					.Append(" jw")
					.Append((sbChara.LiveJoinMs / (float)num2).ToString("F1"))
					.Append(')')
					.Append(" FU=")
					.Append((sbChara.LiveFixedMs / (float)num3).ToString("F1"))
					.Append(' ')
					.Append(SbSkin.DescribeParallelLive());
				if (!sbChara.LiveVisible)
				{
					liveSb.Append(" vis=0");
				}
				AppendLiveUnit(liveSb, sbChara.MuneUnit, " M", full: true);
				AppendLiveUnit(liveSb, sbChara.SiriUnit, " S", full: false);
				int length = liveSb.Length;
				if (!_liveLengthVerified)
				{
					_liveLengthVerified = true;
					SbMain.Log.LogInfo("[SoftBody] Live line length self-check: " + length + " chars (limit 200: " + ((length <= 200) ? "OK" : "NG, truncating") + ")");
				}
				if (liveSb.Length > 200)
				{
					liveSb.Length = 200;
				}
				SbMain.Log.LogInfo(liveSb.ToString());
				// The butt's, thighs' and belly's Soft contact since the last
				// line: frames with it on, with the bodies' surfaces, touched;
				// the deepest skin, the largest bend and imprint.
				liveSb.Length = 0;
				for (int r = 0; r < sbChara.LowerRegions.Count; r++)
				{
					SbSkinRegion lowerRegion = sbChara.LowerRegions[r];
					SbLowerTissueVolume lowerVolume = ((lowerRegion != null && lowerRegion.Shell != null) ? (lowerRegion.Shell.Volume as SbLowerTissueVolume) : null);
					string contactLine = ((lowerVolume != null) ? lowerVolume.TakeContactDiag() : null);
					if (contactLine != null)
					{
						liveSb.Append((liveSb.Length == 0) ? ("[SoftBody][Contact] " + sbChara.name + " ") : " | ").Append(contactLine);
					}
				}
				if (liveSb.Length > 0)
				{
					SbMain.Log.LogInfo(liveSb.ToString());
				}
				if (sbChara.LiveJobs > 0 || sbChara.LiveLateFrames > 0)
				{
					int num4 = Mathf.Max(1, sbChara.LiveJobs);
					liveSb.Length = 0;
					liveSb.Append("[SoftBody][Job] ").Append(sbChara.name).Append(" n=")
						.Append(sbChara.LiveJobs)
						.Append(" late=")
						.Append(sbChara.LiveLateFrames)
						.Append(" q=")
						.Append((sbChara.LiveJobQueueMs / (float)num4).ToString("F2"))
						.Append(" sk=")
						.Append((sbChara.LiveJobSkinMs / (float)num4).ToString("F2"))
						.Append(" sv=")
						.Append((sbChara.LiveJobSolveMs / (float)num4).ToString("F2"))
						.Append(" mp=")
						.Append((sbChara.LiveJobMapMs / (float)num4).ToString("F2"))
						.Append(" tot=")
						.Append((sbChara.LiveJobMs / (float)num4).ToString("F2"))
						.Append(" max=")
						.Append(sbChara.LiveJobMaxMs.ToString("F1"))
						.Append(" wr=")
						.Append((sbChara.LiveApplyMs / (float)num4).ToString("F2"))
						.Append(" body=")
						.Append((sbChara.LiveApplyBodyMs / (float)num4).ToString("F2"))
						.Append(" cloth=")
						.Append((sbChara.LiveApplyClothMs / (float)num4).ToString("F2"))
						.Append(" still=")
						.Append(sbChara.LiveUploadSkipsWin)
						.Append(" fe=")
						.Append((_frameEndMs / (float)Mathf.Max(1, _frameEndFrames)).ToString("F2"))
						.Append(" lanes=")
						.Append(SbShellAsync.LaneCount);
					SbMain.Log.LogInfo(liveSb.ToString());
				}
				sbChara.ResetLiveWindow();
			}
		}
		// No character with the plugin on: nothing was measured, the
		// counters start again without a line of zeros.
		if (owners > 0)
		{
			LogCostLine(frameCount - _costLastFrame);
		}
		else
		{
			CostReset();
		}
		_costLastFrame = frameCount;
		_frameEndMs = 0f;
		_frameEndFrames = 0;
	}

	private static int _costLastFrame;

	/// <summary>The cost lines' counters start again, nothing logged.</summary>
	private static void CostReset()
	{
		SbAllocProbe.ResetParts();
		lock (SbVolume.SoftStatLock)
		{
			Array.Clear(SbVolume.SoftStageSum, 0, SbVolume.SoftStageSum.Length);
			SbVolume.SoftRunSolves = (SbVolume.SoftSleptSolves = 0);
			SbVolume.SoftRunMs = 0f;
		}
		SbAllocProbe.SoftKb = (SbAllocProbe.BonesKb = 0.0);
	}

	/// <summary>Debug: where the main thread's share goes, for all
	/// characters - what the plugin's own main-thread work allocated per
	/// frame, the breast refinement's cost per body write (moving averages),
	/// and the breasts' soft contact solves run and skipped asleep.</summary>
	private static void LogCostLine(int frames)
	{
		if (frames <= 0)
		{
			return;
		}
		int run;
		int slept;
		float runMs;
		lock (SbVolume.SoftStatLock)
		{
			run = SbVolume.SoftRunSolves;
			slept = SbVolume.SoftSleptSolves;
			runMs = SbVolume.SoftRunMs;
		}
		StringBuilder sb = _liveSb;
		sb.Length = 0;
		sb.Append("[SoftBody][Cost] main thread per frame: plugin allocated ")
			.Append(((SbAllocProbe.SoftKb + SbAllocProbe.BonesKb) / (double)frames).ToString("F1"))
			.Append(" KB (mesh ")
			.Append((SbAllocProbe.SoftKb / (double)frames).ToString("F1"))
			.Append(", bones ")
			.Append((SbAllocProbe.BonesKb / (double)frames).ToString("F1"))
			.Append(") | breast refinement per body write: base+fine ")
			.Append(SbContactRefineMesh.StatExtend.ToString("F2"))
			.Append(" ms (fine ")
			.Append(SbContactRefineMesh.StatApply.ToString("F2"))
			.Append(": ")
			.Append(SbContactRefineMesh.FinePartsText())
			.Append("), exact skin ")
			.Append(SbContactRefineMesh.StatSkin.ToString("F2"))
			.Append(" ms, Unity write ")
			.Append(SbSoft.CostWriteMs.ToString("F2"))
			.Append(" ms, followers ")
			.Append(SbSoft.CostFollowMs.ToString("F2"))
			.Append(" ms, scene objects listed again every ")
			.Append(SbObjectScene.RescanSec.ToString("0"))
			.Append(" s: last ")
			.Append(SbObjectScene.ScanMs.ToString("F1"))
			.Append(" ms | breast soft contact: ")
			.Append(run)
			.Append(" solves run (")
			.Append((runMs / (float)Mathf.Max(1, run)).ToString("F2"))
			.Append(" ms each), ")
			.Append(slept)
			.Append(" asleep");
		SbMain.Log.LogInfo(sb.ToString());
		sb.Length = 0;
		sb.Append("[SoftBody][CostParts] per frame, heap growth / time / calls: ");
		SbAllocProbe.AppendParts(sb, frames);
		sb.Append(" || breast soft contact per solve, ms: prep ");
		lock (SbVolume.SoftStatLock)
		{
			double[] st = SbVolume.SoftStageSum;
			double n = Math.Max(1, run);
			sb.Append((st[4] / n).ToString("F2")).Append(" (grid ").Append((st[7] / n).ToString("F2")).Append(", hits ").Append((st[8] / n).ToString("F2"))
				.Append("), frames ").Append((st[6] / n).ToString("F2"))
				.Append(", line needs ").Append((st[0] / n).ToString("F2"))
				.Append(", depth needs ").Append((st[1] / n).ToString("F2"))
				.Append(", stage 2 ").Append((st[2] / n).ToString("F2"))
				.Append(", stage 3 ").Append((st[3] / n).ToString("F2"))
				.Append(", coarse (sum of the above) ").Append((st[9] / n).ToString("F2"))
				.Append(", fine ").Append((st[10] / n).ToString("F2"))
				.Append(" (slide ").Append((st[11] / n).ToString("F2"))
				.Append("), after ").Append((st[5] / n).ToString("F2"))
				.Append(" | line needs: refine ").Append((st[12] / n).ToString("F2"))
				.Append(", surface ").Append((st[13] / n).ToString("F2"))
				.Append(", objects ").Append((st[14] / n).ToString("F2"))
				.Append(", smoothing ").Append((st[15] / n).ToString("F2"))
				.Append(", merge ").Append((st[16] / n).ToString("F2"))
				.Append(" | after: couple ").Append((st[17] / n).ToString("F2"))
				.Append(", rebound ").Append((st[18] / n).ToString("F2"))
				.Append(", rise ").Append((st[19] / n).ToString("F2"))
				.Append(", object hold ").Append((st[20] / n).ToString("F2"))
				.Append(" | fine: refine ").Append((st[28] / n).ToString("F2"))
				.Append(", setup ").Append((st[21] / n).ToString("F2"))
				.Append(", rows ").Append((st[22] / n).ToString("F2"))
				.Append(", gaps ").Append((st[23] / n).ToString("F2"))
				.Append(", prepare ").Append((st[29] / n).ToString("F2"))
				.Append(", iterate ").Append((st[24] / n).ToString("F2"))
				.Append(" (").Append((st[26] / n).ToString("F1")).Append(" sweeps, ")
				.Append((st[27] / n).ToString("F0")).Append(" active), publish ").Append((st[25] / n).ToString("F2"));
			Array.Clear(st, 0, st.Length);
			SbVolume.SoftRunSolves = (SbVolume.SoftSleptSolves = 0);
			SbVolume.SoftRunMs = 0f;
		}
		SbMain.Log.LogInfo(sb.ToString());
		SbAllocProbe.SoftKb = (SbAllocProbe.BonesKb = 0.0);
	}

	private static void AppendLiveUnit(StringBuilder sb, SbRegionUnit unit, string label, bool full)
	{
		if (unit == null || !unit.Ready)
		{
			return;
		}
		SbBulk left = unit.Left;
		if (left == null || !left.Built)
		{
			return;
		}
		sb.Append(label);
		SbShell sbShell = ((left.SoftMesh != null) ? left.SoftMesh.Shell : null);
		if (sbShell != null)
		{
			sb.Append(" dev=").Append(sbShell.MaxDevMm.ToString("F1"));
			if (full)
			{
				sb.Append(" ct=").Append(sbShell.ContactCountLast);
			}
		}
	}

	internal static void FixedTick()
	{
		if (!SbMain.GloballyEnabled)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		DetectAndHandleTeleports();
		_ownerScratch.Clear();
		foreach (SbBulk value in _bulkValues)
		{
			if (!(value.Owner == null) && !value.Owner.WritesSuspended && !_ownerScratch.Contains(value.Owner))
			{
				_ownerScratch.Add(value.Owner);
			}
		}
		float num = (Time.realtimeSinceStartup - realtimeSinceStartup) * 1000f;
		for (int i = 0; i < _ownerScratch.Count; i++)
		{
			if (num > _ownerScratch[i].PeakFixedUpdateMs)
			{
				_ownerScratch[i].PeakFixedUpdateMs = num;
			}
			_ownerScratch[i].LiveFixedMs += num;
			_ownerScratch[i].LiveFixedSteps++;
		}
		_diagTimerLive += Time.fixedDeltaTime;
		if (_diagTimerLive >= 30f)
		{
			_diagTimerLive = 0f;
			if (SbMain.DiagnosticLogEnabled)
			{
				LogLiveLines();
			}
			else
			{
				CostReset();
				_costLastFrame = Time.frameCount;
				foreach (SbChara item in _ownerScratch)
				{
					item.ResetLiveWindow();
				}
				_liveLastRealtime = -1f;
				_liveLastFrame = -1;
			}
		}
		_diagTimer10 += Time.fixedDeltaTime;
		if (_diagTimer10 >= 60f)
		{
			_diagTimer10 = 0f;
			FinishDiagnosticWindow();
		}
	}

	internal static void RequestRebuildAllCharacters(string reason)
	{
		List<SbChara> list = new List<SbChara>();
		foreach (SbBulk value in _bulkValues)
		{
			if (value.Owner != null && !list.Contains(value.Owner))
			{
				list.Add(value.Owner);
			}
		}
		for (int i = 0; i < list.Count; i++)
		{
			try
			{
				list[i].RequestRebuild(reason);
			}
			catch (Exception e)
			{
				SbMain.LogThrottledException("RequestRebuildAllCharacters", e);
			}
		}
		if (list.Count > 0)
		{
			SbMain.Log.LogInfo("[SoftBody] " + reason + " ⇒ " + list.Count + " character(s) asked to rebuild");
		}
	}

	private static void DetectAndHandleTeleports()
	{
		_teleportOwners.Clear();
		_teleportSnapshots.Clear();
		foreach (SbBulk value2 in _bulkValues)
		{
			if (value2.Built && !value2.Suspended && !(value2.Owner == null) && !value2.Owner.WritesSuspended && !(value2.Anchor == null) && !SbUI.IsGroupDisabled(value2) && _anchorSnapshots.TryGetValue(value2.Anchor, out var value) && value != null && value.Init && value.TeleportPending)
			{
				if (!_teleportOwners.Contains(value2.Owner))
				{
					_teleportOwners.Add(value2.Owner);
				}
				if (!_teleportSnapshots.Contains(value))
				{
					_teleportSnapshots.Add(value);
				}
				if (Time.fixedTime - value2.LastTeleportLogTime > 1f)
				{
					value2.LastTeleportLogTime = Time.fixedTime;
					SbMain.LogDetail("[SoftBody] teleport detected (speed computed in LateUpdate/sticky): " + value2.Owner.name + " " + value2.GroupKey + " speed=" + value.TeleportSpeedMps.ToString("F2") + "m/s (threshold=" + 8f + ") angular speed=" + value.TeleportAngSpeedDps.ToString("F1") + "°/s (threshold=" + 900f + ") => requesting shell reset x=T,v=0");
				}
			}
		}
		for (int i = 0; i < _teleportSnapshots.Count; i++)
		{
			_teleportSnapshots[i].TeleportPending = false;
		}
		_teleportSnapshots.Clear();
		if (_teleportOwners.Count == 0)
		{
			return;
		}
		foreach (SbBulk value3 in _bulkValues)
		{
			if (!(value3.Owner == null) && _teleportOwners.Contains(value3.Owner) && value3.Built && !value3.Suspended)
			{
				TeleportBulkToRest(value3);
			}
		}
		_teleportOwners.Clear();
	}

	private static void TeleportBulkToRest(SbBulk bulk)
	{
		if (bulk.Anchor != null && _anchorSnapshots.TryGetValue(bulk.Anchor, out var value) && value != null)
		{
			value.Init = false;
		}
		if (bulk.SoftMesh != null)
		{
			bulk.SoftMesh.PendingReset = bulk.SoftMesh.Active;
			if (bulk.SoftMesh.Shell != null)
			{
				bulk.SoftMesh.Shell.NeedsReset = true;
			}
		}
		if (bulk.Owner != null)
		{
			bulk.Owner.LiveResetCount++;
		}
	}

	private static void FinishDiagnosticWindow()
	{
		try
		{
			ReportWorkerLoopErrors();
			if (SbMain.DiagnosticLogEnabled)
			{
				LogPeriodicDiagnostics();
			}
			else
			{
				_gcLastBytes = -1L;
			}
		}
		finally
		{
			foreach (SbChara item in _ownerScratch)
			{
				item.ResetDiagnosticPeaks();
				SbSkin.ResetDiagnosticWindow(item);
			}
			SbWorkers.ResetLongWaitCount();
		}
	}

	private static void ReportWorkerLoopErrors()
	{
		Exception ex = SbWorkers.TakeLoopException(out var count);
		if (count > 0 || ex != null)
		{
			SbMain.Log.LogError("[SoftBody] Worker loop failed (" + count + "): " + ex);
		}
		ex = SbShellAsync.TakeLoopException(out count);
		if (count > 0 || ex != null)
		{
			SbMain.Log.LogError("[SoftBody] Async shell loop failed (" + count + "): " + ex);
		}
	}

	private static void LogPeriodicDiagnostics()
	{
		List<SbChara> list = new List<SbChara>();
		foreach (SbBulk value in _bulkValues)
		{
			if (value.Owner != null && !list.Contains(value.Owner))
			{
				list.Add(value.Owner);
			}
		}
		for (int i = 0; i < list.Count; i++)
		{
			SbChara sbChara = list[i];
			int num = Mathf.Max(1, sbChara.StageFrameCount);
			SbMain.Log.LogInfo("[SoftBody][Diag] " + sbChara.name + " shell displacement peak=" + sbChara.PeakSoftDispMm.ToString("F2") + "mm LateUpdate cost=" + sbChara.PeakLateUpdateMs.ToString("F2") + "ms FixedUpdate cost=" + sbChara.PeakFixedUpdateMs.ToString("F2") + "ms");
			SbMain.Log.LogInfo("[SoftBody][Perf] " + sbChara.name + " LateUpdate per-stage average (frames=" + num + "): pure skin=" + (sbChara.StagePureSkinMs / (float)num).ToString("F2") + "ms shell (target+solve)=" + (sbChara.StageShellSolveMs / (float)num).ToString("F2") + "ms transfer=" + (sbChara.StageTransferMs / (float)num).ToString("F2") + "ms normals+tangents=" + (sbChara.StageNormalTangentMs / (float)num).ToString("F2") + "ms mesh write=" + (sbChara.StageMeshWriteMs / (float)num).ToString("F2") + "ms clothes=" + (sbChara.StageClothMs / (float)num).ToString("F2") + "ms | LateUpdate avg=" + (sbChara.StageLateUpdateTotalMs / (float)num).ToString("F2") + "ms | LateUpdate peak=" + sbChara.PeakLateUpdateMs.ToString("F2") + "ms FixedUpdate peak=" + sbChara.PeakFixedUpdateMs.ToString("F2") + "ms" + SbSkin.DescribeAffectedCounts(sbChara) + SbWorkers.TakeDiag(num));
			string text = SbSkin.DescribeClothPerf(sbChara, resetAccum: true);
			if (!string.IsNullOrEmpty(text))
			{
				SbMain.Log.LogInfo(text);
			}
			string text2 = SbSkin.DescribeShell(sbChara);
			if (!string.IsNullOrEmpty(text2))
			{
				SbMain.Log.LogInfo(text2);
			}
		}
		try
		{
			long totalMemory = GC.GetTotalMemory(forceFullCollection: false);
			long num2 = ((_gcLastBytes >= 0) ? (totalMemory - _gcLastBytes) : 0);
			_gcLastBytes = totalMemory;
			SbMain.Log.LogInfo("[SoftBody][Diag] GC: managed=" + ((double)totalMemory / 1048576.0).ToString("F1") + "MB delta (60 s)=" + ((double)num2 / 1024.0).ToString("F0") + "KB | async shell: hang=" + SbShellAsync.HangDetected);
		}
		catch
		{
		}
	}

}
