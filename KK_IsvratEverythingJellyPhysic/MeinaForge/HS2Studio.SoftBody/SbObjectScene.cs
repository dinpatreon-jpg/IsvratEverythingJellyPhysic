using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using Studio;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HS2Studio.SoftBody;

internal static class SbObjectScene
{
	private sealed class Src
	{
		internal Renderer R;

		/// <summary>The renderer's bones as SkinBounds read them this frame,
		/// for Place right after it (each read of SkinnedMeshRenderer.bones
		/// makes a new array).</summary>
		internal Transform[] Bones;

		internal Transform T;

		internal SkinnedMeshRenderer Smr;

		internal Mesh Mesh;

		internal int Id;

		internal int Layer;

		internal Matrix4x4[] Bind;

		internal ShadowCastingMode Shadow;

		internal Data D;

		internal int Owner;

		internal bool OwnOk;

		internal Transform Root;

		internal Transform RootParent;

		internal float[] M = new float[12];

		internal float[] Mp = new float[12];

		internal float[] BM;

		internal float[] BMp;

		internal int Seen = -10;

		internal bool Alive = true;

		internal bool Item;

		internal bool NearLast;

		internal bool Flip;

		/// <summary>An accessory of its character (under a ca_slot): never
		/// presses that character's own flesh.</summary>
		internal bool Acc;
	}

	private sealed class Data
	{
		internal Mesh Mesh;

		internal long Key;

		internal bool Skinned;

		internal float Scale;

		internal volatile int Remerge;

		internal volatile SbObjectMesh Next;

		internal volatile int State;

		internal SbObjectMesh Rigid;

		internal SbSurfaceBody Body;

		internal int OneBone = -1;

		internal SbV3[] BoneLo;

		internal SbV3[] BoneHi;

		internal SbSurfaceBody Flipped;

		internal int LastUse;

		internal Vector3[] V;

		internal Vector3[] N;

		internal List<int[]> Subs = new List<int[]>();

		internal List<bool> SubBoth = new List<bool>();

		internal BoneWeight[] W;

		internal Matrix4x4[] BindPoses;
	}

	/// <summary>One of the scene's DynamicBoneColliders as an object: its
	/// capsule as a mesh in its own space, placed by its transform.</summary>
	private sealed class Col
	{
		internal DynamicBoneCollider Db;

		internal Transform T;

		internal int Id;

		internal SbObjectMesh Mesh;

		internal int Owner;

		internal bool OwnOk;

		internal float[] M = new float[12];

		internal float[] Mp = new float[12];

		internal int Seen = -10;

		internal bool Alive = true;
	}

	/// <summary>A capsule's shape - the cached capsule meshes' key.</summary>
	private struct CapKey : IEquatable<CapKey>
	{
		private readonly float r;

		private readonly Vector3 a;

		private readonly Vector3 b;

		internal CapKey(float radius, Vector3 c0, Vector3 c1)
		{
			r = radius;
			a = c0;
			b = c1;
		}

		public bool Equals(CapKey o)
		{
			return r == o.r && a.x == o.a.x && a.y == o.a.y && a.z == o.a.z && b.x == o.b.x && b.y == o.b.y && b.z == o.b.z;
		}

		public override bool Equals(object obj)
		{
			return obj is CapKey o && Equals(o);
		}

		public override int GetHashCode()
		{
			return r.GetHashCode() ^ (a.x.GetHashCode() * 3) ^ (a.y.GetHashCode() * 5) ^ (a.z.GetHashCode() * 7) ^ (b.x.GetHashCode() * 11) ^ (b.y.GetHashCode() * 13) ^ (b.z.GetHashCode() * 17);
		}
	}

	internal static bool Effects = false;

	internal static float ReachM = 0.25f;

	internal static float RescanSec = 15f;

	internal static float LoadBudgetMs = 4f;

	/// <summary>How often a scene object not near any body last time is
	/// looked at again, in seconds (StaggerNow spreads the objects over the
	/// frames of that time, whatever the frame rate).</summary>
	internal static float StaggerSec = 8f / 120f;

	/// <summary>The frame time StaggerNow divides by, smoothed (a recorder's
	/// own step while recording: SbClock.UnscaledDelta).</summary>
	private static float staggerDt = 1f / 120f;

	/// <summary>Every how many captures a far object is looked at: StaggerSec
	/// over the time between two captures (frames: the frames since the last
	/// one), at least 1. Counted in captures, not in the game's frames: a
	/// lone character solved every 2nd frame captures on frames of one
	/// parity only, and half of the objects would never have their turn.</summary>
	private static int StaggerNow(int frames)
	{
		float d = SbClock.UnscaledDelta;
		if (d > 0f && d < 1f)
		{
			staggerDt += (d - staggerDt) * 0.1f;
		}
		int n = (int)(StaggerSec / Math.Max(staggerDt * (float)frames, 1E-04f) + 0.5f);
		return (n < 1) ? 1 : ((n > 64) ? 64 : n);
	}

	internal static int MaxBuilds = 2;

	internal static int MaxVertices = 3000000;

	internal static int CacheMB = 400;

	internal static int EvictFrames = 1800;

	internal static int Listed;

	internal static int Unreadable;

	internal static int TooLarge;

	internal static float CaptureMs;

	internal static float LoadMs;

	internal static float ScanMs;

	internal static long CacheBytes;

	private static readonly List<Src> all = new List<Src>();

	private static readonly Dictionary<int, Src> byId = new Dictionary<int, Src>();

	/// <summary>A renderer a scan left out, and what it was then: a timed
	/// scan leaves it out again while these stand, as it keeps an object it
	/// took (the bodies, clothes and hair of every character are most of
	/// the scene's renderers, each looked over part by part). A full scan
	/// looks at every one again.</summary>
	private struct Rej
	{
		internal Renderer R;

		internal Mesh Mesh;

		internal int Layer;

		internal ShadowCastingMode Shadow;

		internal int Mask;

		/// <summary>0 left out, 1 its mesh unreadable, 2 its mesh too large.</summary>
		internal int Why;
	}

	private static readonly Dictionary<int, Rej> rejected = new Dictionary<int, Rej>();

	private static readonly Dictionary<long, Data> meshes = new Dictionary<long, Data>();

	private static readonly List<Data> toRead = new List<Data>();

	private static readonly List<Bounds> reach = new List<Bounds>();

	private static readonly HashSet<Transform> itemRoots = new HashSet<Transform>();

	private static int frameAt = -1;

	/// <summary>Captures that looked at the objects so far, and the frame of
	/// the last one (StaggerNow).</summary>
	private static int captureTick;

	private static int captureFrame = -1;

	private static int studioCount = -1;

	private static int inFlight;

	private static int lastTaken = -1;

	private static int tickAt = -1;

	private static SbObjectFrame current;

	private static float nextScan;

	private static bool dirty = true;

	private static bool hooked;

	internal static int IdleFrames = 1800;

	internal static int FullEvery = 4;

	private static int timed;

	private static PropertyInfo studioInstance;

	private static MemberInfo studioObjects;

	private static bool studioLooked;

	private static bool guideLooked;

	/// <summary>The map's parts the camera hides while it looks through
	/// them (Studio's CameraControl shield: lstMapVanish, each entry's
	/// listRender). Hidden only for the view: they stay in the scene and
	/// keep pressing the flesh (Capture), wherever the camera is.</summary>
	private static readonly HashSet<Renderer> shielded = new HashSet<Renderer>();

	private static Type guideType;

	private static bool full;

	private static readonly string[] EffectWords = new string[20]
	{
		"particle", "effect", "xffect", "distortion", "additive", "water", "aquas", "ocean", "fog", "lightshaft",
		"light shaft", "volumelight", "volumetric", "godray", "skybox", "flare", "glow", "projector", "shadowonly", "heat"
	};

	private static float mergeUnits = 1f;

	private static readonly List<Col> cols = new List<Col>();

	private static readonly Dictionary<int, Col> colById = new Dictionary<int, Col>();

	private static readonly Dictionary<CapKey, SbObjectMesh> capsules = new Dictionary<CapKey, SbObjectMesh>();

