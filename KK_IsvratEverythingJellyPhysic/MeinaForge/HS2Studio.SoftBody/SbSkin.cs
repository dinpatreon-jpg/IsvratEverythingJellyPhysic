using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using MeinaForge.Compatibility;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal static class SbSkin
{
	private sealed class SbPendingBuild
	{
		internal SbChara Owner;

		internal SbSkinRegion Region;

		internal SbBulk Bulk;

		internal SbOriginalMeshData Orig;
	}

	internal struct SbTornStats
	{
		internal int Edges;

		internal int Verts;

		internal int Unbound;

		internal int Rescued;

		internal int CrossRegion;

		internal int Seam;

		internal int Envelope;

		internal int Other;

		internal int ShortRest;

		internal float MaxAbsMm;
	}

	private sealed class ClothRowChunk
	{
		internal readonly List<int> Cand = new List<int>();

		internal readonly List<int> NbrCount = new List<int>();

		internal readonly List<int> NbrVert = new List<int>();

		internal readonly List<int> RowCount = new List<int>();

		internal readonly List<int> RowRef = new List<int>();

		internal readonly List<float> NbrW = new List<float>();

		internal readonly List<float> Coverage = new List<float>();

		internal readonly List<float> RowW = new List<float>();

		internal readonly List<float> Tight = new List<float>();
	}

	private sealed class SbPendingClothLog
	{
		internal string GroupKey;

		internal SkinnedMeshRenderer Smr;

		internal SbSkinApplier Applier;

		internal int FollowCount;

		internal int FallbackTotalV;
	}

	private sealed class ExactPosition : IEqualityComparer<Vector3>
	{
		internal static readonly ExactPosition Instance = new ExactPosition();

		public bool Equals(Vector3 a, Vector3 b)
		{
			if (a.x == b.x && a.y == b.y)
			{
				return a.z == b.z;
			}
			return false;
		}

		public int GetHashCode(Vector3 v)
		{
			float num = v.x + 0f;
			float num2 = v.y + 0f;
			float num3 = v.z + 0f;
			return (num.GetHashCode() * 73856093) ^ (num2.GetHashCode() * 19349663) ^ (num3.GetHashCode() * 83492791);
		}
	}

	private sealed class MixedKey : IEqualityComparer<long>
	{
		internal static readonly MixedKey Instance = new MixedKey();

		public bool Equals(long a, long b)
		{
			return a == b;
		}

		public int GetHashCode(long k)
		{
			ulong num = (ulong)(k * -7046029254386353131L);
			return (int)(num >> 32) ^ (int)num;
		}
	}

	internal sealed class SbSkinUnderGroups
	{
		internal SbSkinRegion[] R;

		internal int[][] Bv;

		internal int[] V2L;

		internal int N;

		internal int Count;

		internal int[] Li;

		internal int[] Start;

		internal int[] EntryG;

		internal int[] EntryB;

		internal int[] EntryE;

		internal bool[] After;
	}

    private static readonly Dictionary<SkinnedMeshRenderer, SbSkinApplier> _appliers = new Dictionary<SkinnedMeshRenderer, SbSkinApplier>();

	private static readonly List<SbPendingBuild> _pendingBuilds = new List<SbPendingBuild>();

	internal static string ClothRegisterPhases;
    private static SbSkinRegion[] _shellRegions = new SbSkinRegion[8];

	private static SbSkinRegion[] _volumeDeferred = new SbSkinRegion[4];

	private static int _volumeDeferredCount;

	private static int _shellRegionCount;

	private static SbCapsuleSnapshot _jobCaps;

	private static float _jobShellDt = 1f / 60f;

	private static readonly Action<int> _bodyShellSolve = ShellSolveChunk;

	internal static bool LastShellParallel;

	internal static bool LastSkinPar;

	internal static bool LastXferPar;

	internal static bool LastNrmPar;

	internal static int LastSkinChunks;
    private static readonly List<SbSkinApplier> _clothAppliersThisFrame = new List<SbSkinApplier>();

	private static readonly List<SkinnedMeshRenderer> _clothSmrsThisFrame = new List<SkinnedMeshRenderer>();

	private static readonly List<SbOriginalMeshData> _clothOrigsThisFrame = new List<SbOriginalMeshData>();

	private static bool[] _clothNormalsDone = new bool[8];

	private static int[] _cnSmall = new int[8];

	private static int _cnCount;

	private static bool _cnTried;

	private static readonly Action<int> _clothNormalsChunk = delegate(int c)
	{
		int index = _cnSmall[c];
		SbSkinApplier sbSkinApplier = _clothAppliersThisFrame[index];
		sbSkinApplier.ClothNormals.RunSerial(sbSkinApplier, _clothOrigsThisFrame[index], tangents: true);
	};

	private static readonly Action<SbShellAsyncJob> _pipelineMap = PipelineMap;

	internal static bool PipelineMeasure;

	internal static float PipelineErrMaxMm;

	internal static readonly object JobLock = new object();

	internal static bool FrameJobEnabled = true;

	private static readonly Action<SbShellAsyncJob> _frameSkin = FrameSkin;

	private static readonly SbRegionPrepare _framePrepareRegion = FramePrepareRegion;

	private static Vector3[] _measVerts;

	private static Vector3[] _measDisp;

	private static bool[] _measMoved;

	private static bool[] _tornScratch;
    private static float _dispThrSq = -1f;

	internal static bool SkinVerify;

	private static SbSkinRegion[] _psRegions = new SbSkinRegion[8];

	private static SbOriginalMeshData[] _psRegionOrig = new SbOriginalMeshData[8];

	private static int _psRegionCount;

	private static int[] _psChunkRegion = new int[64];

	private static int[] _psChunkStart = new int[64];

	private static int[] _psChunkEnd = new int[64];

	private static int _psChunkCount;

	private static SbOriginalMeshData _jobOrig;

	private static SbSkinApplier _jobApplier;

	private static int _jobChunkCount;

	private static SbSkinRegion _jobClothRegion;

	private static SbSkinApplier _jobBodyApplier;

	private static float _jobClothMaxDispUnits;

	private static float[] _redMaxDisp = new float[64];

	private static int[] _redApplied = new int[64];

	private static int[] _redTris = new int[64];

	private static float[] _redClothPeak = new float[64];

	private static readonly Action<int> _bodyPureSkin = PureSkinChunk;

	private static readonly Action<int> _bodyFinalize = FinalizeChunk;

	private static readonly Action<int> _bodyClothFollow = ClothFollowChunk;

	private static SbSkinRegion[] _cfRegions = new SbSkinRegion[8];

	private static SbSkinApplier[] _cfAppliers = new SbSkinApplier[8];

	private static SbOriginalMeshData[] _cfOrigs = new SbOriginalMeshData[8];

	private static float[] _cfMaxDisp = new float[8];

	private static int[] _cfGarment = new int[8];

	private static int _cfCount;

	private static int[] _cfChunkRegion = new int[64];

	private static int[] _cfChunkStart = new int[64];

	private static int[] _cfChunkEnd = new int[64];

	private static int _cfChunkCount;

	private static bool[] _clothPar = new bool[8];

	internal static bool ClothFollowJoint = true;

	private static readonly Action<int> _bodyClothFollowAll = ClothFollowAllChunk;

	private static int _clearRefsSaid;

	private static bool _jobLockStuck;

	private static float _lastThreadErrorLogTime = -100f;

	private static int _threadErrorSuppressed;
    internal static double ClothBuildCaptureMs;

	/// <summary>Garment meshes (instance ids) the log already named as unreadable.</summary>
	private static readonly HashSet<int> _unreadableSaid = new HashSet<int>();

	internal static string ClothBuildPhases;

    private static readonly List<SbSkinApplier> _pendingClothAppliers = new List<SbSkinApplier>();

	private static readonly List<SbPendingClothLog> _pendingClothLogs = new List<SbPendingClothLog>();

	private static int _cpCount;

	private static SbSkinRegion[] _cpRegion = new SbSkinRegion[32];

	private static SbOriginalMeshData[] _cpOrig = new SbOriginalMeshData[32];

	private static int[] _cpStart = new int[32];

	private static int[] _cpEnd = new int[32];

	private static bool _cpNodes;

	private static readonly Action<int> _clothPrepChunk = ClothPrepChunk;

	internal static readonly float LowerBindScale = 10f;
    internal static float SkinUnderKeepBand = 0.15f;
	/// <summary>The skin is held under the garments (self-test: tune skinunder).</summary>
	internal static bool SkinUnderOn = true;
    internal static string SkinUnderPhases = "";
    [ThreadStatic]
	private static bool SkinUnderFineWrite;

	internal static double StatFineContainMs;

	internal static double StatFinePlaceMs;

	internal static double StatFineRounds;
    private static SbSkinRegion[] _fpG = new SbSkinRegion[4];

	private static SbFineContain[] _fpSt = new SbFineContain[4];

	private static SbContactFineShown[] _fpFs = new SbContactFineShown[4];

	private static int _fpCount;

	private static int _fpStep;

	private static SbSkinApplier _fpBody;

	private static SbOriginalMeshData _fpOrig;

	private static int[] _fcB = new int[64];

	private static int[] _fcFrom = new int[64];

	private static int[] _fcTo = new int[64];

	private static int[] _fcHeld = new int[64];

	private static int _fcCount;

	private static readonly Action<int> _finePlaceChunk = FinePlaceChunk;

	private static SbFineContain[] _fbSt = new SbFineContain[4];

	private static int _fbGarments;

	private static int[] _fbB = new int[16];

	private static int[] _fbOrd = new int[16];

	private static SbSkinRegion[] _fbR = new SbSkinRegion[16];

	private static int[][] _fbCur = new int[16][];

	private static int[][] _fbUnder = new int[16][];

	private static int[] _fkB = new int[64];

	private static int[] _fkFrom = new int[64];

	private static int[] _fkTo = new int[64];

	private static int[] _fkLast = new int[64];

	private static int _fkCount;

	private static int[] _fkPos = new int[1024];

	private static float _fbMax;

	private static float _fbExtra;

	private static readonly Action<int> _fineAllChunk = FineAllChunk;

	private static SbSkinRegion[] _suR = new SbSkinRegion[8];

	private static SbSkinApplier[] _suCloth = new SbSkinApplier[8];

	private static SbOriginalMeshData[] _suOrig = new SbOriginalMeshData[8];

	private static int _suCount;

	private static int[] _spG = new int[64];

	private static int[] _spFrom = new int[64];

	private static int[] _spTo = new int[64];

	private static int _spCount;

	private static bool _spTris;

	private static readonly Action<int> _planesChunk = PlanesChunk;

	private static SbSkinUnderGroups _spGroups;

	private static SbSkinApplier _spBody;

	private static int[] _pp = new int[1024];

	private static readonly Action<int> _pullChunk = PullChunk;
    internal static bool ContactUnderEnabled = true;

	internal static int StatUnderPulled;

	internal static float StatUnderMs;

	internal static string StatUnderPairPhases = "";

	private static readonly Dictionary<SkinnedMeshRenderer, int> _clothSlot = new Dictionary<SkinnedMeshRenderer, int>();

	private static readonly List<SbSkinRegion> _uInR = new List<SbSkinRegion>();

	private static readonly List<SbSkinRegion> _uOutR = new List<SbSkinRegion>();

	private static readonly List<SbSkinRegion> _uGone = new List<SbSkinRegion>();

	private static readonly List<int> _uInG = new List<int>();

	private static readonly List<int> _uOutG = new List<int>();

	private static readonly Dictionary<SbSkinRegion, int> _uOutOf = new Dictionary<SbSkinRegion, int>();

	private static float DispActiveThresholdSq
	{
		get
		{
			if (_dispThrSq < 0f)
			{
				float num = SbUnits.Len(5.0000002E-05f);
				_dispThrSq = num * num;
			}
			return _dispThrSq;
		}
	}

	internal static bool WorkerHangFatal { get; private set; }

	internal static bool ClearClothRegionsForRebind(SbChara owner, SkinnedMeshRenderer smr)
	{
		JoinPipelinedJobs();
		ClearJobRefs();
		UnderReleased(smr);
		if (!_appliers.TryGetValue(smr, out var value) || value == null)
		{
			return false;
		}
		SbSkinPipe pipe = owner.Pipe;
		for (int i = 0; i < pipe.ClothAppliers.Count && i < pipe.ClothSmrs.Count; i++)
		{
			if (pipe.ClothAppliers[i] == value)
			{
				pipe.ClothSmrs[i] = null;
			}
		}
		value.Regions.Clear();
		value.Built = false;
		return true;
	}

	private static void ClothRowsPrepare(SbSkinApplier body)
	{
		if (body == null || !body.Built || body.VertToLocalIdxArr == null || body.LastDispWorldAtVert == null)
		{
			return;
		}
		for (int i = 0; i < _clothAppliersThisFrame.Count; i++)
		{
			SbSkinApplier sbSkinApplier = _clothAppliersThisFrame[i];
			for (int j = 0; j < sbSkinApplier.Regions.Count; j++)
			{
				SbSkinRegion sbSkinRegion = sbSkinApplier.Regions[j];
				if (sbSkinRegion.IsCloth && sbSkinRegion.ClothNbrStart != null)
				{
					SbClothRows sbClothRows = sbSkinRegion.ClothRows;
					if (sbClothRows == null || sbClothRows.Body != body || sbClothRows.V2L != body.VertToLocalIdxArr || sbClothRows.Signature != body.AskinTableSignature || sbClothRows.DispLength != body.LastDispWorldAtVert.Length || sbClothRows.RegionCount != body.Regions.Count)
					{
						sbClothRows = (sbSkinRegion.ClothRows = BuildClothRows(body, sbSkinRegion));
					}
					if (sbClothRows.Caches == null || sbClothRows.Caches.Length != body.Regions.Count)
					{
						sbClothRows.Caches = new Vector3[body.Regions.Count][];
					}
					if (sbSkinRegion.ClothPushRaw != null && (sbClothRows.Pushes == null || sbClothRows.Pushes.Length != sbSkinRegion.ClothPushRaw.Length))
					{
						sbClothRows.Pushes = new bool[sbSkinRegion.ClothPushRaw.Length];
					}
					for (int k = 0; k < sbClothRows.Caches.Length; k++)
					{
						sbClothRows.Caches[k] = body.Regions[k].PureSkinPosCache;
					}
					sbClothRows.AnyPush = false;
					sbClothRows.Ready = false;
				}
			}
		}
	}

	private static string RowMm(Vector3 v)
	{
		return "(" + SbUnits.LenToMm(v.x).ToString("F1") + " " + SbUnits.LenToMm(v.y).ToString("F1") + " " + SbUnits.LenToMm(v.z).ToString("F1") + ")";
	}

	/// <summary>Self-test (clothrow GARMENT VERTEX): what moves one garment
	/// vertex this frame - the body field, the ride on the skin it is bound
	/// to, what cuts the ride, and the skin's own motion at the three bound
	/// vertices.</summary>
	internal static string ClothRowInfo(SkinnedMeshRenderer bodySmr, SkinnedMeshRenderer clothSmr, int meshVertex)
	{
		JoinPipelinedJobs();
		SbSkinApplier body = GetApplier(bodySmr);
		SbSkinApplier cloth = GetApplier(clothSmr);
		SbOriginalMeshData clothOrig = SbSoft.GetOriginal(clothSmr);
		if (body == null || cloth == null || clothOrig == null || body.LastDispWorldAtVert == null || body.VertToLocalIdxArr == null)
		{
			return "no garment follow";
		}
		Vector3[] shown = body.LastDispWorldAtVert;
		int[] v2l = body.VertToLocalIdxArr;
		StringBuilder sb = new StringBuilder();
		foreach (SbSkinRegion region in cloth.Regions)
		{
			if (region == null || !region.IsCloth || region.ClothFollowLocalIdx == null || region.ClothNbrStart == null || region.VertToLocalIdx == null || !region.VertToLocalIdx.TryGetValue(meshVertex, out var local))
			{
				continue;
			}
			int row = Array.IndexOf(region.ClothFollowLocalIdx, local);
			SbClothRows rows = (row >= 0) ? ClothRowsFor(region, body) : null;
			if (rows == null)
			{
				continue;
			}
			Vector3 field = ClothRowsField(rows, region, row, shown);
			float over = 0f;
			float gapFade = (region.ClothFollowGap0 != null) ? ClothRowsGapFade(rows, region, clothOrig, row, local, meshVertex, out over) : 1f;
			Vector3 delta = ClothBoundDelta(region, row, body, field);
			sb.Append(" | kind ").Append(region.ClothSpatialKind).Append(" row ").Append(row)
				.Append(" follow ").Append(region.ClothFollowT[row].ToString("F2"))
				.Append(" gap fade ").Append(gapFade.ToString("F2"))
				.Append(" bound gap ").Append((region.ClothFollowGap0 != null) ? SbUnits.LenToMm(region.ClothFollowGap0[row]).ToString("F1") : "-")
				.Append(" height ").Append((region.ClothFollowS0 != null) ? SbUnits.LenToMm(region.ClothFollowS0[row]).ToString("F1") : "-")
				.Append(" mm, ride by distance ").Append(ClothBoundShareRaw(region, row).ToString("F2"))
				.Append(" seam fade ").Append((region.ClothBoundFade != null) ? region.ClothBoundFade[row].ToString("F2") : "-")
				.Append(" over ").Append(SbUnits.LenToMm(over).ToString("F1"))
				.Append(" mm ride kept ").Append(ClothRideKeep(over).ToString("F2"))
				.Append(" field ").Append(RowMm(field)).Append(" ride adds ").Append(RowMm(delta * ClothRideKeep(over)))
				.Append(" bound skin");
			for (int k = 0; k < 3; k++)
			{
				int bv = (k == 0) ? region.ClothFollowBodyVert0[row] : ((k == 1) ? region.ClothFollowBodyVert1[row] : region.ClothFollowBodyVert2[row]);
				float bw = (k == 0) ? region.ClothFollowW0[row] : ((k == 1) ? region.ClothFollowW1[row] : region.ClothFollowW2[row]);
				int bl = (bv >= 0 && bv < v2l.Length) ? v2l[bv] : (-1);
				sb.Append(' ').Append(bv).Append('x').Append(bw.ToString("F2")).Append((bl >= 0 && bl < shown.Length) ? RowMm(shown[bl]) : "(still)");
			}
		}
		int cl = (cloth.VertToLocalIdxArr != null && meshVertex >= 0 && meshVertex < cloth.VertToLocalIdxArr.Length) ? cloth.VertToLocalIdxArr[meshVertex] : (-1);
		if (cl >= 0 && cloth.LastDispWorldAtVert != null && cl < cloth.LastDispWorldAtVert.Length)
		{
			sb.Insert(0, "moved " + RowMm(cloth.LastDispWorldAtVert[cl]));
		}
		return (sb.Length > 0) ? sb.ToString() : "not a followed vertex";
	}

	/// <summary>Self-test (skinheld): the skin one garment holds under
	/// itself, counted by body part.</summary>
	internal static string SkinHeldInfo(SkinnedMeshRenderer bodySmr, SkinnedMeshRenderer clothSmr)
	{
		JoinPipelinedJobs();
		SbSkinApplier body = GetApplier(bodySmr);
		SbSkinApplier cloth = GetApplier(clothSmr);
		if (body == null || cloth == null || body.VertToLocalIdxArr == null || body.AskinRegionOfVert == null)
		{
			return "nothing held";
		}
		int[] v2l = body.VertToLocalIdxArr;
		StringBuilder sb = new StringBuilder();
		foreach (SbSkinRegion region in cloth.Regions)
		{
			if (region == null || !region.IsCloth || region.SkinUnderBody == null)
			{
				continue;
			}
			Dictionary<string, int> parts = new Dictionary<string, int>();
			foreach (int v in region.SkinUnderBody)
			{
				int l = (v >= 0 && v < v2l.Length) ? v2l[v] : (-1);
				if (l < 0 || l >= body.AskinRegionOfVert.Length)
				{
					continue;
				}
				int ri = body.AskinRegionOfVert[l];
				SbSkinRegion part = (ri >= 0 && ri < body.Regions.Count) ? body.Regions[ri] : null;
				string key = (part != null && part.Bulk != null && part.Bulk.GroupKey != null) ? part.Bulk.GroupKey : "-";
				parts.TryGetValue(key, out var n);
				parts[key] = n + 1;
			}
			sb.Append(" | kind ").Append(region.ClothSpatialKind).Append(" holds ").Append(region.SkinUnderBody.Length).Append(':');
			foreach (KeyValuePair<string, int> it in parts)
			{
				sb.Append(' ').Append(it.Key).Append('=').Append(it.Value);
			}
		}
		return (sb.Length > 0) ? sb.ToString() : "nothing held";
	}

	private static SbClothRows ClothRowsFor(SbSkinRegion region, SbSkinApplier body)
	{
		SbClothRows clothRows = region.ClothRows;
		if (clothRows == null || clothRows.Body != body || clothRows.V2L != body.VertToLocalIdxArr || clothRows.Signature != body.AskinTableSignature || body.LastDispWorldAtVert == null || clothRows.DispLength != body.LastDispWorldAtVert.Length || clothRows.Caches == null || clothRows.Caches.Length != body.Regions.Count || (region.ClothPushRaw != null && (clothRows.Pushes == null || clothRows.Pushes.Length != region.ClothPushRaw.Length)))
		{
			return null;
		}
		return clothRows;
	}

	private static SbClothRows BuildClothRows(SbSkinApplier body, SbSkinRegion region)
	{
		int[] vertToLocalIdxArr = body.VertToLocalIdxArr;
		int dispLength = body.LastDispWorldAtVert.Length;
		SbClothRows sbClothRows = new SbClothRows
		{
			Body = body,
			V2L = vertToLocalIdxArr,
			Signature = body.AskinTableSignature,
			DispLength = dispLength,
			RegionCount = body.Regions.Count
		};
		ResolveBodyRows(region.ClothNbrStart, region.ClothNbrVert, region.ClothNbrW, vertToLocalIdxArr, dispLength, out sbClothRows.NbrStart, out sbClothRows.NbrLocal, out sbClothRows.NbrW);
		if (region.ClothNodeStart != null)
		{
			ResolveBodyRows(region.ClothNodeStart, region.ClothNodeVert, region.ClothNodeW, vertToLocalIdxArr, dispLength, out sbClothRows.NodeStart, out sbClothRows.NodeLocal, out sbClothRows.NodeW);
		}
		int num = region.ClothFollowLocalIdx.Length;
		sbClothRows.AnchorRegion = new int[3 * num];
		sbClothRows.AnchorLocal = new int[3 * num];
		for (int i = 0; i < num; i++)
		{
			ResolveAnchor(body, region.ClothFollowBodyVert0[i], region.ClothFollowW0[i], out sbClothRows.AnchorRegion[3 * i], out sbClothRows.AnchorLocal[3 * i]);
			ResolveAnchor(body, region.ClothFollowBodyVert1[i], region.ClothFollowW1[i], out sbClothRows.AnchorRegion[3 * i + 1], out sbClothRows.AnchorLocal[3 * i + 1]);
			ResolveAnchor(body, region.ClothFollowBodyVert2[i], region.ClothFollowW2[i], out sbClothRows.AnchorRegion[3 * i + 2], out sbClothRows.AnchorLocal[3 * i + 2]);
		}
		return sbClothRows;
	}

	private static void ResolveBodyRows(int[] start, int[] vert, float[] w, int[] v2l, int dispLength, out int[] outStart, out int[] outLocal, out float[] outW)
	{
		int num = start.Length - 1;
		int num2 = 0;
		outStart = new int[num + 1];
		int[] array = new int[start[num]];
		for (int i = 0; i < num; i++)
		{
			outStart[i] = num2;
			int j = start[i];
			for (int num3 = start[i + 1]; j < num3; j++)
			{
				int num4 = vert[j];
				if (num4 < 0 || w[j] <= 0f || num4 >= v2l.Length)
				{
					array[j] = -1;
					continue;
				}
				int num5 = v2l[num4];
				array[j] = ((num5 >= 0 && num5 < dispLength) ? num5 : (-1));
				if (array[j] >= 0)
				{
					num2++;
				}
			}
		}
		outStart[num] = num2;
		outLocal = new int[num2];
		outW = new float[num2];
		int k = 0;
		int num6 = 0;
		for (; k < array.Length; k++)
		{
			if (array[k] >= 0)
			{
				outLocal[num6] = array[k];
				outW[num6] = w[k];
				num6++;
			}
		}
	}

	private static void ResolveAnchor(SbSkinApplier body, int v, float w, out int region, out int local)
	{
		region = -1;
		local = -1;
		if (w <= 0f || v < 0 || v >= body.VertToLocalIdxArr.Length)
		{
			return;
		}
		int num = body.VertToLocalIdxArr[v];
		if (num >= 0 && body.AskinRegionOfVert != null && num < body.AskinRegionOfVert.Length)
		{
			int num2 = body.AskinRegionOfVert[num];
			int num3 = body.AskinLocalOfVert[num];
			if (num2 >= 0 && num2 < body.Regions.Count && num3 >= 0)
			{
				region = num2;
				local = num3;
			}
		}
	}

	private static void ClothRowsNodes(SbClothRows rows, SbSkinApplier body, SbSkinRegion region, int from, int to)
	{
		Vector3[] clothNodeDisp = region.ClothNodeDisp;
		if (rows.NodeStart == null || clothNodeDisp == null)
		{
			return;
		}
		Vector3[] lastDispWorldAtVert = body.LastDispWorldAtVert;
		int[] nodeStart = rows.NodeStart;
		int[] nodeLocal = rows.NodeLocal;
		float[] nodeW = rows.NodeW;
		for (int i = from; i < to; i++)
		{
			float num = 0f;
			float num2 = 0f;
			float num3 = 0f;
			int j = nodeStart[i];
			for (int num4 = nodeStart[i + 1]; j < num4; j++)
			{
				float num5 = nodeW[j];
				Vector3 vector = lastDispWorldAtVert[nodeLocal[j]];
				num += vector.x * num5;
				num2 += vector.y * num5;
				num3 += vector.z * num5;
			}
			clothNodeDisp[i] = new Vector3(num, num2, num3);
		}
	}

	private static Vector3 ClothRowsField(SbClothRows rows, SbSkinRegion region, int j, Vector3[] bodyDisp)
	{
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		int[] nbrLocal = rows.NbrLocal;
		float[] nbrW = rows.NbrW;
		int i = rows.NbrStart[j];
		for (int num4 = rows.NbrStart[j + 1]; i < num4; i++)
		{
			float num5 = nbrW[i];
			Vector3 vector = bodyDisp[nbrLocal[i]];
			num += vector.x * num5;
			num2 += vector.y * num5;
			num3 += vector.z * num5;
		}
		if (region.ClothNodeRowStart != null)
		{
			Vector3[] clothNodeDisp = region.ClothNodeDisp;
			int[] clothNodeRowRef = region.ClothNodeRowRef;
			float[] clothNodeRowW = region.ClothNodeRowW;
			int k = region.ClothNodeRowStart[j];
			for (int num6 = region.ClothNodeRowStart[j + 1]; k < num6; k++)
			{
				float num7 = clothNodeRowW[k];
				Vector3 vector2 = clothNodeDisp[clothNodeRowRef[k]];
				num += vector2.x * num7;
				num2 += vector2.y * num7;
				num3 += vector2.z * num7;
			}
		}
		return new Vector3(num, num2, num3);
	}

	/// <summary>How much of a garment row moves with the skin it is bound to
	/// instead of with the body field: all of it up to 8 mm from the skin
	/// (or 3 mm inside it), none from 25 mm (10 mm inside), none with no
	/// bound triangle. The distance is the one to the bound point
	/// (ClothFollowGap0), not the height over the triangle's plane, which
	/// stays small beside the triangle. ClothBoundFade takes the ride off
	/// cloth that bridges a crease.</summary>
	private static float ClothBoundShare(SbSkinRegion region, int j)
	{
		float share = ClothBoundShareRaw(region, j);
		float[] fade = region.ClothBoundFade;
		return (fade != null) ? (share * fade[j]) : share;
	}

	private static float ClothBoundShareRaw(SbSkinRegion region, int j)
	{
		if (region.ClothNbrStart == null || region.ClothFollowS0 == null || region.ClothFollowBodyVert0[j] < 0)
		{
			return 0f;
		}
		float s0 = region.ClothFollowS0[j];
		float d = Mathf.Abs(s0);
		float[] gap0 = region.ClothFollowGap0;
		if (gap0 != null && gap0[j] > d)
		{
			d = gap0[j];
		}
		if (!(s0 > 0f))
		{
			return ClothInsideOn((s0 < 0f) ? (0f - d) : 0f);
		}
		float near = SbUnits.Len(ClothRideNearM);
		float far = SbUnits.Len(ClothRideFarM);
		if (d >= far)
		{
			return 0f;
		}
		if (d <= near)
		{
			return 1f;
		}
		float t = (far - d) / (far - near);
		return t * t * (3f - 2f * t);
	}

	/// <summary>How much of its skin ride (ClothBoundDelta) a garment row
	/// keeps in a pose that took it away from the skin it is bound to: all of
	/// it within 5 mm of its bound distance, none from 20 mm. A skirt bound
	/// on the thigh it lay on and lifted off it by the pose moves with the
	/// body field, as the cloth around it does.</summary>
	private static float ClothRideKeep(float over)
	{
		float near = SbUnits.Len(0.005f);
		float far = SbUnits.Len(0.02f);
		if (!(over > near))
		{
			return 1f;
		}
		if (over >= far)
		{
			return 0f;
		}
		float t = (far - over) / (far - near);
		return t * t * (3f - 2f * t);
	}

	/// <summary>Builds SbSkinRegion.ClothBoundFade. A garment edge whose two
	/// ends are bound to places on the body over 1.5 times the edge apart
	/// spans more skin than its own length - cloth bridging a cleavage or
	/// lying in a fold, its ends on two sides. Riding the skin, such an edge
	/// takes the whole difference of the two sides' motion on itself: the
	/// rows within 2.5 cm of it go back to the body field, which is one
	/// smooth motion for both sides.</summary>
	private static float[] ClothBoundFadeOf(SbSkinRegion region, int[] clothTris, Vector3[] clothPos, Vector3[] bodyPos)
	{
		int[] rowLocal = region.ClothFollowLocalIdx;
		int[] bv0 = region.ClothFollowBodyVert0;
		int[] bv1 = region.ClothFollowBodyVert1;
		int[] bv2 = region.ClothFollowBodyVert2;
		Dictionary<int, int> localOf = region.VertToLocalIdx;
		if (clothTris == null || clothPos == null || bodyPos == null || rowLocal == null || bv0 == null || bv1 == null || bv2 == null || localOf == null)
		{
			return null;
		}
		int rows = rowLocal.Length;
		int[] rowOfLocal = new int[region.VertIdx.Length];
		for (int i = 0; i < rowOfLocal.Length; i++)
		{
			rowOfLocal[i] = -1;
		}
		Vector3[] anchor = new Vector3[rows];
		bool[] bound = new bool[rows];
		bool[] rides = new bool[rows];
		for (int r = 0; r < rows; r++)
		{
			if (rowLocal[r] >= 0 && rowLocal[r] < rowOfLocal.Length)
			{
				rowOfLocal[rowLocal[r]] = r;
			}
			int a = bv0[r];
			int b = bv1[r];
			int c = bv2[r];
			if (a < 0 || b < 0 || c < 0 || a >= bodyPos.Length || b >= bodyPos.Length || c >= bodyPos.Length)
			{
				continue;
			}
			anchor[r] = bodyPos[a] * region.ClothFollowW0[r] + bodyPos[b] * region.ClothFollowW1[r] + bodyPos[c] * region.ClothFollowW2[r];
			bound[r] = true;
			rides[r] = ClothBoundShareRaw(region, r) > 0f;
		}
		float slack = SbUnits.Len(0.001f);
		bool[] seam = new bool[rows];
		int seams = 0;
		for (int t = 0; t + 2 < clothTris.Length; t += 3)
		{
			for (int e = 0; e < 3; e++)
			{
				int va = clothTris[t + e];
				int vb = clothTris[t + (e + 1) % 3];
				if (va < 0 || vb < 0 || va >= clothPos.Length || vb >= clothPos.Length || !localOf.TryGetValue(va, out var la) || !localOf.TryGetValue(vb, out var lb) || la < 0 || lb < 0 || la >= rowOfLocal.Length || lb >= rowOfLocal.Length)
				{
					continue;
				}
				int ra = rowOfLocal[la];
				int rb = rowOfLocal[lb];
				if (ra < 0 || rb < 0 || !bound[ra] || !bound[rb] || (!rides[ra] && !rides[rb]))
				{
					continue;
				}
				if ((anchor[ra] - anchor[rb]).magnitude > 1.5f * (clothPos[va] - clothPos[vb]).magnitude + slack)
				{
					if (!seam[ra])
					{
						seam[ra] = true;
						seams++;
					}
					if (!seam[rb])
					{
						seam[rb] = true;
						seams++;
					}
				}
			}
		}
		if (seams == 0)
		{
			return null;
		}
		float reach = SbUnits.Len(0.025f);
		Vector3[] seamPos = new Vector3[seams];
		int n = 0;
		for (int r = 0; r < rows; r++)
		{
			if (seam[r])
			{
				seamPos[n++] = clothPos[region.VertIdx[rowLocal[r]]];
			}
		}
		Dictionary<long, List<int>> hash = BuildSpatialHash(seamPos, reach);
		float[] fade = new float[rows];
		for (int r = 0; r < rows; r++)
		{
			fade[r] = 1f;
			if (!rides[r])
			{
				continue;
			}
			Vector3 p = clothPos[region.VertIdx[rowLocal[r]]];
			int cx = Mathf.FloorToInt(p.x / reach);
			int cy = Mathf.FloorToInt(p.y / reach);
			int cz = Mathf.FloorToInt(p.z / reach);
			float best = reach * reach;
			for (int dx = -1; dx <= 1; dx++)
			{
				for (int dy = -1; dy <= 1; dy++)
				{
					for (int dz = -1; dz <= 1; dz++)
					{
						if (!hash.TryGetValue(CellKey(cx + dx, cy + dy, cz + dz), out var cell))
						{
							continue;
						}
						for (int k = 0; k < cell.Count; k++)
						{
							float d2 = (seamPos[cell[k]] - p).sqrMagnitude;
							if (d2 < best)
							{
								best = d2;
							}
						}
					}
				}
			}
			float x = Mathf.Sqrt(best) / reach;
			fade[r] = x * x * (3f - 2f * x);
		}
		return fade;
	}

	/// <summary>What takes a garment row from the body field to the skin it
	/// is bound to: the shown motion of its three corners less the field, by
	/// ClothBoundShare. A tight garment moves with its own skin, whole: the
	/// field is an average over everything within Clothes reach - around a
	/// breast, the still torso too - so it carries a garment only part of
	/// the way of a breast pushed aside (two thirds at a reach of 25 cm) and
	/// slides it over the skin. The floors measure a garment point
	/// from the plane of its bound triangle, and a point that slid off a
	/// small steep one - a nipple's - is taken for inside the skin and pushed
	/// out into a ridge.</summary>
	private static Vector3 ClothBoundDelta(SbSkinRegion region, int j, SbSkinApplier body, Vector3 field)
	{
		float share = ClothBoundShare(region, j);
		if (!(share > 0f))
		{
			return Vector3.zero;
		}
		int[] v2l = body.VertToLocalIdxArr;
		Vector3[] shown = body.LastDispWorldAtVert;
		float x = 0f;
		float y = 0f;
		float z = 0f;
		AccumBodyDispF(ref x, ref y, ref z, region.ClothFollowBodyVert0[j], region.ClothFollowW0[j], v2l, shown);
		AccumBodyDispF(ref x, ref y, ref z, region.ClothFollowBodyVert1[j], region.ClothFollowW1[j], v2l, shown);
		AccumBodyDispF(ref x, ref y, ref z, region.ClothFollowBodyVert2[j], region.ClothFollowW2[j], v2l, shown);
		Vector3[] fine = (body.ContactClothOn ? body.ContactFineAtVert : null);
		if (fine != null)
		{
			AccumBodyDispF(ref x, ref y, ref z, region.ClothFollowBodyVert0[j], region.ClothFollowW0[j], v2l, fine);
			AccumBodyDispF(ref x, ref y, ref z, region.ClothFollowBodyVert1[j], region.ClothFollowW1[j], v2l, fine);
			AccumBodyDispF(ref x, ref y, ref z, region.ClothFollowBodyVert2[j], region.ClothFollowW2[j], v2l, fine);
		}
		return new Vector3((x - field.x) * share, (y - field.y) * share, (z - field.z) * share);
	}

	private static void ClothRowsPush(SbClothRows rows, SbSkinApplier body, SbSkinRegion region, SbOriginalMeshData clothOrig, int from, int to)
	{
		int[] clothPushSample = region.ClothPushSample;
		Vector3[] clothPushRaw = region.ClothPushRaw;
		if (clothPushSample == null || clothPushRaw == null || rows.Pushes == null || rows.Pushes.Length != clothPushRaw.Length)
		{
			return;
		}
		Vector3[] lastDispWorldAtVert = body.LastDispWorldAtVert;
		bool[] pushes = rows.Pushes;
		float b = SbUnits.Len(0.0003f);
		bool flag = false;
		for (int i = from; i < to; i++)
		{
			clothPushRaw[i] = Vector3.zero;
			pushes[i] = false;
			int num = clothPushSample[i];
			float num2 = region.ClothFollowS0[num];
			float num3 = ((num2 > 0f) ? 0f : ClothInsideOn(num2));
			if ((!(num2 > 0f) && !(num3 > 0f)) || !BodyPureNow(body, region.ClothFollowBodyVert0[num], out var a, out var da) || !BodyPureNow(body, region.ClothFollowBodyVert1[num], out var b2, out var db) || !BodyPureNow(body, region.ClothFollowBodyVert2[num], out var c, out var dc))
			{
				continue;
			}
			float num4 = region.ClothFollowW0[num];
			float num5 = region.ClothFollowW1[num];
			float num6 = region.ClothFollowW2[num];
			int num7 = region.ClothFollowLocalIdx[num];
			int num8 = region.VertIdx[num7];
			Vector3 vector = region.AskinCache[num7].MultiplyPoint3x4(clothOrig.Vertices[num8]);
			Vector3 rhs = Vector3.Cross(b2 - a, c - a);
			float magnitude = rhs.magnitude;
			if (magnitude < 1E-12f)
			{
				continue;
			}
			float num9 = Vector3.Dot(vector - (a * num4 + b2 * num5 + c * num6), rhs) * (region.ClothFollowNSign / magnitude);
			if (!(num9 > 0f) && !(num3 > 0f))
			{
				continue;
			}
			float rideKeep = ((region.ClothFollowGap0 != null) ? ClothRideKeep((vector - (a * num4 + b2 * num5 + c * num6)).magnitude - region.ClothFollowGap0[num]) : 1f);
			a += da;
			b2 += db;
			c += dc;
			if (body.ContactClothOn)
			{
				ContactSkinShown(body, region, num, ref a, ref b2, ref c, ref da, ref db, ref dc);
			}
			Vector3 vector3 = Vector3.Cross(b2 - a, c - a);
			float magnitude2 = vector3.magnitude;
			if (!(magnitude2 < 1E-12f))
			{
				vector3 *= region.ClothFollowNSign / magnitude2;
				Vector3 vector4 = (rows.Ready ? rows.Field[num] : ClothRowsField(rows, region, num, lastDispWorldAtVert));
				vector4 += (rows.Ready ? rows.Delta[num] : ClothBoundDelta(region, num, body, vector4)) * rideKeep;
				Vector3 vector5 = vector + vector4;
				Vector3 vector6 = ClothTightMove(region, num, vector4, vector3, da, db, dc, num4, num5, num6);
				if (num3 > 0f)
				{
					clothPushRaw[i] = vector6 + ClothInsideMove(vector4, vector3, da, db, dc, num4, num5, num6, num3);
				}
				else
				{
					vector5 += vector6;
					float num10 = Vector3.Dot(vector5 - (a * num4 + b2 * num5 + c * num6), vector3);
					float num11 = Mathf.Max(0.5f * num9, b);
					clothPushRaw[i] = ((num10 < num11) ? (vector6 + vector3 * (num11 - num10)) : vector6);
				}
				if (clothPushRaw[i].x != 0f || clothPushRaw[i].y != 0f || clothPushRaw[i].z != 0f)
				{
					pushes[i] = true;
					flag = true;
				}
			}
		}
		if (flag)
		{
			rows.AnyPush = true;
		}
	}

	private static float ClothRowsGapFade(SbClothRows rows, SbSkinRegion region, SbOriginalMeshData clothOrig, int j, int li, int meshV, out float over)
	{
		over = 0f;
		Vector3 zero = Vector3.zero;
		float num = 0f;
		Vector3[][] caches = rows.Caches;
		for (int i = 0; i < 3; i++)
		{
			int num2 = rows.AnchorRegion[3 * j + i];
			if (num2 >= 0)
			{
				Vector3[] array = caches[num2];
				int num3 = rows.AnchorLocal[3 * j + i];
				if (array != null && num3 < array.Length)
				{
					float num4 = i switch
					{
						1 => region.ClothFollowW1[j], 
						0 => region.ClothFollowW0[j], 
						_ => region.ClothFollowW2[j], 
					};
					zero += array[num3] * num4;
					num += num4;
				}
			}
		}
		if (num <= 1E-06f)
		{
			return 1f;
		}
		float num5 = (region.AskinCache[li].MultiplyPoint3x4(clothOrig.Vertices[meshV]) - zero / num).magnitude - region.ClothFollowGap0[j];
		over = num5;
		float num6 = region.ClothFollowDistance * (1f / 3f);
		if (num5 <= num6)
		{
			return 1f;
		}
		return Smooth01((region.ClothFollowDistance - num5) / (region.ClothFollowDistance - num6));
	}

	private static bool ClothRowsFollow(SbSkinApplier bodyApplier, SbSkinApplier clothApplier, SbSkinRegion region, SbOriginalMeshData clothOrig, float maxDispUnits, int start, int end, ref int appliedCount, ref float maxDispMm, ref int clampCount, ref float clampPeakMm, bool cachedInverse)
	{
		SbClothRows sbClothRows = ClothRowsFor(region, bodyApplier);
		if (sbClothRows == null)
		{
			return false;
		}
		int[] clothFollowLocalIdx = region.ClothFollowLocalIdx;
		bool[] clothFollowSkip = region.ClothFollowSkip;
		Vector3[] lastDispWorldAtVert = bodyApplier.LastDispWorldAtVert;
		Vector3[] clothPushRaw = region.ClothPushRaw;
		int[] clothPushRef = region.ClothPushRef;
		float[] clothPushW = region.ClothPushW;
		bool anyPush = sbClothRows.AnyPush;
		bool[] pushes = sbClothRows.Pushes;
		bool contactClothOn = bodyApplier.ContactClothOn;
		Vector3[] bodyDisp = (contactClothOn ? bodyApplier.ContactShownDisp : lastDispWorldAtVert);
		bool ready = sbClothRows.Ready;
		for (int i = start; i < end; i++)
		{
			if (clothFollowSkip != null && clothFollowSkip[i])
			{
				continue;
			}
			int num = clothFollowLocalIdx[i];
			int num2 = region.VertIdx[num];
			Vector3 vector = (ready ? sbClothRows.Field[i] : ClothRowsField(sbClothRows, region, i, lastDispWorldAtVert));
			float num9 = region.ClothFollowT[i];
			float over = 0f;
			if (region.ClothFollowGap0 != null)
			{
				num9 *= ClothRowsGapFade(sbClothRows, region, clothOrig, i, num, num2, out over);
			}
			vector += (ready ? sbClothRows.Delta[i] : ClothBoundDelta(region, i, bodyApplier, vector)) * ClothRideKeep(over);
			if (anyPush)
			{
				float num3 = 0f;
				float num4 = 0f;
				float num5 = 0f;
				int j = region.ClothPushStart[i];
				for (int num6 = region.ClothPushStart[i + 1]; j < num6; j++)
				{
					int num7 = clothPushRef[j];
					if (pushes[num7])
					{
						float num8 = clothPushW[j];
						Vector3 vector2 = clothPushRaw[num7];
						num3 += vector2.x * num8;
						num4 += vector2.y * num8;
						num5 += vector2.z * num8;
					}
				}
				vector += new Vector3(num3, num4, num5) * region.ClothCoverage[i];
			}
			num9 *= ContactArmKeepOf(bodyApplier, region, i);
			Vector3 vector3 = vector * num9;
			if (region.ClothTightNormal != null)
			{
				vector3 = ClothTightFloor(region, i, num, vector3, bodyApplier.VertToLocalIdxArr, bodyDisp);
			}
			if (maxDispUnits > 0f)
			{
				float magnitude = vector3.magnitude;
				if (magnitude > maxDispUnits)
				{
					float num10 = SbUnits.LenToMm(magnitude);
					if (num10 > clampPeakMm)
					{
						clampPeakMm = num10;
					}
					clampCount++;
					vector3 *= maxDispUnits / magnitude;
				}
			}
			vector3 = ClothSkinFloor(bodyApplier, region, i, region.AskinCache[num].MultiplyPoint3x4(clothOrig.Vertices[num2]), vector3, bodyDisp);
			Vector3 vector4 = (cachedInverse ? MulVector3x3(ref region.AskinInvCache[num], vector3) : InverseSkinVector(ref region.AskinCache[num], vector3));
			clothApplier.WorkVerts[num2] = clothOrig.BaseVertices[num2] + vector4;
			if (num2 >= 0 && num2 < clothApplier.VertToLocalIdxArr.Length)
			{
				int num11 = clothApplier.VertToLocalIdxArr[num2];
				if (num11 >= 0)
				{
					clothApplier.LastDispWorldAtVert[num11] = vector3;
				}
			}
			appliedCount++;
			float num12 = SbUnits.LenToMm(vector3.magnitude);
			if (num12 > maxDispMm)
			{
				maxDispMm = num12;
			}
		}
		return true;
	}

	private static float ClothBodyLimit(float limitUnits, SbSkinApplier body)
	{
		if (limitUnits <= 0f || body == null || body.LastDispWorldAtVert == null)
		{
			return limitUnits;
		}
		int dispStamp = body.DispStamp;
		if (body.ClothMaxStamp != dispStamp)
		{
			Vector3[] lastDispWorldAtVert = body.LastDispWorldAtVert;
			float num = 0f;
			for (int i = 0; i < lastDispWorldAtVert.Length; i++)
			{
				float num2 = lastDispWorldAtVert[i].x * lastDispWorldAtVert[i].x + lastDispWorldAtVert[i].y * lastDispWorldAtVert[i].y + lastDispWorldAtVert[i].z * lastDispWorldAtVert[i].z;
				if (num2 > num)
				{
					num = num2;
				}
			}
			body.ClothMaxUnits = (float)Math.Sqrt(num);
			body.ClothMaxStamp = dispStamp;
		}
		float num3 = body.ClothMaxUnits;
		if (body.ContactClothOn && body.ContactShownMax > num3)
		{
			num3 = body.ContactShownMax;
		}
		float num4 = num3 * 1.05f + SbUnits.Len(0.01f);
		if (!(num4 > limitUnits))
		{
			return limitUnits;
		}
		return num4;
	}

	private static Vector3 ContactPartAtVertex(SbTissueField[] fields, bool[] enabled, int vertex)
	{
		Vector3 zero = Vector3.zero;
		int num = 0;
		for (int i = 0; i < fields.Length; i++)
		{
			if (enabled[i] && !(fields[i].Units <= 0f) && fields[i].Flow.Rounded && fields[i].Volume != null)
			{
				bool own;
				Vector3 vector = fields[i].Volume.ContactResidualAtVertex(vertex, out own);
				if (own)
				{
					zero += vector;
					num++;
				}
			}
		}
		if (num <= 0)
		{
			return Vector3.zero;
		}
		return zero / num;
	}

	private static void ContactClothPrepare(SbSkinApplier body)
	{
		if (body == null)
		{
			return;
		}
		body.ContactClothOn = false;
		body.ContactShownMax = 0f;
		// The time this clothes pass stands for (SbSkinApplier.ClothClock).
		double clothDt = (body.ClothClockAt < 0.0) ? 0.0 : (body.ClothClock - body.ClothClockAt);
		body.ClothClockAt = body.ClothClock;
		body.ClothPassDt = (float)Math.Max(0.0, Math.Min(0.25, clothDt));
		if (!body.Built || body.LastDispWorldAtVert == null || body.ContactDispAtVert == null || body.VertToLocalIdxArr == null)
		{
			ContactArmKeepStep(body);
			return;
		}
		int num = body.LastDispWorldAtVert.Length;
		Vector3[] lastDispWorldAtVert = body.LastDispWorldAtVert;
		Vector3[] contactDispAtVert = body.ContactDispAtVert;
		if (body.ContactFineAtVert == null || body.ContactFineAtVert.Length != num)
		{
			body.ContactFineAtVert = new Vector3[num];
			body.ContactShownDisp = new Vector3[num];
			body.ContactBreastCount = new byte[num];
		}
		Vector3[] contactFineAtVert = body.ContactFineAtVert;
		byte[] contactBreastCount = body.ContactBreastCount;
		Vector3[] contactShownDisp = body.ContactShownDisp;
		int[] vertToLocalIdxArr = body.VertToLocalIdxArr;
		Array.Clear(contactFineAtVert, 0, num);
		Array.Clear(contactBreastCount, 0, num);
		bool contactClothOn = false;
		for (int i = 0; i < body.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = body.Regions[i];
			if (sbSkinRegion == null || sbSkinRegion.VertIdx == null || sbSkinRegion.Bulk == null || !sbSkinRegion.Bulk.IsMune)
			{
				continue;
			}
			int[] vertIdx = sbSkinRegion.VertIdx;
			foreach (int num2 in vertIdx)
			{
				if (num2 >= 0 && num2 < vertToLocalIdxArr.Length)
				{
					int num3 = vertToLocalIdxArr[num2];
					if (num3 >= 0 && num3 < num && contactBreastCount[num3] < byte.MaxValue)
					{
						contactBreastCount[num3]++;
					}
				}
			}
		}
		bool flag = SbContactRefineMesh.ShowFine;
		for (int k = 0; k < body.Regions.Count && flag; k++)
		{
			SbSkinRegion sbSkinRegion2 = body.Regions[k];
			SbContactFineShown sbContactFineShown = ((sbSkinRegion2 != null) ? sbSkinRegion2.FineShown : null);
			if (sbContactFineShown == null || !sbContactFineShown.Any || sbSkinRegion2.VertIdx == null || sbSkinRegion2.AskinCache == null)
			{
				continue;
			}
			float edgeM;
			int levels;
			SbRefine sbRefine = SbContactRefineMesh.RefineOf(sbSkinRegion2, out edgeM, out levels);
			if (sbRefine == null || sbContactFineShown.N0 != sbRefine.N0 || sbContactFineShown.N != sbRefine.N)
			{
				continue;
			}
			int[] vertIdx2 = sbSkinRegion2.VertIdx;
			int num4 = Math.Min(vertIdx2.Length, Math.Min(sbContactFineShown.OrigOn.Length, sbSkinRegion2.AskinCache.Length));
			for (int l = 0; l < num4; l++)
			{
				if (!sbContactFineShown.OrigOn[l])
				{
					continue;
				}
				int num5 = vertIdx2[l];
				if (num5 < 0 || num5 >= vertToLocalIdxArr.Length)
				{
					continue;
				}
				int num6 = vertToLocalIdxArr[num5];
				if (num6 >= 0 && num6 < num)
				{
					Vector3 vector = sbSkinRegion2.AskinCache[l].MultiplyVector(sbContactFineShown.OrigBind[l]);
					if (contactBreastCount[num6] >= 2)
					{
						vector *= 0.5f;
					}
					contactFineAtVert[num6] += vector;
					contactClothOn = true;
				}
			}
		}
		float num7 = 0f;
		for (int num8 = 0; num8 < num; num8++)
		{
			Vector3 vector2 = lastDispWorldAtVert[num8];
			if (vector2.x == 0f && vector2.y == 0f && vector2.z == 0f)
			{
				contactDispAtVert[num8] = Vector3.zero;
			}
			else if (contactDispAtVert[num8].x != 0f || contactDispAtVert[num8].y != 0f || contactDispAtVert[num8].z != 0f)
			{
				contactClothOn = true;
			}
			Vector3 vector3 = (contactShownDisp[num8] = new Vector3(vector2.x + contactFineAtVert[num8].x, vector2.y + contactFineAtVert[num8].y, vector2.z + contactFineAtVert[num8].z));
			float num9 = vector3.x * vector3.x + vector3.y * vector3.y + vector3.z * vector3.z;
			if (num9 > num7)
			{
				num7 = num9;
			}
		}
		body.ContactShownMax = (float)Math.Sqrt(num7);
		body.ContactClothOn = contactClothOn;
		ContactArmKeepStep(body);
	}

	/// <summary>The garment's arm hold fades in or out over 0.13 s.</summary>
	private static void ContactArmKeepStep(SbSkinApplier body)
	{
		float num = 7.5f * body.ClothPassDt;
		float contactArmKeepT = body.ContactArmKeepT;
		body.ContactArmKeepT = (body.ContactClothOn ? Mathf.Min(1f, contactArmKeepT + num) : Mathf.Max(0f, contactArmKeepT - num));
	}

	private static float ContactArmKeepOf(SbSkinApplier body, SbSkinRegion region, int j)
	{
		float[] clothArmKeep = region.ClothArmKeep;
		float contactArmKeepT = body.ContactArmKeepT;
		if (clothArmKeep == null || !(contactArmKeepT > 0f))
		{
			return 1f;
		}
		return 1f - contactArmKeepT * (1f - clothArmKeep[j]);
	}

	private static float[] ClothArmKeepOf(SkinnedMeshRenderer smr, SbOriginalMeshData orig, int[] vertIdx, List<int> followLocal)
	{
		Transform[] array = ((smr != null) ? smr.bones : null);
		BoneWeight[] array2 = orig?.Weights;
		if (array == null || array2 == null || followLocal == null || vertIdx == null)
		{
			return null;
		}
		bool[] array3 = new bool[array.Length];
		bool flag = false;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] != null && IsArmBone(array[i].name))
			{
				array3[i] = true;
				flag = true;
			}
		}
		if (!flag)
		{
			return null;
		}
		float[] array4 = new float[followLocal.Count];
		bool flag2 = false;
		for (int j = 0; j < array4.Length; j++)
		{
			int num = followLocal[j];
			int num2 = ((num >= 0 && num < vertIdx.Length) ? vertIdx[num] : (-1));
			float num3 = 0f;
			if (num2 >= 0 && num2 < array2.Length)
			{
				BoneWeight boneWeight = array2[num2];
				if (boneWeight.boneIndex0 >= 0 && boneWeight.boneIndex0 < array3.Length && array3[boneWeight.boneIndex0])
				{
					num3 += boneWeight.weight0;
				}
				if (boneWeight.boneIndex1 >= 0 && boneWeight.boneIndex1 < array3.Length && array3[boneWeight.boneIndex1])
				{
					num3 += boneWeight.weight1;
				}
				if (boneWeight.boneIndex2 >= 0 && boneWeight.boneIndex2 < array3.Length && array3[boneWeight.boneIndex2])
				{
					num3 += boneWeight.weight2;
				}
				if (boneWeight.boneIndex3 >= 0 && boneWeight.boneIndex3 < array3.Length && array3[boneWeight.boneIndex3])
				{
					num3 += boneWeight.weight3;
				}
			}
			array4[j] = 1f - Mathf.Clamp01(num3);
			if (array4[j] < 1f)
			{
				flag2 = true;
			}
		}
		if (!flag2)
		{
			return null;
		}
		return array4;
	}

	private static bool IsArmBone(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		string text = name.ToLowerInvariant();
		if (text.Contains("shoulder"))
		{
			return false;
		}
		if (!text.Contains("_arm") && !text.Contains("forearm") && !text.Contains("_hand") && !text.Contains("_elbo") && !text.Contains("_wrist") && !text.Contains("_thumb0") && !text.Contains("_index0") && !text.Contains("_middle0") && !text.Contains("_ring0"))
		{
			return text.Contains("_little0");
		}
		return true;
	}

	private static void AccumBodyDispF(ref float x, ref float y, ref float z, int bodyVert, float w, int[] bodyVertToLocal, Vector3[] bodyDisp)
	{
		if (bodyVert >= 0 && !(w <= 0f) && bodyVertToLocal != null && bodyVert < bodyVertToLocal.Length)
		{
			int num = bodyVertToLocal[bodyVert];
			if (num >= 0 && num < bodyDisp.Length)
			{
				Vector3 vector = bodyDisp[num];
				x += vector.x * w;
				y += vector.y * w;
				z += vector.z * w;
			}
		}
	}

	private static void ContactSkinShown(SbSkinApplier body, SbSkinRegion region, int j, ref Vector3 a, ref Vector3 b, ref Vector3 c, ref Vector3 da, ref Vector3 db, ref Vector3 dc)
	{
		int[] vertToLocalIdxArr = body.VertToLocalIdxArr;
		Vector3[] contactFineAtVert = body.ContactFineAtVert;
		Vector3 sum = Vector3.zero;
		Vector3 sum2 = Vector3.zero;
		Vector3 sum3 = Vector3.zero;
		AccumBodyDisp(ref sum, region.ClothFollowBodyVert0[j], 1f, vertToLocalIdxArr, contactFineAtVert);
		AccumBodyDisp(ref sum2, region.ClothFollowBodyVert1[j], 1f, vertToLocalIdxArr, contactFineAtVert);
		AccumBodyDisp(ref sum3, region.ClothFollowBodyVert2[j], 1f, vertToLocalIdxArr, contactFineAtVert);
		a += sum;
		b += sum2;
		c += sum3;
		da += sum;
		db += sum2;
		dc += sum3;
	}

	private static float MaxBodyDispUnits(SbSoftMesh mesh)
	{
		if (mesh == null)
		{
			return 0f;
		}
		float num = 0f;
		if (mesh.Shell != null)
		{
			float num2 = SbUnits.Len(mesh.Shell.MaxDevMm * 0.001f);
			if (num2 > num)
			{
				num = num2;
			}
		}
		return num;
	}

	internal static SbSkinApplier GetApplier(SkinnedMeshRenderer smr)
	{
		_appliers.TryGetValue(smr, out var value);
		return value;
	}

	internal static SbSkinRegion PrepareRegion(SbBulk bulk, SkinnedMeshRenderer smr, SbBindContext bind)
	{
		if (!SbSoft.BeginCapture(smr, out var orig))
		{
			return null;
		}
		List<string> names;
		HashSet<int> hashSet = FindRegionBoneIndices(bulk, orig.Bones, out names);
		if (hashSet.Count == 0)
		{
			SbMain.Log.LogInfo("[SoftBody] " + bulk.GroupKey + " region bone (_s_ bone) not found");
			return null;
		}
		List<int> list = SelectRegionVertices(orig.Weights, hashSet);
		if (list.Count < 32)
		{
			SbMain.Log.LogInfo("[SoftBody] " + bulk.GroupKey + " too few region vertices (" + list.Count + ")");
			return null;
		}
		HashSet<int> hashSet2 = new HashSet<int>(list);
		int count = hashSet2.Count;
		HashSet<int> hashSet3 = new HashSet<int>(list);
		ExpandOneRing(orig.Triangles, hashSet3);
		list = new List<int>(hashSet3);
		list.Sort();
		int count2 = list.Count;
		SbSkinRegion sbSkinRegion = new SbSkinRegion
		{
			Bulk = bulk,
			Smr = smr,
			IsCloth = false,
			VertIdx = new int[count2],
			VertWeight = new BoneWeight[count2],
			VertToLocalIdx = new Dictionary<int, int>(count2),
			RestWorldPos = new Vector3[count2],
			RestWorldNormal = new Vector3[count2],
			RestBindPos = new Vector3[count2],
			RestBindNormal = new Vector3[count2],
			IsCoreRegionVertex = new bool[count2]
		};
		for (int i = 0; i < count2; i++)
		{
			int num = list[i];
			sbSkinRegion.VertIdx[i] = num;
			sbSkinRegion.VertWeight[i] = orig.Weights[num];
			sbSkinRegion.VertToLocalIdx[num] = i;
			sbSkinRegion.IsCoreRegionVertex[i] = hashSet2.Contains(num);
			sbSkinRegion.RestBindPos[i] = orig.Vertices[num];
			Vector3 vector = (orig.HasNormals ? orig.Normals[num] : Vector3.up);
			sbSkinRegion.RestBindNormal[i] = ((vector.sqrMagnitude > 1E-12f) ? vector.normalized : Vector3.up);
		}
		SbMain.LogDetail("[SoftBody] " + bulk.GroupKey + " region vertices=" + count + "(after +1 ring expansion=" + count2 + ")");
		BuildBoneCaches(sbSkinRegion, orig);
		ComputePureSkinCache(sbSkinRegion, orig);
		Array.Copy(sbSkinRegion.PureSkinPosCache, sbSkinRegion.RestWorldPos, count2);
		Array.Copy(sbSkinRegion.PureSkinNormalCache, sbSkinRegion.RestWorldNormal, count2);
		if (!ResolveBindMatrices(bulk, sbSkinRegion, orig, hashSet))
		{
			SbMain.Log.LogInfo("[SoftBody] " + bulk.GroupKey + " failed to resolve bind matrices (build aborted)");
			return null;
		}
		bool[] array = new bool[count2];
		if (bulk.IsMune)
		{
			for (int j = 0; j < count2; j++)
			{
				array[j] = DominantBoneNameContains(sbSkinRegion.VertWeight[j], orig.Bones, "bnip");
			}
		}
		else
		{
			for (int k = 0; k < count2; k++)
			{
				array[k] = true;
			}
		}
		Vector3 axisHintBind = Vector3.zero;
		bool hasAxisHint = false;
		if (bulk.IsMune)
		{
			_ = "_s_" + (bulk.IsLeft ? "L" : "R");
			for (int l = 0; l < orig.Bones.Length && l < orig.Bindposes.Length; l++)
			{
				Transform transform = orig.Bones[l];
				if (!(transform == null) && SbGame.IsTipBone(transform.name, bulk.IsLeft))
				{
					axisHintBind = SbBulkFrame.BoneOriginInBind(orig.Bindposes[l]);
					hasAxisHint = true;
					break;
				}
			}
		}
		Vector3 upAnatBind = ((bind != null && bind.HasUp && bind.UpAnatBind.sqrMagnitude > 1E-08f) ? bind.UpAnatBind.normalized : Vector3.up);
		if (bind == null || !bind.HasUp)
		{
			SbMain.Log.LogInfo("[SoftBody] " + bulk.GroupKey + " up_anat(bind) could not be built from bones, so bind-space (0,1,0) (=mesh-local up. HS2 body mesh is Y-up in bind) is used as the 0° azimuth reference. Not substituted with world up");
		}
		float bindToWorldScale = ComputeRegionBindToWorldScale(sbSkinRegion, orig);
		sbSkinRegion.PendingChart = SbLayout.BuildChart(bulk.IsMune, sbSkinRegion.VertIdx, sbSkinRegion.RestBindPos, sbSkinRegion.RestBindNormal, orig.Triangles, sbSkinRegion.VertToLocalIdx, bulk.BoneOriginBind, axisHintBind, hasAxisHint, array, upAnatBind, bindToWorldScale, bulk.GroupKey);
		if (sbSkinRegion.PendingChart == null || !sbSkinRegion.PendingChart.Valid)
		{
			SbMain.Log.LogInfo("[SoftBody] " + bulk.GroupKey + " chart layer (SbLayout.BuildChart) could not build geodesic polar coordinates");
			return null;
		}
		bulk.CenterVertexBind = sbSkinRegion.RestBindPos[sbSkinRegion.PendingChart.CenterLocalIdx];
		bulk.HasCenterVertex = true;
		return sbSkinRegion;
	}

	private static float ComputeRegionBindToWorldScale(SbSkinRegion region, SbOriginalMeshData orig)
	{
		float result = ((region.LegacyBindToWorldScaleForDiag > 1E-06f) ? region.LegacyBindToWorldScaleForDiag : 1f);
		if (orig == null || orig.Triangles == null)
		{
			return result;
		}
		int[] triangles = orig.Triangles;
		List<float> list = new List<float>();
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			if (region.VertToLocalIdx.TryGetValue(triangles[i], out var value) && region.VertToLocalIdx.TryGetValue(triangles[i + 1], out var value2) && region.VertToLocalIdx.TryGetValue(triangles[i + 2], out var value3))
			{
				AddBindWorldRatio(region, value, value2, list);
				AddBindWorldRatio(region, value2, value3, list);
				AddBindWorldRatio(region, value3, value, list);
			}
		}
		if (list.Count == 0)
		{
			return result;
		}
		list.Sort();
		float num = list[list.Count / 2];
		if (!(num > 1E-09f))
		{
			return result;
		}
		return num;
	}

	private static void AddBindWorldRatio(SbSkinRegion region, int a, int b, List<float> ratios)
	{
		float magnitude = (region.RestBindPos[a] - region.RestBindPos[b]).magnitude;
		if (!(magnitude < 1E-09f))
		{
			float magnitude2 = (region.RestWorldPos[a] - region.RestWorldPos[b]).magnitude;
			if (!(magnitude2 < 1E-12f))
			{
				ratios.Add(magnitude2 / magnitude);
			}
		}
	}

	private static bool ResolveBindMatrices(SbBulk bulk, SbSkinRegion region, SbOriginalMeshData orig, HashSet<int> regionBoneIdx)
	{
		if (orig.Bones == null || orig.Bindposes == null)
		{
			return false;
		}
		int num = -1;
		int num2 = -1;
		foreach (int item in regionBoneIdx)
		{
			if (item >= 0 && item < orig.Bones.Length && item < orig.Bindposes.Length && !(orig.Bones[item] == null))
			{
				if (num2 < 0)
				{
					num2 = item;
				}
				Transform transform = orig.Bones[item];
				if (bulk.DrivenBone != null && (transform == bulk.DrivenBone || transform.IsChildOf(bulk.DrivenBone)))
				{
					num = item;
					break;
				}
			}
		}
		if (num < 0)
		{
			num = num2;
		}
		if (num < 0)
		{
			return false;
		}
		region.RepBoneIdx = num;
		Matrix4x4 matrix4x = (bulk.BindToWorldRest = (region.BindToWorldRest = orig.Bones[num].localToWorldMatrix * orig.Bindposes[num]));
		float magnitude = ((Vector3)matrix4x.GetColumn(0)).magnitude;
		float magnitude2 = ((Vector3)matrix4x.GetColumn(1)).magnitude;
		float magnitude3 = ((Vector3)matrix4x.GetColumn(2)).magnitude;
		float num3 = (magnitude + magnitude2 + magnitude3) / 3f;
		region.LegacyBindToWorldScaleForDiag = ((num3 > 1E-06f) ? num3 : 1f);
		if (!SbBulkFrame.TryResolveBindToBoneLocal(bulk.DrivenBone, orig, num, out var bindToBoneLocal, out var how))
		{
			return false;
		}
		if (!SbBulkFrame.TryResolveBindToBoneLocal(bulk.Anchor, orig, num, out var bindToBoneLocal2, out var how2))
		{
			return false;
		}
		bulk.BoneOriginBind = SbBulkFrame.BoneOriginInBind(bindToBoneLocal);
		bulk.AnchorOriginBind = SbBulkFrame.BoneOriginInBind(bindToBoneLocal2);
		bulk.BindMatrixSource = "driven=" + how + " / anchor=" + how2;
		bulk.HasBindMatrices = true;
		return true;
	}

	internal static SbSoftMesh BuildShell(SbBulk bulk, SbSkinRegion region)
	{
		SbOriginalMeshData original = SbSoft.GetOriginal(region.Smr);
		if (original == null)
		{
			return null;
		}
		SbChartResult pendingChart = region.PendingChart;
		if (pendingChart == null || !pendingChart.Valid)
		{
			return null;
		}
		SbSoftMesh sbSoftMesh = new SbSoftMesh
		{
			Bulk = bulk,
			IsMune = bulk.IsMune,
			IsLeft = bulk.IsLeft
		};
		SbShell sbShell = SbShellBuilder.Build(bulk, region, pendingChart, original, sbSoftMesh);
		if (sbShell == null || sbShell.Count < 9)
		{
			SbMain.Log.LogInfo("[SoftBody] " + bulk.GroupKey + " shell creation failed (no particles could be created)");
			return null;
		}
		sbSoftMesh.Shell = sbShell;
		region.Mesh = sbSoftMesh;
		region.Shell = sbShell;
		region.BoundVertexCount = sbShell.BoundVertexCount;
		bulk.SoftMesh = sbSoftMesh;
		region.PendingChart = null;
		_pendingBuilds.Add(new SbPendingBuild
		{
			Owner = bulk.Owner,
			Region = region,
			Bulk = bulk,
			Orig = original
		});
		return sbSoftMesh;
	}

	internal static void ReleaseBuildCaches()
	{
		_pendingBuilds.Clear();
	}

	internal static void FinalizeShellBinding(SbChara owner)
	{
		List<SbPendingBuild> list = new List<SbPendingBuild>(_pendingBuilds.Count);
		int num = 0;
		for (int num2 = _pendingBuilds.Count - 1; num2 >= 0; num2--)
		{
			SbPendingBuild sbPendingBuild = _pendingBuilds[num2];
			if (sbPendingBuild == null)
			{
				_pendingBuilds.RemoveAt(num2);
			}
			else if (sbPendingBuild.Owner == owner)
			{
				list.Add(sbPendingBuild);
				_pendingBuilds.RemoveAt(num2);
			}
			else
			{
				num++;
			}
		}
		list.Reverse();
		if (num > 0)
		{
			SbMain.Log.LogInfo("[SoftBody] FinalizeShellBinding: found pending entries whose Owner differs from the caller (" + ((owner != null) ? owner.name : "null") + "), count=" + num + ". Processing only own entries; these remain in _pendingBuilds");
		}
		if (list.Count == 0)
		{
			return;
		}
		List<SbSkinApplier> list2 = new List<SbSkinApplier>();
		for (int i = 0; i < list.Count; i++)
		{
			try
			{
				SbPendingBuild sbPendingBuild2 = list[i];
				BuildSeedAndTriangles(sbPendingBuild2.Region, sbPendingBuild2.Orig);
				SbSkinApplier sbSkinApplier = RegisterRegionToApplier(sbPendingBuild2.Region.Smr, sbPendingBuild2.Region, isCloth: false);
				if (sbSkinApplier != null && !list2.Contains(sbSkinApplier))
				{
					list2.Add(sbSkinApplier);
				}
				LogShellBuild(sbPendingBuild2);
			}
			catch (Exception ex)
			{
				SbMain.Log.LogInfo("[SoftBody] FinalizeShellBinding: region " + ((list[i] != null && list[i].Bulk != null) ? list[i].Bulk.GroupKey : "?") + " threw an exception. Excluding this region and continuing: " + ex);
			}
		}
		for (int j = 0; j < list2.Count; j++)
		{
			try
			{
				RebuildApplierBuffers(list2[j]);
			}
			catch (Exception ex2)
			{
				SbMain.Log.LogInfo("[SoftBody] exception in RebuildApplierBuffers (excluding only this SMR): " + ((list2[j] != null && list2[j].Smr != null) ? list2[j].Smr.name : "?") + " : " + ex2);
			}
		}
	}

	private static void LogShellBuild(SbPendingBuild pb)
	{
		SbSkinRegion region = pb.Region;
		SbShell shell = region.Shell;
		if (shell == null)
		{
			return;
		}
		int num = 0;
		if (region.IsCoreRegionVertex != null)
		{
			for (int i = 0; i < region.IsCoreRegionVertex.Length; i++)
			{
				if (region.IsCoreRegionVertex[i])
				{
					num++;
				}
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("[SoftBody] ").Append(pb.Bulk.GroupKey).Append(" shell build: particles=")
			.Append(shell.Count);
		stringBuilder.Append(" edges=").Append(shell.EdgeCount).Append(" neighbour links=")
			.Append((shell.NbrList != null) ? shell.NbrList.Length : 0)
			.Append(" triangles=")
			.Append(shell.TriCount)
			.Append(" | region vertices=")
			.Append(num)
			.Append("(+1 ring=")
			.Append(region.VertIdx.Length)
			.Append(")")
			.Append(" bound vertices=")
			.Append(shell.BoundVertexCount)
			.Append(" accumulated triangles=")
			.Append((region.TriIndices != null) ? region.TriIndices.Length : 0)
			.Append(" spacing used=")
			.Append(shell.SpacingMmUsed.ToString("F2"))
			.Append("mm");
		SbMain.LogDetail(stringBuilder.ToString());
	}

	private static void BuildSeedAndTriangles(SbSkinRegion region, SbOriginalMeshData orig)
	{
		HashSet<int> hashSet = new HashSet<int>();
		SbShell shell = region.Shell;
		if (shell != null && shell.VtxP0 != null)
		{
			for (int i = 0; i < shell.VtxP0.Length && i < region.VertIdx.Length; i++)
			{
				if (shell.VtxP0[i] >= 0)
				{
					hashSet.Add(region.VertIdx[i]);
				}
			}
		}
		region.SeedVertIdx = new int[hashSet.Count];
		hashSet.CopyTo(region.SeedVertIdx);
		List<int> list = new List<int>();
		if (orig.Triangles != null)
		{
			for (int j = 0; j + 2 < orig.Triangles.Length; j += 3)
			{
				if (hashSet.Contains(orig.Triangles[j]) || hashSet.Contains(orig.Triangles[j + 1]) || hashSet.Contains(orig.Triangles[j + 2]))
				{
					list.Add(j / 3);
				}
			}
		}
		region.TriIndices = list.ToArray();
	}

	private static SbSkinApplier RegisterRegionToApplier(SkinnedMeshRenderer smr, SbSkinRegion region, bool isCloth)
	{
		if (!_appliers.TryGetValue(smr, out var value) || value == null)
		{
			value = new SbSkinApplier
			{
				Smr = smr,
				IsCloth = isCloth
			};
			_appliers[smr] = value;
		}
		value.Regions.Add(region);
		return value;
	}

	private static float ComputeWeldEpsBind(Vector3[] verts)
	{
		if (verts == null || verts.Length == 0)
		{
			return 1E-05f;
		}
		Vector3 vector = verts[0];
		Vector3 vector2 = verts[0];
		for (int i = 1; i < verts.Length; i++)
		{
			vector = Vector3.Min(vector, verts[i]);
			vector2 = Vector3.Max(vector2, verts[i]);
		}
		float magnitude = (vector2 - vector).magnitude;
		return Mathf.Max(1E-07f, magnitude * 1E-05f);
	}

	private static Dictionary<long, List<int>> BuildWeldBuckets(Vector3[] verts, float eps)
	{
		Dictionary<long, List<int>> dictionary = new Dictionary<long, List<int>>(verts.Length);
		float num = 1f / Mathf.Max(1E-09f, eps);
		for (int i = 0; i < verts.Length; i++)
		{
			long key = WeldCellKey(Mathf.FloorToInt(verts[i].x * num), Mathf.FloorToInt(verts[i].y * num), Mathf.FloorToInt(verts[i].z * num));
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<int>(2));
			}
			value.Add(i);
		}
		return dictionary;
	}

	private static long WeldCellKey(int cx, int cy, int cz)
	{
		return ((long)(cx & 0x1FFFFF) << 42) | ((long)(cy & 0x1FFFFF) << 21) | (long)(cz & 0x1FFFFF);
	}

	private static void CollectWeldDuplicates(Vector3[] verts, Dictionary<long, List<int>> buckets, float eps, int v, List<int> outDup)
	{
		outDup.Clear();
		outDup.Add(v);
		if (buckets == null)
		{
			return;
		}
		float num = 1f / Mathf.Max(1E-09f, eps);
		float num2 = eps * eps;
		Vector3 vector = verts[v];
		int num3 = Mathf.FloorToInt(vector.x * num);
		int num4 = Mathf.FloorToInt(vector.y * num);
		int num5 = Mathf.FloorToInt(vector.z * num);
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					if (!buckets.TryGetValue(WeldCellKey(num3 + i, num4 + j, num5 + k), out var value))
					{
						continue;
					}
					for (int l = 0; l < value.Count; l++)
					{
						int num6 = value[l];
						if (num6 != v && (verts[num6] - vector).sqrMagnitude <= num2)
						{
							outDup.Add(num6);
						}
					}
				}
			}
		}
	}

	private static void RebuildApplierBuffers(SbSkinApplier applier)
	{
		if (applier == null)
		{
			return;
		}
		SbOriginalMeshData original = SbSoft.GetOriginal(applier.Smr);
		if (original == null)
		{
			return;
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		applier.WorkVerts = (Vector3[])original.BaseVertices.Clone();
		applier.WorkNormals = (Vector3[])original.Normals.Clone();
		applier.WorkTangents = (original.HasTangents ? ((Vector4[])original.Tangents.Clone()) : null);
		HashSet<int> hashSet = new HashSet<int>();
		HashSet<int> hashSet2 = new HashSet<int>();
		for (int i = 0; i < applier.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = applier.Regions[i];
			if (sbSkinRegion.TriIndices != null)
			{
				int[] triIndices = sbSkinRegion.TriIndices;
				foreach (int item in triIndices)
				{
					hashSet.Add(item);
				}
			}
			if (sbSkinRegion.SeedVertIdx != null)
			{
				int[] triIndices = sbSkinRegion.SeedVertIdx;
				foreach (int item2 in triIndices)
				{
					hashSet2.Add(item2);
				}
			}
		}
		HashSet<int> hashSet3 = new HashSet<int>();
		float eps = 0f;
		Dictionary<long, List<int>> dictionary = null;
		List<int> list = new List<int>(8);
		if (!applier.IsCloth)
		{
			eps = ComputeWeldEpsBind(original.Vertices);
			dictionary = BuildWeldBuckets(original.Vertices, eps);
			foreach (int item4 in hashSet2)
			{
				CollectWeldDuplicates(original.Vertices, dictionary, eps, item4, list);
				for (int k = 0; k < list.Count; k++)
				{
					int num = list[k];
					if (num != item4 && !hashSet2.Contains(num))
					{
						hashSet3.Add(num);
					}
				}
			}
			foreach (int item5 in hashSet3)
			{
				hashSet2.Add(item5);
			}
			if (hashSet3.Count > 0 && original.Triangles != null)
			{
				for (int l = 0; l + 2 < original.Triangles.Length; l += 3)
				{
					if (hashSet3.Contains(original.Triangles[l]) || hashSet3.Contains(original.Triangles[l + 1]) || hashSet3.Contains(original.Triangles[l + 2]))
					{
						hashSet.Add(l / 3);
					}
				}
			}
		}
		List<int> list2 = new List<int>(hashSet.Count * 3);
		if (original.Triangles != null)
		{
			foreach (int item6 in hashSet)
			{
				int num2 = item6 * 3;
				if (num2 + 2 < original.Triangles.Length)
				{
					list2.Add(original.Triangles[num2]);
					list2.Add(original.Triangles[num2 + 1]);
					list2.Add(original.Triangles[num2 + 2]);
				}
			}
		}
		applier.AffectedTriVerts = list2.ToArray();
		applier.AffectedVertList = new int[hashSet2.Count];
		hashSet2.CopyTo(applier.AffectedVertList);
		Array.Sort(applier.AffectedVertList);
		SbSoft.NoteAffected(applier.Smr, applier.AffectedVertList);
		applier.VertToLocalIdxArr = new int[original.Vertices.Length];
		for (int m = 0; m < applier.VertToLocalIdxArr.Length; m++)
		{
			applier.VertToLocalIdxArr[m] = -1;
		}
		for (int n = 0; n < applier.AffectedVertList.Length; n++)
		{
			applier.VertToLocalIdxArr[applier.AffectedVertList[n]] = n;
		}
		applier.SeamGroups = null;
		applier.SeamGroupRep = null;
		applier.SeamDuplicateVertCount = 0;
		if (!applier.IsCloth && dictionary != null)
		{
			int num3 = applier.AffectedVertList.Length;
			int[] array = new int[num3];
			for (int num4 = 0; num4 < num3; num4++)
			{
				array[num4] = num4;
			}
			int[] array2 = new int[num3];
			HashSet<int> hashSet4 = new HashSet<int>();
			for (int num5 = 0; num5 < num3; num5++)
			{
				int num6 = applier.AffectedVertList[num5];
				CollectWeldDuplicates(original.Vertices, dictionary, eps, num6, list);
				if (list.Count < 2)
				{
					continue;
				}
				int num7 = applier.VertToLocalIdxArr[num6];
				if (num7 < 0)
				{
					continue;
				}
				for (int num8 = 0; num8 < list.Count; num8++)
				{
					int num9 = applier.VertToLocalIdxArr[list[num8]];
					if (num9 >= 0)
					{
						UfUnion(array, num7, num9);
					}
				}
				if (hashSet4.Contains(num6))
				{
					continue;
				}
				for (int num10 = 0; num10 < list.Count; num10++)
				{
					int num11 = list[num10];
					hashSet4.Add(num11);
					int num12 = applier.VertToLocalIdxArr[num11];
					if (num12 >= 0)
					{
						array2[num12]++;
					}
				}
			}
			int num13 = 0;
			for (int num14 = 0; num14 < num3; num14++)
			{
				if (array2[num14] > 1)
				{
					num13++;
				}
			}
			Dictionary<int, List<int>> dictionary2 = new Dictionary<int, List<int>>();
			for (int num15 = 0; num15 < num3; num15++)
			{
				int key = UfFind(array, num15);
				if (!dictionary2.TryGetValue(key, out var value))
				{
					value = (dictionary2[key] = new List<int>(2));
				}
				value.Add(num15);
			}
			List<int[]> list4 = new List<int[]>();
			List<int> list5 = new List<int>();
			foreach (KeyValuePair<int, List<int>> item7 in dictionary2)
			{
				List<int> value2 = item7.Value;
				if (value2.Count >= 2)
				{
					value2.Sort();
					int item3 = value2[0];
					list4.Add(value2.ToArray());
					list5.Add(item3);
					applier.SeamDuplicateVertCount += value2.Count - 1;
				}
			}
			if (list4.Count > 0)
			{
				applier.SeamGroups = list4.ToArray();
				applier.SeamGroupRep = list5.ToArray();
			}
			SbMain.LogDetail("[SoftBody] seam welding (union-find/transitive closure): groups=" + list4.Count + " non-representative vertices=" + applier.SeamDuplicateVertCount + " / vertices in multiple groups (before merge)=" + num13 + "(>0 means several representative values went to the same vertex=cause of the seam normal mismatch)");
		}
		applier.ClothFollowVertCount = 0;
		for (int num16 = 0; num16 < applier.Regions.Count; num16++)
		{
			SbSkinRegion sbSkinRegion2 = applier.Regions[num16];
			if (sbSkinRegion2.IsCloth && sbSkinRegion2.ClothFollowLocalIdx != null)
			{
				applier.ClothFollowVertCount += sbSkinRegion2.ClothFollowLocalIdx.Length;
			}
		}
		applier.ClothTotalVertCount = original.Vertices.Length;
		applier.ClothLowImpact = applier.IsCloth && applier.ClothFollowVertCount > 0 && (float)applier.ClothFollowVertCount < (float)applier.ClothTotalVertCount * 0.01f;
		int num17 = applier.AffectedVertList.Length;
		applier.LastDispWorldAtVert = new Vector3[num17];
		applier.DispStamp++;
		applier.ContactDispAtVert = new Vector3[num17];
		applier.MovedVertByMesh = ((!applier.IsCloth && original != null && original.Vertices != null) ? new bool[original.Vertices.Length] : null);
		applier.ExcludedVert = new bool[num17];
		applier.NormalDeformed = new bool[num17];
		applier.TangentDeformed = new bool[num17];
		applier.HasExclusions = false;
		applier.AskinRegionOfVert = new int[num17];
		applier.AskinLocalOfVert = new int[num17];
		applier.AskinTableSignature = -1;
		applier.SnapAskin = new Matrix4x4[applier.Regions.Count][];
		applier.SnapShellDisp = new Vector3[applier.Regions.Count][];
		applier.Built = false;
		for (int num18 = 0; num18 < applier.Regions.Count; num18++)
		{
			SbSkinRegion sbSkinRegion3 = applier.Regions[num18];
			sbSkinRegion3.LocalToApplier = new int[sbSkinRegion3.VertIdx.Length];
			for (int num19 = 0; num19 < sbSkinRegion3.VertIdx.Length; num19++)
			{
				int num20 = sbSkinRegion3.VertIdx[num19];
				sbSkinRegion3.LocalToApplier[num19] = ((num20 >= 0 && num20 < applier.VertToLocalIdxArr.Length) ? applier.VertToLocalIdxArr[num20] : (-1));
			}
		}
		double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
		bool flag = BuildThreadingTables(applier);
		if (flag && !applier.IsCloth)
		{
			BuildShellCsr(applier);
		}
		applier.Built = flag;
		if (applier.IsCloth)
		{
			ClothRegisterPhases = "sets=" + totalMilliseconds.ToString("F0") + " tables=" + (stopwatch.Elapsed.TotalMilliseconds - totalMilliseconds).ToString("F0") + " (" + applier.AffectedVertList.Length + " verts / " + applier.AffectedTriVerts.Length / 3 + " tris)";
		}
	}

	private static int UfFind(int[] uf, int x)
	{
		int num = x;
		while (uf[num] != num)
		{
			num = uf[num];
		}
		while (uf[x] != num)
		{
			int num2 = uf[x];
			uf[x] = num;
			x = num2;
		}
		return num;
	}

	private static void UfUnion(int[] uf, int a, int b)
	{
		int num = UfFind(uf, a);
		int num2 = UfFind(uf, b);
		if (num != num2)
		{
			if (num < num2)
			{
				uf[num2] = num;
			}
			else
			{
				uf[num] = num2;
			}
		}
	}

	private static bool BuildThreadingTables(SbSkinApplier applier)
	{
		int num = ((applier.AffectedVertList != null) ? applier.AffectedVertList.Length : 0);
		int count = applier.Regions.Count;
		if (count > 31)
		{
			SbMain.Log.LogInfo("[SoftBody] build failed: region count=" + count + " exceeds the limit of 31 (" + ((applier.Smr != null) ? applier.Smr.name : "?") + "). The enabled-region bitmask (askin last-wins table signature) cannot represent regions from the 32nd on, which would cause an asymmetry where Morph accumulates but Finalize cannot output the displacement, so this applier is not built (stays Built=false)");
			return false;
		}
		applier.RegionEnabled = new bool[count];
		int[] affectedTriVerts = applier.AffectedTriVerts;
		int[] vertToLocalIdxArr = applier.VertToLocalIdxArr;
		int[] array = new int[num];
		if (affectedTriVerts != null && vertToLocalIdxArr != null)
		{
			for (int i = 0; i + 2 < affectedTriVerts.Length; i += 3)
			{
				int num2 = vertToLocalIdxArr[affectedTriVerts[i]];
				int num3 = vertToLocalIdxArr[affectedTriVerts[i + 1]];
				int num4 = vertToLocalIdxArr[affectedTriVerts[i + 2]];
				if (num2 >= 0)
				{
					array[num2]++;
				}
				if (num3 >= 0)
				{
					array[num3]++;
				}
				if (num4 >= 0)
				{
					array[num4]++;
				}
			}
		}
		applier.TriAdjStart = new int[num + 1];
		int num5 = 0;
		for (int j = 0; j < num; j++)
		{
			applier.TriAdjStart[j] = num5;
			num5 += array[j];
		}
		applier.TriAdjStart[num] = num5;
		applier.TriAdjBase = new int[num5];
		int[] array2 = new int[num];
		if (affectedTriVerts != null && vertToLocalIdxArr != null)
		{
			for (int k = 0; k + 2 < affectedTriVerts.Length; k += 3)
			{
				int num6 = vertToLocalIdxArr[affectedTriVerts[k]];
				int num7 = vertToLocalIdxArr[affectedTriVerts[k + 1]];
				int num8 = vertToLocalIdxArr[affectedTriVerts[k + 2]];
				if (num6 >= 0)
				{
					applier.TriAdjBase[applier.TriAdjStart[num6] + array2[num6]++] = k;
				}
				if (num7 >= 0)
				{
					applier.TriAdjBase[applier.TriAdjStart[num7] + array2[num7]++] = k;
				}
				if (num8 >= 0)
				{
					applier.TriAdjBase[applier.TriAdjStart[num8] + array2[num8]++] = k;
				}
			}
		}
		applier.SeamGroupOfVert = new int[num];
		for (int l = 0; l < num; l++)
		{
			applier.SeamGroupOfVert[l] = -1;
		}
		if (applier.SeamGroups != null)
		{
			for (int m = 0; m < applier.SeamGroups.Length; m++)
			{
				int[] array3 = applier.SeamGroups[m];
				if (array3 == null)
				{
					continue;
				}
				for (int n = 0; n < array3.Length; n++)
				{
					if (array3[n] >= 0 && array3[n] < num)
					{
						applier.SeamGroupOfVert[array3[n]] = m;
					}
				}
			}
		}
		if (!applier.IsCloth)
		{
			SbMain.LogDetail("[SoftBody] parallel table build: " + ((applier.Smr != null) ? applier.Smr.name : "?") + " written vertices=" + num + " vertex->adjacent triangle entries=" + num5 + " worker threads=" + SbWorkers.WorkerCount + "(+1 main) | the shell displacement reaches the skin by barycentric interpolation (ShellCsr)");
		}
		return true;
	}

	private static void BuildShellCsr(SbSkinApplier applier)
	{
		int num = ((applier.AffectedVertList != null) ? applier.AffectedVertList.Length : 0);
		applier.ShellCsrStart = new int[num + 1];
		applier.ShellEntryRegion = new int[0];
		applier.ShellEntryParticle = new int[0];
		applier.ShellEntryWeight = new float[0];
		if (num <= 0)
		{
			return;
		}
		List<int>[] array = new List<int>[num];
		List<int>[] array2 = new List<int>[num];
		List<float>[] array3 = new List<float>[num];
		int count = applier.Regions.Count;
		float num2 = 0f;
		if (applier.ShellVertRescued == null || applier.ShellVertRescued.Length != num)
		{
			applier.ShellVertRescued = new bool[num];
		}
		else
		{
			Array.Clear(applier.ShellVertRescued, 0, num);
		}
		for (int i = 0; i < count; i++)
		{
			SbSkinRegion sbSkinRegion = applier.Regions[i];
			if (sbSkinRegion == null || sbSkinRegion.IsCloth || sbSkinRegion.Shell == null || sbSkinRegion.LocalToApplier == null)
			{
				continue;
			}
			SbShell shell = sbSkinRegion.Shell;
			if (shell.VtxP0 == null)
			{
				continue;
			}
			if (shell.BindToWorldScale > 1E-09f)
			{
				applier.BindToWorldScaleForDiag = shell.BindToWorldScale;
			}
			if (shell.BindToWorldScale > 1E-09f && sbSkinRegion.Bulk != null && sbSkinRegion.Bulk.IsMune)
			{
				num2 = shell.BindToWorldScale;
			}
			int num3 = Mathf.Min(shell.VtxP0.Length, sbSkinRegion.LocalToApplier.Length);
			for (int j = 0; j < num3; j++)
			{
				if (shell.VtxP0[j] < 0)
				{
					continue;
				}
				int num4 = sbSkinRegion.LocalToApplier[j];
				if (num4 >= 0 && num4 < num)
				{
					if (array[num4] == null)
					{
						array[num4] = new List<int>(3);
						array2[num4] = new List<int>(3);
						array3[num4] = new List<float>(3);
					}
					if (shell.VtxRescued != null && j < shell.VtxRescued.Length && shell.VtxRescued[j])
					{
						applier.ShellVertRescued[num4] = true;
					}
					AddShellEntry(array[num4], array2[num4], array3[num4], i, shell.VtxP0[j], shell.VtxW0[j]);
					AddShellEntry(array[num4], array2[num4], array3[num4], i, shell.VtxP1[j], shell.VtxW1[j]);
					AddShellEntry(array[num4], array2[num4], array3[num4], i, shell.VtxP2[j], shell.VtxW2[j]);
				}
			}
		}
		int num5 = 0;
		int[][] seamGroups = applier.SeamGroups;
		if (seamGroups != null)
		{
			foreach (int[] array4 in seamGroups)
			{
				if (array4 == null || array4.Length < 2)
				{
					continue;
				}
				int num6 = -1;
				float num7 = -1f;
				foreach (int num8 in array4)
				{
					if (num8 >= 0 && num8 < num && array[num8] != null && array[num8].Count != 0)
					{
						float num9 = 0f;
						for (int m = 0; m < array3[num8].Count; m++)
						{
							num9 += array3[num8][m];
						}
						if (num9 > num7)
						{
							num7 = num9;
							num6 = num8;
						}
					}
				}
				if (num6 < 0)
				{
					continue;
				}
				foreach (int num10 in array4)
				{
					if (num10 >= 0 && num10 < num && num10 != num6 && (array[num10] == null || array[num10].Count <= 0 || array[num10] != array[num6]))
					{
						array[num10] = array[num6];
						array2[num10] = array2[num6];
						array3[num10] = array3[num6];
						num5++;
					}
				}
			}
		}
		applier.FieldVertOfLocal = new int[num];
		for (int num11 = 0; num11 < num; num11++)
		{
			applier.FieldVertOfLocal[num11] = applier.AffectedVertList[num11];
		}
		int num12 = 0;
		if (seamGroups != null)
		{
			foreach (int[] array5 in seamGroups)
			{
				if (array5 == null || array5.Length < 2)
				{
					continue;
				}
				int num14 = -1;
				for (int num15 = 0; num15 < array5.Length; num15++)
				{
					if (num14 >= 0)
					{
						break;
					}
					int num16 = array5[num15];
					if (num16 >= 0 && num16 < num && HeldByRegion(applier, applier.AffectedVertList[num16]))
					{
						num14 = applier.AffectedVertList[num16];
					}
				}
				if (num14 < 0)
				{
					continue;
				}
				foreach (int num18 in array5)
				{
					if (num18 >= 0 && num18 < num && !HeldByRegion(applier, applier.AffectedVertList[num18]))
					{
						applier.FieldVertOfLocal[num18] = num14;
						num12++;
					}
				}
			}
		}
		float[] array6 = null;
		SbOriginalMeshData original = SbSoft.GetOriginal(applier.Smr);
		if (original != null && original.Triangles != null)
		{
			int num19 = original.Vertices.Length;
			float[] array7 = new float[num19 * 3];
			int[] array8 = new int[num19];
			bool[] array9 = new bool[num19];
			for (int num20 = 0; num20 < num19; num20++)
			{
				Vector3 vector = original.Vertices[num20];
				array7[num20 * 3] = vector.x;
				array7[num20 * 3 + 1] = vector.y;
				array7[num20 * 3 + 2] = vector.z;
				array8[num20] = num20;
			}
			for (int num21 = 0; num21 < num; num21++)
			{
				array9[applier.AffectedVertList[num21]] = array[num21] != null && array[num21].Count > 0;
			}
			if (seamGroups != null)
			{
				foreach (int[] array10 in seamGroups)
				{
					if (array10 != null && array10.Length != 0)
					{
						int num23 = applier.AffectedVertList[array10[0]];
						for (int num24 = 0; num24 < array10.Length; num24++)
						{
							array8[applier.AffectedVertList[array10[num24]]] = num23;
						}
					}
				}
			}
			float width = SbUnits.Len(0.03f) / Mathf.Max(1E-06f, applier.BindToWorldScaleForDiag);
			array6 = SbBoundaryWeights.Build(array7, original.Triangles, array8, array9, width);
			applier.ShellBoundaryWeight = new float[num];
			for (int num25 = 0; num25 < num; num25++)
			{
				applier.ShellBoundaryWeight[num25] = array6[applier.AffectedVertList[num25]];
			}
			if (num2 > 0f)
			{
				BuildBoundaryBand(applier, array7, original.Triangles, array8, array9, array, num2);
			}
		}
		else
		{
			applier.ShellBoundaryWeight = new float[num];
			for (int num26 = 0; num26 < num; num26++)
			{
				applier.ShellBoundaryWeight[num26] = 1f;
			}
		}
		int num27 = 0;
		for (int num28 = 0; num28 < num; num28++)
		{
			applier.ShellCsrStart[num28] = num27;
			if (array[num28] != null)
			{
				num27 += array[num28].Count;
			}
		}
		applier.ShellCsrStart[num] = num27;
		applier.ShellEntryRegion = new int[num27];
		applier.ShellEntryParticle = new int[num27];
		applier.ShellEntryWeight = new float[num27];
		int num29 = 0;
		int num30 = 0;
		int num31 = 0;
		float num32 = 0f;
		int num33 = 0;
		for (int num34 = 0; num34 < num; num34++)
		{
			List<int> list = array[num34];
			if (list == null || list.Count == 0)
			{
				continue;
			}
			num30++;
			int num35 = list[0];
			int num36 = 1;
			float num37 = 0f;
			for (int num38 = 0; num38 < list.Count; num38++)
			{
				num37 += array3[num34][num38];
				if (list[num38] != num35 && num36 == 1)
				{
					num36 = 2;
				}
			}
			if (num36 >= 2)
			{
				num31++;
			}
			if (num37 > num32)
			{
				num32 = num37;
				num33 = num36;
			}
			for (int num39 = 0; num39 < list.Count; num39++)
			{
				applier.ShellEntryRegion[num29] = list[num39];
				applier.ShellEntryParticle[num29] = array2[num34][num39];
				applier.ShellEntryWeight[num29] = array3[num34][num39];
				num29++;
			}
		}
		SbMain.LogDetail("[SoftBody] transfer table (ShellCsr): " + ((applier.Smr != null) ? applier.Smr.name : "?") + " written vertices=" + num + " of which bound to shell=" + num30 + " entries=" + num27 + "(avg=" + ((num30 > 0) ? ((float)num27 / (float)num30).ToString("F2") : "0") + "/vertex. 1 region=3 entries by default) seam-copied vertices=" + num5 + "(field from twin=" + num12 + ") | vertices bound to 2+ regions=" + num31 + " max weight sum=" + num32.ToString("F3") + "(region count of that vertex=" + num33 + ". One region contributes e(d)<=1)");
	}

	private static bool HeldByRegion(SbSkinApplier applier, int v)
	{
		for (int i = 0; i < applier.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = applier.Regions[i];
			if (sbSkinRegion != null && !sbSkinRegion.IsCloth && sbSkinRegion.VertToLocalIdx != null && sbSkinRegion.VertToLocalIdx.ContainsKey(v))
			{
				return true;
			}
		}
		return false;
	}

	private static void AddShellEntry(List<int> regions, List<int> particles, List<float> weights, int ri, int pi, float w)
	{
		if (pi >= 0 && w != 0f && !float.IsNaN(w) && !float.IsInfinity(w))
		{
			regions.Add(ri);
			particles.Add(pi);
			weights.Add(w);
		}
	}

	private static void EnsureAskinVertTable(SbSkinApplier ap, int enabledSignature)
	{
		if (ap.AskinRegionOfVert == null || ap.AskinLocalOfVert == null || ap.AskinTableSignature == enabledSignature)
		{
			return;
		}
		ap.AskinTableSignature = enabledSignature;
		int num = ap.AskinRegionOfVert.Length;
		for (int i = 0; i < num; i++)
		{
			ap.AskinRegionOfVert[i] = -1;
			ap.AskinLocalOfVert[i] = -1;
		}
		int count = ap.Regions.Count;
		for (int j = 0; j < count; j++)
		{
			if (j < 31 && (enabledSignature & (1 << j)) == 0)
			{
				continue;
			}
			SbSkinRegion sbSkinRegion = ap.Regions[j];
			if (sbSkinRegion == null || sbSkinRegion.LocalToApplier == null)
			{
				continue;
			}
			for (int k = 0; k < sbSkinRegion.LocalToApplier.Length; k++)
			{
				int num2 = sbSkinRegion.LocalToApplier[k];
				if (num2 >= 0 && num2 < num)
				{
					ap.AskinRegionOfVert[num2] = j;
					ap.AskinLocalOfVert[num2] = k;
				}
			}
		}
		int[][] seamGroups = ap.SeamGroups;
		int[] seamGroupRep = ap.SeamGroupRep;
		int num3 = 0;
		if (seamGroups != null && seamGroupRep != null && seamGroupRep.Length == seamGroups.Length)
		{
			for (int l = 0; l < seamGroups.Length; l++)
			{
				int[] array = seamGroups[l];
				int num4 = seamGroupRep[l];
				if (array == null || num4 < 0 || num4 >= num)
				{
					continue;
				}
				if (ap.AskinRegionOfVert[num4] < 0)
				{
					foreach (int num5 in array)
					{
						if (num5 >= 0 && num5 < num && ap.AskinRegionOfVert[num5] >= 0)
						{
							num4 = num5;
							num3++;
							break;
						}
					}
				}
				int num6 = ap.AskinRegionOfVert[num4];
				int num7 = ap.AskinLocalOfVert[num4];
				if (num6 < 0)
				{
					continue;
				}
				foreach (int num8 in array)
				{
					if (num8 >= 0 && num8 < num)
					{
						ap.AskinRegionOfVert[num8] = num6;
						ap.AskinLocalOfVert[num8] = num7;
					}
				}
			}
		}
		if (num3 > 0)
		{
			SbMain.LogDetail("[SoftBody] " + ((ap.Smr != null) ? ap.Smr.name : "?") + " seam duplicates' askin: groups missing on the representative=" + num3 + "(shared from a member that has them)");
		}
	}

	internal static void TickOwner(SbChara owner)
	{
		try
		{
			TickOwnerInner(owner);
		}
		finally
		{
			if (AnyMappingJobPending())
			{
				ClearMainRefs();
			}
			else
			{
				ClearJobRefs();
			}
		}
	}

	private static void TickOwnerInner(SbChara owner)
	{
		if (owner == null || !SbMain.GloballyEnabled || owner.WritesSuspended || owner.StudioSoftBodyHolds || owner.BodySmr == null)
		{
			return;
		}
		SbSkinApplier applier = GetApplier(owner.BodySmr);
		if (applier == null || !applier.Built)
		{
			return;
		}
		SbOriginalMeshData original = SbSoft.GetOriginal(owner.BodySmr);
		if (original == null)
		{
			return;
		}
		Mesh sharedMesh = owner.BodySmr.sharedMesh;
		if (sharedMesh == null || (sharedMesh.vertexCount != original.Vertices.Length && !SbSoft.IsRefinedCurrent(owner.BodySmr, original)))
		{
			return;
		}
		foreach (SbBulk bulk2 in owner.Bulks)
		{
			SbTissueState sbTissueState = bulk2?.Tissue;
			if (sbTissueState != null && sbTissueState.CageNote != null)
			{
				string cageNote = sbTissueState.CageNote;
				sbTissueState.CageNote = null;
				SbMain.Log.LogInfo("[SoftBody] " + cageNote);
			}
		}
		SbShellAsyncJob asyncJob = owner.AsyncJob;
		if (asyncJob.Pending && asyncJob.AfterSolve != null && !asyncJob.IsDone && SbMain.FrameRateFirstOn && !SbClock.Capturing && owner.JobLateSeconds + 2f * Time.deltaTime <= SbClock.LongestLive)
		{
			owner.JobLateSeconds += Time.deltaTime;
			owner.LiveLateFrames++;
			if (applier.SkinUnderSeenFrame == Time.frameCount - 1 && owner.BodySmr.isVisible)
			{
				applier.SkinUnderSeenFrame = Time.frameCount;
			}
			return;
		}
		int stride = (SbPerfTune.StrideFar > 1 || SbPerfTune.StrideNear > 1) ? (IsSmallOnScreen(owner) ? SbPerfTune.StrideFar : SbPerfTune.StrideNear) : 1;
		if (stride > 1 && !owner.ContactLive && !SbClock.Capturing && owner.JobLateSeconds + 2f * Time.deltaTime <= SbClock.LongestLive && (Time.frameCount + owner.FarPhase) % stride != 0)
		{
			// Reduced rate: this frame keeps the last flesh (it rides with
			// the bones); the next solve covers all the time since. Not while
			// a body touches it: a dent standing still every other frame
			// under a moving hand trails it. Not while a recorder holds the
			// clock (SbClock): every recorded frame shows its own solve. Not
			// when the next solve's span (the time skipped, this frame and the
			// next) would pass the longest one a solve takes: the rest would be
			// lost and the flesh would move in slow motion at a low frame rate.
			owner.JobLateSeconds += Time.deltaTime;
			owner.LiveFarSkips++;
			if (applier.SkinUnderSeenFrame == Time.frameCount - 1 && owner.BodySmr.isVisible)
			{
				applier.SkinUnderSeenFrame = Time.frameCount;
			}
			return;
		}
		SbAllocProbe.Span partAt = SbAllocProbe.Open();
		owner.JoinPendingShellJob("LateUpdate");
		SbAllocProbe.Close(SbAllocProbe.Join, partAt);
		if (WorkerHangFatal)
		{
			return;
		}
		owner.Pipe.InFlight = false;
		owner.Pipe.Applied = false;
		partAt = SbAllocProbe.Open();
		ApplyPipelined(owner, applier, original);
		SbAllocProbe.Close(SbAllocProbe.Apply, partAt);
		owner.ContactLive = AnyTouched(applier);
		float num = Time.deltaTime + owner.JobLateSeconds;
		owner.JobLateSeconds = 0f;
		applier.ClothClock += num;
		bool isVisible = owner.BodySmr.isVisible;
		if (isVisible != owner.LiveVisible)
		{
			owner.LiveVisible = isVisible;
			if (!isVisible)
			{
				for (int i = 0; i < applier.Regions.Count; i++)
				{
					SbSkinRegion sbSkinRegion = applier.Regions[i];
					if (sbSkinRegion != null && !sbSkinRegion.IsCloth && sbSkinRegion.Shell != null)
					{
						sbSkinRegion.Shell.NeedsReset = true;
						ClearMorphField(sbSkinRegion.Shell);
					}
				}
			}
		}
		if (!isVisible)
		{
			owner.LastChainMs = 0f;
			owner.LastMorphMs = 0f;
			return;
		}
		int num2 = 0;
		for (int j = 0; j < applier.Regions.Count; j++)
		{
			SbSkinRegion sbSkinRegion2 = applier.Regions[j];
			if (!sbSkinRegion2.IsCloth && sbSkinRegion2.Mesh != null && sbSkinRegion2.Shell != null && sbSkinRegion2.Bulk != null && sbSkinRegion2.Bulk.HandlersReady && !SbUI.IsGroupDisabled(sbSkinRegion2.Bulk) && sbSkinRegion2.Mesh.Active)
			{
				num2++;
			}
		}
		if (num2 == 0)
		{
			if (owner.SoftRegionsAllDisabledHandled)
			{
				return;
			}
			owner.SoftRegionsAllDisabledHandled = true;
			RestoreApplierToOrigAndApply(applier, original);
			if (owner.ClothSmrs != null)
			{
				for (int k = 0; k < owner.ClothSmrs.Count; k++)
				{
					SkinnedMeshRenderer skinnedMeshRenderer = owner.ClothSmrs[k];
					if (!(skinnedMeshRenderer == null))
					{
						SbSkinApplier applier2 = GetApplier(skinnedMeshRenderer);
						SbOriginalMeshData original2 = SbSoft.GetOriginal(skinnedMeshRenderer);
						if (applier2 != null && applier2.Built && original2 != null)
						{
							RestoreApplierToOrigAndApply(applier2, original2);
						}
					}
				}
			}
			SbMain.Log.LogInfo("[SoftBody] " + owner.name + " enabled regions (group ON)=0, so the mesh is written back to orig and further LateUpdate processing stops");
			return;
		}
		owner.SoftRegionsAllDisabledHandled = false;
		int frameCount = Time.frameCount;
		if (applier.SkinUnderSeenFrame != frameCount - 1)
		{
			applier.SkinUnderCalls++;
		}
		applier.SkinUnderSeenFrame = frameCount;
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		long segAt = Stopwatch.GetTimestamp();
		UpdateExclusionMask(applier);
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		bool flag = PrepareThreading(applier);
		if (WorkerHangFatal)
		{
			return;
		}
		int num6 = 0;
		_shellRegionCount = 0;
		for (int l = 0; l < applier.Regions.Count; l++)
		{
			SbSkinRegion sbSkinRegion3 = applier.Regions[l];
			bool flag2 = !sbSkinRegion3.IsCloth && sbSkinRegion3.Mesh != null && sbSkinRegion3.Shell != null && sbSkinRegion3.Bulk != null && sbSkinRegion3.Bulk.HandlersReady && !SbUI.IsGroupDisabled(sbSkinRegion3.Bulk) && sbSkinRegion3.Mesh.Active && !(sbSkinRegion3.Bulk.Owner != null && sbSkinRegion3.Bulk.Owner.MeshGainZero(sbSkinRegion3.Bulk.Settings));
			if (applier.RegionEnabled != null && l < applier.RegionEnabled.Length)
			{
				applier.RegionEnabled[l] = flag2;
			}
			if (flag2 && l < 31)
			{
				num6 |= 1 << l;
			}
			if (!flag2)
			{
				if (sbSkinRegion3.Mesh != null && !sbSkinRegion3.IsCloth && !sbSkinRegion3.Mesh.Active)
				{
					sbSkinRegion3.Mesh.PendingReset = false;
				}
			}
			else
			{
				EnsureShellCapacity(_shellRegionCount + 1);
				_shellRegions[_shellRegionCount++] = sbSkinRegion3;
			}
		}
		float realtimeSinceStartup2 = Time.realtimeSinceStartup;
		for (int m = 0; m < _shellRegionCount; m++)
		{
			SbSkinRegion sbSkinRegion4 = _shellRegions[m];
			if (sbSkinRegion4.Mesh.PendingReset)
			{
				sbSkinRegion4.Shell.NeedsReset = true;
				sbSkinRegion4.Mesh.PendingReset = false;
			}
			sbSkinRegion4.Shell.SolvedThisFrame = false;
		}
		SbShellSolver.PrepareFrame();
		long contactAt = Stopwatch.GetTimestamp();
		owner.PerfSeg[0] += SegMs(segAt, contactAt);
		partAt = SbAllocProbe.Open();
		SbCapsuleSnapshot sbCapsuleSnapshot = (_jobCaps = owner.CaptureContactSnapshot(num));
		SbAllocProbe.Close(SbAllocProbe.Capture, partAt);
		owner.PerfContactMs += (float)((double)(Stopwatch.GetTimestamp() - contactAt) * 1000.0 / (double)Stopwatch.Frequency);
		owner.PerfSolves++;
		owner.SolveTick++;
		owner.SolveStride = stride;
		_jobShellDt = num;
		bool flag3 = SbMain.MorphLayerOn && !SbShellSolver.BypassActive && !SbShellAsync.HangDetected && (SbMain.CfgThreadingVerify == null || !SbMain.CfgThreadingVerify.Value || owner.ShellThreadingVerified);
		bool flag4 = SbMain.CfgThreadingVerify != null && SbMain.CfgThreadingVerify.Value && !owner.ShellThreadingVerified;
		float num7 = Time.realtimeSinceStartup - realtimeSinceStartup2;
		if (FrameJobPossible(owner, flag3, flag, flag4))
		{
			float realtimeSinceStartup3 = Time.realtimeSinceStartup;
			partAt = SbAllocProbe.Open();
			if (PipelineMeasure && owner.Pipe.Applied && owner.Pipe.Body == applier)
			{
				MeasureFrameJob(applier, original, num6);
			}
			FrameJobDispatch(owner, applier, original, num6, sbCapsuleSnapshot, num);
			SbAllocProbe.Close(SbAllocProbe.Dispatch, partAt);
			// Same frame waits only while the flesh changes (a touch that
			// stands still shows the same body every frame, LastResultStill)
			// and only for a job that fits (SameFrameFits). A recording waits
			// for every job.
			owner.SameFrameJob = (SbMain.ContactSameFrame && owner.ContactLive && !owner.LastResultStill && owner.SameFrameFits) || SbClock.Capturing;
			owner.PerfFrameJobs++;
			float realtimeSinceStartup4 = Time.realtimeSinceStartup;
			owner.LastLateUpdateMs = (realtimeSinceStartup4 - realtimeSinceStartup) * 1000f;
			if (owner.LastLateUpdateMs > owner.PeakLateUpdateMs)
			{
				owner.PeakLateUpdateMs = owner.LastLateUpdateMs;
			}
			if (applier.LastMaxDispMm > owner.PeakSoftDispMm)
			{
				owner.PeakSoftDispMm = applier.LastMaxDispMm;
			}
			owner.AccumulateStageTimings(0f, (num7 + realtimeSinceStartup4 - realtimeSinceStartup3) * 1000f, 0f, 0f, 0f, 0f);
			owner.LastChainMs = 0f;
			owner.LastMorphMs = 0f;
			for (int n = 0; n < _shellRegionCount; n++)
			{
				SbShell shell = _shellRegions[n].Shell;
				if (shell != null)
				{
					shell.SolveMsInWindow += owner.AsyncJob.SolveMs;
					shell.SolveFramesInWindow++;
					shell.AccumulateStageWindow();
				}
			}
			_jobCaps = null;
			return;
		}
		JoinPipelinedJobs();
		if (WorkerHangFatal)
		{
			return;
		}
		_psRegionCount = 0;
		for (int num8 = 0; num8 < _shellRegionCount; num8++)
		{
			EnsurePsCapacity(_psRegionCount + 1);
			_psRegionOrig[_psRegionCount] = original;
			_psRegions[_psRegionCount++] = _shellRegions[num8];
		}
		float realtimeSinceStartup5 = Time.realtimeSinceStartup;
		for (int num9 = 0; num9 < _psRegionCount; num9++)
		{
			UpdateSkinMatrices(_psRegions[num9], original);
		}
		_jobOrig = original;
		_jobApplier = applier;
		bool flag5 = (LastSkinPar = flag && RunPureSkinParallel());
		LastSkinChunks = (flag5 ? _psChunkCount : 0);
		if (WorkerHangFatal)
		{
			return;
		}
		if (!flag5)
		{
			for (int num10 = 0; num10 < _psRegionCount; num10++)
			{
				PureSkinRange(_psRegions[num10], original, 0, _psRegions[num10].VertIdx.Length);
			}
		}
		if (SkinVerify)
		{
			for (int num11 = 0; num11 < _psRegionCount; num11++)
			{
				VerifySkinBits(_psRegions[num11], original);
			}
		}
		if (flag5 && SbMain.CfgThreadingVerify != null && SbMain.CfgThreadingVerify.Value)
		{
			float num12 = VerifyPureSkin();
			if (num12 > applier.VerifyMaxPureSkinMmInWindow)
			{
				applier.VerifyMaxPureSkinMmInWindow = num12;
			}
		}
		SetAskinTables(applier, num6);
		float realtimeSinceStartup6 = Time.realtimeSinceStartup;
		num3 += realtimeSinceStartup6 - realtimeSinceStartup5;
		num4 += num7;
		_volumeDeferredCount = 0;
		float realtimeSinceStartup7 = Time.realtimeSinceStartup;
		for (int num13 = 0; num13 < _psRegionCount; num13++)
		{
			SbSkinRegion sbSkinRegion5 = _psRegions[num13];
			SbBulk bulk = sbSkinRegion5.Bulk;
			if (bulk == null)
			{
				continue;
			}
			sbSkinRegion5.Shell.VolumeActive = false;
			CaptureVolumeInputs(sbSkinRegion5);
			SbVolume volume = sbSkinRegion5.Shell.Volume;
			if (flag3 && volume != null && volume.SolvesAhead && SbRegions.Volume(bulk.RegionId) && sbSkinRegion5.Shell.Initialized && !sbSkinRegion5.Shell.NeedsReset)
			{
				sbSkinRegion5.Shell.VolumeActive = true;
				sbSkinRegion5.Shell.SolvedThisFrame = true;
				volume.FollowRotation(bulk);
				if (_volumeDeferred.Length <= _volumeDeferredCount)
				{
					Array.Resize(ref _volumeDeferred, _volumeDeferredCount * 2 + 2);
				}
				_volumeDeferred[_volumeDeferredCount++] = sbSkinRegion5;
			}
			else if (SbMain.MorphLayerOn)
			{
				SbTissue.Bake(bulk, sbSkinRegion5.Shell, sbSkinRegion5.PureSkinPosCache, num);
			}
			else
			{
				ClearMorphField(sbSkinRegion5.Shell);
				if (bulk.Tissue != null)
				{
					bulk.Tissue.Ready = false;
				}
			}
		}
		owner.LastMorphMs = (Time.realtimeSinceStartup - realtimeSinceStartup7) * 1000f;
		if (PipelineMeasure && owner.Pipe.Applied && owner.Pipe.Body == applier)
		{
			MeasurePipelineError(applier, original);
		}
		bool flag6 = false;
		if (!flag6)
		{
			if (flag4 && flag && _shellRegionCount > 0)
			{
				VerifyShellAgainstSingleThread(owner);
			}
			else
			{
				RunShellSolve(flag);
			}
			if (WorkerHangFatal)
			{
				return;
			}
		}
		float realtimeSinceStartup8 = Time.realtimeSinceStartup;
		num4 += realtimeSinceStartup8 - realtimeSinceStartup6;
		bool flag7 = PipelineAllowed(flag3, flag, flag4) && _volumeDeferredCount > 0;
		float num14 = realtimeSinceStartup8;
		float num15 = realtimeSinceStartup8;
		float num16 = realtimeSinceStartup8;
		float num17 = realtimeSinceStartup8;
		float num18 = realtimeSinceStartup8;
		if (flag7)
		{
			PipelinePrepare(owner, applier, original, out _);
		}
		else
		{
			if (flag6)
			{
				for (int num19 = 0; num19 < _shellRegionCount; num19++)
				{
					SbShell shell2 = _shellRegions[num19].Shell;
					if (shell2 != null && (shell2.NeedsReset || !shell2.Initialized))
					{
						Array.Clear(shell2.Disp, 0, shell2.Count);
					}
				}
			}
			bool flag8 = false;
			for (int num20 = 0; num20 < _shellRegionCount; num20++)
			{
				SbShell shell3 = _shellRegions[num20].Shell;
				if (shell3 != null)
				{
					UpdateParticleActivity(shell3, DispActiveThresholdSq);
					flag8 |= shell3.AnyActive || shell3.ContactShown;
				}
			}
			bool flag9 = !flag8 && !applier.WasActiveLastFrame;
			if (applier.ForceFullWrite)
			{
				applier.ForceFullWrite = false;
				flag9 = false;
			}
			applier.WasActiveLastFrame = flag8;
			if (!flag9)
			{
				SnapRegionFields(applier);
				LastXferPar = flag && RunFinalizeParallel(applier, original);
				if (!LastXferPar)
				{
					if (WorkerHangFatal)
					{
						return;
					}
					FinalizeApplier(applier, original);
				}
				num14 = Time.realtimeSinceStartup;
				num5 += num14 - realtimeSinceStartup8;
				if (!RunBodyNormals(flag, applier, original))
				{
					return;
				}
				num15 = Time.realtimeSinceStartup;
				if (flag && SbMain.CfgThreadingVerify != null && SbMain.CfgThreadingVerify.Value)
				{
					VerifyAgainstSingleThread(applier, original);
				}
				num16 = Time.realtimeSinceStartup;
				SbSoft.ApplyVerticesNormalsTangents(applier.Smr, original, applier.WorkVerts, applier.WorkNormals, null, recalcBounds: false);
				num17 = Time.realtimeSinceStartup;
				if (SbShellSolver.BypassActive)
				{
					VerifyBypassAgainstPureSkin(owner, applier, original);
				}
				TickClothForOwner(owner, applier, original);
				num18 = Time.realtimeSinceStartup;
			}
		}
		float num21 = 0f;
		if (flag6 && _shellRegionCount > 0)
		{
			float realtimeSinceStartup9 = Time.realtimeSinceStartup;
			SbShellAsyncJob asyncJob2 = owner.AsyncJob;
			if (asyncJob2.Regions.Length < _shellRegionCount)
			{
				asyncJob2.Regions = new SbSkinRegion[_shellRegionCount];
			}
			int count = 0;
			for (int num22 = 0; num22 < _shellRegionCount; num22++)
			{
				SbShell shell4 = _shellRegions[num22].Shell;
				if (shell4 != null)
				{
					shell4.SolvedThisFrame = false;
					if (SbShellSolver.ComputeTargetsOnly(shell4))
					{
						asyncJob2.Regions[count++] = _shellRegions[num22];
					}
				}
			}
			asyncJob2.Count = count;
			owner.AsyncCaps.CopyFrom(sbCapsuleSnapshot);
			asyncJob2.Caps = owner.AsyncCaps;
			asyncJob2.Dt = num;
			asyncJob2.AfterSolve = null;
			asyncJob2.Owner = null;
			asyncJob2.BeforeSolve = null;
			asyncJob2.PrepareRegion = null;
			num21 = (Time.realtimeSinceStartup - realtimeSinceStartup9) * 1000f;
			SbShellAsync.Dispatch(asyncJob2);
			for (int num23 = 0; num23 < _shellRegionCount; num23++)
			{
				SbShell shell5 = _shellRegions[num23].Shell;
			}
		}
		if (_volumeDeferredCount > 0)
		{
			float realtimeSinceStartup10 = Time.realtimeSinceStartup;
			SbShellAsyncJob asyncJob3 = owner.AsyncJob;
			if (asyncJob3.Regions.Length < _volumeDeferredCount)
			{
				asyncJob3.Regions = new SbSkinRegion[_volumeDeferredCount];
			}
			int num24 = 0;
			for (int num25 = 0; num25 < _volumeDeferredCount; num25++)
			{
				SbSkinRegion sbSkinRegion6 = _volumeDeferred[num25];
				_volumeDeferred[num25] = null;
				SbShell shell6 = sbSkinRegion6.Shell;
				SbTissue.Bake(sbSkinRegion6.Bulk, shell6, sbSkinRegion6.PureSkinPosCache, num);
				shell6.SolvedThisFrame = false;
				if (shell6.VolumeActive && SbShellSolver.ComputeTargetsOnly(shell6))
				{
					asyncJob3.Regions[num24++] = sbSkinRegion6;
				}
			}
			_volumeDeferredCount = 0;
			asyncJob3.Count = num24;
			asyncJob3.AfterSolve = null;
			asyncJob3.Owner = null;
			asyncJob3.BeforeSolve = null;
			asyncJob3.PrepareRegion = null;
			if (num24 > 0)
			{
				owner.AsyncCaps.CopyFrom(sbCapsuleSnapshot);
				asyncJob3.Caps = owner.AsyncCaps;
				asyncJob3.Dt = num;
				if (flag7)
				{
					asyncJob3.AfterSolve = _pipelineMap;
					asyncJob3.Owner = owner;
					owner.Pipe.InFlight = true;
				}
				SbShellAsync.Dispatch(asyncJob3);
			}
			num21 += (Time.realtimeSinceStartup - realtimeSinceStartup10) * 1000f;
		}
		if (flag7 && !owner.Pipe.InFlight)
		{
			PipelineMapNow(owner);
			ApplyPipelined(owner, applier, original);
		}
		float realtimeSinceStartup11 = Time.realtimeSinceStartup;
		owner.LastLateUpdateMs = (realtimeSinceStartup11 - realtimeSinceStartup) * 1000f;
		if (owner.LastLateUpdateMs > owner.PeakLateUpdateMs)
		{
			owner.PeakLateUpdateMs = owner.LastLateUpdateMs;
		}
		if (applier.LastMaxDispMm > owner.PeakSoftDispMm)
		{
			owner.PeakSoftDispMm = applier.LastMaxDispMm;
		}
		owner.AccumulateStageTimings(num3 * 1000f, num4 * 1000f + num21, (num15 - num14) * 1000f, (num17 - num16) * 1000f, (num18 - num17) * 1000f, num5 * 1000f);
		owner.LastChainMs = 0f;
		owner.LastMorphMs = 0f;
		float num26 = (flag6 ? owner.AsyncJob.SolveMs : (num4 * 1000f));
		for (int num27 = 0; num27 < _shellRegionCount; num27++)
		{
			SbShell shell7 = _shellRegions[num27].Shell;
			if (shell7 != null)
			{
				shell7.SolveMsInWindow += num26;
				shell7.SolveFramesInWindow++;
				shell7.AccumulateStageWindow();
			}
		}
		_jobCaps = null;
	}

	private static void ClearMorphField(SbShell sh)
	{
		if (sh != null && sh.MorphD != null)
		{
			Array.Clear(sh.MorphD, 0, sh.MorphD.Length);
			sh.MorphActive = false;
		}
	}

	private static void UpdateParticleActivity(SbShell sh, float thrSq)
	{
		int count = sh.Count;
		if (sh.PActive == null || sh.PActive.Length != count)
		{
			sh.PActive = new bool[count];
			sh.PActiveScratch = new bool[count];
		}
		bool[] pActiveScratch = sh.PActiveScratch;
		bool[] pActive = sh.PActive;
		Vector3[] disp = sh.Disp;
		Vector3[] array = (sh.MorphActive ? sh.MorphD : null);
		bool flag = false;
		for (int i = 0; i < count; i++)
		{
			flag |= (pActiveScratch[i] = disp[i].sqrMagnitude > thrSq || (array != null && array[i].sqrMagnitude > thrSq));
		}
		sh.AnyActive = flag;
		if (!flag)
		{
			Array.Clear(pActive, 0, count);
			return;
		}
		int[] nbrStart = sh.NbrStart;
		int[] nbrList = sh.NbrList;
		for (int j = 0; j < count; j++)
		{
			bool flag2 = pActiveScratch[j];
			if (!flag2 && nbrStart != null && nbrList != null)
			{
				int num = nbrStart[j];
				int num2 = nbrStart[j + 1];
				for (int k = num; k < num2; k++)
				{
					if (pActiveScratch[nbrList[k]])
					{
						flag2 = true;
						break;
					}
				}
			}
			pActive[j] = flag2;
		}
	}

	internal static void TriggerAsyncHangEmergencyStop(string reason, Exception e)
	{
		TriggerWorkerHangEmergencyStop("async shell (" + reason + ")", e);
	}

	private static void EnsureShellCapacity(int n)
	{
		if (_shellRegions.Length < n)
		{
			Array.Resize(ref _shellRegions, Mathf.Max(n, _shellRegions.Length * 2));
		}
	}

	private static void ShellSolveChunk(int c)
	{
		if (c >= 0 && c < _shellRegionCount)
		{
			SbSkinRegion sbSkinRegion = _shellRegions[c];
			if (sbSkinRegion != null && sbSkinRegion.Shell != null)
			{
				SbShellSolver.Solve(sbSkinRegion.Shell, _jobCaps, _jobShellDt);
			}
		}
	}

	internal static string DescribeParallelLive()
	{
		return "par=" + SbWorkers.WorkerCount + "w" + LastSkinChunks + "c/" + (LastSkinPar ? 1 : 0) + (LastXferPar ? 1 : 0) + (LastNrmPar ? 1 : 0) + (SbWorkers.Available ? "" : "!");
	}

	private static void RunShellSolve(bool par)
	{
		LastShellParallel = false;
		if (_shellRegionCount <= 0)
		{
			return;
		}
		if (par && _shellRegionCount > 1)
		{
			Exception error;
			bool hang;
			bool flag = SbWorkers.Run(_bodyShellSolve, _shellRegionCount, out error, out hang);
			if (flag)
			{
				LastShellParallel = true;
			}
			if (HandleBatchResult("shell", flag, error, hang) || hang)
			{
				return;
			}
		}
		for (int i = 0; i < _shellRegionCount; i++)
		{
			ShellSolveChunk(i);
		}
	}

	private static void VerifyShellAgainstSingleThread(SbChara owner)
	{
		int shellRegionCount = _shellRegionCount;
		Vector3[][] array = new Vector3[shellRegionCount][];
		Vector3[][] array2 = new Vector3[shellRegionCount][];
		Vector3[][] array3 = new Vector3[shellRegionCount][];
		Vector3[][] array4 = new Vector3[shellRegionCount][];
		bool[] array5 = new bool[shellRegionCount];
		bool[] array6 = new bool[shellRegionCount];
		Vector3[][] array7 = new Vector3[shellRegionCount][];
		SbVolumeMotion.Snapshot[] array8 = new SbVolumeMotion.Snapshot[shellRegionCount];
		Vector4[] grids = new Vector4[shellRegionCount];
		Vector3[][] array9 = new Vector3[shellRegionCount][];
		bool[] array10 = new bool[shellRegionCount];
		for (int i = 0; i < shellRegionCount; i++)
		{
			SbShell shell = _shellRegions[i].Shell;
			array[i] = (Vector3[])shell.X.Clone();
			array2[i] = (Vector3[])shell.Vel.Clone();
			array3[i] = (Vector3[])shell.TPrev.Clone();
			array4[i] = (Vector3[])shell.Disp.Clone();
			array5[i] = shell.Initialized;
			array6[i] = shell.NeedsReset;
			if (shell.VolumeActive && shell.Volume != null && shell.Volume.Motion != null)
			{
				array8[i] = shell.Volume.Motion.Save();
				grids[i] = shell.Volume.GridState;
				array9[i] = (Vector3[])shell.MorphD.Clone();
				array10[i] = shell.MorphActive;
			}
		}
		for (int j = 0; j < shellRegionCount; j++)
		{
			_shellRegions[j].Shell.SolvedThisFrame = false;
		}
		for (int k = 0; k < shellRegionCount; k++)
		{
			ShellSolveChunk(k);
		}
		for (int l = 0; l < shellRegionCount; l++)
		{
			array7[l] = (Vector3[])_shellRegions[l].Shell.X.Clone();
		}
		for (int m = 0; m < shellRegionCount; m++)
		{
			SbShell shell2 = _shellRegions[m].Shell;
			Array.Copy(array[m], shell2.X, shell2.Count);
			Array.Copy(array2[m], shell2.Vel, shell2.Count);
			Array.Copy(array3[m], shell2.TPrev, shell2.Count);
			Array.Copy(array4[m], shell2.Disp, shell2.Count);
			shell2.Initialized = array5[m];
			shell2.NeedsReset = array6[m];
			if (array8[m] != null)
			{
				shell2.Volume.Motion.Restore(array8[m]);
				shell2.Volume.GridState = grids[m];
				Array.Copy(array9[m], shell2.MorphD, shell2.Count);
				shell2.MorphActive = array10[m];
			}
			shell2.SolvedThisFrame = false;
		}
		RunShellSolve(par: true);
		float num = 0f;
		for (int n = 0; n < shellRegionCount; n++)
		{
			SbShell shell3 = _shellRegions[n].Shell;
			for (int num2 = 0; num2 < shell3.Count; num2++)
			{
				float num3 = SbUnits.LenToMm((shell3.X[num2] - array7[n][num2]).magnitude);
				if (num3 > num)
				{
					num = num3;
				}
			}
		}
		owner.ShellThreadingVerified = true;
		SbMain.Log.LogInfo("[SoftBody] thread check (once only): " + owner.name + " single-thread vs parallel shell particle position max diff=" + num.ToString("F6") + "mm(regions=" + shellRegionCount + ". Region jobs only touch their own region's arrays, so 0 is correct)");
	}

	private static void UpdateExclusionMask(SbSkinApplier applier)
	{
		// A garment's region follows every part of its kind (a sleeve both
		// arm parts, tights the butt and both leg parts) but carries the
		// first part's switch. Excluded by that one switch, a sleeve's
		// shading froze while the forearm still moved it. A garment only
		// takes the skin's own movement, which a part switched off does
		// not have, so it needs no exclusion of its own.
		if (applier == null || applier.ExcludedVert == null || applier.IsCloth)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < applier.Regions.Count; i++)
		{
			if (SbUI.IsGroupDisabled(applier.Regions[i].Bulk))
			{
				flag = true;
				break;
			}
		}
		if (!flag && !applier.HasExclusions)
		{
			return;
		}
		Array.Clear(applier.ExcludedVert, 0, applier.ExcludedVert.Length);
		applier.HasExclusions = flag;
		if (!flag)
		{
			return;
		}
		for (int j = 0; j < applier.Regions.Count; j++)
		{
			SbSkinRegion sbSkinRegion = applier.Regions[j];
			if (!SbUI.IsGroupDisabled(sbSkinRegion.Bulk) || sbSkinRegion.LocalToApplier == null)
			{
				continue;
			}
			for (int k = 0; k < sbSkinRegion.LocalToApplier.Length; k++)
			{
				int num = sbSkinRegion.LocalToApplier[k];
				if (num >= 0)
				{
					applier.ExcludedVert[num] = true;
				}
			}
		}
		for (int l = 0; l < applier.Regions.Count; l++)
		{
			SbSkinRegion sbSkinRegion2 = applier.Regions[l];
			if (SbUI.IsGroupDisabled(sbSkinRegion2.Bulk) || sbSkinRegion2.LocalToApplier == null)
			{
				continue;
			}
			for (int m = 0; m < sbSkinRegion2.LocalToApplier.Length; m++)
			{
				int num2 = sbSkinRegion2.LocalToApplier[m];
				if (num2 >= 0)
				{
					applier.ExcludedVert[num2] = false;
				}
			}
		}
	}

	private static void RestoreApplierToOrigAndApply(SbSkinApplier applier, SbOriginalMeshData orig)
	{
		if (applier == null || orig == null || applier.AffectedVertList == null)
		{
			return;
		}
		for (int i = 0; i < applier.AffectedVertList.Length; i++)
		{
			int num = applier.AffectedVertList[i];
			applier.WorkVerts[num] = orig.BaseVertices[num];
			if (orig.HasNormals)
			{
				applier.WorkNormals[num] = orig.Normals[num];
			}
			if (applier.WorkTangents != null && orig.HasTangents && orig.Tangents != null)
			{
				applier.WorkTangents[num] = orig.Tangents[num];
			}
			applier.LastDispWorldAtVert[i] = Vector3.zero;
			if (applier.NormalDeformed != null)
			{
				applier.NormalDeformed[i] = false;
			}
			if (applier.TangentDeformed != null)
			{
				applier.TangentDeformed[i] = false;
			}
		}
		applier.LastMaxDispMm = 0f;
		applier.DispStamp++;
		SbSoft.ApplyVerticesNormalsTangents(applier.Smr, orig, applier.WorkVerts, applier.WorkNormals, applier.WorkTangents, recalcBounds: false);
	}

	/// <summary>"Every Nth frame" counts this character's solves,
	/// not the game's frames. With Balanced/Fast the flesh is solved only every
	/// 2nd/3rd frame, on the character's own phase, and Time.frameCount % N
	/// could then never fall on a solved frame: the clothes with little
	/// following and the clothes' shading would stay as they are while the
	/// skin moves (skin through the jacket on Fast). A solve
	/// that covers several frames counts as that many.</summary>
	private static bool EveryNthSolve(SbChara owner, int frames)
	{
		if (frames <= 1 || owner == null)
		{
			return true;
		}
		int stride = Math.Max(1, owner.SolveStride);
		int solves = (frames + stride - 1) / stride;
		return solves <= 1 || owner.SolveTick % solves == 0;
	}

	private static bool ShouldUpdateClothLowImpactThisFrame(SbChara owner)
	{
		return EveryNthSolve(owner, (SbMain.CfgClothLowImpactInterval != null) ? SbMain.CfgClothLowImpactInterval.Value : 2);
	}

	private static bool ShouldUpdateClothNormalsThisFrame(SbChara owner)
	{
		return EveryNthSolve(owner, 2);
	}

	private static bool ShouldUpdateClothThisFrame(SbChara owner)
	{
		return EveryNthSolve(owner, (SbMain.CfgClothUpdateInterval == null) ? 1 : SbMain.CfgClothUpdateInterval.Value);
	}

	private static void TickClothForOwner(SbChara owner, SbSkinApplier bodyApplier, SbOriginalMeshData bodyOrig)
	{
		SbSkinPipe pipe = owner.Pipe;
		bool flag = ClothPrepare(owner, pipe) && ClothCompute(pipe, bodyApplier, inFrame: true);
		if (flag)
		{
			ClothApply(pipe);
		}
		if (SkinUnderCloth(bodyApplier, bodyOrig, flag, pipe.ClothParWorkers))
		{
			SbSoft.ApplyVerticesNormalsTangents(bodyApplier.Smr, bodyOrig, bodyApplier.WorkVerts, SkinUnderFineWrite ? bodyApplier.WorkNormals : null, null, recalcBounds: false);
		}
		pipe.ClearCloth();
	}

	/// <summary>A garment that barely follows the body
	/// (ClothLowImpact) may skip frames only while its own follow moved it
	/// less than this; above it, it follows every frame - a skipped frame
	/// under strong shaking would leave it a frame or two behind the skin.
	/// (Its own follow, not the whole body's motion: a swinging breast does
	/// not make a sock's few vertices at the knee go up every frame.)</summary>
	private const float LowImpactSkipBelowMm = 3f;

	private static bool ClothPrepare(SbChara owner, SbSkinPipe pipe)
	{
		pipe.ClearCloth();
		if (owner.ClothSmrs == null)
		{
			return false;
		}
		if (!ShouldUpdateClothThisFrame(owner))
		{
			return false;
		}
		bool lowImpactFrame = ShouldUpdateClothLowImpactThisFrame(owner);
		for (int i = 0; i < owner.ClothSmrs.Count; i++)
		{
			SkinnedMeshRenderer skinnedMeshRenderer = owner.ClothSmrs[i];
			if (skinnedMeshRenderer == null)
			{
				continue;
			}
			if (!skinnedMeshRenderer.enabled || !skinnedMeshRenderer.gameObject.activeInHierarchy)
			{
				// A garment hidden in mid-swing goes back to the game's shape at
				// once: the follow does not run on it while it is hidden, and it
				// may be shown again on a body at rest, where no pass runs either.
				SbSkinApplier hidden = GetApplier(skinnedMeshRenderer);
				if (hidden != null && hidden.Built && hidden.LastMaxDispMm > 0f)
				{
					RestoreApplierToOrigAndApply(hidden, SbSoft.GetOriginal(skinnedMeshRenderer));
				}
				continue;
			}
			SbSkinApplier applier = GetApplier(skinnedMeshRenderer);
			if (applier == null || !applier.Built || applier.ClothFollowVertCount <= 0 || (applier.ClothLowImpact && !lowImpactFrame && applier.LastMaxDispMm < LowImpactSkipBelowMm))
			{
				continue;
			}
			SbOriginalMeshData original = SbSoft.GetOriginal(skinnedMeshRenderer);
			if (original == null)
			{
				continue;
			}
			pipe.ClothAppliers.Add(applier);
			pipe.ClothSmrs.Add(skinnedMeshRenderer);
			pipe.ClothOrigs.Add(original);
			for (int j = 0; j < applier.Regions.Count; j++)
			{
				SbSkinRegion sbSkinRegion = applier.Regions[j];
				if (sbSkinRegion.IsCloth && sbSkinRegion.ClothFollowLocalIdx != null && sbSkinRegion.ClothFollowLocalIdx.Length != 0)
				{
					UpdateSkinMatrices(sbSkinRegion, original);
					pipe.ClothRegions.Add(sbSkinRegion);
					pipe.ClothRegionOrigs.Add(original);
				}
			}
		}
		int count = pipe.ClothAppliers.Count;
		if (count == 0)
		{
			return false;
		}
		if (pipe.ClothPar.Length < count)
		{
			pipe.ClothPar = new bool[count * 2];
			pipe.ClothGarmentMs = new float[count * 2];
		}
		pipe.ClothParWorkers = PrepareThreadingWorkersOnly();
		pipe.ClothNormals = ShouldUpdateClothNormalsThisFrame(owner);
		for (int k = 0; k < count; k++)
		{
			SbSkinApplier sbSkinApplier = pipe.ClothAppliers[k];
			UpdateExclusionMask(sbSkinApplier);
			pipe.ClothPar[k] = PrepareThreading(sbSkinApplier);
			if (pipe.ClothNormals && pipe.ClothOrigs[k].HasNormals && sbSkinApplier.AffectedVertList != null && sbSkinApplier.AffectedVertList.Length != 0)
			{
				if (sbSkinApplier.ClothNormals == null || !sbSkinApplier.ClothNormals.Matches(sbSkinApplier))
				{
					sbSkinApplier.ClothNormals = new SbSkinnedNormals(sbSkinApplier, pipe.ClothOrigs[k]);
				}
				sbSkinApplier.ClothNormals.Snapshot(sbSkinApplier, pipe.ClothOrigs[k]);
			}
		}
		pipe.ClothActive = true;
		return true;
	}

	private static bool ClothCompute(SbSkinPipe pipe, SbSkinApplier bodyApplier, bool inFrame)
	{
		long timestamp = Stopwatch.GetTimestamp();
		_clothAppliersThisFrame.Clear();
		_clothSmrsThisFrame.Clear();
		_clothOrigsThisFrame.Clear();
		for (int i = 0; i < pipe.ClothAppliers.Count; i++)
		{
			_clothAppliersThisFrame.Add(pipe.ClothAppliers[i]);
			_clothSmrsThisFrame.Add(pipe.ClothSmrs[i]);
			_clothOrigsThisFrame.Add(pipe.ClothOrigs[i]);
		}
		int count = _clothAppliersThisFrame.Count;
		if (!pipe.ClothSkinned)
		{
			_psRegionCount = 0;
			for (int j = 0; j < pipe.ClothRegions.Count; j++)
			{
				EnsurePsCapacity(_psRegionCount + 1);
				_psRegionOrig[_psRegionCount] = pipe.ClothRegionOrigs[j];
				_psRegions[_psRegionCount++] = pipe.ClothRegions[j];
			}
			_jobOrig = null;
			bool flag = pipe.ClothParWorkers && RunPureSkinParallel();
			if (WorkerHangFatal)
			{
				_psRegionCount = 0;
				return false;
			}
			if (!flag)
			{
				for (int k = 0; k < _psRegionCount; k++)
				{
					FrameSkinRange(_psRegions[k], _psRegionOrig[k], 0, FrameSkinCount(_psRegions[k]));
				}
			}
			_psRegionCount = 0;
		}
		ClothRowsPrepare(bodyApplier);
		ContactClothPrepare(bodyApplier);
		ContactUnderTick(bodyApplier);
		if (bodyApplier != null && bodyApplier.Built)
		{
			RunClothPrep(bodyApplier, nodes: true, pipe.ClothParWorkers);
			if (WorkerHangFatal)
			{
				return false;
			}
			RunClothField(bodyApplier, pipe.ClothParWorkers);
			if (WorkerHangFatal)
			{
				return false;
			}
			RunClothPrep(bodyApplier, nodes: false, pipe.ClothParWorkers);
			if (WorkerHangFatal)
			{
				return false;
			}
		}
		if (_clothPar.Length < count)
		{
			_clothPar = new bool[count * 2];
		}
		bool flag2 = pipe.ClothParWorkers;
		for (int l = 0; l < count; l++)
		{
			SbSkinApplier sbSkinApplier = _clothAppliersThisFrame[l];
			_clothPar[l] = pipe.ClothPar[l];
			if (!_clothPar[l])
			{
				flag2 = false;
			}
			sbSkinApplier.LastMaxDispMm = 0f;
		}
		bool flag3 = flag2 && ClothFollowJoint && RunClothFollowJoint(bodyApplier);
		if (WorkerHangFatal)
		{
			return false;
		}
		if (!flag3)
		{
			for (int m = 0; m < count; m++)
			{
				SbSkinApplier sbSkinApplier2 = _clothAppliersThisFrame[m];
				int appliedCount = 0;
				float maxDispMm = 0f;
				EnsureClothFollowSkip(sbSkinApplier2);
				for (int n = 0; n < sbSkinApplier2.Regions.Count; n++)
				{
					SbSkinRegion sbSkinRegion = sbSkinApplier2.Regions[n];
					if (sbSkinRegion.IsCloth)
					{
						UpdateClothFollowRegion(bodyApplier, sbSkinApplier2, sbSkinRegion, _clothOrigsThisFrame[m], _clothPar[m], ref appliedCount, ref maxDispMm);
						if (WorkerHangFatal)
						{
							return false;
						}
					}
				}
				sbSkinApplier2.LastMaxDispMm = maxDispMm;
			}
		}
		ContactUnderFrame(bodyApplier);
		double num = 1000.0 / (double)Stopwatch.Frequency;
		float num2 = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * num / (double)count);
		if (_clothNormalsDone.Length < count)
		{
			_clothNormalsDone = new bool[count * 2];
		}
		for (int num3 = 0; num3 < count; num3++)
		{
			_clothNormalsDone[num3] = false;
		}
		long timestamp2 = Stopwatch.GetTimestamp();
		_cnTried = false;
		if (pipe.ClothNormals && pipe.ClothParWorkers && !ClothNormalsSmall(count))
		{
			return false;
		}
		float num4 = (_cnTried ? ((float)((double)(Stopwatch.GetTimestamp() - timestamp2) * num / (double)_cnCount)) : 0f);
		for (int num5 = 0; num5 < count; num5++)
		{
			SbSkinApplier sbSkinApplier3 = _clothAppliersThisFrame[num5];
			SbOriginalMeshData sbOriginalMeshData = _clothOrigsThisFrame[num5];
			long timestamp3 = Stopwatch.GetTimestamp();
			if (pipe.ClothNormals && sbSkinApplier3.ClothNormals != null && sbOriginalMeshData.HasNormals && sbSkinApplier3.AffectedVertList != null && sbSkinApplier3.AffectedVertList.Length != 0)
			{
				if (!_clothNormalsDone[num5] && !sbSkinApplier3.ClothNormals.RunStages(sbSkinApplier3, sbOriginalMeshData, tangents: true, _clothPar[num5]))
				{
					return false;
				}
				if (inFrame && _clothPar[num5] && SbMain.CfgThreadingVerify != null && SbMain.CfgThreadingVerify.Value)
				{
					VerifyClothAgainstSingleThread(bodyApplier, sbSkinApplier3, sbOriginalMeshData);
				}
			}
			pipe.ClothGarmentMs[num5] = (float)((double)(Stopwatch.GetTimestamp() - timestamp3) * num) + num2;
		}
		for (int num6 = 0; num6 < _cnCount; num6++)
		{
			if (!_cnTried)
			{
				break;
			}
			pipe.ClothGarmentMs[_cnSmall[num6]] += num4;
		}
		return true;
	}

	private static bool ClothNormalsSmall(int garments)
	{
		if (_cnSmall.Length < garments)
		{
			_cnSmall = new int[garments * 2];
		}
		_cnCount = 0;
		for (int i = 0; i < garments; i++)
		{
			SbSkinApplier sbSkinApplier = _clothAppliersThisFrame[i];
			SbOriginalMeshData sbOriginalMeshData = _clothOrigsThisFrame[i];
			if (_clothPar[i] && sbSkinApplier.ClothNormals != null && sbOriginalMeshData.HasNormals && sbSkinApplier.AffectedVertList != null && sbSkinApplier.AffectedVertList.Length != 0 && sbSkinApplier.ClothNormals.AllSerial(sbSkinApplier))
			{
				_cnSmall[_cnCount++] = i;
			}
		}
		if (_cnCount < 2 || !SbWorkers.Available)
		{
			return true;
		}
		_cnTried = true;
		if (SbWorkers.Run(_clothNormalsChunk, _cnCount, out var error, out var hang))
		{
			for (int j = 0; j < _cnCount; j++)
			{
				_clothNormalsDone[_cnSmall[j]] = true;
			}
			return true;
		}
		HandleBatchResult("garment shading", ok: false, error, hang);
		return !hang;
	}

	/// <summary>Writes the garments. A garment whose vertices did
	/// not change since its last upload (the breasts swing, the skirt on
	/// the still legs maps to the same shape) is not uploaded again, like
	/// the body. A frame with normals still goes up if the
	/// last upload had none.</summary>
	private static void ClothApply(SbSkinPipe pipe)
	{
		for (int i = 0; i < pipe.ClothAppliers.Count; i++)
		{
			SbSkinApplier sbSkinApplier = pipe.ClothAppliers[i];
			SkinnedMeshRenderer skinnedMeshRenderer = pipe.ClothSmrs[i];
			if (!(skinnedMeshRenderer == null) && sbSkinApplier != null && sbSkinApplier.Built)
			{
				SbOriginalMeshData orig = pipe.ClothOrigs[i];
				long timestamp = Stopwatch.GetTimestamp();
				bool clothNormals = pipe.ClothNormals;
				if (!(sbSkinApplier.UploadedNormals || !clothNormals) || !SameAsUploaded(sbSkinApplier))
				{
					if (SbSoft.ApplyVerticesNormalsTangents(skinnedMeshRenderer, orig, sbSkinApplier.WorkVerts, clothNormals ? sbSkinApplier.WorkNormals : null, clothNormals ? sbSkinApplier.WorkTangents : null, recalcBounds: false))
					{
						RememberUpload(sbSkinApplier);
						sbSkinApplier.UploadedNormals = clothNormals;
					}
					else
					{
						sbSkinApplier.UploadedVerts = null;
					}
				}
				sbSkinApplier.PerfAccumMs += pipe.ClothGarmentMs[i] + (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
				sbSkinApplier.PerfAccumFrames++;
			}
		}
	}

	/// <summary>A body touched one of the applier's parts in their last
	/// solve, or a dent of it still shows (SbVolume.Touched).</summary>
	private static bool AnyTouched(SbSkinApplier ap)
	{
		for (int i = 0; i < ap.Regions.Count; i++)
		{
			SbSkinRegion region = ap.Regions[i];
			SbVolume volume = (region != null && !region.IsCloth && region.Shell != null) ? region.Shell.Volume : null;
			if (volume != null && volume.Touched)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Contact > Same frame, at the frame's end (SbFrameEnd, after
	/// every character dispatched its job, so they solve side by side): each
	/// touched character's job of this frame is joined and shown now, not
	/// one frame later - the frame waits for it. Its next tick then finds
	/// nothing to join or show.</summary>
	/// <summary>Same frame waits for a character's job while it takes up to
	/// this (ms, smoothed; SbChara.SameFrameFits)...</summary>
	internal const float SameFrameFitMs = 5f;

	/// <summary>...and stops waiting past this: a heavy touch (a breast's
	/// fine contact takes 10-20 ms) is shown one frame later instead of
	/// holding the frame for it.</summary>
	internal const float SameFrameOverMs = 8f;

	internal static void FinishSameFrameJobs()
	{
		List<SbChara> all = SbChara.LiveCharas;
		for (int i = 0; i < all.Count; i++)
		{
			SbChara owner = all[i];
			if (owner == null || !owner.SameFrameJob)
			{
				continue;
			}
			owner.SameFrameJob = false;
			if (owner.BodySmr == null || !owner.AsyncJob.Pending)
			{
				continue;
			}
			owner.JoinPendingShellJob("same frame");
			if (WorkerHangFatal)
			{
				return;
			}
			SbSkinApplier applier = GetApplier(owner.BodySmr);
			SbOriginalMeshData original = SbSoft.GetOriginal(owner.BodySmr);
			if (applier == null || !applier.Built || original == null)
			{
				continue;
			}
			owner.Pipe.InFlight = false;
			owner.Pipe.Applied = false;
			ApplyPipelined(owner, applier, original);
		}
	}

	private static bool PipelineAllowed(bool volumeAsync, bool par, bool shellVerify)
	{
		if (SbMain.PipelineMappingOn && volumeAsync && par && !shellVerify && !SbShellSolver.BypassActive)
		{
			if (SbMain.CfgThreadingVerify != null)
			{
				return !SbMain.CfgThreadingVerify.Value;
			}
			return true;
		}
		return false;
	}

	private static bool FrameJobPossible(SbChara owner, bool volumeAsync, bool par, bool shellVerify)
	{
		if (!FrameJobEnabled || _shellRegionCount <= 0)
		{
			return false;
		}
		if (!PipelineAllowed(volumeAsync, par, shellVerify))
		{
			return false;
		}
		for (int i = 0; i < _shellRegionCount; i++)
		{
			SbSkinRegion obj = _shellRegions[i];
			SbShell shell = obj.Shell;
			SbBulk bulk = obj.Bulk;
			if (shell == null || bulk == null || !SbRegions.Volume(bulk.RegionId))
			{
				return false;
			}
			SbVolume volume = shell.Volume;
			if (volume == null || !volume.SolvesAhead || !shell.Initialized || shell.NeedsReset)
			{
				return false;
			}
		}
		return true;
	}

	private static void CaptureVolumeInputs(SbSkinRegion region)
	{
		SbBulk bulk = region.Bulk;
		bulk.CapturePose();
		((region.Shell != null) ? region.Shell.Volume : null)?.CaptureMain(bulk);
	}

	private static void SetAskinTables(SbSkinApplier ap, int enabledSignature)
	{
		int count = ap.Regions.Count;
		if (ap.SnapAskin == null || ap.SnapAskin.Length != count)
		{
			ap.SnapAskin = new Matrix4x4[count][];
		}
		if (ap.SnapAskinInv == null || ap.SnapAskinInv.Length != count)
		{
			ap.SnapAskinInv = new Matrix4x4[count][];
		}
		for (int i = 0; i < count; i++)
		{
			ap.SnapAskin[i] = ap.Regions[i].AskinCache;
			ap.SnapAskinInv[i] = ap.Regions[i].AskinInvCache;
		}
		EnsureAskinVertTable(ap, enabledSignature);
	}

	private static float SegMs(long a, long b)
	{
		return (float)((double)(b - a) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private static void FrameJobDispatch(SbChara owner, SbSkinApplier ap, SbOriginalMeshData orig, int enabledSignature, SbCapsuleSnapshot caps, float dt)
	{
		SbSkinPipe pipe = owner.Pipe;
		long t0 = Stopwatch.GetTimestamp();
		for (int i = 0; i < _shellRegionCount; i++)
		{
			SbSkinRegion obj = _shellRegions[i];
			UpdateSkinMatrices(obj, orig);
			CaptureVolumeInputs(obj);
			obj.Shell.VolumeActive = true;
			obj.Shell.SolvedThisFrame = true;
		}
		long t1 = Stopwatch.GetTimestamp();
		SetAskinTables(ap, enabledSignature);
		long t2 = Stopwatch.GetTimestamp();
		PipelinePrepare(owner, ap, orig, out long t3);
		long t4 = Stopwatch.GetTimestamp();
		owner.PerfSeg[1] += SegMs(t0, t1);
		owner.PerfSeg[2] += SegMs(t1, t2);
		owner.PerfSeg[3] += SegMs(t2, t3);
		owner.PerfSeg[4] += SegMs(t3, t4);
		pipe.FrameJob = true;
		SbShellAsyncJob asyncJob = owner.AsyncJob;
		if (asyncJob.Regions.Length < _shellRegionCount)
		{
			asyncJob.Regions = new SbSkinRegion[_shellRegionCount * 2];
		}
		for (int j = 0; j < _shellRegionCount; j++)
		{
			asyncJob.Regions[j] = _shellRegions[j];
		}
		asyncJob.Count = _shellRegionCount;
		owner.AsyncCaps.CopyFrom(caps);
		asyncJob.Caps = owner.AsyncCaps;
		asyncJob.Dt = dt;
		asyncJob.BeforeSolve = _frameSkin;
		asyncJob.PrepareRegion = _framePrepareRegion;
		asyncJob.AfterSolve = _pipelineMap;
		asyncJob.Owner = owner;
		pipe.InFlight = true;
		SbShellAsync.Dispatch(asyncJob);
		owner.PerfSeg[5] += SegMs(t4, Stopwatch.GetTimestamp());
	}

	private static void FrameSkin(SbShellAsyncJob job)
	{
		SbChara owner = job.Owner;
		if (owner == null)
		{
			return;
		}
		SbSkinPipe pipe = owner.Pipe;
		long timestamp = Stopwatch.GetTimestamp();
		lock (JobLock)
		{
			try
			{
				_psRegionCount = 0;
				for (int i = 0; i < pipe.RegionCount; i++)
				{
					EnsurePsCapacity(_psRegionCount + 1);
					_psRegionOrig[_psRegionCount] = pipe.BodyOrig;
					_psRegions[_psRegionCount++] = pipe.Regions[i];
				}
				if (pipe.ClothActive)
				{
					for (int j = 0; j < pipe.ClothRegions.Count; j++)
					{
						EnsurePsCapacity(_psRegionCount + 1);
						_psRegionOrig[_psRegionCount] = pipe.ClothRegionOrigs[j];
						_psRegions[_psRegionCount++] = pipe.ClothRegions[j];
					}
				}
				_jobOrig = null;
				bool flag = pipe.Par && RunPureSkinParallel();
				if (WorkerHangFatal)
				{
					return;
				}
				LastSkinPar = flag;
				LastSkinChunks = (flag ? _psChunkCount : 0);
				if (!flag)
				{
					for (int k = 0; k < _psRegionCount; k++)
					{
						FrameSkinRange(_psRegions[k], _psRegionOrig[k], 0, FrameSkinCount(_psRegions[k]));
					}
				}
				if (SkinVerify)
				{
					for (int l = 0; l < pipe.RegionCount; l++)
					{
						VerifySkinBits(pipe.Regions[l], pipe.BodyOrig);
					}
				}
				pipe.ClothSkinned = pipe.ClothActive;
			}
			finally
			{
				for (int m = 0; m < _psRegionCount; m++)
				{
					_psRegions[m] = null;
					_psRegionOrig[m] = null;
				}
				_psRegionCount = 0;
				_psChunkCount = 0;
			}
		}
		pipe.SkinMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
	}

	private static bool FramePrepareRegion(SbShellAsyncJob job, SbSkinRegion region)
	{
		SbShell shell = region.Shell;
		if (shell == null)
		{
			return false;
		}
		SbTissue.Bake(region.Bulk, shell, region.PureSkinPosCache, job.Dt);
		shell.SolvedThisFrame = false;
		if (shell.VolumeActive)
		{
			return SbShellSolver.ComputeTargetsOnly(shell);
		}
		return false;
	}

	private static void MeasureFrameJob(SbSkinApplier ap, SbOriginalMeshData orig, int enabledSignature)
	{
		JoinPipelinedJobs();
		if (!WorkerHangFatal)
		{
			for (int i = 0; i < _shellRegionCount; i++)
			{
				SbSkinRegion sbSkinRegion = _shellRegions[i];
				UpdateSkinMatrices(sbSkinRegion, orig);
				PureSkinRange(sbSkinRegion, orig, 0, sbSkinRegion.VertIdx.Length);
				CaptureVolumeInputs(sbSkinRegion);
				sbSkinRegion.Shell.Volume.FollowRotation(sbSkinRegion.Bulk);
			}
			SetAskinTables(ap, enabledSignature);
			MeasurePipelineError(ap, orig);
		}
	}

	private static bool AnyMappingJobPending()
	{
		List<SbChara> liveCharas = SbChara.LiveCharas;
		for (int i = 0; i < liveCharas.Count; i++)
		{
			SbChara sbChara = liveCharas[i];
			if (sbChara != null && sbChara.AsyncJob != null && sbChara.AsyncJob.Pending && sbChara.AsyncJob.AfterSolve != null)
			{
				return true;
			}
		}
		return false;
	}

	private static void PipelinePrepare(SbChara owner, SbSkinApplier bodyApplier, SbOriginalMeshData bodyOrig, out long snappedAt)
	{
		SbSkinPipe pipe = owner.Pipe;
		pipe.Body = bodyApplier;
		pipe.BodyOrig = bodyOrig;
		pipe.Par = true;
		pipe.BodyWritten = false;
		pipe.FrameJob = false;
		pipe.SkinMs = 0f;
		if (bodyApplier.BodyNormals == null || !bodyApplier.BodyNormals.Matches(bodyApplier))
		{
			bodyApplier.BodyNormals = new SbSkinnedNormals(bodyApplier, bodyOrig);
		}
		bodyApplier.BodyNormals.Snapshot(bodyApplier, bodyOrig);
		pipe.BodyNormalsSnapped = true;
		if (pipe.Regions.Length < _shellRegionCount)
		{
			pipe.Regions = new SbSkinRegion[_shellRegionCount * 2];
		}
		for (int i = 0; i < _shellRegionCount; i++)
		{
			pipe.Regions[i] = _shellRegions[i];
		}
		pipe.RegionCount = _shellRegionCount;
		snappedAt = Stopwatch.GetTimestamp();
		ClothPrepare(owner, pipe);
	}

	private static void PipelineMap(SbShellAsyncJob job)
	{
		SbChara owner = job.Owner;
		if (owner == null)
		{
			return;
		}
		lock (JobLock)
		{
			try
			{
				PipelineMapCore(owner);
			}
			finally
			{
				ClearPipelineJobRefs();
			}
		}
	}

	private static void PipelineMapNow(SbChara owner)
	{
		PipelineMapCore(owner);
		ClearPipelineJobRefs();
	}

	private static void PipelineMapCore(SbChara owner)
	{
		SbSkinPipe pipe = owner.Pipe;
		SbSkinRegion[] regions = pipe.Regions;
		int regionCount = pipe.RegionCount;
		SbSkinApplier body = pipe.Body;
		SbOriginalMeshData bodyOrig = pipe.BodyOrig;
		pipe.Ready = false;
		pipe.BodyWritten = false;
		if (body == null || bodyOrig == null)
		{
			return;
		}
		double num = 1000.0 / (double)Stopwatch.Frequency;
		long timestamp = Stopwatch.GetTimestamp();
		bool flag = false;
		for (int i = 0; i < regionCount; i++)
		{
			SbShell sbShell = ((regions[i] != null) ? regions[i].Shell : null);
			if (sbShell != null)
			{
				UpdateParticleActivity(sbShell, DispActiveThresholdSq);
				flag |= sbShell.AnyActive || sbShell.ContactShown;
			}
		}
		bool flag2 = !flag && !body.WasActiveLastFrame;
		if (body.ForceFullWrite)
		{
			body.ForceFullWrite = false;
			flag2 = false;
		}
		body.WasActiveLastFrame = flag;
		if (!flag2)
		{
			SnapRegionFields(body);
			if (!pipe.Par || !RunFinalizeParallel(body, bodyOrig))
			{
				if (WorkerHangFatal)
				{
					return;
				}
				FinalizeApplier(body, bodyOrig);
			}
			long timestamp2 = Stopwatch.GetTimestamp();
			pipe.TransferMs = (float)((double)(timestamp2 - timestamp) * num);
			if (!RunBodyNormals(pipe.Par, body, bodyOrig, pipe.BodyNormalsSnapped))
			{
				return;
			}
			long timestamp3 = Stopwatch.GetTimestamp();
			pipe.NormalsMs = (float)((double)(timestamp3 - timestamp2) * num);
			pipe.BodyWritten = true;
			if (pipe.ClothActive && !ClothCompute(pipe, body, inFrame: false))
			{
				pipe.ClearCloth();
			}
			SkinUnderCloth(body, bodyOrig, pipe.ClothActive, pipe.ClothParWorkers);
			pipe.ClothMs = (float)((double)(Stopwatch.GetTimestamp() - timestamp3) * num);
		}
		else
		{
			pipe.TransferMs = (pipe.NormalsMs = (pipe.ClothMs = 0f));
			pipe.ClearCloth();
		}
		for (int j = 0; j < regionCount; j++)
		{
			regions[j] = null;
		}
		pipe.RegionCount = 0;
		pipe.Ready = true;
	}

	private static void ApplyPipelined(SbChara owner, SbSkinApplier bodyApplier, SbOriginalMeshData bodyOrig)
	{
		SbSkinPipe pipe = owner.Pipe;
		if (!pipe.Ready)
		{
			return;
		}
		pipe.Ready = false;
		owner.LastResultStill = false;
		long timestamp = Stopwatch.GetTimestamp();
		SbShellAsyncJob asyncJob = owner.AsyncJob;
		owner.LiveJobs++;
		owner.LiveJobQueueMs += asyncJob.QueueMs;
		owner.LiveJobSkinMs += asyncJob.BeforeMs;
		owner.LiveJobSolveMs += asyncJob.SolvePhaseMs;
		owner.LiveJobMapMs += asyncJob.AfterMs;
		owner.LiveJobMs += asyncJob.SolveMs;
		owner.PerfJobMs += asyncJob.SolveMs;
		float jobMs = asyncJob.SolveMs;
		owner.JobMsSmooth = (owner.JobMsSmooth > 0f) ? (owner.JobMsSmooth + (jobMs - owner.JobMsSmooth) * 0.25f) : jobMs;
		if (owner.SameFrameFits ? (owner.JobMsSmooth > SameFrameOverMs) : (owner.JobMsSmooth <= SameFrameFitMs))
		{
			owner.SameFrameFits = !owner.SameFrameFits;
		}
		if (asyncJob.SolveMs > owner.LiveJobMaxMs)
		{
			owner.LiveJobMaxMs = asyncJob.SolveMs;
		}
		if (pipe.Body != bodyApplier || pipe.BodyOrig != bodyOrig || !bodyApplier.Built)
		{
			pipe.ClearCloth();
			return;
		}
		if (pipe.BodyWritten)
		{
			long tb = Stopwatch.GetTimestamp();
			if (SameAsUploaded(bodyApplier))
			{
				owner.LiveUploadSkips++;
				owner.LiveUploadSkipsWin++;
				owner.LastResultStill = true;
			}
			else
			{
				if (SbSoft.ApplyVerticesNormalsTangents(bodyApplier.Smr, bodyOrig, bodyApplier.WorkVerts, bodyApplier.WorkNormals, null, recalcBounds: false))
				{
					RememberUpload(bodyApplier);
				}
				else
				{
					bodyApplier.UploadedVerts = null;
				}
			}
			long tc = Stopwatch.GetTimestamp();
			owner.LiveApplyBodyMs += (float)((double)(tc - tb) * 1000.0 / (double)Stopwatch.Frequency);
			if (pipe.ClothActive)
			{
				ClothApply(pipe);
				owner.LiveApplyClothMs += (float)((double)(Stopwatch.GetTimestamp() - tc) * 1000.0 / (double)Stopwatch.Frequency);
			}
			pipe.Applied = true;
		}
		pipe.ClearCloth();

		owner.StageTransferMs += pipe.TransferMs;
		owner.StageNormalTangentMs += pipe.NormalsMs;
		owner.StageClothMs += pipe.ClothMs;
		if (pipe.FrameJob)
		{
			owner.StagePureSkinMs += pipe.SkinMs;
		}
		float num = (float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency);
		owner.LiveApplyMs += num;
		owner.PerfApplyMs += num;
		owner.StageMeshWriteMs += num;
	}

	/// <summary>Largest vertex change (mesh units) that still counts as the
	/// same body: well below a pixel at any distance.</summary>
	private const float SameVertex = 2E-06f;

	/// <summary>A still body (resting breasts and lattices, a still
	/// pose) maps to the same vertices every frame; uploading them again costs
	/// 3.6-6.4 ms of the main thread per character. Skipped when the
	/// vertices did not change since this applier's last upload, the mesh is
	/// the same one and nothing else wrote it, and no fine contact is shown
	/// but one a resting breast holds.</summary>
	private static bool SameAsUploaded(SbSkinApplier ap)
	{
		Vector3[] v = ap.WorkVerts;
		Vector3[] u = ap.UploadedVerts;
		if (v == null || u == null || u.Length != v.Length || ap.Smr == null)
		{
			return false;
		}
		Mesh mesh = ap.Smr.sharedMesh;
		if (mesh == null || (object)mesh != ap.UploadedMesh || MfUnity.VertexWrites(mesh) != ap.UploadedWrites)
		{
			return false;
		}
		for (int r = 0; r < ap.Regions.Count; r++)
		{
			SbSkinRegion region = ap.Regions[r];
			if (region != null && (region.FineShown != null || (region.Shell != null && region.Shell.ContactShown)))
			{
				// A breast at rest under a settled touch (SbVolume.RestCheck)
				// shows the same dent every frame: a still body as any other,
				// compared below.
				SbVolume volume = ((region.Shell != null) ? region.Shell.Volume : null);
				if (volume != null && volume.Asleep)
				{
					continue;
				}
				// Fine contact also writes the mesh its own way: full uploads
				// until a few frames after it is gone.
				ap.ContactCooldown = 3;
				return false;
			}
		}
		if (ap.ContactCooldown > 0)
		{
			ap.ContactCooldown--;
			return false;
		}
		for (int i = 0; i < v.Length; i++)
		{
			Vector3 a = v[i];
			Vector3 b = u[i];
			if (Math.Abs(a.x - b.x) > SameVertex || Math.Abs(a.y - b.y) > SameVertex || Math.Abs(a.z - b.z) > SameVertex)
			{
				return false;
			}
		}
		return true;
	}

	private static void RememberUpload(SbSkinApplier ap)
	{
		Vector3[] v = ap.WorkVerts;
		Mesh mesh = (ap.Smr != null) ? ap.Smr.sharedMesh : null;
		if (v == null || mesh == null)
		{
			ap.UploadedVerts = null;
			ap.UploadedMesh = null;
			return;
		}
		if (ap.UploadedVerts == null || ap.UploadedVerts.Length != v.Length)
		{
			ap.UploadedVerts = new Vector3[v.Length];
		}
		Array.Copy(v, ap.UploadedVerts, v.Length);
		ap.UploadedMesh = mesh;
		ap.UploadedWrites = MfUnity.VertexWrites(mesh);
		SbSoft.NoteUploaded(ap.Smr, ap.UploadedVerts);
	}

	/// <summary>The character is not in a close-up: its body is smaller than
	/// the view's height (the performance modes run it at a lower rate).</summary>
	private static bool IsSmallOnScreen(SbChara owner)
	{
		Camera main = Camera.main;
		if (main == null || main.orthographic || owner.BodySmr == null || !owner.BodySmr.isVisible)
		{
			return false;
		}
		Bounds bounds = owner.BodySmr.bounds;
		float dist = Vector3.Dot(bounds.center - main.transform.position, main.transform.forward);
		if (dist <= 0.01f)
		{
			return false;
		}
		float view = 2f * dist * Mathf.Tan(main.fieldOfView * 0.5f * Mathf.Deg2Rad);
		return 2f * bounds.extents.magnitude < view;
	}

	internal static void JoinPipelinedJobs()
	{
		List<SbChara> liveCharas = SbChara.LiveCharas;
		for (int i = 0; i < liveCharas.Count; i++)
		{
			SbChara sbChara = liveCharas[i];
			if (sbChara != null && sbChara.AsyncJob != null && sbChara.AsyncJob.Pending && sbChara.AsyncJob.AfterSolve != null)
			{
				sbChara.JoinPendingShellJob("pipeline");
			}
		}
	}

	private static void SnapRegionFields(SbSkinApplier bodyApplier)
	{
		int count = bodyApplier.Regions.Count;
		if (bodyApplier.SnapShellDisp == null || bodyApplier.SnapShellDisp.Length != count)
		{
			bodyApplier.SnapShellDisp = new Vector3[count][];
		}
		if (bodyApplier.SnapShellMorph == null || bodyApplier.SnapShellMorph.Length != count)
		{
			bodyApplier.SnapShellMorph = new Vector3[count][];
		}
		if (bodyApplier.SnapTissueField == null || bodyApplier.SnapTissueField.Length != count)
		{
			bodyApplier.SnapTissueField = new SbTissueField[count];
		}
		if (bodyApplier.SnapShellActive == null || bodyApplier.SnapShellActive.Length != count)
		{
			bodyApplier.SnapShellActive = new bool[count][];
		}
		for (int i = 0; i < count; i++)
		{
			SbShell sbShell = bodyApplier.Regions[i]?.Shell;
			bodyApplier.SnapShellDisp[i] = sbShell?.Disp;
			bodyApplier.SnapShellMorph[i] = ((sbShell != null && sbShell.MorphActive) ? sbShell.MorphD : null);
			SbBulk bulk = bodyApplier.Regions[i].Bulk;
			bodyApplier.SnapTissueField[i] = ((SbMain.MorphLayerOn && sbShell != null && sbShell.MorphActive && bulk.Tissue != null) ? bulk.Tissue.Field : default(SbTissueField));
			bodyApplier.SnapShellActive[i] = ((sbShell != null && sbShell.AnyActive) ? sbShell.PActive : null);
		}
	}

	private static void MeasurePipelineError(SbSkinApplier ap, SbOriginalMeshData orig)
	{
		int[] affectedVertList = ap.AffectedVertList;
		if (affectedVertList == null || ap.LastDispWorldAtVert == null || ap.AskinRegionOfVert == null)
		{
			return;
		}
		if (_measVerts == null || _measVerts.Length != ap.WorkVerts.Length)
		{
			_measVerts = new Vector3[ap.WorkVerts.Length];
		}
		if (_measDisp == null || _measDisp.Length != ap.LastDispWorldAtVert.Length)
		{
			_measDisp = new Vector3[ap.LastDispWorldAtVert.Length];
		}
		Array.Copy(ap.WorkVerts, _measVerts, _measVerts.Length);
		Array.Copy(ap.LastDispWorldAtVert, _measDisp, _measDisp.Length);
		bool[] movedVertByMesh = ap.MovedVertByMesh;
		if (movedVertByMesh != null)
		{
			if (_measMoved == null || _measMoved.Length != movedVertByMesh.Length)
			{
				_measMoved = new bool[movedVertByMesh.Length];
			}
			Array.Copy(movedVertByMesh, _measMoved, movedVertByMesh.Length);
		}
		SnapRegionFields(ap);
		FinalizeApplier(ap, orig);
		for (int i = 0; i < affectedVertList.Length; i++)
		{
			int num = ap.AskinRegionOfVert[i];
			if (num < 0)
			{
				continue;
			}
			int num2 = ap.AskinLocalOfVert[i];
			Matrix4x4[] askinCache = ap.Regions[num].AskinCache;
			if (askinCache == null || num2 < 0 || num2 >= askinCache.Length)
			{
				continue;
			}
			int num3 = affectedVertList[i];
			Vector3 v = ap.WorkVerts[num3] - _measVerts[num3];
			if (!(v.sqrMagnitude <= 0f) || !(ap.LastDispWorldAtVert[i].sqrMagnitude <= 0f))
			{
				float num4 = SbUnits.LenToMm(MulVector3x3(ref askinCache[num2], v).magnitude);
				if (num4 > PipelineErrMaxMm)
				{
					PipelineErrMaxMm = num4;
				}
			}
		}
		Array.Copy(_measVerts, ap.WorkVerts, _measVerts.Length);
		Array.Copy(_measDisp, ap.LastDispWorldAtVert, _measDisp.Length);
		if (movedVertByMesh != null)
		{
			Array.Copy(_measMoved, movedVertByMesh, movedVertByMesh.Length);
		}
	}

	private static void VerifyBypassAgainstPureSkin(SbChara owner, SbSkinApplier ap, SbOriginalMeshData orig)
	{
		if (owner == null || ap == null || orig == null || owner.ShellBypassVerified || ap.AffectedVertList == null || ap.WorkVerts == null)
		{
			return;
		}
		owner.ShellBypassVerified = true;
		int num = ap.AffectedVertList.Length;
		int num2 = 0;
		int num3 = 0;
		float num4 = 0f;
		float num5 = 0f;
		int num6 = -1;
		int num7 = -1;
		for (int i = 0; i < num; i++)
		{
			int num8 = ap.AffectedVertList[i];
			Vector3 vector = ap.WorkVerts[num8];
			Vector3 vector2 = orig.BaseVertices[num8];
			if (vector.x != vector2.x || vector.y != vector2.y || vector.z != vector2.z)
			{
				num2++;
				float magnitude = (vector - vector2).magnitude;
				if (magnitude > num4)
				{
					num4 = magnitude;
					num6 = num8;
				}
			}
			if (!orig.HasNormals || ap.WorkNormals == null)
			{
				continue;
			}
			Vector3 from = ap.WorkNormals[num8];
			Vector3 to = orig.Normals[num8];
			if (from.x != to.x || from.y != to.y || from.z != to.z)
			{
				num3++;
				float num9 = Vector3.Angle(from, to);
				if (num9 > num5)
				{
					num5 = num9;
					num7 = num8;
				}
			}
		}
		bool flag = num2 == 0 && num3 == 0;
		SbMain.Log.LogInfo("[SoftBody][BypassCheck] " + owner.name + " cfg Diagnostics/ShellDebugBypass=true (solver skipped, x=T) self-check: " + (flag ? ("MATCH (positions and normals bit-identical for all vertices (" + num + ") => zero displacement=no visible change)") : ("MISMATCH vertices=" + num2 + "/" + num + "(max diff=" + num4.ToString("E3") + " bind distance @vert " + num6 + ") normals=" + num3 + "/" + num + "(max diff=" + num5.ToString("F4") + "° @vert " + num7 + ")")));
	}

	internal static SbTornStats CountTornEdges(SbSkinApplier ap, SbOriginalMeshData orig)
	{
		SbTornStats result = default(SbTornStats);
		if (ap == null || orig == null || ap.AffectedTriVerts == null || ap.WorkVerts == null)
		{
			return result;
		}
		int[] affectedTriVerts = ap.AffectedTriVerts;
		Vector3[] workVerts = ap.WorkVerts;
		Vector3[] baseVertices = orig.BaseVertices;
		int[] vertToLocalIdxArr = ap.VertToLocalIdxArr;
		int[] shellCsrStart = ap.ShellCsrStart;
		int[] shellEntryRegion = ap.ShellEntryRegion;
		float[] shellEntryWeight = ap.ShellEntryWeight;
		int[] seamGroupOfVert = ap.SeamGroupOfVert;
		bool[] shellVertRescued = ap.ShellVertRescued;
		bool[] array = _tornScratch;
		if (array == null || array.Length < baseVertices.Length)
		{
			array = (_tornScratch = new bool[baseVertices.Length]);
		}
		else
		{
			Array.Clear(array, 0, array.Length);
		}
		float num = ((ap.BindToWorldScaleForDiag > 1E-09f) ? SbUnits.LenToMm(ap.BindToWorldScaleForDiag) : 1f);
		float num2 = ((num > 1E-09f) ? (1f / num) : 0f);
		float num3 = num2 * num2;
		for (int i = 0; i + 2 < affectedTriVerts.Length; i += 3)
		{
			for (int j = 0; j < 3; j++)
			{
				int num4 = affectedTriVerts[i + j];
				int num5 = affectedTriVerts[i + (j + 1) % 3];
				float sqrMagnitude = (baseVertices[num4] - baseVertices[num5]).sqrMagnitude;
				if (sqrMagnitude < 1E-16f || sqrMagnitude < num3)
				{
					continue;
				}
				float sqrMagnitude2 = (workVerts[num4] - workVerts[num5]).sqrMagnitude;
				if (!(sqrMagnitude2 <= sqrMagnitude * 4f))
				{
					result.Edges++;
					if (!array[num4])
					{
						array[num4] = true;
						result.Verts++;
					}
					if (!array[num5])
					{
						array[num5] = true;
						result.Verts++;
					}
					float num6 = Mathf.Sqrt(sqrMagnitude);
					float num7 = (Mathf.Sqrt(sqrMagnitude2) - num6) * num;
					if (num7 > result.MaxAbsMm)
					{
						result.MaxAbsMm = num7;
					}
					if (num6 * num < 1f)
					{
						result.ShortRest++;
					}
					int num8 = ((vertToLocalIdxArr != null && num4 < vertToLocalIdxArr.Length) ? vertToLocalIdxArr[num4] : (-1));
					int num9 = ((vertToLocalIdxArr != null && num5 < vertToLocalIdxArr.Length) ? vertToLocalIdxArr[num5] : (-1));
					int num10 = EntryCount(shellCsrStart, num8);
					int num11 = EntryCount(shellCsrStart, num9);
					if (num10 == 0 || num11 == 0)
					{
						result.Unbound++;
					}
					else if ((shellVertRescued != null && num8 >= 0 && num8 < shellVertRescued.Length && shellVertRescued[num8]) || (shellVertRescued != null && num9 >= 0 && num9 < shellVertRescued.Length && shellVertRescued[num9]))
					{
						result.Rescued++;
					}
					else if (RegionMask(shellCsrStart, shellEntryRegion, num8) != RegionMask(shellCsrStart, shellEntryRegion, num9))
					{
						result.CrossRegion++;
					}
					else if ((seamGroupOfVert != null && num8 >= 0 && seamGroupOfVert[num8] >= 0) || (seamGroupOfVert != null && num9 >= 0 && seamGroupOfVert[num9] >= 0))
					{
						result.Seam++;
					}
					else if (WeightSum(shellCsrStart, shellEntryWeight, num8) < 0.999f || WeightSum(shellCsrStart, shellEntryWeight, num9) < 0.999f)
					{
						result.Envelope++;
					}
					else
					{
						result.Other++;
					}
				}
			}
		}
		return result;
	}

	private static int EntryCount(int[] csr, int li)
	{
		if (csr == null || li < 0 || li + 1 >= csr.Length)
		{
			return 0;
		}
		return csr[li + 1] - csr[li];
	}

	private static int RegionMask(int[] csr, int[] eRegion, int li)
	{
		if (csr == null || eRegion == null || li < 0 || li + 1 >= csr.Length)
		{
			return 0;
		}
		int num = 0;
		for (int i = csr[li]; i < csr[li + 1]; i++)
		{
			int num2 = eRegion[i];
			if (num2 >= 0 && num2 < 31)
			{
				num |= 1 << num2;
			}
		}
		return num;
	}

	private static float WeightSum(int[] csr, float[] eWeight, int li)
	{
		if (csr == null || eWeight == null || li < 0 || li + 1 >= csr.Length)
		{
			return 1f;
		}
		float num = 0f;
		for (int i = csr[li]; i < csr[li + 1]; i++)
		{
			num += eWeight[i];
		}
		return num;
	}

	internal static void ResetDiagnosticWindow(SbChara owner)
	{
		if (owner == null)
		{
			return;
		}
		SbSkinApplier sbSkinApplier = ((owner.BodySmr != null) ? GetApplier(owner.BodySmr) : null);
		if (sbSkinApplier != null)
		{
			ResetApplierDiagnosticWindow(sbSkinApplier);
			for (int i = 0; i < sbSkinApplier.Regions.Count; i++)
			{
				SbSkinRegion sbSkinRegion = sbSkinApplier.Regions[i];
				if (sbSkinRegion != null && !sbSkinRegion.IsCloth && sbSkinRegion.Shell != null)
				{
					SbShell shell = sbSkinRegion.Shell;
					shell.ResetCountInWindow = 0;
					shell.SolveMsInWindow = 0f;
					shell.SolveFramesInWindow = 0;
					shell.ResetStageWindow();
				}
			}
		}
		if (owner.ClothSmrs == null)
		{
			return;
		}
		for (int j = 0; j < owner.ClothSmrs.Count; j++)
		{
			SkinnedMeshRenderer skinnedMeshRenderer = owner.ClothSmrs[j];
			if (skinnedMeshRenderer != null)
			{
				ResetApplierDiagnosticWindow(GetApplier(skinnedMeshRenderer));
			}
		}
	}

	private static void ResetApplierDiagnosticWindow(SbSkinApplier applier)
	{
		if (applier != null)
		{
			applier.PerfAccumMs = 0f;
			applier.PerfAccumFrames = 0;
			applier.ClothDispClampCountInWindow = 0;
			applier.ClothPeakDispBeforeClampMm = 0f;
			applier.VerifyMaxPureSkinMmInWindow = -1f;
			applier.VerifyMaxVertMmInWindow = -1f;
			applier.VerifyMaxNormalDegInWindow = -1f;
			applier.VerifyRan = false;
		}
	}

	internal static string DescribeShell(SbChara owner)
	{
		if (owner == null || owner.BodySmr == null)
		{
			return null;
		}
		SbSkinApplier applier = GetApplier(owner.BodySmr);
		if (applier == null || !applier.Built)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder();
		int num = Mathf.Max(1, owner.StageFrameCount);
		stringBuilder.Append("[SoftBody][Shell] ").Append(owner.name).Append(" shell")
			.Append(" stage avg ms (10s window/")
			.Append(num)
			.Append(" frames)[skin=")
			.Append((owner.StagePureSkinMs / (float)num).ToString("F2"))
			.Append(" target+solve=")
			.Append((owner.StageShellSolveMs / (float)num).ToString("F2"))
			.Append(" transfer=")
			.Append((owner.StageTransferMs / (float)num).ToString("F2"))
			.Append(" normals=")
			.Append((owner.StageNormalTangentMs / (float)num).ToString("F2"))
			.Append(" write=")
			.Append((owner.StageMeshWriteMs / (float)num).ToString("F2"))
			.Append(" cloth=")
			.Append((owner.StageClothMs / (float)num).ToString("F2"))
			.Append("] LateUpdate avg=")
			.Append((owner.StageLateUpdateTotalMs / (float)num).ToString("F2"))
			.Append("ms max=")
			.Append(owner.PeakLateUpdateMs.ToString("F2"))
			.Append("ms")
			.Append(" | parallel=")
			.Append(LastShellParallel)
			.Append("(workers=")
			.Append(SbWorkers.WorkerCount)
			.Append(" Available=")
			.Append(SbWorkers.Available)
			.Append(")")
			.Append(" async (hang=")
			.Append(SbShellAsync.HangDetected)
			.Append(")")
			.Append(" idle skip=")
			.Append(!applier.WasActiveLastFrame);
		SbOriginalMeshData original = SbSoft.GetOriginal(owner.BodySmr);
		if (original != null)
		{
			SbTornStats sbTornStats = CountTornEdges(applier, original);
			stringBuilder.Append(" tears (edge stretch >2x)=").Append(sbTornStats.Edges).Append(" edges/")
				.Append(sbTornStats.Verts)
				.Append(" vertices, faces turned over since the last line=")
				.Append(System.Threading.Interlocked.Exchange(ref SbSkinnedNormals.FoldedFaces, 0));
			if (sbTornStats.Edges > 0)
			{
				stringBuilder.Append(" [unbound=").Append(sbTornStats.Unbound).Append(" rescued=")
					.Append(sbTornStats.Rescued)
					.Append(" cross-region=")
					.Append(sbTornStats.CrossRegion)
					.Append(" seam=")
					.Append(sbTornStats.Seam)
					.Append(" envelope=")
					.Append(sbTornStats.Envelope)
					.Append(" other=")
					.Append(sbTornStats.Other)
					.Append(" | edges with rest<1mm=")
					.Append(sbTornStats.ShortRest)
					.Append(" max absolute stretch=")
					.Append(sbTornStats.MaxAbsMm.ToString("F2"))
					.Append("mm]");
			}
		}
		stringBuilder.Append(" | regions (2s window):");
		bool flag = false;
		for (int i = 0; i < applier.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = applier.Regions[i];
			if (sbSkinRegion != null && !sbSkinRegion.IsCloth && sbSkinRegion.Shell != null)
			{
				SbShell shell = sbSkinRegion.Shell;
				flag = true;
				float num2 = ((shell.SolveFramesInWindow > 0) ? (shell.SolveMsInWindow / (float)shell.SolveFramesInWindow) : 0f);
				stringBuilder.Append(" | ").Append(shell.GroupKey).Append(" particles=")
					.Append(shell.Count)
					.Append(" edges=")
					.Append(shell.EdgeCount)
					.Append(" bound vertices=")
					.Append(shell.BoundVertexCount)
					.Append(" substeps=")
					.Append(shell.LastSubsteps)
					.Append("×")
					.Append(shell.LastSubstepDtMs.ToString("F1"))
					.Append("ms (variable dt)")
					.Append(" max|x-T|=")
					.Append(shell.MaxDevMm.ToString("F2"))
					.Append("mm")
					.Append(" contact particles (pushed out in the last iteration)=")
					.Append(shell.ContactCountLast)
					.Append("/")
					.Append(shell.Count)
					.Append(" resets=")
					.Append(shell.ResetCountInWindow)
					.Append("")
					.Append(" solve mean=")
					.Append(num2.ToString("F2"))
					.Append("ms (stage time, total of 4 regions)");
				int num3 = Mathf.Max(1, shell.WinFrames);
				stringBuilder.Append(" breakdown ms[target=").Append((shell.WinTargetMs / (float)num3).ToString("F2")).Append(" total=")
					.Append((shell.WinTotalMs / (float)num3).ToString("F2"))
					.Append("]");
				shell.ResetCountInWindow = 0;
				shell.SolveMsInWindow = 0f;
				shell.SolveFramesInWindow = 0;
				shell.ResetStageWindow();
			}
		}
		if (!flag)
		{
			return null;
		}
		return stringBuilder.ToString();
	}

	internal static string DescribeAffectedCounts(SbChara owner)
	{
		if (owner == null || owner.BodySmr == null)
		{
			return null;
		}
		SbSkinApplier applier = GetApplier(owner.BodySmr);
		if (applier == null || !applier.Built)
		{
			return null;
		}
		int num = 0;
		for (int i = 0; i < applier.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = applier.Regions[i];
			if (sbSkinRegion != null && !sbSkinRegion.IsCloth)
			{
				num += sbSkinRegion.BoundVertexCount;
			}
		}
		int num2 = ((applier.AffectedVertList != null) ? applier.AffectedVertList.Length : 0);
		int num3 = ((applier.AffectedTriVerts != null) ? (applier.AffectedTriVerts.Length / 3) : 0);
		string text = " threads=" + SbWorkers.WorkerCount + " workers + 1 main (cfg Physics/WorkerThreads=" + ((SbMain.CfgWorkerThreads != null) ? SbMain.CfgWorkerThreads.Value : 0) + ", 0=single-thread path) parallel usable (Available)=" + SbWorkers.Available + " hang detected=" + SbWorkers.HangDetected + " degraded to single-thread (old worker Join failed)=" + SbWorkers.SingleThreadDegraded + " completion waits over 2s=" + SbWorkers.LongWaitCount;
		if (SbMain.CfgThreadingVerify != null && SbMain.CfgThreadingVerify.Value && !applier.VerifyRan)
		{
			text += " cross-check (ThreadingVerify) body=not run in this window (did not take the parallel path)";
		}
		else if (SbMain.CfgThreadingVerify != null && SbMain.CfgThreadingVerify.Value)
		{
			text = text + " cross-check (ThreadingVerify) body max diff: pure skin=" + ((applier.VerifyMaxPureSkinMmInWindow >= 0f) ? applier.VerifyMaxPureSkinMmInWindow.ToString("F5") : "-") + "mm vertices=" + ((applier.VerifyMaxVertMmInWindow >= 0f) ? applier.VerifyMaxVertMmInWindow.ToString("F5") : "-") + "mm normals=" + ((applier.VerifyMaxNormalDegInWindow >= 0f) ? applier.VerifyMaxNormalDegInWindow.ToString("F4") : "-") + " deg (accept: vertices<0.01mm. The single-thread side uses the same vertex-driven implementation, so normals should likewise be near 0)";
		}
		applier.VerifyMaxPureSkinMmInWindow = -1f;
		applier.VerifyMaxVertMmInWindow = -1f;
		applier.VerifyMaxNormalDegInWindow = -1f;
		applier.VerifyRan = false;
		int num4 = ((applier.ShellEntryRegion != null) ? applier.ShellEntryRegion.Length : 0);
		return " | body mesh size: shell-bound vertices=" + num + " transfer entries=" + num4 + " written vertices=" + num2 + " AffectedTri=" + num3 + " normal-accumulated triangles (last frame. The parallel path is vertex-driven, so the count is cumulative = about 3x the single-thread path count)=" + applier.LastNormalTriangles + " tangent-accumulated triangles (last frame, counted as above)=" + applier.LastTangentTriangles + text + " seam duplicate groups=" + ((applier.SeamGroups != null) ? applier.SeamGroups.Length : 0) + " / synced vertices=" + applier.SeamDuplicateVertCount + " (only displacement and normals are welded. Tangents are not welded)";
	}

	internal static string DescribeClothPerf(SbChara owner, bool resetAccum)
	{
		if (owner == null || owner.ClothSmrs == null || owner.ClothSmrs.Count == 0)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("[SoftBody][Perf] ").Append(owner.name).Append(" per garment SMR:");
		bool flag = false;
		for (int i = 0; i < owner.ClothSmrs.Count; i++)
		{
			SkinnedMeshRenderer skinnedMeshRenderer = owner.ClothSmrs[i];
			if (skinnedMeshRenderer == null)
			{
				continue;
			}
			SbSkinApplier applier = GetApplier(skinnedMeshRenderer);
			if (applier != null && applier.Built)
			{
				flag = true;
				int num = Mathf.Max(1, applier.PerfAccumFrames);
				float num2 = ((applier.ClothTotalVertCount > 0) ? (100f * (float)applier.ClothFollowVertCount / (float)applier.ClothTotalVertCount) : 0f);
				stringBuilder.Append(" | ").Append(skinnedMeshRenderer.name).Append(" follow=")
					.Append(applier.ClothFollowVertCount)
					.Append("/")
					.Append(applier.ClothTotalVertCount)
					.Append("(")
					.Append(num2.ToString("F2"))
					.Append("%)")
					.Append(applier.ClothLowImpact ? "[outside zone=vertices also thinned]" : "")
					.Append(" mean=")
					.Append((applier.PerfAccumMs / (float)num).ToString("F3"))
					.Append("ms")
					.Append("(")
					.Append(applier.PerfAccumFrames)
					.Append(" frames)");
				if (applier.ClothDispClampCountInWindow > 0)
				{
					stringBuilder.Append(" displacement clamp (DistanceLimit x").Append(1.05f.ToString("F2")).Append(". A detector that is normally never reached)=")
						.Append(applier.ClothDispClampCountInWindow)
						.Append("")
						.Append(" max before clamp=")
						.Append(applier.ClothPeakDispBeforeClampMm.ToString("F1"))
						.Append("mm");
				}
				if (SbMain.CfgThreadingVerify != null && SbMain.CfgThreadingVerify.Value && !applier.VerifyRan)
				{
					stringBuilder.Append(" cross-check (garment)=not run in this window (did not take the parallel path)");
				}
				else if (SbMain.CfgThreadingVerify != null && SbMain.CfgThreadingVerify.Value)
				{
					stringBuilder.Append(" cross-check (garment) max diff: pure skin=").Append((applier.VerifyMaxPureSkinMmInWindow >= 0f) ? applier.VerifyMaxPureSkinMmInWindow.ToString("F5") : "-").Append("mm vertices=")
						.Append((applier.VerifyMaxVertMmInWindow >= 0f) ? applier.VerifyMaxVertMmInWindow.ToString("F5") : "-")
						.Append("mm normals=")
						.Append((applier.VerifyMaxNormalDegInWindow >= 0f) ? applier.VerifyMaxNormalDegInWindow.ToString("F4") : "-")
						.Append("°");
				}
				if (resetAccum)
				{
					ResetApplierDiagnosticWindow(applier);
				}
			}
		}
		if (!flag)
		{
			return null;
		}
		SbSkinApplier body = ((owner.BodySmr != null) ? GetApplier(owner.BodySmr) : null);
		if (body != null && body.ClothFieldRows > 0)
		{
			stringBuilder.Append(" || garment field: rows walked ").Append((100.0 * (double)body.ClothFieldWalked / (double)body.ClothFieldRows).ToString("F1")).Append("% (the rest kept: their body areas did not change), body points read ")
				.Append(body.ClothFieldPoints)
				.Append(" in the window");
			if (resetAccum)
			{
				body.ClothFieldRows = 0L;
				body.ClothFieldWalked = 0L;
				body.ClothFieldPoints = 0L;
			}
		}
		return stringBuilder.ToString();
	}

	private static void BuildBoneCaches(SbSkinRegion region, SbOriginalMeshData orig)
	{
		HashSet<int> hashSet = new HashSet<int>();
		for (int i = 0; i < region.VertWeight.Length; i++)
		{
			AddUsedBone(hashSet, orig.Bones, orig.Bindposes.Length, region.VertWeight[i].boneIndex0, region.VertWeight[i].weight0);
			AddUsedBone(hashSet, orig.Bones, orig.Bindposes.Length, region.VertWeight[i].boneIndex1, region.VertWeight[i].weight1);
			AddUsedBone(hashSet, orig.Bones, orig.Bindposes.Length, region.VertWeight[i].boneIndex2, region.VertWeight[i].weight2);
			AddUsedBone(hashSet, orig.Bones, orig.Bindposes.Length, region.VertWeight[i].boneIndex3, region.VertWeight[i].weight3);
		}
		region.UsedBoneIndices = new int[hashSet.Count];
		region.BoneIdxToCacheSlotArr = new int[orig.Bones.Length];
		for (int j = 0; j < region.BoneIdxToCacheSlotArr.Length; j++)
		{
			region.BoneIdxToCacheSlotArr[j] = -1;
		}
		int num = 0;
		foreach (int item in hashSet)
		{
			region.UsedBoneIndices[num] = item;
			region.BoneIdxToCacheSlotArr[item] = num;
			num++;
		}
		region.SkinMatCache = new Matrix4x4[region.UsedBoneIndices.Length];
		int num2 = region.VertIdx.Length;
		region.PureSkinPosCache = new Vector3[num2];
		region.PureSkinNormalCache = new Vector3[num2];
		region.AskinCache = new Matrix4x4[num2];
		region.AskinInvCache = new Matrix4x4[num2];
	}

	private static void UpdateSkinMatrices(SbSkinRegion region, SbOriginalMeshData orig)
	{
		int[] usedBoneIndices = region.UsedBoneIndices;
		Matrix4x4[] skinMatCache = region.SkinMatCache;
		for (int i = 0; i < usedBoneIndices.Length; i++)
		{
			int num = usedBoneIndices[i];
			Transform transform = orig.Bones[num];
			skinMatCache[i] = ((transform != null) ? (transform.localToWorldMatrix * orig.Bindposes[num]) : Matrix4x4.identity);
		}
	}

	private static void PureSkinRange(SbSkinRegion region, SbOriginalMeshData orig, int start, int end, bool allNormals = false)
	{
		int[] vertIdx = region.VertIdx;
		BoneWeight[] vertWeight = region.VertWeight;
		int[] boneIdxToCacheSlotArr = region.BoneIdxToCacheSlotArr;
		Matrix4x4[] skinMatCache = region.SkinMatCache;
		Vector3[] pureSkinPosCache = region.PureSkinPosCache;
		Vector3[] pureSkinNormalCache = region.PureSkinNormalCache;
		Matrix4x4[] askinCache = region.AskinCache;
		Matrix4x4[] askinInvCache = region.AskinInvCache;
		Vector3[] vertices = orig.Vertices;
		Vector3[] normals = orig.Normals;
		bool[] array = ((!allNormals && region.SkinNormalShell != null && region.SkinNormalShell == region.Shell) ? region.SkinNormalNeeded : null);
		for (int i = start; i < end; i++)
		{
			ref Matrix4x4 reference = ref askinCache[i];
			if (askinInvCache != null)
			{
				SkinAndInverse(ref vertWeight[i], skinMatCache, boneIdxToCacheSlotArr, ref reference, ref askinInvCache[i], doInverse: true);
			}
			else
			{
				SkinAndInverse(ref vertWeight[i], skinMatCache, boneIdxToCacheSlotArr, ref reference, ref reference, doInverse: false);
			}
			int num = vertIdx[i];
			pureSkinPosCache[i] = reference.MultiplyPoint3x4(vertices[num]);
			if (array == null || array[i])
			{
				Vector3 vector = reference.MultiplyVector(normals[num]);
				pureSkinNormalCache[i] = ((vector.sqrMagnitude > 1E-12f) ? vector.normalized : Vector3.up);
			}
		}
	}

	private static void SkinAndInverse(ref BoneWeight bw, Matrix4x4[] mats, int[] slots, ref Matrix4x4 a, ref Matrix4x4 inv, bool doInverse)
	{
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		float num6 = 0f;
		float num7 = 0f;
		float num8 = 0f;
		float num9 = 0f;
		float num10 = 0f;
		float num11 = 0f;
		float num12 = 0f;
		int num13 = slots.Length;
		float weight = bw.weight0;
		int boneIndex = bw.boneIndex0;
		int num14;
		if (weight > 0f && boneIndex >= 0 && boneIndex < num13 && (num14 = slots[boneIndex]) >= 0)
		{
			ref Matrix4x4 reference = ref mats[num14];
			num += reference.m00 * weight;
			num2 += reference.m01 * weight;
			num3 += reference.m02 * weight;
			num4 += reference.m03 * weight;
			num5 += reference.m10 * weight;
			num6 += reference.m11 * weight;
			num7 += reference.m12 * weight;
			num8 += reference.m13 * weight;
			num9 += reference.m20 * weight;
			num10 += reference.m21 * weight;
			num11 += reference.m22 * weight;
			num12 += reference.m23 * weight;
		}
		weight = bw.weight1;
		boneIndex = bw.boneIndex1;
		if (weight > 0f && boneIndex >= 0 && boneIndex < num13 && (num14 = slots[boneIndex]) >= 0)
		{
			ref Matrix4x4 reference2 = ref mats[num14];
			num += reference2.m00 * weight;
			num2 += reference2.m01 * weight;
			num3 += reference2.m02 * weight;
			num4 += reference2.m03 * weight;
			num5 += reference2.m10 * weight;
			num6 += reference2.m11 * weight;
			num7 += reference2.m12 * weight;
			num8 += reference2.m13 * weight;
			num9 += reference2.m20 * weight;
			num10 += reference2.m21 * weight;
			num11 += reference2.m22 * weight;
			num12 += reference2.m23 * weight;
		}
		weight = bw.weight2;
		boneIndex = bw.boneIndex2;
		if (weight > 0f && boneIndex >= 0 && boneIndex < num13 && (num14 = slots[boneIndex]) >= 0)
		{
			ref Matrix4x4 reference3 = ref mats[num14];
			num += reference3.m00 * weight;
			num2 += reference3.m01 * weight;
			num3 += reference3.m02 * weight;
			num4 += reference3.m03 * weight;
			num5 += reference3.m10 * weight;
			num6 += reference3.m11 * weight;
			num7 += reference3.m12 * weight;
			num8 += reference3.m13 * weight;
			num9 += reference3.m20 * weight;
			num10 += reference3.m21 * weight;
			num11 += reference3.m22 * weight;
			num12 += reference3.m23 * weight;
		}
		weight = bw.weight3;
		boneIndex = bw.boneIndex3;
		if (weight > 0f && boneIndex >= 0 && boneIndex < num13 && (num14 = slots[boneIndex]) >= 0)
		{
			ref Matrix4x4 reference4 = ref mats[num14];
			num += reference4.m00 * weight;
			num2 += reference4.m01 * weight;
			num3 += reference4.m02 * weight;
			num4 += reference4.m03 * weight;
			num5 += reference4.m10 * weight;
			num6 += reference4.m11 * weight;
			num7 += reference4.m12 * weight;
			num8 += reference4.m13 * weight;
			num9 += reference4.m20 * weight;
			num10 += reference4.m21 * weight;
			num11 += reference4.m22 * weight;
			num12 += reference4.m23 * weight;
		}
		a.m00 = num;
		a.m01 = num2;
		a.m02 = num3;
		a.m03 = num4;
		a.m10 = num5;
		a.m11 = num6;
		a.m12 = num7;
		a.m13 = num8;
		a.m20 = num9;
		a.m21 = num10;
		a.m22 = num11;
		a.m23 = num12;
		a.m30 = 0f;
		a.m31 = 0f;
		a.m32 = 0f;
		a.m33 = 1f;
		if (doInverse)
		{
			float num15 = num6 * num11 - num7 * num10;
			float num16 = 0f - (num5 * num11 - num7 * num9);
			float num17 = num5 * num10 - num6 * num9;
			float num18 = num * num15 + num2 * num16 + num3 * num17;
			inv.m03 = 0f;
			inv.m13 = 0f;
			inv.m23 = 0f;
			inv.m30 = 0f;
			inv.m31 = 0f;
			inv.m32 = 0f;
			inv.m33 = 0f;
			if (num18 > -1E-12f && num18 < 1E-12f)
			{
				inv.m00 = 0f;
				inv.m01 = 0f;
				inv.m02 = 0f;
				inv.m10 = 0f;
				inv.m11 = 0f;
				inv.m12 = 0f;
				inv.m20 = 0f;
				inv.m21 = 0f;
				inv.m22 = 0f;
			}
			else
			{
				float num19 = 1f / num18;
				inv.m00 = num15 * num19;
				inv.m01 = (0f - (num2 * num11 - num3 * num10)) * num19;
				inv.m02 = (num2 * num7 - num3 * num6) * num19;
				inv.m10 = num16 * num19;
				inv.m11 = (num * num11 - num3 * num9) * num19;
				inv.m12 = (0f - (num * num7 - num3 * num5)) * num19;
				inv.m20 = num17 * num19;
				inv.m21 = (0f - (num * num10 - num2 * num9)) * num19;
				inv.m22 = (num * num6 - num2 * num5) * num19;
			}
		}
	}

	private static void EnsureSkinNormalMask(SbSkinRegion region)
	{
		SbShell shell = region.Shell;
		if (region.IsCloth || shell == null || region.SkinNormalShell == shell)
		{
			return;
		}
		int num = ((region.VertIdx != null) ? region.VertIdx.Length : 0);
		bool[] array = new bool[num];
		for (int i = 0; i < shell.Count; i++)
		{
			int num2 = shell.B0[i];
			int num3 = shell.B1[i];
			int num4 = shell.B2[i];
			if (num2 >= 0 && num2 < num)
			{
				array[num2] = true;
			}
			if (num3 >= 0 && num3 < num)
			{
				array[num3] = true;
			}
			if (num4 >= 0 && num4 < num)
			{
				array[num4] = true;
			}
		}
		region.SkinNormalNeeded = array;
		region.SkinNormalShell = shell;
	}

	private static void VerifySkinBits(SbSkinRegion region, SbOriginalMeshData orig)
	{
		bool[] array = ((region.SkinNormalShell == region.Shell) ? region.SkinNormalNeeded : null);
		int num = ((!region.IsCloth) ? region.VertIdx.Length : 0);
		for (int i = 0; i < num; i++)
		{
			Matrix4x4 m = AccumSkinCached(region.VertWeight[i], region.SkinMatCache, region.BoneIdxToCacheSlotArr);
			Matrix4x4 a = Invert3x3(ref m);
			int num2 = region.VertIdx[i];
			Vector3 a2 = m.MultiplyPoint3x4(orig.Vertices[num2]);
			bool flag = Same(m, region.AskinCache[i]) && Same(a, region.AskinInvCache[i]) && Same(a2, region.PureSkinPosCache[i]);
			if (array == null || array[i])
			{
				Vector3 vector = m.MultiplyVector(orig.Normals[num2]);
				flag &= Same((vector.sqrMagnitude > 1E-12f) ? vector.normalized : Vector3.up, region.PureSkinNormalCache[i]);
			}
		}
	}

	private static bool Same(Vector3 a, Vector3 b)
	{
		if (a.x.Equals(b.x) && a.y.Equals(b.y))
		{
			return a.z.Equals(b.z);
		}
		return false;
	}

	private static bool Same(Matrix4x4 a, Matrix4x4 b)
	{
		for (int i = 0; i < 16; i++)
		{
			if (!a[i].Equals(b[i]))
			{
				return false;
			}
		}
		return true;
	}

	private static int FrameSkinCount(SbSkinRegion region)
	{
		if (!region.IsCloth || region.ClothFollowLocalIdx == null)
		{
			return region.VertIdx.Length;
		}
		return region.ClothFollowLocalIdx.Length;
	}

	private static void FrameSkinRange(SbSkinRegion region, SbOriginalMeshData orig, int start, int end)
	{
		if (!region.IsCloth || region.ClothFollowLocalIdx == null)
		{
			PureSkinRange(region, orig, start, end);
			return;
		}
		int[] clothFollowLocalIdx = region.ClothFollowLocalIdx;
		BoneWeight[] vertWeight = region.VertWeight;
		Matrix4x4[] skinMatCache = region.SkinMatCache;
		int[] boneIdxToCacheSlotArr = region.BoneIdxToCacheSlotArr;
		Matrix4x4[] askinCache = region.AskinCache;
		Matrix4x4[] askinInvCache = region.AskinInvCache;
		for (int i = start; i < end; i++)
		{
			int num = clothFollowLocalIdx[i];
			SkinAndInverse(ref vertWeight[num], skinMatCache, boneIdxToCacheSlotArr, ref askinCache[num], ref askinInvCache[num], doInverse: true);
		}
	}

	private static void ComputePureSkinCache(SbSkinRegion region, SbOriginalMeshData orig)
	{
		UpdateSkinMatrices(region, orig);
		PureSkinRange(region, orig, 0, region.VertIdx.Length, allNormals: true);
	}

	private static void ComputePureSkinCacheChunked(SbSkinRegion region, SbOriginalMeshData orig)
	{
		UpdateSkinMatrices(region, orig);
		int i = region.VertIdx.Length;
		int chunks = BuildChunkCount(i);
		RunBuildChunks(delegate(int chunk)
		{
			PureSkinRange(region, orig, ChunkStart(i, chunk, chunks), ChunkStart(i, chunk + 1, chunks), allNormals: true);
		}, chunks);
	}

	private static void EnsurePsCapacity(int n)
	{
		if (_psRegions.Length < n)
		{
			int newSize = Mathf.Max(n, _psRegions.Length * 2);
			Array.Resize(ref _psRegions, newSize);
			Array.Resize(ref _psRegionOrig, newSize);
		}
	}

	internal static void ClearJobRefs()
	{
		bool flag = false;
		try
		{
			flag = Monitor.TryEnter(JobLock, (!_jobLockStuck) ? 3000 : 0);
			_jobLockStuck = !flag;
			if (flag)
			{
				ClearJobRefsIn();
			}
			else if (_clearRefsSaid++ < 3)
			{
				SbMain.Log.LogInfo("[SoftBody] a mapping job still holds the job lock - its static references are kept for now");
			}
		}
		finally
		{
			if (flag)
			{
				Monitor.Exit(JobLock);
			}
		}
	}

	private static void ClearJobRefsIn()
	{
		for (int i = 0; i < _psRegions.Length; i++)
		{
			_psRegions[i] = null;
			_psRegionOrig[i] = null;
		}
		for (int j = 0; j < _shellRegions.Length; j++)
		{
			_shellRegions[j] = null;
		}
		_shellRegionCount = 0;
		_psRegionCount = 0;
		_psChunkCount = 0;
		_jobOrig = null;
		_jobApplier = null;
		_jobClothRegion = null;
		_jobBodyApplier = null;
		for (int k = 0; k < _cfRegions.Length; k++)
		{
			_cfRegions[k] = null;
			_cfAppliers[k] = null;
			_cfOrigs[k] = null;
		}
		_cfCount = 0;
		_cfChunkCount = 0;
		for (int l = 0; l < _cpRegion.Length; l++)
		{
			_cpRegion[l] = null;
			_cpOrig[l] = null;
		}
		_cpCount = 0;
		_jobCaps = null;
		_clothAppliersThisFrame.Clear();
		_clothSmrsThisFrame.Clear();
		_clothOrigsThisFrame.Clear();
	}

	private static void ClearMainRefs()
	{
		for (int i = 0; i < _shellRegions.Length; i++)
		{
			_shellRegions[i] = null;
		}
		_shellRegionCount = 0;
		_jobCaps = null;
	}

	private static void ClearPipelineJobRefs()
	{
		for (int i = 0; i < _psRegions.Length; i++)
		{
			_psRegions[i] = null;
			_psRegionOrig[i] = null;
		}
		_psRegionCount = 0;
		_psChunkCount = 0;
		_jobOrig = null;
		_jobApplier = null;
		_jobClothRegion = null;
		_jobBodyApplier = null;
		for (int j = 0; j < _cfRegions.Length; j++)
		{
			_cfRegions[j] = null;
			_cfAppliers[j] = null;
			_cfOrigs[j] = null;
		}
		_cfCount = 0;
		_cfChunkCount = 0;
		for (int k = 0; k < _cpRegion.Length; k++)
		{
			_cpRegion[k] = null;
			_cpOrig[k] = null;
		}
		_cpCount = 0;
		_clothAppliersThisFrame.Clear();
		_clothSmrsThisFrame.Clear();
		_clothOrigsThisFrame.Clear();
	}

	private static void EnsureChunkCapacity(int n)
	{
		if (_psChunkRegion.Length < n)
		{
			int newSize = Mathf.Max(n, _psChunkRegion.Length * 2);
			Array.Resize(ref _psChunkRegion, newSize);
			Array.Resize(ref _psChunkStart, newSize);
			Array.Resize(ref _psChunkEnd, newSize);
		}
	}

	private static void EnsureReduceCapacity(int n)
	{
		if (_redMaxDisp.Length < n)
		{
			int newSize = Mathf.Max(n, _redMaxDisp.Length * 2);
			Array.Resize(ref _redMaxDisp, newSize);
			Array.Resize(ref _redApplied, newSize);
			Array.Resize(ref _redTris, newSize);
			Array.Resize(ref _redClothPeak, newSize);
		}
	}

	private static void ReportThreadError(string stage, Exception e)
	{
		if (e != null)
		{
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (realtimeSinceStartup - _lastThreadErrorLogTime < 10f)
			{
				_threadErrorSuppressed++;
				return;
			}
			_lastThreadErrorLogTime = realtimeSinceStartup;
			int threadErrorSuppressed = _threadErrorSuppressed;
			_threadErrorSuppressed = 0;
			SbMain.Log.LogInfo("[SoftBody] exception in worker thread (" + stage + "). Falling back to the single-thread path for this frame" + ((threadErrorSuppressed > 0) ? ("(similar logs suppressed in the last 10 s=" + threadErrorSuppressed + ")") : "") + ": " + e);
		}
	}

	private static void TriggerWorkerHangEmergencyStop(string stage, Exception e)
	{
		if (WorkerHangFatal)
		{
			return;
		}
		WorkerHangFatal = true;
		SbMain.Log.LogInfo("[SoftBody] worker thread not responding (" + stage + "). Main cannot write the arrays the running workers use, so instead of falling back to single-thread, the whole plugin is emergency-stopped and returned to vanilla. Recover via any of 'turn the whole plugin OFF->ON'/'change cfg Physics/WorkerThreads'/'rebuild the character (replace_chara etc.)'. To run single-threaded permanently, set cfg Physics/WorkerThreads=0(this change itself also resets the hang state): " + ((e != null) ? e.ToString() : "(no details)"));
		try
		{
			SbMain.GloballyEnabled = false;
		}
		catch (Exception ex)
		{
			SbMain.Log.LogInfo("[SoftBody] exception writing cfg for the emergency stop: " + ex.Message);
		}
	}

	internal static void ResetWorkerHangFatal(string reason)
	{
		if (!WorkerHangFatal && !SbWorkers.HangDetected && !SbWorkers.SingleThreadDegraded && !SbShellAsync.HangDetected)
		{
			return;
		}
		if (SbShellAsync.HangDetected && (!SbShellAsync.WaitIdle(250) || !SbShellAsync.ResetHang()))
		{
			try
			{
				SbMain.Log.LogInfo("[SoftBody] the hang state is kept (" + reason + "): a computation that passed the 10 s limit is still running. Turn SoftBody OFF->ON again once it has ended");
				return;
			}
			catch
			{
				return;
			}
		}
		SbWorkers.ResetHang();
		if (SbWorkers.SingleThreadDegraded)
		{
			try
			{
				SbMain.Log.LogInfo("[SoftBody] the hang state is kept (" + reason + "): a worker thread of the stopped batch is still alive. Turn SoftBody OFF->ON again once it has ended");
				return;
			}
			catch
			{
				return;
			}
		}
		WorkerHangFatal = false;
		SbShellAsync.ResetHang();
		try
		{
			SbMain.Log.LogInfo("[SoftBody] cleared the worker hang state (WorkerHangFatal) (" + reason + "). Returning to the normal render path from the next LateUpdate");
		}
		catch
		{
		}
	}

	internal static bool HandleBatchResult(string stage, bool ok, Exception err, bool hang)
	{
		if (ok)
		{
			return true;
		}
		if (hang)
		{
			TriggerWorkerHangEmergencyStop(stage, err);
			return false;
		}
		ReportThreadError(stage, err);
		return false;
	}

	private static bool PrepareThreading(SbSkinApplier applier)
	{
		if (!PrepareThreadingWorkersOnly())
		{
			return false;
		}
		if (applier == null || applier.TriAdjStart == null)
		{
			return false;
		}
		if (applier.RegionEnabled == null || applier.RegionEnabled.Length != applier.Regions.Count)
		{
			return false;
		}
		if (!applier.IsCloth && applier.ShellCsrStart == null)
		{
			return false;
		}
		return true;
	}

	private static bool PrepareThreadingWorkersOnly()
	{
		if (WorkerHangFatal)
		{
			return false;
		}
		SbWorkers.Ensure((SbMain.CfgWorkerThreads != null) ? SbMain.CfgWorkerThreads.Value : 0);
		return SbWorkers.Available;
	}

	private static bool WorthParallel(int items)
	{
		return items >= 1500;
	}

	private static int TargetChunks(int items)
	{
		int num = SbWorkers.ParallelWidth * 4;
		if (num > items)
		{
			num = Mathf.Max(1, items);
		}
		return num;
	}

	private static bool RunPureSkinParallel()
	{
		int num = 0;
		for (int i = 0; i < _psRegionCount; i++)
		{
			EnsureSkinNormalMask(_psRegions[i]);
			num += FrameSkinCount(_psRegions[i]);
		}
		if (num <= 0)
		{
			return true;
		}
		if (!WorthParallel(num))
		{
			return false;
		}
		int num2 = TargetChunks(num);
		int num3 = Mathf.Max(1, num / num2);
		_psChunkCount = 0;
		for (int j = 0; j < _psRegionCount; j++)
		{
			int num4 = FrameSkinCount(_psRegions[j]);
			if (num4 <= 0)
			{
				continue;
			}
			int num5 = Mathf.Max(1, Mathf.CeilToInt((float)num4 / (float)num3));
			EnsureChunkCapacity(_psChunkCount + num5);
			for (int k = 0; k < num5; k++)
			{
				int num6 = (int)((long)num4 * (long)k / num5);
				int num7 = (int)((long)num4 * (long)(k + 1) / num5);
				if (num7 > num6)
				{
					_psChunkRegion[_psChunkCount] = j;
					_psChunkStart[_psChunkCount] = num6;
					_psChunkEnd[_psChunkCount] = num7;
					_psChunkCount++;
				}
			}
		}
		if (_psChunkCount <= 0)
		{
			return true;
		}
		Exception error;
		bool hang;
		bool ok = SbWorkers.Run(_bodyPureSkin, _psChunkCount, out error, out hang);
		return HandleBatchResult("pure skin", ok, error, hang);
	}

	private static void PureSkinChunk(int c)
	{
		int num = _psChunkRegion[c];
		FrameSkinRange(_psRegions[num], _psRegionOrig[num], _psChunkStart[c], _psChunkEnd[c]);
	}

	private static float VerifyPureSkin()
	{
		float num = 0f;
		for (int i = 0; i < _psRegionCount; i++)
		{
			SbSkinRegion sbSkinRegion = _psRegions[i];
			int num2 = sbSkinRegion.VertIdx.Length;
			if (sbSkinRegion.VerifyPureSkinPos == null || sbSkinRegion.VerifyPureSkinPos.Length != num2)
			{
				sbSkinRegion.VerifyPureSkinPos = new Vector3[num2];
			}
			Array.Copy(sbSkinRegion.PureSkinPosCache, sbSkinRegion.VerifyPureSkinPos, num2);
			PureSkinRange(sbSkinRegion, _psRegionOrig[i], 0, num2);
			for (int j = 0; j < num2; j++)
			{
				float num3 = SbUnits.LenToMm((sbSkinRegion.PureSkinPosCache[j] - sbSkinRegion.VerifyPureSkinPos[j]).magnitude);
				if (num3 > num)
				{
					num = num3;
				}
			}
		}
		return num;
	}

	private static void BuildBoundaryBand(SbSkinApplier applier, float[] xyz, int[] triangles, int[] rep, bool[] bound, List<int>[] eRegion, float scale)
	{
		applier.BandAi = null;
		int[] parent;
		float[] parentLength;
		int[] deeper;
		float[] deeperLength;
		float[] distance = SbBoundaryWeights.Paths(xyz, triangles, rep, bound, out parent, out parentLength, out deeper, out deeperLength);
		int[] vertToLocalIdxArr = applier.VertToLocalIdxArr;
		float num = SbUnits.Len(0.045f);
		float num2 = num / (scale * 0.35f);
		List<int> list = new List<int>();
		for (int i = 0; i < rep.Length; i++)
		{
			if (rep[i] != i || !bound[i] || !(distance[i] < num2) || i >= vertToLocalIdxArr.Length)
			{
				continue;
			}
			int num3 = vertToLocalIdxArr[i];
			if (num3 < 0 || num3 >= eRegion.Length || eRegion[num3] == null)
			{
				continue;
			}
			bool flag = false;
			foreach (int item in eRegion[num3])
			{
				if (item >= 0 && item < applier.Regions.Count && applier.Regions[item].Bulk != null && applier.Regions[item].Bulk.IsMune)
				{
					flag = true;
				}
			}
			if (flag)
			{
				list.Add(i);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		list.Sort((int a, int b) => (distance[a] == distance[b]) ? a.CompareTo(b) : distance[a].CompareTo(distance[b]));
		Dictionary<int, int> dictionary = new Dictionary<int, int>(list.Count);
		for (int j = 0; j < list.Count; j++)
		{
			dictionary[list[j]] = j;
		}
		int count = list.Count;
		int[] array = new int[count];
		int[] array2 = new int[count];
		float[] array3 = new float[count];
		int[] array4 = new int[count];
		float[] array5 = new float[count];
		for (int k = 0; k < count; k++)
		{
			int num4 = list[k];
			array[k] = vertToLocalIdxArr[num4];
			if (parent[num4] >= 0 && dictionary.TryGetValue(parent[num4], out var value) && value < k)
			{
				array2[k] = value;
				array3[k] = parentLength[num4];
			}
			else
			{
				array2[k] = -1;
				array3[k] = distance[num4];
			}
			int num5 = deeper[num4];
			array4[k] = ((num5 >= 0 && num5 < vertToLocalIdxArr.Length) ? vertToLocalIdxArr[num5] : (-1));
			array5[k] = deeperLength[num4];
		}
		List<int> list2 = new List<int>();
		List<int> list3 = new List<int>();
		int[] affectedVertList = applier.AffectedVertList;
		for (int l = 0; l < affectedVertList.Length; l++)
		{
			if (dictionary.TryGetValue(rep[affectedVertList[l]], out var value2))
			{
				list2.Add(l);
				list3.Add(value2);
				float num6 = Mathf.Clamp01(distance[list[value2]] * scale / num);
				applier.ShellBoundaryWeight[l] = num6 * num6 * (3f - 2f * num6);
			}
		}
		applier.BandAi = array;
		applier.BandPrev = array2;
		applier.BandEdge = array3;
		applier.BandRef = array4;
		applier.BandRefLen = array5;
		applier.BandMemberAi = list2.ToArray();
		applier.BandMemberNode = list3.ToArray();
		applier.BandDist = new float[count];
		applier.BandWeight = new float[count];
		applier.BandWidth = num;
		applier.BandScale = scale;
	}

	private static void UpdateBoundaryBand(SbSkinApplier applier)
	{
		int[] bandAi = applier.BandAi;
		float[] shellBoundaryWeight = applier.ShellBoundaryWeight;
		if (bandAi == null || shellBoundaryWeight == null || applier.AskinRegionOfVert == null || applier.AskinLocalOfVert == null)
		{
			return;
		}
		int[] bandPrev = applier.BandPrev;
		float[] bandEdge = applier.BandEdge;
		int[] bandRef = applier.BandRef;
		float[] bandRefLen = applier.BandRefLen;
		float[] bandDist = applier.BandDist;
		float[] bandWeight = applier.BandWeight;
		float bandWidth = applier.BandWidth;
		float bandScale = applier.BandScale;
		float min = bandScale * 0.35f;
		float max = bandScale * 4f;
		for (int i = 0; i < bandAi.Length; i++)
		{
			int num = bandPrev[i];
			float num2 = ((num >= 0) ? bandDist[num] : 0f);
			float num3;
			Vector3 p2;
			if (!PureSkinAt(applier, bandAi[i], out var p))
			{
				num3 = num2 + bandEdge[i] * bandScale;
			}
			else if (num >= 0 && PureSkinAt(applier, bandAi[num], out p2))
			{
				num3 = num2 + (p - p2).magnitude;
			}
			else
			{
				float num4 = bandScale;
				if (bandRef[i] >= 0 && bandRefLen[i] > 1E-09f && PureSkinAt(applier, bandRef[i], out p2))
				{
					num4 = Mathf.Clamp((p - p2).magnitude / bandRefLen[i], min, max);
				}
				num3 = num2 + bandEdge[i] * num4;
			}
			bandDist[i] = num3;
			float num5 = Mathf.Clamp01(num3 / bandWidth);
			bandWeight[i] = num5 * num5 * (3f - 2f * num5);
		}
		int[] bandMemberAi = applier.BandMemberAi;
		int[] bandMemberNode = applier.BandMemberNode;
		for (int j = 0; j < bandMemberAi.Length; j++)
		{
			shellBoundaryWeight[bandMemberAi[j]] = bandWeight[bandMemberNode[j]];
		}
	}

	private static bool PureSkinAt(SbSkinApplier ap, int ai, out Vector3 p)
	{
		p = Vector3.zero;
		if (ai < 0 || ai >= ap.AskinRegionOfVert.Length)
		{
			return false;
		}
		int num = ap.AskinRegionOfVert[ai];
		int num2 = ap.AskinLocalOfVert[ai];
		if (num < 0 || num >= ap.Regions.Count || num2 < 0)
		{
			return false;
		}
		Vector3[] pureSkinPosCache = ap.Regions[num].PureSkinPosCache;
		if (pureSkinPosCache == null || num2 >= pureSkinPosCache.Length)
		{
			return false;
		}
		p = pureSkinPosCache[num2];
		return true;
	}

	private static bool RunFinalizeParallel(SbSkinApplier applier, SbOriginalMeshData orig)
	{
		int num = applier.AffectedVertList.Length;
		if (num <= 0)
		{
			return true;
		}
		if (!WorthParallel(num))
		{
			return false;
		}
		UpdateBoundaryBand(applier);
		_jobApplier = applier;
		_jobOrig = orig;
		_jobChunkCount = TargetChunks(num);
		EnsureReduceCapacity(_jobChunkCount);
		for (int i = 0; i < _jobChunkCount; i++)
		{
			_redMaxDisp[i] = 0f;
			_redApplied[i] = 0;
		}
		Exception error;
		bool hang;
		bool ok = SbWorkers.Run(_bodyFinalize, _jobChunkCount, out error, out hang);
		if (!HandleBatchResult("Finalize", ok, error, hang))
		{
			return false;
		}
		float num2 = 0f;
		int num3 = 0;
		for (int j = 0; j < _jobChunkCount; j++)
		{
			if (_redMaxDisp[j] > num2)
			{
				num2 = _redMaxDisp[j];
			}
			num3 += _redApplied[j];
		}
		applier.LastMaxDispMm = ((num2 > 0f) ? SbUnits.LenToMm(Mathf.Sqrt(num2)) : 0f);
		applier.DispStamp++;
		return true;
	}

	private static void FinalizeChunk(int c)
	{
		SbSkinApplier jobApplier = _jobApplier;
		SbWorkers.ChunkRange(jobApplier.AffectedVertList.Length, _jobChunkCount, c, out var start, out var end);
		float maxDispSq = 0f;
		int appliedCount = 0;
		FinalizeRange(jobApplier, _jobOrig, start, end, ref appliedCount, ref maxDispSq);
		_redMaxDisp[c] = maxDispSq;
		_redApplied[c] = appliedCount;
	}

	/// <summary>The body's normals for this solve. Its tangents stay the
	/// mesh's own: a tangent turned with the surface would have to be
	/// uploaded with every normal (1.5 ms a frame), and one turned on some
	/// frames only steps against the normals - a normal map flickers while
	/// the flesh moves. A garment's tangents turn with its normals, in the
	/// same upload (ClothCompute).</summary>
	private static bool RunBodyNormals(bool par, SbSkinApplier applier, SbOriginalMeshData orig, bool snapped = false)
	{
		if (applier.AffectedVertList == null || applier.AffectedVertList.Length == 0)
		{
			return true;
		}
		if (orig == null || !orig.HasNormals)
		{
			return true;
		}
		if (applier.IsCloth)
		{
			if (applier.ClothNormals == null || !applier.ClothNormals.Matches(applier))
			{
				applier.ClothNormals = new SbSkinnedNormals(applier, orig);
			}
			return applier.ClothNormals.TryUpdate(applier, orig, tangents: true, par);
		}
		bool result;
		if (snapped && applier.BodyNormals != null && applier.BodyNormals.Matches(applier))
		{
			result = applier.BodyNormals.RunStages(applier, orig, tangents: false, par);
		}
		else
		{
			if (applier.BodyNormals == null || !applier.BodyNormals.Matches(applier))
			{
				applier.BodyNormals = new SbSkinnedNormals(applier, orig);
			}
			result = applier.BodyNormals.TryUpdate(applier, orig, tangents: false, par);
		}
		LastNrmPar = applier.BodyNormals.ParallelStages > 0;
		return result;
	}

	private static void VerifyAgainstSingleThread(SbSkinApplier applier, SbOriginalMeshData orig)
	{
		int num = applier.AffectedVertList.Length;
		if (num > 0)
		{
			if (applier.VerifyVerts == null || applier.VerifyVerts.Length != num)
			{
				applier.VerifyVerts = new Vector3[num];
				applier.VerifyNormals = new Vector3[num];
			}
			for (int i = 0; i < num; i++)
			{
				int num2 = applier.AffectedVertList[i];
				applier.VerifyVerts[i] = applier.WorkVerts[num2];
				applier.VerifyNormals[i] = applier.WorkNormals[num2];
			}
			FinalizeApplier(applier, orig);
			RecomputeNormalsSingle(applier, orig);
			CompareVerify(applier);
			applier.VerifyRan = true;
		}
	}

	private static void VerifyClothAgainstSingleThread(SbSkinApplier bodyApplier, SbSkinApplier applier, SbOriginalMeshData orig)
	{
		if (applier == null || applier.AffectedVertList == null)
		{
			return;
		}
		int num = applier.AffectedVertList.Length;
		if (num <= 0)
		{
			return;
		}
		if (applier.VerifyVerts == null || applier.VerifyVerts.Length != num)
		{
			applier.VerifyVerts = new Vector3[num];
			applier.VerifyNormals = new Vector3[num];
		}
		for (int i = 0; i < num; i++)
		{
			int num2 = applier.AffectedVertList[i];
			applier.VerifyVerts[i] = applier.WorkVerts[num2];
			applier.VerifyNormals[i] = applier.WorkNormals[num2];
		}
		float num3 = 0f;
		EnsureClothFollowSkip(applier);
		for (int j = 0; j < applier.Regions.Count; j++)
		{
			SbSkinRegion sbSkinRegion = applier.Regions[j];
			if (!sbSkinRegion.IsCloth || sbSkinRegion.ClothFollowLocalIdx == null || sbSkinRegion.ClothFollowLocalIdx.Length == 0)
			{
				continue;
			}
			int end = sbSkinRegion.VertIdx.Length;
			PureSkinRange(sbSkinRegion, orig, 0, end);
			float limitUnits = 0f;
			if (sbSkinRegion.Bulk != null && sbSkinRegion.Bulk.SoftMesh != null)
			{
				float num4 = MaxBodyDispUnits(sbSkinRegion.Bulk.SoftMesh);
				if (num4 > 0f)
				{
					limitUnits = num4 * 1.05f;
				}
			}
			limitUnits = ClothBodyLimit(limitUnits, bodyApplier);
			int appliedCount = 0;
			int clampCount = 0;
			float maxDispMm = 0f;
			float clampPeakMm = 0f;
			ClothFollowRange(bodyApplier, applier, sbSkinRegion, orig, limitUnits, 0, sbSkinRegion.ClothFollowLocalIdx.Length, ref appliedCount, ref maxDispMm, ref clampCount, ref clampPeakMm, cachedInverse: false);
		}
		if (num3 > applier.VerifyMaxPureSkinMmInWindow)
		{
			applier.VerifyMaxPureSkinMmInWindow = num3;
		}
		applier.ClothNormals.Update(applier, orig, tangents: true);
		CompareVerify(applier);
		applier.VerifyRan = true;
	}

	private static void CompareVerify(SbSkinApplier applier)
	{
		int num = applier.AffectedVertList.Length;
		float num2 = 0f;
		float num3 = 0f;
		for (int i = 0; i < num; i++)
		{
			int num4 = applier.AffectedVertList[i];
			float num5 = SbUnits.LenToMm((applier.WorkVerts[num4] - applier.VerifyVerts[i]).magnitude);
			if (num5 > num2)
			{
				num2 = num5;
			}
			Vector3 lhs = applier.WorkNormals[num4];
			Vector3 rhs = applier.VerifyNormals[i];
			float num6 = Mathf.Atan2(Vector3.Cross(lhs, rhs).magnitude, Vector3.Dot(lhs, rhs)) * 57.29578f;
			if (num6 > num3)
			{
				num3 = num6;
			}
		}
		if (num2 > applier.VerifyMaxVertMmInWindow)
		{
			applier.VerifyMaxVertMmInWindow = num2;
		}
		if (num3 > applier.VerifyMaxNormalDegInWindow)
		{
			applier.VerifyMaxNormalDegInWindow = num3;
		}
	}

	private static void RecomputeNormalsSingle(SbSkinApplier applier, SbOriginalMeshData orig)
	{
		if (applier.AffectedVertList != null && applier.AffectedVertList.Length != 0 && orig != null && orig.HasNormals)
		{
			if (applier.BodyNormals == null || !applier.BodyNormals.Matches(applier))
			{
				applier.BodyNormals = new SbSkinnedNormals(applier, orig);
			}
			applier.BodyNormals.Update(applier, orig, tangents: false);
		}
	}

	private static Matrix4x4 AccumSkinCached(BoneWeight bw, Matrix4x4[] skinMatCache, int[] slotArr)
	{
		Matrix4x4 acc = Matrix4x4.zero;
		acc.m33 = 1f;
		AccumSkinFromCache(ref acc, skinMatCache, slotArr, bw.boneIndex0, bw.weight0);
		AccumSkinFromCache(ref acc, skinMatCache, slotArr, bw.boneIndex1, bw.weight1);
		AccumSkinFromCache(ref acc, skinMatCache, slotArr, bw.boneIndex2, bw.weight2);
		AccumSkinFromCache(ref acc, skinMatCache, slotArr, bw.boneIndex3, bw.weight3);
		return acc;
	}

	private static Vector3 MulVector3x3(ref Matrix4x4 m, Vector3 v)
	{
		return new Vector3(m.m00 * v.x + m.m01 * v.y + m.m02 * v.z, m.m10 * v.x + m.m11 * v.y + m.m12 * v.z, m.m20 * v.x + m.m21 * v.y + m.m22 * v.z);
	}

	private static Matrix4x4 Invert3x3(ref Matrix4x4 m)
	{
		float m2 = m.m00;
		float m3 = m.m01;
		float m4 = m.m02;
		float m5 = m.m10;
		float m6 = m.m11;
		float m7 = m.m12;
		float m8 = m.m20;
		float m9 = m.m21;
		float m10 = m.m22;
		float num = m6 * m10 - m7 * m9;
		float num2 = 0f - (m5 * m10 - m7 * m8);
		float num3 = m5 * m9 - m6 * m8;
		float num4 = m2 * num + m3 * num2 + m4 * num3;
		Matrix4x4 result = default(Matrix4x4);
		if (num4 > -1E-12f && num4 < 1E-12f)
		{
			return result;
		}
		float num5 = 1f / num4;
		result.m00 = num * num5;
		result.m01 = (0f - (m3 * m10 - m4 * m9)) * num5;
		result.m02 = (m3 * m7 - m4 * m6) * num5;
		result.m10 = num2 * num5;
		result.m11 = (m2 * m10 - m4 * m8) * num5;
		result.m12 = (0f - (m2 * m7 - m4 * m5)) * num5;
		result.m20 = num3 * num5;
		result.m21 = (0f - (m2 * m9 - m3 * m8)) * num5;
		result.m22 = (m2 * m6 - m3 * m5) * num5;
		return result;
	}

	private static Vector3 InverseSkinVector(ref Matrix4x4 m, Vector3 v)
	{
		float m2 = m.m00;
		float m3 = m.m01;
		float m4 = m.m02;
		float m5 = m.m10;
		float m6 = m.m11;
		float m7 = m.m12;
		float m8 = m.m20;
		float m9 = m.m21;
		float m10 = m.m22;
		float num = m6 * m10 - m7 * m9;
		float num2 = 0f - (m5 * m10 - m7 * m8);
		float num3 = m5 * m9 - m6 * m8;
		float num4 = m2 * num + m3 * num2 + m4 * num3;
		if (num4 > -1E-12f && num4 < 1E-12f)
		{
			return Vector3.zero;
		}
		float num5 = 1f / num4;
		float num6 = num * num5;
		float num7 = (0f - (m3 * m10 - m4 * m9)) * num5;
		float num8 = (m3 * m7 - m4 * m6) * num5;
		float num9 = num2 * num5;
		float num10 = (m2 * m10 - m4 * m8) * num5;
		float num11 = (0f - (m2 * m7 - m4 * m5)) * num5;
		float num12 = num3 * num5;
		float num13 = (0f - (m2 * m9 - m3 * m8)) * num5;
		float num14 = (m2 * m6 - m3 * m5) * num5;
		return new Vector3(num6 * v.x + num7 * v.y + num8 * v.z, num9 * v.x + num10 * v.y + num11 * v.z, num12 * v.x + num13 * v.y + num14 * v.z);
	}

	private static void AccumSkinFromCache(ref Matrix4x4 acc, Matrix4x4[] skinMatCache, int[] slotArr, int boneIdx, float w)
	{
		if (!(w <= 0f) && boneIdx >= 0 && boneIdx < slotArr.Length)
		{
			int num = slotArr[boneIdx];
			if (num >= 0)
			{
				Matrix4x4 matrix4x = skinMatCache[num];
				acc.m00 += matrix4x.m00 * w;
				acc.m01 += matrix4x.m01 * w;
				acc.m02 += matrix4x.m02 * w;
				acc.m03 += matrix4x.m03 * w;
				acc.m10 += matrix4x.m10 * w;
				acc.m11 += matrix4x.m11 * w;
				acc.m12 += matrix4x.m12 * w;
				acc.m13 += matrix4x.m13 * w;
				acc.m20 += matrix4x.m20 * w;
				acc.m21 += matrix4x.m21 * w;
				acc.m22 += matrix4x.m22 * w;
				acc.m23 += matrix4x.m23 * w;
			}
		}
	}

	private static void FinalizeApplier(SbSkinApplier applier, SbOriginalMeshData orig)
	{
		UpdateBoundaryBand(applier);
		float maxDispSq = 0f;
		int appliedCount = 0;
		FinalizeRange(applier, orig, 0, applier.AffectedVertList.Length, ref appliedCount, ref maxDispSq);
		applier.LastMaxDispMm = ((maxDispSq > 0f) ? SbUnits.LenToMm(Mathf.Sqrt(maxDispSq)) : 0f);
		applier.DispStamp++;
	}

	private static Vector3 BlendVolumeFields(SbTissueField[] fields, bool[] enabled, int vertex, Vector3 pure)
	{
		Vector3 zero = Vector3.zero;
		Vector3 zero2 = Vector3.zero;
		float num = 0f;
		float num2 = 0f;
		float num3 = 1f;
		Vector3 zero3 = Vector3.zero;
		int num4 = 0;
		for (int i = 0; i < fields.Length; i++)
		{
			if (!enabled[i] || fields[i].Units <= 0f || !fields[i].Flow.Rounded)
			{
				continue;
			}
			bool own = false;
			Vector3 vector = Vector3.zero;
			if (fields[i].Volume != null)
			{
				vector = fields[i].Volume.ContactResidualAtVertex(vertex, out own);
			}
			if (own)
			{
				zero3 += vector;
				num4++;
			}
			float num5 = fields[i].BlendWeightAtVertex(vertex, pure);
			if (!(num5 <= 1E-12f))
			{
				Vector3 vector2 = fields[i].DisplacementAtVertex(vertex, pure);
				vector2 -= vector;
				if (fields[i].Volume != null && fields[i].Volume.SurfaceCoverage)
				{
					zero2 += vector2 * num5;
					num2 += num5;
					num3 *= 1f - num5;
				}
				else
				{
					zero += vector2 * num5;
					num += num5;
				}
			}
		}
		if (num > 1E-20f)
		{
			zero /= num;
		}
		if (num2 > 1E-20f)
		{
			zero2 *= (1f - num3) / num2;
		}
		if (num4 > 0)
		{
			zero += zero3 / num4;
		}
		return zero + zero2;
	}

	private static void FinalizeRange(SbSkinApplier applier, SbOriginalMeshData orig, int start, int end, ref int appliedCount, ref float maxDispSq)
	{
		bool[] array = (applier.HasExclusions ? applier.ExcludedVert : null);
		int[] shellCsrStart = applier.ShellCsrStart;
		int[] shellEntryRegion = applier.ShellEntryRegion;
		int[] shellEntryParticle = applier.ShellEntryParticle;
		float[] shellEntryWeight = applier.ShellEntryWeight;
		Vector3[][] snapShellDisp = applier.SnapShellDisp;
		Vector3[][] snapShellMorph = applier.SnapShellMorph;
		SbTissueField[] snapTissueField = applier.SnapTissueField;
		bool[][] snapShellActive = applier.SnapShellActive;
		bool[] regionEnabled = applier.RegionEnabled;
		bool[] movedVertByMesh = applier.MovedVertByMesh;
		Vector3[] lastDispWorldAtVert = applier.LastDispWorldAtVert;
		float dispActiveThresholdSq = DispActiveThresholdSq;
		bool flag = !applier.IsCloth && snapTissueField != null;
		int num = 0;
		if (flag)
		{
			for (int i = 0; i < regionEnabled.Length; i++)
			{
				if (regionEnabled[i])
				{
					if (i >= snapTissueField.Length || snapTissueField[i].Volume == null || snapTissueField[i].Units <= 0f || !snapTissueField[i].Flow.Rounded)
					{
						flag = false;
						break;
					}
					num++;
				}
			}
		}
		flag = flag && num > 0;
		for (int j = start; j < end; j++)
		{
			int num2 = applier.AffectedVertList[j];
			if (array != null && array[j])
			{
				applier.WorkVerts[num2] = orig.BaseVertices[num2];
				if (orig.HasNormals)
				{
					applier.WorkNormals[num2] = orig.Normals[num2];
				}
				if (applier.WorkTangents != null && orig.HasTangents && orig.Tangents != null)
				{
					applier.WorkTangents[num2] = orig.Tangents[num2];
				}
				lastDispWorldAtVert[j] = Vector3.zero;
				if (movedVertByMesh != null)
				{
					movedVertByMesh[num2] = false;
				}
				continue;
			}
			Vector3 zero = Vector3.zero;
			Vector3 zero2 = Vector3.zero;
			float num3 = 0f;
			bool flag2 = false;
			bool flag3 = false;
			int num4 = -1;
			Vector3 zero3 = Vector3.zero;
			Vector3 vector = Vector3.zero;
			float num5 = 0f;
			Vector3 vector2 = Vector3.zero;
			bool flag4 = false;
			Vector3 vector3 = Vector3.zero;
			int num6 = ((applier.AskinRegionOfVert != null) ? applier.AskinRegionOfVert[j] : (-1));
			int num7 = ((num6 >= 0) ? applier.AskinLocalOfVert[j] : (-1));
			Vector3 vector4 = ((num7 >= 0) ? applier.Regions[num6].PureSkinPosCache[num7] : Vector3.zero);
			int vertex = ((applier.FieldVertOfLocal != null) ? applier.FieldVertOfLocal[j] : num2);
			if (flag && shellCsrStart != null && num7 >= 0)
			{
				for (int k = shellCsrStart[j]; k < shellCsrStart[j + 1]; k++)
				{
					int num8 = shellEntryRegion[k];
					if (num8 >= 0 && num8 < regionEnabled.Length && regionEnabled[num8])
					{
						Vector3[] array2 = snapShellDisp[num8];
						int num9 = shellEntryParticle[k];
						if (array2 != null && num9 >= 0 && num9 < array2.Length)
						{
							flag2 = (flag3 = true);
							break;
						}
					}
				}
				if (flag2)
				{
					vector2 = BlendVolumeFields(snapTissueField, regionEnabled, vertex, vector4);
					vector3 = ContactPartAtVertex(snapTissueField, regionEnabled, vertex);
				}
			}
			else if (shellCsrStart != null)
			{
				int num10 = shellCsrStart[j];
				int num11 = shellCsrStart[j + 1];
				for (int l = num10; l < num11; l++)
				{
					int num12 = shellEntryRegion[l];
					if (num12 < 0 || num12 >= regionEnabled.Length || !regionEnabled[num12])
					{
						continue;
					}
					Vector3[] array3 = snapShellDisp[num12];
					if (array3 == null)
					{
						continue;
					}
					int num13 = shellEntryParticle[l];
					if (num13 < 0 || num13 >= array3.Length)
					{
						continue;
					}
					float num14 = shellEntryWeight[l];
					zero += array3[num13] * num14;
					num3 += num14;
					Vector3[] array4 = ((snapShellMorph != null) ? snapShellMorph[num12] : null);
					if (snapTissueField != null && snapTissueField[num12].Units > 0f && num7 >= 0)
					{
						if (snapTissueField[num12].Flow.Rounded)
						{
							if (!flag4)
							{
								vector2 = BlendVolumeFields(snapTissueField, regionEnabled, vertex, vector4);
								vector3 = ContactPartAtVertex(snapTissueField, regionEnabled, vertex);
								flag4 = true;
							}
						}
						else
						{
							if (num4 != num12)
							{
								vector = snapTissueField[num12].DisplacementAt(vector4);
								num4 = num12;
							}
							float num15 = Mathf.Max(0f, num14);
							zero3 += vector * num15;
							num5 += num15;
						}
						flag3 = true;
					}
					else if (array4 != null && num13 < array4.Length)
					{
						zero2 += array4[num13] * num14;
					}
					bool[] array5 = ((snapShellActive != null) ? snapShellActive[num12] : null);
					if (array5 != null && num13 < array5.Length && array5[num13])
					{
						flag3 = true;
					}
					flag2 = true;
				}
			}
			if (flag2 && !flag3)
			{
				if (lastDispWorldAtVert[j].sqrMagnitude > 0f || (movedVertByMesh != null && movedVertByMesh[num2]))
				{
					applier.WorkVerts[num2] = orig.BaseVertices[num2];
					lastDispWorldAtVert[j] = Vector3.zero;
					if (movedVertByMesh != null)
					{
						movedVertByMesh[num2] = false;
					}
				}
				continue;
			}
			if (num3 > 1f)
			{
				float num16 = 1f / num3;
				zero *= num16;
				zero2 *= num16;
			}
			if (num5 > 0f)
			{
				zero3 /= num5;
			}
			zero += zero2 + zero3 + vector2;
			if (applier.ShellBoundaryWeight != null)
			{
				zero *= applier.ShellBoundaryWeight[j];
			}
			if (applier.ShellBoundaryWeight != null)
			{
				vector3 *= applier.ShellBoundaryWeight[j];
			}
			if (!flag2)
			{
				applier.WorkVerts[num2] = orig.BaseVertices[num2];
				lastDispWorldAtVert[j] = Vector3.zero;
				if (movedVertByMesh != null)
				{
					movedVertByMesh[num2] = false;
				}
				continue;
			}
			applier.LastDispWorldAtVert[j] = zero;
			if (applier.ContactDispAtVert != null && j < applier.ContactDispAtVert.Length)
			{
				applier.ContactDispAtVert[j] = vector3;
			}
			int num17 = ((applier.AskinRegionOfVert != null) ? applier.AskinRegionOfVert[j] : (-1));
			Matrix4x4[] array6 = ((num17 >= 0 && applier.SnapAskinInv != null) ? applier.SnapAskinInv[num17] : null);
			int num18 = ((num17 >= 0) ? applier.AskinLocalOfVert[j] : (-1));
			if (array6 == null || num18 < 0 || num18 >= array6.Length)
			{
				applier.WorkVerts[num2] = orig.BaseVertices[num2];
				applier.LastDispWorldAtVert[j] = Vector3.zero;
				if (movedVertByMesh != null)
				{
					movedVertByMesh[num2] = false;
				}
				continue;
			}
			Vector3 vector5 = MulVector3x3(ref array6[num18], zero);
			Vector3 vector6 = orig.BaseVertices[num2];
			applier.WorkVerts[num2] = new Vector3(vector6.x + vector5.x, vector6.y + vector5.y, vector6.z + vector5.z);
			appliedCount++;
			float sqrMagnitude = zero.sqrMagnitude;
			if (sqrMagnitude > maxDispSq)
			{
				maxDispSq = sqrMagnitude;
			}
			if (movedVertByMesh != null)
			{
				movedVertByMesh[num2] = sqrMagnitude > dispActiveThresholdSq;
			}
		}
	}

	internal static SbClothBuildResult BuildForCloth(SbBulk bulk, SbSkinRegion bodyRegion, SkinnedMeshRenderer clothSmr)
	{
		if (bulk == null || bodyRegion == null || clothSmr == null)
		{
			return SbClothBuildResult.Failed;
		}
		if (clothSmr.sharedMesh == null || !MfUnity.Readable(clothSmr.sharedMesh))
		{
			if (clothSmr.sharedMesh != null && _unreadableSaid.Add(clothSmr.sharedMesh.GetInstanceID()))
			{
				if (_unreadableSaid.Count > 2048)
				{
					_unreadableSaid.Clear();
				}
				SbMain.Log.LogInfo("[SoftBody] " + clothSmr.name + ": the mesh '" + clothSmr.sharedMesh.name + "' cannot be read (Read/Write is off in the mod's import settings) - this garment does not follow the flesh");
			}
			return SbClothBuildResult.NotApplicable;
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		SbOriginalMeshData orig;
		bool num = SbSoft.BeginCapture(clothSmr, out orig);
		ClothBuildCaptureMs += stopwatch.Elapsed.TotalMilliseconds;
		if (!num)
		{
			return SbClothBuildResult.Failed;
		}
		if (bulk.IsMune)
		{
			return BuildForClothSpatial(bulk, bodyRegion, clothSmr, orig);
		}
		// Pantyhose and socks follow the legs by proximity - bound to
		// the skin's triangles, with the skin kept under them - like skirts.
		// Bound by their bones (nearest three skin points, no skin-under) the
		// calves would push through tights as soon as they swing far.
		if (TightLegGarment(bulk, clothSmr) && (bodyRegion.LowerTissue == null || !bodyRegion.LowerTissue.ArmMode))
		{
			return BuildForClothSpatial(bulk, bodyRegion, clothSmr, orig);
		}
		HashSet<int> hashSet = FindRegionBoneIndices(bulk, orig.Bones, out _);
		if (hashSet.Count == 0)
		{
			// Not skinned to this part's bones at all - a skirt hangs on its
			// own bones. Follow the flesh by proximity instead (breasts did
			// that already), or the butt moves straight through it.
			return LowerSpatialFor(bulk, bodyRegion, clothSmr, orig);
		}
		// Every garment skinned to this part's bones follows by
		// proximity - bound to the skin's own triangles, with the skin kept
		// under it - like tights, skirts and breast garments. Bound by their
		// bones (the nearest three skin points: moved, not turned, no skin
		// kept under them) shorts would stay where they are while the tights
		// under them rise with the butt's flesh. Sleeves come here too, from
		// the arm parts (SbGame.IsArmClothBone). Bound to the same skin triangles every
		// layer keeps its own gap over the same skin, so skin - tights -
		// shorts stay in that order by themselves.
		return BuildForClothSpatial(bulk, bodyRegion, clothSmr, orig);
	}

	private static SbClothBuildResult FinishClothRegion(SbBulk bulk, SkinnedMeshRenderer clothSmr, SbOriginalMeshData orig, SbSkinRegion region, List<int> followLocal)
	{
		HashSet<int> seedSet = new HashSet<int>();
		for (int i = 0; i < followLocal.Count; i++)
		{
			seedSet.Add(region.VertIdx[followLocal[i]]);
		}
		region.SeedVertIdx = new int[seedSet.Count];
		seedSet.CopyTo(region.SeedVertIdx);
		List<int> list = new List<int>();
		if (orig.Triangles != null)
		{
			int[] tris = orig.Triangles;
			int nt = tris.Length / 3;
			int triChunks = BuildChunkCount(nt);
			List<int>[] triParts = new List<int>[triChunks];
			RunBuildChunks(delegate(int chunk)
			{
				List<int> list2 = new List<int>();
				int k = 3 * ChunkStart(nt, chunk, triChunks);
				for (int num = 3 * ChunkStart(nt, chunk + 1, triChunks); k < num; k += 3)
				{
					if (seedSet.Contains(tris[k]) || seedSet.Contains(tris[k + 1]) || seedSet.Contains(tris[k + 2]))
					{
						list2.Add(k / 3);
					}
				}
				triParts[chunk] = list2;
			}, triChunks);
			if (WorkerHangFatal)
			{
				return SbClothBuildResult.Failed;
			}
			List<int>[] array = triParts;
			foreach (List<int> collection in array)
			{
				list.AddRange(collection);
			}
		}
		region.TriIndices = list.ToArray();
		SbSkinApplier sbSkinApplier = RegisterRegionToApplier(clothSmr, region, isCloth: true);
		if (sbSkinApplier != null && !_pendingClothAppliers.Contains(sbSkinApplier))
		{
			_pendingClothAppliers.Add(sbSkinApplier);
		}
		_pendingClothLogs.Add(new SbPendingClothLog
		{
			GroupKey = bulk.GroupKey,
			Smr = clothSmr,
			Applier = sbSkinApplier,
			FollowCount = followLocal.Count,
			FallbackTotalV = orig.Vertices.Length
		});
		return SbClothBuildResult.Applied;
	}

	private static float ClothCanonKeep(Vector3 canonBody, Vector3 canonCloth, float distNow, float keep, float drop)
	{
		if (float.IsNaN(canonBody.x) || float.IsNaN(canonCloth.x))
		{
			return 1f;
		}
		float num = (canonBody - canonCloth).magnitude - distNow;
		if (num <= keep)
		{
			return 1f;
		}
		if (num >= drop)
		{
			return 0f;
		}
		float num2 = (num - keep) / (drop - keep);
		return 1f - num2 * num2 * (3f - 2f * num2);
	}

	/// <summary>How far from the skin a garment point still rides it
	/// (ClothBoundShareRaw), m: the reach a garment point's own skin is
	/// looked for in (OwnSkinTriangle).</summary>
	internal const float ClothRideFarM = 0.025f;

	/// <summary>Up to this distance from the skin a garment point rides it
	/// whole (ClothBoundShareRaw), m. Skin that lies this much nearer in the
	/// bind pose is the point's own (BuildForClothSpatial, BindSkinUnder).</summary>
	internal const float ClothRideNearM = 0.008f;

	/// <summary>How far, in the bind pose, the skin points a garment
	/// triangle's corners are bound to may lie from a skin point the triangle
	/// holds (BindSkinUnder), m: a 6 cm triangle on a thigh stands 6 mm off
	/// the skin between its corners; the other thigh's skin lies farther.</summary>
	internal const float SkinUnderPatchM = 0.015f;

	/// <summary>The body's vertices in the bind pose - the pose the garments
	/// are modelled over it in, the limbs apart (ClothCanonical gives the
	/// garment's points in the same space).</summary>
	private static Vector3[] BodyBind(SkinnedMeshRenderer bodySmr, SbOriginalMeshData bodyOrig)
	{
		if (bodySmr == null || bodyOrig == null || bodyOrig.Vertices == null)
		{
			return null;
		}
		Matrix4x4 localToWorldMatrix = bodySmr.transform.localToWorldMatrix;
		Vector3[] vertices = bodyOrig.Vertices;
		Vector3[] array = new Vector3[vertices.Length];
		for (int i = 0; i < vertices.Length; i++)
		{
			array[i] = localToWorldMatrix.MultiplyPoint3x4(vertices[i]);
		}
		return array;
	}

	/// <summary>The skin a garment point is modelled on: of the body
	/// triangles within the ride's reach in the present pose, the one nearest
	/// in the bind pose (bindDist). Where the limbs press together the
	/// nearest skin of the present pose can be the other limb's; in the bind
	/// pose, the limbs apart, the point's own skin is the nearer one.</summary>
	private static bool OwnSkinTriangle(Vector3 p, Vector3 bindP, float reach, Vector3[] boxPos, Dictionary<long, List<int>> hash, float cell, List<int> boxVerts, int[] triStart, int[] triOf, int[] bt, Vector3[] bodyPos, Vector3[] bodyBind, out int tri, out Vector3 bary, out float dist, out float bindDist)
	{
		tri = -1;
		bary = Vector3.zero;
		dist = float.MaxValue;
		bindDist = float.MaxValue;
		// A triangle within reach has a corner within reach plus its longest
		// edge: the body's triangles span up to 6 cm.
		float span = reach + SbUnits.Len(0.06f);
		float span2 = span * span;
		int x0 = Mathf.FloorToInt((p.x - span) / cell);
		int y0 = Mathf.FloorToInt((p.y - span) / cell);
		int z0 = Mathf.FloorToInt((p.z - span) / cell);
		int x1 = Mathf.FloorToInt((p.x + span) / cell);
		int y1 = Mathf.FloorToInt((p.y + span) / cell);
		int z1 = Mathf.FloorToInt((p.z + span) / cell);
		for (int i = x0; i <= x1; i++)
		{
			for (int j = y0; j <= y1; j++)
			{
				for (int k = z0; k <= z1; k++)
				{
					if (!hash.TryGetValue(CellKey(i, j, k), out var value))
					{
						continue;
					}
					for (int l = 0; l < value.Count; l++)
					{
						int num = value[l];
						if ((boxPos[num] - p).sqrMagnitude > span2)
						{
							continue;
						}
						for (int m = triStart[num]; m < triStart[num + 1]; m++)
						{
							int num2 = triOf[m];
							Vector3 bary2;
							float num3 = ClosestOnTriangle(p, bodyPos[bt[num2]], bodyPos[bt[num2 + 1]], bodyPos[bt[num2 + 2]], out bary2);
							if (num3 > reach)
							{
								continue;
							}
							float num4 = ClosestOnTriangle(bindP, bodyBind[bt[num2]], bodyBind[bt[num2 + 1]], bodyBind[bt[num2 + 2]], out var _);
							if (num4 < bindDist)
							{
								bindDist = num4;
								dist = num3;
								tri = num2;
								bary = bary2;
							}
						}
					}
				}
			}
		}
		return tri >= 0;
	}

	private static Vector3[] BodyCanonical(Vector3[] bodyBind, List<SbSkinRegion> keep)
	{
		if (bodyBind == null)
		{
			return null;
		}
		Vector3[] array = (Vector3[])bodyBind.Clone();
		Vector3 vector = new Vector3(float.NaN, 0f, 0f);
		foreach (SbSkinRegion item in keep)
		{
			int[] vertIdx = item.VertIdx;
			foreach (int num in vertIdx)
			{
				if (num >= 0 && num < array.Length)
				{
					array[num] = vector;
				}
			}
		}
		return array;
	}

	private static Vector3[] ClothCanonical(SkinnedMeshRenderer bodySmr, SbOriginalMeshData bodyOrig, SbOriginalMeshData orig, List<int> cand)
	{
		Transform[] bones = bodyOrig.Bones;
		Matrix4x4[] bindposes = bodyOrig.Bindposes;
		Transform[] bones2 = orig.Bones;
		Matrix4x4[] bindposes2 = orig.Bindposes;
		BoneWeight[] gw = orig.Weights;
		Vector3[] gv = orig.Vertices;
		if (bodySmr == null || bones == null || bindposes == null || bones2 == null || bindposes2 == null || gw == null || gv == null)
		{
			return null;
		}
		int num = Math.Min(bones.Length, bindposes.Length);
		int nbG = Math.Min(bones2.Length, bindposes2.Length);
		Dictionary<Transform, int> dictionary = new Dictionary<Transform, int>();
		Dictionary<Transform, int> dictionary2 = new Dictionary<Transform, int>();
		for (int j = 0; j < num; j++)
		{
			if (bones[j] != null && !dictionary.ContainsKey(bones[j]))
			{
				dictionary.Add(bones[j], j);
			}
		}
		for (int k = 0; k < nbG; k++)
		{
			if (bones2[k] != null && !dictionary2.ContainsKey(bones2[k]))
			{
				dictionary2.Add(bones2[k], k);
			}
		}
		Matrix4x4 localToWorldMatrix = bodySmr.transform.localToWorldMatrix;
		Matrix4x4[] mats = new Matrix4x4[nbG];
		bool[] has = new bool[nbG];
		bool flag = false;
		for (int l = 0; l < nbG; l++)
		{
			if (bones2[l] == null)
			{
				continue;
			}
			if (dictionary.TryGetValue(bones2[l], out var value))
			{
				mats[l] = localToWorldMatrix * bindposes[value].inverse * bindposes2[l];
				has[l] = true;
				flag = true;
				continue;
			}
			Transform parent = bones2[l].parent;
			while (parent != null)
			{
				if (dictionary.TryGetValue(parent, out value))
				{
					if (dictionary2.TryGetValue(parent, out var value2))
					{
						mats[l] = localToWorldMatrix * bindposes[value].inverse * bindposes2[value2];
					}
					else
					{
						mats[l] = localToWorldMatrix * bindposes[value].inverse * parent.worldToLocalMatrix * bones2[l].localToWorldMatrix * bindposes2[l];
					}
					has[l] = true;
					flag = true;
					break;
				}
				parent = parent.parent;
			}
		}
		if (!flag)
		{
			return null;
		}
		int i = cand.Count;
		int chunks = BuildChunkCount(i);
		Vector3[] o = new Vector3[i];
		RunBuildChunks(delegate(int chunk)
		{
			int m = ChunkStart(i, chunk, chunks);
			for (int num2 = ChunkStart(i, chunk + 1, chunks); m < num2; m++)
			{
				int num3 = cand[m];
				BoneWeight boneWeight = gw[num3];
				Vector3 v = gv[num3];
				Vector3 zero = Vector3.zero;
				float num4 = 0f;
				if (boneWeight.weight0 > 0f && boneWeight.boneIndex0 >= 0 && boneWeight.boneIndex0 < nbG && has[boneWeight.boneIndex0])
				{
					zero += mats[boneWeight.boneIndex0].MultiplyPoint3x4(v) * boneWeight.weight0;
					num4 += boneWeight.weight0;
				}
				if (boneWeight.weight1 > 0f && boneWeight.boneIndex1 >= 0 && boneWeight.boneIndex1 < nbG && has[boneWeight.boneIndex1])
				{
					zero += mats[boneWeight.boneIndex1].MultiplyPoint3x4(v) * boneWeight.weight1;
					num4 += boneWeight.weight1;
				}
				if (boneWeight.weight2 > 0f && boneWeight.boneIndex2 >= 0 && boneWeight.boneIndex2 < nbG && has[boneWeight.boneIndex2])
				{
					zero += mats[boneWeight.boneIndex2].MultiplyPoint3x4(v) * boneWeight.weight2;
					num4 += boneWeight.weight2;
				}
				if (boneWeight.weight3 > 0f && boneWeight.boneIndex3 >= 0 && boneWeight.boneIndex3 < nbG && has[boneWeight.boneIndex3])
				{
					zero += mats[boneWeight.boneIndex3].MultiplyPoint3x4(v) * boneWeight.weight3;
					num4 += boneWeight.weight3;
				}
				o[m] = ((num4 >= 0.5f) ? (zero / num4) : new Vector3(float.NaN, 0f, 0f));
			}
		}, chunks);
		return o;
	}

	/// <summary>The garment is the character's pantyhose (clothes slot 5) or
	/// socks (slot 6).</summary>
	private static bool TightLegGarment(SbBulk bulk, SkinnedMeshRenderer smr)
	{
		ChaControl cc = (bulk != null && bulk.Owner != null) ? bulk.Owner.ChaControl : null;
		if (cc == null || cc.objClothes == null || smr == null)
		{
			return false;
		}
		for (int slot = 5; slot <= 6 && slot < cc.objClothes.Length; slot++)
		{
			GameObject go = cc.objClothes[slot];
			if (go != null && smr.transform.IsChildOf(go.transform))
			{
				return true;
			}
		}
		return false;
	}

	private static SbClothBuildResult LowerSpatialFor(SbBulk bulk, SbSkinRegion bodyRegion, SkinnedMeshRenderer clothSmr, SbOriginalMeshData orig)
	{
		if (!SbMain.SkirtFollow)
		{
			return SbClothBuildResult.NotApplicable;
		}
		if (bodyRegion != null && bodyRegion.LowerTissue != null && bodyRegion.LowerTissue.ArmMode)
		{
			return SbClothBuildResult.NotApplicable;
		}
		return BuildForClothSpatial(bulk, bodyRegion, clothSmr, orig);
	}

	/// <summary>Which body parts a proximity-bound garment region follows
	/// (SbSkinRegion.ClothSpatialKind): 0 the breasts, 1 butt and legs,
	/// 2 the arms (sleeves).</summary>
	private static int SpatialKindOf(SbBulk bulk, SbSkinRegion bodyRegion)
	{
		if (bulk.IsMune)
		{
			return 0;
		}
		return (bodyRegion != null && bodyRegion.LowerTissue != null && bodyRegion.LowerTissue.ArmMode) ? 2 : 1;
	}

	private static bool SpatialBodyRegion(SbSkinRegion r, int kind)
	{
		if (r == null || r.IsCloth || r.Bulk == null || r.VertIdx == null)
		{
			return false;
		}
		if (kind == 0)
		{
			return r.Bulk.IsMune;
		}
		if (r.Bulk.IsMune)
		{
			return false;
		}
		bool arm = r.LowerTissue != null && r.LowerTissue.ArmMode;
		return (kind == 2) ? arm : (!arm);
	}

	private static SbClothBuildResult BuildForClothSpatial(SbBulk bulk, SbSkinRegion bodyRegion, SkinnedMeshRenderer clothSmr, SbOriginalMeshData orig)
	{
		int kind = SpatialKindOf(bulk, bodyRegion);
		SbSkinApplier bodyAp = GetApplier(bodyRegion.Smr);
		SbOriginalMeshData original = SbSoft.GetOriginal(bodyRegion.Smr);
		if (bodyAp == null || bodyAp.VertToLocalIdxArr == null || original == null || original.Triangles == null || original.Weights == null || orig.Weights == null)
		{
			return SbClothBuildResult.Failed;
		}
		SbSkinApplier applier = GetApplier(clothSmr);
		HashSet<int> covered = new HashSet<int>();
		if (applier != null)
		{
			foreach (SbSkinRegion region in applier.Regions)
			{
				if (region != null && region.IsCloth && region.ClothNbrStart != null && region.ClothSpatialKind == kind)
				{
					return SbClothBuildResult.NotApplicable;
				}
				if (region != null && region.IsCloth && region.VertIdx != null)
				{
					covered.UnionWith(region.VertIdx);
				}
			}
		}
		List<SbSkinRegion> list = new List<SbSkinRegion>();
		foreach (SbSkinRegion region2 in bodyAp.Regions)
		{
			if (SpatialBodyRegion(region2, kind))
			{
				list.Add(region2);
			}
		}
		if (list.Count == 0)
		{
			list.Add(bodyRegion);
		}
		float meters = SbMain.ClothFollowMeters();
		float radius = SbUnits.Len(meters);
		if (radius <= 0f)
		{
			return SbClothBuildResult.NotApplicable;
		}
		float num = SbUnits.Len(0.008f);
		float num2 = SbUnits.Len(0.005f);
		float pushRadius = SbUnits.Len(0.015f);
		// The body points a garment reads: one per 8 mm cell, past a reach of
		// 12.8 cm one per reach / 16, so a row holds about as many as at 12.8
		// cm however far it reaches (ClothSampleSpan); each weighs the area it
		// stands for, so the rows' sums and confidence stay those of the 8 mm
		// grid. The dent itself comes from the three nearest points (anchors).
		float sampleCell = Math.Max(num, radius / ClothSampleSpan);
		float sampleArea = (sampleCell / num) * (sampleCell / num);
		Stopwatch stopwatch = Stopwatch.StartNew();
		Vector3[] bodyPos = SkinAllNow(original);
		Vector3[] clothPos = SkinAllNow(orig);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
		Vector3 vector = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 vector2 = -vector;
		foreach (SbSkinRegion item in list)
		{
			int[] vertIdx = item.VertIdx;
			foreach (int num3 in vertIdx)
			{
				vector = Vector3.Min(vector, bodyPos[num3]);
				vector2 = Vector3.Max(vector2, bodyPos[num3]);
			}
		}
		Vector3 vector3 = Vector3.one * (2f * radius);
		vector -= vector3;
		vector2 += vector3;
		int num4 = bodyPos.Length;
		int[] array = new int[num4];
		List<int> list2 = new List<int>();
		List<int> samples = new List<int>();
		HashSet<long> hashSet = new HashSet<long>();
		for (int k = 0; k < num4; k++)
		{
			array[k] = -1;
			if (Inside(bodyPos[k], vector, vector2))
			{
				array[k] = list2.Count;
				list2.Add(k);
				Vector3 vector4 = bodyPos[k];
				if (hashSet.Add(CellKey(Mathf.FloorToInt(vector4.x / sampleCell), Mathf.FloorToInt(vector4.y / sampleCell), Mathf.FloorToInt(vector4.z / sampleCell))))
				{
					samples.Add(k);
				}
			}
		}
		int[] bt = original.Triangles;
		int[] triStart = new int[list2.Count + 1];
		for (int l = 0; l + 2 < bt.Length; l += 3)
		{
			for (int m = 0; m < 3; m++)
			{
				int num5 = array[bt[l + m]];
				if (num5 >= 0)
				{
					triStart[num5 + 1]++;
				}
			}
		}
		for (int n = 0; n < list2.Count; n++)
		{
			triStart[n + 1] += triStart[n];
		}
		int[] triOf = new int[triStart[list2.Count]];
		int[] array2 = (int[])triStart.Clone();
		for (int num6 = 0; num6 + 2 < bt.Length; num6 += 3)
		{
			for (int num7 = 0; num7 < 3; num7++)
			{
				int num8 = array[bt[num6 + num7]];
				if (num8 >= 0)
				{
					triOf[array2[num8]++] = num6;
				}
			}
		}
		Vector3[] boxPos = new Vector3[list2.Count];
		for (int num9 = 0; num9 < boxPos.Length; num9++)
		{
			boxPos[num9] = bodyPos[list2[num9]];
		}
		float nearCell = 0.25f * radius;
		Dictionary<long, List<int>> hash = BuildSpatialHash(boxPos, nearCell);
		Vector3[] samplePos = new Vector3[samples.Count];
		for (int num10 = 0; num10 < samplePos.Length; num10++)
		{
			samplePos[num10] = bodyPos[samples[num10]];
		}
		Dictionary<long, List<int>> sampleHash = BuildSpatialHash(samplePos, radius);
		double totalMilliseconds2 = stopwatch.Elapsed.TotalMilliseconds;
		int[] v2l = bodyAp.VertToLocalIdxArr;
		float supportRadius = SbUnits.Len(0.08f);
		float num11 = SbUnits.Len(0.015f);
		Vector3 lo = vector - Vector3.one * supportRadius;
		Vector3 hi = vector2 + Vector3.one * supportRadius;
		int armLeft = 0;
		bool[] armOwned = (kind == 2) ? null : ArmOwnedVerts(bodyAp, orig, out armLeft);
		List<int> cand = new List<int>();
		for (int num12 = 0; num12 < clothPos.Length; num12++)
		{
			if (!covered.Contains(num12) && (armOwned == null || num12 >= armOwned.Length || !armOwned[num12]) && Inside(clothPos[num12], lo, hi))
			{
				cand.Add(num12);
			}
		}
		int nc = cand.Count;
		Vector3[] bodyBind = BodyBind(bodyRegion.Smr, original);
		Vector3[] canonBody = BodyCanonical(bodyBind, list);
		Vector3[] canonCand = ((canonBody != null) ? ClothCanonical(bodyRegion.Smr, original, orig, cand) : null);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		Vector3[] canonBox = null;
		Vector3[] canonSample = null;
		if (canonCand != null)
		{
			canonBox = new Vector3[list2.Count];
			for (int num13 = 0; num13 < canonBox.Length; num13++)
			{
				canonBox[num13] = canonBody[list2[num13]];
			}
			canonSample = new Vector3[samples.Count];
			for (int num14 = 0; num14 < canonSample.Length; num14++)
			{
				canonSample[num14] = canonBody[samples[num14]];
			}
		}
		float canonKeep = SbUnits.Len(0.08f);
		float canonDrop = SbUnits.Len(0.15f);
		float canonCut = 0.5f * (canonKeep + canonDrop);
		int[] canonCut2 = new int[nc];
		int[] ownSkinRow = new int[nc];
		float rideFar = SbUnits.Len(ClothRideFarM);
		float rideNear = SbUnits.Len(ClothRideNearM);
		Vector3 canonNone = new Vector3(float.NaN, 0f, 0f);
		int[] cTri = new int[nc];
		Vector3[] cBary = new Vector3[nc];
		float[] cDist = new float[nc];
		float[] cS0 = new float[nc];
		float[] cSum = new float[nc];
		float[] cMoving = new float[nc];
		int nearRings = Mathf.CeilToInt(radius / nearCell);
		int buildChunks = Mathf.Max(1, Mathf.Min(SbWorkers.ParallelWidth * 4, nc / 256));
		RunBuildChunks(delegate(int chunk)
		{
			List<int> list30 = new List<int>();
			List<float> list31 = new List<float>();
			int[] array7 = new int[3];
			int num90 = (int)((long)nc * (long)chunk / buildChunks);
			for (int num91 = (int)((long)nc * (long)(chunk + 1) / buildChunks); num90 < num91; num90++)
			{
				Vector3 vector8 = clothPos[cand[num90]];
				cTri[num90] = -1;
				cDist[num90] = float.MaxValue;
				Gather(vector8, samplePos, sampleHash, radius, list30, list31);
				if (list30.Count != 0)
				{
					Vector3 vector9 = ((canonCand != null) ? canonCand[num90] : canonNone);
					float num92 = 0f;
					float num93 = 0f;
					for (int num94 = 0; num94 < list30.Count; num94++)
					{
						int num95 = samples[list30[num94]];
						float num96 = Wendland(list31[num94] / radius) * sampleArea;
						if (canonSample != null)
						{
							float num97 = ClothCanonKeep(canonSample[list30[num94]], vector9, list31[num94], canonKeep, canonDrop);
							if (num97 < 1f && num96 > 0f)
							{
								canonCut2[num90] = 1;
							}
							num96 *= num97;
						}
						num92 += num96;
						if (num95 < v2l.Length && v2l[num95] >= 0)
						{
							num93 += num96;
						}
					}
					cSum[num90] = num92;
					cMoving[num90] = num93;
					int n2;
					int n3;
					int n4;
					if (canonBox != null && !float.IsNaN(vector9.x))
					{
						FindNearest3RingsCanon(vector8, boxPos, hash, nearCell, nearRings, canonBox, vector9, canonCut, out n2, out n3, out n4, out var skipped);
						if (skipped)
						{
							canonCut2[num90] = 1;
						}
					}
					else
					{
						FindNearest3Rings(vector8, boxPos, hash, nearCell, nearRings, out n2, out n3, out n4);
					}
					array7[0] = n2;
					array7[1] = n3;
					array7[2] = n4;
					float num98 = float.MaxValue;
					int num99 = -1;
					Vector3 vector10 = Vector3.zero;
					for (int num100 = 0; num100 < 3; num100++)
					{
						int num101 = array7[num100];
						if (num101 >= 0)
						{
							for (int num102 = triStart[num101]; num102 < triStart[num101 + 1]; num102++)
							{
								int num103 = triOf[num102];
								Vector3 bary;
								float num104 = ClosestOnTriangle(vector8, bodyPos[bt[num103]], bodyPos[bt[num103 + 1]], bodyPos[bt[num103 + 2]], out bary);
								if (num104 < num98)
								{
									num98 = num104;
									num99 = num103;
									vector10 = bary;
								}
							}
						}
					}
					// A point that rides the skin rides the skin it is modelled on.
					// Where the limbs press together the nearest skin can be the
					// other limb's, and a point bound there goes with the other
					// limb's flesh, torn out of its garment. The bind pose tells:
					// skin within the ride's reach that lies clearly nearer there
					// (ClothRideNearM) is the point's own, and it is bound to it.
					if (num99 >= 0 && !(num98 > rideFar) && bodyBind != null && !float.IsNaN(vector9.x))
					{
						float num105 = ClosestOnTriangle(vector9, bodyBind[bt[num99]], bodyBind[bt[num99 + 1]], bodyBind[bt[num99 + 2]], out var _);
						if (num105 > rideNear && OwnSkinTriangle(vector8, vector9, rideFar, boxPos, hash, nearCell, list2, triStart, triOf, bt, bodyPos, bodyBind, out var ownTri, out var ownBary, out var ownDist, out var ownBind) && ownBind + rideNear < num105)
						{
							num99 = ownTri;
							vector10 = ownBary;
							num98 = ownDist;
							ownSkinRow[num90] = 1;
						}
					}
					if (num99 >= 0)
					{
						cTri[num90] = num99;
						cBary[num90] = vector10;
						cDist[num90] = num98;
						Vector3 vector11 = bodyPos[bt[num99]];
						Vector3 vector12 = bodyPos[bt[num99 + 1]];
						Vector3 vector13 = bodyPos[bt[num99 + 2]];
						Vector3 vector14 = vector11 * vector10.x + vector12 * vector10.y + vector13 * vector10.z;
						Vector3 rhs = Vector3.Cross(vector12 - vector11, vector13 - vector11);
						float magnitude = rhs.magnitude;
						cS0[num90] = ((magnitude > 1E-12f) ? (Vector3.Dot(vector8 - vector14, rhs) / magnitude) : 0f);
					}
				}
			}
		}, buildChunks);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		double totalMilliseconds3 = stopwatch.Elapsed.TotalMilliseconds;
		List<float> list3 = new List<float>();
		for (int num15 = 0; num15 < nc; num15++)
		{
			if (cTri[num15] >= 0 && cDist[num15] < 0.5f * radius)
			{
				list3.Add(cS0[num15]);
			}
		}
		list3.Sort();
		float sign = ((list3.Count > 0 && list3[list3.Count / 2] < 0f) ? (-1f) : 1f);
		List<Vector3> list4 = new List<Vector3>();
		for (int num16 = 0; num16 < nc; num16++)
		{
			if (cTri[num16] >= 0 && cDist[num16] < num11 && cS0[num16] * sign > 0f)
			{
				list4.Add(clothPos[cand[num16]]);
			}
		}
		Vector3[] positions = list4.ToArray();
		Dictionary<long, List<int>> hash2 = BuildSpatialHash(positions, num11);
		float num17 = SbUnits.Len(0.016f);
		List<int> supports = new List<int>();
		HashSet<long> hashSet2 = new HashSet<long>();
		for (int num18 = 0; num18 < boxPos.Length; num18++)
		{
			Vector3 p = boxPos[num18];
			if (hashSet2.Add(CellKey(Mathf.FloorToInt(p.x / num17), Mathf.FloorToInt(p.y / num17), Mathf.FloorToInt(p.z / num17))) && AnyWithin(p, positions, hash2, num11))
			{
				supports.Add(list2[num18]);
			}
		}
		Vector3[] supportPos = new Vector3[supports.Count];
		for (int num19 = 0; num19 < supportPos.Length; num19++)
		{
			supportPos[num19] = bodyPos[supports[num19]];
		}
		Dictionary<long, List<int>> supportHash = BuildSpatialHash(supportPos, supportRadius);
		float[] conf = new float[nc];
		bool[] fillable = new bool[nc];
		float num20 = SbUnits.Len(0.015f);
		float nodeRadius = SbUnits.Len(0.03f);
		List<Vector3> list5 = new List<Vector3>();
		for (int num21 = 0; num21 < supports.Count; num21++)
		{
			int num22 = supports[num21];
			if (num22 < v2l.Length && v2l[num22] >= 0)
			{
				list5.Add(supportPos[num21]);
			}
		}
		Vector3[] movingSupportPos = list5.ToArray();
		Dictionary<long, List<int>> movingSupportHash = BuildSpatialHash(movingSupportPos, supportRadius);
		RunBuildChunks(delegate(int chunk)
		{
			int num88 = (int)((long)nc * (long)chunk / buildChunks);
			for (int num89 = (int)((long)nc * (long)(chunk + 1) / buildChunks); num88 < num89; num88++)
			{
				conf[num88] = ((cSum[num88] > 0f) ? (cSum[num88] / (cSum[num88] + 0.4f)) : 0f);
				if (!(1f - conf[num88] <= 0.02f) && movingSupportPos.Length != 0)
				{
					fillable[num88] = AnyWithin(clothPos[cand[num88]], movingSupportPos, movingSupportHash, supportRadius);
				}
			}
		}, buildChunks);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		List<int> nodeCand = new List<int>();
		HashSet<long> hashSet3 = new HashSet<long>();
		for (int num23 = 0; num23 < nc; num23++)
		{
			if (fillable[num23])
			{
				Vector3 vector5 = clothPos[cand[num23]];
				if (hashSet3.Add(CellKey(Mathf.FloorToInt(vector5.x / num20), Mathf.FloorToInt(vector5.y / num20), Mathf.FloorToInt(vector5.z / num20))))
				{
					nodeCand.Add(num23);
				}
			}
		}
		int nodeCount = nodeCand.Count;
		Vector3[] nodePos = new Vector3[nodeCount];
		float[] nodeMoving = new float[nodeCount];
		int nodeChunks = BuildChunkCount(nodeCount);
		RunBuildChunks(delegate(int chunk)
		{
			List<int> list28 = new List<int>();
			List<float> list29 = new List<float>();
			int num81 = ChunkStart(nodeCount, chunk, nodeChunks);
			for (int num82 = ChunkStart(nodeCount, chunk + 1, nodeChunks); num81 < num82; num81++)
			{
				nodePos[num81] = clothPos[cand[nodeCand[num81]]];
				Gather(nodePos[num81], supportPos, supportHash, supportRadius, list28, list29);
				float num83 = 0f;
				float num84 = 0f;
				for (int num85 = 0; num85 < list28.Count; num85++)
				{
					int num86 = supports[list28[num85]];
					float num87 = Wendland(list29[num85] / supportRadius);
					if (canonCand != null)
					{
						num87 *= ClothCanonKeep(canonBody[num86], canonCand[nodeCand[num81]], list29[num85], canonKeep, canonDrop);
					}
					num83 += num87;
					if (num86 < v2l.Length && v2l[num86] >= 0)
					{
						num84 += num87;
					}
				}
				nodeMoving[num81] = num84 / (num83 + 0.5f);
			}
		}, nodeChunks);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		Dictionary<long, List<int>> nodeHash = BuildSpatialHash(nodePos, nodeRadius);
		double totalMilliseconds4 = stopwatch.Elapsed.TotalMilliseconds;
		int[] nodeUsed = new int[nodeCount];
		ClothRowChunk[] rowChunks = new ClothRowChunk[buildChunks];
		float tightFull = SbUnits.Len(0.003f);
		float tightNone = SbUnits.Len(0.01f);
		RunBuildChunks(delegate(int chunk)
		{
			ClothRowChunk clothRowChunk6 = new ClothRowChunk();
			List<int> list24 = new List<int>();
			List<float> list25 = new List<float>();
			List<int> list26 = new List<int>();
			List<float> list27 = new List<float>();
			int num65 = (int)((long)nc * (long)chunk / buildChunks);
			for (int num66 = (int)((long)nc * (long)(chunk + 1) / buildChunks); num65 < num66; num65++)
			{
				list26.Clear();
				list27.Clear();
				float num67 = 0f;
				if (cTri[num65] >= 0 && cS0[num65] * sign > 0f && cDist[num65] < tightNone)
				{
					float num68 = Mathf.Clamp01((cDist[num65] - tightFull) / (tightNone - tightFull));
					num67 = 1f - num68 * num68 * (3f - 2f * num68);
				}
				float num69 = num67;
				if (cTri[num65] >= 0 && cS0[num65] * sign < 0f && cDist[num65] < tightNone)
				{
					num69 = Mathf.Max(num69, ClothInsideOn(cS0[num65] * sign));
				}
				float num70 = ((cSum[num65] > 0f) ? (cSum[num65] / (cSum[num65] + 0.4f * (1f - num69))) : 0f);
				float num71 = 0f;
				if (fillable[num65])
				{
					Gather(clothPos[cand[num65]], nodePos, nodeHash, nodeRadius, list24, list25);
					float num72 = 0f;
					for (int num73 = 0; num73 < list24.Count; num73++)
					{
						num72 += Wendland(list25[num73] / nodeRadius);
					}
					if (num72 > 0f)
					{
						float num74 = (1f - num70) / num72;
						for (int num75 = 0; num75 < list24.Count; num75++)
						{
							float num76 = Wendland(list25[num75] / nodeRadius) * num74;
							if (!(num76 <= 0f))
							{
								list26.Add(list24[num75]);
								list27.Add(num76);
								num71 += num76 * nodeMoving[list24[num75]];
							}
						}
					}
					if (num71 < 0.05f)
					{
						list26.Clear();
						list27.Clear();
						num71 = 0f;
					}
				}
				if (!(cMoving[num65] <= 0f) || list26.Count != 0)
				{
					clothRowChunk6.Cand.Add(num65);
					int count3 = clothRowChunk6.NbrVert.Count;
					clothRowChunk6.Tight.Add(num67);
					float num77 = ((cSum[num65] > 0f) ? (1f / (cSum[num65] + 0.4f * (1f - num69))) : 0f);
					if (cSum[num65] > 0f)
					{
						Gather(clothPos[cand[num65]], samplePos, sampleHash, radius, list24, list25);
						for (int num78 = 0; num78 < list24.Count; num78++)
						{
							float num79 = Wendland(list25[num78] / radius) * sampleArea;
							if (canonSample != null)
							{
								num79 *= ClothCanonKeep(canonSample[list24[num78]], canonCand[num65], list25[num78], canonKeep, canonDrop);
							}
							if (num79 > 0f)
							{
								clothRowChunk6.NbrVert.Add(samples[list24[num78]]);
								clothRowChunk6.NbrW.Add(num79 * num77);
							}
						}
					}
					clothRowChunk6.NbrCount.Add(clothRowChunk6.NbrVert.Count - count3);
					clothRowChunk6.Coverage.Add(cMoving[num65] * num77 + num71);
					clothRowChunk6.RowCount.Add(list26.Count);
					for (int num80 = 0; num80 < list26.Count; num80++)
					{
						clothRowChunk6.RowRef.Add(list26[num80]);
						clothRowChunk6.RowW.Add(list27[num80]);
						nodeUsed[list26[num80]] = 1;
					}
				}
			}
			rowChunks[chunk] = clothRowChunk6;
		}, buildChunks);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		List<int> local = new List<int>();
		List<int> localCand = new List<int>();
		List<int> list6 = new List<int>();
		List<int> list7 = new List<int>();
		List<float> list8 = new List<float>();
		List<float> list9 = new List<float>();
		List<float> list10 = new List<float>();
		bool flag = false;
		List<int> list11 = new List<int>();
		List<int> list12 = new List<int>();
		List<float> list13 = new List<float>();
		for (int num24 = 0; num24 < buildChunks; num24++)
		{
			ClothRowChunk clothRowChunk = rowChunks[num24];
			int num25 = 0;
			int num26 = list7.Count;
			int num27 = list12.Count;
			for (; num25 < clothRowChunk.Cand.Count; num25++)
			{
				int num28 = clothRowChunk.Cand[num25];
				local.Add(cand[num28]);
				localCand.Add(num28);
				list6.Add(num26);
				num26 += clothRowChunk.NbrCount[num25];
				flag |= clothRowChunk.Tight[num25] > 0f;
				list11.Add(num27);
				num27 += clothRowChunk.RowCount[num25];
			}
			list7.AddRange(clothRowChunk.NbrVert);
			list8.AddRange(clothRowChunk.NbrW);
			list9.AddRange(clothRowChunk.Coverage);
			list10.AddRange(clothRowChunk.Tight);
			list12.AddRange(clothRowChunk.RowRef);
			list13.AddRange(clothRowChunk.RowW);
		}
		if (local.Count == 0)
		{
			return SbClothBuildResult.NotApplicable;
		}
		list6.Add(list7.Count);
		list11.Add(list12.Count);
		int i = local.Count;
		int[] array3 = new int[nodeCount];
		int nn = 0;
		for (int num29 = 0; num29 < nodeCount; num29++)
		{
			array3[num29] = ((nodeUsed[num29] != 0) ? nn++ : (-1));
		}
		for (int num30 = 0; num30 < list12.Count; num30++)
		{
			list12[num30] = array3[list12[num30]];
		}
		int[] array4 = new int[nn + 1];
		List<int> list14 = new List<int>();
		List<float> list15 = new List<float>();
		int[] usedNode = new int[nn];
		for (int num31 = 0; num31 < nodeCount; num31++)
		{
			if (array3[num31] >= 0)
			{
				usedNode[array3[num31]] = num31;
			}
		}
		int usedChunks = BuildChunkCount(nn);
		ClothRowChunk[] usedParts = new ClothRowChunk[usedChunks];
		RunBuildChunks(delegate(int chunk)
		{
			ClothRowChunk clothRowChunk5 = new ClothRowChunk();
			List<int> list22 = new List<int>();
			List<float> list23 = new List<float>();
			int num57 = ChunkStart(nn, chunk, usedChunks);
			for (int num58 = ChunkStart(nn, chunk + 1, usedChunks); num57 < num58; num57++)
			{
				int num59 = usedNode[num57];
				int count2 = clothRowChunk5.RowRef.Count;
				Gather(nodePos[num59], supportPos, supportHash, supportRadius, list22, list23);
				Vector3 canonCloth = ((canonCand != null) ? canonCand[nodeCand[num59]] : canonNone);
				float num60 = 0f;
				for (int num61 = 0; num61 < list22.Count; num61++)
				{
					num60 += Wendland(list23[num61] / supportRadius) * ((canonCand != null) ? ClothCanonKeep(canonBody[supports[list22[num61]]], canonCloth, list23[num61], canonKeep, canonDrop) : 1f);
				}
				float num62 = 1f / (num60 + 0.5f);
				for (int num63 = 0; num63 < list22.Count; num63++)
				{
					float num64 = Wendland(list23[num63] / supportRadius) * ((canonCand != null) ? ClothCanonKeep(canonBody[supports[list22[num63]]], canonCloth, list23[num63], canonKeep, canonDrop) : 1f);
					if (num64 > 0f)
					{
						clothRowChunk5.RowRef.Add(supports[list22[num63]]);
						clothRowChunk5.RowW.Add(num64 * num62);
					}
				}
				clothRowChunk5.RowCount.Add(clothRowChunk5.RowRef.Count - count2);
			}
			usedParts[chunk] = clothRowChunk5;
		}, usedChunks);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		int num32 = 0;
		int num33 = 0;
		for (; num32 < usedChunks; num32++)
		{
			ClothRowChunk clothRowChunk2 = usedParts[num32];
			int num34 = 0;
			int num35 = list14.Count;
			while (num34 < clothRowChunk2.RowCount.Count)
			{
				array4[num33] = num35;
				num35 += clothRowChunk2.RowCount[num34];
				num34++;
				num33++;
			}
			list14.AddRange(clothRowChunk2.RowRef);
			list15.AddRange(clothRowChunk2.RowW);
		}
		array4[nn] = list14.Count;
		int[] clothNodeRowStart = list11.ToArray();
		double totalMilliseconds5 = stopwatch.Elapsed.TotalMilliseconds;
		int[] bv0 = new int[i];
		int[] bv1 = new int[i];
		int[] bv2 = new int[i];
		float[] w0 = new float[i];
		float[] w1 = new float[i];
		float[] w2 = new float[i];
		float[] gl = new float[i];
		float[] rest = new float[i];
		int pointChunks = BuildChunkCount(i);
		RunBuildChunks(delegate(int chunk)
		{
			int num50 = ChunkStart(i, chunk, pointChunks);
			for (int num51 = ChunkStart(i, chunk + 1, pointChunks); num50 < num51; num50++)
			{
				int num52 = localCand[num50];
				int num53 = cTri[num52];
				if (num53 < 0)
				{
					bv0[num50] = (bv1[num50] = (bv2[num50] = -1));
				}
				else
				{
					int num54 = bt[num53];
					int num55 = bt[num53 + 1];
					int num56 = bt[num53 + 2];
					Vector3 vector7 = cBary[num52];
					bv0[num50] = num54;
					w0[num50] = vector7.x;
					bv1[num50] = num55;
					w1[num50] = vector7.y;
					bv2[num50] = num56;
					w2[num50] = vector7.z;
					rest[num50] = ((cDist[num52] < radius) ? (cS0[num52] * sign) : 0f);
					Vector3 anchor = Vector3.zero;
					float ws = 0f;
					AddAnchor(ref anchor, ref ws, bodyAp, num54, vector7.x, bodyPos);
					AddAnchor(ref anchor, ref ws, bodyAp, num55, vector7.y, bodyPos);
					AddAnchor(ref anchor, ref ws, bodyAp, num56, vector7.z, bodyPos);
					gl[num50] = ((ws > 1E-06f) ? (clothPos[local[num50]] - anchor / ws).magnitude : 0f);
				}
			}
		}, pointChunks);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		List<int> list16 = new List<int>();
		HashSet<long> hashSet4 = new HashSet<long>();
		for (int num36 = 0; num36 < i; num36++)
		{
			Vector3 vector6 = clothPos[local[num36]];
			if (hashSet4.Add(CellKey(Mathf.FloorToInt(vector6.x / num2), Mathf.FloorToInt(vector6.y / num2), Mathf.FloorToInt(vector6.z / num2))))
			{
				list16.Add(num36);
			}
		}
		Vector3[] pushPos = new Vector3[list16.Count];
		for (int num37 = 0; num37 < pushPos.Length; num37++)
		{
			pushPos[num37] = clothPos[local[list16[num37]]];
		}
		Dictionary<long, List<int>> pushHash = BuildSpatialHash(pushPos, pushRadius);
		int[] array5 = new int[i + 1];
		List<int> list17 = new List<int>();
		List<float> list18 = new List<float>();
		ClothRowChunk[] pushChunks = new ClothRowChunk[buildChunks];
		RunBuildChunks(delegate(int chunk)
		{
			ClothRowChunk clothRowChunk4 = new ClothRowChunk();
			List<int> list20 = new List<int>();
			List<float> list21 = new List<float>();
			int num44 = (int)((long)i * (long)chunk / buildChunks);
			for (int num45 = (int)((long)i * (long)(chunk + 1) / buildChunks); num44 < num45; num44++)
			{
				int count = clothRowChunk4.RowRef.Count;
				Gather(clothPos[local[num44]], pushPos, pushHash, pushRadius, list20, list21);
				float num46 = 0f;
				for (int num47 = 0; num47 < list20.Count; num47++)
				{
					num46 += Wendland(list21[num47] / pushRadius);
				}
				if (num46 > 0f)
				{
					for (int num48 = 0; num48 < list20.Count; num48++)
					{
						float num49 = Wendland(list21[num48] / pushRadius);
						if (num49 > 0f)
						{
							clothRowChunk4.RowRef.Add(list20[num48]);
							clothRowChunk4.RowW.Add(num49 / num46);
						}
					}
				}
				clothRowChunk4.RowCount.Add(clothRowChunk4.RowRef.Count - count);
			}
			pushChunks[chunk] = clothRowChunk4;
		}, buildChunks);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		int num38 = 0;
		int num39 = 0;
		for (; num38 < buildChunks; num38++)
		{
			ClothRowChunk clothRowChunk3 = pushChunks[num38];
			int num40 = 0;
			int num41 = list17.Count;
			while (num40 < clothRowChunk3.RowCount.Count)
			{
				array5[num39] = num41;
				num41 += clothRowChunk3.RowCount[num40];
				num40++;
				num39++;
			}
			list17.AddRange(clothRowChunk3.RowRef);
			list18.AddRange(clothRowChunk3.RowW);
		}
		array5[i] = list17.Count;
		double totalMilliseconds6 = stopwatch.Elapsed.TotalMilliseconds;
		SbSkinRegion sbSkinRegion = new SbSkinRegion
		{
			Bulk = bulk,
			Smr = clothSmr,
			IsCloth = true,
			VertIdx = new int[i],
			VertWeight = new BoneWeight[i],
			VertToLocalIdx = new Dictionary<int, int>(i)
		};
		List<int> list19 = new List<int>(i);
		float[] array6 = new float[i];
		for (int num42 = 0; num42 < i; num42++)
		{
			int num43 = local[num42];
			sbSkinRegion.VertIdx[num42] = num43;
			sbSkinRegion.VertWeight[num42] = orig.Weights[num43];
			sbSkinRegion.VertToLocalIdx[num43] = num42;
			list19.Add(num42);
			array6[num42] = 1f;
		}
		BuildBoneCaches(sbSkinRegion, orig);
		ComputePureSkinCacheChunked(sbSkinRegion, orig);
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		double totalMilliseconds7 = stopwatch.Elapsed.TotalMilliseconds;
		sbSkinRegion.ClothFollowLocalIdx = list19.ToArray();
		sbSkinRegion.ClothFollowBodyVert0 = bv0;
		sbSkinRegion.ClothFollowW0 = w0;
		sbSkinRegion.ClothFollowBodyVert1 = bv1;
		sbSkinRegion.ClothFollowW1 = w1;
		sbSkinRegion.ClothFollowBodyVert2 = bv2;
		sbSkinRegion.ClothFollowW2 = w2;
		sbSkinRegion.ClothFollowT = array6;
		// The share kept from a breast dent for points on the arms - a sleeve
		// bound to the arm follows its own skin whole.
		sbSkinRegion.ClothArmKeep = (kind == 2) ? null : ClothArmKeepOf(clothSmr, orig, sbSkinRegion.VertIdx, list19);
		sbSkinRegion.ClothFollowGap0 = gl;
		sbSkinRegion.ClothFollowDistance = radius;
		sbSkinRegion.ClothSpatialKind = kind;
		sbSkinRegion.ClothNbrStart = list6.ToArray();
		sbSkinRegion.ClothNbrVert = list7.ToArray();
		sbSkinRegion.ClothNbrW = list8.ToArray();
		sbSkinRegion.ClothFollowS0 = rest;
		sbSkinRegion.ClothFollowNSign = sign;
		sbSkinRegion.ClothBoundFade = ClothBoundFadeOf(sbSkinRegion, orig.Triangles, clothPos, bodyPos);
		sbSkinRegion.ClothCoverage = list9.ToArray();
		sbSkinRegion.ClothTight = (flag ? list10.ToArray() : null);
		double totalMilliseconds8 = stopwatch.Elapsed.TotalMilliseconds;
		if (flag)
		{
			BindSkinUnder(sbSkinRegion, v2l, bt, bodyPos, list2, boxPos, triStart, triOf, cTri, cBary, sign, clothPos, orig.Vertices, orig.Triangles, list10, local, localCand, bodyBind);
			BuildClothTightNormals(sbSkinRegion, list10, localCand, cTri, bt, bodyPos, sign);
		}
		if (WorkerHangFatal)
		{
			return SbClothBuildResult.Failed;
		}
		double totalMilliseconds9 = stopwatch.Elapsed.TotalMilliseconds;
		sbSkinRegion.ClothPushSample = list16.ToArray();
		sbSkinRegion.ClothPushRaw = new Vector3[list16.Count];
		sbSkinRegion.ClothPushStart = array5;
		sbSkinRegion.ClothPushRef = list17.ToArray();
		sbSkinRegion.ClothPushW = list18.ToArray();
		if (nn > 0)
		{
			sbSkinRegion.ClothNodeStart = array4;
			sbSkinRegion.ClothNodeVert = list14.ToArray();
			sbSkinRegion.ClothNodeW = list15.ToArray();
			sbSkinRegion.ClothNodeDisp = new Vector3[nn];
			sbSkinRegion.ClothNodeRowStart = clothNodeRowStart;
			sbSkinRegion.ClothNodeRowRef = list12.ToArray();
			sbSkinRegion.ClothNodeRowW = list13.ToArray();
		}
		double totalMilliseconds10 = stopwatch.Elapsed.TotalMilliseconds;
		SbClothBuildResult result = FinishClothRegion(bulk, clothSmr, orig, sbSkinRegion, list19);
		double totalMilliseconds11 = stopwatch.Elapsed.TotalMilliseconds;
		ClothBuildPhases = "skin=" + totalMilliseconds.ToString("F0") + " prep=" + (totalMilliseconds2 - totalMilliseconds).ToString("F0") + " bind=" + (totalMilliseconds5 - totalMilliseconds2).ToString("F0") + "[anchors=" + (totalMilliseconds3 - totalMilliseconds2).ToString("F0") + " supports+nodes=" + (totalMilliseconds4 - totalMilliseconds3).ToString("F0") + " rows=" + (totalMilliseconds5 - totalMilliseconds4).ToString("F0") + "] push=" + (totalMilliseconds6 - totalMilliseconds5).ToString("F0") + " region=" + (totalMilliseconds10 - totalMilliseconds6).ToString("F0") + "[cache=" + (totalMilliseconds7 - totalMilliseconds6).ToString("F0") + " under=" + (totalMilliseconds9 - totalMilliseconds8).ToString("F0") + " (" + ((sbSkinRegion.SkinUnderBody != null) ? sbSkinRegion.SkinUnderBody.Length : 0) + ") " + (flag ? SkinUnderPhases : "") + "] finish=" + (totalMilliseconds11 - totalMilliseconds10).ToString("F0") + " (garment " + clothPos.Length + " / reach " + nc + " / follow " + i + " / body samples " + samples.Count + " / supports " + supports.Count + " / nodes " + nn + " / sleeve points left to the arms " + armLeft + " / entries " + list7.Count + "+" + list14.Count + "+" + list12.Count + ") canon=" + ((canonCand == null) ? "off" : (CountKnown(canonCand) + " known, " + CountSet(canonCut2) + " cut, " + CountSet(ownSkinRow) + " bound to their own skin past nearer skin"));
		return result;
	}

	private static int CountKnown(Vector3[] a)
	{
		int num = 0;
		for (int i = 0; i < a.Length; i++)
		{
			if (!float.IsNaN(a[i].x))
			{
				num++;
			}
		}
		return num;
	}

	private static int CountSet(int[] a)
	{
		int num = 0;
		for (int i = 0; i < a.Length; i++)
		{
			if (a[i] != 0)
			{
				num++;
			}
		}
		return num;
	}

	private static void RunBuildChunks(Action<int> chunk, int chunks)
	{
		if (chunks > 1 && !WorkerHangFatal)
		{
			JoinPipelinedJobs();
			if (PrepareThreadingWorkersOnly())
			{
				if (SbWorkers.Run(chunk, chunks, out var error, out var hang))
				{
					return;
				}
				HandleBatchResult("garment binding", ok: false, error, hang);
				if (hang)
				{
					return;
				}
			}
		}
		for (int i = 0; i < chunks; i++)
		{
			chunk(i);
		}
	}

	private static int BuildChunkCount(int n)
	{
		return Mathf.Max(1, Mathf.Min(SbWorkers.ParallelWidth * 4, n / 256));
	}

	private static int ChunkStart(int n, int chunk, int chunks)
	{
		return (int)((long)n * (long)chunk / chunks);
	}

	private static void Gather(Vector3 p, Vector3[] positions, Dictionary<long, List<int>> hash, float radius, List<int> idx, List<float> dist)
	{
		idx.Clear();
		dist.Clear();
		int num = Mathf.FloorToInt(p.x / radius);
		int num2 = Mathf.FloorToInt(p.y / radius);
		int num3 = Mathf.FloorToInt(p.z / radius);
		float num4 = radius * radius;
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					if (!hash.TryGetValue(CellKey(num + i, num2 + j, num3 + k), out var value))
					{
						continue;
					}
					for (int l = 0; l < value.Count; l++)
					{
						float sqrMagnitude = (positions[value[l]] - p).sqrMagnitude;
						if (sqrMagnitude < num4)
						{
							idx.Add(value[l]);
							dist.Add(Mathf.Sqrt(sqrMagnitude));
						}
					}
				}
			}
		}
	}

	/// <summary>How many body sample cells span a garment's reach at most
	/// (BuildClothRows' samples): 12.8 cm at the 8 mm cell.</summary>
	private const float ClothSampleSpan = 16f;

	private static float Wendland(float q)
	{
		if (q >= 1f)
		{
			return 0f;
		}
		float num = 1f - q;
		float num2 = num * num;
		return num2 * num2 * (4f * q + 1f);
	}

	private static Vector3 ClothField(SbSkinRegion region, int j, int[] bodyVertToLocal, Vector3[] bodyDisp)
	{
		Vector3 sum = Vector3.zero;
		int[] clothNbrVert = region.ClothNbrVert;
		float[] clothNbrW = region.ClothNbrW;
		int i = region.ClothNbrStart[j];
		for (int num = region.ClothNbrStart[j + 1]; i < num; i++)
		{
			AccumBodyDisp(ref sum, clothNbrVert[i], clothNbrW[i], bodyVertToLocal, bodyDisp);
		}
		if (region.ClothNodeRowStart != null)
		{
			Vector3[] clothNodeDisp = region.ClothNodeDisp;
			int[] clothNodeRowRef = region.ClothNodeRowRef;
			float[] clothNodeRowW = region.ClothNodeRowW;
			int k = region.ClothNodeRowStart[j];
			for (int num2 = region.ClothNodeRowStart[j + 1]; k < num2; k++)
			{
				sum += clothNodeDisp[clothNodeRowRef[k]] * clothNodeRowW[k];
			}
		}
		return sum;
	}

	private static void PrepareClothNodes(SbSkinApplier body, SbSkinRegion region, int from, int to)
	{
		int[] clothNodeStart = region.ClothNodeStart;
		Vector3[] clothNodeDisp = region.ClothNodeDisp;
		if (clothNodeStart == null || clothNodeDisp == null || body == null || body.LastDispWorldAtVert == null)
		{
			return;
		}
		SbClothRows sbClothRows = ClothRowsFor(region, body);
		if (sbClothRows != null)
		{
			ClothRowsNodes(sbClothRows, body, region, from, to);
			return;
		}
		int[] vertToLocalIdxArr2 = body.VertToLocalIdxArr;
		Vector3[] lastDispWorldAtVert = body.LastDispWorldAtVert;
		int[] clothNodeVert2 = region.ClothNodeVert;
		float[] clothNodeW2 = region.ClothNodeW;
		for (int k = from; k < to; k++)
		{
			Vector3 sum2 = Vector3.zero;
			int l = clothNodeStart[k];
			for (int num2 = clothNodeStart[k + 1]; l < num2; l++)
			{
				AccumBodyDisp(ref sum2, clothNodeVert2[l], clothNodeW2[l], vertToLocalIdxArr2, lastDispWorldAtVert);
			}
			clothNodeDisp[k] = sum2;
		}
	}

	private static bool AnyWithin(Vector3 p, Vector3[] positions, Dictionary<long, List<int>> hash, float radius)
	{
		int num = Mathf.FloorToInt(p.x / radius);
		int num2 = Mathf.FloorToInt(p.y / radius);
		int num3 = Mathf.FloorToInt(p.z / radius);
		float num4 = radius * radius;
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					if (!hash.TryGetValue(CellKey(num + i, num2 + j, num3 + k), out var value))
					{
						continue;
					}
					for (int l = 0; l < value.Count; l++)
					{
						if ((positions[value[l]] - p).sqrMagnitude < num4)
						{
							return true;
						}
					}
				}
			}
		}
		return false;
	}

	private static void PrepareClothPush(SbSkinApplier body, SbSkinRegion region, SbOriginalMeshData clothOrig, int from, int to)
	{
		int[] clothPushSample = region.ClothPushSample;
		Vector3[] clothPushRaw = region.ClothPushRaw;
		if (clothPushSample == null || clothPushRaw == null || body == null || body.LastDispWorldAtVert == null)
		{
			return;
		}
		SbClothRows sbClothRows = ClothRowsFor(region, body);
		if (sbClothRows != null)
		{
			ClothRowsPush(sbClothRows, body, region, clothOrig, from, to);
			return;
		}
		int[] vertToLocalIdxArr = body.VertToLocalIdxArr;
		Vector3[] lastDispWorldAtVert = body.LastDispWorldAtVert;
		float b = SbUnits.Len(0.0003f);
		for (int i = from; i < to; i++)
		{
			clothPushRaw[i] = Vector3.zero;
			int num = clothPushSample[i];
			float num2 = region.ClothFollowS0[num];
			float num3 = ((num2 > 0f) ? 0f : ClothInsideOn(num2));
			if ((!(num2 > 0f) && !(num3 > 0f)) || !BodyPureNow(body, region.ClothFollowBodyVert0[num], out var a, out var da) || !BodyPureNow(body, region.ClothFollowBodyVert1[num], out var b2, out var db) || !BodyPureNow(body, region.ClothFollowBodyVert2[num], out var c, out var dc))
			{
				continue;
			}
			float num4 = region.ClothFollowW0[num];
			float num5 = region.ClothFollowW1[num];
			float num6 = region.ClothFollowW2[num];
			int num7 = region.ClothFollowLocalIdx[num];
			int num8 = region.VertIdx[num7];
			Vector3 vector = region.AskinCache[num7].MultiplyPoint3x4(clothOrig.Vertices[num8]);
			Vector3 rhs = Vector3.Cross(b2 - a, c - a);
			float magnitude = rhs.magnitude;
			if (magnitude < 1E-12f)
			{
				continue;
			}
			float num9 = Vector3.Dot(vector - (a * num4 + b2 * num5 + c * num6), rhs) * (region.ClothFollowNSign / magnitude);
			if (!(num9 > 0f) && !(num3 > 0f))
			{
				continue;
			}
			float rideKeep = ((region.ClothFollowGap0 != null) ? ClothRideKeep((vector - (a * num4 + b2 * num5 + c * num6)).magnitude - region.ClothFollowGap0[num]) : 1f);
			a += da;
			b2 += db;
			c += dc;
			if (body.ContactClothOn)
			{
				ContactSkinShown(body, region, num, ref a, ref b2, ref c, ref da, ref db, ref dc);
			}
			Vector3 vector3 = Vector3.Cross(b2 - a, c - a);
			float magnitude2 = vector3.magnitude;
			if (!(magnitude2 < 1E-12f))
			{
				vector3 *= region.ClothFollowNSign / magnitude2;
				Vector3 vector4 = ClothField(region, num, vertToLocalIdxArr, lastDispWorldAtVert);
				vector4 += ClothBoundDelta(region, num, body, vector4) * rideKeep;
				Vector3 vector5 = vector + vector4;
				Vector3 vector6 = ClothTightMove(region, num, vector4, vector3, da, db, dc, num4, num5, num6);
				if (num3 > 0f)
				{
					clothPushRaw[i] = vector6 + ClothInsideMove(vector4, vector3, da, db, dc, num4, num5, num6, num3);
					continue;
				}
				vector5 += vector6;
				float num10 = Vector3.Dot(vector5 - (a * num4 + b2 * num5 + c * num6), vector3);
				float num11 = Mathf.Max(0.5f * num9, b);
				clothPushRaw[i] = ((num10 < num11) ? (vector6 + vector3 * (num11 - num10)) : vector6);
			}
		}
	}

	private static float ClothInsideOn(float s0)
	{
		if (!(s0 < 0f))
		{
			return 0f;
		}
		float num = 0f - s0;
		float num2 = SbUnits.Len(0.003f);
		float num3 = SbUnits.Len(0.01f);
		if (num <= num2)
		{
			return 1f;
		}
		if (num >= num3)
		{
			return 0f;
		}
		float num4 = (num - num2) / (num3 - num2);
		return 1f - num4 * num4 * (3f - 2f * num4);
	}

	private static Vector3 ClothInsideMove(Vector3 field, Vector3 n, Vector3 da, Vector3 db, Vector3 dc, float w0, float w1, float w2, float on)
	{
		Vector3 vector = da * w0 + db * w1 + dc * w2;
		return n * (Vector3.Dot(vector - field, n) * on);
	}

	private static Vector3 ClothTightMove(SbSkinRegion region, int j, Vector3 field, Vector3 n, Vector3 da, Vector3 db, Vector3 dc, float w0, float w1, float w2)
	{
		float[] clothTight = region.ClothTight;
		if (clothTight == null || !(clothTight[j] > 0f))
		{
			return Vector3.zero;
		}
		Vector3 vector = da * w0 + db * w1 + dc * w2;
		return n * (Vector3.Dot(vector - field, n) * clothTight[j]);
	}

	private static bool BodyPureNow(SbSkinApplier body, int v, out Vector3 pure, out Vector3 displacement)
	{
		pure = Vector3.zero;
		displacement = Vector3.zero;
		if (v < 0 || v >= body.VertToLocalIdxArr.Length)
		{
			return false;
		}
		int num = body.VertToLocalIdxArr[v];
		if (num < 0 || body.AskinRegionOfVert == null || num >= body.AskinRegionOfVert.Length)
		{
			return false;
		}
		int num2 = body.AskinRegionOfVert[num];
		int num3 = body.AskinLocalOfVert[num];
		if (num2 < 0 || num2 >= body.Regions.Count || num3 < 0)
		{
			return false;
		}
		Vector3[] pureSkinPosCache = body.Regions[num2].PureSkinPosCache;
		if (pureSkinPosCache == null || num3 >= pureSkinPosCache.Length || num >= body.LastDispWorldAtVert.Length)
		{
			return false;
		}
		pure = pureSkinPosCache[num3];
		displacement = body.LastDispWorldAtVert[num];
		return true;
	}

	private static bool Inside(Vector3 p, Vector3 lo, Vector3 hi)
	{
		if (p.x >= lo.x && p.y >= lo.y && p.z >= lo.z && p.x <= hi.x && p.y <= hi.y)
		{
			return p.z <= hi.z;
		}
		return false;
	}

	private static float Smooth01(float x)
	{
		x = Mathf.Clamp01(x);
		return x * x * (3f - 2f * x);
	}

	private static void AddAnchor(ref Vector3 anchor, ref float ws, SbSkinApplier body, int v, float w, Vector3[] bodyPos)
	{
		if (!(w <= 0f) && v >= 0 && v < body.VertToLocalIdxArr.Length && body.VertToLocalIdxArr[v] >= 0 && HeldByRegion(body, v))
		{
			anchor += bodyPos[v] * w;
			ws += w;
		}
	}

	private static void AddAnchorNow(ref Vector3 anchor, ref float ws, SbSkinApplier body, int v, float w)
	{
		if (w <= 0f || v < 0 || v >= body.VertToLocalIdxArr.Length)
		{
			return;
		}
		int num = body.VertToLocalIdxArr[v];
		if (num < 0 || body.AskinRegionOfVert == null || num >= body.AskinRegionOfVert.Length)
		{
			return;
		}
		int num2 = body.AskinRegionOfVert[num];
		int num3 = body.AskinLocalOfVert[num];
		if (num2 >= 0 && num2 < body.Regions.Count && num3 >= 0)
		{
			Vector3[] pureSkinPosCache = body.Regions[num2].PureSkinPosCache;
			if (pureSkinPosCache != null && num3 < pureSkinPosCache.Length)
			{
				anchor += pureSkinPosCache[num3] * w;
				ws += w;
			}
		}
	}

	private static float ClothGapFade(SbSkinApplier body, SbSkinRegion region, SbOriginalMeshData clothOrig, int j, int li, int meshV, out float over)
	{
		over = 0f;
		Vector3 anchor = Vector3.zero;
		float ws = 0f;
		AddAnchorNow(ref anchor, ref ws, body, region.ClothFollowBodyVert0[j], region.ClothFollowW0[j]);
		AddAnchorNow(ref anchor, ref ws, body, region.ClothFollowBodyVert1[j], region.ClothFollowW1[j]);
		AddAnchorNow(ref anchor, ref ws, body, region.ClothFollowBodyVert2[j], region.ClothFollowW2[j]);
		if (ws <= 1E-06f)
		{
			return 1f;
		}
		float num = (region.AskinCache[li].MultiplyPoint3x4(clothOrig.Vertices[meshV]) - anchor / ws).magnitude - region.ClothFollowGap0[j];
		over = num;
		float num2 = region.ClothFollowDistance * (1f / 3f);
		if (num <= num2)
		{
			return 1f;
		}
		return Smooth01((region.ClothFollowDistance - num) / (region.ClothFollowDistance - num2));
	}

	private static Vector3[] SkinAllNow(SbOriginalMeshData orig)
	{
		Transform[] bones = orig.Bones;
		Matrix4x4[] mats = new Matrix4x4[Math.Min(bones.Length, orig.Bindposes.Length)];
		for (int j = 0; j < mats.Length; j++)
		{
			mats[j] = ((bones[j] != null) ? (bones[j].localToWorldMatrix * orig.Bindposes[j]) : Matrix4x4.identity);
		}
		Vector3[] verts = orig.Vertices;
		BoneWeight[] weights = orig.Weights;
		Vector3[] pos = new Vector3[verts.Length];
		int i = verts.Length;
		int chunks = BuildChunkCount(i);
		RunBuildChunks(delegate(int chunk)
		{
			int k = ChunkStart(i, chunk, chunks);
			for (int num = ChunkStart(i, chunk + 1, chunks); k < num; k++)
			{
				BoneWeight boneWeight = weights[k];
				Vector3 v = verts[k];
				Vector3 zero = Vector3.zero;
				if (boneWeight.weight0 > 0f && boneWeight.boneIndex0 >= 0 && boneWeight.boneIndex0 < mats.Length)
				{
					zero += mats[boneWeight.boneIndex0].MultiplyPoint3x4(v) * boneWeight.weight0;
				}
				if (boneWeight.weight1 > 0f && boneWeight.boneIndex1 >= 0 && boneWeight.boneIndex1 < mats.Length)
				{
					zero += mats[boneWeight.boneIndex1].MultiplyPoint3x4(v) * boneWeight.weight1;
				}
				if (boneWeight.weight2 > 0f && boneWeight.boneIndex2 >= 0 && boneWeight.boneIndex2 < mats.Length)
				{
					zero += mats[boneWeight.boneIndex2].MultiplyPoint3x4(v) * boneWeight.weight2;
				}
				if (boneWeight.weight3 > 0f && boneWeight.boneIndex3 >= 0 && boneWeight.boneIndex3 < mats.Length)
				{
					zero += mats[boneWeight.boneIndex3].MultiplyPoint3x4(v) * boneWeight.weight3;
				}
				pos[k] = zero;
			}
		}, chunks);
		return pos;
	}

	private static float ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c, out Vector3 bary)
	{
		Vector3 vector = b - a;
		Vector3 vector2 = c - a;
		Vector3 rhs = p - a;
		float num = Vector3.Dot(vector, rhs);
		float num2 = Vector3.Dot(vector2, rhs);
		if (num <= 0f && num2 <= 0f)
		{
			bary = new Vector3(1f, 0f, 0f);
			return rhs.magnitude;
		}
		Vector3 rhs2 = p - b;
		float num3 = Vector3.Dot(vector, rhs2);
		float num4 = Vector3.Dot(vector2, rhs2);
		if (num3 >= 0f && num4 <= num3)
		{
			bary = new Vector3(0f, 1f, 0f);
			return rhs2.magnitude;
		}
		float num5 = num * num4 - num3 * num2;
		if (num5 <= 0f && num >= 0f && num3 <= 0f)
		{
			float num6 = num / (num - num3);
			bary = new Vector3(1f - num6, num6, 0f);
			return (p - (a + vector * num6)).magnitude;
		}
		Vector3 rhs3 = p - c;
		float num7 = Vector3.Dot(vector, rhs3);
		float num8 = Vector3.Dot(vector2, rhs3);
		if (num8 >= 0f && num7 <= num8)
		{
			bary = new Vector3(0f, 0f, 1f);
			return rhs3.magnitude;
		}
		float num9 = num7 * num2 - num * num8;
		if (num9 <= 0f && num2 >= 0f && num8 <= 0f)
		{
			float num10 = num2 / (num2 - num8);
			bary = new Vector3(1f - num10, 0f, num10);
			return (p - (a + vector2 * num10)).magnitude;
		}
		float num11 = num3 * num8 - num7 * num4;
		if (num11 <= 0f && num4 - num3 >= 0f && num7 - num8 >= 0f)
		{
			float num12 = (num4 - num3) / (num4 - num3 + (num7 - num8));
			bary = new Vector3(0f, 1f - num12, num12);
			return (p - (b + (c - b) * num12)).magnitude;
		}
		float num13 = num11 + num9 + num5;
		if (Mathf.Abs(num13) < 1E-30f)
		{
			bary = new Vector3(1f, 0f, 0f);
			return rhs.magnitude;
		}
		float num14 = num9 / num13;
		float num15 = num5 / num13;
		bary = new Vector3(1f - num14 - num15, num14, num15);
		return (p - (a + vector * num14 + vector2 * num15)).magnitude;
	}

	internal static void FinalizeClothRegistration(SkinnedMeshRenderer smr)
	{
		try
		{
			for (int i = 0; i < _pendingClothAppliers.Count; i++)
			{
				try
				{
					RebuildApplierBuffers(_pendingClothAppliers[i]);
				}
				catch (Exception ex)
				{
					SbMain.Log.LogInfo("[SoftBody] exception in the garment applier's RebuildApplierBuffers: " + ((smr != null) ? smr.name : "?") + " : " + ex);
				}
			}
			for (int j = 0; j < _pendingClothLogs.Count; j++)
			{
				SbPendingClothLog sbPendingClothLog = _pendingClothLogs[j];
				SbSkinApplier applier = sbPendingClothLog.Applier;
				int num = applier?.ClothTotalVertCount ?? sbPendingClothLog.FallbackTotalV;
				float num2 = ((num > 0) ? (100f * (float)sbPendingClothLog.FollowCount / (float)num) : 0f);
				SbMain.LogDetail("[SoftBody][ClothFollow] " + sbPendingClothLog.GroupKey + " " + ((sbPendingClothLog.Smr != null) ? sbPendingClothLog.Smr.name : "?") + " follow vertices=" + sbPendingClothLog.FollowCount + "/" + num + "(" + num2.ToString("F2") + "%) SMR total follow vertices=" + (applier?.ClothFollowVertCount ?? sbPendingClothLog.FollowCount) + ((applier != null && applier.ClothLowImpact) ? (" outside the zone (under 1%) => vertices are also thinned by cfg Physics/ClothLowImpactInterval(" + ((SbMain.CfgClothLowImpactInterval != null) ? SbMain.CfgClothLowImpactInterval.Value : 2) + ")") : ""));
			}
		}
		finally
		{
			_pendingClothAppliers.Clear();
			_pendingClothLogs.Clear();
		}
	}

	private static float ClothMaxDispUnits(SbSkinRegion region)
	{
		if (region.Bulk != null && region.Bulk.SoftMesh != null)
		{
			float num = MaxBodyDispUnits(region.Bulk.SoftMesh);
			if (num > 0f)
			{
				return num * 1.05f;
			}
		}
		return 0f;
	}

	private static void EnsureClothFollowSkip(SbSkinApplier applier)
	{
		List<SbSkinRegion> regions = applier.Regions;
		bool flag = true;
		for (int i = 0; i < regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = regions[i];
			if (sbSkinRegion.IsCloth && sbSkinRegion.ClothFollowLocalIdx != null && (sbSkinRegion.ClothFollowSkip == null || sbSkinRegion.ClothFollowSkip.Length != sbSkinRegion.ClothFollowLocalIdx.Length))
			{
				flag = false;
			}
		}
		if (flag)
		{
			return;
		}
		Dictionary<int, float> dictionary = new Dictionary<int, float>();
		Dictionary<int, int> dictionary2 = new Dictionary<int, int>();
		for (int j = 0; j < regions.Count; j++)
		{
			SbSkinRegion sbSkinRegion2 = regions[j];
			if (!sbSkinRegion2.IsCloth || sbSkinRegion2.ClothFollowLocalIdx == null)
			{
				continue;
			}
			int[] clothFollowLocalIdx = sbSkinRegion2.ClothFollowLocalIdx;
			for (int k = 0; k < clothFollowLocalIdx.Length; k++)
			{
				int key = sbSkinRegion2.VertIdx[clothFollowLocalIdx[k]];
				float num = sbSkinRegion2.ClothFollowT[k];
				if (!dictionary.TryGetValue(key, out var value) || num >= value)
				{
					dictionary[key] = num;
					dictionary2[key] = j;
				}
			}
		}
		for (int l = 0; l < regions.Count; l++)
		{
			SbSkinRegion sbSkinRegion3 = regions[l];
			if (sbSkinRegion3.IsCloth && sbSkinRegion3.ClothFollowLocalIdx != null)
			{
				int[] clothFollowLocalIdx2 = sbSkinRegion3.ClothFollowLocalIdx;
				bool[] array = new bool[clothFollowLocalIdx2.Length];
				for (int m = 0; m < clothFollowLocalIdx2.Length; m++)
				{
					array[m] = dictionary2[sbSkinRegion3.VertIdx[clothFollowLocalIdx2[m]]] != l;
				}
				sbSkinRegion3.ClothFollowSkip = array;
			}
		}
	}

	private static void ClothPrepChunk(int c)
	{
		if (_cpNodes)
		{
			PrepareClothNodes(_jobBodyApplier, _cpRegion[c], _cpStart[c], _cpEnd[c]);
		}
		else
		{
			PrepareClothPush(_jobBodyApplier, _cpRegion[c], _cpOrig[c], _cpStart[c], _cpEnd[c]);
		}
	}

	private static readonly Action<int> _clothFieldChunk = ClothFieldChunk;

	private static SbClothRows[] _cfdRows = new SbClothRows[64];

	private static SbSkinRegion[] _cfdRegion = new SbSkinRegion[64];

	private static int[] _cfdStart = new int[64];

	private static int[] _cfdEnd = new int[64];

	private static bool[] _cfdKeep = new bool[64];

	private static int[] _cfdWalked = new int[64];

	private static long[] _cfdPoints = new long[64];

	private static int _cfdCount;

	private static ulong _cfdDirty;


	private static SbSkinApplier _cfdBody;

	/// <summary>
	/// The garment field stage. Each garment row's body field and contact
	/// share - a weighted sum over every body point within Clothes reach of
	/// it, the bulk of a garment's cost - are made here once a frame
	/// (ClothRowsField, ClothBoundDelta) and read by the push-out (ClothRowsPush) and the
	/// follow (ClothRowsFollow), so neither walks the same points again. A
	/// row keeps its values from the stage run before when none of the body
	/// areas it reads changed since (the same numbers in, the same numbers
	/// out): with a hand on a breast, the skirt and the shoes on the still
	/// legs do not walk their body points at all.
	/// </summary>
	private static void RunClothField(SbSkinApplier body, bool workers)
	{
		_cfdCount = 0;
		if (body == null || !body.Built || body.LastDispWorldAtVert == null || body.VertToLocalIdxArr == null)
		{
			return;
		}
		Vector3[] disp = body.LastDispWorldAtVert;
		int n = disp.Length;
		bool delta = body.ContactClothOn && body.ContactDispAtVert != null && body.ContactFineAtVert != null && body.ContactDispAtVert.Length == n && body.ContactFineAtVert.Length == n;
		if (body.ClothAreaOf == null || body.ClothAreaOf.Length != n || body.ClothAreaSig != body.AskinTableSignature)
		{
			body.ClothAreaOf = ClothAreasOf(body, n);
			body.ClothAreaSig = body.AskinTableSignature;
			body.ClothSeenOk = false;
		}
		byte[] area = body.ClothAreaOf;
		ulong dirty = ClothAreasChanged(body, disp, delta);
		int lastRun = body.ClothFieldRun;
		int run = lastRun + 1;
		body.ClothFieldRun = run;
		long total = 0L;
		for (int g = 0; g < _clothAppliersThisFrame.Count; g++)
		{
			SbSkinApplier garment = _clothAppliersThisFrame[g];
			for (int r = 0; r < garment.Regions.Count; r++)
			{
				SbSkinRegion region = garment.Regions[r];
				SbClothRows rows = ((region.IsCloth && region.ClothNbrStart != null) ? ClothRowsFor(region, body) : null);
				if (rows != null)
				{
					total += rows.NbrStart[rows.NbrStart.Length - 1];
				}
			}
		}
		if (total <= 0L)
		{
			return;
		}
		long slice = Math.Max(4096L, total / Math.Max(1, SbWorkers.ParallelWidth * 4));
		for (int g = 0; g < _clothAppliersThisFrame.Count; g++)
		{
			SbSkinApplier garment = _clothAppliersThisFrame[g];
			for (int r = 0; r < garment.Regions.Count; r++)
			{
				SbSkinRegion region = garment.Regions[r];
				SbClothRows rows = ((region.IsCloth && region.ClothNbrStart != null) ? ClothRowsFor(region, body) : null);
				if (rows == null)
				{
					continue;
				}
				int count = rows.NbrStart.Length - 1;
				if (rows.Field == null || rows.Field.Length != count)
				{
					rows.Field = new Vector3[count];
					rows.Delta = new Vector3[count];
					rows.Areas = new ulong[count];
					rows.AreasOf = null;
					rows.Primed = false;
				}
				// A row keeps its values only from the run just before, made from
				// the same areas and contact, and without nodes (their values are
				// not tracked by area).
				bool keep = rows.Primed && rows.LastRun == lastRun && rows.AreasOf == area && rows.DeltaOn == delta && region.ClothNodeRowStart == null;
				rows.Ready = false;
				int[] start = rows.NbrStart;
				int from = 0;
				while (from < count)
				{
					int to = from;
					long sum = 0L;
					while (to < count && (sum < slice || to == from))
					{
						sum += start[to + 1] - start[to] + 8;
						to++;
					}
					if (_cfdCount >= _cfdRows.Length)
					{
						int size = _cfdRows.Length * 2;
						Array.Resize(ref _cfdRows, size);
						Array.Resize(ref _cfdRegion, size);
						Array.Resize(ref _cfdStart, size);
						Array.Resize(ref _cfdEnd, size);
						Array.Resize(ref _cfdKeep, size);
						Array.Resize(ref _cfdWalked, size);
						Array.Resize(ref _cfdPoints, size);
					}
					_cfdRows[_cfdCount] = rows;
					_cfdRegion[_cfdCount] = region;
					_cfdStart[_cfdCount] = from;
					_cfdEnd[_cfdCount] = to;
					_cfdKeep[_cfdCount] = keep;
					_cfdWalked[_cfdCount] = 0;
					_cfdPoints[_cfdCount] = 0L;
					_cfdCount++;
					from = to;
				}
			}
		}
		_cfdBody = body;
		_cfdDirty = dirty;
		bool done = false;
		if (workers && _cfdCount > 1 && total >= 20000L)
		{
			done = SbWorkers.Run(_clothFieldChunk, _cfdCount, out var error, out var hang);
			if (!done)
			{
				HandleBatchResult("garment field", ok: false, error, hang);
				if (WorkerHangFatal)
				{
					ClothFieldDrop(body);
					return;
				}
			}
		}
		if (!done)
		{
			// A row the failed batch made already holds this frame's values;
			// making it again gives the same.
			for (int c = 0; c < _cfdCount; c++)
			{
				_cfdWalked[c] = 0;
				_cfdPoints[c] = 0L;
				ClothFieldChunk(c);
			}
		}
		long rowsSeen = 0L;
		long walked = 0L;
		long points = 0L;
		for (int c = 0; c < _cfdCount; c++)
		{
			SbClothRows rows = _cfdRows[c];
			rows.Ready = true;
			rows.Primed = true;
			rows.LastRun = run;
			rows.AreasOf = area;
			rows.DeltaOn = delta;
			rowsSeen += _cfdEnd[c] - _cfdStart[c];
			walked += _cfdWalked[c];
			points += _cfdPoints[c];
			_cfdRows[c] = null;
			_cfdRegion[c] = null;
		}
		body.ClothFieldRows += rowsSeen;
		body.ClothFieldWalked += walked;
		body.ClothFieldPoints += points;
		_cfdBody = null;
	}

	private static void ClothFieldChunk(int c)
	{
		SbClothRows rows = _cfdRows[c];
		SbSkinRegion region = _cfdRegion[c];
		SbSkinApplier body = _cfdBody;
		byte[] area = body.ClothAreaOf;
		bool areas = rows.AreasOf != area;
		bool keep = _cfdKeep[c];
		ulong dirty = _cfdDirty;
		Vector3[] disp = body.LastDispWorldAtVert;
		int[] v2l = body.VertToLocalIdxArr;
		int[] start = rows.NbrStart;
		Vector3[] field = rows.Field;
		Vector3[] share = rows.Delta;
		ulong[] rowAreas = rows.Areas;
		int walked = 0;
		long points = 0L;
		int end = _cfdEnd[c];
		for (int j = _cfdStart[c]; j < end; j++)
		{
			if (areas)
			{
				rowAreas[j] = ClothRowAreas(rows, region, j, v2l, area);
			}
			if (keep && (rowAreas[j] & dirty) == 0UL)
			{
				continue;
			}
			Vector3 f = ClothRowsField(rows, region, j, disp);
			field[j] = f;
			share[j] = ClothBoundDelta(region, j, body, f);
			walked++;
			points += start[j + 1] - start[j];
		}
		_cfdWalked[c] = walked;
		_cfdPoints[c] = points;
	}

	/// <summary>After a failed stage no row's values are kept.</summary>
	private static void ClothFieldDrop(SbSkinApplier body)
	{
		for (int c = 0; c < _cfdCount; c++)
		{
			if (_cfdRows[c] != null)
			{
				_cfdRows[c].Ready = false;
				_cfdRows[c].Primed = false;
			}
			_cfdRows[c] = null;
			_cfdRegion[c] = null;
		}
		_cfdCount = 0;
		body.ClothSeenOk = false;
		_cfdBody = null;
	}

	/// <summary>The body areas a garment row reads: its body points and the
	/// three corners it is bound to.</summary>
	private static ulong ClothRowAreas(SbClothRows rows, SbSkinRegion region, int j, int[] v2l, byte[] area)
	{
		ulong bits = 0UL;
		int[] local = rows.NbrLocal;
		int end = rows.NbrStart[j + 1];
		for (int i = rows.NbrStart[j]; i < end; i++)
		{
			bits |= 1UL << (int)area[local[i]];
		}
		bits |= ClothAreaBit(region.ClothFollowBodyVert0[j], v2l, area);
		bits |= ClothAreaBit(region.ClothFollowBodyVert1[j], v2l, area);
		return bits | ClothAreaBit(region.ClothFollowBodyVert2[j], v2l, area);
	}

	private static ulong ClothAreaBit(int v, int[] v2l, byte[] area)
	{
		if (v < 0 || v2l == null || v >= v2l.Length)
		{
			return 0UL;
		}
		int l = v2l[v];
		if (l < 0 || l >= area.Length)
		{
			return 0UL;
		}
		return 1UL << (int)area[l];
	}

	/// <summary>The body areas whose motion, contact or fine contact changed
	/// since the stage last read them (every area the first time, or when
	/// the contact turns on or off), then keeps this frame's for the next.
	/// Exact: a value counts as changed unless it is the same number.</summary>
	private static ulong ClothAreasChanged(SbSkinApplier body, Vector3[] disp, bool contact)
	{
		int n = disp.Length;
		byte[] area = body.ClothAreaOf;
		bool all = !body.ClothSeenOk || body.ClothSeenContactOn != contact;
		if (body.ClothSeenDisp == null || body.ClothSeenDisp.Length != n)
		{
			body.ClothSeenDisp = new Vector3[n];
			all = true;
		}
		if (contact && (body.ClothSeenFine == null || body.ClothSeenFine.Length != n))
		{
			body.ClothSeenFine = new Vector3[n];
			all = true;
		}
		ulong dirty = 0UL;
		if (all)
		{
			dirty = ulong.MaxValue;
		}
		else
		{
			dirty = ClothChangedIn(disp, body.ClothSeenDisp, area, dirty);
			if (contact)
			{
				dirty = ClothChangedIn(body.ContactFineAtVert, body.ClothSeenFine, area, dirty);
			}
		}
		Array.Copy(disp, body.ClothSeenDisp, n);
		if (contact)
		{
			Array.Copy(body.ContactFineAtVert, body.ClothSeenFine, n);
		}
		body.ClothSeenOk = true;
		body.ClothSeenContactOn = contact;
		return dirty;
	}

	private static ulong ClothChangedIn(Vector3[] now, Vector3[] seen, byte[] area, ulong dirty)
	{
		for (int l = 0; l < now.Length; l++)
		{
			Vector3 a = now[l];
			Vector3 b = seen[l];
			if (a.x != b.x || a.y != b.y || a.z != b.z)
			{
				dirty |= 1UL << (int)area[l];
			}
		}
		return dirty;
	}

	/// <summary>The body's 64 areas: its points split in halves along the
	/// longest side, six times, by where they are now. A point with no place
	/// gets an area by its number - any split is exact, a close one only
	/// keeps more rows.</summary>
	private static byte[] ClothAreasOf(SbSkinApplier body, int n)
	{
		byte[] area = new byte[n];
		Vector3[] pos = new Vector3[n];
		int[] idx = new int[n];
		int m = 0;
		for (int l = 0; l < n; l++)
		{
			int r = ((body.AskinRegionOfVert != null && l < body.AskinRegionOfVert.Length) ? body.AskinRegionOfVert[l] : (-1));
			int k = ((body.AskinLocalOfVert != null && l < body.AskinLocalOfVert.Length) ? body.AskinLocalOfVert[l] : (-1));
			Vector3[] cache = ((r >= 0 && r < body.Regions.Count) ? body.Regions[r].PureSkinPosCache : null);
			if (cache != null && k >= 0 && k < cache.Length)
			{
				pos[l] = cache[k];
				idx[m++] = l;
			}
			else
			{
				area[l] = (byte)(l & 63);
			}
		}
		ClothAreaSplit(idx, pos, new float[n], 0, m, 0, 0, area);
		return area;
	}

	private static void ClothAreaSplit(int[] idx, Vector3[] pos, float[] key, int lo, int hi, int depth, int group, byte[] area)
	{
		if (depth == 6 || hi - lo < 2)
		{
			byte g = (byte)(group << (6 - depth));
			for (int i = lo; i < hi; i++)
			{
				area[idx[i]] = g;
			}
			return;
		}
		Vector3 min = pos[idx[lo]];
		Vector3 max = min;
		for (int i = lo + 1; i < hi; i++)
		{
			min = Vector3.Min(min, pos[idx[i]]);
			max = Vector3.Max(max, pos[idx[i]]);
		}
		Vector3 size = max - min;
		int axis = ((size.x >= size.y && size.x >= size.z) ? 0 : ((size.y >= size.z) ? 1 : 2));
		for (int i = lo; i < hi; i++)
		{
			key[i] = pos[idx[i]][axis];
		}
		Array.Sort(key, idx, lo, hi - lo);
		int mid = lo + (hi - lo) / 2;
		ClothAreaSplit(idx, pos, key, lo, mid, depth + 1, group * 2, area);
		ClothAreaSplit(idx, pos, key, mid, hi, depth + 1, group * 2 + 1, area);
	}

	private static void RunClothPrep(SbSkinApplier bodyApplier, bool nodes, bool workers)
	{
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < _clothAppliersThisFrame.Count; i++)
		{
			SbSkinApplier sbSkinApplier = _clothAppliersThisFrame[i];
			for (int j = 0; j < sbSkinApplier.Regions.Count; j++)
			{
				SbSkinRegion sbSkinRegion = sbSkinApplier.Regions[j];
				if (sbSkinRegion.IsCloth && (nodes ? (sbSkinRegion.ClothNodeDisp != null) : (sbSkinRegion.ClothPushSample != null)))
				{
					num += (nodes ? sbSkinRegion.ClothNodeDisp.Length : sbSkinRegion.ClothPushSample.Length);
					num2 += (nodes ? (sbSkinRegion.ClothNodeVert.Length / 16) : sbSkinRegion.ClothPushSample.Length);
				}
			}
		}
		if (num <= 0)
		{
			return;
		}
		int num3 = ((workers && WorthParallel(num2)) ? Mathf.Max(16, num / TargetChunks(num)) : int.MaxValue);
		_cpCount = 0;
		_cpNodes = nodes;
		for (int k = 0; k < _clothAppliersThisFrame.Count; k++)
		{
			SbSkinApplier sbSkinApplier2 = _clothAppliersThisFrame[k];
			for (int l = 0; l < sbSkinApplier2.Regions.Count; l++)
			{
				SbSkinRegion sbSkinRegion2 = sbSkinApplier2.Regions[l];
				if (!sbSkinRegion2.IsCloth || (nodes ? (sbSkinRegion2.ClothNodeDisp == null) : (sbSkinRegion2.ClothPushSample == null)))
				{
					continue;
				}
				int num4 = (nodes ? sbSkinRegion2.ClothNodeDisp.Length : sbSkinRegion2.ClothPushSample.Length);
				for (int m = 0; m < num4; m += num3)
				{
					if (_cpCount >= _cpRegion.Length)
					{
						int newSize = _cpRegion.Length * 2;
						Array.Resize(ref _cpRegion, newSize);
						Array.Resize(ref _cpOrig, newSize);
						Array.Resize(ref _cpStart, newSize);
						Array.Resize(ref _cpEnd, newSize);
					}
					_cpRegion[_cpCount] = sbSkinRegion2;
					_cpOrig[_cpCount] = _clothOrigsThisFrame[k];
					_cpStart[_cpCount] = m;
					_cpEnd[_cpCount] = (int)Math.Min((long)m + (long)num3, num4);
					_cpCount++;
				}
			}
		}
		_jobBodyApplier = bodyApplier;
		bool flag = false;
		if (num3 != int.MaxValue && _cpCount > 1)
		{
			flag = SbWorkers.Run(_clothPrepChunk, _cpCount, out var error, out var hang);
			if (!flag)
			{
				HandleBatchResult(nodes ? "garment support" : "garment push-out", ok: false, error, hang);
				if (WorkerHangFatal)
				{
					return;
				}
			}
		}
		if (!flag)
		{
			for (int n = 0; n < _cpCount; n++)
			{
				ClothPrepChunk(n);
			}
		}
	}

	private static bool RunClothFollowJoint(SbSkinApplier bodyApplier)
	{
		if (bodyApplier == null || !bodyApplier.Built || bodyApplier.LastDispWorldAtVert == null)
		{
			return false;
		}
		_cfCount = 0;
		int num = 0;
		for (int i = 0; i < _clothAppliersThisFrame.Count; i++)
		{
			SbSkinApplier sbSkinApplier = _clothAppliersThisFrame[i];
			EnsureClothFollowSkip(sbSkinApplier);
			for (int j = 0; j < sbSkinApplier.Regions.Count; j++)
			{
				SbSkinRegion sbSkinRegion = sbSkinApplier.Regions[j];
				if (sbSkinRegion.IsCloth && sbSkinRegion.ClothFollowLocalIdx != null && sbSkinRegion.ClothFollowLocalIdx.Length != 0)
				{
					if (_cfRegions.Length <= _cfCount)
					{
						int newSize = _cfRegions.Length * 2;
						Array.Resize(ref _cfRegions, newSize);
						Array.Resize(ref _cfAppliers, newSize);
						Array.Resize(ref _cfOrigs, newSize);
						Array.Resize(ref _cfMaxDisp, newSize);
						Array.Resize(ref _cfGarment, newSize);
					}
					_cfRegions[_cfCount] = sbSkinRegion;
					_cfAppliers[_cfCount] = sbSkinApplier;
					_cfOrigs[_cfCount] = _clothOrigsThisFrame[i];
					_cfMaxDisp[_cfCount] = ClothMaxDispUnits(sbSkinRegion);
					_cfGarment[_cfCount] = i;
					_cfCount++;
					_cfMaxDisp[_cfCount - 1] = ClothBodyLimit(_cfMaxDisp[_cfCount - 1], bodyApplier);
					num += sbSkinRegion.ClothFollowLocalIdx.Length;
				}
			}
		}
		if (num <= 0 || !WorthParallel(num))
		{
			return false;
		}
		int num2 = Mathf.Max(1, num / TargetChunks(num));
		_cfChunkCount = 0;
		for (int k = 0; k < _cfCount; k++)
		{
			int num3 = _cfRegions[k].ClothFollowLocalIdx.Length;
			int num4 = Mathf.Max(1, Mathf.CeilToInt((float)num3 / (float)num2));
			if (_cfChunkRegion.Length < _cfChunkCount + num4)
			{
				int newSize2 = Mathf.Max(_cfChunkCount + num4, _cfChunkRegion.Length * 2);
				Array.Resize(ref _cfChunkRegion, newSize2);
				Array.Resize(ref _cfChunkStart, newSize2);
				Array.Resize(ref _cfChunkEnd, newSize2);
			}
			for (int l = 0; l < num4; l++)
			{
				int num5 = (int)((long)num3 * (long)l / num4);
				int num6 = (int)((long)num3 * (long)(l + 1) / num4);
				if (num6 > num5)
				{
					_cfChunkRegion[_cfChunkCount] = k;
					_cfChunkStart[_cfChunkCount] = num5;
					_cfChunkEnd[_cfChunkCount] = num6;
					_cfChunkCount++;
				}
			}
		}
		EnsureReduceCapacity(_cfChunkCount);
		for (int m = 0; m < _cfChunkCount; m++)
		{
			_redMaxDisp[m] = 0f;
			_redApplied[m] = 0;
			_redTris[m] = 0;
			_redClothPeak[m] = 0f;
		}
		_jobBodyApplier = bodyApplier;
		if (!SbWorkers.Run(_bodyClothFollowAll, _cfChunkCount, out var error, out var hang))
		{
			HandleBatchResult("garment follow", ok: false, error, hang);
			return false;
		}
		for (int n = 0; n < _cfChunkCount; n++)
		{
			SbSkinApplier sbSkinApplier2 = _cfAppliers[_cfChunkRegion[n]];
			if (_redMaxDisp[n] > sbSkinApplier2.LastMaxDispMm)
			{
				sbSkinApplier2.LastMaxDispMm = _redMaxDisp[n];
			}
			sbSkinApplier2.ClothDispClampCountInWindow += _redTris[n];
			if (_redClothPeak[n] > sbSkinApplier2.ClothPeakDispBeforeClampMm)
			{
				sbSkinApplier2.ClothPeakDispBeforeClampMm = _redClothPeak[n];
			}
		}
		return true;
	}

	private static void ClothFollowAllChunk(int c)
	{
		int num = _cfChunkRegion[c];
		int appliedCount = 0;
		int clampCount = 0;
		float maxDispMm = 0f;
		float clampPeakMm = 0f;
		SbSkinRegion region = _cfRegions[num];
		ClothFollowRange(_jobBodyApplier, _cfAppliers[num], region, _cfOrigs[num], _cfMaxDisp[num], _cfChunkStart[c], _cfChunkEnd[c], ref appliedCount, ref maxDispMm, ref clampCount, ref clampPeakMm);
		_redApplied[c] = appliedCount;
		_redMaxDisp[c] = maxDispMm;
		_redTris[c] = clampCount;
		_redClothPeak[c] = clampPeakMm;
	}

	private static void UpdateClothFollowRegion(SbSkinApplier bodyApplier, SbSkinApplier clothApplier, SbSkinRegion region, SbOriginalMeshData clothOrig, bool parallel, ref int appliedCount, ref float maxDispMm)
	{
		if (bodyApplier == null || !bodyApplier.Built || bodyApplier.LastDispWorldAtVert == null)
		{
			return;
		}
		int[] clothFollowLocalIdx = region.ClothFollowLocalIdx;
		if (clothFollowLocalIdx == null || clothFollowLocalIdx.Length == 0)
		{
			return;
		}
		float limitUnits = 0f;
		if (region.Bulk != null && region.Bulk.SoftMesh != null)
		{
			float num = MaxBodyDispUnits(region.Bulk.SoftMesh);
			if (num > 0f)
			{
				limitUnits = num * 1.05f;
			}
		}
		limitUnits = ClothBodyLimit(limitUnits, bodyApplier);
		if (parallel && WorthParallel(clothFollowLocalIdx.Length))
		{
			_jobApplier = clothApplier;
			_jobClothRegion = region;
			_jobOrig = clothOrig;
			_jobClothMaxDispUnits = limitUnits;
			_jobBodyApplier = bodyApplier;
			_jobChunkCount = TargetChunks(clothFollowLocalIdx.Length);
			EnsureReduceCapacity(_jobChunkCount);
			for (int i = 0; i < _jobChunkCount; i++)
			{
				_redMaxDisp[i] = 0f;
				_redApplied[i] = 0;
				_redTris[i] = 0;
				_redClothPeak[i] = 0f;
			}
			if (SbWorkers.Run(_bodyClothFollow, _jobChunkCount, out var error, out var hang))
			{
				for (int j = 0; j < _jobChunkCount; j++)
				{
					appliedCount += _redApplied[j];
					if (_redMaxDisp[j] > maxDispMm)
					{
						maxDispMm = _redMaxDisp[j];
					}
					clothApplier.ClothDispClampCountInWindow += _redTris[j];
					if (_redClothPeak[j] > clothApplier.ClothPeakDispBeforeClampMm)
					{
						clothApplier.ClothPeakDispBeforeClampMm = _redClothPeak[j];
					}
				}
				return;
			}
			if (!HandleBatchResult("garment follow", ok: false, error, hang) && hang)
			{
				return;
			}
		}
		int clampCount = 0;
		float clampPeakMm = 0f;
		ClothFollowRange(bodyApplier, clothApplier, region, clothOrig, limitUnits, 0, clothFollowLocalIdx.Length, ref appliedCount, ref maxDispMm, ref clampCount, ref clampPeakMm);
		clothApplier.ClothDispClampCountInWindow += clampCount;
		if (clampPeakMm > clothApplier.ClothPeakDispBeforeClampMm)
		{
			clothApplier.ClothPeakDispBeforeClampMm = clampPeakMm;
		}
	}

	private static void ClothFollowChunk(int c)
	{
		SbSkinRegion jobClothRegion = _jobClothRegion;
		SbWorkers.ChunkRange(jobClothRegion.ClothFollowLocalIdx.Length, _jobChunkCount, c, out var start, out var end);
		int appliedCount = 0;
		int clampCount = 0;
		float maxDispMm = 0f;
		float clampPeakMm = 0f;
		ClothFollowRange(_jobBodyApplier, _jobApplier, jobClothRegion, _jobOrig, _jobClothMaxDispUnits, start, end, ref appliedCount, ref maxDispMm, ref clampCount, ref clampPeakMm);
		_redApplied[c] = appliedCount;
		_redMaxDisp[c] = maxDispMm;
		_redTris[c] = clampCount;
		_redClothPeak[c] = clampPeakMm;
	}

	private static void ClothFollowRange(SbSkinApplier bodyApplier, SbSkinApplier clothApplier, SbSkinRegion region, SbOriginalMeshData clothOrig, float maxDispUnits, int start, int end, ref int appliedCount, ref float maxDispMm, ref int clampCount, ref float clampPeakMm, bool cachedInverse = true)
	{
		// Every garment region is proximity-bound (to the skin's own
		// triangles).
		if (region.ClothNbrStart == null || ClothRowsFollow(bodyApplier, clothApplier, region, clothOrig, maxDispUnits, start, end, ref appliedCount, ref maxDispMm, ref clampCount, ref clampPeakMm, cachedInverse))
		{
			return;
		}
		int[] clothFollowLocalIdx = region.ClothFollowLocalIdx;
		bool[] clothFollowSkip = region.ClothFollowSkip;
		int[] vertToLocalIdxArr = bodyApplier.VertToLocalIdxArr;
		Vector3[] lastDispWorldAtVert = bodyApplier.LastDispWorldAtVert;
		for (int i = start; i < end; i++)
		{
			if (clothFollowSkip != null && clothFollowSkip[i])
			{
				continue;
			}
			int num = clothFollowLocalIdx[i];
			int num2 = region.VertIdx[num];
			Vector3 sum = ClothField(region, i, vertToLocalIdxArr, lastDispWorldAtVert);
			float num4 = region.ClothFollowT[i];
			float over = 0f;
			if (region.ClothFollowGap0 != null)
			{
				num4 *= ClothGapFade(bodyApplier, region, clothOrig, i, num, num2, out over);
			}
			sum += ClothBoundDelta(region, i, bodyApplier, sum) * ClothRideKeep(over);
			Vector3[] clothPushRaw = region.ClothPushRaw;
			int[] clothPushRef = region.ClothPushRef;
			float[] clothPushW = region.ClothPushW;
			Vector3 zero = Vector3.zero;
			int j = region.ClothPushStart[i];
			for (int num3 = region.ClothPushStart[i + 1]; j < num3; j++)
			{
				zero += clothPushRaw[clothPushRef[j]] * clothPushW[j];
			}
			sum += zero * region.ClothCoverage[i];
			num4 *= ContactArmKeepOf(bodyApplier, region, i);
			Vector3 vector = sum * num4;
			if (region.ClothTightNormal != null)
			{
				vector = ClothTightFloor(region, i, num, vector, vertToLocalIdxArr, bodyApplier.ContactClothOn ? bodyApplier.ContactShownDisp : lastDispWorldAtVert);
			}
			if (maxDispUnits > 0f)
			{
				float magnitude = vector.magnitude;
				if (magnitude > maxDispUnits)
				{
					float num5 = SbUnits.LenToMm(magnitude);
					if (num5 > clampPeakMm)
					{
						clampPeakMm = num5;
					}
					clampCount++;
					vector *= maxDispUnits / magnitude;
				}
			}
			vector = ClothSkinFloor(bodyApplier, region, i, region.AskinCache[num].MultiplyPoint3x4(clothOrig.Vertices[num2]), vector, bodyApplier.ContactClothOn ? bodyApplier.ContactShownDisp : lastDispWorldAtVert);
			Vector3 vector2 = (cachedInverse ? MulVector3x3(ref region.AskinInvCache[num], vector) : InverseSkinVector(ref region.AskinCache[num], vector));
			clothApplier.WorkVerts[num2] = clothOrig.BaseVertices[num2] + vector2;
			if (num2 >= 0 && num2 < clothApplier.VertToLocalIdxArr.Length)
			{
				int num6 = clothApplier.VertToLocalIdxArr[num2];
				if (num6 >= 0)
				{
					clothApplier.LastDispWorldAtVert[num6] = vector;
				}
			}
			appliedCount++;
			float num7 = SbUnits.LenToMm(vector.magnitude);
			if (num7 > maxDispMm)
			{
				maxDispMm = num7;
			}
		}
	}

	private static void AccumBodyDisp(ref Vector3 sum, int bodyVert, float w, int[] bodyVertToLocal, Vector3[] bodyDisp)
	{
		if (bodyVert >= 0 && !(w <= 0f) && bodyVertToLocal != null && bodyVert < bodyVertToLocal.Length)
		{
			int num = bodyVertToLocal[bodyVert];
			if (num >= 0 && num < bodyDisp.Length)
			{
				sum += bodyDisp[num] * w;
			}
		}
	}

	private static Dictionary<long, List<int>> BuildSpatialHash(Vector3[] positions, float cellSize)
	{
		Dictionary<long, List<int>> dictionary = new Dictionary<long, List<int>>();
		for (int i = 0; i < positions.Length; i++)
		{
			long key = CellKey(Mathf.FloorToInt(positions[i].x / cellSize), Mathf.FloorToInt(positions[i].y / cellSize), Mathf.FloorToInt(positions[i].z / cellSize));
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<int>());
			}
			value.Add(i);
		}
		return dictionary;
	}

	private static long CellKey(int cx, int cy, int cz)
	{
		long num = (long)cx + 1048576L;
		long num2 = (long)cy + 1048576L;
		long num3 = (long)cz + 1048576L;
		return (num << 42) | (num2 << 21) | num3;
	}

	private static void FindNearest3Rings(Vector3 p, Vector3[] positions, Dictionary<long, List<int>> hash, float cell, int maxRing, out int n0, out int n1, out int n2)
	{
		n0 = -1;
		n1 = -1;
		n2 = -1;
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		int num4 = Mathf.FloorToInt(p.x / cell);
		int num5 = Mathf.FloorToInt(p.y / cell);
		int num6 = Mathf.FloorToInt(p.z / cell);
		for (int i = 0; i <= maxRing; i++)
		{
			for (int j = -i; j <= i; j++)
			{
				for (int k = -i; k <= i; k++)
				{
					for (int l = -i; l <= i; l++)
					{
						if (Math.Max(Math.Abs(j), Math.Max(Math.Abs(k), Math.Abs(l))) != i || !hash.TryGetValue(CellKey(num4 + j, num5 + k, num6 + l), out var value))
						{
							continue;
						}
						for (int m = 0; m < value.Count; m++)
						{
							int num7 = value[m];
							float sqrMagnitude = (positions[num7] - p).sqrMagnitude;
							if (sqrMagnitude < num)
							{
								n2 = n1;
								num3 = num2;
								n1 = n0;
								num2 = num;
								n0 = num7;
								num = sqrMagnitude;
							}
							else if (sqrMagnitude < num2)
							{
								n2 = n1;
								num3 = num2;
								n1 = num7;
								num2 = sqrMagnitude;
							}
							else if (sqrMagnitude < num3)
							{
								n2 = num7;
								num3 = sqrMagnitude;
							}
						}
					}
				}
			}
			float num8 = (float)i * cell;
			if (n2 >= 0 && num3 <= num8 * num8)
			{
				break;
			}
		}
	}

	private static void FindNearest3RingsCanon(Vector3 p, Vector3[] positions, Dictionary<long, List<int>> hash, float cell, int maxRing, Vector3[] canonPositions, Vector3 canonP, float cut, out int n0, out int n1, out int n2, out bool skipped)
	{
		n0 = -1;
		n1 = -1;
		n2 = -1;
		skipped = false;
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		int num4 = Mathf.FloorToInt(p.x / cell);
		int num5 = Mathf.FloorToInt(p.y / cell);
		int num6 = Mathf.FloorToInt(p.z / cell);
		for (int i = 0; i <= maxRing; i++)
		{
			for (int j = -i; j <= i; j++)
			{
				for (int k = -i; k <= i; k++)
				{
					for (int l = -i; l <= i; l++)
					{
						if (Math.Max(Math.Abs(j), Math.Max(Math.Abs(k), Math.Abs(l))) != i || !hash.TryGetValue(CellKey(num4 + j, num5 + k, num6 + l), out var value))
						{
							continue;
						}
						for (int m = 0; m < value.Count; m++)
						{
							int num7 = value[m];
							float sqrMagnitude = (positions[num7] - p).sqrMagnitude;
							if (sqrMagnitude < num3)
							{
								Vector3 vector = canonPositions[num7];
								if (!float.IsNaN(vector.x) && (vector - canonP).magnitude - Mathf.Sqrt(sqrMagnitude) >= cut)
								{
									skipped = true;
								}
								else if (sqrMagnitude < num)
								{
									n2 = n1;
									num3 = num2;
									n1 = n0;
									num2 = num;
									n0 = num7;
									num = sqrMagnitude;
								}
								else if (sqrMagnitude < num2)
								{
									n2 = n1;
									num3 = num2;
									n1 = num7;
									num2 = sqrMagnitude;
								}
								else
								{
									n2 = num7;
									num3 = sqrMagnitude;
								}
							}
						}
					}
				}
			}
			float num8 = (float)i * cell;
			if (n2 >= 0 && num3 <= num8 * num8)
			{
				break;
			}
		}
	}

	private static void ExtraRegionBone(SbBulk bulk, string name, ref bool matches)
	{
		if (bulk.RegionId == 2)
		{
			int arm = SbGame.ArmSegmentOf(bulk.GroupKey);
			if (arm != 0)
			{
				matches = SbGame.IsArmClothBone(name, bulk.IsLeft, arm);
			}
			else if (bulk.GroupKey == "Belly")
			{
				// A garment's belly: the part of it on the belly's own bones.
				matches = SbGame.IsBellyBone(name);
			}
			else
			{
				// The lower body's garments; the belly's bones belong to the
				// belly's region while that is on, as the skin does.
				matches = SbGame.IsLowerClothBone(name, bulk.IsLeft) && !(bulk.Owner != null && bulk.Owner.BellyOwnsSkin && SbGame.IsBellyBone(name));
			}
		}
	}

	/// <summary>A garment's points that belong to a sleeve - half or
	/// more of their skinning on the bones of an arm part that has its own
	/// mesh region on this body - or null. The breasts' and the butt's
	/// garment regions leave them to the arms' region (built after them),
	/// which sees the whole arm: the breasts' region (its reach takes in
	/// most of the upper sleeve) sees only the arm skin inside its box, and
	/// the upper arm would come through the sleeve where the box ends.</summary>
	private static bool[] ArmOwnedVerts(SbSkinApplier bodyAp, SbOriginalMeshData orig, out int count)
	{
		count = 0;
		if (bodyAp == null || orig == null || orig.Bones == null || orig.Weights == null)
		{
			return null;
		}
		HashSet<int> armBones = null;
		foreach (SbSkinRegion region in bodyAp.Regions)
		{
			if (!SpatialBodyRegion(region, 2))
			{
				continue;
			}
			HashSet<int> bones = FindRegionBoneIndices(region.Bulk, orig.Bones, out _);
			if (armBones == null)
			{
				armBones = bones;
			}
			else
			{
				armBones.UnionWith(bones);
			}
		}
		if (armBones == null || armBones.Count == 0)
		{
			return null;
		}
		BoneWeight[] weights = orig.Weights;
		bool[] owned = new bool[weights.Length];
		for (int i = 0; i < weights.Length; i++)
		{
			if (SumRegionWeight(weights[i], armBones) >= 0.5f)
			{
				owned[i] = true;
				count++;
			}
		}
		return (count > 0) ? owned : null;
	}

	internal static HashSet<int> FindRegionBoneIndices(SbBulk bulk, Transform[] bones, out List<string> names)
	{
		string text = (bulk.IsLeft ? "L" : "R");
		_ = bulk.IsMune;
		_ = "_s_" + text;
		HashSet<int> hashSet = new HashSet<int>();
		names = new List<string>();
		for (int i = 0; i < bones.Length; i++)
		{
			if (!(bones[i] == null))
			{
				string name = bones[i].name;
				bool matches = SbGame.IsRegionBone(name, bulk.IsMune, bulk.IsLeft);
				ExtraRegionBone(bulk, name, ref matches);
				if (matches)
				{
					hashSet.Add(i);
					names.Add(name);
				}
			}
		}
		return hashSet;
	}

	internal static List<int> SelectRegionVertices(BoneWeight[] weights, HashSet<int> regionBoneIdx)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < weights.Length; i++)
		{
			BoneWeight bw = weights[i];
			float num = SumRegionWeight(bw, regionBoneIdx);
			if (IsDominant(bw, regionBoneIdx) || num > 0.15f)
			{
				list.Add(i);
			}
		}
		return list;
	}

	private static float SumRegionWeight(BoneWeight bw, HashSet<int> regionIdx)
	{
		float num = 0f;
		if (regionIdx.Contains(bw.boneIndex0))
		{
			num += bw.weight0;
		}
		if (regionIdx.Contains(bw.boneIndex1))
		{
			num += bw.weight1;
		}
		if (regionIdx.Contains(bw.boneIndex2))
		{
			num += bw.weight2;
		}
		if (regionIdx.Contains(bw.boneIndex3))
		{
			num += bw.weight3;
		}
		return num;
	}

	private static bool IsDominant(BoneWeight bw, HashSet<int> regionIdx)
	{
		float num = bw.weight0;
		int item = bw.boneIndex0;
		if (bw.weight1 > num)
		{
			num = bw.weight1;
			item = bw.boneIndex1;
		}
		if (bw.weight2 > num)
		{
			num = bw.weight2;
			item = bw.boneIndex2;
		}
		if (bw.weight3 > num)
		{
			num = bw.weight3;
			item = bw.boneIndex3;
		}
		return regionIdx.Contains(item);
	}

	private static bool DominantBoneNameContains(BoneWeight bw, Transform[] bones, string substr)
	{
		float num = bw.weight0;
		int num2 = bw.boneIndex0;
		if (bw.weight1 > num)
		{
			num = bw.weight1;
			num2 = bw.boneIndex1;
		}
		if (bw.weight2 > num)
		{
			num = bw.weight2;
			num2 = bw.boneIndex2;
		}
		if (bw.weight3 > num)
		{
			num = bw.weight3;
			num2 = bw.boneIndex3;
		}
		if (num2 < 0 || num2 >= bones.Length || bones[num2] == null)
		{
			return false;
		}
		return bones[num2].name.IndexOf(substr, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static void AddUsedBone(HashSet<int> set, Transform[] bones, int bindCount, int idx, float w)
	{
		if (!(w <= 0f) && idx >= 0 && idx < bones.Length && idx < bindCount && !(bones[idx] == null))
		{
			set.Add(idx);
		}
	}

	private static void ExpandOneRing(int[] triangles, HashSet<int> verts)
	{
		if (triangles == null)
		{
			return;
		}
		List<int> list = new List<int>();
		for (int i = 0; i + 2 < triangles.Length; i += 3)
		{
			int item = triangles[i];
			int item2 = triangles[i + 1];
			int item3 = triangles[i + 2];
			if (verts.Contains(item) || verts.Contains(item2) || verts.Contains(item3))
			{
				if (!verts.Contains(item))
				{
					list.Add(item);
				}
				if (!verts.Contains(item2))
				{
					list.Add(item2);
				}
				if (!verts.Contains(item3))
				{
					list.Add(item3);
				}
			}
		}
		for (int j = 0; j < list.Count; j++)
		{
			verts.Add(list[j]);
		}
	}

	internal static void ReleaseRegionsForSmr(SkinnedMeshRenderer smr)
	{
		if ((object)smr != null)
		{
			JoinPipelinedJobs();
			ForgetClothSlot(smr);
			UnderReleased(smr);
			ClearJobRefs();
			SbSkinApplier value;
			if (smr == null)
			{
				_appliers.Remove(smr);
				SbSoft.ReleaseAllForSmr(smr);
			}
			else if (_appliers.TryGetValue(smr, out value))
			{
				_appliers.Remove(smr);
				SbSoft.RestoreOriginal(smr);
			}
		}
	}

	/// <summary>The body as the lower-body lattices see it. With the belly
	/// region on (bellyOwn), the belly's bones (SbGame.IsBellyBone) are left
	/// out: their skin belongs to the belly's lattice, and no vertex is moved
	/// by two lattices.</summary>
	internal static SbLowerMeshInput LowerInput(SbOriginalMeshData orig, bool bellyOwn = false)
	{
		int num = orig.Vertices.Length;
		int num2 = Math.Min(orig.Bones.Length, orig.Bindposes.Length);
		float lowerBindScale = LowerBindScale;
		SbLowerMeshInput sbLowerMeshInput = new SbLowerMeshInput
		{
			Vertices = new SbV3[num],
			Normals = new SbV3[num],
			BoneIndex = new int[num * 4],
			BoneWeight = new float[num * 4],
			BoneNames = new string[num2],
			BoneOrigin = new SbV3[num2],
			Triangles = orig.Triangles,
			LowerBones = new bool[num2]
		};
		for (int i = 0; i < num; i++)
		{
			Vector3 vector = orig.Vertices[i];
			sbLowerMeshInput.Vertices[i] = new SbV3(vector.x * lowerBindScale, vector.y * lowerBindScale, vector.z * lowerBindScale);
			Vector3 vector2 = (orig.HasNormals ? orig.Normals[i] : Vector3.up);
			sbLowerMeshInput.Normals[i] = new SbV3(vector2.x, vector2.y, vector2.z);
			BoneWeight boneWeight = orig.Weights[i];
			int num3 = i * 4;
			sbLowerMeshInput.BoneIndex[num3] = boneWeight.boneIndex0;
			sbLowerMeshInput.BoneIndex[num3 + 1] = boneWeight.boneIndex1;
			sbLowerMeshInput.BoneIndex[num3 + 2] = boneWeight.boneIndex2;
			sbLowerMeshInput.BoneIndex[num3 + 3] = boneWeight.boneIndex3;
			sbLowerMeshInput.BoneWeight[num3] = boneWeight.weight0;
			sbLowerMeshInput.BoneWeight[num3 + 1] = boneWeight.weight1;
			sbLowerMeshInput.BoneWeight[num3 + 2] = boneWeight.weight2;
			sbLowerMeshInput.BoneWeight[num3 + 3] = boneWeight.weight3;
			for (int j = num3; j < num3 + 4; j++)
			{
				if (sbLowerMeshInput.BoneIndex[j] < 0 || sbLowerMeshInput.BoneIndex[j] >= num2)
				{
					sbLowerMeshInput.BoneIndex[j] = 0;
					sbLowerMeshInput.BoneWeight[j] = 0f;
				}
			}
		}
		for (int k = 0; k < num2; k++)
		{
			sbLowerMeshInput.BoneNames[k] = ((orig.Bones[k] != null) ? orig.Bones[k].name : null);
			sbLowerMeshInput.LowerBones[k] = sbLowerMeshInput.BoneNames[k] != null && SbGame.IsLowerBodyBone(sbLowerMeshInput.BoneNames[k]) && !(bellyOwn && SbGame.IsBellyBone(sbLowerMeshInput.BoneNames[k]));
			Vector3 vector3 = orig.Bindposes[k].inverse.MultiplyPoint3x4(Vector3.zero);
			sbLowerMeshInput.BoneOrigin[k] = new SbV3(vector3.x * lowerBindScale, vector3.y * lowerBindScale, vector3.z * lowerBindScale);
		}
		return sbLowerMeshInput;
	}

	/// <summary>The lower-body input with a segment's bones marked
	/// instead of the hip / butt / thigh ones (arrays are shared, read-only).</summary>
	internal static SbLowerMeshInput SegmentInput(SbLowerMeshInput lower, int segment, bool left)
	{
		string side = (left ? "L" : "R");
		SbLowerMeshInput sbLowerMeshInput = new SbLowerMeshInput
		{
			Vertices = lower.Vertices,
			Normals = lower.Normals,
			BoneIndex = lower.BoneIndex,
			BoneWeight = lower.BoneWeight,
			BoneNames = lower.BoneNames,
			BoneOrigin = lower.BoneOrigin,
			Triangles = lower.Triangles,
			LowerBones = new bool[lower.BoneNames.Length]
		};
		for (int i = 0; i < sbLowerMeshInput.LowerBones.Length; i++)
		{
			sbLowerMeshInput.LowerBones[i] = lower.BoneNames[i] != null && SbGame.IsSegmentBone(segment, lower.BoneNames[i], side);
		}
		return sbLowerMeshInput;
	}

	internal static SbSkinRegion BuildLower(SbChara owner, SbOriginalMeshData orig, SbLowerMeshInput input, bool left, int segment = 0)
	{
		string text = (left ? "L" : "R");
		int num = -1;
		int num2 = -1;
		float kneeExtend = 1f;
		bool calf = segment != 0;
		// The belly is one ring, its bones have no side.
		string suffix = (SbGame.SegmentSided(segment) ? ("_" + text) : "");
		string segName = (calf ? SbGame.SegmentName(segment) : "Lower body");
		string label = (SbGame.SegmentSided(segment) ? (segName + " " + text) : segName);
		if (calf)
		{
			// Axis: the segment's first deform bone -> the far joint.
			string top = SbGame.SegmentTopBone(segment) + suffix;
			string[] ends = SbGame.SegmentEndBones(segment);
			for (int c = 0; c < ends.Length && num2 < 0; c++)
			{
				string want = ends[c] + suffix;
				for (int i = 0; i < orig.Bones.Length && i < orig.Bindposes.Length; i++)
				{
					if (orig.Bones[i] != null && orig.Bones[i].name == want)
					{
						num2 = i;
						break;
					}
				}
			}
			for (int i = 0; i < orig.Bones.Length && i < orig.Bindposes.Length; i++)
			{
				if (orig.Bones[i] == null)
				{
					continue;
				}
				if (orig.Bones[i].name == top)
				{
					num = i;
				}
				if (num2 < 0 && orig.Bones[i].name == SbGame.SegmentNextBone(segment) + suffix)
				{
					// No end bone in this mesh: continue the first -> second line.
					num2 = i;
					kneeExtend = 2.2f;
				}
			}
			if (num >= 0 && num2 >= 0)
			{
				SbMain.Log.LogInfo("[SoftBody] " + label + ": axis " + orig.Bones[num].name + " -> " + orig.Bones[num2].name + ((kneeExtend != 1f) ? (" x" + kneeExtend) : ""));
			}
		}
		else
		{
			for (int i = 0; i < orig.Bones.Length && i < orig.Bindposes.Length; i++)
			{
				Transform transform = orig.Bones[i];
				if (!(transform == null))
				{
					if (transform.name == SbGame.LowerHipBone(text))
					{
						num = i;
					}
					if (transform.name == SbGame.LowerKneeBone(text))
					{
						num2 = i;
					}
				}
			}
		}
		if (num < 0 || num2 < 0)
		{
			SbMain.Log.LogWarning("[SoftBody] " + label + " unavailable (bones)");
			return null;
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		SbLowerTissue sbLowerTissue;
		try
		{
			sbLowerTissue = new SbLowerTissue(input, left, orig.Bones[num].name, orig.Bones[num2].name, 13, 14, 2, segment, kneeExtend);
		}
		catch (Exception ex)
		{
			SbMain.Log.LogWarning("[SoftBody] Lower body model failed (" + text + "): " + ex.Message);
			return null;
		}
		int num3 = sbLowerTissue.SkinVertex.Length;
		if (num3 < 64)
		{
			SbMain.Log.LogWarning("[SoftBody] Lower body: too few skin vertices (" + text + ")");
			return null;
		}
		string buildLine = "[SoftBody] " + label + ": " + sbLowerTissue.N + " nodes, " + num3 + " skin vertices, built in " + stopwatch.Elapsed.TotalMilliseconds.ToString("F0") + " ms" + (calf ? "" : (", fold s " + sbLowerTissue.FoldS.ToString("F2") + ", crotch s " + sbLowerTissue.CrotchS.ToString("F2")));
		if (calf)
		{
			SbMain.Log.LogInfo(buildLine);
		}
		else
		{
			SbMain.LogDetail(buildLine);
		}
		SbBulk sbBulk = new SbBulk
		{
			Owner = owner,
			GroupKey = ((segment == SbGame.BellySegment) ? "Belly" : ((calf ? ("Seg" + segment + "_") : "Lower_") + text)),
			IsLeft = left,
			IsMune = false,
			SettingsOverride = (calf ? owner.SegmentActivity(segment) : owner.LowerActivity),
			DrivenBone = orig.Bones[num],
			Anchor = orig.Bones[num],
			HandlersReady = true,
			Built = true,
			AnatZSign = 1f
		};
		SbSkinRegion sbSkinRegion = new SbSkinRegion
		{
			Bulk = sbBulk,
			Smr = owner.BodySmr,
			VertIdx = (int[])sbLowerTissue.SkinVertex.Clone(),
			VertWeight = new BoneWeight[num3],
			VertToLocalIdx = new Dictionary<int, int>(num3),
			RestWorldPos = new Vector3[num3],
			RestWorldNormal = new Vector3[num3],
			RestBindPos = new Vector3[num3],
			RestBindNormal = new Vector3[num3],
			IsCoreRegionVertex = new bool[num3],
			RepBoneIdx = num,
			LowerTissue = sbLowerTissue
		};
		for (int j = 0; j < num3; j++)
		{
			int num4 = sbSkinRegion.VertIdx[j];
			sbSkinRegion.VertToLocalIdx[num4] = j;
			sbSkinRegion.VertWeight[j] = orig.Weights[num4];
			sbSkinRegion.RestBindPos[j] = orig.Vertices[num4];
			sbSkinRegion.RestBindNormal[j] = (orig.HasNormals ? orig.Normals[num4] : Vector3.up);
			sbSkinRegion.IsCoreRegionVertex[j] = true;
		}
		BuildBoneCaches(sbSkinRegion, orig);
		ComputePureSkinCache(sbSkinRegion, orig);
		Array.Copy(sbSkinRegion.PureSkinPosCache, sbSkinRegion.RestWorldPos, num3);
		Array.Copy(sbSkinRegion.PureSkinNormalCache, sbSkinRegion.RestWorldNormal, num3);
		Vector3 vector = orig.Bindposes[num].inverse.MultiplyPoint3x4(Vector3.zero);
		Vector3 vector2 = orig.Bindposes[num2].inverse.MultiplyPoint3x4(Vector3.zero);
		Vector3 normalized = (vector2 - vector).normalized;
		Matrix4x4 bindToWorldRest = orig.Bones[num].localToWorldMatrix * orig.Bindposes[num];
		Vector3 normalized2 = bindToWorldRest.MultiplyVector(-normalized).normalized;
		Vector3 normalized3 = Vector3.ProjectOnPlane(bindToWorldRest.MultiplyVector(Vector3.forward), normalized2).normalized;
		Vector3 normalized4 = Vector3.Cross(normalized2, normalized3).normalized;
		normalized3 = Vector3.Cross(normalized4, normalized2).normalized;
		Quaternion quaternion = Quaternion.Inverse(sbBulk.DrivenBone.rotation);
		sbBulk.MorphAxisXLocal = quaternion * normalized4;
		sbBulk.MorphAxisYLocal = quaternion * normalized2;
		sbBulk.MorphAxisZLocal = quaternion * normalized3;
		sbBulk.AnatomicalLengthM = SbUnits.LenToM(bindToWorldRest.MultiplyVector(vector2 - vector).magnitude);
		sbBulk.BindToWorldRest = bindToWorldRest;
		sbSkinRegion.BindToWorldRest = bindToWorldRest;
		SbSoftMesh sbSoftMesh = (sbSkinRegion.Mesh = (sbBulk.SoftMesh = new SbSoftMesh
		{
			Bulk = sbBulk,
			IsLeft = left,
			Active = true
		}));
		int num5 = Math.Min(96, num3);
		SbShell sbShell = new SbShell
		{
			Region = sbSkinRegion,
			Mesh = sbSoftMesh,
			GroupKey = sbBulk.GroupKey,
			Count = num5,
			BoundVertexCount = num3,
			RingCount = 4,
			NeedsReset = true
		};
		sbSkinRegion.Shell = (sbSoftMesh.Shell = sbShell);
		SbShellBuilder.AllocateGeometry(sbShell, num5);
		sbShell.MorphD = new Vector3[num5];
		sbShell.PActive = new bool[num5];
		sbShell.PActiveScratch = new bool[num5];
		sbShell.NbrStart = new int[num5 + 1];
		sbShell.NbrList = new int[0];
		sbShell.ShellTri = new int[0];
		for (int k = 0; k < num5; k++)
		{
			int num6 = k * num3 / num5;
			sbShell.B0[k] = (sbShell.B1[k] = (sbShell.B2[k] = num6));
			sbShell.W0[k] = 1f;
			sbShell.PBindPos[k] = sbSkinRegion.RestBindPos[num6];
		}
		for (int l = 0; l < num3; l++)
		{
			sbShell.VtxP0[l] = (sbShell.VtxP1[l] = (sbShell.VtxP2[l] = Math.Min(num5 - 1, l * num5 / num3)));
			sbShell.VtxW0[l] = 1f;
		}
		sbSkinRegion.BoundVertexCount = num3;
		_pendingBuilds.Add(new SbPendingBuild
		{
			Owner = owner,
			Region = sbSkinRegion,
			Bulk = sbBulk,
			Orig = orig
		});
		return sbSkinRegion;
	}

	private static void BindSkinUnder(SbSkinRegion region, int[] v2l, int[] bt, Vector3[] bodyPos, List<int> boxVerts, Vector3[] boxPos, int[] triStart, int[] triOf, int[] bodyTri, Vector3[] bodyBary, float sign, Vector3[] clothPos, Vector3[] clothVerts, int[] clothTris, List<float> tight, List<int> local, List<int> localCand, Vector3[] bodyBind)
	{
		region.SkinUnderBody = null;
		if (clothTris == null || clothVerts == null || v2l == null)
		{
			return;
		}
		int count = local.Count;
		int[] array = new int[clothPos.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = -1;
		}
		for (int j = 0; j < count; j++)
		{
			array[local[j]] = j;
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		Dictionary<Vector3, int> dictionary = new Dictionary<Vector3, int>(clothVerts.Length, ExactPosition.Instance);
		int[] rep = new int[clothVerts.Length];
		for (int k = 0; k < clothVerts.Length; k++)
		{
			if (!dictionary.TryGetValue(clothVerts[k], out var value))
			{
				value = dictionary.Count;
				dictionary[clothVerts[k]] = value;
			}
			rep[k] = value;
		}
		Dictionary<long, int> edgeUse = new Dictionary<long, int>(3 * clothTris.Length / 2, MixedKey.Instance);
		for (int l = 0; l + 2 < clothTris.Length; l += 3)
		{
			for (int m = 0; m < 3; m++)
			{
				long key = EdgeKey(rep[clothTris[l + m]], rep[clothTris[l + (m + 1) % 3]]);
				edgeUse.TryGetValue(key, out var value2);
				edgeUse[key] = value2 + 1;
			}
		}
		double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
		HashSet<int> edgeVert = new HashSet<int>();
		foreach (KeyValuePair<long, int> item in edgeUse)
		{
			if (item.Value == 1)
			{
				edgeVert.Add((int)(item.Key >> 32));
				edgeVert.Add((int)(item.Key & 0xFFFFFFFFu));
			}
		}
		List<int> list = new List<int>();
		for (int n = 0; n + 2 < clothTris.Length; n += 3)
		{
			int num = clothTris[n];
			int num2 = clothTris[n + 1];
			int num3 = clothTris[n + 2];
			if (num >= array.Length || num2 >= array.Length || num3 >= array.Length)
			{
				continue;
			}
			int num4 = array[num];
			int num5 = array[num2];
			int num6 = array[num3];
			if (num4 < 0 || num5 < 0 || num6 < 0 || !(tight[num4] > 0f) || !(tight[num5] > 0f) || !(tight[num6] > 0f))
			{
				continue;
			}
			Vector3 rhs = BodyNormalUnder(localCand[num4], bodyTri, bt, bodyPos) + BodyNormalUnder(localCand[num5], bodyTri, bt, bodyPos) + BodyNormalUnder(localCand[num6], bodyTri, bt, bodyPos);
			rhs *= sign;
			Vector3 lhs = Vector3.Cross(clothPos[num2] - clothPos[num], clothPos[num3] - clothPos[num]);
			float magnitude = lhs.magnitude;
			float magnitude2 = rhs.magnitude;
			if (magnitude < 1E-12f || magnitude2 < 1E-12f)
			{
				continue;
			}
			float num7 = Vector3.Dot(lhs, rhs) / (magnitude * magnitude2);
			if (!(Mathf.Abs(num7) < 0.5f))
			{
				if (num7 < 0f)
				{
					int num8 = num2;
					num2 = num3;
					num3 = num8;
				}
				list.Add(num);
				list.Add(num2);
				list.Add(num3);
			}
		}
		int num9 = list.Count / 3;
		double totalMilliseconds2 = stopwatch.Elapsed.TotalMilliseconds;
		if (num9 == 0)
		{
			SkinUnderPhases = "weld+edges=" + totalMilliseconds.ToString("F0") + " tris=" + (totalMilliseconds2 - totalMilliseconds).ToString("F0") + " none";
			return;
		}
		int[] array2 = new int[count];
		for (int num10 = 0; num10 < count; num10++)
		{
			array2[num10] = -1;
		}
		List<int> corners = new List<int>();
		int[] triC = new int[list.Count];
		for (int num11 = 0; num11 < list.Count; num11++)
		{
			int num12 = array[list[num11]];
			if (array2[num12] < 0)
			{
				array2[num12] = corners.Count;
				corners.Add(num12);
			}
			triC[num11] = array2[num12];
		}
		int count2 = corners.Count;
		Vector3[] cornerPos = new Vector3[count2];
		// The skin point each corner is bound to, in the bind pose (BodyBind).
		Vector3[] cornerSkin = ((bodyBind != null) ? new Vector3[count2] : null);
		for (int num13 = 0; num13 < count2; num13++)
		{
			cornerPos[num13] = clothPos[local[corners[num13]]];
			if (cornerSkin != null)
			{
				int num51 = localCand[corners[num13]];
				int num52 = bodyTri[num51];
				Vector3 vector14 = bodyBary[num51];
				cornerSkin[num13] = ((num52 >= 0) ? (bodyBind[bt[num52]] * vector14.x + bodyBind[bt[num52 + 1]] * vector14.y + bodyBind[bt[num52 + 2]] * vector14.z) : new Vector3(float.NaN, 0f, 0f));
			}
		}
		float patchReach = SbUnits.Len(SkinUnderPatchM);
		float patchSlack = SbUnits.Len(ClothRideNearM);
		int[] array3 = new int[count2 + 1];
		for (int num14 = 0; num14 < triC.Length; num14++)
		{
			array3[triC[num14] + 1]++;
		}
		for (int num15 = 0; num15 < count2; num15++)
		{
			array3[num15 + 1] += array3[num15];
		}
		int[] array4 = new int[array3[count2]];
		int[] array5 = (int[])array3.Clone();
		for (int num16 = 0; num16 < triC.Length; num16++)
		{
			array4[array5[triC[num16]]++] = num16 / 3;
		}
		float gap = SbUnits.Len(0.01f);
		float keepMax = SbUnits.Len(0.0002f);
		float cell = gap;
		Dictionary<long, List<int>> triCells = new Dictionary<long, List<int>>();
		float[] triBox = new float[6 * num9];
		Vector3 lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 hi = -lo;
		for (int num17 = 0; num17 < num9; num17++)
		{
			Vector3 lhs2 = cornerPos[triC[3 * num17]];
			Vector3 lhs3 = cornerPos[triC[3 * num17 + 1]];
			Vector3 rhs2 = cornerPos[triC[3 * num17 + 2]];
			Vector3 rhs3 = Vector3.Min(lhs2, Vector3.Min(lhs3, rhs2)) - Vector3.one * gap;
			Vector3 rhs4 = Vector3.Max(lhs2, Vector3.Max(lhs3, rhs2)) + Vector3.one * gap;
			triBox[6 * num17] = rhs3.x;
			triBox[6 * num17 + 1] = rhs3.y;
			triBox[6 * num17 + 2] = rhs3.z;
			triBox[6 * num17 + 3] = rhs4.x;
			triBox[6 * num17 + 4] = rhs4.y;
			triBox[6 * num17 + 5] = rhs4.z;
			lo = Vector3.Min(lo, rhs3);
			hi = Vector3.Max(hi, rhs4);
			int num18 = Mathf.FloorToInt(rhs3.x / cell);
			int num19 = Mathf.FloorToInt(rhs3.y / cell);
			int num20 = Mathf.FloorToInt(rhs3.z / cell);
			int num21 = Mathf.FloorToInt(rhs4.x / cell);
			int num22 = Mathf.FloorToInt(rhs4.y / cell);
			int num23 = Mathf.FloorToInt(rhs4.z / cell);
			for (int num24 = num18; num24 <= num21; num24++)
			{
				for (int num25 = num19; num25 <= num22; num25++)
				{
					for (int num26 = num20; num26 <= num23; num26++)
					{
						long key2 = CellKey(num24, num25, num26);
						if (!triCells.TryGetValue(key2, out var value3))
						{
							value3 = new List<int>();
							triCells[key2] = value3;
						}
						value3.Add(num17);
					}
				}
			}
		}
		double totalMilliseconds3 = stopwatch.Elapsed.TotalMilliseconds;
		int nb3 = boxVerts.Count;
		int chunks = Mathf.Max(1, Mathf.Min(SbWorkers.ParallelWidth * 4, nb3 / 256));
		List<int>[] outBody = new List<int>[chunks];
		List<float>[] outKeep = new List<float>[chunks];
		List<int>[] outTri = new List<int>[chunks];
		List<int>[] outOther = new List<int>[chunks];
		RunBuildChunks(delegate(int chunk)
		{
			List<int> list7 = new List<int>();
			List<float> list8 = new List<float>();
			List<int> list9 = new List<int>();
			List<int> other = new List<int>();
			int num37 = (int)((long)nb3 * (long)chunk / chunks);
			for (int num38 = (int)((long)nb3 * (long)(chunk + 1) / chunks); num37 < num38; num37++)
			{
				int num39 = boxVerts[num37];
				if (num39 < v2l.Length && v2l[num39] >= 0)
				{
					Vector3 vector2 = boxPos[num37];
					if (Inside(vector2, lo, hi) && triCells.TryGetValue(CellKey(Mathf.FloorToInt(vector2.x / cell), Mathf.FloorToInt(vector2.y / cell), Mathf.FloorToInt(vector2.z / cell)), out var value5))
					{
						float num40 = float.MaxValue;
						int num41 = -1;
						Vector3 bary = Vector3.zero;
						// A garment triangle holds the skin its corners are bound to.
						// Where the limbs press together the nearest triangle can lie
						// on the other limb - the other thigh's stocking - and a point
						// held there is dragged after the other limb's flesh. The bind
						// pose tells them apart, the limbs apart in it: the skin points
						// the corners are bound to lie around this point there
						// (SkinUnderPatchM), and no triangle in reach has them clearly
						// nearer (ClothRideNearM).
						float otherSkin = float.MaxValue;
						float patchBest = float.MaxValue;
						if (cornerSkin != null)
						{
							for (int num49 = 0; num49 < value5.Count; num49++)
							{
								int num50 = value5[num49];
								int num53 = 6 * num50;
								if (!(vector2.x < triBox[num53]) && !(vector2.y < triBox[num53 + 1]) && !(vector2.z < triBox[num53 + 2]) && !(vector2.x > triBox[num53 + 3]) && !(vector2.y > triBox[num53 + 4]) && !(vector2.z > triBox[num53 + 5]) && !(ClosestOnTriangle(vector2, cornerPos[triC[3 * num50]], cornerPos[triC[3 * num50 + 1]], cornerPos[triC[3 * num50 + 2]], out var _) > gap))
								{
									Vector3 vector15 = cornerSkin[triC[3 * num50]];
									Vector3 vector16 = cornerSkin[triC[3 * num50 + 1]];
									Vector3 vector17 = cornerSkin[triC[3 * num50 + 2]];
									if (!float.IsNaN(vector15.x) && !float.IsNaN(vector16.x) && !float.IsNaN(vector17.x))
									{
										patchBest = Mathf.Min(patchBest, ClosestOnTriangle(bodyBind[num39], vector15, vector16, vector17, out var _));
									}
								}
							}
						}
						float patchMax = Mathf.Min(patchReach, patchBest + patchSlack);
						for (int num42 = 0; num42 < value5.Count; num42++)
						{
							int num43 = value5[num42];
							int num44 = 6 * num43;
							if (!(vector2.x < triBox[num44]) && !(vector2.y < triBox[num44 + 1]) && !(vector2.z < triBox[num44 + 2]) && !(vector2.x > triBox[num44 + 3]) && !(vector2.y > triBox[num44 + 4]) && !(vector2.z > triBox[num44 + 5]))
							{
								Vector3 vector8 = cornerPos[triC[3 * num43]];
								Vector3 vector9 = cornerPos[triC[3 * num43 + 1]];
								Vector3 vector10 = cornerPos[triC[3 * num43 + 2]];
								Vector3 bary2;
								float num45 = ClosestOnTriangle(vector2, vector8, vector9, vector10, out bary2);
								if (cornerSkin != null)
								{
									Vector3 vector11 = cornerSkin[triC[3 * num43]];
									Vector3 vector12 = cornerSkin[triC[3 * num43 + 1]];
									Vector3 vector13 = cornerSkin[triC[3 * num43 + 2]];
									if (!float.IsNaN(vector11.x) && !float.IsNaN(vector12.x) && !float.IsNaN(vector13.x) && ClosestOnTriangle(bodyBind[num39], vector11, vector12, vector13, out var _) > patchMax)
									{
										otherSkin = Mathf.Min(otherSkin, num45);
										continue;
									}
								}
								if (num45 < num40)
								{
									num40 = num45;
									num41 = num43;
									bary = bary2;
								}
							}
						}
						if (otherSkin < num40 && !(otherSkin > gap))
						{
							other.Add(num39);
						}
						if (num41 >= 0 && !(num40 > gap))
						{
							int num46 = triC[3 * num41];
							int num47 = triC[3 * num41 + 1];
							int num48 = triC[3 * num41 + 2];
							Vector3 vector3 = cornerPos[num46];
							Vector3 vector4 = cornerPos[num47];
							Vector3 vector5 = cornerPos[num48];
							int ra = rep[local[corners[num46]]];
							int rb = rep[local[corners[num47]]];
							int rc = rep[local[corners[num48]]];
							if (!OnGarmentEdge(bary, ra, rb, rc, edgeUse, edgeVert))
							{
								Vector3 rhs5 = Vector3.Cross(vector4 - vector3, vector5 - vector3);
								Vector3 vector6 = vector3 * bary.x + vector4 * bary.y + vector5 * bary.z;
								if (Vector3.Dot(vector2 - vector6, rhs5) < 0f)
								{
									list7.Add(num39);
									list8.Add(Mathf.Min(keepMax, num40));
									list9.Add(num41);
								}
							}
						}
					}
				}
			}
			outBody[chunk] = list7;
			outKeep[chunk] = list8;
			outTri[chunk] = list9;
			outOther[chunk] = other;
		}, chunks);
		double totalMilliseconds4 = stopwatch.Elapsed.TotalMilliseconds;
		if (WorkerHangFatal)
		{
			return;
		}
		List<int> list2 = new List<int>();
		List<float> list3 = new List<float>();
		List<int> list4 = new List<int>();
		// Skin points whose nearest garment triangle lies on other skin
		// (the build line names the first of them).
		StringBuilder otherSkinNote = new StringBuilder();
		int otherSkinCount = 0;
		for (int num27 = 0; num27 < chunks; num27++)
		{
			list2.AddRange(outBody[num27]);
			list3.AddRange(outKeep[num27]);
			list4.AddRange(outTri[num27]);
			foreach (int item3 in outOther[num27])
			{
				if (otherSkinCount++ < 24)
				{
					otherSkinNote.Append(' ').Append(item3);
				}
			}
		}
		if (list2.Count == 0)
		{
			SkinUnderPhases = "none held, nearest triangle on other skin=" + otherSkinCount + otherSkinNote;
			return;
		}
		Dictionary<long, List<int>> dictionary2 = new Dictionary<long, List<int>>(MixedKey.Instance);
		Vector3[] array6 = new Vector3[num9];
		for (int num28 = 0; num28 < num9; num28++)
		{
			Vector3 vector = cornerPos[triC[3 * num28]];
			array6[num28] = Vector3.Cross(cornerPos[triC[3 * num28 + 1]] - vector, cornerPos[triC[3 * num28 + 2]] - vector).normalized;
			for (int num29 = 0; num29 < 3; num29++)
			{
				long key3 = EdgeKey(rep[local[corners[triC[3 * num28 + (num29 + 1) % 3]]]], rep[local[corners[triC[3 * num28 + (num29 + 2) % 3]]]]);
				if (!dictionary2.TryGetValue(key3, out var value4))
				{
					value4 = (dictionary2[key3] = new List<int>(2));
				}
				value4.Add(num28);
			}
		}
		int[] array7 = new int[3 * num9];
		for (int num30 = 0; num30 < num9; num30++)
		{
			for (int num31 = 0; num31 < 3; num31++)
			{
				List<int> list6 = dictionary2[EdgeKey(rep[local[corners[triC[3 * num30 + (num31 + 1) % 3]]]], rep[local[corners[triC[3 * num30 + (num31 + 2) % 3]]]])];
				int num32 = -1;
				float num33 = 0f;
				foreach (int item2 in list6)
				{
					if (item2 != num30)
					{
						float num34 = Vector3.Dot(array6[num30], array6[item2]);
						if (num34 > num33)
						{
							num33 = num34;
							num32 = item2;
						}
					}
				}
				array7[3 * num30 + num31] = num32;
			}
		}
		int[] array8 = new int[count2];
		for (int num35 = 0; num35 < count2; num35++)
		{
			array8[num35] = corners[num35];
		}
		region.SkinUnderTri = triC;
		region.SkinUnderNbr = array7;
		region.SkinUnderCornerStart = array3;
		region.SkinUnderCornerTri = array4;
		region.SkinUnderCloth = array8;
		region.SkinUnderPure = new Vector3[count2];
		region.SkinUnderShown = new Vector3[count2];
		region.SkinUnderPlane = new float[num9 * 17];
		region.SkinUnderBody = list2.ToArray();
		region.SkinUnderKeep = list3.ToArray();
		region.SkinUnderCur = list4.ToArray();
		region.SkinUnderWasAt = new int[region.SkinUnderBody.Length];
		for (int num36 = 0; num36 < region.SkinUnderWasAt.Length; num36++)
		{
			region.SkinUnderWasAt[num36] = int.MinValue;
		}
		region.SkinUnderWasTri = new int[region.SkinUnderBody.Length];
		region.SkinUnderWasMask = new int[region.SkinUnderBody.Length];
		region.SkinUnderCall = (region.SkinUnderPrevCall = int.MinValue);
		SkinUnderPhases = "weld+edges=" + totalMilliseconds.ToString("F0") + " tris=" + (totalMilliseconds2 - totalMilliseconds).ToString("F0") + " grid=" + (totalMilliseconds3 - totalMilliseconds2).ToString("F0") + " bind=" + (totalMilliseconds4 - totalMilliseconds3).ToString("F0") + " nbr=" + (stopwatch.Elapsed.TotalMilliseconds - totalMilliseconds4).ToString("F0") + " (" + num9 + " tight triangles) nearest triangle on other skin=" + otherSkinCount + otherSkinNote;
	}

	private static void BuildClothTightNormals(SbSkinRegion region, List<float> tight, List<int> localCand, int[] bodyTri, int[] bt, Vector3[] bodyPos, float sign)
	{
		int count = tight.Count;
		Vector3[] array = new Vector3[count];
		bool flag = false;
		for (int i = 0; i < count; i++)
		{
			if (!(tight[i] > 0f))
			{
				continue;
			}
			Vector3 v = BodyNormalUnder(localCand[i], bodyTri, bt, bodyPos) * sign;
			if (!(v.sqrMagnitude < 1E-24f))
			{
				Vector3 vector = InverseSkinVector(ref region.AskinCache[i], v);
				float magnitude = vector.magnitude;
				if (!(magnitude < 1E-12f))
				{
					array[i] = vector / magnitude;
					flag = true;
				}
			}
		}
		region.ClothTightNormal = (flag ? array : null);
	}

	// The cloth floor's settings are the Clothes page's "Through the body"
	// sliders (SbMain.ApplyClothFit); the values here are their standard.

	/// <summary>Gap a garment keeps above the skin under it, as a share of
	/// its gap in the current pose without flesh motion.</summary>
	internal static float ClothFloorKeep = 0.9f;

	/// <summary>Garment points farther than this from the skin (a skirt's
	/// hem, a loose coat) hang free: no floor.</summary>
	internal static float ClothFloorBandM = 0.03f;

	/// <summary>Garment points that sit up to this deep inside the
	/// skin in the game's own pose (pantyhose hugging the leg, a tight
	/// waistband) are held too - no deeper than they sit there.</summary>
	internal static float ClothFloorInsideM = 0.01f;

	/// <summary>While the skin comes out towards a garment - its outward
	/// motion less the garment's own - the garment keeps this share of that
	/// as extra room, up to ClothFloorClearM: a garment that follows by the
	/// body field is behind its skin and measures its gap from a triangle it
	/// slid off, wrong by up to about a millimetre on a curved part. A
	/// garment on its own skin (ClothBoundShare 1) moves with it and gets no
	/// room: measured by the skin's whole motion, the room would lift the
	/// points over every facet that faces the motion - on a breast pushed
	/// aside, the nipple's steep ones - into a relief of the facets. The
	/// skin held under a garment (SkinUnderPullRange) keeps the same room, by
	/// what the garment over it misses of its motion.</summary>
	internal static float ClothFloorClearShare = 0.05f;

	internal static float ClothFloorClearM = 0.002f;

	/// <summary>Extra gap (m) a garment keeps above the skin while the
	/// flesh moves under it. It fades in over the skin's first
	/// ClothOffsetRampM of motion, so a still body keeps the game's exact
	/// fit and the garment never jumps when the flesh starts to move.</summary>
	internal static float ClothOffsetM;

	internal const float ClothOffsetRampM = 0.003f;

	/// <summary>Diagnostics: what the cloth floor did while
	/// FloorStatOn (a few seconds after a build; SbChara logs it with the
	/// "8 s after the build" line). Counted without locks from the worker
	/// threads - approximate on purpose. 0 pushed out, 1 already clear,
	/// 2 of the pushed: inside the skin in the game's pose, 3 skipped: a
	/// corner outside the simulated parts, 4 skipped: flat triangle,
	/// 5 skipped: beyond reach (far above or deep inside).</summary>
	internal static readonly int[] FloorStat = new int[6];

	internal static bool FloorStatOn;

	private static void FloorCount(int k)
	{
		if (FloorStatOn)
		{
			FloorStat[k]++;
		}
	}

	/// <summary>
	/// The cloth floor: every garment point within
	/// ClothFloorBandM above the skin, or up to ClothFloorInsideM inside it,
	/// keeps its place against the skin triangle it is bound to after the
	/// flesh moved: at least ClothFloorKeep of its gap in this pose (the
	/// game's own skinning) - a point inside the skin no deeper than it sits
	/// there - plus room that grows with how far the skin comes out towards
	/// the garment (ClothFloorClearShare, up to ClothFloorClearM) and the Offset
	/// (ClothOffsetM, faded in with the motion). It is the LAST step of
	/// the follow - no follow share, gap fade or clamp comes after it - and it
	/// holds at any amplitude. Layers stay in order by themselves: each keeps
	/// its own place against the same skin, so tights stay under shorts.
	/// Only ever pushes outward; a triangle the motion flipped is left alone.
	/// </summary>
	private static Vector3 ClothSkinFloor(SbSkinApplier body, SbSkinRegion region, int j, Vector3 clothPure, Vector3 disp, Vector3[] bodyDisp)
	{
		int[] v0 = region.ClothFollowBodyVert0;
		if (v0 == null || bodyDisp == null || region.ClothFollowW0 == null)
		{
			return disp;
		}
		if (!PureAndDisp(body, v0[j], bodyDisp, out var a0, out var da) || !PureAndDisp(body, region.ClothFollowBodyVert1[j], bodyDisp, out var b0, out var db) || !PureAndDisp(body, region.ClothFollowBodyVert2[j], bodyDisp, out var c0, out var dc))
		{
			FloorCount(3);
			return disp;
		}
		float still = SbUnits.Len(5E-05f);
		still *= still;
		if (da.sqrMagnitude < still && db.sqrMagnitude < still && dc.sqrMagnitude < still)
		{
			return disp;
		}
		float w0 = region.ClothFollowW0[j];
		float w1 = region.ClothFollowW1[j];
		float w2 = region.ClothFollowW2[j];
		float ws = w0 + w1 + w2;
		if (!(ws > 1E-06f))
		{
			return disp;
		}
		w0 /= ws;
		w1 /= ws;
		w2 /= ws;
		Vector3 e1 = b0 - a0;
		Vector3 e2 = c0 - a0;
		Vector3 n0 = Vector3.Cross(e1, e2);
		float m0 = n0.magnitude;
		// Three points nearly in a line have no plane to measure from.
		if (m0 < 1E-12f || m0 < 0.1f * e1.magnitude * e2.magnitude)
		{
			FloorCount(4);
			return disp;
		}
		float h0 = Vector3.Dot(clothPure - (a0 * w0 + b0 * w1 + c0 * w2), n0) / m0;
		// Outside: the bound triangle's side, or - when the binding has no
		// side stored - the side the garment is on in this pose.
		float s = (region.ClothFollowS0 != null) ? region.ClothFollowNSign : ((h0 >= 0f) ? 1f : (-1f));
		float gap0 = h0 * s;
		if (float.IsNaN(gap0) || gap0 > SbUnits.Len(ClothFloorBandM) || gap0 < 0f - SbUnits.Len(ClothFloorInsideM))
		{
			FloorCount(5);
			return disp;
		}
		Vector3 a = a0 + da;
		Vector3 b = b0 + db;
		Vector3 c = c0 + dc;
		Vector3 n = Vector3.Cross(b - a, c - a);
		float m = n.magnitude;
		if (m < 1E-12f || Vector3.Dot(n, n0) <= 0f)
		{
			FloorCount(4);
			return disp;
		}
		float gap = Vector3.Dot(clothPure + disp - (a * w0 + b * w1 + c * w2), n) * s / m;
		float outward = Vector3.Dot(da * w0 + db * w1 + dc * w2 - disp, n) * s / m;
		float clear = (outward > 0f) ? Mathf.Min(SbUnits.Len(ClothFloorClearM), outward * ClothFloorClearShare) : 0f;
		if (ClothOffsetM > 0f)
		{
			float moved = Mathf.Clamp01((da * w0 + db * w1 + dc * w2).magnitude / SbUnits.Len(ClothOffsetRampM));
			clear += SbUnits.Len(ClothOffsetM) * moved * moved * (3f - 2f * moved);
		}
		// The hold eases off over the outer third of the band, down to "not
		// through the skin" at its edge: no step in the cloth along the line
		// where the band ends.
		float band = SbUnits.Len(ClothFloorBandM);
		float hold = 1f;
		if (gap0 > band * (2f / 3f))
		{
			float ht = Mathf.Clamp01((band - gap0) / (band * (1f / 3f)));
			hold = ht * ht * (3f - 2f * ht);
		}
		float floor = ((gap0 > 0f) ? (gap0 * ClothFloorKeep * hold) : gap0) + clear * hold;
		if (!(gap < floor) || float.IsNaN(gap))
		{
			FloorCount(1);
			return disp;
		}
		FloorCount(0);
		if (gap0 <= 0f)
		{
			FloorCount(2);
		}
		return disp + n * (s * (floor - gap) / m);
	}

	/// <summary>A body vertex's skinned position without flesh motion this
	/// frame, and the motion shown on it.</summary>
	private static bool PureAndDisp(SbSkinApplier body, int v, Vector3[] bodyDisp, out Vector3 pure, out Vector3 displacement)
	{
		pure = Vector3.zero;
		displacement = Vector3.zero;
		int[] v2l = body.VertToLocalIdxArr;
		if (v < 0 || v2l == null || v >= v2l.Length)
		{
			return false;
		}
		int local = v2l[v];
		if (local < 0 || local >= bodyDisp.Length || body.AskinRegionOfVert == null || local >= body.AskinRegionOfVert.Length)
		{
			return false;
		}
		int r = body.AskinRegionOfVert[local];
		int l = body.AskinLocalOfVert[local];
		if (r < 0 || r >= body.Regions.Count || l < 0)
		{
			return false;
		}
		Vector3[] cache = body.Regions[r].PureSkinPosCache;
		if (cache == null || l >= cache.Length)
		{
			return false;
		}
		pure = cache[l];
		displacement = bodyDisp[local];
		return true;
	}

	private static Vector3 ClothTightFloor(SbSkinRegion region, int j, int li, Vector3 disp, int[] bodyVertToLocal, Vector3[] bodyDisp)
	{
		Vector3 v = region.ClothTightNormal[j];
		if (v.x == 0f && v.y == 0f && v.z == 0f)
		{
			return disp;
		}
		Vector3 sum = Vector3.zero;
		AccumBodyDisp(ref sum, region.ClothFollowBodyVert0[j], region.ClothFollowW0[j], bodyVertToLocal, bodyDisp);
		AccumBodyDisp(ref sum, region.ClothFollowBodyVert1[j], region.ClothFollowW1[j], bodyVertToLocal, bodyDisp);
		AccumBodyDisp(ref sum, region.ClothFollowBodyVert2[j], region.ClothFollowW2[j], bodyVertToLocal, bodyDisp);
		float magnitude = sum.magnitude;
		float num = SbUnits.Len(0.002f);
		float num2 = SbUnits.Len(0.006f);
		float num3 = 1f;
		if (magnitude >= num2)
		{
			return disp;
		}
		if (magnitude > num)
		{
			float num4 = (magnitude - num) / (num2 - num);
			num3 = 1f - num4 * num4 * (3f - 2f * num4);
		}
		Vector3 rhs = region.AskinCache[li].MultiplyVector(v);
		float magnitude2 = rhs.magnitude;
		if (magnitude2 < 1E-12f)
		{
			return disp;
		}
		float num5 = Vector3.Dot(disp - sum, rhs) / magnitude2;
		if (!(num5 < 0f))
		{
			return disp;
		}
		float num6 = (0f - num5) * num3 * region.ClothTight[j] / magnitude2;
		return new Vector3(disp.x + rhs.x * num6, disp.y + rhs.y * num6, disp.z + rhs.z * num6);
	}

	private static long EdgeKey(int a, int b)
	{
		if (a >= b)
		{
			return ((long)b << 32) | (uint)a;
		}
		return ((long)a << 32) | (uint)b;
	}

	private static Vector3 BodyNormalUnder(int candidate, int[] bodyTri, int[] bt, Vector3[] bodyPos)
	{
		int num = bodyTri[candidate];
		if (num < 0)
		{
			return Vector3.zero;
		}
		Vector3 vector = bodyPos[bt[num]];
		Vector3 vector2 = Vector3.Cross(bodyPos[bt[num + 1]] - vector, bodyPos[bt[num + 2]] - vector);
		float magnitude = vector2.magnitude;
		if (!(magnitude > 1E-12f))
		{
			return Vector3.zero;
		}
		return vector2 / magnitude;
	}

	private static bool OnGarmentEdge(Vector3 bary, int ra, int rb, int rc, Dictionary<long, int> edgeUse, HashSet<int> edgeVert)
	{
		bool flag = bary.x <= 1E-05f;
		bool flag2 = bary.y <= 1E-05f;
		bool flag3 = bary.z <= 1E-05f;
		int num = (flag ? 1 : 0) + (flag2 ? 1 : 0) + (flag3 ? 1 : 0);
		if (num == 0)
		{
			return false;
		}
		if (num >= 2)
		{
			return edgeVert.Contains((!flag) ? ra : ((!flag2) ? rb : rc));
		}
		int a = (flag ? rb : ra);
		int b = (flag3 ? rb : rc);
		if (edgeUse.TryGetValue(EdgeKey(a, b), out var value))
		{
			return value == 1;
		}
		return false;
	}

	private static bool SkinUnderCloth(SbSkinApplier body, SbOriginalMeshData bodyOrig, bool clothDone, bool workers)
	{
		if (body == null || !body.Built || body.LastDispWorldAtVert == null || bodyOrig == null || body.VertToLocalIdxArr == null)
		{
			return false;
		}
		body.SkinUnderCalls++;
		List<int> skinUnderPrev = body.SkinUnderPrev;
		bool flag = false;
		if (clothDone && SkinUnderOn && !SbShellSolver.BypassActive)
		{
			for (int i = 0; i < _clothAppliersThisFrame.Count; i++)
			{
				if (flag)
				{
					break;
				}
				foreach (SbSkinRegion region in _clothAppliersThisFrame[i].Regions)
				{
					if (region != null && region.IsCloth && region.SkinUnderBody != null)
					{
						flag = true;
					}
				}
			}
		}
		if (!flag)
		{
			body.SkinUnderGroups = null;
		}
		bool flag2 = (SkinUnderFineWrite = FineContainAny(body));
		if (!flag)
		{
			FineContainClear(body);
		}
		if (!flag && skinUnderPrev.Count == 0)
		{
			return flag2;
		}
		int num = body.LastDispWorldAtVert.Length;
		if (body.SkinUnderPull == null || body.SkinUnderPull.Length != num)
		{
			body.SkinUnderPull = new Vector3[num];
			body.SkinUnderMark = new bool[num];
		}
		Vector3[] skinUnderPull = body.SkinUnderPull;
		bool[] skinUnderMark = body.SkinUnderMark;
		int[] vertToLocalIdxArr = body.VertToLocalIdxArr;
		List<int> skinUnderPulled = body.SkinUnderPulled;
		skinUnderPulled.Clear();
		bool flag3 = flag && FineContainBegin(body);
		if (flag)
		{
			int num2 = 0;
			int num3 = 0;
			for (int j = 0; j < _clothAppliersThisFrame.Count; j++)
			{
				foreach (SbSkinRegion region2 in _clothAppliersThisFrame[j].Regions)
				{
					if (region2 != null && region2.IsCloth && region2.SkinUnderBody != null)
					{
						if (num2 == _suR.Length)
						{
							Array.Resize(ref _suR, 2 * num2);
							Array.Resize(ref _suCloth, 2 * num2);
							Array.Resize(ref _suOrig, 2 * num2);
						}
						_suR[num2] = region2;
						_suCloth[num2] = _clothAppliersThisFrame[j];
						_suOrig[num2] = _clothOrigsThisFrame[j];
						num2++;
						region2.SkinUnderPrevCall = region2.SkinUnderCall;
						region2.SkinUnderCall = body.SkinUnderCalls;
						num3 += region2.SkinUnderBody.Length;
					}
				}
			}
			_suCount = num2;
			bool flag4 = false;
			bool flag5 = workers && WorthParallel(num3);
			if (!flag5)
			{
				body.SkinUnderGroups = null;
			}
			try
			{
				flag4 = SkinUnderPlanesAll(workers);
				if (flag4 && flag5)
				{
					flag4 = SkinUnderPullAll(body);
				}
				if (flag4)
				{
					bool[] array = (flag5 ? body.SkinUnderGroups.After : null);
					int k = 0;
					int num4 = 0;
					for (; k < num2; k++)
					{
						int[] skinUnderBody = _suR[k].SkinUnderBody;
						if (!flag5)
						{
							SkinUnderPullRange(body, _suR[k], 0, skinUnderBody.Length);
						}
						for (int l = 0; l < skinUnderBody.Length; l++)
						{
							int num5 = skinUnderBody[l];
							if (num5 >= vertToLocalIdxArr.Length)
							{
								continue;
							}
							int num6 = vertToLocalIdxArr[num5];
							if (num6 >= 0 && num6 < num && !skinUnderMark[num6])
							{
								bool flag6;
								if (flag5)
								{
									flag6 = array[num4 + l];
								}
								else
								{
									Vector3 vector = skinUnderPull[num6];
									flag6 = vector.x != 0f || vector.y != 0f || vector.z != 0f;
								}
								if (flag6)
								{
									skinUnderMark[num6] = true;
									skinUnderPulled.Add(num5);
								}
							}
						}
						num4 += _suR[k].SkinUnderBody.Length;
					}
				}
			}
			finally
			{
				for (int m = 0; m < num2; m++)
				{
					_suR[m] = null;
					_suCloth[m] = null;
					_suOrig[m] = null;
				}
				_suCount = 0;
			}
			if (!flag4)
			{
				return false;
			}
			SkinUnderSpread(body, skinUnderPulled);
		}
		if (flag3)
		{
			long timestamp = Stopwatch.GetTimestamp();
			if (!FineContainPlace(body, bodyOrig, workers))
			{
				FineContainClear(body);
				return false;
			}
			StatFinePlaceMs += 0.05 * ((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency - StatFinePlaceMs);
			if (!FineContainGarments(body, workers, out var rounds))
			{
				FineContainClear(body);
				return false;
			}
			StatFineRounds += 0.05 * ((double)rounds - StatFineRounds);
			FineContainEnd(body);
			StatFineContainMs += 0.05 * ((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency - StatFineContainMs);
		}
		bool flag7 = false;
		for (int n = 0; n < skinUnderPulled.Count; n++)
		{
			flag7 |= SkinUnderWrite(body, bodyOrig, skinUnderPulled[n]);
		}
		for (int num7 = 0; num7 < skinUnderPrev.Count; num7++)
		{
			int num8 = skinUnderPrev[num7];
			if (num8 < vertToLocalIdxArr.Length)
			{
				int num9 = vertToLocalIdxArr[num8];
				if (num9 >= 0 && num9 < num && !skinUnderMark[num9])
				{
					flag7 |= SkinUnderWrite(body, bodyOrig, num8);
				}
			}
		}
		for (int num10 = 0; num10 < skinUnderPulled.Count; num10++)
		{
			int num11 = vertToLocalIdxArr[skinUnderPulled[num10]];
			skinUnderPull[num11] = Vector3.zero;
			skinUnderMark[num11] = false;
		}
		body.SkinUnderPrev = skinUnderPulled;
		body.SkinUnderPulled = skinUnderPrev;
		SkinUnderFineWrite = flag2 || FineContainAny(body);
		if (!flag7)
		{
			return SkinUnderFineWrite;
		}
		return true;
	}

	/// <summary>Rings of the body mesh around the skin held under a garment
	/// that take part of its hold (SkinUnderSpread); 0 holds the skin under
	/// the garment alone (self-test: tune skinrings).</summary>
	internal static int SkinUnderRings = 2;

	/// <summary>Share of the hold ring k of rings takes: one less a
	/// smoothstep over the rings (2 rings: 0.74, 0.26).</summary>
	private static float SkinUnderRingShare(int k, int rings)
	{
		float t = (float)k / (float)(rings + 1);
		return 1f - t * t * (3f - 2f * t);
	}

	/// <summary>Spreads the hold of the skin under the garments
	/// (SkinUnderPull) over SkinUnderRings rings of the body mesh around
	/// it. Held alone, the skin under a garment's edge would stay at the
	/// garment while the skin one edge farther swings on with the flesh: a
	/// step of the garment's lag over one edge of the coarse body mesh, a
	/// crease along a strap, a stocking top or a leg opening. Ring k takes
	/// SkinUnderRingShare of the hold carried out to it, and of its own
	/// motion no more than goes out along that hold: it comes back at most
	/// to the game's pose, never into the body. Welded seam copies take
	/// the same hold.</summary>
	private static void SkinUnderSpread(SbSkinApplier body, List<int> pulled)
	{
		int rings = SkinUnderRings;
		int[] adjStart = body.TriAdjStart;
		int[] adjTri = body.TriAdjBase;
		int[] triVerts = body.AffectedTriVerts;
		int[] verts = body.AffectedVertList;
		int[] v2l = body.VertToLocalIdxArr;
		Vector3[] pull = body.SkinUnderPull;
		bool[] mark = body.SkinUnderMark;
		Vector3[] disp = body.LastDispWorldAtVert;
		if (rings <= 0 || pulled.Count == 0 || adjStart == null || adjTri == null || triVerts == null || verts == null || v2l == null || pull == null || mark == null || disp == null)
		{
			return;
		}
		int n = Math.Min(Math.Min(pull.Length, adjStart.Length - 1), Math.Min(verts.Length, disp.Length));
		if (body.SkinUnderSrc == null || body.SkinUnderSrc.Length != pull.Length)
		{
			body.SkinUnderSrc = new Vector3[pull.Length];
			body.SkinUnderHits = new int[pull.Length];
			body.SkinUnderSeen = new int[pull.Length];
			body.SkinUnderSpreadCall = 0;
		}
		if (body.SkinUnderSpreadCall == int.MaxValue)
		{
			Array.Clear(body.SkinUnderSeen, 0, body.SkinUnderSeen.Length);
			body.SkinUnderSpreadCall = 0;
		}
		int call = ++body.SkinUnderSpreadCall;
		Vector3[] src = body.SkinUnderSrc;
		int[] hits = body.SkinUnderHits;
		int[] seen = body.SkinUnderSeen;
		int[][] seams = body.SeamGroups;
		int[] seamOf = body.SeamGroupOfVert;
		List<int> front = body.SkinUnderFront;
		List<int> next = body.SkinUnderNext;
		front.Clear();
		int core = pulled.Count;
		for (int i = 0; i < core; i++)
		{
			int l = v2l[pulled[i]];
			if (l < n)
			{
				src[l] = pull[l];
				seen[l] = call;
				front.Add(l);
			}
		}
		for (int k = 1; k <= rings && front.Count > 0; k++)
		{
			next.Clear();
			for (int f = 0; f < front.Count; f++)
			{
				int l = front[f];
				Vector3 hold = src[l];
				for (int a = adjStart[l]; a < adjStart[l + 1]; a++)
				{
					int t = adjTri[a];
					for (int c = 0; c < 3; c++)
					{
						int g = triVerts[t + c];
						int m = ((g >= 0 && g < v2l.Length) ? v2l[g] : (-1));
						if (m < 0 || m >= n || seen[m] == call || mark[m])
						{
							continue;
						}
						int sg = ((seamOf != null && m < seamOf.Length) ? seamOf[m] : (-1));
						int[] copies = ((sg >= 0 && seams != null && sg < seams.Length) ? seams[sg] : null);
						if (copies == null)
						{
							SpreadHit(m, hold, src, hits, next);
							continue;
						}
						for (int q = 0; q < copies.Length; q++)
						{
							int mm = copies[q];
							if (mm >= 0 && mm < n && seen[mm] != call && !mark[mm])
							{
								SpreadHit(mm, hold, src, hits, next);
							}
						}
					}
				}
			}
			for (int f = 0; f < front.Count; f++)
			{
				src[front[f]] = Vector3.zero;
			}
			float share = SkinUnderRingShare(k, rings);
			for (int q = 0; q < next.Count; q++)
			{
				int m = next[q];
				Vector3 carried = src[m] / (float)hits[m];
				hits[m] = 0;
				src[m] = carried;
				seen[m] = call;
				Vector3 p = carried * share;
				float len = p.magnitude;
				float outward = ((len > 1E-09f) ? Vector3.Dot(disp[m], p) / len : 0f);
				if (!(outward > 0f))
				{
					continue;
				}
				if (len > outward)
				{
					p *= outward / len;
				}
				pull[m] = p;
				mark[m] = true;
				pulled.Add(verts[m]);
			}
			List<int> swap = front;
			front = next;
			next = swap;
		}
		for (int f = 0; f < front.Count; f++)
		{
			src[front[f]] = Vector3.zero;
		}
		front.Clear();
		next.Clear();
	}

	private static void SpreadHit(int m, Vector3 hold, Vector3[] src, int[] hits, List<int> next)
	{
		if (hits[m] == 0)
		{
			next.Add(m);
		}
		hits[m]++;
		src[m] += hold;
	}

	private static bool FineContainBegin(SbSkinApplier body)
	{
		bool result = false;
		bool flag = SbContactRefineMesh.ShowFine;
		for (int i = 0; i < body.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = body.Regions[i];
			if (sbSkinRegion == null || sbSkinRegion.Bulk == null || !sbSkinRegion.Bulk.IsMune)
			{
				continue;
			}
			SbFineContain sbFineContain = sbSkinRegion.FineContainState;
			if (sbFineContain != null)
			{
				sbFineContain.Active = false;
			}
			SbContactFineShown fineShown = sbSkinRegion.FineShown;
			float edgeM;
			int levels;
			SbRefine sbRefine = SbContactRefineMesh.RefineOf(sbSkinRegion, out edgeM, out levels);
			if (!flag || fineShown == null || !fineShown.Any || sbRefine == null || fineShown.N0 != sbRefine.N0 || fineShown.N != sbRefine.N || sbSkinRegion.ContactWeldOf == null || sbSkinRegion.VertIdx == null || sbSkinRegion.PureSkinPosCache == null || sbSkinRegion.AskinCache == null || sbSkinRegion.VertWeight == null || sbSkinRegion.SkinMatCache == null || sbSkinRegion.BoneIdxToCacheSlotArr == null)
			{
				sbSkinRegion.FineContain = null;
				continue;
			}
			if (sbFineContain == null || sbFineContain.Rf != sbRefine)
			{
				sbFineContain = new SbFineContain
				{
					Rf = sbRefine,
					Rep = new int[sbRefine.N],
					Roots = new int[3 * sbRefine.N],
					Under = new int[sbRefine.N0],
					B = new Vector3[sbRefine.N],
					S = new Vector3[sbRefine.N],
					W = new Vector3[sbRefine.N0],
					Dl = new Vector3[sbRefine.N],
					M = new Matrix4x4[sbRefine.N],
					Bw = new BoneWeight[sbRefine.N],
					C = new Vector3[sbRefine.N],
					P = new Vector3[sbRefine.N],
					Ok = new bool[sbRefine.N],
					Pull = new Vector3[sbRefine.N],
					BufA = new Vector3[sbRefine.N - sbRefine.N0],
					BufB = new Vector3[sbRefine.N - sbRefine.N0]
				};
				for (int j = 0; j < sbRefine.N; j++)
				{
					sbFineContain.Rep[j] = -1;
				}
				for (int k = 0; k < sbFineContain.Roots.Length; k++)
				{
					sbFineContain.Roots[k] = -1;
				}
				BoneWeight[] array = SbContactRefineMesh.RefineWeightsOf(sbSkinRegion);
				if (array != null && array.Length != sbRefine.N - sbRefine.N0)
				{
					array = null;
				}
				int[] contactWeldOf = sbSkinRegion.ContactWeldOf;
				for (int l = 0; l < contactWeldOf.Length && l < sbSkinRegion.VertIdx.Length; l++)
				{
					int num = contactWeldOf[l];
					if (num >= 0 && num < sbRefine.N0 && sbFineContain.Rep[num] < 0)
					{
						sbFineContain.Rep[num] = l;
					}
				}
				for (int m = 0; m < sbRefine.N0; m++)
				{
					sbFineContain.Roots[3 * m] = m;
					if (sbFineContain.Rep[m] >= 0 && sbSkinRegion.VertWeight != null && sbFineContain.Rep[m] < sbSkinRegion.VertWeight.Length)
					{
						sbFineContain.Bw[m] = sbSkinRegion.VertWeight[sbFineContain.Rep[m]];
					}
				}
				for (int n = sbRefine.N0; n < sbRefine.N; n++)
				{
					int num2 = sbRefine.ParA[n - sbRefine.N0];
					int num3 = sbRefine.ParB[n - sbRefine.N0];
					sbFineContain.Rep[n] = ((sbFineContain.Rep[num2] >= 0) ? sbFineContain.Rep[num2] : sbFineContain.Rep[num3]);
					if (array != null && array[n - sbRefine.N0].weight0 > 0f && FineBonesCached(array[n - sbRefine.N0], sbSkinRegion.BoneIdxToCacheSlotArr))
					{
						sbFineContain.Bw[n] = array[n - sbRefine.N0];
					}
					else if (sbFineContain.Rep[num2] >= 0 && sbFineContain.Rep[num3] >= 0)
					{
						sbFineContain.Bw[n] = FineMixWeights((num2 < sbRefine.N0) ? sbSkinRegion.VertWeight[sbFineContain.Rep[num2]] : sbFineContain.Bw[num2], (num3 < sbRefine.N0) ? sbSkinRegion.VertWeight[sbFineContain.Rep[num3]] : sbFineContain.Bw[num3]);
					}
					int num4 = 0;
					for (int num5 = 0; num5 < 6; num5++)
					{
						int num6 = sbFineContain.Roots[3 * ((num5 < 3) ? num2 : num3) + num5 % 3];
						if (num6 < 0)
						{
							continue;
						}
						bool flag2 = false;
						for (int num7 = 0; num7 < num4; num7++)
						{
							if (sbFineContain.Roots[3 * n + num7] == num6)
							{
								flag2 = true;
							}
						}
						if (!flag2 && num4 < 3)
						{
							sbFineContain.Roots[3 * n + num4++] = num6;
						}
					}
				}
				sbSkinRegion.FineContainState = sbFineContain;
			}
			Array.Clear(sbFineContain.Pull, 0, sbFineContain.Pull.Length);
			sbFineContain.Active = true;
			result = true;
			sbFineContain.Frame++;
			if (sbFineContain.By == null || sbFineContain.By.Length != sbRefine.N)
			{
				sbFineContain.By = new int[sbRefine.N];
				sbFineContain.Redo = new int[sbRefine.N];
			}
			else
			{
				Array.Clear(sbFineContain.By, 0, sbFineContain.By.Length);
				Array.Clear(sbFineContain.Redo, 0, sbFineContain.Redo.Length);
			}
		}
		return result;
	}

	private static bool FineContainPlace(SbSkinApplier body, SbOriginalMeshData bodyOrig, bool workers)
	{
		try
		{
			return FineContainPlaceSteps(body, bodyOrig, workers);
		}
		finally
		{
			Array.Clear(_fpG, 0, _fpG.Length);
			Array.Clear(_fpSt, 0, _fpSt.Length);
			Array.Clear(_fpFs, 0, _fpFs.Length);
			_fpCount = 0;
			_fpBody = null;
			_fpOrig = null;
		}
	}

	private static bool FineContainPlaceSteps(SbSkinApplier body, SbOriginalMeshData bodyOrig, bool workers)
	{
		Vector3[] baseVertices = bodyOrig.BaseVertices;
		Vector3[] array = ((body.WorkNormals != null && body.WorkNormals.Length == baseVertices.Length) ? body.WorkNormals : bodyOrig.Normals);
		bool surfaceMid = SbContactRefineMesh.SurfaceMid;
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		for (int i = 0; i < body.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = body.Regions[i];
			SbFineContain sbFineContain = sbSkinRegion?.FineContainState;
			if (sbFineContain == null || !sbFineContain.Active)
			{
				continue;
			}
			SbRefine rf = sbFineContain.Rf;
			SbContactFineShown fineShown = sbSkinRegion.FineShown;
			int n = rf.N0;
			if (fineShown == null || fineShown.N0 != n || fineShown.N != rf.N || fineShown.NewBind == null || fineShown.NewBind.Length < rf.N - n)
			{
				sbFineContain.Active = false;
				continue;
			}
			if (sbFineContain.Hold == null || sbFineContain.Hold.Length != rf.N)
			{
				sbFineContain.Hold = new bool[rf.N];
				sbFineContain.E = new float[rf.N];
			}
			if (sbFineContain.Lv == null)
			{
				sbFineContain.Lv = FineLevels(rf);
			}
			if (sbFineContain.Lv.Length - 1 > num3)
			{
				num3 = sbFineContain.Lv.Length - 1;
			}
			if (num2 == _fpG.Length)
			{
				Array.Resize(ref _fpG, 2 * num2);
				Array.Resize(ref _fpSt, 2 * num2);
				Array.Resize(ref _fpFs, 2 * num2);
			}
			_fpG[num2] = sbSkinRegion;
			_fpSt[num2] = sbFineContain;
			_fpFs[num2] = fineShown;
			num2++;
		}
		_fpCount = num2;
		_fpBody = body;
		_fpOrig = bodyOrig;
		bool flag = FinePlaceRun(0, -1, workers);
		for (int j = 0; j < num2 && flag; j++)
		{
			SbSkinRegion sbSkinRegion2 = _fpG[j];
			SbFineContain obj = _fpSt[j];
			SbRefine rf2 = obj.Rf;
			int n2 = rf2.N0;
			Vector3[] b = obj.B;
			Vector3[] s = obj.S;
			Vector3[] w = obj.W;
			Vector3[] c = obj.C;
			Vector3[] p = obj.P;
			float[] e = obj.E;
			bool[] ok = obj.Ok;
			int[] contactWeldOf = sbSkinRegion2.ContactWeldOf;
			if (array != null)
			{
				for (int k = 0; k < sbSkinRegion2.VertIdx.Length && k < contactWeldOf.Length; k++)
				{
					int num4 = sbSkinRegion2.VertIdx[k];
					int num5 = contactWeldOf[k];
					if (num4 >= 0 && num4 < array.Length && num5 >= 0 && num5 < n2)
					{
						w[num5].x += array[num4].x;
						w[num5].y += array[num4].y;
						w[num5].z += array[num4].z;
					}
				}
			}
			for (int l = 0; l < n2; l++)
			{
				float x = w[l].x;
				float y = w[l].y;
				float z = w[l].z;
				float num6 = (float)Math.Sqrt(x * x + y * y + z * z);
				if (num6 > 1E-12f)
				{
					float num7 = 1f / num6;
					w[l].x = x * num7;
					w[l].y = y * num7;
					w[l].z = z * num7;
				}
			}
			if (surfaceMid)
			{
				int[] tri = rf2.Tri0;
				double num8 = 0.0;
				for (int m = 0; m + 2 < tri.Length; m += 3)
				{
					int num9 = tri[m];
					int num10 = tri[m + 1];
					int num11 = tri[m + 2];
					if (num9 < n2 && num10 < n2 && num11 < n2 && ok[num9] && ok[num10] && ok[num11])
					{
						float x2 = b[num9].x;
						float y2 = b[num9].y;
						float z2 = b[num9].z;
						float num12 = b[num10].x - x2;
						float num13 = b[num10].y - y2;
						float num14 = b[num10].z - z2;
						float num15 = b[num11].x - x2;
						float num16 = b[num11].y - y2;
						float num17 = b[num11].z - z2;
						float num18 = num13 * num17 - num14 * num16;
						float num19 = num14 * num15 - num12 * num17;
						float num20 = num12 * num16 - num13 * num15;
						s[num9].x += num18;
						s[num9].y += num19;
						s[num9].z += num20;
						s[num10].x += num18;
						s[num10].y += num19;
						s[num10].z += num20;
						s[num11].x += num18;
						s[num11].y += num19;
						s[num11].z += num20;
					}
				}
				for (int num21 = 0; num21 < n2; num21++)
				{
					num8 += (double)(s[num21].x * w[num21].x + s[num21].y * w[num21].y + s[num21].z * w[num21].z);
				}
				float num22 = ((!(num8 < 0.0)) ? 1 : (-1));
				for (int num23 = 0; num23 < n2; num23++)
				{
					float x3 = s[num23].x;
					float y3 = s[num23].y;
					float z3 = s[num23].z;
					float num24 = (float)Math.Sqrt(x3 * x3 + y3 * y3 + z3 * z3);
					float num25 = w[num23].x * w[num23].x + w[num23].y * w[num23].y + w[num23].z * w[num23].z;
					if (num24 > 1E-20f && num25 > 0.5f)
					{
						float num26 = num22 / num24;
						s[num23].x = x3 * num26;
						s[num23].y = y3 * num26;
						s[num23].z = z3 * num26;
					}
					else
					{
						s[num23] = w[num23];
					}
				}
			}
			else
			{
				for (int num27 = 0; num27 < n2; num27++)
				{
					s[num27] = w[num27];
				}
			}
			for (int num28 = 0; num28 < n2; num28++)
			{
				p[num28] = c[num28];
			}
			for (int num29 = 0; num29 < n2; num29++)
			{
				e[num29] = 0f;
			}
		}
		for (int num30 = 0; num30 < num3 && flag; num30++)
		{
			flag = FinePlaceRun(1, num30, workers);
			for (int num31 = 0; num31 < _fcCount && flag; num31++)
			{
				num += _fcHeld[num31];
			}
		}
		if (flag)
		{
			flag = FinePlaceRun(2, -1, workers);
		}
		if (!flag)
		{
			return false;
		}
		return true;
	}

	private static void FinePlaceChunk(int c)
	{
		int num = _fcB[c];
		if (_fpStep == 0)
		{
			FineWeldedRange(_fpBody, _fpOrig, _fpG[num], _fpSt[num], _fcFrom[c], _fcTo[c]);
		}
		else if (_fpStep == 1)
		{
			_fcHeld[c] = FineNewRange(_fpSt[num], _fpFs[num], _fcFrom[c], _fcTo[c]);
		}
		else
		{
			FineSkinRange(_fpG[num], _fpSt[num], _fpFs[num], _fcFrom[c], _fcTo[c]);
		}
	}

	private static bool FinePlaceRun(int step, int lv, bool workers)
	{
		_fpStep = step;
		int num = 0;
		for (int i = 0; i < _fpCount; i++)
		{
			FinePlaceRange(i, step, lv, out var from, out var to);
			num += to - from;
		}
		bool flag = workers && WorthParallel(num);
		int num2 = (flag ? Mathf.Max(64, num / TargetChunks(num)) : int.MaxValue);
		_fcCount = 0;
		for (int j = 0; j < _fpCount; j++)
		{
			FinePlaceRange(j, step, lv, out var from2, out var to2);
			for (int num3 = from2; num3 < to2; num3 = (int)Math.Min((long)num3 + (long)num2, to2))
			{
				if (_fcCount == _fcB.Length)
				{
					Array.Resize(ref _fcB, 2 * _fcCount);
					Array.Resize(ref _fcFrom, 2 * _fcCount);
					Array.Resize(ref _fcTo, 2 * _fcCount);
					Array.Resize(ref _fcHeld, 2 * _fcCount);
				}
				_fcB[_fcCount] = j;
				_fcFrom[_fcCount] = num3;
				_fcTo[_fcCount] = (int)Math.Min((long)num3 + (long)num2, to2);
				_fcHeld[_fcCount] = 0;
				_fcCount++;
			}
		}
		bool flag2 = false;
		if (flag && _fcCount > 1)
		{
			flag2 = SbWorkers.Run(_finePlaceChunk, _fcCount, out var error, out var hang);
			if (!flag2)
			{
				HandleBatchResult("skin under garments (contact refined points)", ok: false, error, hang);
				if (WorkerHangFatal)
				{
					return false;
				}
			}
		}
		if (!flag2)
		{
			for (int k = 0; k < _fcCount; k++)
			{
				FinePlaceChunk(k);
			}
		}
		return true;
	}

	private static void FinePlaceRange(int b, int step, int lv, out int from, out int to)
	{
		SbFineContain sbFineContain = _fpSt[b];
		SbRefine rf = sbFineContain.Rf;
		switch (step)
		{
		case 0:
			from = 0;
			to = rf.N0;
			return;
		case 2:
			from = rf.N0;
			to = rf.N;
			return;
		}
		if (lv + 1 < sbFineContain.Lv.Length)
		{
			from = sbFineContain.Lv[lv];
			to = sbFineContain.Lv[lv + 1];
		}
		else
		{
			from = (to = 0);
		}
	}

	private static int[] FineLevels(SbRefine rf)
	{
		List<int> list = new List<int> { rf.N0 };
		int num = rf.N0;
		for (int i = rf.N0; i < rf.N; i++)
		{
			if (rf.ParA[i - rf.N0] >= num || rf.ParB[i - rf.N0] >= num)
			{
				num = i;
				list.Add(i);
			}
		}
		list.Add(rf.N);
		return list.ToArray();
	}

	private static void FineWeldedRange(SbSkinApplier body, SbOriginalMeshData bodyOrig, SbSkinRegion g, SbFineContain st, int from, int to)
	{
		int[] vertToLocalIdxArr = body.VertToLocalIdxArr;
		Vector3[] lastDispWorldAtVert = body.LastDispWorldAtVert;
		Vector3[] skinUnderPull = body.SkinUnderPull;
		Vector3[] baseVertices = bodyOrig.BaseVertices;
		Vector3[] array = ((bodyOrig.Vertices != null && bodyOrig.Vertices.Length == baseVertices.Length) ? bodyOrig.Vertices : baseVertices);
		Vector3[] b = st.B;
		Vector3[] s = st.S;
		Vector3[] w = st.W;
		Vector3[] dl = st.Dl;
		bool[] ok = st.Ok;
		Matrix4x4[] m = st.M;
		Vector3[] c = st.C;
		Matrix4x4[] askinCache = g.AskinCache;
		for (int i = from; i < to; i++)
		{
			int num = st.Rep[i];
			ok[i] = false;
			s[i] = (w[i] = Vector3.zero);
			if (num >= 0 && num < g.VertIdx.Length && num < askinCache.Length)
			{
				int num2 = g.VertIdx[num];
				int num3 = ((num2 >= 0 && num2 < vertToLocalIdxArr.Length) ? vertToLocalIdxArr[num2] : (-1));
				if (num2 >= 0 && num2 < baseVertices.Length)
				{
					b[i] = FineWrittenBind(body, baseVertices, num2, num3, (num3 >= 0 && num3 < lastDispWorldAtVert.Length) ? (lastDispWorldAtVert[num3] - ((skinUnderPull != null && num3 < skinUnderPull.Length) ? skinUnderPull[num3] : Vector3.zero)) : Vector3.zero);
					dl[i] = array[num2] - baseVertices[num2];
					m[i] = askinCache[num];
					c[i] = m[i].MultiplyPoint3x4(b[i] + dl[i]);
					ok[i] = true;
				}
			}
		}
	}

	private static int FineNewRange(SbFineContain st, SbContactFineShown fs, int from, int to)
	{
		SbRefine rf = st.Rf;
		int n = rf.N0;
		int num = 0;
		Vector3[] b = st.B;
		Vector3[] s = st.S;
		Vector3[] dl = st.Dl;
		bool[] ok = st.Ok;
		bool[] hold = st.Hold;
		float[] e = st.E;
		float num2 = SbUnits.Len(5E-05f);
		float num3 = num2 * num2;
		float num4 = SbUnits.Len(0.0002f);
		for (int i = from; i < to; i++)
		{
			int num5 = rf.ParA[i - n];
			int num6 = rf.ParB[i - n];
			hold[i] = false;
			ok[i] = ok[num5] && ok[num6];
			if (ok[i])
			{
				Vector3 vector = b[num5];
				Vector3 vector2 = b[num6];
				Vector3 vector3 = s[num5];
				Vector3 vector4 = s[num6];
				float num7 = vector2.x - vector.x;
				float num8 = vector2.y - vector.y;
				float num9 = vector2.z - vector.z;
				float num10 = num7 * vector3.x + num8 * vector3.y + num9 * vector3.z;
				float num11 = num7 * vector4.x + num8 * vector4.y + num9 * vector4.z;
				float num12 = (vector4.x * num11 - vector3.x * num10) * 0.125f;
				float num13 = (vector4.y * num11 - vector3.y * num10) * 0.125f;
				float num14 = (vector4.z * num11 - vector3.z * num10) * 0.125f;
				b[i].x = (vector.x + vector2.x) * 0.5f + num12;
				b[i].y = (vector.y + vector2.y) * 0.5f + num13;
				b[i].z = (vector.z + vector2.z) * 0.5f + num14;
				e[i] = (float)Math.Sqrt(num12 * num12 + num13 * num13 + num14 * num14) + (e[num5] + e[num6]) * 0.5f;
				float num15 = vector3.x + vector4.x;
				float num16 = vector3.y + vector4.y;
				float num17 = vector3.z + vector4.z;
				float num18 = (float)Math.Sqrt(num15 * num15 + num16 * num16 + num17 * num17);
				if (num18 > 1E-12f)
				{
					float num19 = 1f / num18;
					s[i].x = num15 * num19;
					s[i].y = num16 * num19;
					s[i].z = num17 * num19;
				}
				else
				{
					s[i] = vector3;
				}
				dl[i].x = (dl[num5].x + dl[num6].x) * 0.5f;
				dl[i].y = (dl[num5].y + dl[num6].y) * 0.5f;
				dl[i].z = (dl[num5].z + dl[num6].z) * 0.5f;
				Vector3 vector5 = fs.NewBind[i - n];
				if (vector5.x * vector5.x + vector5.y * vector5.y + vector5.z * vector5.z > num3 || e[i] > num4)
				{
					hold[i] = true;
					num++;
				}
			}
		}
		return num;
	}

	private static void FineSkinRange(SbSkinRegion g, SbFineContain st, SbContactFineShown fs, int from, int to)
	{
		Vector3[] b = st.B;
		Vector3[] dl = st.Dl;
		Matrix4x4[] m = st.M;
		Vector3[] c = st.C;
		Vector3[] p = st.P;
		bool[] hold = st.Hold;
		int n = st.Rf.N0;
		for (int i = from; i < to; i++)
		{
			if (hold[i])
			{
				m[i] = AccumSkinCached(st.Bw[i], g.SkinMatCache, g.BoneIdxToCacheSlotArr);
				Vector3 v = new Vector3(b[i].x + dl[i].x, b[i].y + dl[i].y, b[i].z + dl[i].z);
				c[i] = m[i].MultiplyPoint3x4(v);
				Vector3 vector = fs.NewBind[i - n];
				p[i] = ((vector.x != 0f || vector.y != 0f || vector.z != 0f) ? m[i].MultiplyPoint3x4(new Vector3(v.x + vector.x, v.y + vector.y, v.z + vector.z)) : c[i]);
			}
		}
	}

	private static Vector3 FineWrittenBind(SbSkinApplier body, Vector3[] bv, int v, int li, Vector3 dispWorld)
	{
		int num = ((li >= 0 && body.AskinRegionOfVert != null && li < body.AskinRegionOfVert.Length) ? body.AskinRegionOfVert[li] : (-1));
		Matrix4x4[] array = ((num >= 0 && body.SnapAskinInv != null && num < body.SnapAskinInv.Length) ? body.SnapAskinInv[num] : null);
		int num2 = ((num >= 0) ? body.AskinLocalOfVert[li] : (-1));
		if (array == null || num2 < 0 || num2 >= array.Length)
		{
			if (body.WorkVerts == null || v >= body.WorkVerts.Length)
			{
				return bv[v];
			}
			return body.WorkVerts[v];
		}
		Vector3 vector = MulVector3x3(ref array[num2], dispWorld);
		return new Vector3(bv[v].x + vector.x, bv[v].y + vector.y, bv[v].z + vector.z);
	}

	private static void FineCurPrune(SbFineContain st)
	{
		List<SbSkinRegion> list = new List<SbSkinRegion>();
		foreach (KeyValuePair<SbSkinRegion, SbFineCur> item in st.Cur)
		{
			if (st.Frame - item.Value.Seen > 1)
			{
				list.Add(item.Key);
			}
		}
		foreach (SbSkinRegion item2 in list)
		{
			st.Cur.Remove(item2);
		}
	}

	private static bool FineBonesCached(BoneWeight w, int[] slot)
	{
		if (FineHasSlot(w.boneIndex0, w.weight0, slot) && FineHasSlot(w.boneIndex1, w.weight1, slot) && FineHasSlot(w.boneIndex2, w.weight2, slot))
		{
			return FineHasSlot(w.boneIndex3, w.weight3, slot);
		}
		return false;
	}

	private static bool FineHasSlot(int b, float x, int[] slot)
	{
		if (x > 0f)
		{
			if (b >= 0 && b < slot.Length)
			{
				return slot[b] >= 0;
			}
			return false;
		}
		return true;
	}

	private static BoneWeight FineMixWeights(BoneWeight a, BoneWeight b)
	{
		int[] array = new int[8];
		float[] array2 = new float[8];
		int num = 0;
		for (int i = 0; i < 8; i++)
		{
			BoneWeight boneWeight = ((i < 4) ? a : b);
			int num2 = i % 4;
			int num3 = num2 switch
			{
				2 => boneWeight.boneIndex2, 
				1 => boneWeight.boneIndex1, 
				0 => boneWeight.boneIndex0, 
				_ => boneWeight.boneIndex3, 
			};
			float num4 = 0.5f * num2 switch
			{
				2 => boneWeight.weight2, 
				1 => boneWeight.weight1, 
				0 => boneWeight.weight0, 
				_ => boneWeight.weight3, 
			};
			if (num4 > 0f)
			{
				int j;
				for (j = 0; j < num && array[j] != num3; j++)
				{
				}
				if (j == num)
				{
					array[num] = num3;
					array2[num] = 0f;
					num++;
				}
				array2[j] += num4;
			}
		}
		for (int k = 1; k < num; k++)
		{
			int num5 = k;
			while (num5 > 0 && (array2[num5] > array2[num5 - 1] || (array2[num5] == array2[num5 - 1] && array[num5] < array[num5 - 1])))
			{
				float num6 = array2[num5];
				array2[num5] = array2[num5 - 1];
				array2[num5 - 1] = num6;
				int num7 = array[num5];
				array[num5] = array[num5 - 1];
				array[num5 - 1] = num7;
				num5--;
			}
		}
		int num8 = Math.Min(4, num);
		float num9 = 0f;
		for (int l = 0; l < num8; l++)
		{
			num9 += array2[l];
		}
		BoneWeight result = default(BoneWeight);
		for (int m = 0; m < num8; m++)
		{
			float num10 = ((num9 > 0f) ? (array2[m] / num9) : 0f);
			switch (m)
			{
			case 0:
				result.boneIndex0 = array[m];
				result.weight0 = num10;
				break;
			case 1:
				result.boneIndex1 = array[m];
				result.weight1 = num10;
				break;
			case 2:
				result.boneIndex2 = array[m];
				result.weight2 = num10;
				break;
			default:
				result.boneIndex3 = array[m];
				result.weight3 = num10;
				break;
			}
		}
		return result;
	}

	private static Vector3 FineToBind(ref Matrix4x4 m, Vector3 w)
	{
		float num = m.m11 * m.m22 - m.m12 * m.m21;
		float num2 = m.m12 * m.m20 - m.m10 * m.m22;
		float num3 = m.m10 * m.m21 - m.m11 * m.m20;
		float num4 = m.m00 * num + m.m01 * num2 + m.m02 * num3;
		if (!(Math.Abs(num4) > 1E-20f))
		{
			return Vector3.zero;
		}
		float num5 = 1f / num4;
		float num6 = num * num5;
		float num7 = (m.m02 * m.m21 - m.m01 * m.m22) * num5;
		float num8 = (m.m01 * m.m12 - m.m02 * m.m11) * num5;
		float num9 = num2 * num5;
		float num10 = (m.m00 * m.m22 - m.m02 * m.m20) * num5;
		float num11 = (m.m02 * m.m10 - m.m00 * m.m12) * num5;
		float num12 = num3 * num5;
		float num13 = (m.m01 * m.m20 - m.m00 * m.m21) * num5;
		float num14 = (m.m00 * m.m11 - m.m01 * m.m10) * num5;
		return new Vector3(num6 * w.x + num7 * w.y + num8 * w.z, num9 * w.x + num10 * w.y + num11 * w.z, num12 * w.x + num13 * w.y + num14 * w.z);
	}

	private static bool FineContainGarments(SbSkinApplier body, bool workers, out int rounds)
	{
		rounds = 1;
		float fbMax = SbUnits.Len(0.015f);
		float fbExtra = SbUnits.Len(0.0003f);
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		bool flag = true;
		try
		{
			for (int i = 0; i < _clothAppliersThisFrame.Count; i++)
			{
				foreach (SbSkinRegion region in _clothAppliersThisFrame[i].Regions)
				{
					if (region == null || !region.IsCloth || region.SkinUnderBody == null)
					{
						continue;
					}
					num++;
					int[] skinUnderBody = region.SkinUnderBody;
					if (region.SkinUnderCur == null || region.SkinUnderPlane == null)
					{
						continue;
					}
					if (region.SkinUnderBodyIndexOf != skinUnderBody)
					{
						Dictionary<int, int> dictionary = new Dictionary<int, int>(skinUnderBody.Length);
						for (int j = 0; j < skinUnderBody.Length; j++)
						{
							if (!dictionary.ContainsKey(skinUnderBody[j]))
							{
								dictionary[skinUnderBody[j]] = j;
							}
						}
						region.SkinUnderBodyIndex = dictionary;
						region.SkinUnderBodyIndexOf = skinUnderBody;
					}
					Dictionary<int, int> skinUnderBodyIndex = region.SkinUnderBodyIndex;
					for (int k = 0; k < body.Regions.Count; k++)
					{
						SbSkinRegion sbSkinRegion = body.Regions[k];
						SbFineContain sbFineContain = sbSkinRegion?.FineContainState;
						if (sbFineContain == null || !sbFineContain.Active)
						{
							continue;
						}
						SbRefine rf = sbFineContain.Rf;
						int n = rf.N0;
						if (!sbFineContain.Cur.TryGetValue(region, out var value) || value.Tri != region.SkinUnderTri || value.Cur.Length != 3 * rf.N)
						{
							if (sbFineContain.Cur.Count > 16)
							{
								FineCurPrune(sbFineContain);
							}
							value = new SbFineCur
							{
								Tri = region.SkinUnderTri,
								Cur = new int[3 * rf.N]
							};
							for (int l = 0; l < value.Cur.Length; l++)
							{
								value.Cur[l] = -1;
							}
							sbFineContain.Cur[region] = value;
						}
						value.Seen = sbFineContain.Frame;
						if (value.UnderFrame != sbFineContain.Frame)
						{
							if (value.Under == null || value.Under.Length != n)
							{
								value.Under = new int[n];
							}
							int[] under = value.Under;
							bool anyUnder = false;
							for (int m = 0; m < n; m++)
							{
								int num4 = sbFineContain.Rep[m];
								under[m] = -1;
								if (num4 >= 0 && sbFineContain.Ok[m] && skinUnderBodyIndex.TryGetValue(sbSkinRegion.VertIdx[num4], out var value2))
								{
									under[m] = value2;
									anyUnder = true;
								}
							}
							value.AnyUnder = anyUnder;
							value.UnderFrame = sbFineContain.Frame;
						}
						if (!value.AnyUnder)
						{
							continue;
						}
						int num5;
						for (num5 = 0; num5 < num2 && _fbSt[num5] != sbFineContain; num5++)
						{
						}
						if (num5 == num2)
						{
							if (num2 == _fbSt.Length)
							{
								Array.Resize(ref _fbSt, 2 * num2);
							}
							_fbSt[num2++] = sbFineContain;
						}
						if (num3 == _fbR.Length)
						{
							Array.Resize(ref _fbB, 2 * num3);
							Array.Resize(ref _fbOrd, 2 * num3);
							Array.Resize(ref _fbR, 2 * num3);
							Array.Resize(ref _fbCur, 2 * num3);
							Array.Resize(ref _fbUnder, 2 * num3);
						}
						_fbB[num3] = num5;
						_fbOrd[num3] = num;
						_fbR[num3] = region;
						_fbCur[num3] = value.Cur;
						_fbUnder[num3] = value.Under;
						num3++;
					}
				}
			}
			_fbGarments = num3;
			_fbMax = fbMax;
			_fbExtra = fbExtra;
			if (num2 > 0)
			{
				int num6 = 0;
				for (int num7 = 0; num7 < num2; num7++)
				{
					num6 += _fbSt[num7].Rf.N - _fbSt[num7].Rf.N0;
				}
				int num8 = ((!workers || !WorthParallel(num6)) ? 1 : TargetChunks(num6));
				_fkCount = 0;
				for (int num9 = 0; num9 < num2; num9++)
				{
					SbRefine rf2 = _fbSt[num9].Rf;
					int num10 = rf2.N - rf2.N0;
					int num11 = Math.Max(1, (int)((long)num8 * (long)num10 / Math.Max(1, num6)));
					for (int num12 = 0; num12 < num11; num12++)
					{
						int num13 = rf2.N0 + (int)((long)num10 * (long)num12 / num11);
						int num14 = rf2.N0 + (int)((long)num10 * (long)(num12 + 1) / num11);
						if (num14 > num13)
						{
							if (_fkCount == _fkB.Length)
							{
								Array.Resize(ref _fkB, 2 * _fkCount);
								Array.Resize(ref _fkFrom, 2 * _fkCount);
								Array.Resize(ref _fkTo, 2 * _fkCount);
								Array.Resize(ref _fkLast, 2 * _fkCount);
								Array.Resize(ref _fkPos, 2 * _fkCount * 16);
							}
							_fkB[_fkCount] = num9;
							_fkFrom[_fkCount] = num13;
							_fkTo[_fkCount] = num14;
							_fkLast[_fkCount] = 0;
							_fkPos[16 * _fkCount] = num13;
							_fkPos[16 * _fkCount + 1] = -1;
							_fkCount++;
						}
					}
				}
				bool flag2 = false;
				if (num8 > 1 && _fkCount > 1)
				{
					flag2 = SbWorkers.Run(_fineAllChunk, _fkCount, out var error, out var hang);
					if (!flag2)
					{
						HandleBatchResult("skin under garments (contact refined points)", ok: false, error, hang);
						flag = !WorkerHangFatal;
					}
				}
				if (flag && !flag2)
				{
					for (int num15 = 0; num15 < _fkCount; num15++)
					{
						FineAllChunk(num15);
					}
				}
				if (flag)
				{
					for (int num16 = 0; num16 < _fkCount; num16++)
					{
						if (_fkLast[num16] + 1 > rounds)
						{
							rounds = _fkLast[num16] + 1;
						}
					}
				}
			}
		}
		finally
		{
			for (int num17 = 0; num17 < num3; num17++)
			{
				_fbR[num17] = null;
				_fbCur[num17] = null;
				_fbUnder[num17] = null;
			}
			for (int num18 = 0; num18 < num2; num18++)
			{
				_fbSt[num18] = null;
			}
			_fbGarments = 0;
		}
		if (!flag)
		{
			return false;
		}
		FineContainMarks(body, rounds);
		return true;
	}

	private static void FineAllChunk(int c)
	{
		int num = _fkB[c];
		int fbGarments = _fbGarments;
		int num2 = _fkLast[c];
		SbFineContain sbFineContain = _fbSt[num];
		int[] redo = sbFineContain.Redo;
		float fbMax = _fbMax;
		float fbExtra = _fbExtra;
		int[] fkPos = _fkPos;
		int num3 = 16 * c;
		int num4 = fkPos[num3];
		int num5 = fkPos[num3 + 1];
		int num6 = fkPos[num3 + 2];
		int i = num4;
		for (int num7 = _fkTo[c]; i < num7; i++)
		{
			bool flag = i == num4 && num5 >= 0;
			for (int j = (flag ? num5 : 0); j < 4 && (j <= 0 || redo[i] >= j); j++)
			{
				if (j > num2)
				{
					num2 = (_fkLast[c] = j);
				}
				for (int k = ((flag && j == num5) ? num6 : 0); k < fbGarments; k++)
				{
					if (_fbB[k] == num)
					{
						fkPos[num3] = i;
						fkPos[num3 + 1] = j;
						fkPos[num3 + 2] = k;
						FineGarmentPoint(sbFineContain, _fbR[k], _fbCur[k], _fbUnder[k], _fbOrd[k], j, fbMax, fbExtra, i);
					}
				}
			}
		}
		fkPos[num3] = _fkTo[c];
		fkPos[num3 + 1] = -1;
	}

	private static void FineContainMarks(SbSkinApplier body, int rounds)
	{
		for (int i = 0; i < rounds && i + 1 < 4; i++)
		{
			for (int j = 0; j < body.Regions.Count; j++)
			{
				SbFineContain sbFineContain = body.Regions[j]?.FineContainState;
				if (sbFineContain == null || !sbFineContain.Active)
				{
					continue;
				}
				sbFineContain.MarkedN = 0;
				int num = i + 1;
				int k;
				for (k = sbFineContain.Rf.N0; k < sbFineContain.Rf.N && sbFineContain.Redo[k] < num; k++)
				{
				}
				if (k == sbFineContain.Rf.N)
				{
					continue;
				}
				if (sbFineContain.Marked == null || sbFineContain.Marked.Length != sbFineContain.Rf.N)
				{
					sbFineContain.Marked = new int[sbFineContain.Rf.N];
				}
				for (int l = k; l < sbFineContain.Rf.N; l++)
				{
					if (sbFineContain.Redo[l] >= num)
					{
						sbFineContain.Marked[sbFineContain.MarkedN++] = l;
					}
				}
			}
		}
		for (int m = 0; m < body.Regions.Count; m++)
		{
			SbFineContain sbFineContain2 = body.Regions[m]?.FineContainState;
			if (sbFineContain2 == null || !sbFineContain2.Active)
			{
				continue;
			}
			bool flag = false;
			for (int n = sbFineContain2.Rf.N0; n < sbFineContain2.Rf.N; n++)
			{
				if (flag)
				{
					break;
				}
				flag = sbFineContain2.Redo[n] >= 4;
			}
		}
	}

	private static void FineGarmentPoint(SbFineContain st, SbSkinRegion r, int[] cur, int[] under, int ord, int pass, float maxPull, float extra, int k)
	{
		int[] roots = st.Roots;
		if (!st.Ok[k] || !st.Hold[k] || (pass > 0 && st.Redo[k] < pass))
		{
			return;
		}
		Vector3 vector = st.P[k] - st.Pull[k];
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		for (int i = 0; i < 3; i++)
		{
			int num4 = roots[3 * k + i];
			if (num4 < 0)
			{
				break;
			}
			if (under[num4] >= 0)
			{
				float sqrMagnitude = (st.C[num4] - vector).sqrMagnitude;
				switch (i)
				{
				case 0:
					num = sqrMagnitude;
					break;
				case 1:
					num2 = sqrMagnitude;
					break;
				default:
					num3 = sqrMagnitude;
					break;
				}
			}
		}
		if (num == float.MaxValue && num2 == float.MaxValue && num3 == float.MaxValue)
		{
			return;
		}
		int num5 = st.By[k];
		st.By[k] = ord;
		float px = vector.x;
		float py = vector.y;
		float pz = vector.z;
		float num6 = float.NegativeInfinity;
		int num7 = -1;
		int num8 = -1;
		for (int j = 0; j < 3; j++)
		{
			int num9 = ((!(num <= num2) || !(num <= num3)) ? ((num2 <= num3) ? 1 : 2) : 0);
			if (num9 switch
			{
				1 => num2, 
				0 => num, 
				_ => num3, 
			} == float.MaxValue)
			{
				break;
			}
			switch (num9)
			{
			case 0:
				num = float.MaxValue;
				break;
			case 1:
				num2 = float.MaxValue;
				break;
			default:
				num3 = float.MaxValue;
				break;
			}
			int num10 = under[roots[3 * k + num9]];
			int num11 = 3 * k + num9;
			int t = ((cur[num11] >= 0) ? cur[num11] : r.SkinUnderCur[num10]);
			float num12 = FineWalk(r, ref t, px, py, pz);
			cur[num11] = t;
			if (num12 > num6 || num7 < 0)
			{
				num6 = num12;
				num7 = t;
				num8 = num10;
			}
			if (num6 >= -0.1f)
			{
				break;
			}
		}
		if (num7 < 0)
		{
			return;
		}
		Vector3 vector2 = FineContainPoint(r, num7, r.SkinUnderKeep[num8] + extra, ref px, ref py, ref pz);
		if (vector2.x != 0f || vector2.y != 0f || vector2.z != 0f)
		{
			Vector3 vector3 = st.Pull[k] + vector2;
			float magnitude = vector3.magnitude;
			if (magnitude > maxPull)
			{
				vector3 *= maxPull / magnitude;
			}
			st.Pull[k] = vector3;
			if (num5 != 0 && num5 != ord)
			{
				st.Redo[k] = pass + 1;
			}
		}
	}

	private static float FineWalk(SbSkinRegion r, ref int t, float px, float py, float pz)
	{
		int[] skinUnderTri = r.SkinUnderTri;
		int[] skinUnderNbr = r.SkinUnderNbr;
		float[] skinUnderPlane = r.SkinUnderPlane;
		if (t < 0 || 3 * t + 2 >= skinUnderTri.Length)
		{
			return float.NegativeInfinity;
		}
		int num = 0;
		float num4;
		while (true)
		{
			int num2 = t * 17;
			if (skinUnderPlane[num2] == 0f)
			{
				return float.NegativeInfinity;
			}
			SkinUnderBary(skinUnderPlane, num2, px, py, pz, out var wa, out var wb, out var wc);
			int num3 = ((!(wa <= wb) || !(wa <= wc)) ? ((wb <= wc) ? 1 : 2) : 0);
			num4 = num3 switch
			{
				1 => wb, 
				0 => wa, 
				_ => wc, 
			};
			if (num4 >= -0.1f || num == 6)
			{
				return num4;
			}
			int num5 = skinUnderNbr[3 * t + num3];
			if (num5 < 0)
			{
				break;
			}
			t = num5;
			num++;
		}
		return num4;
	}

	private static Vector3 FineContainPoint(SbSkinRegion r, int t, float kb, ref float px, ref float py, ref float pz)
	{
		int[] skinUnderTri = r.SkinUnderTri;
		int[] skinUnderCornerStart = r.SkinUnderCornerStart;
		int[] skinUnderCornerTri = r.SkinUnderCornerTri;
		float[] skinUnderPlane = r.SkinUnderPlane;
		if (t < 0 || 3 * t + 2 >= skinUnderTri.Length)
		{
			return Vector3.zero;
		}
		int num = skinUnderTri[3 * t];
		int num2 = skinUnderTri[3 * t + 1];
		float num3 = 0f;
		float num4 = 0f;
		float num5 = 0f;
		for (int i = 0; i < 4; i++)
		{
			bool flag = false;
			for (int j = 0; j < 3; j++)
			{
				int num6 = skinUnderTri[3 * t + j];
				for (int k = skinUnderCornerStart[num6]; k < skinUnderCornerStart[num6 + 1]; k++)
				{
					int num7 = skinUnderCornerTri[k];
					int num8 = 3 * num7;
					if ((j > 0 && (skinUnderTri[num8] == num || skinUnderTri[num8 + 1] == num || skinUnderTri[num8 + 2] == num)) || (j > 1 && (skinUnderTri[num8] == num2 || skinUnderTri[num8 + 1] == num2 || skinUnderTri[num8 + 2] == num2)))
					{
						continue;
					}
					int num9 = num7 * 17;
					if (skinUnderPlane[num9] == 0f)
					{
						continue;
					}
					float num10 = px - skinUnderPlane[num9 + 1];
					float num11 = py - skinUnderPlane[num9 + 2];
					float num12 = pz - skinUnderPlane[num9 + 3];
					float num13 = skinUnderPlane[num9 + 4];
					float num14 = skinUnderPlane[num9 + 5];
					float num15 = skinUnderPlane[num9 + 6];
					float num16 = num10 * num13 + num11 * num14 + num12 * num15 + kb;
					if (num16 > 0f)
					{
						SkinUnderBary(skinUnderPlane, num9, px, py, pz, out var wa, out var wb, out var wc);
						if (!(wa < -0.1f) && !(wb < -0.1f) && !(wc < -0.1f))
						{
							px -= num13 * num16;
							py -= num14 * num16;
							pz -= num15 * num16;
							num3 += num13 * num16;
							num4 += num14 * num16;
							num5 += num15 * num16;
							flag = true;
						}
					}
				}
			}
			if (!flag)
			{
				break;
			}
		}
		return new Vector3(num3, num4, num5);
	}

	private static void FineContainEnd(SbSkinApplier body)
	{
		for (int i = 0; i < body.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = body.Regions[i];
			SbFineContain sbFineContain = sbSkinRegion?.FineContainState;
			if (sbFineContain == null || !sbFineContain.Active)
			{
				if (sbSkinRegion != null && sbSkinRegion.Bulk != null && sbSkinRegion.Bulk.IsMune)
				{
					sbSkinRegion.FineContain = null;
				}
				continue;
			}
			Vector3[] array = (sbFineContain.UseA ? sbFineContain.BufA : sbFineContain.BufB);
			sbFineContain.UseA = !sbFineContain.UseA;
			int n = sbFineContain.Rf.N0;
			bool flag = false;
			for (int j = n; j < sbFineContain.Rf.N; j++)
			{
				Vector3 w = sbFineContain.Pull[j];
				if ((w.x == 0f && w.y == 0f && w.z == 0f) || !sbFineContain.Ok[j])
				{
					array[j - n] = Vector3.zero;
					continue;
				}
				array[j - n] = FineToBind(ref sbFineContain.M[j], w);
				flag = true;
			}
			sbSkinRegion.FineContain = (flag ? array : null);
		}
	}

	private static void FineContainClear(SbSkinApplier body)
	{
		if (body == null || body.Regions == null)
		{
			return;
		}
		for (int i = 0; i < body.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = body.Regions[i];
			if (sbSkinRegion != null)
			{
				sbSkinRegion.FineContain = null;
			}
		}
	}

	private static bool FineContainAny(SbSkinApplier body)
	{
		if (body == null || body.Regions == null)
		{
			return false;
		}
		for (int i = 0; i < body.Regions.Count; i++)
		{
			SbSkinRegion sbSkinRegion = body.Regions[i];
			if (sbSkinRegion != null && sbSkinRegion.FineContain != null)
			{
				return true;
			}
		}
		return false;
	}

	private static void PlanesChunk(int c)
	{
		int num = _spG[c];
		if (_spTris)
		{
			SkinUnderTrianglePlanes(_suR[num], _spFrom[c], _spTo[c]);
		}
		else
		{
			SkinUnderCorners(_suR[num], _suCloth[num], _suOrig[num], _spFrom[c], _spTo[c]);
		}
	}

	private static bool SkinUnderPlanesAll(bool workers)
	{
		for (int i = 0; i < 2; i++)
		{
			_spTris = i == 1;
			int num = 0;
			for (int j = 0; j < _suCount; j++)
			{
				num += (_spTris ? (_suR[j].SkinUnderTri.Length / 3) : _suR[j].SkinUnderCloth.Length);
			}
			bool flag = workers && WorthParallel(num);
			int num2 = (flag ? Mathf.Max(64, num / TargetChunks(num)) : int.MaxValue);
			_spCount = 0;
			for (int k = 0; k < _suCount; k++)
			{
				int num3 = (_spTris ? (_suR[k].SkinUnderTri.Length / 3) : _suR[k].SkinUnderCloth.Length);
				for (int num4 = 0; num4 < num3; num4 = (int)Math.Min((long)num4 + (long)num2, num3))
				{
					if (_spCount == _spG.Length)
					{
						Array.Resize(ref _spG, 2 * _spCount);
						Array.Resize(ref _spFrom, 2 * _spCount);
						Array.Resize(ref _spTo, 2 * _spCount);
					}
					_spG[_spCount] = k;
					_spFrom[_spCount] = num4;
					_spTo[_spCount] = (int)Math.Min((long)num4 + (long)num2, num3);
					_spCount++;
				}
			}
			bool flag2 = false;
			if (flag && _spCount > 1)
			{
				flag2 = SbWorkers.Run(_planesChunk, _spCount, out var error, out var hang);
				if (!flag2)
				{
					HandleBatchResult("skin under garments", ok: false, error, hang);
					if (WorkerHangFatal)
					{
						return false;
					}
				}
			}
			if (!flag2)
			{
				for (int l = 0; l < _spCount; l++)
				{
					PlanesChunk(l);
				}
			}
		}
		return true;
	}

	private static SbSkinUnderGroups SkinUnderGroupsFor(SbSkinApplier body)
	{
		SbSkinUnderGroups skinUnderGroups = body.SkinUnderGroups;
		int[] vertToLocalIdxArr = body.VertToLocalIdxArr;
		int num = body.LastDispWorldAtVert.Length;
		bool flag = skinUnderGroups != null && skinUnderGroups.V2L == vertToLocalIdxArr && skinUnderGroups.N == num && skinUnderGroups.R.Length == _suCount;
		for (int i = 0; i < _suCount && flag; i++)
		{
			flag = skinUnderGroups.R[i] == _suR[i] && skinUnderGroups.Bv[i] == _suR[i].SkinUnderBody;
		}
		if (flag)
		{
			return skinUnderGroups;
		}
		skinUnderGroups = new SbSkinUnderGroups
		{
			R = new SbSkinRegion[_suCount],
			Bv = new int[_suCount][],
			V2L = vertToLocalIdxArr,
			N = num
		};
		int num2 = 0;
		for (int j = 0; j < _suCount; j++)
		{
			skinUnderGroups.R[j] = _suR[j];
			skinUnderGroups.Bv[j] = _suR[j].SkinUnderBody;
			num2 += skinUnderGroups.Bv[j].Length;
		}
		int[] array = new int[num2];
		int[] array2 = new int[num];
		int[] array3 = new int[num];
		int num3 = 0;
		int k = 0;
		int num4 = 0;
		for (; k < _suCount; k++)
		{
			int[] array4 = skinUnderGroups.Bv[k];
			foreach (int num5 in array4)
			{
				int num6 = ((num5 < vertToLocalIdxArr.Length) ? vertToLocalIdxArr[num5] : (-1));
				if (num6 >= num)
				{
					num6 = -1;
				}
				array[num4++] = num6;
				if (num6 >= 0 && array2[num6]++ == 0)
				{
					array3[num3++] = num6;
				}
			}
		}
		int[] array5 = new int[num];
		skinUnderGroups.Li = new int[num3];
		skinUnderGroups.Start = new int[num3 + 1];
		for (int m = 0; m < num3; m++)
		{
			skinUnderGroups.Li[m] = array3[m];
			array5[array3[m]] = skinUnderGroups.Start[m];
			skinUnderGroups.Start[m + 1] = skinUnderGroups.Start[m] + array2[array3[m]];
		}
		int num7 = skinUnderGroups.Start[num3];
		skinUnderGroups.EntryG = new int[num7];
		skinUnderGroups.EntryB = new int[num7];
		skinUnderGroups.EntryE = new int[num7];
		int n = 0;
		int num8 = 0;
		for (; n < _suCount; n++)
		{
			int num9 = 0;
			while (num9 < skinUnderGroups.Bv[n].Length)
			{
				int num10 = array[num8];
				if (num10 >= 0)
				{
					int num11 = array5[num10]++;
					skinUnderGroups.EntryG[num11] = n;
					skinUnderGroups.EntryB[num11] = num9;
					skinUnderGroups.EntryE[num11] = num8;
				}
				num9++;
				num8++;
			}
		}
		skinUnderGroups.Count = num3;
		skinUnderGroups.After = new bool[num2];
		body.SkinUnderGroups = skinUnderGroups;
		return skinUnderGroups;
	}

	private static void PullChunk(int c)
	{
		SbSkinUnderGroups spGroups = _spGroups;
		SbSkinApplier spBody = _spBody;
		Vector3[] skinUnderPull = spBody.SkinUnderPull;
		int[] start = spGroups.Start;
		int[] entryG = spGroups.EntryG;
		int[] entryB = spGroups.EntryB;
		int[] entryE = spGroups.EntryE;
		bool[] after = spGroups.After;
		int[] pp = _pp;
		int num = 16 * c;
		int num2 = pp[num];
		int num3 = pp[num + 1];
		int i = num2;
		for (int num4 = pp[num + 2]; i < num4; i++)
		{
			int num5 = spGroups.Li[i];
			int j = ((i == num2 && num3 >= 0) ? num3 : start[i]);
			for (int num6 = start[i + 1]; j < num6; j++)
			{
				pp[num] = i;
				pp[num + 1] = j;
				int num7 = entryG[j];
				SkinUnderPullRange(spBody, spGroups.R[num7], entryB[j], entryB[j] + 1);
				if (j + 1 >= num6 || entryG[j + 1] != num7)
				{
					Vector3 vector = skinUnderPull[num5];
					bool flag = vector.x != 0f || vector.y != 0f || vector.z != 0f;
					int num8 = j;
					while (num8 >= start[i] && entryG[num8] == num7)
					{
						after[entryE[num8]] = flag;
						num8--;
					}
				}
			}
		}
		pp[num] = pp[num + 2];
		pp[num + 1] = -1;
	}

	private static bool SkinUnderPullAll(SbSkinApplier body)
	{
		SbSkinUnderGroups sbSkinUnderGroups = (_spGroups = SkinUnderGroupsFor(body));
		_spBody = body;
		int num = ((sbSkinUnderGroups.Count <= 1) ? 1 : TargetChunks(sbSkinUnderGroups.Count));
		if (_pp.Length < 16 * num)
		{
			_pp = new int[16 * num];
		}
		for (int i = 0; i < num; i++)
		{
			_pp[16 * i] = (int)((long)sbSkinUnderGroups.Count * (long)i / num);
			_pp[16 * i + 2] = (int)((long)sbSkinUnderGroups.Count * (long)(i + 1) / num);
			_pp[16 * i + 1] = -1;
		}
		bool flag = false;
		bool flag2 = true;
		try
		{
			if (num > 1)
			{
				flag = SbWorkers.Run(_pullChunk, num, out var error, out var hang);
				if (!flag)
				{
					HandleBatchResult("skin under garments", ok: false, error, hang);
					flag2 = !WorkerHangFatal;
				}
			}
			if (flag2 && !flag)
			{
				for (int j = 0; j < num; j++)
				{
					PullChunk(j);
				}
			}
		}
		finally
		{
			_spGroups = null;
			_spBody = null;
		}
		return flag2;
	}

	private static void SkinUnderCorners(SbSkinRegion r, SbSkinApplier cloth, SbOriginalMeshData clothOrig, int from, int to)
	{
		int[] skinUnderCloth = r.SkinUnderCloth;
		Vector3[] skinUnderPure = r.SkinUnderPure;
		Vector3[] skinUnderShown = r.SkinUnderShown;
		int[] vertToLocalIdxArr = cloth.VertToLocalIdxArr;
		Vector3[] lastDispWorldAtVert = cloth.LastDispWorldAtVert;
		for (int i = from; i < to; i++)
		{
			int num = skinUnderCloth[i];
			int num2 = r.VertIdx[num];
			Vector3 vector = (skinUnderPure[i] = r.AskinCache[num].MultiplyPoint3x4(clothOrig.Vertices[num2]));
			int num3 = ((vertToLocalIdxArr != null && num2 < vertToLocalIdxArr.Length) ? vertToLocalIdxArr[num2] : (-1));
			skinUnderShown[i] = ((lastDispWorldAtVert != null && num3 >= 0 && num3 < lastDispWorldAtVert.Length) ? (vector + lastDispWorldAtVert[num3]) : vector);
		}
	}

	private static void SkinUnderTrianglePlanes(SbSkinRegion r, int from, int to)
	{
		Vector3[] skinUnderPure = r.SkinUnderPure;
		Vector3[] skinUnderShown = r.SkinUnderShown;
		int[] skinUnderTri = r.SkinUnderTri;
		float[] skinUnderPlane = r.SkinUnderPlane;
		int num = from;
		int num2 = from * 17;
		while (num < to)
		{
			skinUnderPlane[num2] = 0f;
			Vector3 vector = skinUnderShown[skinUnderTri[3 * num]];
			Vector3 vector2 = skinUnderShown[skinUnderTri[3 * num + 1]];
			Vector3 vector3 = skinUnderShown[skinUnderTri[3 * num + 2]];
			float num3 = vector2.x - vector.x;
			float num4 = vector2.y - vector.y;
			float num5 = vector2.z - vector.z;
			float num6 = vector3.x - vector.x;
			float num7 = vector3.y - vector.y;
			float num8 = vector3.z - vector.z;
			float num9 = num4 * num8 - num5 * num7;
			float num10 = num5 * num6 - num3 * num8;
			float num11 = num3 * num7 - num4 * num6;
			float num12 = num9 * num9 + num10 * num10 + num11 * num11;
			if (num12 > 1E-24f)
			{
				Vector3 vector4 = skinUnderPure[skinUnderTri[3 * num]];
				Vector3 vector5 = skinUnderPure[skinUnderTri[3 * num + 1]];
				Vector3 vector6 = skinUnderPure[skinUnderTri[3 * num + 2]];
				float num13 = vector5.x - vector4.x;
				float num14 = vector5.y - vector4.y;
				float num15 = vector5.z - vector4.z;
				float num16 = vector6.x - vector4.x;
				float num17 = vector6.y - vector4.y;
				float num18 = vector6.z - vector4.z;
				float num19 = num14 * num18 - num15 * num17;
				float num20 = num15 * num16 - num13 * num18;
				float num21 = num13 * num17 - num14 * num16;
				if (num19 * num19 + num20 * num20 + num21 * num21 > 1E-24f && num9 * num19 + num10 * num20 + num11 * num21 > 0f)
				{
					float num22 = num3 * num3 + num4 * num4 + num5 * num5;
					float num23 = num3 * num6 + num4 * num7 + num5 * num8;
					float num24 = num6 * num6 + num7 * num7 + num8 * num8;
					float num25 = num22 * num24 - num23 * num23;
					if (num25 > 0f)
					{
						float num26 = 1f / Mathf.Sqrt(num12);
						skinUnderPlane[num2] = 1f;
						skinUnderPlane[num2 + 1] = vector.x;
						skinUnderPlane[num2 + 2] = vector.y;
						skinUnderPlane[num2 + 3] = vector.z;
						skinUnderPlane[num2 + 4] = num9 * num26;
						skinUnderPlane[num2 + 5] = num10 * num26;
						skinUnderPlane[num2 + 6] = num11 * num26;
						skinUnderPlane[num2 + 7] = num3;
						skinUnderPlane[num2 + 8] = num4;
						skinUnderPlane[num2 + 9] = num5;
						skinUnderPlane[num2 + 10] = num6;
						skinUnderPlane[num2 + 11] = num7;
						skinUnderPlane[num2 + 12] = num8;
						skinUnderPlane[num2 + 13] = num22;
						skinUnderPlane[num2 + 14] = num23;
						skinUnderPlane[num2 + 15] = num24;
						skinUnderPlane[num2 + 16] = 1f / num25;
					}
				}
			}
			num++;
			num2 += 17;
		}
	}

	private static void SkinUnderPullRange(SbSkinApplier body, SbSkinRegion r, int from, int to)
	{
		int[] skinUnderBody = r.SkinUnderBody;
		float[] skinUnderKeep = r.SkinUnderKeep;
		int[] skinUnderCur = r.SkinUnderCur;
		int[] skinUnderNbr = r.SkinUnderNbr;
		int[] array = r.SkinUnderWasAt;
		int[] skinUnderWasTri = r.SkinUnderWasTri;
		int[] skinUnderWasMask = r.SkinUnderWasMask;
		if (array == null || skinUnderWasTri == null || skinUnderWasMask == null || array.Length != skinUnderBody.Length || skinUnderWasTri.Length != skinUnderBody.Length || skinUnderWasMask.Length != skinUnderBody.Length)
		{
			array = null;
		}
		int skinUnderCall = r.SkinUnderCall;
		int skinUnderPrevCall = r.SkinUnderPrevCall;
		bool flag = SkinUnderKeepBand > 0f && skinUnderPrevCall != int.MinValue && skinUnderPrevCall + 1 == skinUnderCall;
		float num = 0.1f + Math.Max(0f, SkinUnderKeepBand);
		int[] skinUnderTri = r.SkinUnderTri;
		int[] skinUnderCornerStart = r.SkinUnderCornerStart;
		int[] skinUnderCornerTri = r.SkinUnderCornerTri;
		float[] skinUnderPlane = r.SkinUnderPlane;
		int[] vertToLocalIdxArr = body.VertToLocalIdxArr;
		Vector3[] lastDispWorldAtVert = body.LastDispWorldAtVert;
		Vector3[] skinUnderPull = body.SkinUnderPull;
		Vector3[] cornerPure = r.SkinUnderPure;
		Vector3[] cornerShown = r.SkinUnderShown;
		int[] askinRegionOfVert = body.AskinRegionOfVert;
		int[] askinLocalOfVert = body.AskinLocalOfVert;
		if (askinRegionOfVert == null || askinLocalOfVert == null)
		{
			return;
		}
		// The pull back under the garment is bounded by how far the
		// physics moved this skin point (plus 2 mm), not by a fixed 15 mm -
		// the flesh moves up to 30 mm under strong shaking, and everything
		// past 15 mm would come through the tights.
		float num2 = SbUnits.Len(0.002f);
		Vector3[] array2 = (body.ContactClothOn ? body.ContactFineAtVert : null);
		for (int i = from; i < to; i++)
		{
			int num3 = skinUnderBody[i];
			if (num3 >= vertToLocalIdxArr.Length)
			{
				continue;
			}
			int num4 = vertToLocalIdxArr[num3];
			if (num4 < 0 || num4 >= lastDispWorldAtVert.Length || num4 >= askinRegionOfVert.Length)
			{
				continue;
			}
			int num5 = askinRegionOfVert[num4];
			int num6 = askinLocalOfVert[num4];
			if (num5 < 0 || num5 >= body.Regions.Count || num6 < 0)
			{
				continue;
			}
			Vector3[] pureSkinPosCache = body.Regions[num5].PureSkinPosCache;
			if (pureSkinPosCache == null || num6 >= pureSkinPosCache.Length)
			{
				continue;
			}
			Vector3 vector = pureSkinPosCache[num6];
			Vector3 vector2 = lastDispWorldAtVert[num4];
			Vector3 vector3 = skinUnderPull[num4];
			if (array2 != null && num4 < array2.Length)
			{
				vector2 += array2[num4];
			}
			float num7 = vector.x + vector2.x - vector3.x;
			float num8 = vector.y + vector2.y - vector3.y;
			float num9 = vector.z + vector2.z - vector3.z;
			int num10 = skinUnderCur[i];
			// Walk to the garment triangle over the point (it moves with the
			// flesh: up to 12 triangles a frame).
			for (int j = 0; j < 12; j++)
			{
				int num11 = num10 * 17;
				if (skinUnderPlane[num11] == 0f)
				{
					break;
				}
				SkinUnderBary(skinUnderPlane, num11, num7, num8, num9, out var wa, out var wb, out var wc);
				int num12 = ((!(wa <= wb) || !(wa <= wc)) ? ((wb <= wc) ? 1 : 2) : 0);
				if (num12 switch
				{
					1 => wb, 
					0 => wa, 
					_ => wc, 
				} >= -0.1f)
				{
					break;
				}
				int num13 = skinUnderNbr[3 * num10 + num12];
				if (num13 < 0)
				{
					break;
				}
				num10 = num13;
			}
			skinUnderCur[i] = num10;
			int num14 = skinUnderTri[3 * num10];
			int num15 = skinUnderTri[3 * num10 + 1];
			float num16 = 0f;
			float num17 = 0f;
			float num18 = 0f;
			// The same room as the cloth floor's (ClothSkinFloor), growing with
			// what the garment over the point misses of the skin's motion: under
			// a garment that rides this skin the fit stays the game's.
			Vector3 lag = vector2;
			if (skinUnderPlane[num10 * 17] != 0f)
			{
				SkinUnderBary(skinUnderPlane, num10 * 17, num7, num8, num9, out var ga, out var gb, out var gc);
				ga = Mathf.Clamp01(ga);
				gb = Mathf.Clamp01(gb);
				gc = Mathf.Clamp01(gc);
				float gs = ga + gb + gc;
				if (gs > 1E-06f)
				{
					int ca = skinUnderTri[3 * num10];
					int cb = skinUnderTri[3 * num10 + 1];
					int cc = skinUnderTri[3 * num10 + 2];
					lag -= ((cornerShown[ca] - cornerPure[ca]) * ga + (cornerShown[cb] - cornerPure[cb]) * gb + (cornerShown[cc] - cornerPure[cc]) * gc) / gs;
				}
			}
			float num19 = skinUnderKeep[i] + Mathf.Min(SbUnits.Len(ClothFloorClearM), lag.magnitude * ClothFloorClearShare);
			int num20 = ((flag && array != null && array[i] == skinUnderPrevCall && skinUnderWasTri[i] == num10) ? skinUnderWasMask[i] : 0);
			int num21 = 0;
			int num22 = 0;
			for (int k = 0; k < 3; k++)
			{
				int num23 = skinUnderTri[3 * num10 + k];
				for (int l = skinUnderCornerStart[num23]; l < skinUnderCornerStart[num23 + 1]; l++)
				{
					int num24 = skinUnderCornerTri[l];
					int num25 = 3 * num24;
					if ((k > 0 && (skinUnderTri[num25] == num14 || skinUnderTri[num25 + 1] == num14 || skinUnderTri[num25 + 2] == num14)) || (k > 1 && (skinUnderTri[num25] == num15 || skinUnderTri[num25 + 1] == num15 || skinUnderTri[num25 + 2] == num15)))
					{
						continue;
					}
					int num26 = ((num22 < 32) ? (1 << num22) : 0);
					num22++;
					int num27 = num24 * 17;
					if (skinUnderPlane[num27] == 0f)
					{
						continue;
					}
					float num28 = num7 - skinUnderPlane[num27 + 1];
					float num29 = num8 - skinUnderPlane[num27 + 2];
					float num30 = num9 - skinUnderPlane[num27 + 3];
					float num31 = skinUnderPlane[num27 + 4];
					float num32 = skinUnderPlane[num27 + 5];
					float num33 = skinUnderPlane[num27 + 6];
					float num34 = num28 * num31 + num29 * num32 + num30 * num33 + num19;
					if (num34 > 0f)
					{
						SkinUnderBary(skinUnderPlane, num27, num7, num8, num9, out var wa2, out var wb2, out var wc2);
						float num35 = (((num20 & num26) != 0) ? num : 0.1f);
						if (!(wa2 < 0f - num35) && !(wb2 < 0f - num35) && !(wc2 < 0f - num35))
						{
							num7 -= num31 * num34;
							num8 -= num32 * num34;
							num9 -= num33 * num34;
							num16 += num31 * num34;
							num17 += num32 * num34;
							num18 += num33 * num34;
							num21 |= num26;
						}
					}
				}
			}
			if (array != null)
			{
				array[i] = skinUnderCall;
				skinUnderWasTri[i] = num10;
				skinUnderWasMask[i] = num21;
			}
			if (num16 != 0f || num17 != 0f || num18 != 0f)
			{
				float num36 = Mathf.Sqrt(num16 * num16 + num17 * num17 + num18 * num18);
				float pullMax = vector2.magnitude + num2;
				if (num36 > pullMax)
				{
					float num37 = pullMax / num36;
					num16 *= num37;
					num17 *= num37;
					num18 *= num37;
				}
				skinUnderPull[num4] = new Vector3(vector3.x + num16, vector3.y + num17, vector3.z + num18);
			}
		}
	}

	private static void SkinUnderBary(float[] plane, int o, float px, float py, float pz, out float wa, out float wb, out float wc)
	{
		float num = px - plane[o + 1];
		float num2 = py - plane[o + 2];
		float num3 = pz - plane[o + 3];
		float num4 = num * plane[o + 7] + num2 * plane[o + 8] + num3 * plane[o + 9];
		float num5 = num * plane[o + 10] + num2 * plane[o + 11] + num3 * plane[o + 12];
		float num6 = plane[o + 13];
		float num7 = plane[o + 14];
		float num8 = plane[o + 15];
		float num9 = plane[o + 16];
		wb = (num8 * num4 - num7 * num5) * num9;
		wc = (num6 * num5 - num7 * num4) * num9;
		wa = 1f - wb - wc;
	}

	private static bool SkinUnderWrite(SbSkinApplier body, SbOriginalMeshData bodyOrig, int v)
	{
		int num = body.VertToLocalIdxArr[v];
		if (body.HasExclusions && body.ExcludedVert != null && num < body.ExcludedVert.Length && body.ExcludedVert[num])
		{
			return false;
		}
		int num2 = ((body.AskinRegionOfVert != null) ? body.AskinRegionOfVert[num] : (-1));
		Matrix4x4[] array = ((num2 >= 0 && body.SnapAskinInv != null && num2 < body.SnapAskinInv.Length) ? body.SnapAskinInv[num2] : null);
		int num3 = ((num2 >= 0) ? body.AskinLocalOfVert[num] : (-1));
		if (array == null || num3 < 0 || num3 >= array.Length)
		{
			return false;
		}
		Vector3 v2 = body.LastDispWorldAtVert[num] - body.SkinUnderPull[num];
		Vector3 vector = MulVector3x3(ref array[num3], v2);
		Vector3 vector2 = bodyOrig.BaseVertices[v];
		body.WorkVerts[v] = new Vector3(vector2.x + vector.x, vector2.y + vector.y, vector2.z + vector.z);
		return true;
	}

	internal static void SetClothSlot(SkinnedMeshRenderer smr, int slot)
	{
		if ((object)smr != null)
		{
			JoinPipelinedJobs();
			_clothSlot[smr] = slot;
		}
	}

	private static int ClothSlotOf(SkinnedMeshRenderer smr)
	{
		if ((object)smr == null || !_clothSlot.TryGetValue(smr, out var value))
		{
			return -1;
		}
		return value;
	}

	private static void ForgetClothSlot(SkinnedMeshRenderer smr)
	{
		if ((object)smr != null)
		{
			_clothSlot.Remove(smr);
		}
	}

	private static void UnderReleased(SkinnedMeshRenderer smr)
	{
		if ((object)smr == null || !_appliers.TryGetValue(smr, out var value) || value == null)
		{
			return;
		}
		foreach (SbSkinRegion region in value.Regions)
		{
			if (region != null)
			{
				region.UnderGone = true;
			}
		}
	}

	private static void ContactUnderTick(SbSkinApplier body)
	{
		if (body != null)
		{
			if (body.ContactClothOn)
			{
				body.ContactUnderHold = 0.5f;
			}
			else if (body.ContactUnderHold > 0f)
			{
				body.ContactUnderHold = Math.Max(0f, body.ContactUnderHold - body.ClothPassDt);
			}
		}
	}

	private static void ContactUnderFrame(SbSkinApplier body)
	{
		if (!ContactUnderEnabled || body == null || !body.Built || body.ContactDispAtVert == null)
		{
			return;
		}
		bool flag = body.ContactUnderHold > 0f;
		long timestamp = Stopwatch.GetTimestamp();
		long num = 0L;
		body.ContactUnderClock++;
		if (flag)
		{
			StatUnderPulled = 0;
		}
		try
		{
			for (int i = 0; i < _clothAppliersThisFrame.Count; i++)
			{
				SbSkinApplier sbSkinApplier = _clothAppliersThisFrame[i];
				if (sbSkinApplier == null || !sbSkinApplier.Built || sbSkinApplier.LastDispWorldAtVert == null || sbSkinApplier.VertToLocalIdxArr == null || sbSkinApplier.WorkVerts == null)
				{
					continue;
				}
				foreach (SbSkinRegion region in sbSkinApplier.Regions)
				{
					if (region != null && region.IsCloth && region.ClothFollowLocalIdx != null && region.ClothNbrStart != null && region.AskinCache != null && region.VertIdx != null && region.ClothFollowBodyVert0 != null && region.ClothFollowS0 != null)
					{
						switch (ClothSlotOf(region.Smr))
						{
						case 2:
						case 3:
							_uInR.Add(region);
							_uInG.Add(i);
							break;
						case 0:
						case 1:
							_uOutR.Add(region);
							_uOutG.Add(i);
							_uOutOf[region] = i;
							break;
						}
					}
				}
			}
			for (int j = 0; j < _uInR.Count; j++)
			{
				SbSkinRegion sbSkinRegion = _uInR[j];
				if (sbSkinRegion.UnderTried != null && sbSkinRegion.UnderTried.Count > 0)
				{
					foreach (SbSkinRegion item in sbSkinRegion.UnderTried)
					{
						if (item.UnderGone)
						{
							_uGone.Add(item);
						}
					}
					for (int k = 0; k < _uGone.Count; k++)
					{
						sbSkinRegion.UnderTried.Remove(_uGone[k]);
					}
					_uGone.Clear();
				}
				if (sbSkinRegion.UnderPairs == null)
				{
					continue;
				}
				for (int num2 = sbSkinRegion.UnderPairs.Count - 1; num2 >= 0; num2--)
				{
					if (sbSkinRegion.UnderPairs[num2].Outer.UnderGone)
					{
						sbSkinRegion.UnderPairs.RemoveAt(num2);
					}
				}
			}
			if (_uInR.Count == 0 || _uOutR.Count == 0)
			{
				return;
			}
			for (int l = 0; l < _uInR.Count; l++)
			{
				SbSkinRegion sbSkinRegion2 = _uInR[l];
				int num3 = _uInG[l];
				for (int m = 0; m < _uOutR.Count; m++)
				{
					if (_uOutG[m] == num3)
					{
						continue;
					}
					if (sbSkinRegion2.UnderTried == null)
					{
						sbSkinRegion2.UnderTried = new HashSet<SbSkinRegion>();
					}
					if (!sbSkinRegion2.UnderTried.Add(_uOutR[m]))
					{
						continue;
					}
					long timestamp2 = Stopwatch.GetTimestamp();
					SbUnderPairs sbUnderPairs = UnderPair(body, sbSkinRegion2, num3, _uOutR[m], _uOutG[m]);
					if (sbUnderPairs != null)
					{
						if (sbSkinRegion2.UnderPairs == null)
						{
							sbSkinRegion2.UnderPairs = new List<SbUnderPairs>();
						}
						sbSkinRegion2.UnderPairs.Add(sbUnderPairs);
					}
					long num4 = Stopwatch.GetTimestamp() - timestamp2;
					num += num4;
				}
				if (!flag || sbSkinRegion2.UnderPairs == null)
				{
					continue;
				}
				for (int n = 0; n < sbSkinRegion2.UnderPairs.Count; n++)
				{
					SbUnderPairs sbUnderPairs2 = sbSkinRegion2.UnderPairs[n];
					if (_uOutOf.TryGetValue(sbUnderPairs2.Outer, out var value))
					{
						StatUnderPulled += UnderPull(body, sbSkinRegion2, num3, sbUnderPairs2, value);
					}
				}
			}
		}
		finally
		{
			_uInR.Clear();
			_uInG.Clear();
			_uOutR.Clear();
			_uOutG.Clear();
			_uOutOf.Clear();
			_uGone.Clear();
			if (flag)
			{
				StatUnderMs += 0.05f * ((float)((double)(Stopwatch.GetTimestamp() - timestamp - num) * 1000.0 / (double)Stopwatch.Frequency) - StatUnderMs);
			}
		}
	}

	private static SbUnderPairs UnderPair(SbSkinApplier body, SbSkinRegion inner, int gi, SbSkinRegion outer, int go)
	{
		SbOriginalMeshData sbOriginalMeshData = _clothOrigsThisFrame[gi];
		SbOriginalMeshData sbOriginalMeshData2 = _clothOrigsThisFrame[go];
		if (sbOriginalMeshData == null || sbOriginalMeshData2 == null || sbOriginalMeshData.Vertices == null || sbOriginalMeshData2.Vertices == null || sbOriginalMeshData2.Triangles == null || outer.VertToLocalIdx == null)
		{
			return null;
		}
		int[] vertIdx = outer.VertIdx;
		int num = vertIdx.Length;
		if (outer.AskinCache.Length < num)
		{
			return null;
		}
		Vector3[] vertices = sbOriginalMeshData2.Vertices;
		int[] triangles = sbOriginalMeshData2.Triangles;
		Dictionary<int, int> vertToLocalIdx = outer.VertToLocalIdx;
		Stopwatch stopwatch = Stopwatch.StartNew();
		Vector3[] array = new Vector3[num];
		bool[] array2 = new bool[num];
		for (int i = 0; i < num; i++)
		{
			int num2 = vertIdx[i];
			if (num2 >= 0 && num2 < vertices.Length)
			{
				array[i] = outer.AskinCache[i].MultiplyPoint3x4(vertices[num2]);
				array2[i] = true;
			}
		}
		Dictionary<Vector3, int> weld = new Dictionary<Vector3, int>(ExactPosition.Instance);
		Dictionary<long, int> dictionary = new Dictionary<long, int>(MixedKey.Instance);
		List<int> list = new List<int>();
		List<int> list2 = new List<int>();
		for (int j = 0; j + 2 < triangles.Length; j += 3)
		{
			int num3 = triangles[j];
			int num4 = triangles[j + 1];
			int num5 = triangles[j + 2];
			if (num3 < 0 || num4 < 0 || num5 < 0 || num3 >= vertices.Length || num4 >= vertices.Length || num5 >= vertices.Length)
			{
				continue;
			}
			int value;
			bool flag = vertToLocalIdx.TryGetValue(num3, out value);
			int value2;
			bool flag2 = vertToLocalIdx.TryGetValue(num4, out value2);
			int value3;
			bool flag3 = vertToLocalIdx.TryGetValue(num5, out value3);
			if (flag || flag2 || flag3)
			{
				int num6 = UnderWeld(weld, vertices[num3]);
				int num7 = UnderWeld(weld, vertices[num4]);
				int num8 = UnderWeld(weld, vertices[num5]);
				UnderEdge(dictionary, num6, num7);
				UnderEdge(dictionary, num7, num8);
				UnderEdge(dictionary, num8, num6);
				if (flag && flag2 && flag3 && value < num && value2 < num && value3 < num && array2[value] && array2[value2] && array2[value3])
				{
					list.Add(value);
					list.Add(value2);
					list.Add(value3);
					list2.Add(num6);
					list2.Add(num7);
					list2.Add(num8);
				}
			}
		}
		int num9 = list.Count / 3;
		if (num9 == 0)
		{
			return null;
		}
		HashSet<int> hashSet = new HashSet<int>();
		foreach (KeyValuePair<long, int> item2 in dictionary)
		{
			if (item2.Value == 1)
			{
				hashSet.Add((int)(item2.Key >> 32));
				hashSet.Add((int)(item2.Key & 0xFFFFFFFFu));
			}
		}
		double totalMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
		float num10 = SbUnits.Len(0.015f);
		float num11 = SbUnits.Len(0.01f);
		float[] array3 = new float[4 * num9];
		float[] array4 = new float[4 * num9];
		Vector3 vector = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
		Vector3 lhs = -vector;
		for (int k = 0; k < num9; k++)
		{
			Vector3 vector2 = array[list[3 * k]];
			Vector3 vector3 = array[list[3 * k + 1]];
			Vector3 vector4 = array[list[3 * k + 2]];
			Vector3 vector5 = (vector2 + vector3 + vector4) * (1f / 3f);
			array3[4 * k] = vector5.x;
			array3[4 * k + 1] = vector5.y;
			array3[4 * k + 2] = vector5.z;
			array3[4 * k + 3] = Mathf.Max((vector2 - vector5).magnitude, Mathf.Max((vector3 - vector5).magnitude, (vector4 - vector5).magnitude));
			Vector3 vector6 = Vector3.Cross(vector3 - vector2, vector4 - vector2);
			float magnitude = vector6.magnitude;
			if (magnitude > 1E-12f)
			{
				vector6 /= magnitude;
				array4[4 * k] = vector6.x;
				array4[4 * k + 1] = vector6.y;
				array4[4 * k + 2] = vector6.z;
			}
			vector = Vector3.Min(vector, Vector3.Min(vector2, Vector3.Min(vector3, vector4)));
			lhs = Vector3.Max(lhs, Vector3.Max(vector2, Vector3.Max(vector3, vector4)));
		}
		int num12;
		int num13;
		int num14;
		while (true)
		{
			num12 = Mathf.FloorToInt((lhs.x - vector.x) / num11) + 1;
			num13 = Mathf.FloorToInt((lhs.y - vector.y) / num11) + 1;
			num14 = Mathf.FloorToInt((lhs.z - vector.z) / num11) + 1;
			if ((long)num12 * (long)num13 * num14 <= 2000000)
			{
				break;
			}
			num11 *= 2f;
		}
		int num15 = num12 * num13 * num14;
		int[] array5 = new int[num15 + 1];
		int[] array6 = null;
		List<int> list3 = new List<int>();
		for (int l = 0; l < 2; l++)
		{
			int[] array7 = null;
			if (l == 1)
			{
				array7 = (int[])array5.Clone();
				array6 = new int[array5[num15]];
			}
			for (int m = 0; m < num9; m++)
			{
				Vector3 lhs2 = array[list[3 * m]];
				Vector3 lhs3 = array[list[3 * m + 1]];
				Vector3 rhs = array[list[3 * m + 2]];
				Vector3 vector7 = Vector3.Min(lhs2, Vector3.Min(lhs3, rhs)) - vector;
				Vector3 vector8 = Vector3.Max(lhs2, Vector3.Max(lhs3, rhs)) - vector;
				int num16 = Mathf.Clamp(Mathf.FloorToInt(vector7.x / num11), 0, num12 - 1);
				int num17 = Mathf.Clamp(Mathf.FloorToInt(vector8.x / num11), 0, num12 - 1);
				int num18 = Mathf.Clamp(Mathf.FloorToInt(vector7.y / num11), 0, num13 - 1);
				int num19 = Mathf.Clamp(Mathf.FloorToInt(vector8.y / num11), 0, num13 - 1);
				int num20 = Mathf.Clamp(Mathf.FloorToInt(vector7.z / num11), 0, num14 - 1);
				int num21 = Mathf.Clamp(Mathf.FloorToInt(vector8.z / num11), 0, num14 - 1);
				if ((long)(num17 - num16 + 1) * (long)(num19 - num18 + 1) * (num21 - num20 + 1) > 4096)
				{
					if (l == 0)
					{
						list3.Add(m);
					}
					continue;
				}
				for (int n = num16; n <= num17; n++)
				{
					for (int num22 = num18; num22 <= num19; num22++)
					{
						for (int num23 = num20; num23 <= num21; num23++)
						{
							int num24 = (n * num13 + num22) * num14 + num23;
							if (l == 0)
							{
								array5[num24 + 1]++;
							}
							else
							{
								array6[array7[num24]++] = m;
							}
						}
					}
				}
			}
			if (l == 0)
			{
				for (int num25 = 0; num25 < num15; num25++)
				{
					array5[num25 + 1] += array5[num25];
				}
			}
		}
		double totalMilliseconds2 = stopwatch.Elapsed.TotalMilliseconds;
		float b = SbUnits.Len(0.0005f);
		int num26 = Mathf.Max(1, Mathf.CeilToInt(num10 / num11));
		int[] array8 = new int[num9];
		int num27 = 0;
		int[] array9 = new int[num9 + 1];
		float[] array10 = new float[num9 + 1];
		float num28 = 1E-05f * Mathf.Max(1f, Mathf.Max(Mathf.Abs(vector.x), Mathf.Max(Mathf.Abs(vector.y), Mathf.Abs(vector.z))));
		int[] clothFollowLocalIdx = inner.ClothFollowLocalIdx;
		int[] vertIdx2 = inner.VertIdx;
		List<int> list4 = new List<int>();
		List<int> list5 = new List<int>();
		List<float> list6 = new List<float>();
		List<float> list7 = new List<float>();
		List<float> list8 = new List<float>();
		List<float> list9 = new List<float>();
		for (int num29 = 0; num29 < clothFollowLocalIdx.Length; num29++)
		{
			int num30 = clothFollowLocalIdx[num29];
			if (num30 < 0 || num30 >= vertIdx2.Length || num30 >= inner.AskinCache.Length)
			{
				continue;
			}
			int num31 = vertIdx2[num30];
			if (num31 < 0 || num31 >= sbOriginalMeshData.Vertices.Length || !(inner.ClothFollowS0[num29] > 0f) || !BodyPureNow(body, inner.ClothFollowBodyVert0[num29], out var pure, out var _) || !BodyPureNow(body, inner.ClothFollowBodyVert1[num29], out var pure2, out var _) || !BodyPureNow(body, inner.ClothFollowBodyVert2[num29], out var pure3, out var _))
			{
				continue;
			}
			Vector3 rhs2 = Vector3.Cross(pure2 - pure, pure3 - pure) * inner.ClothFollowNSign;
			float magnitude2 = rhs2.magnitude;
			if (magnitude2 < 1E-12f)
			{
				continue;
			}
			rhs2 /= magnitude2;
			Vector3 vector9 = inner.AskinCache[num30].MultiplyPoint3x4(sbOriginalMeshData.Vertices[num31]);
			Vector3 vector10 = vector9 - vector;
			int num32 = Mathf.FloorToInt(vector10.x / num11);
			int num33 = Mathf.FloorToInt(vector10.y / num11);
			int num34 = Mathf.FloorToInt(vector10.z / num11);
			float num35 = num10;
			float num36 = 0f;
			float item = 1f;
			int num37 = -1;
			Vector3 vector11 = Vector3.zero;
			num27++;
			for (int num38 = 0; num38 < 3; num38++)
			{
				int num39 = num38 switch
				{
					1 => 1, 
					0 => 0, 
					_ => num26, 
				};
				int num40 = 0;
				int num41 = -1;
				float num42 = num35;
				if (num38 == 2 && num26 <= 1)
				{
					break;
				}
				int num43 = Math.Max(num32 - num39, 0);
				for (int num44 = Math.Min(num32 + num39, num12 - 1); num43 <= num44; num43++)
				{
					int num45 = Math.Max(num33 - num39, 0);
					for (int num46 = Math.Min(num33 + num39, num13 - 1); num45 <= num46; num45++)
					{
						int num47 = Math.Max(num34 - num39, 0);
						for (int num48 = Math.Min(num34 + num39, num14 - 1); num47 <= num48; num47++)
						{
							int num49 = Math.Abs(num43 - num32);
							int num50 = Math.Abs(num45 - num33);
							int num51 = Math.Abs(num47 - num34);
							if ((num38 == 1 && num49 == 0 && num50 == 0 && num51 == 0) || (num38 == 2 && num49 <= 1 && num50 <= 1 && num51 <= 1))
							{
								continue;
							}
							int num52 = (num43 * num13 + num45) * num14 + num47;
							int num53 = array5[num52];
							for (int num54 = array5[num52 + 1]; num53 < num54; num53++)
							{
								int num55 = array6[num53];
								if (array8[num55] == num27)
								{
									continue;
								}
								array8[num55] = num27;
								float num56 = vector9.x - array3[4 * num55];
								float num57 = vector9.y - array3[4 * num55 + 1];
								float num58 = vector9.z - array3[4 * num55 + 2];
								float num59 = num35 + array3[4 * num55 + 3];
								float num60 = num56 * num56 + num57 * num57 + num58 * num58;
								if (!(num60 < num59 * num59))
								{
									continue;
								}
								Vector3 vector12 = array[list[3 * num55]];
								float num61 = Mathf.Sqrt(num60) - array3[4 * num55 + 3];
								float num62 = (vector9.x - vector12.x) * array4[4 * num55] + (vector9.y - vector12.y) * array4[4 * num55 + 1] + (vector9.z - vector12.z) * array4[4 * num55 + 2];
								if (num62 < 0f)
								{
									num62 = 0f - num62;
								}
								if (num62 > num61)
								{
									num61 = num62;
								}
								num61 -= num28;
								if (num61 < num35)
								{
									array9[num40] = num55;
									array10[num40] = num61;
									if (num61 < num42)
									{
										num42 = num61;
										num41 = num40;
									}
									num40++;
								}
							}
						}
					}
				}
				if (num38 == 0)
				{
					for (int num63 = 0; num63 < list3.Count; num63++)
					{
						int num64 = list3[num63];
						if (array8[num64] != num27)
						{
							array8[num64] = num27;
							array9[num40] = num64;
							array10[num40] = 0f;
							if (num41 < 0 || 0f < num42)
							{
								num42 = 0f;
								num41 = num40;
							}
							num40++;
						}
					}
				}
				for (int num65 = -1; num65 < num40; num65++)
				{
					int num66 = ((num65 < 0) ? num41 : num65);
					if (num66 < 0 || (num65 >= 0 && num66 == num41) || !(array10[num66] < num35))
					{
						continue;
					}
					int num67 = array9[num66];
					Vector3 vector13 = array[list[3 * num67]];
					Vector3 vector14 = array[list[3 * num67 + 1]];
					Vector3 vector15 = array[list[3 * num67 + 2]];
					Vector3 bary;
					float num68 = ClosestOnTriangle(vector9, vector13, vector14, vector15, out bary);
					if (!(num68 < num35) || OnGarmentEdge(bary, list2[3 * num67], list2[3 * num67 + 1], list2[3 * num67 + 2], dictionary, hashSet))
					{
						continue;
					}
					Vector3 vector16 = Vector3.Cross(vector14 - vector13, vector15 - vector13);
					float magnitude3 = vector16.magnitude;
					if (!(magnitude3 < 1E-12f))
					{
						vector16 /= magnitude3;
						float num69 = ((Vector3.Dot(vector16, rhs2) >= 0f) ? 1f : (-1f));
						float num70 = Vector3.Dot(vector9 - (vector13 * bary.x + vector14 * bary.y + vector15 * bary.z), vector16) * num69;
						if (!(num70 > -0.9f * num68))
						{
							num35 = num68;
							num37 = num67;
							vector11 = bary;
							num36 = num70;
							item = num69;
						}
					}
				}
				if (num38 == 0 && num37 >= 0)
				{
					float a = Mathf.Min(vector10.x - (float)num32 * num11, (float)(num32 + 1) * num11 - vector10.x);
					float a2 = Mathf.Min(vector10.y - (float)num33 * num11, (float)(num33 + 1) * num11 - vector10.y);
					float b2 = Mathf.Min(vector10.z - (float)num34 * num11, (float)(num34 + 1) * num11 - vector10.z);
					if (num35 <= Mathf.Min(a, Mathf.Min(a2, b2)))
					{
						break;
					}
				}
				if (num38 == 1 && num37 >= 0 && num35 <= num11)
				{
					break;
				}
			}
			if (num37 >= 0)
			{
				list4.Add(num29);
				list5.Add(list[3 * num37]);
				list5.Add(list[3 * num37 + 1]);
				list5.Add(list[3 * num37 + 2]);
				list6.Add(vector11.x);
				list6.Add(vector11.y);
				list6.Add(vector11.z);
				list7.Add(item);
				list8.Add(Mathf.Min(0f - num36, b));
				list9.Add(Mathf.Sqrt(Mathf.Max(0f, num35 * num35 - num36 * num36)));
			}
		}
		StatUnderPairPhases = "faces " + num9 + " " + totalMilliseconds.ToString("F1") + " ms, grid " + num12 + "x" + num13 + "x" + num14 + " " + (totalMilliseconds2 - totalMilliseconds).ToString("F1") + " ms, search " + clothFollowLocalIdx.Length + " points " + (stopwatch.Elapsed.TotalMilliseconds - totalMilliseconds2).ToString("F1") + " ms, pairs " + list4.Count;
		if (list4.Count == 0)
		{
			return null;
		}
		return new SbUnderPairs
		{
			Outer = outer,
			J = list4.ToArray(),
			Corner = list5.ToArray(),
			Bary = list6.ToArray(),
			Sign = list7.ToArray(),
			Keep = list8.ToArray(),
			Slide = list9.ToArray()
		};
	}

	private static int UnderWeld(Dictionary<Vector3, int> weld, Vector3 v)
	{
		if (!weld.TryGetValue(v, out var value))
		{
			value = (weld[v] = weld.Count);
		}
		return value;
	}

	private static void UnderEdge(Dictionary<long, int> use, int a, int b)
	{
		long key = EdgeKey(a, b);
		use.TryGetValue(key, out var value);
		use[key] = value + 1;
	}

	private static int UnderPull(SbSkinApplier body, SbSkinRegion inner, int gi, SbUnderPairs p, int go)
	{
		SbSkinApplier sbSkinApplier = _clothAppliersThisFrame[gi];
		SbOriginalMeshData sbOriginalMeshData = _clothOrigsThisFrame[gi];
		SbSkinApplier sbSkinApplier2 = _clothAppliersThisFrame[go];
		SbOriginalMeshData sbOriginalMeshData2 = _clothOrigsThisFrame[go];
		SbSkinRegion outer = p.Outer;
		if (sbOriginalMeshData == null || sbOriginalMeshData2 == null || outer.VertIdx == null || outer.AskinCache == null)
		{
			return 0;
		}
		Vector3[] lastDispWorldAtVert = sbSkinApplier.LastDispWorldAtVert;
		int[] vertToLocalIdxArr = sbSkinApplier.VertToLocalIdxArr;
		Vector3[] lastDispWorldAtVert2 = sbSkinApplier2.LastDispWorldAtVert;
		int[] vertToLocalIdxArr2 = sbSkinApplier2.VertToLocalIdxArr;
		int[] clothFollowLocalIdx = inner.ClothFollowLocalIdx;
		int[] vertIdx = inner.VertIdx;
		int[] vertIdx2 = outer.VertIdx;
		int num = Math.Min(vertIdx2.Length, outer.AskinCache.Length);
		float num2 = SbUnits.Len(0.01f);
		float b = SbUnits.Len(0.05f);
		int contactUnderClock = body.ContactUnderClock;
		int num3 = 0;
		for (int i = 0; i < p.J.Length; i++)
		{
			int num4 = p.J[i];
			if (num4 >= clothFollowLocalIdx.Length)
			{
				continue;
			}
			int num5 = clothFollowLocalIdx[num4];
			if (num5 < 0 || num5 >= vertIdx.Length || num5 >= inner.AskinCache.Length)
			{
				continue;
			}
			int num6 = vertIdx[num5];
			if (num6 < 0 || num6 >= vertToLocalIdxArr.Length || num6 >= sbOriginalMeshData.Vertices.Length)
			{
				continue;
			}
			int num7 = vertToLocalIdxArr[num6];
			if (num7 < 0 || num7 >= lastDispWorldAtVert.Length)
			{
				continue;
			}
			int num8 = p.Corner[3 * i];
			int num9 = p.Corner[3 * i + 1];
			int num10 = p.Corner[3 * i + 2];
			if (num8 >= num || num9 >= num || num10 >= num)
			{
				continue;
			}
			int num11 = vertIdx2[num8];
			int num12 = vertIdx2[num9];
			int num13 = vertIdx2[num10];
			if (num11 < 0 || num12 < 0 || num13 < 0 || num11 >= sbOriginalMeshData2.Vertices.Length || num12 >= sbOriginalMeshData2.Vertices.Length || num13 >= sbOriginalMeshData2.Vertices.Length)
			{
				continue;
			}
			Vector3 vector = UnderDispOf(lastDispWorldAtVert2, vertToLocalIdxArr2, num11);
			Vector3 vector2 = UnderDispOf(lastDispWorldAtVert2, vertToLocalIdxArr2, num12);
			Vector3 vector3 = UnderDispOf(lastDispWorldAtVert2, vertToLocalIdxArr2, num13);
			Vector3 vector4 = lastDispWorldAtVert[num7];
			if (vector4.x == 0f && vector4.y == 0f && vector4.z == 0f && vector.x == 0f && vector.y == 0f && vector.z == 0f && vector2.x == 0f && vector2.y == 0f && vector2.z == 0f && vector3.x == 0f && vector3.y == 0f && vector3.z == 0f)
			{
				continue;
			}
			float num14 = p.Bary[3 * i];
			float num15 = p.Bary[3 * i + 1];
			float num16 = p.Bary[3 * i + 2];
			float num17 = p.Keep[i];
			Vector3 vector5 = UnderPureOf(inner, sbOriginalMeshData, num5, contactUnderClock) + vector4;
			Vector3 vector6 = UnderPureOf(outer, sbOriginalMeshData2, num8, contactUnderClock) + vector;
			Vector3 vector7 = UnderPureOf(outer, sbOriginalMeshData2, num9, contactUnderClock) + vector2;
			Vector3 vector8 = UnderPureOf(outer, sbOriginalMeshData2, num10, contactUnderClock) + vector3;
			Vector3 vector9 = Vector3.Cross(vector7 - vector6, vector8 - vector6);
			float magnitude = vector9.magnitude;
			if (magnitude < 1E-12f)
			{
				continue;
			}
			vector9 *= p.Sign[i] / magnitude;
			Vector3 lhs = vector5 - (vector6 * num14 + vector7 * num15 + vector8 * num16);
			float num18 = Vector3.Dot(lhs, vector9);
			if (!(num18 > 0f - num17))
			{
				continue;
			}
			float num19 = p.Slide[i] + num2;
			if (!(lhs.sqrMagnitude - num18 * num18 > num19 * num19))
			{
				float num20 = UnderSkinRoom(body, inner, num4, vector5, vector9, Mathf.Min(num18 + num17, b));
				if (num20 > 0f)
				{
					vector4 -= vector9 * num20;
					lastDispWorldAtVert[num7] = vector4;
					sbSkinApplier.WorkVerts[num6] = sbOriginalMeshData.BaseVertices[num6] + InverseSkinVector(ref inner.AskinCache[num5], vector4);
					num3++;
				}
			}
		}
		return num3;
	}

	private static Vector3 UnderPureOf(SbSkinRegion r, SbOriginalMeshData orig, int li, int clock)
	{
		Vector3[] array = r.UnderPure;
		int[] array2 = r.UnderPureClock;
		if (array == null || array.Length != r.VertIdx.Length)
		{
			array = (r.UnderPure = new Vector3[r.VertIdx.Length]);
			array2 = (r.UnderPureClock = new int[array.Length]);
			for (int i = 0; i < array2.Length; i++)
			{
				array2[i] = int.MinValue;
			}
		}
		if (array2[li] != clock)
		{
			array[li] = r.AskinCache[li].MultiplyPoint3x4(orig.Vertices[r.VertIdx[li]]);
			array2[li] = clock;
		}
		return array[li];
	}

	private static Vector3 UnderDispOf(Vector3[] disp, int[] v2l, int meshV)
	{
		if (meshV < 0 || meshV >= v2l.Length)
		{
			return Vector3.zero;
		}
		int num = v2l[meshV];
		if (num < 0 || num >= disp.Length)
		{
			return Vector3.zero;
		}
		return disp[num];
	}

	private static float UnderSkinRoom(SbSkinApplier body, SbSkinRegion r, int j, Vector3 p, Vector3 n, float pull)
	{
		if (!BodyPureNow(body, r.ClothFollowBodyVert0[j], out var pure, out var displacement) || !BodyPureNow(body, r.ClothFollowBodyVert1[j], out var b, out var db) || !BodyPureNow(body, r.ClothFollowBodyVert2[j], out var c, out var dc))
		{
			return 0f;
		}
		pure += displacement;
		b += db;
		c += dc;
		if (body.ContactClothOn && body.ContactFineAtVert != null)
		{
			ContactSkinShown(body, r, j, ref pure, ref b, ref c, ref displacement, ref db, ref dc);
		}
		Vector3 rhs = Vector3.Cross(b - pure, c - pure) * r.ClothFollowNSign;
		float magnitude = rhs.magnitude;
		if (magnitude < 1E-12f)
		{
			return 0f;
		}
		rhs /= magnitude;
		float num = Vector3.Dot(p - (pure * r.ClothFollowW0[j] + b * r.ClothFollowW1[j] + c * r.ClothFollowW2[j]), rhs);
		float num2 = Mathf.Min(Mathf.Max(num, 0f), SbUnits.Len(0.0005f));
		float num3 = Vector3.Dot(n, rhs);
		if (num3 > 0.001f)
		{
			pull = Mathf.Min(pull, (num - num2) / num3);
		}
		return pull;
	}
}
