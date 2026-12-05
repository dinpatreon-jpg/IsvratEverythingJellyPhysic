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

	/// <summary>1.0.7: the vertices last uploaded, the mesh they went to and
	/// its write count then - an unchanged body (1.0.16: or garment) is not
	/// uploaded again.</summary>
	internal Vector3[] UploadedVerts;

	internal Mesh UploadedMesh;

	internal int UploadedWrites = -1;

	/// <summary>1.0.16: a garment's last upload carried its normals too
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

	internal SbSkin.SbSkinUnderGroups SkinUnderGroups;

	internal int ContactUnderHold;

	internal int ContactUnderClock;
}