	private static readonly List<DynamicBoneCollider> sceneCols = new List<DynamicBoneCollider>();

	/// <summary>Counts up when the scene's own colliders (SceneColliders) change.</summary>
	internal static int SceneColsVersion;

	private static int sceneColsHash;

	private static int sceneColsCount;

	private static float nextColScan;

	private static bool colDirty = true;

	internal static int ListedCols;

	internal static void Tick()
	{
		int frameCount = Time.frameCount;
		if (tickAt != frameCount)
		{
			tickAt = frameCount;
			if ((all.Count > 0 || meshes.Count > 0 || current != null) && frameCount - lastTaken > IdleFrames)
			{
				Clear();
			}
		}
	}

	private static void Clear()
	{
		all.Clear();
		byId.Clear();
		rejected.Clear();
		toRead.Clear();
		itemRoots.Clear();
		cols.Clear();
		colById.Clear();
		sceneCols.Clear();
		colDirty = true;
		SceneColsVersion++;
		current = null;
		dirty = true;
		lock (meshes)
		{
			List<long> list = new List<long>();
			foreach (KeyValuePair<long, Data> mesh in meshes)
			{
				if (mesh.Value.State == 1)
				{
					list.Add(mesh.Key);
				}
			}
			Dictionary<long, Data> dictionary = new Dictionary<long, Data>();
			foreach (long item in list)
			{
				dictionary[item] = meshes[item];
			}
			meshes.Clear();
			foreach (KeyValuePair<long, Data> item2 in dictionary)
			{
				meshes[item2.Key] = item2.Value;
			}
			CacheBytes = 0L;
		}
		Listed = 0;
	}

	internal static SbObjectFrame Capture(float dt)
	{
		int frameCount = Time.frameCount;
		if (frameAt == frameCount)
		{
			return current;
		}
		frameAt = frameCount;
		current = null;
		long timestamp = Stopwatch.GetTimestamp();
		try
		{
			Hook();
			reach.Clear();
			float u = SbUnits.U;
			float num = ReachM * u;
			List<SbChara> liveCharas = SbChara.LiveCharas;
			for (int i = 0; i < liveCharas.Count; i++)
			{
				SbChara sbChara = liveCharas[i];
				if (!(sbChara == null) && !(sbChara.ChaControl == null) && sbChara.ChaControl.gameObject.activeInHierarchy && SbGame.BodyShown(sbChara.ChaControl))
				{
					SbGroupSettings mune = sbChara.Mune;
					if (mune == null || mune.ContactPar.Objects < 0.5f)
					{
						continue;
					}
					if (SbContactMask.BreastOn(mune) && BreastBounds(sbChara, out var b))
					{
						b.Expand(2f * num);
						reach.Add(b);
					}
					// The butt, the thighs and the belly with their Soft contact:
					// around the whole body.
					if (sbChara.LowerSoftContact())
					{
						SkinnedMeshRenderer body = SbGame.BodyRenderer(sbChara.ChaControl);
						if (body != null)
						{
							Bounds b2 = body.bounds;
							b2.Expand(2f * num);
							reach.Add(b2);
						}
					}
				}
			}
			if (reach.Count == 0)
			{
				return null;
			}
			lastTaken = frameCount;
			int num2 = StudioCount();
			if (dirty || num2 != studioCount || Time.unscaledTime >= nextScan)
			{
				full = dirty || num2 != studioCount || ++timed % FullEvery == 0;
				studioCount = num2;
				Rescan();
			}
			SbObjectFrame sbObjectFrame = new SbObjectFrame();
			float deltaTime = Time.deltaTime;
			float invDt = ((deltaTime > 1E-06f) ? (1f / deltaTime) : 0f);
			int num3 = 0;
			int stagger = StaggerNow((captureFrame < 0) ? 1 : Math.Max(1, Math.Min(8, frameCount - captureFrame)));
			captureFrame = frameCount;
			int tick = ++captureTick & 0xFFFFFFF;
			for (int j = 0; j < all.Count; j++)
			{
				Src src = all[j];
				if (src.R == null || src.T == null)
				{
					src.Alive = false;
					continue;
				}
				if (src.Item && src.Root != null && src.Root.parent != src.RootParent)
				{
					Own(src);
				}
				if (!src.Item && !src.NearLast && (j + tick) % stagger != 0)
				{
					continue;
				}
				bool hidden = !src.R.enabled;
				if ((hidden && (src.Smr != null || !shielded.Contains(src.R))) || !src.R.gameObject.activeInHierarchy)
				{
					src.NearLast = false;
					continue;
				}
				Data d = src.D;
				Bounds rb;
				if (src.Smr == null)
				{
					rb = hidden ? MeshBounds(src) : src.R.bounds;
				}
				else if (!SkinBounds(src, d, out rb))
				{
					src.NearLast = false;
					continue;
				}
				bool flag = false;
				for (int k = 0; k < reach.Count; k++)
				{
					if (flag)
					{
						break;
					}
					flag = reach[k].Intersects(rb);
				}
				src.NearLast = flag;
				if (!flag)
				{
					continue;
				}
				num3++;
				d.LastUse = frameCount;
				if (d.State == 0)
				{
					d.Scale = Math.Max(d.Scale, ScaleOf(src.T));
					if (!toRead.Contains(d))
					{
						toRead.Add(d);
					}
					continue;
				}
				if (d.Remerge == 3)
				{
					Swap(d);
				}
				if (d.State == 2 && d.Remerge == 0 && d.Rigid != null && d.Rigid.Merged > 0)
				{
					float num4 = ScaleOf(src.T);
					if (num4 > d.Scale * 1.25f)
					{
						d.Scale = num4;
						d.Remerge = 1;
						if (!toRead.Contains(d))
						{
							toRead.Add(d);
						}
					}
				}
				if (d.State == 2 && Place(src, d, frameCount))
				{
					SbObjectFrame.Item item = sbObjectFrame.Next();
					item.Owner = src.Owner;
					item.OwnOk = src.OwnOk;
					item.Id = src.Id;
					item.InvDt = invDt;
					Vector3 min = rb.min;
					Vector3 max = rb.max;
					float num5 = 0.005f * u;
					item.Lo = new SbV3(min.x - num5, min.y - num5, min.z - num5);
					item.Hi = new SbV3(max.x + num5, max.y + num5, max.z + num5);
					if (d.Rigid != null)
					{
						item.Mesh = d.Rigid;
						item.Body = null;
						Copy(src.M, ref item.M);
						Copy(src.Mp, ref item.Mp);
					}
					else
					{
						item.Mesh = null;
						item.Body = ((src.Flip && d.Flipped != null) ? d.Flipped : d.Body);
						Copy(src.BM, ref item.M);
						Copy(src.BMp, ref item.Mp);
					}
				}
			}
			// The colliders (ScanColliders), placed by their transforms.
			for (int j = 0; j < cols.Count; j++)
			{
				Col col = cols[j];
				DynamicBoneCollider db = col.Db;
				if (db == null || col.T == null || col.Mesh == null)
				{
					col.Alive = false;
					continue;
				}
				if (!db.enabled || !db.gameObject.activeInHierarchy)
				{
					col.Seen = -10;
					continue;
				}
				Matrix4x4 cm = col.T.localToWorldMatrix;
				Bounds cb = Box(cm, col.Mesh.Lo, col.Mesh.Hi);
				bool cnear = false;
				for (int k = 0; k < reach.Count && !cnear; k++)
				{
					cnear = reach[k].Intersects(cb);
				}
				if (!cnear)
				{
					col.Seen = -10;
					continue;
				}
				bool chad = col.Seen == frameCount - 1;
				col.Seen = frameCount;
				float[] cmp = col.Mp;
				col.Mp = col.M;
				col.M = cmp;
				Rows(cm, col.M, 0);
				if (!chad)
				{
					Array.Copy(col.M, col.Mp, 12);
				}
				SbObjectFrame.Item citem = sbObjectFrame.Next();
				citem.Owner = col.Owner;
				citem.OwnOk = col.OwnOk;
				citem.Id = col.Id;
				citem.InvDt = invDt;
				Vector3 cmin = cb.min;
				Vector3 cmax = cb.max;
				float cgrow = 0.005f * u;
				citem.Lo = new SbV3(cmin.x - cgrow, cmin.y - cgrow, cmin.z - cgrow);
				citem.Hi = new SbV3(cmax.x + cgrow, cmax.y + cgrow, cmax.z + cgrow);
				citem.Mesh = col.Mesh;
				citem.Body = null;
				Copy(col.M, ref citem.M);
				Copy(col.Mp, ref citem.Mp);
				num3++;
			}
			if (cols.RemoveAll((Col c) => !c.Alive) > 0)
			{
				colById.Clear();
				for (int j = 0; j < cols.Count; j++)
				{
					colById[cols[j].Id] = cols[j];
				}
			}
			if (all.RemoveAll((Src s) => !s.Alive) > 0)
			{
				byId.Clear();
				foreach (Src item2 in all)
				{
					byId[item2.Id] = item2;
				}
			}
			Read();
			Evict(frameCount);
			current = sbObjectFrame;
			return sbObjectFrame;
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbObjectScene.Capture", e);
			return null;
		}
		finally
		{
			CaptureMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
		}
	}

