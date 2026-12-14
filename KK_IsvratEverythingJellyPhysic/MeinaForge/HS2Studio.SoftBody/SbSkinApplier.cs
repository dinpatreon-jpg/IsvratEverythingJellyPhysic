using System.Collections.Generic;
using UnityEngine;

namespace HS2Studio.SoftBody;

internal sealed class SbSkinApplier
{
	internal SkinnedMeshRenderer Smr;

	internal bool IsCloth;

	internal readonly List<SbSkinRegion> Regions = new List<SbSkinRegion>();

	internal Vector3[] WorkVerts;

	internal Vector3[] WorkNormals;

	internal Vector4[] WorkTangents;

	internal SbSkinnedNormals ClothNormals;

	internal SbSkinnedNormals BodyNormals;

	internal int[] AffectedTriVerts;

	internal int[] AffectedVertList;

	internal int[] VertToLocalIdxArr;

	internal int[] ShellCsrStart;

	internal int[] ShellEntryRegion;

	internal int[] ShellEntryParticle;

	internal float[] ShellEntryWeight;

	internal float[] ShellBoundaryWeight;

	internal int[] BandAi;

	internal int[] BandPrev;

	internal int[] BandRef;

	internal int[] BandMemberAi;

	internal int[] BandMemberNode;

	internal float[] BandEdge;

	internal float[] BandRefLen;

	internal float[] BandDist;

	internal float[] BandWeight;

	internal float BandWidth;

	internal float BandScale;

	internal int[] FieldVertOfLocal;

	internal Vector3[][] SnapShellDisp;

	internal Vector3[][] SnapShellMorph;

	internal SbTissueField[] SnapTissueField;

	internal bool[][] SnapShellActive;

	internal bool WasActiveLastFrame = true;

	/// <summary>The vertices last uploaded, the mesh they went to and
	/// its write count then - an unchanged body or garment is not
	/// uploaded again.</summary>
	internal Vector3[] UploadedVerts;

	internal Mesh UploadedMesh;

	internal int UploadedWrites = -1;

	/// <summary>A garment's last upload carried its normals too
	/// (garment normals go up every other frame).</summary>
	internal bool UploadedNormals;

	internal int ContactCooldown;

	internal volatile bool ForceFullWrite;

	internal bool[] ShellVertRescued;

	internal float BindToWorldScaleForDiag = 1f;

	internal int[] AskinRegionOfVert;

	internal int[] AskinLocalOfVert;

	internal int AskinTableSignature = -1;

	internal Matrix4x4[][] SnapAskin;

	internal Matrix4x4[][] SnapAskinInv;

	internal Vector3[] LastDispWorldAtVert;

	internal bool Built;

	internal float LastMaxDispMm;

	internal int DispStamp;

	internal int ClothMaxStamp = -1;

	internal float ClothMaxUnits;

	/// <summary>The body split into 64 areas of neighbouring points for the
	/// garment field (SbSkin.RunClothField): each body point's area. A
	/// garment row whose areas did not change keeps its field.</summary>
	internal byte[] ClothAreaOf;

	internal int ClothAreaSig = -1;

	/// <summary>The body's motion and fine contact as the garment field
	/// stage last read them, to find the areas that changed.</summary>
	internal Vector3[] ClothSeenDisp;

	internal Vector3[] ClothSeenFine;

	internal bool ClothSeenOk;

	internal bool ClothSeenContactOn;

	/// <summary>Garment field stage runs so far (SbClothRows.LastRun).</summary>
	internal int ClothFieldRun;

	/// <summary>Garment field rows seen and walked, and body points read, in
	/// the diagnostics window.</summary>
	internal long ClothFieldRows;

	internal long ClothFieldWalked;

	internal long ClothFieldPoints;

	internal Vector3[] ContactDispAtVert;

	internal Vector3[] ContactFineAtVert;

	internal Vector3[] ContactShownDisp;

	internal byte[] ContactBreastCount;

	internal float ContactShownMax;

	internal bool ContactClothOn;

	internal float ContactArmKeepT;

	internal int ClothFollowVertCount;

	internal int ClothTotalVertCount;

	internal bool ClothLowImpact;

	internal float PerfAccumMs;

	internal int PerfAccumFrames;

	internal int ClothDispClampCountInWindow;

	internal float ClothPeakDispBeforeClampMm;

	internal bool[] ExcludedVert;

	internal bool HasExclusions;

	internal int[][] SeamGroups;

	internal int SeamDuplicateVertCount;

	internal int[] SeamGroupRep;

	internal bool[] NormalDeformed;

	internal bool[] MovedVertByMesh;

	internal int LastNormalTriangles;

	internal bool[] TangentDeformed;

	internal int LastTangentTriangles;

	internal int[] TriAdjStart;

	internal int[] TriAdjBase;

	internal int[] SeamGroupOfVert;

	internal bool[] RegionEnabled;

	internal Vector3[] VerifyVerts;

	internal Vector3[] VerifyNormals;

	internal float VerifyMaxVertMmInWindow = -1f;

	internal float VerifyMaxNormalDegInWindow = -1f;

	internal float VerifyMaxPureSkinMmInWindow = -1f;

	internal bool VerifyRan;

	internal int SkinUnderCalls;

	internal int SkinUnderSeenFrame = int.MinValue;

	internal Vector3[] SkinUnderPull;

	internal bool[] SkinUnderMark;

	internal List<int> SkinUnderPulled = new List<int>();

	internal List<int> SkinUnderPrev = new List<int>();

	/// <summary>Scratch of SbSkin.SkinUnderSpread by local vertex: the hold
	/// carried out from the held skin, how many inner neighbours carried it
	/// and the call that reached it last (SkinUnderSpreadCall); the ring
	/// being reached and the one it is reached from.</summary>
	internal Vector3[] SkinUnderSrc;

	internal int[] SkinUnderHits;

	internal int[] SkinUnderSeen;

	internal int SkinUnderSpreadCall;

	internal List<int> SkinUnderFront = new List<int>();

	internal List<int> SkinUnderNext = new List<int>();

	internal SbSkin.SbSkinUnderGroups SkinUnderGroups;

	/// <summary>Seconds the garment under a garment is still held after the
	/// touch on it ends (ContactUnderTick).</summary>
	internal float ContactUnderHold;

	/// <summary>Game seconds of this body's solves, summed on the main thread
	/// before each solve; ClothClockAt is the sum the clothes last ran at.
	/// Their difference is the time one clothes pass stands for, whatever
	/// the frame rate, the stride or the clothes interval.</summary>
	internal double ClothClock;

	internal double ClothClockAt = -1.0;

	internal float ClothPassDt;

	internal int ContactUnderClock;
}
