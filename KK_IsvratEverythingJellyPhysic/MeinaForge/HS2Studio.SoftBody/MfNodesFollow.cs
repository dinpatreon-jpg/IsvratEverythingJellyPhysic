using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class MfNodesFollow
{
	private sealed class Body
	{
		internal SbChara Owner;

		internal SkinnedMeshRenderer Smr;

		internal SbOriginalMeshData Orig;

		internal int Generation;

		internal Matrix4x4[] Skin;

		internal int[] SkinEpoch;

		internal Vector3[] Rest;

		internal float[] Area;

		internal int RestFrame = -1;

		internal int[] AdjStart;

		internal int[] Adj;

		internal int[] Twin;

		internal bool[] Seen;

		internal int[] Watch = new int[0];

		internal int[] WatchAt;

		internal Vector3[] D = new Vector3[0];

		internal bool HasD;

		internal Vector3[] DV = new Vector3[0];

		internal bool HasC;

		internal bool WatchDirty;
	}

	private sealed class Follower
	{
		internal object Key;

		internal Transform Bone;

		internal Transform Driven;

		internal Body Body;

		internal Vector3 Offset;

		internal bool AtBone;

		internal bool Grab;

		internal int NodeAt = -1;

		internal int[] V;

		internal float[] K;

		internal int[] Bones;

		internal bool Surface;

		internal int T0 = -1;

		internal int T1;

		internal int T2;

		internal float B0;

		internal float B1;

		internal float B2;

		internal Transform Anchor;

		internal Transform[] Chain;

		internal Transform Carrier;

		internal Transform[] Copies;

		internal Transform Proxy;

		internal Quaternion LiveR = Quaternion.identity;

		internal Vector3 LiveT;

		internal bool Live;

		internal bool Skipped;

		internal Quaternion BaseR = Quaternion.identity;

		internal Vector3 BaseT;

		internal bool BaseOk;

		internal Quaternion CorR = Quaternion.identity;

		internal Vector3 CorT;

		internal bool CorOk;

		internal int SeenFrame = -1;
	}

	internal sealed class Capture
	{
		internal object C;

		internal Transform Bone;

		internal Transform Proxy;
	}

    private static int _state;

	private static FieldInfo _fConstraints;

	private static FieldInfo _fDisplayed;

	private static FieldInfo _fSelected;

	private static FieldInfo _fPreCull;

	private static FieldInfo _fParent;

	private static FieldInfo _fChild;

	private static FieldInfo _fEnabled;

	private static FieldInfo _fPosition;

	private static FieldInfo _fRotation;

	private static FieldInfo _fScale;

	private static FieldInfo _fFixDb;

	private static FieldInfo _fOffset;

	private static FieldInfo _fOrigPos;

	private static FieldInfo _fOrigRot;

	private static FieldInfo _fOrigScale;

	private static MethodInfo _mUpdatePosition;

	private static MethodInfo _mUpdateRotation;

	private static MethodInfo _mUpdateScale;

	private static readonly Dictionary<object, Follower> _followers = new Dictionary<object, Follower>();

	private static readonly Dictionary<Transform, int> _notFollowed = new Dictionary<Transform, int>();

	private static readonly Dictionary<SkinnedMeshRenderer, Body> _bodies = new Dictionary<SkinnedMeshRenderer, Body>();

	private static readonly Dictionary<Transform, bool> _charCache = new Dictionary<Transform, bool>();

	private static readonly Dictionary<Transform, bool> _underCache = new Dictionary<Transform, bool>();

	private static int _charFrame = -1;

	private static int _underFrame = -1;

	private static int _underTrueFrame = -1;

	private static readonly List<Follower> _scratch = new List<Follower>();

	private static readonly List<int> _touched = new List<int>();

	private static readonly HashSet<object> _defer = new HashSet<object>();

	private static readonly List<object> _deferOrder = new List<object>();

	private static readonly HashSet<object> _grab = new HashSet<object>();

	private static IList _deferList;

	private static int _deferFrame = -1;

	private static bool _late;

	private static bool _replaying;

	private static int _epoch;

	private static Transform _root;

	private static Vector3[] _shownScratch = new Vector3[0];

	private static readonly double[] _h = new double[9];

	private static readonly double[] _px = new double[384];

	private static readonly double[] _py = new double[384];

	private static readonly double[] _pz = new double[384];

	private static readonly double[] _ux = new double[384];

	private static readonly double[] _uy = new double[384];

	private static readonly double[] _uz = new double[384];

	private static readonly double[] _w = new double[384];

	private static Transform[] _aP = new Transform[0];

	private static Transform[] _aX = new Transform[0];

	private static bool[] _aAll = new bool[0];

	private static bool[] _aOn = new bool[0];

	private static bool[] _aChar = new bool[0];

	private static bool[] _aIn = new bool[0];

	private static bool[] _aFeed = new bool[0];

	private static readonly Dictionary<Transform, int> _childAt = new Dictionary<Transform, int>();

	private static int[] _aNext = new int[0];

	private static readonly List<int> _work = new List<int>();

	private static readonly HashSet<Transform> _moved = new HashSet<Transform>();

	private static readonly List<int> _deferAt = new List<int>();

	private static IList _list;

	private static IList _gatherList;

	private static int _pass;

	private static int _policyPass = -1;

	private static int _gatherPass = -1;

	private static int _gatherCount;

	internal static void BodyWritten(SkinnedMeshRenderer smr, SbOriginalMeshData orig, Vector3[] pre, Vector3[] shown)
	{
		if (_bodies.Count == 0 || smr == null || orig == null)
		{
			return;
		}
		try
		{
			if (!_bodies.TryGetValue(smr, out var value) || value.Orig != orig || value.Generation != orig.Generation)
			{
				return;
			}
			Vector3[] baseVertices = orig.BaseVertices;
			if (shown != null && baseVertices != null && shown.Length >= baseVertices.Length)
			{
				if (value.WatchDirty)
				{
					Rewatch(value, pre, shown);
				}
				else
				{
					Copy(value, pre, shown, write: true);
				}
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("MfNodesFollow.BodyWritten", e);
		}
	}

	internal static void Released(SkinnedMeshRenderer smr)
	{
		try
		{
			if (smr == null || !_bodies.TryGetValue(smr, out var value))
			{
				return;
			}
			Array.Clear(value.D, 0, value.D.Length);
			Array.Clear(value.DV, 0, value.DV.Length);
			value.HasD = !value.WatchDirty;
			foreach (Follower value2 in _followers.Values)
			{
				if (value2.Body == value)
				{
					value2.Live = false;
					value2.BaseOk = false;
					value2.CorOk = true;
					value2.CorR = Quaternion.identity;
					value2.CorT = Vector3.zero;
				}
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("MfNodesFollow.Released", e);
		}
	}

	internal static void MeshSwapped(SkinnedMeshRenderer smr)
	{
		if (smr != null && _bodies.TryGetValue(smr, out var value))
		{
			value.WatchDirty = true;
		}
	}

	internal static void FrameEnd()
	{
		try
		{
			if (_state == 0)
			{
				TryInit();
			}
			if (_state != 1)
			{
				return;
			}
			int frameCount = Time.frameCount;
			_epoch++;
			if (_followers.Count > 0)
			{
				_scratch.Clear();
				foreach (Follower value in _followers.Values)
				{
					if (value.SeenFrame >= frameCount - 1)
					{
						_scratch.Add(value);
					}
				}
				for (int i = 0; i < _scratch.Count; i++)
				{
					Follower follower = _scratch[i];
					if (!Valid(follower) || follower.NodeAt >= 0 != (NodeOf(follower.Bone) != null))
					{
						Drop(follower);
						continue;
					}
					Fit(follower);
					if (follower.Grab)
					{
						Pass(follower);
					}
				}
				_scratch.Clear();
			}
			Replay(frameCount);
			if (frameCount % 60 == 0)
			{
				Prune(frameCount);
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("MfNodesFollow.FrameEnd", e);
		}
	}

	private static void TryInit()
	{
		_state = -1;
		// Release 1.0: no AppDomain scan - the plugin is found by its GUID in
		// the BepInEx chainloader (already loaded; nothing is loaded here).
		Type type = null;
		try
		{
			if (BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue("com.joan6694.illusionplugins.nodesconstraints", out var info) && info != null && info.Instance != null)
			{
				type = info.Instance.GetType();
				if (type.FullName != "NodesConstraints.NodesConstraints")
				{
					type = type.Assembly.GetType("NodesConstraints.NodesConstraints", throwOnError: false);
				}
			}
		}
		catch
		{
			type = null;
		}
		if (type == null)
		{
			SbMain.LogDetail("[SoftBody] NodesConstraints not installed: no breast follow for it");
			return;
		}
		string text = "?";
		try
		{
			FieldInfo field = type.GetField("Version", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				text = (field.GetValue(null) as string) ?? "?";
			}
		}
		catch
		{
		}
		Type nestedType = type.GetNestedType("Constraint", BindingFlags.Public | BindingFlags.NonPublic);
		_fConstraints = type.GetField("_constraints", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		_fDisplayed = type.GetField("_displayedConstraint", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		_fPreCull = type.GetField("_onPreCullAction", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		_fSelected = type.GetField("_selectedConstraint", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		MethodInfo method = type.GetMethod("Update", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		MethodInfo method2 = type.GetMethod("ApplyConstraints", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		MethodInfo method3 = type.GetMethod("ApplyNodesConstraints", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		MethodInfo methodInfo = null;
		MethodInfo methodInfo2 = null;
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo3 in methods)
		{
			if (methodInfo3.Name == "AddConstraint" && methodInfo3.ReturnType == nestedType && (methodInfo == null || methodInfo3.GetParameters().Length > methodInfo.GetParameters().Length))
			{
				methodInfo = methodInfo3;
			}
		}
		if (nestedType != null)
		{
			_fParent = nestedType.GetField("parentTransform", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fChild = nestedType.GetField("childTransform", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fEnabled = nestedType.GetField("enabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fPosition = nestedType.GetField("position", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fRotation = nestedType.GetField("rotation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fScale = nestedType.GetField("scale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fFixDb = nestedType.GetField("fixDynamicBone", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fOffset = nestedType.GetField("positionOffset", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fOrigPos = nestedType.GetField("originalParentPosition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fOrigRot = nestedType.GetField("originalParentRotation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_fOrigScale = nestedType.GetField("originalParentScale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			_mUpdatePosition = nestedType.GetMethod("UpdatePosition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			_mUpdateRotation = nestedType.GetMethod("UpdateRotation", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			_mUpdateScale = nestedType.GetMethod("UpdateScale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			methodInfo2 = nestedType.GetMethod("SmoothDisconnectUpdate", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		}
		List<string> list = new List<string>();
		if (nestedType == null)
		{
			list.Add("Constraint");
		}
		if (_fConstraints == null)
		{
			list.Add("_constraints");
		}
		if (_fParent == null || _fParent.FieldType != typeof(Transform))
		{
			list.Add("parentTransform");
		}
		if (_fChild == null || _fChild.FieldType != typeof(Transform))
		{
			list.Add("childTransform");
		}
		if (_fEnabled == null || _fPosition == null || _fRotation == null || _fScale == null)
		{
			list.Add("enabled/position/rotation/scale");
		}
		if (_fOffset == null || _fOffset.FieldType != typeof(Vector3))
		{
			list.Add("positionOffset");
		}
		if (_mUpdatePosition == null || _mUpdateRotation == null || _mUpdateScale == null)
		{
			list.Add("UpdatePosition/Rotation/Scale");
		}
		if (method2 == null)
		{
			list.Add("ApplyConstraints");
		}
		if (list.Count > 0)
		{
			SbMain.Log.LogInfo("[SoftBody] NodesConstraints " + text + ": not as expected (" + string.Join(", ", list.ToArray()) + "), constraints to the breast follow the bones");
			return;
		}
		Harmony harmony = new Harmony("isvratjelly.nodesconstraintsfollow");
		try
		{
			Func<string, HarmonyMethod> func = (string name) => new HarmonyMethod(typeof(MfNodesFollow).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic));
			methods = new MethodInfo[4] { _mUpdatePosition, _mUpdateRotation, _mUpdateScale, methodInfo2 };
			foreach (MethodInfo methodInfo4 in methods)
			{
				if (methodInfo4 != null)
				{
					harmony.Patch(methodInfo4, func("PoseBegin"), null, null, func("PoseEnd"), null);
				}
			}
			harmony.Patch(method2, func("LateBegin"), null, null, func("LateEnd"), null);
			if (method3 != null)
			{
				harmony.Patch(method3, func("EarlyBegin"));
			}
			if (method != null && _fDisplayed != null && _fPreCull != null)
			{
				harmony.Patch(method, func("CaptureBegin"), null, null, func("CaptureEnd"), null);
			}
			if (methodInfo != null && _fOrigPos != null && _fOrigRot != null && _fOrigScale != null)
			{
				harmony.Patch(methodInfo, null, func("Added"));
			}
		}
		catch (Exception ex)
		{
			try
			{
				harmony.UnpatchSelf();
			}
			catch
			{
			}
			SbMain.Log.LogInfo("[SoftBody] NodesConstraints " + text + ": patching failed, constraints to the breast follow the bones: " + ex.Message);
			return;
		}
		_state = 1;
		SbMain.Log.LogInfo("[SoftBody] NodesConstraints " + text + ": constraints to a breast bone follow the breast SoftBody shows");
	}

	private static bool PoseBegin(object __instance, ref Transform ___parentTransform, out Transform __state)
	{
		__state = null;
		try
		{
			if (_late && !_replaying && _defer.Contains(__instance))
			{
				return false;
			}
			Transform transform = ___parentTransform;
			if (transform == null || _state != 1 || !UnderBreast(transform))
			{
				return true;
			}
			Transform transform2 = ShownFor(__instance, transform, capture: false);
			if (transform2 == null)
			{
				return true;
			}
			__state = transform;
			___parentTransform = transform2;
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("MfNodesFollow.PoseBegin", e);
		}
		return true;
	}

	private static Exception PoseEnd(Exception __exception, ref Transform ___parentTransform, Transform __state)
	{
		if ((object)__state != null && IsProxy(___parentTransform))
		{
			___parentTransform = __state;
		}
		return __exception;
	}

	private static void EarlyBegin(object __instance)
	{
		try
		{
			if (_state == 1)
			{
				if (_fConstraints.GetValue(__instance) is IList list)
				{
					_list = list;
				}
				_pass++;
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("MfNodesFollow.EarlyBegin", e);
		}
	}

	private static void LateBegin(object __instance, out bool __state)
	{
		__state = _late;
		_late = true;
		try
		{
			int frameCount = Time.frameCount;
			if (_deferOrder.Count > 0 && _deferFrame != frameCount)
			{
				Replay(frameCount);
			}
			_defer.Clear();
			_deferOrder.Clear();
			_deferAt.Clear();
			IList list = (_deferList = _fConstraints.GetValue(__instance) as IList);
			_deferFrame = frameCount;
			if (list != null)
			{
				_list = list;
			}
			_pass++;
			if (list != null && AnyBreastParent(list))
			{
				Gather(list);
				_gatherPass = _pass;
				_gatherList = list;
				_gatherCount = list.Count;
				Analyse(list);
			}
		}
		catch (Exception e)
		{
			_defer.Clear();
			_deferOrder.Clear();
			_deferAt.Clear();
			SbMain.LogThrottledException("MfNodesFollow.LateBegin", e);
		}
	}

	private static Exception LateEnd(Exception __exception, bool __state)
	{
		_late = __state;
		return __exception;
	}

	private static void CaptureBegin(object __instance, out Capture __state)
	{
		__state = null;
		try
		{
			if (_state != 1 || _fPreCull.GetValue(__instance) == null)
			{
				return;
			}
			if (_fConstraints.GetValue(__instance) is IList list)
			{
				_list = list;
			}
			object value = _fDisplayed.GetValue(__instance);
			Transform transform = ((value != null) ? (_fParent.GetValue(value) as Transform) : null);
			if (transform == null || !UnderBreast(transform))
			{
				return;
			}
			object obj = ((_fSelected != null) ? _fSelected.GetValue(__instance) : null);
			if (obj != null && (_fParent.GetValue(obj) != (object)transform || _fChild.GetValue(obj) != _fChild.GetValue(value)))
			{
				obj = null;
			}
			Transform transform2 = null;
			if (obj != null)
			{
				Transform transform3 = _fChild.GetValue(obj) as Transform;
				if (transform3 != null && (MovesCharacter(transform3) || IsGrab(obj)))
				{
					Follower follower = For(obj, transform, transform3, capture: false, grab: true, Time.frameCount);
					if (follower != null)
					{
						follower.SeenFrame = Time.frameCount;
						transform2 = (follower.CorOk ? PoseProxy(follower, follower.CorR, follower.CorT) : null);
						if (transform2 == null)
						{
							return;
						}
					}
				}
			}
			if (transform2 == null)
			{
				transform2 = ShownFor(value, transform, capture: true);
			}
			if (!(transform2 == null))
			{
				__state = new Capture
				{
					C = value,
					Bone = transform,
					Proxy = transform2
				};
				_fParent.SetValue(value, transform2);
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("MfNodesFollow.CaptureBegin", e);
		}
	}

	private static Exception CaptureEnd(Exception __exception, Capture __state)
	{
		try
		{
			if (__state != null && _fParent.GetValue(__state.C) == (object)__state.Proxy)
			{
				_fParent.SetValue(__state.C, __state.Bone);
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("MfNodesFollow.CaptureEnd", e);
		}
		return __exception;
	}

	private static void Added(object __instance, object __result)
	{
		try
		{
			if (__result != null && _state == 1)
			{
				IList list = ((__instance != null) ? (_fConstraints.GetValue(__instance) as IList) : null);
				if (list != null)
				{
					_list = list;
				}
				Transform transform = _fParent.GetValue(__result) as Transform;
				Transform transform2 = ((transform != null && UnderBreast(transform)) ? ShownFor(__result, transform, capture: false) : null);
				if (!(transform2 == null))
				{
					_fOrigPos.SetValue(__result, transform2.position);
					_fOrigRot.SetValue(__result, transform2.rotation);
					_fOrigScale.SetValue(__result, transform2.lossyScale);
				}
			}
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("MfNodesFollow.Added", e);
		}
	}

	private static Transform ShownFor(object c, Transform parent, bool capture)
	{
		Transform transform = _fChild.GetValue(c) as Transform;
		bool flag = transform != null && (MovesCharacter(transform) || IsGrab(c));
		int frameCount = Time.frameCount;
		Follower follower = For(c, parent, transform, capture, flag, frameCount);
		if (follower == null)
		{
			return null;
		}
		follower.SeenFrame = frameCount;
		if (flag)
		{
			if (!follower.CorOk)
			{
				return null;
			}
			return PoseProxy(follower, follower.CorR, follower.CorT);
		}
		if (!follower.Live)
		{
			return null;
		}
		return PoseProxy(follower, follower.LiveR, follower.LiveT);
	}

	private static void Replay(int frame)
	{
		if (_deferOrder.Count == 0)
		{
			return;
		}
		bool replaying = _replaying;
		_replaying = true;
		try
		{
			for (int i = 0; i < _deferOrder.Count; i++)
			{
				object obj = _deferOrder[i];
				try
				{
					if (_deferList == null)
					{
						goto IL_0080;
					}
					int num = ((i < _deferAt.Count) ? _deferAt[i] : (-1));
					if ((num >= 0 && num < _deferList.Count && _deferList[num] == obj) || _deferList.Contains(obj))
					{
						goto IL_0080;
					}
					goto end_IL_002c;
					IL_0080:
					if ((bool)_fEnabled.GetValue(obj) && (_fFixDb == null || !(bool)_fFixDb.GetValue(obj)) && !(_fParent.GetValue(obj) as Transform == null) && !(_fChild.GetValue(obj) as Transform == null))
					{
						if ((bool)_fPosition.GetValue(obj))
						{
							_mUpdatePosition.Invoke(obj, null);
						}
						if ((bool)_fRotation.GetValue(obj))
						{
							_mUpdateRotation.Invoke(obj, null);
						}
						if ((bool)_fScale.GetValue(obj))
						{
							_mUpdateScale.Invoke(obj, null);
						}
					}
					end_IL_002c:;
				}
				catch (Exception ex)
				{
					SbMain.LogThrottledException("MfNodesFollow.Replay", (ex is TargetInvocationException && ex.InnerException != null) ? ex.InnerException : ex);
				}
			}
		}
		finally
		{
			_replaying = replaying;
			_defer.Clear();
			_deferOrder.Clear();
			_deferAt.Clear();
		}
	}

	private static bool IsGrab(object c)
	{
		if (_policyPass != _pass)
		{
			_policyPass = _pass;
			IList list = _list;
			if (list != null)
			{
				Policy(list);
			}
			else
			{
				_grab.Clear();
			}
		}
		return _grab.Contains(c);
	}

	private static void Policy(IList list)
	{
		int count = list.Count;
		_grab.Clear();
		if (_gatherPass != _pass || _gatherList != list || _gatherCount != count)
		{
			Gather(list);
			_gatherPass = _pass;
			_gatherList = list;
			_gatherCount = count;
		}
		for (int i = 0; i < count; i++)
		{
			_aFeed[i] = _aAll[i] && _aChar[i];
		}
		if (_aNext.Length < count)
		{
			_aNext = new int[count];
		}
		_childAt.Clear();
		for (int j = 0; j < count; j++)
		{
			if (!_aFeed[j] && _aAll[j])
			{
				_aNext[j] = (_childAt.TryGetValue(_aX[j], out var value) ? value : (-1));
				_childAt[_aX[j]] = j;
			}
		}
		_work.Clear();
		for (int k = 0; k < count; k++)
		{
			if (_aFeed[k])
			{
				_work.Add(k);
			}
		}
		while (_work.Count > 0 && _childAt.Count > 0)
		{
			int num = _work[_work.Count - 1];
			_work.RemoveAt(_work.Count - 1);
			Transform transform = _aP[num];
			while ((object)transform != null)
			{
				if (_childAt.TryGetValue(transform, out var value2))
				{
					_childAt.Remove(transform);
					while (value2 >= 0)
					{
						if (!_aFeed[value2])
						{
							_aFeed[value2] = true;
							_work.Add(value2);
						}
						value2 = _aNext[value2];
					}
				}
				transform = transform.parent;
			}
		}
		_childAt.Clear();
		_work.Clear();
		for (int l = 0; l < count; l++)
		{
			if (_aFeed[l])
			{
				_grab.Add(list[l]);
			}
		}
	}

	private static bool AnyBreastParent(IList list)
	{
		if (_underTrueFrame != Time.frameCount && !AnyBreast())
		{
			return false;
		}
		int i = 0;
		for (int count = list.Count; i < count; i++)
		{
			object obj = list[i];
			Transform transform = ((obj != null) ? (_fParent.GetValue(obj) as Transform) : null);
			if (transform != null && UnderBreast(transform))
			{
				return true;
			}
		}
		return false;
	}

	private static bool AnyBreast()
	{
		List<SbChara> liveCharas = SbChara.LiveCharas;
		for (int i = 0; i < liveCharas.Count; i++)
		{
			SbChara sbChara = liveCharas[i];
			if (sbChara == null || sbChara.BodySmr == null)
			{
				continue;
			}
			for (int j = 0; j < sbChara.Bulks.Count; j++)
			{
				SbBulk sbBulk = sbChara.Bulks[j];
				if (sbBulk != null && sbBulk.IsMune && sbBulk.DrivenBone != null)
				{
					return true;
				}
			}
		}
		return false;
	}

	private static void Gather(IList list)
	{
		int count = list.Count;
		if (_aP.Length < count)
		{
			_aP = new Transform[count];
			_aX = new Transform[count];
			_aAll = new bool[count];
			_aOn = new bool[count];
			_aChar = new bool[count];
			_aIn = new bool[count];
			_aFeed = new bool[count];
		}
		for (int i = 0; i < count; i++)
		{
			object obj = list[i];
			_aP[i] = ((obj != null) ? (_fParent.GetValue(obj) as Transform) : null);
			_aX[i] = ((obj != null) ? (_fChild.GetValue(obj) as Transform) : null);
			bool flag = _aP[i] != null && _aX[i] != null;
			_aAll[i] = flag && (bool)_fEnabled.GetValue(obj);
			_aOn[i] = _aAll[i] && (_fFixDb == null || !(bool)_fFixDb.GetValue(obj));
			_aChar[i] = flag && MovesCharacter(_aX[i]);
			_aFeed[i] = _aAll[i] && _aChar[i];
		}
	}

	private static void Analyse(IList list)
	{
		int count = list.Count;
		if (count == 0)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < count; i++)
		{
			_aIn[i] = _aOn[i] && !_aChar[i] && UnderBreast(_aP[i]);
			flag |= _aIn[i];
		}
		if (!flag)
		{
			return;
		}
		_moved.Clear();
		for (int j = 0; j < count; j++)
		{
			if (!_aIn[j] && _aOn[j] && !_aChar[j] && _moved.Count > 0)
			{
				Transform transform = _aP[j];
				while ((object)transform != null)
				{
					if (_moved.Contains(transform))
					{
						_aIn[j] = true;
						break;
					}
					transform = transform.parent;
				}
			}
			if (_aIn[j])
			{
				_moved.Add(_aX[j]);
			}
		}
		_moved.Clear();
		_work.Clear();
		for (int k = 0; k < count; k++)
		{
			if (!_aIn[k])
			{
				continue;
			}
			for (int l = 0; l < count; l++)
			{
				if (!_aIn[l] && _aOn[l] && Conflict(k, l))
				{
					_aIn[k] = false;
					_work.Add(k);
					break;
				}
			}
		}
		while (_work.Count > 0)
		{
			int k2 = _work[_work.Count - 1];
			_work.RemoveAt(_work.Count - 1);
			for (int m = 0; m < count; m++)
			{
				if (_aIn[m] && Conflict(m, k2))
				{
					_aIn[m] = false;
					_work.Add(m);
				}
			}
		}
		for (int n = 0; n < count; n++)
		{
			if (_aIn[n])
			{
				_defer.Add(list[n]);
				_deferOrder.Add(list[n]);
				_deferAt.Add(n);
			}
		}
	}

	private static bool Conflict(int j, int k)
	{
		if ((k <= j || (!Under(_aP[k], _aX[j]) && !Under(_aP[j], _aX[k]))) && !Under(_aX[k], _aX[j]))
		{
			return Under(_aX[j], _aX[k]);
		}
		return true;
	}

	private static bool MovesCharacter(Transform t)
	{
		int frameCount = Time.frameCount;
		if (_charFrame != frameCount)
		{
			_charCache.Clear();
			_charFrame = frameCount;
		}
		if (_charCache.TryGetValue(t, out var value))
		{
			return value;
		}
		value = t.GetComponentInParent<ChaControl>() != null || t.GetComponentInChildren<ChaControl>(includeInactive: true) != null;
		_charCache[t] = value;
		return value;
	}

	private static bool Under(Transform t, Transform root)
	{
		if (t != null && root != null)
		{
			return t.IsChildOf(root);
		}
		return false;
	}

	private static bool IsProxy(Transform t)
	{
		if (t != null && _root != null)
		{
			return t.IsChildOf(_root);
		}
		return false;
	}

	private static Follower For(object c, Transform parent, Transform child, bool capture, bool grab, int frame)
	{
		Transform transform = NodeOf(parent);
		Follower follower = null;
		Follower value;
		if (transform != null && !grab)
		{
			if (_followers.TryGetValue(c, out value))
			{
				Drop(value);
			}
			return null;
		}
		bool flag = !(bool)_fPosition.GetValue(c);
		Vector3 vector = ((capture || flag) ? Vector3.zero : ((Vector3)_fOffset.GetValue(c)));
		if (_followers.TryGetValue(c, out value))
		{
			if (!capture && value.Bone == parent && value.Grab == grab && value.NodeAt >= 0 == (transform != null) && value.AtBone == flag && Valid(value) && (flag || (parent.TransformPoint(value.Offset) - parent.TransformPoint(vector)).magnitude <= SbUnits.Len(0.002f)))
			{
				return value;
			}
			follower = value;
			Drop(value);
		}
		if (transform == null && !OfBreast(parent, frame))
		{
			return null;
		}
		Vector3 centre = (flag ? parent.position : ((!capture) ? parent.TransformPoint(vector) : ((child != null) ? child.position : parent.position)));
		value = Create(parent, centre, capture && !flag && child != null, grab, transform);
		if (value == null)
		{
			return null;
		}
		value.Key = c;
		value.Offset = vector;
		value.AtBone = flag;
		_followers[c] = value;
		_epoch++;
		Fit(value);
		if (value.Grab)
		{
			Follower follower2 = ((follower != null && follower.Grab && follower.CorOk && follower.Bone == parent && (object)follower.Anchor == value.Anchor) ? follower : null);
			value.CorR = follower2?.CorR ?? Quaternion.identity;
			value.CorT = follower2?.CorT ?? Vector3.zero;
			value.CorOk = true;
			value.BaseOk = false;
			if (value.Live && !value.Skipped)
			{
				StartBase(value);
			}
		}
		return value;
	}

	private static bool UnderBreast(Transform t)
	{
		int frameCount = Time.frameCount;
		if (_underFrame != frameCount)
		{
			_underCache.Clear();
			_underFrame = frameCount;
		}
		if (_underCache.TryGetValue(t, out var value))
		{
			return value;
		}
		value = Bulk(t) != null;
		_underCache[t] = value;
		if (value)
		{
			_underTrueFrame = frameCount;
		}
		return value;
	}

	private static SbBulk Bulk(Transform t)
	{
		List<SbChara> liveCharas = SbChara.LiveCharas;
		for (int i = 0; i < liveCharas.Count; i++)
		{
			SbChara sbChara = liveCharas[i];
			if (sbChara == null || sbChara.BodySmr == null)
			{
				continue;
			}
			for (int j = 0; j < sbChara.Bulks.Count; j++)
			{
				SbBulk sbBulk = sbChara.Bulks[j];
				if (sbBulk != null && sbBulk.IsMune && sbBulk.DrivenBone != null && Under(t, sbBulk.DrivenBone))
				{
					return sbBulk;
				}
			}
		}
		return null;
	}

	private static Transform NodeOf(Transform t)
	{
		SbBulk sbBulk = Bulk(t);
		if (sbBulk == null)
		{
			return null;
		}
		Transform transform = t;
		while (transform != null && transform != sbBulk.DrivenBone)
		{
			if (SbAccessoryFollow.Binds(transform))
			{
				return transform;
			}
			transform = transform.parent;
		}
		return null;
	}

	private static bool OfBreast(Transform t, int frame)
	{
		if (_notFollowed.TryGetValue(t, out var value) && frame - value < 30)
		{
			return false;
		}
		if (Bulk(t) != null && NodeOf(t) == null)
		{
			return true;
		}
		_notFollowed[t] = frame;
		return false;
	}

	private static bool Valid(Follower f)
	{
		Body body = f.Body;
		if (f.Bone == null || f.Anchor == null || f.Driven == null || body.Owner == null || body.Smr == null || body.Owner.BodySmr != body.Smr)
		{
			return false;
		}
		SbOriginalMeshData original = SbSoft.GetOriginal(body.Smr);
		if (original != body.Orig || original.Generation != body.Generation)
		{
			return false;
		}
		if (!Unsheared(f.Anchor))
		{
			return false;
		}
		Transform transform = f.Anchor;
		for (int i = 0; i < f.Chain.Length; i++)
		{
			if (f.Chain[i] == null || f.Chain[i].parent != transform)
			{
				return false;
			}
			transform = f.Chain[i];
		}
		if (transform == f.Bone)
		{
			return Under(f.Bone, f.Driven);
		}
		return false;
	}

	private static Follower Create(Transform t, Vector3 centre, bool shownCentre, bool grab, Transform node)
	{
		SbBulk sbBulk = Bulk(t);
		if (sbBulk == null)
		{
			return null;
		}
		SbChara owner = sbBulk.Owner;
		if (owner == null || owner.BodySmr == null)
		{
			return null;
		}
		SbOriginalMeshData original = SbSoft.GetOriginal(owner.BodySmr);
		if (original == null || original.Bones == null || original.Weights == null || original.Bindposes == null || original.Vertices == null || original.BaseVertices == null || original.Triangles == null || original.Weights.Length != original.Vertices.Length || original.BaseVertices.Length != original.Vertices.Length)
		{
			return null;
		}
		Body body = GetBody(owner, original);
		EnsureRest(body);
		if (shownCentre)
		{
			centre = RestFromShown(body, centre);
		}
		return Bind(t, centre, body, sbBulk, grab, node);
	}

	private static Body GetBody(SbChara c, SbOriginalMeshData orig)
	{
		if (_bodies.TryGetValue(c.BodySmr, out var value) && value.Orig == orig && value.Generation == orig.Generation && value.Owner == c)
		{
			return value;
		}
		if (value != null)
		{
			DropBody(value);
		}
		int num = orig.Vertices.Length;
		value = new Body
		{
			Owner = c,
			Smr = c.BodySmr,
			Orig = orig,
			Generation = orig.Generation,
			Skin = new Matrix4x4[orig.Bones.Length],
			SkinEpoch = new int[orig.Bones.Length],
			WatchAt = new int[num]
		};
		for (int i = 0; i < value.SkinEpoch.Length; i++)
		{
			value.SkinEpoch[i] = -1;
		}
		for (int j = 0; j < num; j++)
		{
			value.WatchAt[j] = -1;
		}
		_bodies[c.BodySmr] = value;
		return value;
	}

	private static void EnsureRest(Body body)
	{
		int frameCount = Time.frameCount;
		if (body.RestFrame == frameCount && body.Rest != null)
		{
			return;
		}
		SbOriginalMeshData orig = body.Orig;
		int num = orig.Vertices.Length;
		_epoch++;
		Transform[] bones = orig.Bones;
		Matrix4x4[] bindposes = orig.Bindposes;
		for (int i = 0; i < bones.Length; i++)
		{
			body.Skin[i] = ((bones[i] != null) ? (bones[i].localToWorldMatrix * bindposes[i]) : Matrix4x4.zero);
			body.SkinEpoch[i] = _epoch;
		}
		if (body.Rest == null || body.Rest.Length != num)
		{
			body.Rest = new Vector3[num];
			body.Area = new float[num];
		}
		BoneWeight[] weights = orig.Weights;
		Vector3[] vertices = orig.Vertices;
		for (int j = 0; j < num; j++)
		{
			SkinPoint(body, weights[j], vertices[j], out var px, out var py, out var pz);
			body.Rest[j] = new Vector3((float)px, (float)py, (float)pz);
		}
		Array.Clear(body.Area, 0, num);
		int[] triangles = orig.Triangles;
		for (int k = 0; k + 2 < triangles.Length; k += 3)
		{
			int num2 = triangles[k];
			int num3 = triangles[k + 1];
			int num4 = triangles[k + 2];
			if (num2 < num && num3 < num && num4 < num)
			{
				float num5 = Vector3.Cross(body.Rest[num3] - body.Rest[num2], body.Rest[num4] - body.Rest[num2]).magnitude / 6f;
				body.Area[num2] += num5;
				body.Area[num3] += num5;
				body.Area[num4] += num5;
			}
		}
		body.RestFrame = frameCount;
	}

	private static Vector3 RestFromShown(Body body, Vector3 y)
	{
		SbOriginalMeshData orig = body.Orig;
		int num = orig.Vertices.Length;
		int[] triangles = orig.Triangles;
		Mesh mesh = ((body.Smr != null) ? body.Smr.sharedMesh : null);
		Vector3[] array = ((mesh != null) ? mesh.vertices : null);
		Vector3[] baseVertices = orig.BaseVertices;
		if (array == null || array.Length < num)
		{
			return y;
		}
		if (_shownScratch.Length < num)
		{
			_shownScratch = new Vector3[num];
		}
		Vector3[] shownScratch = _shownScratch;
		BoneWeight[] weights = orig.Weights;
		for (int i = 0; i < num; i++)
		{
			Blend(body, weights[i], out var a, out var a2, out var a3, out var _, out var a5, out var a6, out var a7, out var _, out var a9, out var a10, out var a11, out var _);
			Vector3 vector = array[i] - baseVertices[i];
			shownScratch[i] = body.Rest[i] + new Vector3((float)(a * (double)vector.x + a2 * (double)vector.y + a3 * (double)vector.z), (float)(a5 * (double)vector.x + a6 * (double)vector.y + a7 * (double)vector.z), (float)(a9 * (double)vector.x + a10 * (double)vector.y + a11 * (double)vector.z));
		}
		float num2 = float.MaxValue;
		int num3 = -1;
		Vector3 vector2 = Vector3.zero;
		for (int j = 0; j + 2 < triangles.Length; j += 3)
		{
			int num4 = triangles[j];
			int num5 = triangles[j + 1];
			int num6 = triangles[j + 2];
			if (num4 < num && num5 < num && num6 < num)
			{
				Vector3 vector3 = Closest(y, shownScratch[num4], shownScratch[num5], shownScratch[num6]);
				float sqrMagnitude = (vector3.x * shownScratch[num4] + vector3.y * shownScratch[num5] + vector3.z * shownScratch[num6] - y).sqrMagnitude;
				if (sqrMagnitude < num2)
				{
					num2 = sqrMagnitude;
					num3 = j;
					vector2 = vector3;
				}
			}
		}
		if (num3 < 0)
		{
			return y;
		}
		int num7 = triangles[num3];
		int num8 = triangles[num3 + 1];
		int num9 = triangles[num3 + 2];
		Vector3 vector4 = vector2.x * shownScratch[num7] + vector2.y * shownScratch[num8] + vector2.z * shownScratch[num9];
		return vector2.x * body.Rest[num7] + vector2.y * body.Rest[num8] + vector2.z * body.Rest[num9] + (y - vector4);
	}

	private static void EnsureAdjacency(Body body)
	{
		if (body.AdjStart != null)
		{
			return;
		}
		SbOriginalMeshData orig = body.Orig;
		int[] triangles = orig.Triangles;
		int num = orig.Vertices.Length;
		int[] array = new int[num + 1];
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			int num2 = triangles[i];
			int num3 = triangles[i + 1];
			int num4 = triangles[i + 2];
			if (num2 < num && num3 < num && num4 < num)
			{
				array[num2] += 2;
				array[num3] += 2;
				array[num4] += 2;
			}
		}
		int[] array2 = new int[num + 1];
		for (int j = 0; j < num; j++)
		{
			array2[j + 1] = array2[j] + array[j];
		}
		int[] array3 = new int[array2[num]];
		int[] array4 = new int[num];
		for (int k = 0; k + 2 < triangles.Length; k += 3)
		{
			int num5 = triangles[k];
			int num6 = triangles[k + 1];
			int num7 = triangles[k + 2];
			if (num5 < num && num6 < num && num7 < num)
			{
				array3[array2[num5] + array4[num5]++] = num6;
				array3[array2[num5] + array4[num5]++] = num7;
				array3[array2[num6] + array4[num6]++] = num5;
				array3[array2[num6] + array4[num6]++] = num7;
				array3[array2[num7] + array4[num7]++] = num5;
				array3[array2[num7] + array4[num7]++] = num6;
			}
		}
		int[] array5 = new int[num];
		Dictionary<Vector3, int> dictionary = new Dictionary<Vector3, int>();
		Vector3[] vertices = orig.Vertices;
		for (int l = 0; l < num; l++)
		{
			if (dictionary.TryGetValue(vertices[l], out var value))
			{
				array5[l] = array5[value];
				array5[value] = l;
			}
			else
			{
				dictionary[vertices[l]] = l;
				array5[l] = l;
			}
		}
		body.AdjStart = array2;
		body.Adj = array3;
		body.Twin = array5;
		body.Seen = new bool[num];
	}

	private static Follower Bind(Transform t, Vector3 x, Body body, SbBulk bulk, bool grab, Transform node)
	{
		SbOriginalMeshData orig = body.Orig;
		Transform[] bones = orig.Bones;
		BoneWeight[] weights = orig.Weights;
		int[] triangles = orig.Triangles;
		EnsureRest(body);
		Vector3[] rest = body.Rest;
		int num = rest.Length;
		float num2 = float.MaxValue;
		int num3 = -1;
		Vector3 vector = Vector3.zero;
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			int num4 = triangles[i];
			int num5 = triangles[i + 1];
			int num6 = triangles[i + 2];
			if (num4 < num && num5 < num && num6 < num)
			{
				Vector3 vector2 = Closest(x, rest[num4], rest[num5], rest[num6]);
				float sqrMagnitude = (vector2.x * rest[num4] + vector2.y * rest[num5] + vector2.z * rest[num6] - x).sqrMagnitude;
				if (sqrMagnitude < num2)
				{
					num2 = sqrMagnitude;
					num3 = i;
					vector = vector2;
				}
			}
		}
		if (num3 < 0)
		{
			return null;
		}
		float num7 = Mathf.Sqrt(num2);
		float num8 = Mathf.Max(SbUnits.Len(grab ? 0.025f : 0.008f), num7);
		float num9 = 2.5f * num8;
		EnsureAdjacency(body);
		List<KeyValuePair<float, int>> list = new List<KeyValuePair<float, int>>();
		List<int> list2 = new List<int>();
		try
		{
			for (int j = 0; j < 3; j++)
			{
				Visit(triangles[num3 + j], body, x, num9, list2, list);
			}
			for (int k = 0; k < list2.Count; k++)
			{
				int num10 = list2[k];
				for (int l = body.AdjStart[num10]; l < body.AdjStart[num10 + 1]; l++)
				{
					Visit(body.Adj[l], body, x, num9, list2, list);
				}
				for (int num11 = body.Twin[num10]; num11 != num10; num11 = body.Twin[num11])
				{
					Visit(num11, body, x, num9, list2, list);
				}
			}
		}
		finally
		{
			for (int m = 0; m < _touched.Count; m++)
			{
				body.Seen[_touched[m]] = false;
			}
			_touched.Clear();
		}
		list.Sort((KeyValuePair<float, int> p, KeyValuePair<float, int> q) => p.Key.CompareTo(q.Key));
		int num12 = Mathf.Min(384, list.Count);
		if (num12 < 3)
		{
			return null;
		}
		Follower follower = new Follower
		{
			Bone = t,
			Driven = bulk.DrivenBone,
			Body = body,
			Grab = grab,
			V = new int[num12],
			K = new float[num12]
		};
		for (int n = 0; n < num12; n++)
		{
			KeyValuePair<float, int> keyValuePair = list[(int)((num12 == list.Count) ? n : ((long)n * (long)(list.Count - 1) / Mathf.Max(1, num12 - 1)))];
			float num13 = keyValuePair.Key / num8;
			follower.V[n] = keyValuePair.Value;
			follower.K[n] = body.Area[keyValuePair.Value] * Mathf.Exp(-0.5f * num13 * num13);
		}
		if (!grab && num7 <= SbUnits.Len(0.016f))
		{
			follower.Surface = true;
			follower.T0 = triangles[num3];
			follower.T1 = triangles[num3 + 1];
			follower.T2 = triangles[num3 + 2];
			follower.B0 = vector.x;
			follower.B1 = vector.y;
			follower.B2 = vector.z;
		}
		List<int> list3 = new List<int>();
		bool[] isUsed = new bool[bones.Length];
		for (int num14 = 0; num14 < num12; num14++)
		{
			Use(weights[follower.V[num14]], bones, isUsed, list3);
		}
		if (follower.Surface)
		{
			Use(weights[follower.T0], bones, isUsed, list3);
			Use(weights[follower.T1], bones, isUsed, list3);
			Use(weights[follower.T2], bones, isUsed, list3);
		}
		follower.Bones = list3.ToArray();
		List<Transform> list4 = new List<Transform>();
		bool flag = node == null;
		Transform transform = t;
		while (transform != null)
		{
			if (flag && Unsheared(transform))
			{
				follower.Anchor = transform;
				break;
			}
			list4.Add(transform);
			if (transform == node)
			{
				flag = true;
			}
			transform = transform.parent;
		}
		if (follower.Anchor == null)
		{
			return null;
		}
		list4.Reverse();
		follower.Chain = list4.ToArray();
		follower.NodeAt = ((node != null) ? Array.IndexOf(follower.Chain, node) : (-1));
		if (node != null && follower.NodeAt < 0)
		{
			return null;
		}
		body.WatchDirty = true;
		SbMain.LogDetail("[SoftBody] " + body.Owner.name + " NodesConstraints parent " + t.name + (grab ? " (a hand)" : "") + " follows the shown breast (" + num12 + " skin vertices round its child's point within " + SbUnits.LenToMm(num9).ToString("F0") + " mm, " + SbUnits.LenToMm(num7).ToString("F1") + " mm from the skin" + (follower.Surface ? " - bound to it" : "") + ", anchor " + follower.Anchor.name + ")");
		return follower;
	}

	private static void Visit(int v, Body body, Vector3 x, float cut, List<int> queue, List<KeyValuePair<float, int>> cand)
	{
		if (body.Seen[v])
		{
			return;
		}
		body.Seen[v] = true;
		_touched.Add(v);
		float magnitude = (body.Rest[v] - x).magnitude;
		if (!(magnitude > cut))
		{
			queue.Add(v);
			if (body.Area[v] > 0f)
			{
				cand.Add(new KeyValuePair<float, int>(magnitude, v));
			}
		}
	}

	private static void Use(BoneWeight w, Transform[] bones, bool[] isUsed, List<int> used)
	{
		Use(w.boneIndex0, w.weight0, bones, isUsed, used);
		Use(w.boneIndex1, w.weight1, bones, isUsed, used);
		Use(w.boneIndex2, w.weight2, bones, isUsed, used);
		Use(w.boneIndex3, w.weight3, bones, isUsed, used);
	}

	private static void Use(int j, float w, Transform[] bones, bool[] isUsed, List<int> used)
	{
		if (w > 0f && j >= 0 && j < bones.Length && bones[j] != null && !isUsed[j])
		{
			isUsed[j] = true;
			used.Add(j);
		}
	}

	private static void Rewatch(Body body, Vector3[] pre, Vector3[] shown)
	{
		int[] watchAt = body.WatchAt;
		for (int i = 0; i < body.Watch.Length; i++)
		{
			watchAt[body.Watch[i]] = -1;
		}
		List<int> list = new List<int>();
		foreach (Follower value in _followers.Values)
		{
			if (value.Body != body)
			{
				continue;
			}
			for (int j = 0; j < value.V.Length; j++)
			{
				if (watchAt[value.V[j]] < 0)
				{
					watchAt[value.V[j]] = list.Count;
					list.Add(value.V[j]);
				}
			}
			if (!value.Surface)
			{
				continue;
			}
			int[] array = new int[3] { value.T0, value.T1, value.T2 };
			foreach (int num in array)
			{
				if (watchAt[num] < 0)
				{
					watchAt[num] = list.Count;
					list.Add(num);
				}
			}
		}
		body.Watch = list.ToArray();
		int num2 = body.Watch.Length;
		body.D = new Vector3[num2];
		body.DV = new Vector3[num2];
		body.HasD = false;
		body.WatchDirty = false;
		bool flag = shown != null;
		if (!flag)
		{
			Mesh mesh = ((body.Smr != null) ? body.Smr.sharedMesh : null);
			shown = ((mesh != null) ? mesh.vertices : null);
			pre = null;
		}
		Copy(body, pre, shown, flag);
	}

	private static void Copy(Body body, Vector3[] pre, Vector3[] shown, bool write)
	{
		Vector3[] baseVertices = body.Orig.BaseVertices;
		if (shown == null || baseVertices == null || shown.Length < baseVertices.Length)
		{
			return;
		}
		int[] watch = body.Watch;
		Vector3[] d = body.D;
		Vector3[] dV = body.DV;
		bool flag = write && pre != null && pre != shown && pre.Length >= baseVertices.Length;
		SbSkinApplier sbSkinApplier = (write ? SbSkin.GetApplier(body.Smr) : null);
		int[] array = sbSkinApplier?.VertToLocalIdxArr;
		Vector3[] array2 = sbSkinApplier?.ContactDispAtVert;
		Vector3[] array3 = sbSkinApplier?.LastDispWorldAtVert;
		int[] array4 = sbSkinApplier?.AskinRegionOfVert;
		int[] array5 = sbSkinApplier?.AskinLocalOfVert;
		Matrix4x4[][] array6 = sbSkinApplier?.SnapAskinInv;
		for (int i = 0; i < watch.Length; i++)
		{
			int num = watch[i];
			d[i] = shown[num] - baseVertices[num];
			Vector3 vector = (flag ? pre[num] : shown[num]) - baseVertices[num];
			if (write && array != null && array2 != null && array3 != null && array4 != null && array5 != null && array6 != null && num < array.Length)
			{
				int num2 = array[num];
				if (num2 >= 0 && num2 < array2.Length && num2 < array3.Length && num2 < array4.Length && array3[num2].sqrMagnitude > 0f)
				{
					int num3 = array4[num2];
					int num4 = ((num3 >= 0 && num2 < array5.Length) ? array5[num2] : (-1));
					Matrix4x4[] array7 = ((num3 >= 0 && num3 < array6.Length) ? array6[num3] : null);
					if (array7 != null && num4 >= 0 && num4 < array7.Length)
					{
						Matrix4x4 matrix4x = array7[num4];
						Vector3 vector2 = array2[num2];
						vector.x -= matrix4x.m00 * vector2.x + matrix4x.m01 * vector2.y + matrix4x.m02 * vector2.z;
						vector.y -= matrix4x.m10 * vector2.x + matrix4x.m11 * vector2.y + matrix4x.m12 * vector2.z;
						vector.z -= matrix4x.m20 * vector2.x + matrix4x.m21 * vector2.y + matrix4x.m22 * vector2.z;
					}
				}
			}
			dV[i] = vector;
		}
		body.HasD = true;
		body.HasC = write;
	}

	private static bool Unsheared(Transform t)
	{
		if (t == null)
		{
			return false;
		}
		Vector3 lossyScale = t.lossyScale;
		float num = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Max(Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
		if (!(num > 0f) || float.IsInfinity(num))
		{
			return false;
		}
		Matrix4x4 localToWorldMatrix = t.localToWorldMatrix;
		Matrix4x4 matrix4x = Matrix4x4.TRS(t.position, t.rotation, lossyScale);
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				if (!(Mathf.Abs(localToWorldMatrix[i, j] - matrix4x[i, j]) <= 0.0001f * num))
				{
					return false;
				}
			}
		}
		return true;
	}

	private static void Fit(Follower f)
	{
		Body body = f.Body;
		SbOriginalMeshData orig = body.Orig;
		f.Live = false;
		f.Skipped = false;
		if (body.WatchDirty)
		{
			Rewatch(body, null, null);
		}
		if (!body.HasD)
		{
			return;
		}
		Vector3[] array = (f.Grab ? body.DV : body.D);
		int[] watchAt = body.WatchAt;
		bool flag = false;
		int num = f.V.Length;
		for (int i = 0; i < num; i++)
		{
			if (flag)
			{
				break;
			}
			flag = Moved(array[watchAt[f.V[i]]]);
		}
		if (f.Surface && !flag)
		{
			flag = Moved(array[watchAt[f.T0]]) || Moved(array[watchAt[f.T1]]) || Moved(array[watchAt[f.T2]]);
		}
		if (!flag)
		{
			return;
		}
		if (f.Grab && !body.HasC)
		{
			f.Skipped = true;
			return;
		}
		for (int j = 0; j < num; j++)
		{
			_w[j] = f.K[j];
		}
		SkinBones(body, f.Bones);
		BoneWeight[] weights = orig.Weights;
		Vector3[] vertices = orig.Vertices;
		Vector3 position = f.Anchor.position;
		double num2 = 0.0;
		double num3 = 0.0;
		double num4 = 0.0;
		double num5 = 0.0;
		double num6 = 0.0;
		double num7 = 0.0;
		double num8 = 0.0;
		for (int k = 0; k < num; k++)
		{
			double num9 = _w[k];
			if (num9 != 0.0)
			{
				Shown(body, f.V[k], weights, vertices, array, position, out var px, out var py, out var pz, out var ux, out var uy, out var uz);
				_px[k] = px;
				_py[k] = py;
				_pz[k] = pz;
				_ux[k] = ux;
				_uy[k] = uy;
				_uz[k] = uz;
				num2 += num9;
				num3 += num9 * px;
				num4 += num9 * py;
				num5 += num9 * pz;
				num6 += num9 * ux;
				num7 += num9 * uy;
				num8 += num9 * uz;
			}
		}
		if (!(num2 > 0.0))
		{
			if (f.Grab)
			{
				f.Skipped = true;
			}
			return;
		}
		num3 /= num2;
		num4 /= num2;
		num5 /= num2;
		num6 /= num2;
		num7 /= num2;
		num8 /= num2;
		Array.Clear(_h, 0, 9);
		for (int l = 0; l < num; l++)
		{
			double num10 = _w[l];
			if (num10 != 0.0)
			{
				double num11 = _px[l] - num3;
				double num12 = _py[l] - num4;
				double num13 = _pz[l] - num5;
				double num14 = num11 + _ux[l] - num6;
				double num15 = num12 + _uy[l] - num7;
				double num16 = num13 + _uz[l] - num8;
				_h[0] += num10 * num11 * num14;
				_h[1] += num10 * num11 * num15;
				_h[2] += num10 * num11 * num16;
				_h[3] += num10 * num12 * num14;
				_h[4] += num10 * num12 * num15;
				_h[5] += num10 * num12 * num16;
				_h[6] += num10 * num13 * num14;
				_h[7] += num10 * num13 * num15;
				_h[8] += num10 * num13 * num16;
			}
		}
		if (!MfRigidFit.Rotation(_h, out var qw, out var qx, out var qy, out var qz))
		{
			if (f.Grab)
			{
				f.Skipped = true;
			}
			return;
		}
		double num17 = num3;
		double num18 = num4;
		double num19 = num5;
		double num20 = num6;
		double num21 = num7;
		double num22 = num8;
		if (f.Surface)
		{
			Shown(body, f.T0, weights, vertices, array, position, out var px2, out var py2, out var pz2, out var ux2, out var uy2, out var uz2);
			Shown(body, f.T1, weights, vertices, array, position, out var px3, out var py3, out var pz3, out var ux3, out var uy3, out var uz3);
			Shown(body, f.T2, weights, vertices, array, position, out var px4, out var py4, out var pz4, out var ux4, out var uy4, out var uz4);
			num17 = (double)f.B0 * px2 + (double)f.B1 * px3 + (double)f.B2 * px4;
			num18 = (double)f.B0 * py2 + (double)f.B1 * py3 + (double)f.B2 * py4;
			num19 = (double)f.B0 * pz2 + (double)f.B1 * pz3 + (double)f.B2 * pz4;
			num20 = (double)f.B0 * ux2 + (double)f.B1 * ux3 + (double)f.B2 * ux4;
			num21 = (double)f.B0 * uy2 + (double)f.B1 * uy3 + (double)f.B2 * uy4;
			num22 = (double)f.B0 * uz2 + (double)f.B1 * uz3 + (double)f.B2 * uz4;
		}
		Quaternion quaternion = new Quaternion((float)qx, (float)qy, (float)qz, (float)qw);
		if (!Finite(quaternion))
		{
			if (f.Grab)
			{
				f.Skipped = true;
			}
			return;
		}
		double num23 = 1.0 - 2.0 * (qy * qy + qz * qz);
		double num24 = 2.0 * (qx * qy - qw * qz);
		double num25 = 2.0 * (qx * qz + qw * qy);
		double num26 = 2.0 * (qx * qy + qw * qz);
		double num27 = 1.0 - 2.0 * (qx * qx + qz * qz);
		double num28 = 2.0 * (qy * qz - qw * qx);
		double num29 = 2.0 * (qx * qz - qw * qy);
		double num30 = 2.0 * (qy * qz + qw * qx);
		double num31 = 1.0 - 2.0 * (qx * qx + qy * qy);
		Vector3 vector = new Vector3((float)(num17 + num20 - (num23 * num17 + num24 * num18 + num25 * num19)), (float)(num18 + num21 - (num26 * num17 + num27 * num18 + num28 * num19)), (float)(num19 + num22 - (num29 * num17 + num30 * num18 + num31 * num19)));
		if (!Finite(vector))
		{
			if (f.Grab)
			{
				f.Skipped = true;
			}
		}
		else
		{
			Quaternion quaternion2 = Quaternion.Inverse(f.Anchor.rotation);
			f.LiveR = quaternion2 * quaternion * f.Anchor.rotation;
			f.LiveT = quaternion2 * vector;
			f.Live = true;
		}
	}

	private static void Pass(Follower f)
	{
		if (!f.Skipped)
		{
			Quaternion quaternion = (f.Live ? f.LiveR : Quaternion.identity);
			Vector3 vector = (f.Live ? f.LiveT : Vector3.zero);
			if (!f.BaseOk)
			{
				StartBase(f);
			}
			f.CorT = vector - (f.CorR = quaternion * Quaternion.Inverse(f.BaseR)) * f.BaseT;
			f.CorOk = true;
			float t = 1f - Mathf.Exp((0f - Time.unscaledDeltaTime) / 0.5f);
			f.BaseR = Quaternion.Slerp(f.BaseR, quaternion, t);
			f.BaseT = Vector3.Lerp(f.BaseT, vector, t);
		}
	}

	private static void StartBase(Follower f)
	{
		Quaternion quaternion = (f.Live ? f.LiveR : Quaternion.identity);
		Vector3 vector = (f.Live ? f.LiveT : Vector3.zero);
		Quaternion quaternion2 = Quaternion.Inverse(f.CorR);
		f.BaseR = quaternion2 * quaternion;
		f.BaseT = quaternion2 * (vector - f.CorT);
		f.BaseOk = true;
	}

	private static Transform PoseProxy(Follower f, Quaternion rRel, Vector3 tRel)
	{
		Transform anchor = f.Anchor;
		if (anchor == null)
		{
			return null;
		}
		if (f.Proxy == null && !MakeProxy(f))
		{
			return null;
		}
		Quaternion rotation = anchor.rotation;
		Vector3 position = anchor.position;
		f.Carrier.position = position + rotation * tRel;
		f.Carrier.rotation = rotation * rRel;
		f.Carrier.localScale = anchor.lossyScale;
		for (int i = 0; i < f.Chain.Length; i++)
		{
			Transform transform = f.Chain[i];
			Transform obj = f.Copies[i];
			if (i != f.NodeAt || !SbAccessoryFollow.BasePose(transform, out var localPos, out var localRot))
			{
				localPos = transform.localPosition;
				localRot = transform.localRotation;
			}
			obj.localPosition = localPos;
			obj.localRotation = localRot;
			obj.localScale = transform.localScale;
		}
		return f.Proxy;
	}

	private static bool MakeProxy(Follower f)
	{
		if (_root == null)
		{
			GameObject gameObject = new GameObject("IsvratJelly NodesFollow");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			_root = gameObject.transform;
		}
		Transform transform = new GameObject(f.Anchor.name + " (shown)").transform;
		transform.SetParent(_root, worldPositionStays: false);
		f.Carrier = transform;
		f.Copies = new Transform[f.Chain.Length];
		Transform transform2 = transform;
		for (int i = 0; i < f.Chain.Length; i++)
		{
			Transform transform3 = new GameObject(f.Chain[i].name + " (shown)").transform;
			transform3.SetParent(transform2, worldPositionStays: false);
			f.Copies[i] = transform3;
			transform2 = transform3;
		}
		f.Proxy = transform2;
		return true;
	}

	private static void SkinBones(Body body, int[] used)
	{
		Transform[] bones = body.Orig.Bones;
		Matrix4x4[] bindposes = body.Orig.Bindposes;
		foreach (int num in used)
		{
			if (body.SkinEpoch[num] != _epoch)
			{
				body.Skin[num] = ((bones[num] != null) ? (bones[num].localToWorldMatrix * bindposes[num]) : Matrix4x4.zero);
				body.SkinEpoch[num] = _epoch;
			}
		}
	}

	private static void Shown(Body body, int v, BoneWeight[] wts, Vector3[] xs, Vector3[] dd, Vector3 o, out double px, out double py, out double pz, out double ux, out double uy, out double uz)
	{
		Blend(body, wts[v], out var a, out var a2, out var a3, out var a4, out var a5, out var a6, out var a7, out var a8, out var a9, out var a10, out var a11, out var a12);
		Vector3 vector = xs[v];
		Vector3 vector2 = dd[body.WatchAt[v]];
		px = a * (double)vector.x + a2 * (double)vector.y + a3 * (double)vector.z + a4 - (double)o.x;
		py = a5 * (double)vector.x + a6 * (double)vector.y + a7 * (double)vector.z + a8 - (double)o.y;
		pz = a9 * (double)vector.x + a10 * (double)vector.y + a11 * (double)vector.z + a12 - (double)o.z;
		ux = a * (double)vector2.x + a2 * (double)vector2.y + a3 * (double)vector2.z;
		uy = a5 * (double)vector2.x + a6 * (double)vector2.y + a7 * (double)vector2.z;
		uz = a9 * (double)vector2.x + a10 * (double)vector2.y + a11 * (double)vector2.z;
	}

	private static void Blend(Body body, BoneWeight w, out double a00, out double a01, out double a02, out double a03, out double a10, out double a11, out double a12, out double a13, out double a20, out double a21, out double a22, out double a23)
	{
		a00 = (a01 = (a02 = (a03 = (a10 = (a11 = (a12 = (a13 = (a20 = (a21 = (a22 = (a23 = 0.0)))))))))));
		Add(body, w.boneIndex0, w.weight0, ref a00, ref a01, ref a02, ref a03, ref a10, ref a11, ref a12, ref a13, ref a20, ref a21, ref a22, ref a23);
		Add(body, w.boneIndex1, w.weight1, ref a00, ref a01, ref a02, ref a03, ref a10, ref a11, ref a12, ref a13, ref a20, ref a21, ref a22, ref a23);
		Add(body, w.boneIndex2, w.weight2, ref a00, ref a01, ref a02, ref a03, ref a10, ref a11, ref a12, ref a13, ref a20, ref a21, ref a22, ref a23);
		Add(body, w.boneIndex3, w.weight3, ref a00, ref a01, ref a02, ref a03, ref a10, ref a11, ref a12, ref a13, ref a20, ref a21, ref a22, ref a23);
	}

	private static void Add(Body body, int j, float w, ref double a00, ref double a01, ref double a02, ref double a03, ref double a10, ref double a11, ref double a12, ref double a13, ref double a20, ref double a21, ref double a22, ref double a23)
	{
		if (w > 0f && j >= 0 && j < body.Skin.Length)
		{
			Matrix4x4 matrix4x = body.Skin[j];
			a00 += w * matrix4x.m00;
			a01 += w * matrix4x.m01;
			a02 += w * matrix4x.m02;
			a03 += w * matrix4x.m03;
			a10 += w * matrix4x.m10;
			a11 += w * matrix4x.m11;
			a12 += w * matrix4x.m12;
			a13 += w * matrix4x.m13;
			a20 += w * matrix4x.m20;
			a21 += w * matrix4x.m21;
			a22 += w * matrix4x.m22;
			a23 += w * matrix4x.m23;
		}
	}

	private static void SkinPoint(Body body, BoneWeight w, Vector3 x, out double px, out double py, out double pz)
	{
		Blend(body, w, out var a, out var a2, out var a3, out var a4, out var a5, out var a6, out var a7, out var a8, out var a9, out var a10, out var a11, out var a12);
		px = a * (double)x.x + a2 * (double)x.y + a3 * (double)x.z + a4;
		py = a5 * (double)x.x + a6 * (double)x.y + a7 * (double)x.z + a8;
		pz = a9 * (double)x.x + a10 * (double)x.y + a11 * (double)x.z + a12;
	}

	private static bool Moved(Vector3 d)
	{
		if (d.x == 0f && d.y == 0f)
		{
			return d.z != 0f;
		}
		return true;
	}

	private static bool Finite(Vector3 v)
	{
		if (!float.IsNaN(v.x + v.y + v.z))
		{
			return !float.IsInfinity(v.x + v.y + v.z);
		}
		return false;
	}

	private static bool Finite(Quaternion q)
	{
		if (!float.IsNaN(q.x + q.y + q.z + q.w))
		{
			return !float.IsInfinity(q.x + q.y + q.z + q.w);
		}
		return false;
	}

	private static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
	{
		Vector3 lhs = b - a;
		Vector3 lhs2 = c - a;
		Vector3 rhs = p - a;
		float num = Vector3.Dot(lhs, rhs);
		float num2 = Vector3.Dot(lhs2, rhs);
		if (num <= 0f && num2 <= 0f)
		{
			return new Vector3(1f, 0f, 0f);
		}
		Vector3 rhs2 = p - b;
		float num3 = Vector3.Dot(lhs, rhs2);
		float num4 = Vector3.Dot(lhs2, rhs2);
		if (num3 >= 0f && num4 <= num3)
		{
			return new Vector3(0f, 1f, 0f);
		}
		float num5 = num * num4 - num3 * num2;
		if (num5 <= 0f && num >= 0f && num3 <= 0f)
		{
			float num6 = num / (num - num3);
			return new Vector3(1f - num6, num6, 0f);
		}
		Vector3 rhs3 = p - c;
		float num7 = Vector3.Dot(lhs, rhs3);
		float num8 = Vector3.Dot(lhs2, rhs3);
		if (num8 >= 0f && num7 <= num8)
		{
			return new Vector3(0f, 0f, 1f);
		}
		float num9 = num7 * num2 - num * num8;
		if (num9 <= 0f && num2 >= 0f && num8 <= 0f)
		{
			float num10 = num2 / (num2 - num8);
			return new Vector3(1f - num10, 0f, num10);
		}
		float num11 = num3 * num8 - num7 * num4;
		if (num11 <= 0f && num4 - num3 >= 0f && num7 - num8 >= 0f)
		{
			float num12 = (num4 - num3) / (num4 - num3 + (num7 - num8));
			return new Vector3(0f, 1f - num12, num12);
		}
		float num13 = 1f / (num11 + num9 + num5);
		float num14 = num9 * num13;
		float num15 = num5 * num13;
		return new Vector3(1f - num14 - num15, num14, num15);
	}

	private static void Drop(Follower f)
	{
		if (f.Carrier != null)
		{
			UnityEngine.Object.Destroy(f.Carrier.gameObject);
		}
		f.Carrier = null;
		f.Proxy = null;
		f.Copies = null;
		if (f.Key != null && _followers.TryGetValue(f.Key, out var value) && value == f)
		{
			_followers.Remove(f.Key);
		}
		f.Body.WatchDirty = true;
	}

	private static void DropBody(Body b)
	{
		List<Follower> list = new List<Follower>();
		foreach (Follower value2 in _followers.Values)
		{
			if (value2.Body == b)
			{
				list.Add(value2);
			}
		}
		for (int i = 0; i < list.Count; i++)
		{
			Drop(list[i]);
		}
		if ((object)b.Smr != null && _bodies.TryGetValue(b.Smr, out var value) && value == b)
		{
			_bodies.Remove(b.Smr);
		}
	}

	private static void Prune(int frame)
	{
		List<Follower> list = new List<Follower>();
		foreach (Follower value2 in _followers.Values)
		{
			if (!Valid(value2) || frame - value2.SeenFrame > 300)
			{
				list.Add(value2);
			}
		}
		for (int i = 0; i < list.Count; i++)
		{
			Drop(list[i]);
		}
		HashSet<Body> hashSet = new HashSet<Body>();
		foreach (Follower value3 in _followers.Values)
		{
			hashSet.Add(value3.Body);
		}
		List<Body> list2 = new List<Body>();
		foreach (KeyValuePair<SkinnedMeshRenderer, Body> body in _bodies)
		{
			Body value = body.Value;
			if (body.Key == null || value.Owner == null || !hashSet.Contains(value) || SbSoft.GetOriginal(body.Key) != value.Orig)
			{
				list2.Add(value);
			}
		}
		for (int j = 0; j < list2.Count; j++)
		{
			DropBody(list2[j]);
		}
		List<Transform> list3 = new List<Transform>();
		foreach (KeyValuePair<Transform, int> item in _notFollowed)
		{
			if (item.Key == null || frame - item.Value >= 30)
			{
				list3.Add(item.Key);
			}
		}
		for (int k = 0; k < list3.Count; k++)
		{
			_notFollowed.Remove(list3[k]);
		}
	}
}