	private static void Copy(float[] src, ref float[] dst)
	{
		if (dst == null || dst.Length != src.Length)
		{
			dst = new float[src.Length];
		}
		Array.Copy(src, dst, src.Length);
	}

	private static bool BreastBounds(SbChara c, out Bounds b)
	{
		b = default(Bounds);
		bool flag = false;
		SbRegionUnit muneUnit = c.MuneUnit;
		if (muneUnit != null)
		{
			for (int i = 0; i < 2; i++)
			{
				SbBulk sbBulk = ((i == 0) ? muneUnit.Left : muneUnit.Right);
				SbVolume sbVolume = ((sbBulk != null && sbBulk.SoftMesh != null && sbBulk.SoftMesh.Shell != null) ? sbBulk.SoftMesh.Shell.Volume : null);
				SbObjectBox sbObjectBox = ((sbVolume != null) ? sbVolume.ObjectBox : null);
				if (sbObjectBox != null)
				{
					Vector3 vector = new Vector3(sbObjectBox.Lo.x, sbObjectBox.Lo.y, sbObjectBox.Lo.z);
					Vector3 vector2 = new Vector3(sbObjectBox.Hi.x, sbObjectBox.Hi.y, sbObjectBox.Hi.z);
					if (!flag)
					{
						b.SetMinMax(vector, vector2);
						flag = true;
					}
					else
					{
						b.Encapsulate(vector);
						b.Encapsulate(vector2);
					}
				}
			}
		}
		if (flag)
		{
			return true;
		}
		SkinnedMeshRenderer skinnedMeshRenderer = SbGame.BodyRenderer(c.ChaControl);
		if (skinnedMeshRenderer == null)
		{
			return false;
		}
		b = skinnedMeshRenderer.bounds;
		return true;
	}

	private static bool SkinBounds(Src s, Data d, out Bounds rb)
	{
		rb = default(Bounds);
		Transform[] bones = s.Smr.bones;
		s.Bones = bones;
		if (d.State == 2 && d.Rigid != null)
		{
			if (d.OneBone < 0)
			{
				rb = Box(s.T.localToWorldMatrix, d.Rigid.Lo, d.Rigid.Hi);
				return true;
			}
			if (bones == null || d.OneBone >= bones.Length || bones[d.OneBone] == null)
			{
				return false;
			}
			rb = Box(bones[d.OneBone].localToWorldMatrix * d.BindPoses[d.OneBone], d.Rigid.Lo, d.Rigid.Hi);
			return true;
		}
		if (d.State == 2 && d.Body != null)
		{
			int num = d.BindPoses.Length;
			if (bones == null || bones.Length < num)
			{
				return false;
			}
			bool flag = false;
			float num2 = 0f;
			float num3 = 0f;
			for (int i = 0; i < num; i++)
			{
				SbV3 sbV = d.BoneLo[i];
				SbV3 sbV2 = d.BoneHi[i];
				if (!(sbV.x > sbV2.x))
				{
					Transform transform = bones[i];
					if (transform == null)
					{
						return false;
					}
					Matrix4x4 localToWorldMatrix = transform.localToWorldMatrix;
					Bounds bounds = Box(localToWorldMatrix, sbV, sbV2);
					if (!flag)
					{
						rb = bounds;
						flag = true;
					}
					else
					{
						rb.Encapsulate(bounds);
					}
					SbV3 sbV3 = sbV2 - sbV;
					float num4 = sbV3.x * sbV3.y + sbV3.y * sbV3.z + sbV3.z * sbV3.x + 1E-12f;
					if (Det(localToWorldMatrix) * Det(d.BindPoses[i]) < 0f)
					{
						num2 += num4;
					}
					else
					{
						num3 += num4;
					}
				}
			}
			s.Flip = num2 > num3;
			return flag;
		}
		Bounds bounds2 = ((s.Mesh != null) ? s.Mesh.bounds : default(Bounds));
		SbV3 lo = new SbV3(bounds2.min.x, bounds2.min.y, bounds2.min.z);
		SbV3 hi = new SbV3(bounds2.max.x, bounds2.max.y, bounds2.max.z);
		Matrix4x4[] bind = s.Bind;
		if (bones == null || bind == null || bind.Length == 0)
		{
			rb = Box(s.T.localToWorldMatrix, lo, hi);
			return true;
		}
		bool flag2 = false;
		int num5 = Math.Min(bones.Length, bind.Length);
		for (int j = 0; j < num5; j++)
		{
			if (!(bones[j] == null))
			{
				Bounds bounds3 = Box(bones[j].localToWorldMatrix * bind[j], lo, hi);
				if (!flag2)
				{
					rb = bounds3;
					flag2 = true;
				}
				else
				{
					rb.Encapsulate(bounds3);
				}
			}
		}
		if (!flag2)
		{
			rb = s.R.bounds;
		}
		return true;
	}

	private static float Det(Matrix4x4 m)
	{
		return m.m00 * (m.m11 * m.m22 - m.m12 * m.m21) - m.m01 * (m.m10 * m.m22 - m.m12 * m.m20) + m.m02 * (m.m10 * m.m21 - m.m11 * m.m20);
	}

	private static Bounds Box(Matrix4x4 m, SbV3 lo, SbV3 hi)
	{
		Vector3 center = m.MultiplyPoint3x4(new Vector3((lo.x + hi.x) * 0.5f, (lo.y + hi.y) * 0.5f, (lo.z + hi.z) * 0.5f));
		float num = (hi.x - lo.x) * 0.5f;
		float num2 = (hi.y - lo.y) * 0.5f;
		float num3 = (hi.z - lo.z) * 0.5f;
		Vector3 vector = new Vector3(Mathf.Abs(m.m00) * num + Mathf.Abs(m.m01) * num2 + Mathf.Abs(m.m02) * num3, Mathf.Abs(m.m10) * num + Mathf.Abs(m.m11) * num2 + Mathf.Abs(m.m12) * num3, Mathf.Abs(m.m20) * num + Mathf.Abs(m.m21) * num2 + Mathf.Abs(m.m22) * num3);
		return new Bounds(center, 2f * vector);
	}

