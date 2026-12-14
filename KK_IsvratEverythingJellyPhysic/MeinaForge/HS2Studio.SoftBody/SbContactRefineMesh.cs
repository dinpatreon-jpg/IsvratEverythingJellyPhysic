using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using MeinaForge.Compatibility;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbContactRefineMesh
{
	private struct RegionRefine
	{
		internal SbSkinRegion Region;

		internal SbRefine Rf;

		internal float EdgeM;

		internal int Levels;

		internal BoneWeight[] W;
	}

	private sealed class Job
	{
		internal volatile bool Done;

		internal string Error;

		internal double Ms;

		internal double ReadMs;

		internal int N0;

		internal int Subs;

		internal int[][] Tris;

		internal Vector3[] Base;

		internal Vector3[] Nrm;

		internal Vector4[] Tan;

		internal readonly List<Vector4>[] Uv = new List<Vector4>[4];

		internal Color32[] Col;

		internal Matrix4x4[] Bindposes;

		internal string Name;

		internal BoneWeight[] Bw;

		internal string[] ShapeName;

		internal float[][] FrameW;

		internal Vector3[][][] Dv;

		internal Vector3[][][] Dn;

		internal Vector3[][][] Dt;

		internal readonly SbV3[][] SkinPos = new SbV3[2][];

		internal readonly int[][] SkinTri = new int[2][];

		internal readonly float[] Bpm = new float[2];

		internal readonly int[][] VertIdx = new int[2][];

		internal readonly int[][] WeldOf = new int[2][];

		internal readonly bool[] Dense = new bool[2];

		internal List<Vector3> P;

		internal List<Vector3> Nn;

		internal List<Vector4> Tl;

		internal List<int>[] T;

		internal Color32[] Col2;

		internal BoneWeight[] Bw2;
	}

	internal static bool Enabled = true;

	internal static float EdgeM = 0.007f;

	internal static int Levels = 2;

	private float builtEdgeM;

	private int builtLevels;

	private static volatile RegionRefine[] registry = new RegionRefine[0];

	internal static bool ShowFine = true;

	internal static int NormalSmooth = 1;

	internal static bool SurfaceMid = true;

	internal static bool SkinExact = true;

	internal static double StatSkin;

	internal static double StatExtend;

	internal static double StatApply;

	/// <summary>Debug cost line: the fine apply's parts as moving averages
	/// (ms): touched keys collected, ring found, ring faces before the push,
	/// the push, ring normals, the turn of the drawn normals; then how many
	/// keys were touched, keys in the ring and faces in the ring.</summary>
	internal static readonly double[] FineParts = new double[9];

	private readonly long[] fineAt = new long[7];

	private void FineMark(int i)
	{
		fineAt[i] = Stopwatch.GetTimestamp();
	}

	private void FineStat(int touched, int ringK, int ringF)
	{
		double k = 1000.0 / (double)Stopwatch.Frequency;
		for (int i = 0; i < 6; i++)
		{
			FineParts[i] += 0.05 * ((double)(fineAt[i + 1] - fineAt[i]) * k - FineParts[i]);
		}
		FineParts[6] += 0.05 * ((double)touched - FineParts[6]);
		FineParts[7] += 0.05 * ((double)ringK - FineParts[7]);
		FineParts[8] += 0.05 * ((double)ringF - FineParts[8]);
	}

	internal static string FinePartsText()
	{
		double[] f = FineParts;
		return "collect " + f[0].ToString("F2") + ", ring " + f[1].ToString("F2") + ", faces " + f[2].ToString("F2") + ", push " + f[3].ToString("F2") + ", normals " + f[4].ToString("F2") + ", turn " + f[5].ToString("F2") + "; touched " + f[6].ToString("F0") + " keys, ring " + f[7].ToString("F0") + " keys / " + f[8].ToString("F0") + " faces";
	}

	private static readonly Dictionary<SkinnedMeshRenderer, SbContactRefineMesh> all = new Dictionary<SkinnedMeshRenderer, SbContactRefineMesh>();

	internal Mesh Mesh;

	internal int N0;

	internal int M;

	internal int[] ParA;

	internal int[] ParB;

	internal int[] PartOf;

	internal int[] WeldOf;

	internal readonly SbRefine[] Refine = new SbRefine[2];

	internal readonly SbSkinRegion[] Regions = new SbSkinRegion[2];

	internal string Note;

	internal BoneWeight[] NewWeight;

	private SbOriginalMeshData orig;

	private bool failed;

	private int[][] regionWeld;

	private Vector3[][] weldNormal;

	private Vector3[][] weldPos;

	private Vector3[][] weldSurf;

	private Vector3[] v;

	private Vector3[] n;

	private Vector3[] nn;

	private Vector3[] ns;

	private Vector4[] t;

	private int[] keyPart;

	private int[] keyId;

	private int[] zoneTri;

	private int[] vtStart;

	private int[] vtList;

	private float sign = 1f;

	private bool[][] kTouch;

	private bool[][] kRing;

	private Vector3[][] kAcc;

	private Vector3[][] kNrm;

	private Vector3[][] kAccB;

	private Vector3[][] kNrmB;

	private readonly List<int> ringTris = new List<int>();

	private int[][] keyStart;

	private int[][] keyList;

	private bool[] triMark;

	private readonly List<int> touchKeys = new List<int>();

	private readonly List<int> ringKeys = new List<int>();

	/// <summary>The touched keys the ring was last walked from, and the mesh
	/// (zoneTri) it was walked on (RingSame).</summary>
	private readonly List<int> ringTouchLast = new List<int>();

	private int[] ringTopoFor;

	/// <summary>Whether this write's touched keys are the last walk's, in the
	/// same order, on the same mesh: the walk would give the same ring.</summary>
	private bool RingSame()
	{
		if (ringTopoFor == null || ringTopoFor != zoneTri || ringTouchLast.Count != touchKeys.Count)
		{
			return false;
		}
		for (int i = 0; i < touchKeys.Count; i++)
		{
			if (touchKeys[i] != ringTouchLast[i])
			{
				return false;
			}
		}
		return true;
	}
    internal Vector3[] Rest;

	internal Vector3[] RestN;

	internal Vector4[] RestT;

	private bool adopted;

	private Job job;

	private int[][] origTris;

	private int[][] refTris;

	internal bool Parked;

	/// <summary>Parked because nothing has touched the breasts for a
	/// while (not because their contact is off). The refined copy then draws
	/// the original triangles and its extra vertices are not recomputed - the
	/// refinement (midpoints, fine dent, exact skin) costs 3-6 ms of the main
	/// thread per character every frame, touched or not.</summary>
	internal bool IdleParked;

	private int idleFrames;

	/// <summary>Frames without any breast contact before parking.</summary>
	internal const int IdleParkFrames = 90;

	private bool ContactNow()
	{
		for (int i = 0; i < 2; i++)
		{
			SbSkinRegion region = Regions[i];
			if (region == null)
			{
				continue;
			}
			if (region.FineShown != null)
			{
				return true;
			}
			SbShell shell = region.Shell;
			if (shell != null && (shell.ContactShown || (shell.Volume != null && shell.Volume.ContactBusy)))
			{
				return true;
			}
		}
		return false;
	}

	private ulong[] origSetHash;

	private ulong[] refSetHash;

	private Mesh parkRefused;

	private SbSkinRegion[] rebindRefused = new SbSkinRegion[2];

	private static readonly List<SkinnedMeshRenderer> deadKeys = new List<SkinnedMeshRenderer>();

	internal static float BlendDeltaCap = 1000f;

	internal int CutDeltas;

	private int[] skinStart;

	private int[] skinBone;

	private float[] skinW;

	private float[] boneM = new float[0];

	private float[] vM = new float[0];

	private float[] dlv;

	private int[] vMStamp = new int[0];

	private int vMNow;

	private int[] boneUse;

	private int boneUseNb = -1;

	private int boneFrameAt = int.MinValue;

	private bool idealOn;

	private int idPhase;

	private int idNow;

	private int[] idStamp = new int[0];

	private float[] idT = new float[0];

	private float[] idH = new float[0];

	private readonly float[] idA = new float[15];

	private readonly float[] idB = new float[15];

	private float[] fB = new float[0];

	private byte[] fOk = new byte[0];

	// The ring's faces and turns on the contact helpers (SbContactPar), the
	// result the same as in the plain order: every lazy cache a face or a turn
	// reads - a vertex's skin (VertexSkin), its ideal frame (IdealEnsure) - is
	// filled before the helpers read it (RingPrepare: the skins side by side,
	// the ideal frames level by level, parents first), every helper writes
	// only its own faces, keys and vertices, and the sums keep the triangle
	// order.
	private SbContactPar ringPar;

	/// <summary>Faces in the ring from which its work goes to the helpers.</summary>
	internal static int RingParMin = 512;

	private int[] rvStamp = new int[0];

	private int rvNow;

	private int[] rvList = new int[0];

	private int rvCount;

	private int[] idList = new int[0];

	private int idCount;

	private int[] idOrder = new int[0];

	private int[] idLvlStart = new int[0];

	private int[] idLevel = new int[0];

	private int[] idLevelFor;

	private int idLevelN0 = -1;

	private int idLevelTop;

	private bool idLevelBad;

	private float[][] laneA = new float[0][];

	private float[][] laneB = new float[0][];

	private float[] fA = new float[0];

	private byte[] fOkA = new byte[0];

	private bool turnHaveT;

	private Action<int, int, int> skinBody;

	private Action<int, int, int> idealBody;

	private Action<int, int, int> face0Body;

	private Action<int, int, int> face1Body;

	private Action<int, int, int> ringHalfBody;

	private Action<int, int, int> turnBody;
    private float[] skTk = new float[0];

	private float[] skHk = new float[0];

	private float[] skPk = new float[0];

	private readonly float[] skA = new float[15];

	private readonly float[] skB = new float[15];

	private float skCap2 = -1f;

	internal static float EdgeMOf(int detail)
	{
		if (detail < 2)
		{
			return EdgeM;
		}
		return 0.0045f;
	}

	internal static int LevelsOf(int detail)
	{
		if (detail < 2)
		{
			return Levels;
		}
		return 3;
	}

	internal static bool SolveAllOf(int detail)
	{
		return detail >= 1;
	}

	private static void Publish()
	{
		List<RegionRefine> list = new List<RegionRefine>();
		foreach (SbContactRefineMesh value in all.Values)
		{
			if (value == null || value.failed || !(value.Mesh != null) || value.job != null)
			{
				continue;
			}
			for (int i = 0; i < 2; i++)
			{
				if (value.Regions[i] != null && value.Refine[i] != null)
				{
					list.Add(new RegionRefine
					{
						Region = value.Regions[i],
						Rf = value.Refine[i],
						EdgeM = value.builtEdgeM,
						Levels = value.builtLevels,
						W = value.WeightsOf(i)
					});
				}
			}
		}
		registry = list.ToArray();
	}

	private BoneWeight[] WeightsOf(int part)
	{
		SbRefine sbRefine = Refine[part];
		if (NewWeight == null || sbRefine == null || PartOf == null || WeldOf == null)
		{
			return null;
		}
		BoneWeight[] array = new BoneWeight[sbRefine.N - sbRefine.N0];
		bool[] array2 = new bool[array.Length];
		for (int i = 0; i < M && i < NewWeight.Length; i++)
		{
			if (PartOf[i] == part)
			{
				int num = WeldOf[i] - sbRefine.N0;
				if (num >= 0 && num < array.Length && !array2[num])
				{
					array[num] = NewWeight[i];
					array2[num] = true;
				}
			}
		}
		return array;
	}

	internal static BoneWeight[] RefineWeightsOf(SbSkinRegion g)
	{
		RegionRefine[] array = registry;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Region == g)
			{
				return array[i].W;
			}
		}
		return null;
	}

	internal static SbRefine RefineOf(SbSkinRegion g, out float edgeM, out int levels)
	{
		RegionRefine[] array = registry;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i].Region == g)
			{
				edgeM = array[i].EdgeM;
				levels = array[i].Levels;
				return array[i].Rf;
			}
		}
		edgeM = 0f;
		levels = 0;
		return null;
	}

	internal static SbContactRefineMesh Of(SkinnedMeshRenderer smr)
	{
		if (!(smr != null) || !all.TryGetValue(smr, out var value) || value == null || value.failed || !(value.Mesh != null))
		{
			return null;
		}
		return value;
	}

	internal static void Ensure(SbChara ch)
	{
		if (ch == null || ch.BodySmr == null)
		{
			return;
		}
		PruneDead();
		SkinnedMeshRenderer bodySmr = ch.BodySmr;
		all.TryGetValue(bodySmr, out var value);
		int detail = ((ch.Mune != null) ? ch.Mune.ContactPar.FineDetail : 0);
		float num = EdgeMOf(detail);
		int num2 = LevelsOf(detail);
		SbOriginalMeshData original = SbSoft.GetOriginal(bodySmr);
		if (!Enabled || original == null)
		{
			if (value != null)
			{
				if (value.Mesh != null && !value.adopted)
				{
					SbSoft.UninstallRefinedCopy(bodySmr, value.Mesh);
				}
				all.Remove(bodySmr);
				Publish();
			}
			return;
		}
		if (value != null && value.Parked && value.job == null && !value.IdleParked)
		{
			value.SetParked(bodySmr, park: false);
		}
		if (value != null && value.job == null && value.orig == original && !value.failed && value.Mesh != null && !value.adopted && (value.builtEdgeM != num || value.builtLevels != num2))
		{
			SbSoft.UninstallRefinedCopy(bodySmr, value.Mesh);
			all.Remove(bodySmr);
			Publish();
			value = null;
		}
		if (value != null && value.job == null && value.orig == original && value.failed && (value.builtEdgeM != num || value.builtLevels != num2))
		{
			all.Remove(bodySmr);
			Publish();
			value = null;
		}
		if (value != null && value.job != null)
		{
			if (!value.job.Done)
			{
				return;
			}
			Job job = value.job;
			value.job = null;
			if (value.orig != original)
			{
				all.Remove(bodySmr);
				Publish();
				return;
			}
			if (job.Error != null)
			{
				value.failed = true;
				value.Note = "build failed: " + job.Error;
			}
			else
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				try
				{
					value.Create(job);
				}
				catch (Exception ex)
				{
					value.failed = true;
					value.Note = "mesh failed: " + ex.Message;
				}
				if (!value.failed && value.Mesh != null && !SbSoft.InstallRefinedCopy(bodySmr, original, value.Mesh, value.Rest, value.RestN, value.RestT))
				{
					UnityEngine.Object.Destroy(value.Mesh);
					value.Mesh = null;
					value.failed = true;
					value.Note = "not installed (the renderer's mesh is not ours)";
				}
				if (!value.failed && value.CutDeltas > 0)
				{
					SbContactRefineMesh sbContactRefineMesh = value;
					sbContactRefineMesh.Note = sbContactRefineMesh.Note + ", " + value.CutDeltas + " blend deltas cut (a body's split shapes)";
				}
				if (!value.failed)
				{
					SbContactRefineMesh sbContactRefineMesh2 = value;
					sbContactRefineMesh2.Note = sbContactRefineMesh2.Note + ", read " + job.ReadMs.ToString("F0") + " ms, worker " + job.Ms.ToString("F0") + " ms, mesh " + stopwatch.Elapsed.TotalMilliseconds.ToString("F0") + " ms";
				}
			}
			if (value.failed || SbMain.DiagnosticLogEnabled)
			{
				SbMain.Log.LogInfo("[SoftBody] contact refine " + bodySmr.name + ": " + value.Note);
			}
			Publish();
			return;
		}
		if (value != null && value.orig == original && !value.failed && value.job == null && value.Mesh != null && ch.MuneUnit != null && SbSoft.IsRefinedCurrent(bodySmr, original))
		{
			value.Rebind(bodySmr, ch.MuneUnit.LeftRegion, ch.MuneUnit.RightRegion);
		}
		if ((value != null && value.orig == original && (value.failed || SbSoft.IsRefinedCurrent(bodySmr, original))) || (value != null && value.Mesh != null && value.N0 + value.M == original.Vertices.Length) || (value != null && value.orig == original && value.Mesh != null))
		{
			return;
		}
		SbRegionUnit muneUnit = ch.MuneUnit;
		if (muneUnit == null)
		{
			return;
		}
		SbSkinRegion leftRegion = muneUnit.LeftRegion;
		SbSkinRegion rightRegion = muneUnit.RightRegion;
		if (leftRegion == null || rightRegion == null || leftRegion.ContactSkin == null || rightRegion.ContactSkin == null || leftRegion.ContactWeldOf == null || rightRegion.ContactWeldOf == null || (SbContactProxy.Dense(leftRegion.ContactSkin) && SbContactProxy.Dense(rightRegion.ContactSkin)))
		{
			return;
		}
		Mesh sharedOriginalRef = original.SharedOriginalRef;
		if (sharedOriginalRef == null || !sharedOriginalRef.isReadable)
		{
			return;
		}
		if (value != null && value.Mesh != null && !value.adopted && bodySmr.sharedMesh != value.Mesh && !SbStudioSoftBody.Keep(bodySmr, value.Mesh, sharedOriginalRef))
		{
			UnityEngine.Object.Destroy(value.Mesh);
		}
		value = new SbContactRefineMesh
		{
			orig = original,
			builtEdgeM = num,
			builtLevels = num2
		};
		all[bodySmr] = value;
		Publish();
		Job i;
		try
		{
			i = value.Read(sharedOriginalRef, original, leftRegion, rightRegion);
		}
		catch (Exception ex2)
		{
			value.failed = true;
			value.Note = "read failed: " + ex2.Message;
			SbMain.Log.LogInfo("[SoftBody] contact refine " + bodySmr.name + ": " + value.Note);
			return;
		}
		value.job = i;
		SbContactRefineMesh rr = value;
		ThreadPool.QueueUserWorkItem(delegate
		{
			Stopwatch stopwatch2 = Stopwatch.StartNew();
			try
			{
				rr.Compute(i);
			}
			catch (Exception ex3)
			{
				i.Error = ex3.Message;
			}
			finally
			{
				i.Ms = stopwatch2.Elapsed.TotalMilliseconds;
				i.Done = true;
			}
		});
	}

	internal static void Adopted(SkinnedMeshRenderer smr, Mesh clone, bool parked)
	{
		SbContactRefineMesh sbContactRefineMesh = Of(smr);
		if (sbContactRefineMesh != null)
		{
			sbContactRefineMesh.Mesh = clone;
			sbContactRefineMesh.adopted = true;
			sbContactRefineMesh.Parked = parked;
		}
	}

	private void Rebind(SkinnedMeshRenderer smr, SbSkinRegion A, SbSkinRegion B)
	{
		bool flag = false;
		for (int i = 0; i < 2; i++)
		{
			SbSkinRegion sbSkinRegion = ((i == 0) ? A : B);
			SbSkinRegion sbSkinRegion2 = Regions[i];
			if (sbSkinRegion != null && sbSkinRegion != sbSkinRegion2 && sbSkinRegion != rebindRefused[i] && sbSkinRegion.ContactSkin != null && sbSkinRegion.ContactWeldOf != null)
			{
				if (sbSkinRegion2 == null || !SameSkin(sbSkinRegion2, sbSkinRegion, Refine[i]))
				{
					rebindRefused[i] = sbSkinRegion;
					SbMain.LogDetail("[SoftBody] contact refine " + smr.name + ": the " + ((i == 0) ? "left" : "right") + " breast's region was built again over another skin - its refinement left as it is until the next load");
				}
				else
				{
					Regions[i] = sbSkinRegion;
					flag = true;
				}
			}
		}
		if (flag)
		{
			Publish();
			SbMain.LogDetail("[SoftBody] contact refine " + smr.name + ": the breast's regions were built again - the refinement goes on over them");
		}
	}

	private static bool SameSkin(SbSkinRegion a, SbSkinRegion b, SbRefine rf)
	{
		SbContactSkin contactSkin = a.ContactSkin;
		SbContactSkin contactSkin2 = b.ContactSkin;
		if (contactSkin == null || contactSkin2 == null || contactSkin.Count != contactSkin2.Count || (rf != null && rf.N0 != contactSkin2.Count))
		{
			return false;
		}
		if (!Same(a.VertIdx, b.VertIdx) || !Same(a.ContactWeldOf, b.ContactWeldOf) || !Same(contactSkin.Tri, contactSkin2.Tri))
		{
			return false;
		}
		if (contactSkin.Pos == null || contactSkin2.Pos == null || contactSkin.Pos.Length != contactSkin2.Pos.Length)
		{
			return false;
		}
		for (int i = 0; i < contactSkin.Pos.Length; i++)
		{
			if (contactSkin.Pos[i].x != contactSkin2.Pos[i].x || contactSkin.Pos[i].y != contactSkin2.Pos[i].y || contactSkin.Pos[i].z != contactSkin2.Pos[i].z)
			{
				return false;
			}
		}
		return true;
	}

	private static bool Same(int[] a, int[] b)
	{
		if (a == null || b == null || a.Length != b.Length)
		{
			return false;
		}
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != b[i])
			{
				return false;
			}
		}
		return true;
	}

	internal static void Release(SbChara ch)
	{
		if (ch == null || ch.BodySmr == null)
		{
			return;
		}
		PruneDead();
		SkinnedMeshRenderer bodySmr = ch.BodySmr;
		if (!all.TryGetValue(bodySmr, out var value) || value == null || value.job != null || value.failed || value.Mesh == null || bodySmr.sharedMesh != value.Mesh)
		{
			return;
		}
		if (value.adopted)
		{
			value.IdleParked = false;
			if (value.Parked || value.SetParked(bodySmr, park: true))
			{
				value.ClearFine();
			}
		}
		else
		{
			SbSoft.UninstallRefinedCopy(bodySmr, value.Mesh);
			value.ClearFine();
			all.Remove(bodySmr);
			Publish();
			SbMain.LogDetail("[SoftBody] contact refine " + bodySmr.name + ": the breast's contact is off - the refined copy taken off, the original mesh back");
		}
	}

	private void ClearFine()
	{
		for (int i = 0; i < 2; i++)
		{
			SbSkinRegion sbSkinRegion = Regions[i];
			if (sbSkinRegion != null)
			{
				sbSkinRegion.FineShown = null;
			}
		}
	}

	private static ulong[] SetHashes(int[][] lists)
	{
		ulong[] array = new ulong[lists.Length];
		for (int i = 0; i < lists.Length; i++)
		{
			array[i] = SbSoft.TriSetHash(lists[i]);
		}
		return array;
	}

	internal static void ParkAdopted(SkinnedMeshRenderer smr)
	{
		SbContactRefineMesh sbContactRefineMesh = Of(smr);
		if (sbContactRefineMesh != null && sbContactRefineMesh.adopted && sbContactRefineMesh.job == null)
		{
			sbContactRefineMesh.SetParked(smr, park: true);
		}
	}

	private bool SetParked(SkinnedMeshRenderer smr, bool park)
	{
		Mesh mesh = Mesh;
		int[][] array = (park ? origTris : refTris);
		int[][] array2 = (park ? refTris : origTris);
		if (Parked == park || mesh == null || smr == null || array == null || array2 == null || smr.sharedMesh != mesh || mesh == parkRefused || mesh.subMeshCount != array.Length)
		{
			return false;
		}
		if (origSetHash == null)
		{
			origSetHash = SetHashes(origTris);
			refSetHash = SetHashes(refTris);
		}
		ulong[] array3 = (park ? refSetHash : origSetHash);
		int num = array.Length;
		int[][] array4 = new int[num][];
		int[] array5 = new int[num];
		bool[] array6 = new bool[num];
		try
		{
			for (int i = 0; i < num; i++)
			{
				array4[i] = mesh.GetTriangles(i);
				ulong num2 = SbSoft.TriSetHash(array4[i]);
				array5[i] = -1;
				for (int j = 0; j < num; j++)
				{
					if (!array6[j] && array4[i].Length == array2[j].Length && num2 == array3[j])
					{
						array5[i] = j;
						array6[j] = true;
						break;
					}
				}
				if (array5[i] < 0)
				{
					parkRefused = mesh;
					SbMain.Log.LogInfo("[SoftBody] contact refine " + smr.name + ": the adopted clone (" + mesh.name + ")'s sub-mesh " + i + " is none of ours - not " + (park ? "parked" : "unparked"));
					return false;
				}
			}
			for (int k = 0; k < num; k++)
			{
				mesh.SetTriangles(array[array5[k]], k, calculateBounds: false);
			}
		}
		catch (Exception ex2)
		{
			try
			{
				for (int l = 0; l < num; l++)
				{
					if (array4[l] != null)
					{
						mesh.SetTriangles(array4[l], l, calculateBounds: false);
					}
				}
			}
			catch (Exception)
			{
			}
			parkRefused = mesh;
			SbMain.Log.LogInfo("[SoftBody] contact refine " + smr.name + ": " + (park ? "parking" : "unparking") + " the adopted clone failed: " + ex2.Message);
			return false;
		}
		Parked = park;
		SbSoft.NoteRefinedTriangles(smr, mesh, park);
		SbMain.LogDetail("[SoftBody] contact refine " + smr.name + ": the adopted clone (" + mesh.name + ") " + (park ? "parked - it draws the original's triangles" : "unparked - the refined triangles back"));
		return true;
	}

	internal static void Forget(SkinnedMeshRenderer smr)
	{
		if ((object)smr != null && all.TryGetValue(smr, out var value))
		{
			all.Remove(smr);
			Drop(smr, value);
			Publish();
		}
	}

	private static void Drop(SkinnedMeshRenderer smr, SbContactRefineMesh r)
	{
		if (r != null && !r.adopted && !(r.Mesh == null))
		{
			bool flag;
			try
			{
				flag = smr != null && smr.sharedMesh == r.Mesh;
			}
			catch (Exception)
			{
				flag = false;
			}
			if (!flag && !SbStudioSoftBody.Keep(smr, r.Mesh, (r.orig != null) ? r.orig.SharedOriginalRef : null))
			{
				UnityEngine.Object.Destroy(r.Mesh);
			}
		}
	}

	private static void PruneDead()
	{
		foreach (KeyValuePair<SkinnedMeshRenderer, SbContactRefineMesh> item in all)
		{
			if (item.Key == null)
			{
				deadKeys.Add(item.Key);
			}
		}
		if (deadKeys.Count == 0)
		{
			return;
		}
		for (int i = 0; i < deadKeys.Count; i++)
		{
			if (all.TryGetValue(deadKeys[i], out var value))
			{
				all.Remove(deadKeys[i]);
				Drop(null, value);
			}
		}
		deadKeys.Clear();
		Publish();
	}

	private Job Read(Mesh src, SbOriginalMeshData orig, SbSkinRegion A, SbSkinRegion B)
	{
		Stopwatch stopwatch = Stopwatch.StartNew();
		Job job = new Job();
		Regions[0] = A;
		Regions[1] = B;
		job.N0 = orig.Vertices.Length;
		job.Subs = src.subMeshCount;
		job.Name = src.name;
		job.Tris = new int[job.Subs][];
		for (int i = 0; i < job.Subs; i++)
		{
			job.Tris[i] = src.GetTriangles(i);
		}
		job.Base = orig.BaseVertices;
		job.Nrm = orig.Normals;
		job.Tan = (orig.HasTangents ? orig.Tangents : null);
		for (int j = 0; j < 4; j++)
		{
			List<Vector4> list = new List<Vector4>();
			src.GetUVs(j, list);
			if (list.Count == job.N0)
			{
				job.Uv[j] = list;
			}
		}
		Color32[] colors = src.colors32;
		if (colors != null && colors.Length == job.N0)
		{
			job.Col = colors;
		}
		job.Bindposes = src.bindposes;
		job.Bw = src.boneWeights;
		int blendShapeCount = src.blendShapeCount;
		job.ShapeName = new string[blendShapeCount];
		job.FrameW = new float[blendShapeCount][];
		job.Dv = new Vector3[blendShapeCount][][];
		job.Dn = new Vector3[blendShapeCount][][];
		job.Dt = new Vector3[blendShapeCount][][];
		for (int k = 0; k < blendShapeCount; k++)
		{
			int blendShapeFrameCount = src.GetBlendShapeFrameCount(k);
			job.ShapeName[k] = src.GetBlendShapeName(k);
			job.FrameW[k] = new float[blendShapeFrameCount];
			job.Dv[k] = new Vector3[blendShapeFrameCount][];
			job.Dn[k] = new Vector3[blendShapeFrameCount][];
			job.Dt[k] = new Vector3[blendShapeFrameCount][];
			for (int l = 0; l < blendShapeFrameCount; l++)
			{
				job.FrameW[k][l] = src.GetBlendShapeFrameWeight(k, l);
				job.Dv[k][l] = new Vector3[job.N0];
				job.Dn[k][l] = new Vector3[job.N0];
				job.Dt[k][l] = new Vector3[job.N0];
				src.GetBlendShapeFrameVertices(k, l, job.Dv[k][l], job.Dn[k][l], job.Dt[k][l]);
			}
		}
		for (int m = 0; m < 2; m++)
		{
			SbSkinRegion sbSkinRegion = Regions[m];
			SbContactSkin contactSkin = sbSkinRegion.ContactSkin;
			job.SkinPos[m] = contactSkin.Pos;
			job.SkinTri[m] = contactSkin.Tri;
			job.Bpm[m] = contactSkin.BindPerMeter;
			job.VertIdx[m] = sbSkinRegion.VertIdx;
			job.WeldOf[m] = sbSkinRegion.ContactWeldOf;
			job.Dense[m] = SbContactProxy.Dense(contactSkin);
		}
		job.ReadMs = stopwatch.Elapsed.TotalMilliseconds;
		return job;
	}

	private void Compute(Job j)
	{
		N0 = j.N0;
		int subs = j.Subs;
		Dictionary<long, int>[] splits = new Dictionary<long, int>[2];
		regionWeld = new int[2][];
		weldNormal = new Vector3[2][];
		for (int i = 0; i < 2; i++)
		{
			Refine[i] = (j.Dense[i] ? null : SbRefine.Build(j.SkinPos[i], j.SkinPos[i].Length, j.SkinTri[i], builtEdgeM * j.Bpm[i], builtLevels));
			Dictionary<long, int> dictionary = new Dictionary<long, int>();
			splits[i] = dictionary;
			SbRefine sbRefine = Refine[i];
			if (sbRefine != null)
			{
				for (int k = 0; k < sbRefine.ParA.Length; k++)
				{
					dictionary[Key(sbRefine.ParA[k], sbRefine.ParB[k])] = sbRefine.N0 + k;
				}
			}
			int[] array = new int[N0];
			for (int l = 0; l < N0; l++)
			{
				array[l] = -1;
			}
			int[] array2 = j.VertIdx[i];
			int[] array3 = j.WeldOf[i];
			for (int m = 0; m < array2.Length && m < array3.Length; m++)
			{
				int num = array2[m];
				if (num >= 0 && num < N0)
				{
					array[num] = array3[m];
				}
			}
			regionWeld[i] = array;
			weldNormal[i] = new Vector3[j.SkinPos[i].Length];
		}
		if (Refine[0] == null && Refine[1] == null)
		{
			throw new Exception("nothing to refine");
		}
		List<int>[] array4 = new List<int>[subs];
		for (int n = 0; n < subs; n++)
		{
			array4[n] = new List<int>(j.Tris[n]);
		}
		List<int> pa = new List<int>();
		List<int> pb = new List<int>();
		List<int> part = new List<int>();
		List<int> weld = new List<int>();
		List<Vector3> bp = new List<Vector3>(j.Base);
		List<Vector3> bn = new List<Vector3>(j.Nrm);
		Dictionary<long, int> mid = new Dictionary<long, int>();
		Func<int, int, int> W = (int vtx, int r) => (vtx >= N0) ? ((part[vtx - N0] != r) ? (-1) : weld[vtx - N0]) : regionWeld[r][vtx];
		Func<int, int, int> func = delegate(int a, int b)
		{
			long key = Key(a, b);
			if (mid.TryGetValue(key, out var value))
			{
				return value;
			}
			int num39 = -1;
			int item = -1;
			for (int num40 = 0; num40 < 2; num40++)
			{
				int num41 = W(a, num40);
				int num42 = W(b, num40);
				if (num41 >= 0 && num42 >= 0 && splits[num40] != null && splits[num40].TryGetValue(Key(num41, num42), out var value2))
				{
					if (num39 >= 0)
					{
						num39 = -2;
						break;
					}
					num39 = num40;
					item = value2;
				}
			}
			if (num39 < 0)
			{
				mid[key] = -1;
				return -1;
			}
			int num43 = Math.Min(a, b);
			int num44 = Math.Max(a, b);
			value = N0 + pa.Count;
			pa.Add(num43);
			pb.Add(num44);
			part.Add(num39);
			weld.Add(item);
			Vector3 vector = bn[num43];
			Vector3 vector2 = bn[num44];
			bp.Add(Mid(bp[num43], bp[num44], vector, vector2));
			Vector3 vector3 = vector + vector2;
			bn.Add((vector3.sqrMagnitude > 1E-20f) ? vector3.normalized : vector);
			mid[key] = value;
			return value;
		};
		for (int num2 = 0; num2 < builtLevels + 2; num2++)
		{
			bool flag = false;
			for (int num3 = 0; num3 < subs; num3++)
			{
				List<int> list = array4[num3];
				List<int> list2 = new List<int>(list.Count + 64);
				for (int num4 = 0; num4 + 2 < list.Count; num4 += 3)
				{
					int a2 = list[num4];
					int b2 = list[num4 + 1];
					int c = list[num4 + 2];
					int num5 = func(a2, b2);
					int num6 = func(b2, c);
					int num7 = func(c, a2);
					bool flag2 = num5 >= 0;
					bool flag3 = num6 >= 0;
					bool flag4 = num7 >= 0;
					int num8 = (flag2 ? 1 : 0) + (flag3 ? 1 : 0) + (flag4 ? 1 : 0);
					if (num8 == 0)
					{
						list2.Add(a2);
						list2.Add(b2);
						list2.Add(c);
						continue;
					}
					flag = true;
					switch (num8)
					{
					case 3:
						Add(list2, a2, num5, num7);
						Add(list2, num5, b2, num6);
						Add(list2, num7, num6, c);
						Add(list2, num5, num6, num7);
						continue;
					case 1:
						if (flag3)
						{
							Rot(ref a2, ref b2, ref c);
							num5 = num6;
						}
						else if (flag4)
						{
							Rot(ref a2, ref b2, ref c);
							Rot(ref a2, ref b2, ref c);
							num5 = num7;
						}
						Add(list2, a2, num5, c);
						Add(list2, num5, b2, c);
						continue;
					}
					if (!flag2)
					{
						Rot(ref a2, ref b2, ref c);
						int num9 = num6;
						num6 = num7;
						num5 = num9;
					}
					else if (!flag3)
					{
						Rot(ref a2, ref b2, ref c);
						Rot(ref a2, ref b2, ref c);
						int num10 = num5;
						num5 = num7;
						num6 = num10;
					}
					Add(list2, num5, b2, num6);
					if ((bp[a2] - bp[num6]).sqrMagnitude <= (bp[num5] - bp[c]).sqrMagnitude)
					{
						Add(list2, a2, num5, num6);
						Add(list2, a2, num6, c);
					}
					else
					{
						Add(list2, a2, num5, c);
						Add(list2, num5, num6, c);
					}
				}
				array4[num3] = list2;
			}
			if (!flag)
			{
				break;
			}
		}
		M = pa.Count;
		if (M == 0)
		{
			throw new Exception("no edge split");
		}
		ParA = pa.ToArray();
		ParB = pb.ToArray();
		PartOf = part.ToArray();
		WeldOf = weld.ToArray();
		int num11 = N0 + M;
		j.P = bp;
		j.Nn = bn;
		j.T = array4;
		Rest = bp.GetRange(N0, M).ToArray();
		RestN = bn.GetRange(N0, M).ToArray();
		if (j.Tan != null)
		{
			List<Vector4> list3 = new List<Vector4>(j.Tan);
			for (int num12 = 0; num12 < M; num12++)
			{
				list3.Add(MeanTangent(list3[ParA[num12]], list3[ParB[num12]]));
			}
			j.Tl = list3;
			RestT = list3.GetRange(N0, M).ToArray();
		}
		for (int num13 = 0; num13 < 4; num13++)
		{
			List<Vector4> list4 = j.Uv[num13];
			if (list4 != null)
			{
				for (int num14 = 0; num14 < M; num14++)
				{
					list4.Add((list4[ParA[num14]] + list4[ParB[num14]]) * 0.5f);
				}
			}
		}
		if (j.Col != null)
		{
			Color32[] array5 = new Color32[num11];
			Array.Copy(j.Col, array5, N0);
			for (int num15 = 0; num15 < M; num15++)
			{
				array5[N0 + num15] = Color32.Lerp(array5[ParA[num15]], array5[ParB[num15]], 0.5f);
			}
			j.Col2 = array5;
		}
		Weights(j, num11);
		for (int num16 = 0; num16 < j.ShapeName.Length; num16++)
		{
			for (int num17 = 0; num17 < j.FrameW[num16].Length; num17++)
			{
				j.Dv[num16][num17] = Extend3(j.Dv[num16][num17], num11);
				j.Dn[num16][num17] = Extend3(j.Dn[num16][num17], num11);
				j.Dt[num16][num17] = Extend3(j.Dt[num16][num17], num11);
			}
		}
		keyPart = new int[num11];
		keyId = new int[num11];
		for (int num18 = 0; num18 < N0; num18++)
		{
			keyPart[num18] = ((regionWeld[0][num18] < 0) ? ((regionWeld[1][num18] >= 0) ? 1 : (-1)) : 0);
			keyId[num18] = ((keyPart[num18] >= 0) ? regionWeld[keyPart[num18]][num18] : (-1));
		}
		for (int num19 = 0; num19 < M; num19++)
		{
			keyPart[N0 + num19] = PartOf[num19];
			keyId[N0 + num19] = WeldOf[num19];
		}
		List<int> list5 = new List<int>();
		int[] array6 = new int[num11 + 1];
		float num20 = 0f;
		for (int num21 = 0; num21 < subs; num21++)
		{
			List<int> list6 = array4[num21];
			for (int num22 = 0; num22 + 2 < list6.Count; num22 += 3)
			{
				int num23 = list6[num22];
				int num24 = list6[num22 + 1];
				int num25 = list6[num22 + 2];
				if (keyPart[num23] >= 0 || keyPart[num24] >= 0 || keyPart[num25] >= 0)
				{
					list5.Add(num23);
					list5.Add(num24);
					list5.Add(num25);
					array6[num23 + 1]++;
					array6[num24 + 1]++;
					array6[num25 + 1]++;
					num20 += Vector3.Dot(Vector3.Cross(bp[num24] - bp[num23], bp[num25] - bp[num23]), bn[num23]);
				}
			}
		}
		zoneTri = list5.ToArray();
		sign = ((!(num20 < 0f)) ? 1 : (-1));
		vtStart = new int[num11 + 1];
		for (int num26 = 0; num26 < num11; num26++)
		{
			vtStart[num26 + 1] = vtStart[num26] + array6[num26 + 1];
		}
		vtList = new int[vtStart[num11]];
		int[] array7 = new int[num11];
		for (int num27 = 0; num27 < zoneTri.Length; num27 += 3)
		{
			for (int num28 = 0; num28 < 3; num28++)
			{
				int num29 = zoneTri[num27 + num28];
				vtList[vtStart[num29] + array7[num29]++] = num27;
			}
		}
		kTouch = new bool[2][];
		kRing = new bool[2][];
		kAcc = new Vector3[2][];
		kNrm = new Vector3[2][];
		kAccB = new Vector3[2][];
		kNrmB = new Vector3[2][];
		keyStart = new int[2][];
		keyList = new int[2][];
		for (int num30 = 0; num30 < 2; num30++)
		{
			int num31 = ((Refine[num30] != null) ? Refine[num30].N : j.SkinPos[num30].Length);
			kTouch[num30] = new bool[num31];
			kRing[num30] = new bool[num31];
			kAcc[num30] = new Vector3[num31];
			kNrm[num30] = new Vector3[num31];
			kAccB[num30] = new Vector3[num31];
			kNrmB[num30] = new Vector3[num31];
			int[] array8 = new int[num31 + 1];
			for (int num32 = 0; num32 < num11; num32++)
			{
				if (keyPart[num32] == num30 && keyId[num32] >= 0 && keyId[num32] < num31)
				{
					array8[keyId[num32] + 1]++;
				}
			}
			for (int num33 = 0; num33 < num31; num33++)
			{
				array8[num33 + 1] += array8[num33];
			}
			int[] array9 = new int[array8[num31]];
			int[] array10 = new int[num31];
			for (int num34 = 0; num34 < num11; num34++)
			{
				if (keyPart[num34] == num30 && keyId[num34] >= 0 && keyId[num34] < num31)
				{
					array9[array8[keyId[num34]] + array10[keyId[num34]]++] = num34;
				}
			}
			keyStart[num30] = array8;
			keyList[num30] = array9;
		}
		triMark = new bool[zoneTri.Length / 3];
		int num35 = ((Refine[0] != null) ? Refine[0].N0 : 0);
		int num36 = ((Refine[0] != null) ? Refine[0].N : 0);
		int num37 = ((Refine[1] != null) ? Refine[1].N0 : 0);
		int num38 = ((Refine[1] != null) ? Refine[1].N : 0);
		Note = "vertices " + N0 + " + " + M + ", welded L " + num35 + " -> " + num36 + ", R " + num37 + " -> " + num38 + ", blend shapes " + j.ShapeName.Length;
	}

	private Vector3[] Extend3(Vector3[] d, int nv)
	{
		Vector3[] array = new Vector3[nv];
		Array.Copy(d, array, N0);
		for (int i = 0; i < M; i++)
		{
			array[N0 + i] = (array[ParA[i]] + array[ParB[i]]) * 0.5f;
		}
		return array;
	}

	private void Create(Job j)
	{
		if (N0 + M > 65000)
		{
			throw new Exception("over 65,000 vertices (Unity 5.6)");
		}
		Mesh mesh = new Mesh();
		mesh.name = j.Name;
		try
		{
			mesh.SetVertices(j.P);
			if (j.Nrm != null)
			{
				mesh.SetNormals(j.Nn);
			}
			if (j.Tl != null)
			{
				mesh.SetTangents(j.Tl);
			}
			for (int i = 0; i < 4; i++)
			{
				if (j.Uv[i] != null)
				{
					mesh.SetUVs(i, j.Uv[i]);
				}
			}
			if (j.Col2 != null)
			{
				mesh.colors32 = j.Col2;
			}
			mesh.bindposes = j.Bindposes;
			mesh.boneWeights = j.Bw2;
			mesh.subMeshCount = j.Subs;
			for (int k = 0; k < j.Subs; k++)
			{
				mesh.SetTriangles(j.T[k], k, calculateBounds: true);
			}
			CutDeltas = TameDeltas(j);
			for (int l = 0; l < j.ShapeName.Length; l++)
			{
				for (int m = 0; m < j.FrameW[l].Length; m++)
				{
					mesh.AddBlendShapeFrame(j.ShapeName[l], j.FrameW[l][m], j.Dv[l][m], j.Dn[l][m], j.Dt[l][m]);
				}
			}
			MfUnity.SetBounds(mesh, j.P);
			mesh.MarkDynamic();
		}
		catch
		{
			UnityEngine.Object.Destroy(mesh);
			throw;
		}
		Mesh = mesh;
		origTris = j.Tris;
		refTris = new int[j.Subs][];
		for (int n = 0; n < j.Subs; n++)
		{
			refTris[n] = j.T[n].ToArray();
		}
	}

	private static int TameDeltas(Job j)
	{
		int num = 0;
		float cap = BlendDeltaCap * BlendDeltaCap;
		for (int i = 0; i < j.ShapeName.Length; i++)
		{
			for (int k = 0; k < j.FrameW[i].Length; k++)
			{
				num += Tame(j.Dv[i][k], cap, BlendDeltaCap);
				num += Tame(j.Dn[i][k], 4f, 2f);
				num += Tame(j.Dt[i][k], 4f, 2f);
			}
		}
		return num;
	}

	private static int Tame(Vector3[] d, float cap2, float cap)
	{
		int num = 0;
		for (int i = 0; i < d.Length; i++)
		{
			float x = d[i].x;
			float y = d[i].y;
			float z = d[i].z;
			if (float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z))
			{
				d[i] = Vector3.zero;
				num++;
				continue;
			}
			double num2 = (double)x * (double)x + (double)y * (double)y + (double)z * (double)z;
			if (num2 > (double)cap2)
			{
				float num3 = (float)((double)cap / Math.Sqrt(num2));
				d[i] = new Vector3(x * num3, y * num3, z * num3);
				num++;
			}
		}
		return num;
	}

	private void Weights(Job j, int nv)
	{
		BoneWeight[] bw = j.Bw;
		BoneWeight[] array = new BoneWeight[nv];
		Array.Copy(bw, array, bw.Length);
		Dictionary<int, float> dictionary = new Dictionary<int, float>();
		for (int i = 0; i < nv - bw.Length; i++)
		{
			dictionary.Clear();
			Gather(dictionary, array[ParA[i]]);
			Gather(dictionary, array[ParB[i]]);
			List<KeyValuePair<int, float>> list = new List<KeyValuePair<int, float>>(dictionary);
			list.Sort(StrongerFirst);
			int num = Math.Min(4, list.Count);
			float num2 = 0f;
			for (int k = 0; k < num; k++)
			{
				num2 += list[k].Value;
			}
			BoneWeight boneWeight = default(BoneWeight);
			for (int l = 0; l < num; l++)
			{
				float num3 = ((num2 > 0f) ? (list[l].Value / num2) : 0f);
				int key = list[l].Key;
				switch (l)
				{
				case 0:
					boneWeight.boneIndex0 = key;
					boneWeight.weight0 = num3;
					break;
				case 1:
					boneWeight.boneIndex1 = key;
					boneWeight.weight1 = num3;
					break;
				case 2:
					boneWeight.boneIndex2 = key;
					boneWeight.weight2 = num3;
					break;
				default:
					boneWeight.boneIndex3 = key;
					boneWeight.weight3 = num3;
					break;
				}
			}
			array[bw.Length + i] = boneWeight;
		}
		j.Bw2 = array;
		BoneWeight[] array2 = new BoneWeight[nv - bw.Length];
		Array.Copy(array, bw.Length, array2, 0, array2.Length);
		NewWeight = array2;
		int[] array3 = new int[nv + 1];
		int[] array4 = new int[4 * nv];
		float[] array5 = new float[4 * nv];
		for (int m = 0; m < nv; m++)
		{
			BoneWeight boneWeight2 = array[m];
			int num4 = 4 * m;
			array3[m + 1] = num4 + 4;
			array4[num4] = boneWeight2.boneIndex0;
			array5[num4] = boneWeight2.weight0;
			array4[num4 + 1] = boneWeight2.boneIndex1;
			array5[num4 + 1] = boneWeight2.weight1;
			array4[num4 + 2] = boneWeight2.boneIndex2;
			array5[num4 + 2] = boneWeight2.weight2;
			array4[num4 + 3] = boneWeight2.boneIndex3;
			array5[num4 + 3] = boneWeight2.weight3;
		}
		skinStart = array3;
		skinBone = array4;
		skinW = array5;
	}

	private static int StrongerFirst(KeyValuePair<int, float> x, KeyValuePair<int, float> y)
	{
		int num = y.Value.CompareTo(x.Value);
		if (num == 0)
		{
			return x.Key.CompareTo(y.Key);
		}
		return num;
	}

	private static void Gather(Dictionary<int, float> acc, BoneWeight w)
	{
		Put(acc, w.boneIndex0, 0.5f * w.weight0);
		Put(acc, w.boneIndex1, 0.5f * w.weight1);
		Put(acc, w.boneIndex2, 0.5f * w.weight2);
		Put(acc, w.boneIndex3, 0.5f * w.weight3);
	}

	private static void Put(Dictionary<int, float> acc, int bi, float w)
	{
		if (!(w <= 0f))
		{
			acc.TryGetValue(bi, out var value);
			acc[bi] = value + w;
		}
	}

	internal static bool Extend(SkinnedMeshRenderer smr, SbOriginalMeshData orig, ref Vector3[] verts, ref Vector3[] norms, ref Vector4[] tans)
	{
		SbContactRefineMesh sbContactRefineMesh = Of(smr);
		if (sbContactRefineMesh == null || sbContactRefineMesh.orig != orig || verts == null || verts.Length != sbContactRefineMesh.N0)
		{
			return false;
		}
		SbSkinApplier applier = SbSkin.GetApplier(smr);
		for (int i = 0; i < 2; i++)
		{
			SbSkinRegion sbSkinRegion = sbContactRefineMesh.Regions[i];
			if (sbSkinRegion != null && sbSkinRegion.FineShown != null && (applier == null || !applier.Regions.Contains(sbSkinRegion)))
			{
				sbSkinRegion.FineShown = null;
			}
		}
		long timestamp = Stopwatch.GetTimestamp();
		int n = sbContactRefineMesh.N0;
		int num = n + sbContactRefineMesh.M;
		if (sbContactRefineMesh.v == null || sbContactRefineMesh.v.Length != num || sbContactRefineMesh.n == null || sbContactRefineMesh.nn == null || sbContactRefineMesh.t == null)
		{
			Vector3[] array = new Vector3[num];
			Vector3[] array2 = new Vector3[num];
			Vector3[] array3 = new Vector3[num];
			Vector4[] array4 = new Vector4[num];
			sbContactRefineMesh.v = array;
			sbContactRefineMesh.n = array2;
			sbContactRefineMesh.nn = array3;
			sbContactRefineMesh.t = array4;
		}
		if (sbContactRefineMesh.ns == null || sbContactRefineMesh.ns.Length != num)
		{
			sbContactRefineMesh.ns = new Vector3[num];
		}
		bool flag = norms != null && norms.Length == n;
		bool flag2 = tans != null && tans.Length == n;
		if (sbContactRefineMesh.ContactNow())
		{
			sbContactRefineMesh.idleFrames = 0;
			if (sbContactRefineMesh.IdleParked && sbContactRefineMesh.SetParked(smr, park: false))
			{
				sbContactRefineMesh.IdleParked = false;
			}
		}
		else if (!sbContactRefineMesh.Parked && sbContactRefineMesh.job == null && ++sbContactRefineMesh.idleFrames >= IdleParkFrames && sbContactRefineMesh.SetParked(smr, park: true))
		{
			sbContactRefineMesh.IdleParked = true;
		}
		if (sbContactRefineMesh.IdleParked && sbContactRefineMesh.Parked)
		{
			// Parked: only the original vertices are drawn - copy them, keep
			// the extra ones as they were.
			Array.Copy(verts, sbContactRefineMesh.v, n);
			verts = sbContactRefineMesh.v;
			if (flag)
			{
				Array.Copy(norms, sbContactRefineMesh.n, n);
				norms = sbContactRefineMesh.n;
			}
			if (flag2)
			{
				Array.Copy(tans, sbContactRefineMesh.t, n);
				tans = sbContactRefineMesh.t;
			}
			return true;
		}
		Vector3[] array5 = (flag ? norms : orig.Normals);
		bool flag4 = ShowFine;
		ExtendBase(sbContactRefineMesh, verts, norms, tans, array5, flag, flag2);
		long timestamp2 = Stopwatch.GetTimestamp();
		if (flag4)
		{
			sbContactRefineMesh.ApplyFine(flag, flag2);
		}
		long timestamp3 = Stopwatch.GetTimestamp();
		if (SkinExact && !sbContactRefineMesh.Parked)
		{
			sbContactRefineMesh.SkinMid(false, flag, flag2);
		}
		verts = sbContactRefineMesh.v;
		if (flag)
		{
			norms = sbContactRefineMesh.n;
		}
		if (flag2)
		{
			tans = sbContactRefineMesh.t;
		}
		double num2 = 1000.0 / (double)Stopwatch.Frequency;
		StatExtend += 0.05 * ((double)(timestamp3 - timestamp) * num2 - StatExtend);
		StatApply += 0.05 * ((double)(timestamp3 - timestamp2) * num2 - StatApply);
		return true;
	}

	private static void ExtendBase(SbContactRefineMesh r, Vector3[] verts, Vector3[] norms, Vector4[] tans, Vector3[] src, bool haveN, bool haveT)
	{
		int n = r.N0;
		Array.Copy(verts, r.v, n);
		if (haveN)
		{
			Array.Copy(norms, r.n, n);
		}
		if (haveT)
		{
			Array.Copy(tans, r.t, n);
		}
		for (int i = 0; i < 2; i++)
		{
			Vector3[] array = r.weldNormal[i];
			Array.Clear(array, 0, array.Length);
			SbSkinRegion sbSkinRegion = r.Regions[i];
			if (sbSkinRegion == null || sbSkinRegion.VertIdx == null)
			{
				continue;
			}
			for (int j = 0; j < sbSkinRegion.VertIdx.Length && j < sbSkinRegion.ContactWeldOf.Length; j++)
			{
				int num = sbSkinRegion.VertIdx[j];
				int num2 = sbSkinRegion.ContactWeldOf[j];
				if (num >= 0 && num < n && num2 >= 0 && num2 < array.Length)
				{
					array[num2].x += src[num].x;
					array[num2].y += src[num].y;
					array[num2].z += src[num].z;
				}
			}
			for (int k = 0; k < array.Length; k++)
			{
				float x = array[k].x;
				float y = array[k].y;
				float z = array[k].z;
				float num3 = (float)Math.Sqrt(x * x + y * y + z * z);
				if (num3 > 1E-12f)
				{
					float num4 = 1f / num3;
					array[k].x = x * num4;
					array[k].y = y * num4;
					array[k].z = z * num4;
				}
			}
			SbRefine sbRefine = r.Refine[i];
			if (!SurfaceMid || sbRefine == null || sbRefine.N0 != array.Length)
			{
				continue;
			}
			if (r.weldPos == null)
			{
				r.weldPos = new Vector3[2][];
				r.weldSurf = new Vector3[2][];
			}
			if (r.weldPos[i] == null || r.weldPos[i].Length != array.Length)
			{
				r.weldPos[i] = new Vector3[array.Length];
				r.weldSurf[i] = new Vector3[array.Length];
			}
			Vector3[] array2 = r.weldPos[i];
			Vector3[] array3 = r.weldSurf[i];
			Array.Clear(array3, 0, array3.Length);
			for (int l = 0; l < sbSkinRegion.VertIdx.Length && l < sbSkinRegion.ContactWeldOf.Length; l++)
			{
				int num5 = sbSkinRegion.VertIdx[l];
				int num6 = sbSkinRegion.ContactWeldOf[l];
				if (num5 >= 0 && num5 < n && num6 >= 0 && num6 < array2.Length)
				{
					array2[num6] = verts[num5];
				}
			}
			int[] tri = sbRefine.Tri0;
			double num7 = 0.0;
			for (int m = 0; m + 2 < tri.Length; m += 3)
			{
				int num8 = tri[m];
				int num9 = tri[m + 1];
				int num10 = tri[m + 2];
				float x2 = array2[num8].x;
				float y2 = array2[num8].y;
				float z2 = array2[num8].z;
				float num11 = array2[num9].x - x2;
				float num12 = array2[num9].y - y2;
				float num13 = array2[num9].z - z2;
				float num14 = array2[num10].x - x2;
				float num15 = array2[num10].y - y2;
				float num16 = array2[num10].z - z2;
				float num17 = num12 * num16 - num13 * num15;
				float num18 = num13 * num14 - num11 * num16;
				float num19 = num11 * num15 - num12 * num14;
				array3[num8].x += num17;
				array3[num8].y += num18;
				array3[num8].z += num19;
				array3[num9].x += num17;
				array3[num9].y += num18;
				array3[num9].z += num19;
				array3[num10].x += num17;
				array3[num10].y += num18;
				array3[num10].z += num19;
			}
			for (int num20 = 0; num20 < array3.Length; num20++)
			{
				num7 += (double)(array3[num20].x * array[num20].x + array3[num20].y * array[num20].y + array3[num20].z * array[num20].z);
			}
			float num21 = ((!(num7 < 0.0)) ? 1 : (-1));
			for (int num22 = 0; num22 < array3.Length; num22++)
			{
				float x3 = array3[num22].x;
				float y3 = array3[num22].y;
				float z3 = array3[num22].z;
				float num23 = (float)Math.Sqrt(x3 * x3 + y3 * y3 + z3 * z3);
				float num24 = array[num22].x * array[num22].x + array[num22].y * array[num22].y + array[num22].z * array[num22].z;
				if (num23 > 1E-20f && num24 > 0.5f)
				{
					float num25 = num21 / num23;
					array3[num22].x = x3 * num25;
					array3[num22].y = y3 * num25;
					array3[num22].z = z3 * num25;
				}
				else
				{
					array3[num22] = array[num22];
				}
			}
		}
		Vector3[] array4 = r.v;
		Vector3[] array5 = r.nn;
		Vector3[] array6 = r.ns;
		for (int num26 = 0; num26 < r.M; num26++)
		{
			int num27 = r.ParA[num26];
			int num28 = r.ParB[num26];
			int num29 = n + num26;
			int p = r.PartOf[num26];
			Vector3 vector = ((num27 < n) ? WeldN(r, p, num27, src) : array5[num27]);
			Vector3 drawn = ((num28 < n) ? WeldN(r, p, num28, src) : array5[num28]);
			Vector3 vector2 = ((num27 < n) ? WeldS(r, p, num27, vector) : array6[num27]);
			Vector3 vector3 = ((num28 < n) ? WeldS(r, p, num28, drawn) : array6[num28]);
			float num30 = array4[num28].x - array4[num27].x;
			float num31 = array4[num28].y - array4[num27].y;
			float num32 = array4[num28].z - array4[num27].z;
			float num33 = num30 * vector2.x + num31 * vector2.y + num32 * vector2.z;
			float num34 = num30 * vector3.x + num31 * vector3.y + num32 * vector3.z;
			array4[num29].x = (array4[num27].x + array4[num28].x) * 0.5f + (vector3.x * num34 - vector2.x * num33) * 0.125f;
			array4[num29].y = (array4[num27].y + array4[num28].y) * 0.5f + (vector3.y * num34 - vector2.y * num33) * 0.125f;
			array4[num29].z = (array4[num27].z + array4[num28].z) * 0.5f + (vector3.z * num34 - vector2.z * num33) * 0.125f;
			float num35 = vector.x + drawn.x;
			float num36 = vector.y + drawn.y;
			float num37 = vector.z + drawn.z;
			float num38 = (float)Math.Sqrt(num35 * num35 + num36 * num36 + num37 * num37);
			if (num38 > 1E-12f)
			{
				float num39 = 1f / num38;
				array5[num29].x = num35 * num39;
				array5[num29].y = num36 * num39;
				array5[num29].z = num37 * num39;
			}
			else
			{
				array5[num29] = vector;
			}
			float num40 = vector2.x + vector3.x;
			float num41 = vector2.y + vector3.y;
			float num42 = vector2.z + vector3.z;
			float num43 = (float)Math.Sqrt(num40 * num40 + num41 * num41 + num42 * num42);
			if (num43 > 1E-12f)
			{
				float num44 = 1f / num43;
				array6[num29].x = num40 * num44;
				array6[num29].y = num41 * num44;
				array6[num29].z = num42 * num44;
			}
			else
			{
				array6[num29] = vector2;
			}
			if (haveN)
			{
				r.n[num29] = array5[num29];
			}
			if (haveT)
			{
				r.t[num29] = MeanTangent(r.t[num27], r.t[num28]);
			}
		}
	}

	private void ApplyFine(bool haveN, bool haveT)
	{
		try
		{
			ApplyFineIn(haveN, haveT);
		}
		finally
		{
			if (ringPar != null)
			{
				SbContactPar.Give(ringPar);
				ringPar = null;
			}
		}
	}

	private void ApplyFineIn(bool haveN, bool haveT)
	{
		bool timed = SbMain.DiagnosticLogEnabled;
		if (timed)
		{
			FineMark(0);
		}
		_ = N0;
		touchKeys.Clear();
		idealOn = false;
		FinePush(apply: false);
		if (timed)
		{
			FineMark(1);
		}
		if (touchKeys.Count == 0)
		{
			FinePush(apply: true);
			if (timed)
			{
				fineAt[2] = (fineAt[3] = fineAt[1]);
				FineMark(4);
				fineAt[5] = (fineAt[6] = fineAt[4]);
				FineStat(0, 0, 0);
			}
			return;
		}
		bool flag = haveN && zoneTri != null && BoneFrame();
		idealOn = flag && SkinExact && !Parked && IdealPrepare();
		if (flag)
		{
			if (idealOn)
			{
				TouchDescendants();
			}
			if (RingSame())
			{
				// The same touched keys on the same mesh as the last write:
				// the same ring, marked as the walk below would mark it.
				for (int rk0 = 0; rk0 < ringKeys.Count; rk0++)
				{
					int ringKey0 = ringKeys[rk0];
					kRing[ringKey0 >> 24][ringKey0 & 0xFFFFFF] = true;
				}
				for (int rt0 = 0; rt0 < ringTris.Count; rt0++)
				{
					triMark[ringTris[rt0] / 3] = true;
				}
			}
			else
			{
				ringKeys.Clear();
				ringTris.Clear();
				foreach (int touchKey in touchKeys)
				{
					int num = touchKey >> 24;
					int num2 = touchKey & 0xFFFFFF;
					int[] array = keyStart[num];
					int[] array2 = keyList[num];
					for (int i = array[num2]; i < array[num2 + 1]; i++)
					{
						int num3 = array2[i];
						for (int j = vtStart[num3]; j < vtStart[num3 + 1]; j++)
						{
							int num4 = vtList[j];
							for (int k = 0; k < 3; k++)
							{
								int num5 = zoneTri[num4 + k];
								int num6 = keyPart[num5];
								int num7 = keyId[num5];
								if (num6 >= 0 && num7 >= 0 && num7 < kRing[num6].Length && !kRing[num6][num7])
								{
									kRing[num6][num7] = true;
									ringKeys.Add((num6 << 24) | num7);
								}
							}
						}
					}
				}
				foreach (int ringKey in ringKeys)
				{
					int num8 = ringKey >> 24;
					int num9 = ringKey & 0xFFFFFF;
					int[] array3 = keyStart[num8];
					int[] array4 = keyList[num8];
					for (int l = array3[num9]; l < array3[num9 + 1]; l++)
					{
						int num10 = array4[l];
						for (int m = vtStart[num10]; m < vtStart[num10 + 1]; m++)
						{
							int num11 = vtList[m];
							if (!triMark[num11 / 3])
							{
								triMark[num11 / 3] = true;
								ringTris.Add(num11);
							}
						}
					}
				}
				ringTouchLast.Clear();
				for (int tk = 0; tk < touchKeys.Count; tk++)
				{
					ringTouchLast.Add(touchKeys[tk]);
				}
				ringTopoFor = zoneTri;
			}
			if (timed)
			{
				FineMark(2);
			}
			ringPar = ((ringTris.Count >= RingParMin) ? SbContactPar.Take() : null);
			RingPrepare();
			RingFaces0();
		}
		if (timed)
		{
			if (!flag)
			{
				FineMark(2);
			}
			FineMark(3);
		}
		FinePush(apply: true);
		if (timed)
		{
			FineMark(4);
		}
		if (flag)
		{
			idPhase = idNow;
			RingPrepare();
			RingNormals();
			if (timed)
			{
				FineMark(5);
			}
			turnHaveT = haveT;
			if (turnBody == null)
			{
				turnBody = TurnKeys;
			}
			SbContactPar.For(ringPar, 0, ringKeys.Count, 32, turnBody);
		}
		if (timed && !flag)
		{
			FineMark(5);
		}
		foreach (int touchKey2 in touchKeys)
		{
			kTouch[touchKey2 >> 24][touchKey2 & 0xFFFFFF] = false;
		}
		idealOn = false;
		if (timed)
		{
			FineMark(6);
			FineStat(touchKeys.Count, flag ? ringKeys.Count : 0, flag ? ringTris.Count : 0);
		}
	}

	/// <summary>The drawn normals (and tangents) of ring keys a0..b0 turned
	/// from their faces before the push to after it: each key writes only its
	/// own vertices and its own ring mark.</summary>
	private void TurnKeys(int a0, int b0, int w)
	{
		bool haveT = turnHaveT;
		float num12 = 0.258819f;
		float num13 = 0.9659258f;
		for (int rk = a0; rk < b0; rk++)
		{
			int ringKey2 = ringKeys[rk];
			{
				int num14 = ringKey2 >> 24;
				int num15 = ringKey2 & 0xFFFFFF;
				kRing[num14][num15] = false;
				Vector3 vector = kNrm[num14][num15];
				Vector3 vector2 = kNrmB[num14][num15];
				if ((vector.x == 0f && vector.y == 0f && vector.z == 0f) || (vector2.x == 0f && vector2.y == 0f && vector2.z == 0f) || (vector2.x == vector.x && vector2.y == vector.y && vector2.z == vector.z))
				{
					continue;
				}
				float num16 = vector2.x * vector.x + vector2.y * vector.y + vector2.z * vector.z;
				if (num16 > 1f)
				{
					num16 = 1f;
				}
				else if (num16 < -1f)
				{
					num16 = -1f;
				}
				float num17 = vector.x;
				float num18 = vector.y;
				float num19 = vector.z;
				if (num16 < num12)
				{
					float num20 = num17 - vector2.x * num16;
					float num21 = num18 - vector2.y * num16;
					float num22 = num19 - vector2.z * num16;
					float num23 = num20 * num20 + num21 * num21 + num22 * num22;
					if (!(num23 > 1E-12f))
					{
						continue;
					}
					float num24 = num13 / (float)Math.Sqrt(num23);
					num17 = vector2.x * num12 + num20 * num24;
					num18 = vector2.y * num12 + num21 * num24;
					num19 = vector2.z * num12 + num22 * num24;
					num16 = num12;
				}
				float kx = vector2.y * num19 - vector2.z * num18;
				float ky = vector2.z * num17 - vector2.x * num19;
				float kz = vector2.x * num18 - vector2.y * num17;
				float ik = 1f / (1f + num16);
				int[] array5 = keyStart[num14];
				int[] array6 = keyList[num14];
				for (int n = array5[num15]; n < array5[num15 + 1]; n++)
				{
					int num25 = array6[n];
					VertexSkin(num25);
					if (TurnDrawn(num25, this.n[num25].x, this.n[num25].y, this.n[num25].z, kx, ky, kz, ik, out var rx, out var ry, out var rz))
					{
						this.n[num25].x = rx;
						this.n[num25].y = ry;
						this.n[num25].z = rz;
					}
					if (haveT && TurnDrawn(num25, t[num25].x, t[num25].y, t[num25].z, kx, ky, kz, ik, out rx, out ry, out rz))
					{
						t[num25].x = rx;
						t[num25].y = ry;
						t[num25].z = rz;
					}
				}
			}
		}
	}

	private bool TurnDrawn(int o, float x, float y, float z, float kx, float ky, float kz, float ik, out float rx, out float ry, out float rz)
	{
		if (idealOn && o >= N0)
		{
			IdealEnsure(o);
			float[] array = idH;
			int num = 9 * (o - N0);
			return TurnBy(array[num], array[num + 1], array[num + 2], array[num + 3], array[num + 4], array[num + 5], array[num + 6], array[num + 7], array[num + 8], x, y, z, kx, ky, kz, ik, out rx, out ry, out rz);
		}
		float[] array2 = vM;
		int num2 = 12 * o;
		return TurnBy(array2[num2], array2[num2 + 1], array2[num2 + 2], array2[num2 + 4], array2[num2 + 5], array2[num2 + 6], array2[num2 + 8], array2[num2 + 9], array2[num2 + 10], x, y, z, kx, ky, kz, ik, out rx, out ry, out rz);
	}

	private static bool TurnBy(float a0, float a1, float a2, float a4, float a5, float a6, float a8, float a9, float a10, float x, float y, float z, float kx, float ky, float kz, float ik, out float rx, out float ry, out float rz)
	{
		rx = (ry = (rz = 0f));
		float num = a0 * x + a1 * y + a2 * z;
		float num2 = a4 * x + a5 * y + a6 * z;
		float num3 = a8 * x + a9 * y + a10 * z;
		float num4 = ky * num3 - kz * num2;
		float num5 = kz * num - kx * num3;
		float num6 = kx * num2 - ky * num;
		float num7 = ky * num6 - kz * num5;
		float num8 = kz * num4 - kx * num6;
		float num9 = kx * num5 - ky * num4;
		float num10 = num + num4 + num7 * ik;
		float num11 = num2 + num5 + num8 * ik;
		float num12 = num3 + num6 + num9 * ik;
		float num13 = a5 * a10 - a6 * a9;
		float num14 = a2 * a9 - a1 * a10;
		float num15 = a1 * a6 - a2 * a5;
		float num16 = a6 * a8 - a4 * a10;
		float num17 = a0 * a10 - a2 * a8;
		float num18 = a2 * a4 - a0 * a6;
		float num19 = a4 * a9 - a5 * a8;
		float num20 = a1 * a8 - a0 * a9;
		float num21 = a0 * a5 - a1 * a4;
		float num22 = a0 * num13 + a1 * num16 + a2 * num19;
		if ((!(num22 > 1E-30f) && !(num22 < -1E-30f)) || !Fin(num22))
		{
			return false;
		}
		float num23 = num13 * num10 + num14 * num11 + num15 * num12;
		float num24 = num16 * num10 + num17 * num11 + num18 * num12;
		float num25 = num19 * num10 + num20 * num11 + num21 * num12;
		float num26 = (float)Math.Sqrt(num23 * num23 + num24 * num24 + num25 * num25);
		if (!(num26 > 1E-20f) || !Fin(num26))
		{
			return false;
		}
		float num27 = (float)((!(num22 < 0f)) ? 1 : (-1)) / num26;
		rx = num23 * num27;
		ry = num24 * num27;
		rz = num25 * num27;
		if (Fin(rx) && Fin(ry))
		{
			return Fin(rz);
		}
		return false;
	}

	private void BoneUse(int nb)
	{
		bool[] array = new bool[nb];
		List<int> list = new List<int>();
		int num = N0 + M;
		for (int i = 0; i < num && i + 1 < skinStart.Length; i++)
		{
			if (i < N0 && (regionWeld == null || ((regionWeld[0] == null || i >= regionWeld[0].Length || regionWeld[0][i] < 0) && (regionWeld[1] == null || i >= regionWeld[1].Length || regionWeld[1][i] < 0))))
			{
				continue;
			}
			for (int j = skinStart[i]; j < skinStart[i + 1]; j++)
			{
				int num2 = skinBone[j];
				if (num2 >= 0 && num2 < nb && !array[num2])
				{
					array[num2] = true;
					list.Add(num2);
				}
			}
		}
		List<int> list2 = new List<int>();
		for (int k = 0; k < M; k++)
		{
			list2.Add(ParA[k]);
			list2.Add(ParB[k]);
		}
		if (zoneTri != null)
		{
			list2.AddRange(zoneTri);
		}
		for (int l = 0; l < 2; l++)
		{
			if (Regions[l] != null && Regions[l].VertIdx != null)
			{
				list2.AddRange(Regions[l].VertIdx);
			}
		}
		foreach (int item in list2)
		{
			if (item < 0 || item + 1 >= skinStart.Length)
			{
				continue;
			}
			for (int m = skinStart[item]; m < skinStart[item + 1]; m++)
			{
				int num3 = skinBone[m];
				if (num3 >= 0 && num3 < nb && !array[num3])
				{
					array[num3] = true;
					list.Add(num3);
				}
			}
		}
		list.Sort();
		boneUse = list.ToArray();
		boneUseNb = nb;
	}

	private bool BoneFrame()
	{
		if (skinStart == null || orig == null || orig.Bones == null || orig.Bindposes == null)
		{
			return false;
		}
		int num = Math.Min(orig.Bones.Length, orig.Bindposes.Length);
		int frameCount = Time.frameCount;
		if (frameCount == boneFrameAt && boneM.Length == 12 * num && vM.Length == 12 * (N0 + M))
		{
			return true;
		}
		if (boneM.Length != 12 * num)
		{
			boneM = new float[12 * num];
		}
		if (boneUse == null || boneUseNb != num)
		{
			BoneUse(num);
		}
		int[] array = boneUse;
		foreach (int num2 in array)
		{
			Transform transform = orig.Bones[num2];
			int num3 = 12 * num2;
			if (transform == null)
			{
				for (int j = 0; j < 12; j++)
				{
					boneM[num3 + j] = 0f;
				}
				continue;
			}
			Matrix4x4 matrix4x = transform.localToWorldMatrix * orig.Bindposes[num2];
			boneM[num3] = matrix4x.m00;
			boneM[num3 + 1] = matrix4x.m01;
			boneM[num3 + 2] = matrix4x.m02;
			boneM[num3 + 3] = matrix4x.m03;
			boneM[num3 + 4] = matrix4x.m10;
			boneM[num3 + 5] = matrix4x.m11;
			boneM[num3 + 6] = matrix4x.m12;
			boneM[num3 + 7] = matrix4x.m13;
			boneM[num3 + 8] = matrix4x.m20;
			boneM[num3 + 9] = matrix4x.m21;
			boneM[num3 + 10] = matrix4x.m22;
			boneM[num3 + 11] = matrix4x.m23;
		}
		int num4 = N0 + M;
		if (vM.Length != 12 * num4 || vMStamp.Length != num4)
		{
			float[] array2 = new float[12 * num4];
			int[] array3 = new int[num4];
			vM = array2;
			vMStamp = array3;
			vMNow = 0;
		}
		if (dlv == null || dlv.Length != 3 * num4)
		{
			dlv = new float[3 * num4];
			Vector3[] baseVertices = orig.BaseVertices;
			Vector3[] vertices = orig.Vertices;
			if (baseVertices != null && vertices != null && baseVertices.Length >= N0 && vertices.Length >= N0)
			{
				for (int k = 0; k < N0; k++)
				{
					dlv[3 * k] = vertices[k].x - baseVertices[k].x;
					dlv[3 * k + 1] = vertices[k].y - baseVertices[k].y;
					dlv[3 * k + 2] = vertices[k].z - baseVertices[k].z;
				}
			}
			for (int l = 0; l < M; l++)
			{
				int num5 = ParA[l];
				int num6 = ParB[l];
				int num7 = N0 + l;
				for (int m = 0; m < 3; m++)
				{
					dlv[3 * num7 + m] = (dlv[3 * num5 + m] + dlv[3 * num6 + m]) * 0.5f;
				}
			}
		}
		if (++vMNow == int.MaxValue)
		{
			Array.Clear(vMStamp, 0, num4);
			vMNow = 1;
		}
		boneFrameAt = frameCount;
		return true;
	}

	private void VertexSkin(int x)
	{
		if (vMStamp[x] == vMNow)
		{
			return;
		}
		vMStamp[x] = vMNow;
		int num = 12 * x;
		for (int i = 0; i < 12; i++)
		{
			vM[num + i] = 0f;
		}
		for (int j = skinStart[x]; j < skinStart[x + 1]; j++)
		{
			float num2 = skinW[j];
			int num3 = skinBone[j];
			if (num2 > 0f && num3 >= 0 && num3 < boneM.Length / 12)
			{
				int num4 = 12 * num3;
				for (int k = 0; k < 12; k++)
				{
					vM[num + k] += num2 * boneM[num4 + k];
				}
			}
		}
	}

	private void FinePush(bool apply)
	{
		int n = N0;
		for (int i = 0; i < 2; i++)
		{
			SbSkinRegion sbSkinRegion = Regions[i];
			SbContactFineShown sbContactFineShown = ((sbSkinRegion != null) ? sbSkinRegion.FineShown : null);
			SbRefine sbRefine = Refine[i];
			bool[] array = kTouch[i];
			if (sbContactFineShown == null || !sbContactFineShown.Any || sbRefine == null || sbContactFineShown.N0 != sbRefine.N0 || sbContactFineShown.N != sbRefine.N)
			{
				continue;
			}
			int[] vertIdx = sbSkinRegion.VertIdx;
			_ = sbSkinRegion.ContactWeldOf;
			for (int j = 0; j < vertIdx.Length && j < sbContactFineShown.OrigOn.Length; j++)
			{
				if (!sbContactFineShown.OrigOn[j])
				{
					continue;
				}
				int num = vertIdx[j];
				if (num < 0 || num >= n)
				{
					continue;
				}
				if (apply)
				{
					float num2 = ((regionWeld[0][num] >= 0 && regionWeld[1][num] >= 0) ? 0.5f : 1f);
					v[num].x += sbContactFineShown.OrigBind[j].x * num2;
					v[num].y += sbContactFineShown.OrigBind[j].y * num2;
					v[num].z += sbContactFineShown.OrigBind[j].z * num2;
					continue;
				}
				int num3 = keyPart[num];
				int num4 = keyId[num];
				if (num3 >= 0 && num4 >= 0 && num4 < kTouch[num3].Length && !kTouch[num3][num4])
				{
					kTouch[num3][num4] = true;
					touchKeys.Add((num3 << 24) | num4);
				}
			}
			Vector3[] array2 = sbSkinRegion.FineContain;
			if (array2 != null && array2.Length != sbContactFineShown.NewBind.Length)
			{
				array2 = null;
			}
			for (int k = 0; k < M; k++)
			{
				if (PartOf[k] != i)
				{
					continue;
				}
				int num5 = WeldOf[k] - sbRefine.N0;
				if (num5 < 0 || num5 >= sbContactFineShown.NewBind.Length)
				{
					continue;
				}
				Vector3 vector = sbContactFineShown.NewBind[num5];
				if (array2 != null)
				{
					vector -= array2[num5];
				}
				if (vector.x == 0f && vector.y == 0f && vector.z == 0f)
				{
					continue;
				}
				if (apply)
				{
					v[n + k].x += vector.x;
					v[n + k].y += vector.y;
					v[n + k].z += vector.z;
					continue;
				}
				int num6 = WeldOf[k];
				if (!array[num6])
				{
					array[num6] = true;
					touchKeys.Add((i << 24) | num6);
				}
			}
		}
	}

	private void Drawn(int x, out float px, out float py, out float pz)
	{
		float[] array = vM;
		int num = 12 * x;
		float num2 = v[x].x + dlv[3 * x];
		float num3 = v[x].y + dlv[3 * x + 1];
		float num4 = v[x].z + dlv[3 * x + 2];
		px = array[num] * num2 + array[num + 1] * num3 + array[num + 2] * num4 + array[num + 3];
		py = array[num + 4] * num2 + array[num + 5] * num3 + array[num + 6] * num4 + array[num + 7];
		pz = array[num + 8] * num2 + array[num + 9] * num3 + array[num + 10] * num4 + array[num + 11];
	}

	private void TouchDescendants()
	{
		int n = N0;
		for (int i = 0; i < M; i++)
		{
			int num = n + i;
			int num2 = keyPart[num];
			int num3 = keyId[num];
			if (num2 >= 0 && num3 >= 0 && num3 < kTouch[num2].Length && !kTouch[num2][num3] && (TouchedV(ParA[i]) || TouchedV(ParB[i])))
			{
				kTouch[num2][num3] = true;
				touchKeys.Add((num2 << 24) | num3);
			}
		}
	}

	private bool TouchedV(int x)
	{
		int num = keyPart[x];
		int num2 = keyId[x];
		if (num >= 0 && num2 >= 0 && num2 < kTouch[num].Length)
		{
			return kTouch[num][num2];
		}
		return false;
	}

	private bool IdealPrepare()
	{
		int m = M;
		if (idStamp.Length != m)
		{
			idStamp = new int[m];
			idT = new float[3 * m];
			idH = new float[9 * m];
			idNow = 0;
		}
		if (idNow > 2147483643)
		{
			Array.Clear(idStamp, 0, m);
			idNow = 0;
		}
		idNow += 2;
		idPhase = idNow - 1;
		return true;
	}

	private void DrawnI(int x, out float px, out float py, out float pz)
	{
		if (idealOn && x >= N0)
		{
			IdealEnsure(x);
			int num = x - N0;
			px = idT[3 * num];
			py = idT[3 * num + 1];
			pz = idT[3 * num + 2];
		}
		else
		{
			Drawn(x, out px, out py, out pz);
		}
	}

	private void IdParent(int x, float[] o)
	{
		if (x < N0)
		{
			VertexSkin(x);
			int num = 12 * x;
			float[] array = vM;
			float num2 = v[x].x + dlv[3 * x];
			float num3 = v[x].y + dlv[3 * x + 1];
			float num4 = v[x].z + dlv[3 * x + 2];
			o[0] = array[num] * num2 + array[num + 1] * num3 + array[num + 2] * num4 + array[num + 3];
			o[1] = array[num + 4] * num2 + array[num + 5] * num3 + array[num + 6] * num4 + array[num + 7];
			o[2] = array[num + 8] * num2 + array[num + 9] * num3 + array[num + 10] * num4 + array[num + 11];
			o[3] = array[num];
			o[4] = array[num + 1];
			o[5] = array[num + 2];
			o[6] = array[num + 4];
			o[7] = array[num + 5];
			o[8] = array[num + 6];
			o[9] = array[num + 8];
			o[10] = array[num + 9];
			o[11] = array[num + 10];
		}
		else
		{
			int num5 = x - N0;
			o[0] = idT[3 * num5];
			o[1] = idT[3 * num5 + 1];
			o[2] = idT[3 * num5 + 2];
			for (int i = 0; i < 9; i++)
			{
				o[3 + i] = idH[9 * num5 + i];
			}
		}
		o[12] = v[x].x;
		o[13] = v[x].y;
		o[14] = v[x].z;
	}

	private void IdealEnsure(int x)
	{
		int num = x - N0;
		if (num < 0 || idStamp[num] == idPhase)
		{
			return;
		}
		IdealEnsure(ParA[num]);
		IdealEnsure(ParB[num]);
		IdealOne(x, idA, idB);
	}

	/// <summary>Vertex x's ideal frame from its parents', theirs already in
	/// place; array and array2 hold the parents (IdParent).</summary>
	private void IdealOne(int x, float[] array, float[] array2)
	{
		int num = x - N0;
		int x2 = ParA[num];
		int x3 = ParB[num];
		IdParent(x2, array);
		IdParent(x3, array2);
		VertexSkin(x);
		int num2 = 12 * x;
		float[] array3 = vM;
		int num3 = 9 * num;
		float num4 = array3[num2];
		float num5 = array3[num2 + 1];
		float num6 = array3[num2 + 2];
		float num7 = array3[num2 + 4];
		float num8 = array3[num2 + 5];
		float num9 = array3[num2 + 6];
		float num10 = array3[num2 + 8];
		float num11 = array3[num2 + 9];
		float num12 = array3[num2 + 10];
		float num13 = num8 * num12 - num9 * num11;
		float num14 = num6 * num11 - num5 * num12;
		float num15 = num5 * num9 - num6 * num8;
		float num16 = num9 * num10 - num7 * num12;
		float num17 = num4 * num12 - num6 * num10;
		float num18 = num6 * num7 - num4 * num9;
		float num19 = num7 * num11 - num8 * num10;
		float num20 = num5 * num10 - num4 * num11;
		float num21 = num4 * num8 - num5 * num7;
		float num22 = num4 * num13 + num5 * num16 + num6 * num19;
		bool flag = (!(num22 > 1E-30f) && !(num22 < -1E-30f)) || !Fin(num22);
		float x4 = v[x].x;
		float y = v[x].y;
		float z = v[x].z;
		if (!flag)
		{
			float num23 = x4 - (array[12] + array2[12]) * 0.5f;
			float num24 = y - (array[13] + array2[13]) * 0.5f;
			float num25 = z - (array[14] + array2[14]) * 0.5f;
			for (int i = 0; i < 9; i++)
			{
				idH[num3 + i] = (array[3 + i] + array2[3 + i]) * 0.5f;
			}
			float num26 = (array[0] + array2[0]) * 0.5f + (idH[num3] * num23 + idH[num3 + 1] * num24 + idH[num3 + 2] * num25);
			float num27 = (array[1] + array2[1]) * 0.5f + (idH[num3 + 3] * num23 + idH[num3 + 4] * num24 + idH[num3 + 5] * num25);
			float num28 = (array[2] + array2[2]) * 0.5f + (idH[num3 + 6] * num23 + idH[num3 + 7] * num24 + idH[num3 + 8] * num25);
			idT[3 * num] = num26;
			idT[3 * num + 1] = num27;
			idT[3 * num + 2] = num28;
			float num29 = 1f / num22;
			float num30 = num26 - array3[num2 + 3];
			float num31 = num27 - array3[num2 + 7];
			float num32 = num28 - array3[num2 + 11];
			float num33 = (num13 * num30 + num14 * num31 + num15 * num32) * num29 - dlv[3 * x];
			float num34 = (num16 * num30 + num17 * num31 + num18 * num32) * num29 - dlv[3 * x + 1];
			float num35 = (num19 * num30 + num20 * num31 + num21 * num32) * num29 - dlv[3 * x + 2];
			float num36 = num33 - x4;
			float num37 = num34 - y;
			float num38 = num35 - z;
			float num39 = num36 * num36 + num37 * num37 + num38 * num38;
			flag = !Fin(num33) || !Fin(num34) || !Fin(num35) || !(num39 <= SkCap2());
		}
		if (flag)
		{
			float num40 = v[x].x + dlv[3 * x];
			float num41 = v[x].y + dlv[3 * x + 1];
			float num42 = v[x].z + dlv[3 * x + 2];
			idT[3 * num] = array3[num2] * num40 + array3[num2 + 1] * num41 + array3[num2 + 2] * num42 + array3[num2 + 3];
			idT[3 * num + 1] = array3[num2 + 4] * num40 + array3[num2 + 5] * num41 + array3[num2 + 6] * num42 + array3[num2 + 7];
			idT[3 * num + 2] = array3[num2 + 8] * num40 + array3[num2 + 9] * num41 + array3[num2 + 10] * num42 + array3[num2 + 11];
			idH[num3] = num4;
			idH[num3 + 1] = num5;
			idH[num3 + 2] = num6;
			idH[num3 + 3] = num7;
			idH[num3 + 4] = num8;
			idH[num3 + 5] = num9;
			idH[num3 + 6] = num10;
			idH[num3 + 7] = num11;
			idH[num3 + 8] = num12;
		}
		idStamp[num] = idPhase;
	}

	private bool DrawnFace(int q, out float fx, out float fy, out float fz)
	{
		int x = zoneTri[q];
		int x2 = zoneTri[q + 1];
		int x3 = zoneTri[q + 2];
		VertexSkin(x);
		VertexSkin(x2);
		VertexSkin(x3);
		DrawnI(x, out var px, out var py, out var pz);
		DrawnI(x2, out var px2, out var py2, out var pz2);
		DrawnI(x3, out var px3, out var py3, out var pz3);
		float num = px2 - px;
		float num2 = py2 - py;
		float num3 = pz2 - pz;
		float num4 = px3 - px;
		float num5 = py3 - py;
		float num6 = pz3 - pz;
		fx = (num2 * num6 - num3 * num5) * sign;
		fy = (num3 * num4 - num * num6) * sign;
		fz = (num * num5 - num2 * num4) * sign;
		float num7 = fx * fx + fy * fy + fz * fz;
		if (!(num7 > 1E-20f) || !Fin(num7))
		{
			fx = (fy = (fz = 0f));
			return false;
		}
		float num8 = 1f / (float)Math.Sqrt(num7);
		fx *= num8;
		fy *= num8;
		fz *= num8;
		return true;
	}

	private static bool Fin(float x)
	{
		return x - x == 0f;
	}

	private void RingFaces0()
	{
		int count = ringTris.Count;
		if (fOk.Length < count)
		{
			fOk = new byte[count + count / 2 + 16];
			fB = new float[3 * fOk.Length];
		}
		if (face0Body == null)
		{
			face0Body = Faces0;
		}
		SbContactPar.For(ringPar, 0, count, 64, face0Body);
	}

	private void Faces0(int a0, int b0, int w)
	{
		for (int i = a0; i < b0; i++)
		{
			fOk[i] = (DrawnFace(ringTris[i], out var fx, out var fy, out var fz) ? ((byte)1) : ((byte)0));
			fB[3 * i] = fx;
			fB[3 * i + 1] = fy;
			fB[3 * i + 2] = fz;
		}
	}

	/// <summary>The ring's faces after the push, each turned no further than
	/// a quarter of the way past its face before (fOkA, fA).</summary>
	private void Faces1(int a0, int b0, int w)
	{
		for (int i = a0; i < b0; i++)
		{
			float fx;
			float fy;
			float fz;
			bool num2 = DrawnFace(ringTris[i], out fx, out fy, out fz) && fOk[i] != 0;
			fOkA[i] = (num2 ? ((byte)1) : ((byte)0));
			if (!num2)
			{
				continue;
			}
			float num3 = fB[3 * i];
			float num4 = fB[3 * i + 1];
			float num5 = fB[3 * i + 2];
			float num6 = num3 * fx + num4 * fy + num5 * fz;
			if (num6 < 0.2f)
			{
				float num7 = ((num6 > 0f) ? (num6 / 0.2f) : 0f);
				fx = num3 + (fx - num3) * num7;
				fy = num4 + (fy - num4) * num7;
				fz = num5 + (fz - num5) * num7;
			}
			fA[3 * i] = fx;
			fA[3 * i + 1] = fy;
			fA[3 * i + 2] = fz;
		}
	}

	/// <summary>Fills every lazy cache the ring's faces and turns read, for
	/// this idPhase: the skin of every vertex of the ring's faces and keys
	/// and of every parent their ideal frames take (side by side), then the
	/// ideal frames, level by level - a level's parents are all below it.</summary>
	private void RingPrepare()
	{
		int num = vMStamp.Length;
		if (rvStamp.Length != num)
		{
			rvStamp = new int[num];
			rvList = new int[num];
			rvNow = 0;
		}
		if (++rvNow == int.MaxValue)
		{
			Array.Clear(rvStamp, 0, num);
			rvNow = 1;
		}
		rvCount = 0;
		idCount = 0;
		if (idealOn)
		{
			if (idList.Length != M)
			{
				idList = new int[M];
				idOrder = new int[M];
			}
			IdealLevels();
			SkCap2();
		}
		int count = ringTris.Count;
		for (int i = 0; i < count; i++)
		{
			int num2 = ringTris[i];
			RingNeed(zoneTri[num2]);
			RingNeed(zoneTri[num2 + 1]);
			RingNeed(zoneTri[num2 + 2]);
		}
		int count2 = ringKeys.Count;
		for (int j = 0; j < count2; j++)
		{
			int num3 = ringKeys[j];
			int num4 = num3 >> 24;
			int num5 = num3 & 0xFFFFFF;
			int[] array = keyStart[num4];
			int[] array2 = keyList[num4];
			for (int k = array[num5]; k < array[num5 + 1]; k++)
			{
				RingNeed(array2[k]);
			}
		}
		if (skinBody == null)
		{
			skinBody = SkinRange;
			idealBody = IdealRange;
		}
		SbContactPar.For(ringPar, 0, rvCount, 64, skinBody);
		if (idCount == 0)
		{
			return;
		}
		if (idLevelBad)
		{
			for (int l = 0; l < idCount; l++)
			{
				IdealEnsure(N0 + idList[l]);
			}
			return;
		}
		int num6 = idLevelTop + 2;
		if (idLvlStart.Length < num6)
		{
			idLvlStart = new int[num6];
		}
		Array.Clear(idLvlStart, 0, num6);
		for (int m = 0; m < idCount; m++)
		{
			idLvlStart[idLevel[idList[m]] + 1]++;
		}
		for (int n2 = 1; n2 < num6; n2++)
		{
			idLvlStart[n2] += idLvlStart[n2 - 1];
		}
		for (int num7 = 0; num7 < idCount; num7++)
		{
			int num8 = idList[num7];
			idOrder[idLvlStart[idLevel[num8]]++] = num8;
		}
		for (int num9 = num6 - 1; num9 > 0; num9--)
		{
			idLvlStart[num9] = idLvlStart[num9 - 1];
		}
		idLvlStart[0] = 0;
		int num10 = ((ringPar != null) ? ringPar.Takers : 1);
		if (laneA.Length < num10)
		{
			laneA = new float[num10][];
			laneB = new float[num10][];
			for (int num11 = 0; num11 < num10; num11++)
			{
				laneA[num11] = new float[15];
				laneB[num11] = new float[15];
			}
		}
		for (int num12 = 1; num12 <= idLevelTop; num12++)
		{
			SbContactPar.For(ringPar, idLvlStart[num12], idLvlStart[num12 + 1], 32, idealBody);
		}
	}

	/// <summary>Vertex x and every parent its ideal frame takes, noted once
	/// per RingPrepare: its skin if not filled yet, its ideal frame if due.</summary>
	private void RingNeed(int x)
	{
		if (rvStamp[x] == rvNow)
		{
			return;
		}
		rvStamp[x] = rvNow;
		if (vMStamp[x] != vMNow)
		{
			rvList[rvCount++] = x;
		}
		int num = x - N0;
		if (idealOn && num >= 0 && idStamp[num] != idPhase)
		{
			RingNeed(ParA[num]);
			RingNeed(ParB[num]);
			idList[idCount++] = num;
		}
	}

	private void SkinRange(int a0, int b0, int w)
	{
		for (int i = a0; i < b0; i++)
		{
			VertexSkin(rvList[i]);
		}
	}

	private void IdealRange(int a0, int b0, int w)
	{
		float[] array = laneA[w];
		float[] array2 = laneB[w];
		for (int i = a0; i < b0; i++)
		{
			IdealOne(N0 + idOrder[i], array, array2);
		}
	}

	/// <summary>Each refined vertex's level: one above its higher parent (an
	/// original one is level 0). A parent not before its child (none is
	/// built so) leaves the ideal frames to the plain order.</summary>
	private void IdealLevels()
	{
		int m = M;
		if (idLevelFor == ParA && idLevelN0 == N0 && idLevel.Length == m)
		{
			return;
		}
		idLevel = new int[m];
		idLevelTop = 0;
		idLevelBad = false;
		for (int i = 0; i < m; i++)
		{
			int num = ParA[i] - N0;
			int num2 = ParB[i] - N0;
			if (num >= i || num2 >= i)
			{
				idLevelBad = true;
			}
			int num3 = Math.Max((num >= 0 && num < i) ? idLevel[num] : 0, (num2 >= 0 && num2 < i) ? idLevel[num2] : 0) + 1;
			idLevel[i] = num3;
			if (num3 > idLevelTop)
			{
				idLevelTop = num3;
			}
		}
		idLevelFor = ParA;
		idLevelN0 = N0;
	}

	private void RingNormals()
	{
		int count0 = ringTris.Count;
		if (fOkA.Length < count0)
		{
			fOkA = new byte[count0 + count0 / 2 + 16];
			fA = new float[3 * fOkA.Length];
		}
		if (face1Body == null)
		{
			face1Body = Faces1;
		}
		SbContactPar.For(ringPar, 0, count0, 64, face1Body);
		for (int i = 0; i < count0; i++)
		{
			triMark[ringTris[i] / 3] = false;
		}
		if (ringHalfBody == null)
		{
			ringHalfBody = RingHalves;
		}
		SbContactPar.For(ringPar, 0, 2, 1, ringHalfBody);
	}

	/// <summary>The ring keys' normals from their faces', as two independent
	/// halves (spread over the contact team when there is one): 0 = the bent
	/// shape's (fB into kAccB, kNrmB), 1 = the drawn one's (fA into kAcc,
	/// kNrm). The halves write no shared array; each sums its faces in ring
	/// order, normalises, then smooths NormalSmooth times.</summary>
	private void RingHalves(int h0, int h1, int w)
	{
		for (int h = h0; h < h1; h++)
		{
			float[] f = (h == 0) ? fB : fA;
			Vector3[][] acc = (h == 0) ? kAccB : kAcc;
			Vector3[][] nrm = (h == 0) ? kNrmB : kNrm;
			int count = ringTris.Count;
			for (int i = 0; i < count; i++)
			{
				if (fOkA[i] == 0)
				{
					continue;
				}
				int num = ringTris[i];
				float num3 = f[3 * i];
				float num4 = f[3 * i + 1];
				float num5 = f[3 * i + 2];
				for (int j = 0; j < 3; j++)
				{
					int num8 = zoneTri[num + j];
					int num9 = keyPart[num8];
					int num10 = keyId[num8];
					if (num9 >= 0 && num10 >= 0 && num10 < kRing[num9].Length && kRing[num9][num10])
					{
						Vector3[] obj = acc[num9];
						obj[num10].x += num3;
						obj[num10].y += num4;
						obj[num10].z += num5;
					}
				}
			}
			foreach (int ringKey in ringKeys)
			{
				int num11 = ringKey >> 24;
				int num12 = ringKey & 0xFFFFFF;
				nrm[num11][num12] = Unit(acc[num11][num12]);
				acc[num11][num12] = Vector3.zero;
			}
			for (int k = 0; k < NormalSmooth; k++)
			{
				Smooth(acc, nrm);
			}
		}
	}

	private static Vector3 Unit(Vector3 a)
	{
		float num = a.x * a.x + a.y * a.y + a.z * a.z;
		if (!(num > 1E-12f) || !Fin(num))
		{
			return Vector3.zero;
		}
		float num2 = 1f / (float)Math.Sqrt(num);
		return new Vector3(a.x * num2, a.y * num2, a.z * num2);
	}

	private void Smooth(Vector3[][] acc, Vector3[][] nrm)
	{
		int i = 0;
		for (int count = ringTris.Count; i < count; i++)
		{
			int num = ringTris[i];
			float num2 = 0f;
			float num3 = 0f;
			float num4 = 0f;
			for (int j = 0; j < 3; j++)
			{
				int num5 = zoneTri[num + j];
				int num6 = keyPart[num5];
				int num7 = keyId[num5];
				if (num6 >= 0 && num7 >= 0 && num7 < kRing[num6].Length && kRing[num6][num7])
				{
					Vector3[] array = nrm[num6];
					num2 += array[num7].x;
					num3 += array[num7].y;
					num4 += array[num7].z;
				}
			}
			for (int k = 0; k < 3; k++)
			{
				int num8 = zoneTri[num + k];
				int num9 = keyPart[num8];
				int num10 = keyId[num8];
				if (num9 >= 0 && num10 >= 0 && num10 < kTouch[num9].Length && kTouch[num9][num10])
				{
					Vector3[] obj = acc[num9];
					obj[num10].x += num2;
					obj[num10].y += num3;
					obj[num10].z += num4;
				}
			}
		}
		int l = 0;
		for (int count2 = touchKeys.Count; l < count2; l++)
		{
			int num11 = touchKeys[l];
			int num12 = num11 >> 24;
			int num13 = num11 & 0xFFFFFF;
			Vector3[] array2 = acc[num12];
			float x = array2[num13].x;
			float y = array2[num13].y;
			float z = array2[num13].z;
			float num14 = (float)Math.Sqrt(x * x + y * y + z * z);
			array2[num13].x = (array2[num13].y = (array2[num13].z = 0f));
			Vector3[] array3 = nrm[num12];
			if ((array3[num13].x != 0f || array3[num13].y != 0f || array3[num13].z != 0f) && num14 > 1E-06f && Fin(num14))
			{
				float num15 = 1f / num14;
				array3[num13].x = x * num15;
				array3[num13].y = y * num15;
				array3[num13].z = z * num15;
			}
		}
	}

    private float SkCap2()
	{
		if (skCap2 >= 0f)
		{
			return skCap2;
		}
		Vector3[] array = ((orig != null && orig.BaseVertices != null && orig.BaseVertices.Length >= N0) ? orig.BaseVertices : ((orig != null) ? orig.Vertices : null));
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		float num5 = float.MinValue;
		float num6 = float.MinValue;
		if (array != null)
		{
			for (int i = 0; i < array.Length && i < N0; i++)
			{
				Vector3 vector = array[i];
				if (Fin(vector.x) && Fin(vector.y) && Fin(vector.z) && !(Math.Abs(vector.x) > 10000f) && !(Math.Abs(vector.y) > 10000f) && !(Math.Abs(vector.z) > 10000f))
				{
					if (vector.x < num)
					{
						num = vector.x;
					}
					if (vector.y < num2)
					{
						num2 = vector.y;
					}
					if (vector.z < num3)
					{
						num3 = vector.z;
					}
					if (vector.x > num4)
					{
						num4 = vector.x;
					}
					if (vector.y > num5)
					{
						num5 = vector.y;
					}
					if (vector.z > num6)
					{
						num6 = vector.z;
					}
				}
			}
		}
		float num7 = ((num4 >= num) ? Math.Max(num4 - num, Math.Max(num5 - num2, num6 - num3)) : 0f);
		float num8 = 0.1f * num7;
		skCap2 = num8 * num8;
		return skCap2;
	}

	private void SkinMid(bool nat, bool haveN, bool haveT)
	{
		long timestamp = Stopwatch.GetTimestamp();
		if (BoneFrame())
		{
			int m = M;
			if (skTk.Length != 3 * m)
			{
				skTk = new float[3 * m];
				skHk = new float[9 * m];
				skPk = new float[3 * m];
			}
			SkCap2();
			SkinMidManaged(haveN, haveT);
			StatSkin += 0.05 * ((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency - StatSkin);
		}
	}

	private void SkParent(int x, float[] o)
	{
		if (x < N0)
		{
			VertexSkin(x);
			int num = 12 * x;
			float[] array = vM;
			float num2 = v[x].x + dlv[3 * x];
			float num3 = v[x].y + dlv[3 * x + 1];
			float num4 = v[x].z + dlv[3 * x + 2];
			o[0] = array[num] * num2 + array[num + 1] * num3 + array[num + 2] * num4 + array[num + 3];
			o[1] = array[num + 4] * num2 + array[num + 5] * num3 + array[num + 6] * num4 + array[num + 7];
			o[2] = array[num + 8] * num2 + array[num + 9] * num3 + array[num + 10] * num4 + array[num + 11];
			o[3] = array[num];
			o[4] = array[num + 1];
			o[5] = array[num + 2];
			o[6] = array[num + 4];
			o[7] = array[num + 5];
			o[8] = array[num + 6];
			o[9] = array[num + 8];
			o[10] = array[num + 9];
			o[11] = array[num + 10];
			o[12] = v[x].x;
			o[13] = v[x].y;
			o[14] = v[x].z;
		}
		else
		{
			int num5 = x - N0;
			o[0] = skTk[3 * num5];
			o[1] = skTk[3 * num5 + 1];
			o[2] = skTk[3 * num5 + 2];
			for (int i = 0; i < 9; i++)
			{
				o[3 + i] = skHk[9 * num5 + i];
			}
			o[12] = skPk[3 * num5];
			o[13] = skPk[3 * num5 + 1];
			o[14] = skPk[3 * num5 + 2];
		}
	}

	/// <summary>The exact skin of the refined vertices. From RingParMin of
	/// them on a contact team, level by level (IdealLevels: a vertex comes
	/// after both its parents): every skin matrix they read first
	/// (VertexSkin, SkinPre), then each level's vertices side by side, each
	/// with its own scratch - every vertex reads only its parents and writes
	/// only its own slots, so the result is the plain order's to the bit.</summary>
	private void SkinMidManaged(bool haveN, bool haveT)
	{
		SbContactPar sbContactPar = null;
		if (M >= RingParMin)
		{
			IdealLevels();
			if (!idLevelBad && idLevelTop > 0)
			{
				sbContactPar = SbContactPar.Take();
			}
		}
		if (sbContactPar == null)
		{
			for (int i = 0; i < M; i++)
			{
				SkinMidOne(i, skA, skB, haveN, haveT);
			}
			return;
		}
		try
		{
			SkinOrder();
			int takers = sbContactPar.Takers;
			if (skLaneA.Length < takers)
			{
				skLaneA = new float[takers][];
				skLaneB = new float[takers][];
				for (int j = 0; j < takers; j++)
				{
					skLaneA[j] = new float[15];
					skLaneB[j] = new float[15];
				}
			}
			skHaveN = haveN;
			skHaveT = haveT;
			if (skPreBody == null)
			{
				skPreBody = SkinPre;
				skLevelBody = SkinLevel;
			}
			SbContactPar.For(sbContactPar, 0, skNeed.Length, 256, skPreBody);
			for (int k = 1; k <= idLevelTop; k++)
			{
				SbContactPar.For(sbContactPar, skLvlStart[k], skLvlStart[k + 1], 64, skLevelBody);
			}
		}
		finally
		{
			SbContactPar.Give(sbContactPar);
		}
	}

	/// <summary>The refined vertices by level (skOrder, from skLvlStart[level])
	/// and every vertex their skin reads (skNeed: the original parents once
	/// each, then the refined ones), made again when the levels are.</summary>
	private void SkinOrder()
	{
		if (skOrderFor == idLevel && skOrder.Length == M)
		{
			return;
		}
		int m = M;
		int top = idLevelTop;
		skLvlStart = new int[top + 2];
		for (int i = 0; i < m; i++)
		{
			skLvlStart[idLevel[i] + 1]++;
		}
		for (int j = 1; j < skLvlStart.Length; j++)
		{
			skLvlStart[j] += skLvlStart[j - 1];
		}
		skOrder = new int[m];
		int[] array = (int[])skLvlStart.Clone();
		for (int k = 0; k < m; k++)
		{
			skOrder[array[idLevel[k]]++] = k;
		}
		bool[] array2 = new bool[N0];
		List<int> list = new List<int>();
		for (int l = 0; l < m; l++)
		{
			int num = ParA[l];
			int num2 = ParB[l];
			if (num >= 0 && num < N0 && !array2[num])
			{
				array2[num] = true;
				list.Add(num);
			}
			if (num2 >= 0 && num2 < N0 && !array2[num2])
			{
				array2[num2] = true;
				list.Add(num2);
			}
		}
		for (int num3 = 0; num3 < m; num3++)
		{
			list.Add(N0 + num3);
		}
		skNeed = list.ToArray();
		skOrderFor = idLevel;
	}

	private void SkinPre(int a0, int b0, int w)
	{
		int[] array = skNeed;
		for (int i = a0; i < b0; i++)
		{
			VertexSkin(array[i]);
		}
	}

	private void SkinLevel(int a0, int b0, int w)
	{
		float[] array = skLaneA[w];
		float[] array2 = skLaneB[w];
		int[] array3 = skOrder;
		bool haveN = skHaveN;
		bool haveT = skHaveT;
		for (int i = a0; i < b0; i++)
		{
			SkinMidOne(array3[i], array, array2, haveN, haveT);
		}
	}

	private int[] skOrder = new int[0];

	private int[] skLvlStart = new int[0];

	private int[] skNeed = new int[0];

	private int[] skOrderFor;

	private float[][] skLaneA = new float[0][];

	private float[][] skLaneB = new float[0][];

	private bool skHaveN;

	private bool skHaveT;

	private Action<int, int, int> skPreBody;

	private Action<int, int, int> skLevelBody;

	/// <summary>One refined vertex's exact skin (SkinMidManaged); array and
	/// array2 are its parents' scratch.</summary>
	private void SkinMidOne(int i, float[] array, float[] array2, bool haveN, bool haveT)
	{
		int n = N0;
		float[] array3 = skTk;
		float[] array4 = skHk;
		float[] array5 = skPk;
		float[] array6 = vM;
		int num = n + i;
		SkParent(ParA[i], array);
		SkParent(ParB[i], array2);
		float x = v[num].x;
		float y = v[num].y;
		float z = v[num].z;
		array5[3 * i] = x;
		array5[3 * i + 1] = y;
		array5[3 * i + 2] = z;
		float num2 = x - (array[12] + array2[12]) * 0.5f;
		float num3 = y - (array[13] + array2[13]) * 0.5f;
		float num4 = z - (array[14] + array2[14]) * 0.5f;
		int num5 = 9 * i;
		for (int j = 0; j < 9; j++)
		{
			array4[num5 + j] = (array[3 + j] + array2[3 + j]) * 0.5f;
		}
		float num6 = (array[0] + array2[0]) * 0.5f + (array4[num5] * num2 + array4[num5 + 1] * num3 + array4[num5 + 2] * num4);
		float num7 = (array[1] + array2[1]) * 0.5f + (array4[num5 + 3] * num2 + array4[num5 + 4] * num3 + array4[num5 + 5] * num4);
		float num8 = (array[2] + array2[2]) * 0.5f + (array4[num5 + 6] * num2 + array4[num5 + 7] * num3 + array4[num5 + 8] * num4);
		array3[3 * i] = num6;
		array3[3 * i + 1] = num7;
		array3[3 * i + 2] = num8;
		VertexSkin(num);
		int num9 = 12 * num;
		float num10 = array6[num9];
		float num11 = array6[num9 + 1];
		float num12 = array6[num9 + 2];
		float num13 = array6[num9 + 4];
		float num14 = array6[num9 + 5];
		float num15 = array6[num9 + 6];
		float num16 = array6[num9 + 8];
		float num17 = array6[num9 + 9];
		float num18 = array6[num9 + 10];
		float num19 = num14 * num18 - num15 * num17;
		float num20 = num12 * num17 - num11 * num18;
		float num21 = num11 * num15 - num12 * num14;
		float num22 = num15 * num16 - num13 * num18;
		float num23 = num10 * num18 - num12 * num16;
		float num24 = num12 * num13 - num10 * num15;
		float num25 = num13 * num17 - num14 * num16;
		float num26 = num11 * num16 - num10 * num17;
		float num27 = num10 * num14 - num11 * num13;
		float num28 = num10 * num19 + num11 * num22 + num12 * num25;
		if ((!(num28 > 1E-30f) && !(num28 < -1E-30f)) || !Fin(num28))
		{
			SkKeep(i, num, num9);
			return;
		}
		float num29 = 1f / num28;
		float num30 = num6 - array6[num9 + 3];
		float num31 = num7 - array6[num9 + 7];
		float num32 = num8 - array6[num9 + 11];
		float num33 = (num19 * num30 + num20 * num31 + num21 * num32) * num29 - dlv[3 * num];
		float num34 = (num22 * num30 + num23 * num31 + num24 * num32) * num29 - dlv[3 * num + 1];
		float num35 = (num25 * num30 + num26 * num31 + num27 * num32) * num29 - dlv[3 * num + 2];
		float num36 = num33 - x;
		float num37 = num34 - y;
		float num38 = num35 - z;
		float num39 = num36 * num36 + num37 * num37 + num38 * num38;
		if (Fin(num33) && Fin(num34) && Fin(num35) && num39 <= skCap2)
		{
			v[num].x = num33;
			v[num].y = num34;
			v[num].z = num35;
			float num40 = ((!(num28 < 0f)) ? 1 : (-1));
			if (haveN)
			{
				float x2 = this.n[num].x;
				float y2 = this.n[num].y;
				float z2 = this.n[num].z;
				float num41 = array4[num5] * x2 + array4[num5 + 1] * y2 + array4[num5 + 2] * z2;
				float num42 = array4[num5 + 3] * x2 + array4[num5 + 4] * y2 + array4[num5 + 5] * z2;
				float num43 = array4[num5 + 6] * x2 + array4[num5 + 7] * y2 + array4[num5 + 8] * z2;
				float num44 = num19 * num41 + num20 * num42 + num21 * num43;
				float num45 = num22 * num41 + num23 * num42 + num24 * num43;
				float num46 = num25 * num41 + num26 * num42 + num27 * num43;
				float num47 = (float)Math.Sqrt(num44 * num44 + num45 * num45 + num46 * num46);
				if (num47 > 1E-20f && Fin(num47))
				{
					float num48 = num40 / num47;
					this.n[num].x = num44 * num48;
					this.n[num].y = num45 * num48;
					this.n[num].z = num46 * num48;
				}
			}
			if (haveT)
			{
				float x3 = t[num].x;
				float y3 = t[num].y;
				float z3 = t[num].z;
				float num49 = array4[num5] * x3 + array4[num5 + 1] * y3 + array4[num5 + 2] * z3;
				float num50 = array4[num5 + 3] * x3 + array4[num5 + 4] * y3 + array4[num5 + 5] * z3;
				float num51 = array4[num5 + 6] * x3 + array4[num5 + 7] * y3 + array4[num5 + 8] * z3;
				float num52 = num19 * num49 + num20 * num50 + num21 * num51;
				float num53 = num22 * num49 + num23 * num50 + num24 * num51;
				float num54 = num25 * num49 + num26 * num50 + num27 * num51;
				float num55 = (float)Math.Sqrt(num52 * num52 + num53 * num53 + num54 * num54);
				if (num55 > 1E-20f && Fin(num55))
				{
					float num56 = num40 / num55;
					t[num].x = num52 * num56;
					t[num].y = num53 * num56;
					t[num].z = num54 * num56;
				}
			}
		}
		else
		{
			SkKeep(i, num, num9);
		}
	}

	private void SkKeep(int j, int k, int q)
	{
		float[] array = vM;
		float num = v[k].x + dlv[3 * k];
		float num2 = v[k].y + dlv[3 * k + 1];
		float num3 = v[k].z + dlv[3 * k + 2];
		skTk[3 * j] = array[q] * num + array[q + 1] * num2 + array[q + 2] * num3 + array[q + 3];
		skTk[3 * j + 1] = array[q + 4] * num + array[q + 5] * num2 + array[q + 6] * num3 + array[q + 7];
		skTk[3 * j + 2] = array[q + 8] * num + array[q + 9] * num2 + array[q + 10] * num3 + array[q + 11];
		int num4 = 9 * j;
		skHk[num4] = array[q];
		skHk[num4 + 1] = array[q + 1];
		skHk[num4 + 2] = array[q + 2];
		skHk[num4 + 3] = array[q + 4];
		skHk[num4 + 4] = array[q + 5];
		skHk[num4 + 5] = array[q + 6];
		skHk[num4 + 6] = array[q + 8];
		skHk[num4 + 7] = array[q + 9];
		skHk[num4 + 8] = array[q + 10];
	}

    private static Vector3 WeldS(SbContactRefineMesh r, int p, int vtx, Vector3 drawn)
	{
		if (!SurfaceMid || r.weldSurf == null || r.weldSurf[p] == null)
		{
			return drawn;
		}
		int num = r.regionWeld[p][vtx];
		Vector3[] array = r.weldSurf[p];
		if (num < 0 || num >= array.Length || !(array[num].sqrMagnitude > 0.5f))
		{
			return drawn;
		}
		return array[num];
	}

	private static Vector3 WeldN(SbContactRefineMesh r, int p, int vtx, Vector3[] src)
	{
		int num = r.regionWeld[p][vtx];
		Vector3[] array = r.weldNormal[p];
		if (num < 0 || num >= array.Length || !(array[num].sqrMagnitude > 0.5f))
		{
			return src[vtx];
		}
		return array[num];
	}

	private static Vector3 Mid(Vector3 a, Vector3 b, Vector3 na, Vector3 nb)
	{
		Vector3 lhs = b - a;
		return (a + b) * 0.5f + (nb * Vector3.Dot(lhs, nb) - na * Vector3.Dot(lhs, na)) * 0.125f;
	}

	private static Vector4 MeanTangent(Vector4 a, Vector4 b)
	{
		Vector3 vector = new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
		float magnitude = vector.magnitude;
		if (magnitude > 1E-12f)
		{
			vector /= magnitude;
		}
		else
		{
			vector = new Vector3(a.x, a.y, a.z);
		}
		return new Vector4(vector.x, vector.y, vector.z, a.w);
	}

	private static long Key(int a, int b)
	{
		if (a >= b)
		{
			return ((long)b << 32) | (uint)a;
		}
		return ((long)a << 32) | (uint)b;
	}

	private static void Add(List<int> T, int a, int b, int c)
	{
		T.Add(a);
		T.Add(b);
		T.Add(c);
	}

	private static void Rot(ref int a, ref int b, ref int c)
	{
		int num = a;
		a = b;
		b = c;
		c = num;
	}
}