	private static bool Place(Src s, Data d, int now)
	{
		Transform[] read = s.Bones;
		s.Bones = null;
		if (d.Rigid != null)
		{
			Matrix4x4 m;
			if (s.Smr != null && d.OneBone >= 0)
			{
				Transform[] bones = read ?? s.Smr.bones;
				if (bones == null || d.OneBone >= bones.Length || bones[d.OneBone] == null)
				{
					s.Seen = -10;
					return false;
				}
				m = bones[d.OneBone].localToWorldMatrix * d.BindPoses[d.OneBone];
			}
			else
			{
				m = s.T.localToWorldMatrix;
			}
			bool num = s.Seen == now - 1;
			s.Seen = now;
			float[] mp = s.Mp;
			s.Mp = s.M;
			s.M = mp;
			Rows(m, s.M, 0);
			if (!num)
			{
				Array.Copy(s.M, s.Mp, 12);
			}
			return true;
		}
		Transform[] array = ((s.Smr != null) ? (read ?? s.Smr.bones) : null);
		int num2 = ((d.BindPoses != null) ? d.BindPoses.Length : 0);
		if (array == null || num2 == 0 || array.Length < num2)
		{
			s.Seen = -10;
			return false;
		}
		for (int i = 0; i < num2; i++)
		{
			if (d.Body.BoneUsed[i] && array[i] == null)
			{
				s.Seen = -10;
				return false;
			}
		}
		int num3;
		int num4;
		if (s.BM != null)
		{
			num3 = ((s.BM.Length != 12 * num2) ? 1 : 0);
			if (num3 == 0)
			{
				num4 = ((s.Seen == now - 1) ? 1 : 0);
				goto IL_018c;
			}
		}
		else
		{
			num3 = 1;
		}
		num4 = 0;
		goto IL_018c;
		IL_018c:
		bool flag = (byte)num4 != 0;
		s.Seen = now;
		if (num3 != 0)
		{
			s.BM = new float[12 * num2];
			s.BMp = new float[12 * num2];
		}
		float[] bMp = s.BMp;
		s.BMp = s.BM;
		s.BM = bMp;
		for (int j = 0; j < num2; j++)
		{
			if (d.Body.BoneUsed[j])
			{
				Rows(array[j].localToWorldMatrix * d.BindPoses[j], s.BM, 12 * j);
			}
		}
		if (!flag)
		{
			Array.Copy(s.BM, s.BMp, s.BM.Length);
		}
		return true;
	}

	private static void Rows(Matrix4x4 m, float[] a, int o)
	{
		a[o] = m.m00;
		a[o + 1] = m.m01;
		a[o + 2] = m.m02;
		a[o + 3] = m.m03;
		a[o + 4] = m.m10;
		a[o + 5] = m.m11;
		a[o + 6] = m.m12;
		a[o + 7] = m.m13;
		a[o + 8] = m.m20;
		a[o + 9] = m.m21;
		a[o + 10] = m.m22;
		a[o + 11] = m.m23;
	}

	private static IDictionary StudioObjects()
	{
		try
		{
			if (!studioLooked)
			{
				studioLooked = true;
				Type type = typeof(OCIItem).Assembly.GetType("Studio.Studio");
				if (type != null)
				{
					studioInstance = type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
					studioObjects = (MemberInfo)(((object)type.GetProperty("dicObjectCtrl", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) ?? ((object)type.GetField("dicObjectCtrl", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)));
				}
			}
			if (studioInstance == null || studioObjects == null)
			{
				return null;
			}
			object value = studioInstance.GetValue(null, null);
			if (value == null)
			{
				return null;
			}
			return ((studioObjects is PropertyInfo propertyInfo) ? propertyInfo.GetValue(value, null) : ((FieldInfo)studioObjects).GetValue(value)) as IDictionary;
		}
		catch
		{
			return null;
		}
	}

	private static int StudioCount()
	{
		return StudioObjects()?.Count ?? (-1);
	}

	private static void Hook()
	{
		if (!hooked)
		{
			hooked = true;
			SceneManager.sceneLoaded += delegate
			{
				dirty = true;
				colDirty = true;
			};
			SceneManager.sceneUnloaded += delegate
			{
				dirty = true;
				colDirty = true;
			};
		}
	}

	/// <summary>The Studio items' roots (an object under one is an item's,
	/// a character's own otherwise).</summary>
	private static void ItemRoots()
	{
		itemRoots.Clear();
		try
		{
			IDictionary dictionary = StudioObjects();
			if (dictionary != null)
			{
				foreach (object value in dictionary.Values)
				{
					if (value is OCIItem oCIItem && oCIItem.objectItem != null)
					{
						itemRoots.Add(oCIItem.objectItem.transform);
					}
				}
			}
		}
		catch
		{
		}
	}

	private static void Rescan()
	{
		long timestamp = Stopwatch.GetTimestamp();
		dirty = false;
		nextScan = Time.unscaledTime + RescanSec;
		if (full)
		{
			rejected.Clear();
		}
		ItemRoots();
		Camera main = Camera.main;
		int mask = ((main != null) ? main.cullingMask : (-1));
		Shielded(main);
		foreach (Src item in all)
		{
			item.Alive = false;
		}
		int unread = 0;
		int large = 0;
		MeshRenderer[] array = UnityEngine.Object.FindObjectsOfType<MeshRenderer>();
		for (int i = 0; i < array.Length; i++)
		{
			Consider(array[i], null, mask, ref unread, ref large);
		}
		SkinnedMeshRenderer[] array2 = UnityEngine.Object.FindObjectsOfType<SkinnedMeshRenderer>();
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in array2)
		{
			Consider(skinnedMeshRenderer, skinnedMeshRenderer, mask, ref unread, ref large);
		}
		all.RemoveAll((Src s) => !s.Alive);
		byId.Clear();
		foreach (Src item2 in all)
		{
			byId[item2.Id] = item2;
		}
		HashSet<long> hashSet = new HashSet<long>();
		foreach (Src item3 in all)
		{
			hashSet.Add(item3.D.Key);
		}
		List<long> list = new List<long>();
		foreach (KeyValuePair<long, Data> mesh in meshes)
		{
			if (!hashSet.Contains(mesh.Key) && mesh.Value.State != 1)
			{
				list.Add(mesh.Key);
			}
		}
		foreach (long item4 in list)
		{
			Data data = meshes[item4];
			lock (meshes)
			{
				CacheBytes -= Bytes(data);
			}
			meshes.Remove(item4);
			toRead.Remove(data);
		}
		ScanColliders();
		int count = all.Count;
		if (count != Listed || unread != Unreadable || large != TooLarge || cols.Count != ListedCols)
		{
			SbMain.LogDetail("[SoftBody] contact objects: " + count + " drawn objects around" + ((cols.Count > 0) ? (", " + cols.Count + " colliders") : "") + ((unread > 0) ? (", " + unread + " with an unreadable mesh left out") : "") + ((large > 0) ? (", " + large + " larger than " + MaxVertices + " vertices left out") : ""));
		}
		Listed = count;
		ListedCols = cols.Count;
		Unreadable = unread;
		TooLarge = large;
		ScanMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	/// <summary>Lists the renderers the camera's shield turns off and on
	/// (shielded): any component on the camera with a lstMapVanish of
	/// entries with a listRender - Studio's CameraControl.</summary>
	private static void Shielded(Camera cam)
	{
		shielded.Clear();
		if (cam == null)
		{
			return;
		}
		try
		{
			MonoBehaviour[] parts = cam.GetComponents<MonoBehaviour>();
			for (int i = 0; i < parts.Length; i++)
			{
				if (parts[i] == null)
				{
					continue;
				}
				FieldInfo field = parts[i].GetType().GetField("lstMapVanish", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				IEnumerable list = ((field != null) ? (field.GetValue(parts[i]) as IEnumerable) : null);
				if (list == null)
				{
					continue;
				}
				foreach (object entry in list)
				{
					FieldInfo lr = ((entry != null) ? entry.GetType().GetField("listRender", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null);
					IEnumerable rs = ((lr != null) ? (lr.GetValue(entry) as IEnumerable) : null);
					if (rs == null)
					{
						continue;
					}
					foreach (object o in rs)
					{
						Renderer r = o as Renderer;
						if (r != null)
						{
							shielded.Add(r);
						}
					}
				}
			}
		}
		catch (Exception)
		{
			shielded.Clear();
		}
	}

	/// <summary>A drawn object's world box from its mesh and transform, for
	/// a renderer turned off (Renderer.bounds is the drawing's).</summary>
	private static Bounds MeshBounds(Src src)
	{
		if (src.Mesh == null)
		{
			return src.R.bounds;
		}
		Bounds lb = src.Mesh.bounds;
		Matrix4x4 m = src.T.localToWorldMatrix;
		Vector3 c = m.MultiplyPoint3x4(lb.center);
		Vector3 e = lb.extents;
		Vector3 ax = m.MultiplyVector(new Vector3(e.x, 0f, 0f));
		Vector3 ay = m.MultiplyVector(new Vector3(0f, e.y, 0f));
		Vector3 az = m.MultiplyVector(new Vector3(0f, 0f, e.z));
		Vector3 h = new Vector3(Math.Abs(ax.x) + Math.Abs(ay.x) + Math.Abs(az.x), Math.Abs(ax.y) + Math.Abs(ay.y) + Math.Abs(az.y), Math.Abs(ax.z) + Math.Abs(ay.z) + Math.Abs(az.z));
		return new Bounds(c, h * 2f);
	}

	/// <summary>
	/// Studio's own helpers, not the scene's objects: anything on a camera
	/// (the camera's target mark, CameraControl's "CameraTarget", is drawn
	/// at the camera's focus - often on a breast - while the camera is
	/// moved, and hidden again; as an object it would push the flesh at
	/// every touch of the game window) and the move / turn / scale handles of a
	/// selected object (Studio.GuideObject).
	/// </summary>
	private static bool StudioHelper(Transform t)
	{
		if (!guideLooked)
		{
			guideLooked = true;
			try
			{
				guideType = typeof(OCIItem).Assembly.GetType("Studio.GuideObject");
			}
			catch
			{
				guideType = null;
			}
		}
		for (; t != null; t = t.parent)
		{
			if (t.GetComponent<Camera>() != null || (guideType != null && t.GetComponent(guideType) != null))
			{
				return true;
			}
		}
		return false;
	}

	private static void Reject(int id, Renderer r, Mesh mesh, int layer, ShadowCastingMode shadow, int mask, int why)
	{
		rejected[id] = new Rej
		{
			R = r,
			Mesh = mesh,
			Layer = layer,
			Shadow = shadow,
			Mask = mask,
			Why = why
		};
	}

	private static void Consider(Renderer r, SkinnedMeshRenderer smr, int mask, ref int unread, ref int large)
	{
		if (r == null)
		{
			return;
		}
		int instanceID = r.GetInstanceID();
		GameObject gameObject = r.gameObject;
		Mesh mesh = ((smr != null) ? smr.sharedMesh : null);
		if (smr == null)
		{
			MeshFilter component = gameObject.GetComponent<MeshFilter>();
			mesh = ((component != null) ? component.sharedMesh : null);
		}
		if (byId.TryGetValue(instanceID, out var value) && value.R == r && !full && !value.Item && value.Mesh == mesh && value.Layer == gameObject.layer && value.Shadow == r.shadowCastingMode && (mask & (1 << gameObject.layer)) != 0)
		{
			value.Alive = true;
		}
		else
		{
			int layer = gameObject.layer;
			ShadowCastingMode shadow = r.shadowCastingMode;
			if (!full && rejected.TryGetValue(instanceID, out var rj) && rj.R == r && rj.Mesh == mesh && rj.Layer == layer && rj.Shadow == shadow && rj.Mask == mask)
			{
				if (rj.Why == 1)
				{
					unread++;
				}
				else if (rj.Why == 2)
				{
					large++;
				}
				return;
			}
			if ((mask & (1 << layer)) == 0 || shadow == ShadowCastingMode.ShadowsOnly || gameObject.hideFlags != 0)
			{
				Reject(instanceID, r, mesh, layer, shadow, mask, 0);
				return;
			}
			string name = gameObject.name;
			if (name.StartsWith("IsvratJelly", StringComparison.Ordinal) || name.StartsWith("MeinaForge", StringComparison.Ordinal) || name.StartsWith("HS2Studio_SoftBody", StringComparison.Ordinal) || mesh == null)
			{
				Reject(instanceID, r, mesh, layer, shadow, mask, 0);
				return;
			}
			ChaControl componentInParent = r.GetComponentInParent<ChaControl>();
			Transform transform = null;
			Transform transform2 = ((componentInParent != null) ? componentInParent.transform : null);
			Transform transform3 = r.transform;
			bool acc = false;
			Transform slot = null;
			while (transform3 != null && transform3 != transform2)
			{
				if (itemRoots.Contains(transform3))
				{
					transform = transform3;
				}
				else if (componentInParent != null && transform3.name.StartsWith("ca_slot", StringComparison.Ordinal))
				{
					// An accessory: an object of its character's that presses the
					// other characters, never its own (Own). Its clothes and hair
					// are not objects, nor is an accessory's part that is hair or
					// hangs loose (Hangs).
					acc = true;
					transform = transform3;
					slot = transform3;
				}
				transform3 = transform3.parent;
			}
			// A character's own part (not an accessory, not an item) is left
			// out before the Studio helper walk - the scene's most renderers.
			if (componentInParent != null && transform == null)
			{
				Reject(instanceID, r, mesh, layer, shadow, mask, 0);
				return;
			}
			if (StudioHelper(r.transform))
			{
				Reject(instanceID, r, mesh, layer, shadow, mask, 0);
				return;
			}
			LODGroup componentInParent2 = r.GetComponentInParent<LODGroup>();
			if (componentInParent2 != null)
			{
				LOD[] lODs = componentInParent2.GetLODs();
				bool flag = false;
				bool flag2 = false;
				for (int i = 0; i < lODs.Length; i++)
				{
					if (lODs[i].renderers != null && Array.IndexOf(lODs[i].renderers, r) >= 0)
					{
						if (i == 0)
						{
							flag = true;
						}
						else
						{
							flag2 = true;
						}
					}
				}
				if (flag2 && !flag)
				{
					Reject(instanceID, r, mesh, layer, shadow, mask, 0);
					return;
				}
			}
			Material[] sharedMaterials = r.sharedMaterials;
			bool flag3 = false;
			int num = 0;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				Material material = sharedMaterials[j];
				if (!(material == null))
				{
					if (Effects || !Effect(material))
					{
						flag3 = true;
					}
					if (j < 31 && TwoSided(material))
					{
						num |= 1 << j;
					}
				}
			}
			if (!flag3 && sharedMaterials.Length != 0)
			{
				Reject(instanceID, r, mesh, layer, shadow, mask, 0);
				return;
			}
			if (acc && Hangs(slot, r, smr, sharedMaterials))
			{
				Reject(instanceID, r, mesh, layer, shadow, mask, 0);
				return;
			}
			if (!mesh.isReadable)
			{
				unread++;
				Reject(instanceID, r, mesh, layer, shadow, mask, 1);
				return;
			}
			if (mesh.vertexCount > MaxVertices)
			{
				large++;
				Reject(instanceID, r, mesh, layer, shadow, mask, 2);
				return;
			}
			long key = ((long)mesh.GetInstanceID() << 32) ^ (uint)(num * 2 + ((smr != null) ? 1 : 0));
			if (!meshes.TryGetValue(key, out var value2))
			{
				value2 = new Data
				{
					Mesh = mesh,
					Key = key,
					Skinned = (smr != null)
				};
				meshes[key] = value2;
			}
			if (value != null && value.R == r && value.D == value2 && value.Item == (transform != null))
			{
				value.Alive = true;
				value.Layer = gameObject.layer;
				value.Shadow = r.shadowCastingMode;
				value.Root = transform;
				value.Acc = acc;
				Own(value);
				return;
			}
			Src src = new Src
			{
				R = r,
				T = r.transform,
				Smr = smr,
				Mesh = mesh,
				Id = instanceID,
				Layer = gameObject.layer,
				Shadow = r.shadowCastingMode,
				D = value2,
				Root = transform,
				Item = (transform != null),
				Acc = acc,
				Bind = ((smr != null) ? mesh.bindposes : null)
			};
			Own(src);
			all.Add(src);
			byId[instanceID] = src;
		}
	}

	/// <summary>
	/// An accessory's part that is hair or hangs loose: hair by its shader
	/// or by the game's own mark (ChaAccessoryComponent.rendHair), and any
	/// part a DynamicBone of the accessory swings (a tie, a ribbon, a tail,
	/// an earring's drop). It gives way itself and presses nobody - no
	/// object, like a character's own hair and clothes.
	/// </summary>
	private static bool Hangs(Transform slot, Renderer r, SkinnedMeshRenderer smr, Material[] mats)
	{
		for (int i = 0; i < mats.Length; i++)
		{
			Material material = mats[i];
			if (material != null && material.shader != null && material.shader.name.IndexOf("hair", StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return true;
			}
		}
		ChaAccessoryComponent mark = slot.GetComponentInChildren<ChaAccessoryComponent>(true);
		if (mark != null && mark.rendHair != null && Array.IndexOf(mark.rendHair, r) >= 0)
		{
			return true;
		}
		DynamicBone[] swings = slot.GetComponentsInChildren<DynamicBone>(true);
		if (swings.Length == 0)
		{
			return false;
		}
		if (smr == null)
		{
			return Swung(swings, r.transform);
		}
		Transform[] bones = smr.bones;
		for (int j = 0; bones != null && j < bones.Length; j++)
		{
			if (bones[j] != null && Swung(swings, bones[j]))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>A DynamicBone of the list moves t: t is its root or hangs
	/// under it, outside what that DynamicBone leaves alone.</summary>
	private static bool Swung(DynamicBone[] swings, Transform t)
	{
		for (int i = 0; i < swings.Length; i++)
		{
			DynamicBone db = swings[i];
			if (db == null || db.m_Root == null || !t.IsChildOf(db.m_Root))
			{
				continue;
			}
			bool left = false;
			List<Transform> skip = db.m_Exclusions;
			for (int j = 0; skip != null && j < skip.Count && !left; j++)
			{
				left = skip[j] != null && t.IsChildOf(skip[j]);
			}
			if (!left)
			{
				return true;
			}
		}
		return false;
	}

	private static void Own(Src s)
	{
		s.Owner = 0;
		s.OwnOk = true;
		s.RootParent = ((s.Root != null) ? s.Root.parent : null);
		if (!(s.Root == null))
		{
			ChaControl componentInParent = s.Root.GetComponentInParent<ChaControl>();
			if (!(componentInParent == null))
			{
				s.Owner = componentInParent.GetInstanceID();
				s.OwnOk = !s.Acc && OwnAllowed(componentInParent, s.Root);
			}
		}
	}

	private static bool Effect(Material m)
	{
		try
		{
			Shader shader = m.shader;
			string text = ((shader != null) ? shader.name.ToLowerInvariant() : "");
			for (int i = 0; i < EffectWords.Length; i++)
			{
				if (text.IndexOf(EffectWords[i], StringComparison.Ordinal) >= 0)
				{
					return true;
				}
			}
			if (text == "goo" || text.EndsWith("/goo", StringComparison.Ordinal))
			{
				return true;
			}
			if (m.HasProperty("_DstBlend") && m.GetFloat("_DstBlend") == 1f && m.HasProperty("_SrcBlend") && m.GetFloat("_SrcBlend") != 0f)
			{
				return true;
			}
			if (m.HasProperty("_Color") && m.GetColor("_Color").a < 0.02f && m.GetTag("RenderType", searchFallbacks: true) == "Transparent")
			{
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool TwoSided(Material m)
	{
		try
		{
			if (m.HasProperty("_Cull"))
			{
				return m.GetFloat("_Cull") == 0f;
			}
			if (m.HasProperty("_CullMode"))
			{
				return m.GetFloat("_CullMode") == 0f;
			}
		}
		catch
		{
		}
		return false;
	}

	/// <summary>The scene's DynamicBoneColliders as objects (Objects): an
	/// item's - the game's and the mods' collider items - and an accessory's.
	/// A character's own body colliders are the contact's capsules
	/// (SbContactRig), not objects; its clothes' and hair's are left out,
	/// and so is one on an accessory's part a DynamicBone swings (Swung).
	/// Those on no character go to the bone zones too (SceneColliders).</summary>
	private static void ScanColliders()
	{
		colDirty = false;
		nextColScan = Time.unscaledTime + RescanSec;
		for (int i = 0; i < cols.Count; i++)
		{
			cols[i].Alive = false;
		}
		int sceneHash = 0;
		int sceneCount = 0;
		sceneCols.Clear();
		DynamicBoneCollider[] array = UnityEngine.Object.FindObjectsOfType<DynamicBoneCollider>();
		for (int i = 0; i < array.Length; i++)
		{
			DynamicBoneCollider db = array[i];
			if (db == null || SbGame.IsInside(db) || db.m_Radius <= 0f)
			{
				continue;
			}
			GameObject gameObject = db.gameObject;
			if (gameObject.hideFlags != 0)
			{
				continue;
			}
			string name = gameObject.name;
			if (name.StartsWith("IsvratJelly", StringComparison.Ordinal) || name.StartsWith("MeinaForge", StringComparison.Ordinal) || name.StartsWith("HS2Studio_SoftBody", StringComparison.Ordinal))
			{
				continue;
			}
			ChaControl chara = db.GetComponentInParent<ChaControl>();
			Transform root = null;
			bool acc = false;
			if (chara != null)
			{
				Transform stop = chara.transform;
				Transform slot = null;
				for (Transform t = db.transform; t != null && t != stop; t = t.parent)
				{
					if (itemRoots.Contains(t))
					{
						root = t;
					}
					else if (t.name.StartsWith("ca_slot", StringComparison.Ordinal))
					{
						acc = true;
						slot = t;
					}
				}
				if (root == null && !acc)
				{
					continue;
				}
				if (acc && Swung(slot.GetComponentsInChildren<DynamicBone>(true), db.transform))
				{
					continue;
				}
			}
			else
			{
				if (StudioHelper(db.transform))
				{
					continue;
				}
				sceneCols.Add(db);
				sceneHash = sceneHash * 31 + db.GetInstanceID();
				sceneCount++;
			}
			int id = db.GetInstanceID();
			if (!colById.TryGetValue(id, out Col col) || col.Db != db)
			{
				col = new Col
				{
					Db = db,
					T = db.transform,
					Id = id
				};
				cols.Add(col);
				colById[id] = col;
			}
			col.Alive = true;
			col.Mesh = Capsule(db);
			col.Owner = ((chara != null) ? chara.GetInstanceID() : 0);
			col.OwnOk = chara == null || (!acc && root != null && OwnAllowed(chara, root));
		}
		if (cols.RemoveAll((Col c) => !c.Alive) > 0)
		{
			colById.Clear();
			for (int i = 0; i < cols.Count; i++)
			{
				colById[cols[i].Id] = cols[i];
			}
		}
		if (sceneHash != sceneColsHash || sceneCount != sceneColsCount)
		{
			sceneColsHash = sceneHash;
			sceneColsCount = sceneCount;
			SceneColsVersion++;
		}
	}

	/// <summary>A collider's capsule as a mesh in the collider's own space
	/// (12 around, 4 rings a cap, the cylinder between), cached by shape.</summary>
	private static SbObjectMesh Capsule(DynamicBoneCollider db)
	{
		SbGame.ColliderShape(db, out var c0, out var c1, out var radius);
		CapKey key = new CapKey(radius, c0, c1);
		if (capsules.TryGetValue(key, out var mesh))
		{
			return mesh;
		}
		Vector3 axis = c1 - c0;
		float length = axis.magnitude;
		Vector3 a = ((length > 1E-06f) ? (axis / length) : Vector3.up);
		Vector3 u = Vector3.Cross(a, (Mathf.Abs(a.y) < 0.9f) ? Vector3.up : Vector3.right).normalized;
		Vector3 v = Vector3.Cross(a, u);
		int seg = 12;
		int half = 4;
		int rings = 2 * (half + 1);
		SbV3[] pts = new SbV3[rings * seg];
		SbV3[] nrm = new SbV3[rings * seg];
		for (int r = 0; r < rings; r++)
		{
			bool top = r > half;
			int step = (top ? (r - half - 1) : r);
			float lat = (top ? ((float)step * (float)Math.PI / (2f * (float)half)) : ((0f - (float)Math.PI) / 2f + (float)step * (float)Math.PI / (2f * (float)half)));
			Vector3 c = (top ? c1 : c0);
			float s = (float)Math.Sin(lat);
			float cl = (float)Math.Cos(lat);
			for (int k = 0; k < seg; k++)
			{
				float ang = (float)k * 2f * (float)Math.PI / (float)seg;
				Vector3 radial = u * (float)Math.Cos(ang) + v * (float)Math.Sin(ang);
				Vector3 n = a * s + radial * cl;
				Vector3 p = c + n * radius;
				int i = r * seg + k;
				pts[i] = new SbV3(p.x, p.y, p.z);
				nrm[i] = new SbV3(n.x, n.y, n.z);
			}
		}
		int[] tri = new int[(rings - 1) * seg * 6];
		int t = 0;
		for (int r = 0; r + 1 < rings; r++)
		{
			for (int k = 0; k < seg; k++)
			{
				int k2 = (k + 1) % seg;
				int p00 = r * seg + k;
				int p01 = r * seg + k2;
				int p10 = (r + 1) * seg + k;
				int p11 = (r + 1) * seg + k2;
				tri[t++] = p00;
				tri[t++] = p01;
				tri[t++] = p10;
				tri[t++] = p01;
				tri[t++] = p11;
				tri[t++] = p10;
			}
		}
		mesh = SbObjectMesh.Build(pts, nrm, tri, null);
		if (capsules.Count > 512)
		{
			capsules.Clear();
		}
		capsules[key] = mesh;
		return mesh;
	}

	/// <summary>The scene's colliders on no character (the items'), for the
	/// bone zones' contact: the bone engine presses them as another
	/// character's. Scanned with the objects, or on their own every
	/// RescanSec when no mesh zone asks for objects. Main thread.</summary>
	internal static List<DynamicBoneCollider> SceneColliders()
	{
		Hook();
		if (colDirty || Time.unscaledTime >= nextColScan)
		{
			try
			{
				ItemRoots();
				ScanColliders();
			}
			catch (Exception e)
			{
				SbMain.LogThrottledException("SbObjectScene.SceneColliders", e);
			}
		}
		return sceneCols;
	}

	private static bool OwnAllowed(ChaControl chara, Transform root)
	{
		SkinnedMeshRenderer skinnedMeshRenderer = SbGame.BodyRenderer(chara);
		Transform[] array = ((skinnedMeshRenderer != null) ? skinnedMeshRenderer.bones : null);
		Transform parent = root.parent;
		while (parent != null && parent != chara.transform)
		{
			if (array != null && Array.IndexOf(array, parent) >= 0)
			{
				SbContactPart sbContactPart = SbContactSurfaceRig.PartOf(parent.name);
				if (sbContactPart != 0 && sbContactPart != SbContactPart.Arm && sbContactPart != SbContactPart.Thigh && sbContactPart != SbContactPart.Calf)
				{
					return sbContactPart == SbContactPart.Foot;
				}
				return true;
			}
			parent = parent.parent;
		}
		return true;
	}

	private static void Read()
	{
		if (toRead.Count == 0)
		{
			LoadMs = 0f;
			return;
		}
		long timestamp = Stopwatch.GetTimestamp();
		double num = (double)(LoadBudgetMs * (float)Stopwatch.Frequency) / 1000.0;
		int i;
		for (i = 0; i < toRead.Count && (i <= 0 || !((double)(Stopwatch.GetTimestamp() - timestamp) > num)); i++)
		{
			if (Thread.VolatileRead(ref inFlight) >= MaxBuilds)
			{
				break;
			}
			Data data = toRead[i];
			try
			{
				bool flag = data.State == 2 && data.Remerge == 1;
				if (data.State != 0 && !flag)
				{
					continue;
				}
				Mesh mesh = data.Mesh;
				if (mesh == null)
				{
					if (flag)
					{
						data.Remerge = 0;
						continue;
					}
					data.State = -1;
					continue;
				}
				data.V = mesh.vertices;
				data.N = mesh.normals;
				data.Subs.Clear();
				data.SubBoth.Clear();
				int num2 = (int)((uint)(data.Key & 0xFFFFFFFFu) >> 1);
				for (int j = 0; j < mesh.subMeshCount; j++)
				{
					if (mesh.GetTopology(j) == MeshTopology.Triangles)
					{
						data.Subs.Add(mesh.GetTriangles(j));
						data.SubBoth.Add(j < 31 && (num2 & (1 << j)) != 0);
					}
				}
				if (data.Skinned)
				{
					data.W = mesh.boneWeights;
					data.BindPoses = mesh.bindposes;
				}
				mergeUnits = SbUnits.U;
				if (flag)
				{
					data.Remerge = 2;
				}
				else
				{
					data.State = 1;
				}
				Interlocked.Increment(ref inFlight);
				Data dd = data;
				ThreadPool.QueueUserWorkItem(delegate
				{
					Build(dd);
				});
			}
			catch (Exception ex)
			{
				data.State = -1;
			}
		}
		toRead.RemoveRange(0, i);
		LoadMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private static float ScaleOf(Transform t)
	{
		if (t == null)
		{
			return 1f;
		}
		Vector3 lossyScale = t.lossyScale;
		float num = Math.Max(Math.Abs(lossyScale.x), Math.Max(Math.Abs(lossyScale.y), Math.Abs(lossyScale.z)));
		if (!(num > 1E-09f) || float.IsInfinity(num))
		{
			return 1f;
		}
		return num;
	}

	private static void Swap(Data d)
	{
		if (d.Remerge != 3)
		{
			return;
		}
		SbObjectMesh next = d.Next;
		d.Next = null;
		d.Remerge = 0;
		if (next == null || d.State != 2)
		{
			return;
		}
		long num = Bytes(d);
		d.Rigid = next;
		lock (meshes)
		{
			CacheBytes += Bytes(d) - num;
		}
	}

	private static void Build(Data d)
	{
		bool flag = d.Remerge == 2;
		try
		{
			int num = d.V.Length;
			SbV3[] array = new SbV3[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = new SbV3(d.V[i].x, d.V[i].y, d.V[i].z);
			}
			SbV3[] array2 = null;
			if (d.N != null && d.N.Length == num)
			{
				array2 = new SbV3[num];
				for (int j = 0; j < num; j++)
				{
					array2[j] = new SbV3(d.N[j].x, d.N[j].y, d.N[j].z);
				}
			}
			int num2 = 0;
			foreach (int[] sub in d.Subs)
			{
				num2 += sub.Length - sub.Length % 3;
			}
			int[] array4 = new int[num2];
			bool[] array5 = new bool[num2 / 3];
			int num3 = 0;
			for (int k = 0; k < d.Subs.Count; k++)
			{
				int[] array6 = d.Subs[k];
				int num4 = array6.Length - array6.Length % 3;
				Array.Copy(array6, 0, array4, num3, num4);
				if (d.SubBoth[k])
				{
					for (int l = num3 / 3; l < (num3 + num4) / 3; l++)
					{
						array5[l] = true;
					}
				}
				num3 += num4;
			}
			bool flag2 = d.Skinned && d.BindPoses != null && d.BindPoses.Length != 0 && d.W != null && d.W.Length == num;
			int num5 = -1;
			if (flag2)
			{
				int num6 = -2;
				for (int m = 0; m < num; m++)
				{
					if (num6 == -3)
					{
						break;
					}
					BoneWeight boneWeight = d.W[m];
					if (boneWeight.weight0 > 0f)
					{
						if (num6 == -2)
						{
							num6 = boneWeight.boneIndex0;
						}
						else if (num6 != boneWeight.boneIndex0)
						{
							num6 = -3;
						}
					}
					if ((boneWeight.weight1 > 0f && boneWeight.boneIndex1 != num6) || (boneWeight.weight2 > 0f && boneWeight.boneIndex2 != num6) || (boneWeight.weight3 > 0f && boneWeight.boneIndex3 != num6))
					{
						num6 = -3;
					}
				}
				num5 = ((num6 >= 0 && num6 < d.BindPoses.Length) ? num6 : (-1));
			}
			float merge = ((!flag2 && d.Scale > 1E-09f) ? (SbObjectMesh.MergeMm * 0.001f * mergeUnits / d.Scale) : 0f);
			if (flag)
			{
				SbObjectMesh next = SbObjectMesh.Build(array, array2, array4, array5, merge);
				d.V = null;
				d.N = null;
				d.Subs = new List<int[]>();
				d.SubBoth = new List<bool>();
				d.W = null;
				d.Next = next;
				d.Remerge = 3;
				return;
			}
			if (!flag2 || num5 >= 0)
			{
				d.OneBone = num5;
				d.Rigid = SbObjectMesh.Build(array, array2, array4, array5, merge);
			}
			else
			{
				d.Body = BuildBody(array, array4, d.W, d.BindPoses);
				d.Body.Bound = SbSkinBound.Of(d.Body);
				BoneBoxes(d, array);
				d.Flipped = Turned(d.Body, d.BindPoses.Length);
			}
			d.V = null;
			d.N = null;
			d.Subs = new List<int[]>();
			d.SubBoth = new List<bool>();
			d.W = null;
			lock (meshes)
			{
				CacheBytes += Size(d);
			}
			d.State = 2;
		}
		catch (Exception ex)
		{
			if (flag)
			{
				d.Next = null;
				d.Remerge = 0;
				return;
			}
			d.State = -1;
			lock (meshes)
			{
			}
		}
		finally
		{
			Interlocked.Decrement(ref inFlight);
		}
	}

	private static SbSurfaceBody BuildBody(SbV3[] v, int[] tri, BoneWeight[] w, Matrix4x4[] bind)
	{
		int num = v.Length;
		int num2 = bind.Length;
		SbSurfaceBody sbSurfaceBody = new SbSurfaceBody
		{
			Count = num,
			Bind = v,
			Part = new byte[num],
			Bi = new int[4 * num],
			Bw = new float[4 * num],
			Main = new int[num],
			Hand = new float[num],
			Pure = new bool[num]
		};
		for (int i = 0; i < num; i++)
		{
			BoneWeight boneWeight = w[i];
			sbSurfaceBody.Part[i] = 11;
			sbSurfaceBody.Pure[i] = true;
			float num3 = -1f;
			int num4 = 0;
			for (int j = 0; j < 4; j++)
			{
				int num5 = j switch
				{
					2 => boneWeight.boneIndex2, 
					1 => boneWeight.boneIndex1, 
					0 => boneWeight.boneIndex0, 
					_ => boneWeight.boneIndex3, 
				};
				float num6 = j switch
				{
					2 => boneWeight.weight2, 
					1 => boneWeight.weight1, 
					0 => boneWeight.weight0, 
					_ => boneWeight.weight3, 
				};
				bool flag = num6 > 0f && num5 >= 0 && num5 < num2;
				sbSurfaceBody.Bi[4 * i + j] = (flag ? num5 : 0);
				sbSurfaceBody.Bw[4 * i + j] = (flag ? num6 : 0f);
				if (flag && num6 > num3)
				{
					num3 = num6;
					num4 = num5;
				}
			}
			sbSurfaceBody.Main[i] = num4;
		}
		List<int> list = new List<int>(tri.Length);
		for (int k = 0; k + 2 < tri.Length; k += 3)
		{
			int num7 = tri[k];
			int num8 = tri[k + 1];
			int num9 = tri[k + 2];
			if (num7 >= 0 && num8 >= 0 && num9 >= 0 && num7 < num && num8 < num && num9 < num && num7 != num8 && num8 != num9 && num7 != num9)
			{
				list.Add(num7);
				list.Add(num8);
				list.Add(num9);
			}
		}
		int[] array = list.ToArray();
		bool[] array2 = SbObjectMesh.SecondOfPairs(v, array, sbSurfaceBody.Bi, sbSurfaceBody.Bw);
		List<int> list2 = new List<int>(array.Length);
		for (int l = 0; l < array2.Length; l++)
		{
			if (!array2[l])
			{
				list2.Add(array[3 * l]);
				list2.Add(array[3 * l + 1]);
				list2.Add(array[3 * l + 2]);
			}
		}
		sbSurfaceBody.Tri = list2.ToArray();
		sbSurfaceBody.Index(num2);
		return sbSurfaceBody;
	}

	private static void BoneBoxes(Data d, SbV3[] v)
	{
		SbSurfaceBody body = d.Body;
		int num = d.BindPoses.Length;
		d.BoneLo = new SbV3[num];
		d.BoneHi = new SbV3[num];
		for (int i = 0; i < num; i++)
		{
			d.BoneLo[i] = new SbV3(float.MaxValue, float.MaxValue, float.MaxValue);
			d.BoneHi[i] = new SbV3(float.MinValue, float.MinValue, float.MinValue);
		}
		for (int j = 0; j < body.Count; j++)
		{
			for (int k = 0; k < 4; k++)
			{
				float num2 = body.Bw[4 * j + k];
				int num3 = body.Bi[4 * j + k];
				if (!(num2 <= 0f) && num3 >= 0 && num3 < num)
				{
					Matrix4x4 matrix4x = d.BindPoses[num3];
					SbV3 sbV = v[j];
					float val = matrix4x.m00 * sbV.x + matrix4x.m01 * sbV.y + matrix4x.m02 * sbV.z + matrix4x.m03;
					float val2 = matrix4x.m10 * sbV.x + matrix4x.m11 * sbV.y + matrix4x.m12 * sbV.z + matrix4x.m13;
					float val3 = matrix4x.m20 * sbV.x + matrix4x.m21 * sbV.y + matrix4x.m22 * sbV.z + matrix4x.m23;
					SbV3 sbV2 = d.BoneLo[num3];
					SbV3 sbV3 = d.BoneHi[num3];
					d.BoneLo[num3] = new SbV3(Math.Min(sbV2.x, val), Math.Min(sbV2.y, val2), Math.Min(sbV2.z, val3));
					d.BoneHi[num3] = new SbV3(Math.Max(sbV3.x, val), Math.Max(sbV3.y, val2), Math.Max(sbV3.z, val3));
				}
			}
		}
	}

	private static SbSurfaceBody Turned(SbSurfaceBody s, int bones)
	{
		SbSurfaceBody sbSurfaceBody = new SbSurfaceBody
		{
			Count = s.Count,
			Bind = s.Bind,
			Part = s.Part,
			Bi = s.Bi,
			Bw = s.Bw,
			Main = s.Main,
			Hand = s.Hand,
			Pure = s.Pure
		};
		int[] array = (int[])s.Tri.Clone();
		for (int i = 0; i + 2 < array.Length; i += 3)
		{
			int num = array[i + 1];
			array[i + 1] = array[i + 2];
			array[i + 2] = num;
		}
		sbSurfaceBody.Tri = array;
		sbSurfaceBody.Index(bones);
		sbSurfaceBody.BindN = s.BindN;
		sbSurfaceBody.Bound = s.Bound;
		return sbSurfaceBody;
	}

	private static void Evict(int now)
	{
		foreach (KeyValuePair<long, Data> mesh in meshes)
		{
			if (mesh.Value.Remerge == 3)
			{
				Swap(mesh.Value);
			}
		}
		if (CacheBytes <= (long)CacheMB << 20)
		{
			return;
		}
		List<long> list = new List<long>();
		foreach (KeyValuePair<long, Data> mesh2 in meshes)
		{
			Data value = mesh2.Value;
			if (value.State == 2 && value.Remerge == 0 && now - value.LastUse > EvictFrames)
			{
				list.Add(mesh2.Key);
			}
		}
		foreach (long item in list)
		{
			Data data = meshes[item];
			long num = Bytes(data);
			data.Rigid = null;
			data.Body = null;
			data.Flipped = null;
			data.State = 0;
			lock (meshes)
			{
				CacheBytes -= num;
			}
			if (CacheBytes <= (long)CacheMB << 20)
			{
				break;
			}
		}
	}

	private static long Bytes(Data d)
	{
		if (d.State == 2)
		{
			return Size(d);
		}
		return 0L;
	}

	private static long Size(Data d)
	{
		if (d.Rigid != null)
		{
			return d.Rigid.Bytes;
		}
		if (d.Body == null)
		{
			return 0L;
		}
		long num = d.Body.Count;
		long num2 = d.Body.Tri.Length / 3;
		long num3 = d.Body.BoneCount;
		return num * 66 + 2 * (num2 * 20 + num3 * 29) + num3 * 88 + ((d.Body.Bound != null) ? d.Body.Bound.Bytes : 0);
	}
}
