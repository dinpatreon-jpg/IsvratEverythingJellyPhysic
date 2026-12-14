using System;
using System.Diagnostics;
using UnityEngine;

namespace HS2Studio.SoftBody;

[DefaultExecutionOrder(int.MaxValue)]
internal sealed class SbFrameEnd : MonoBehaviour
{
	private static SbFrameEnd _instance;

	internal static void Ensure()
	{
		if (!(_instance != null))
		{
			GameObject obj = new GameObject("HS2Studio_SoftBody_FrameEnd");
			UnityEngine.Object.DontDestroyOnLoad(obj);
			_instance = obj.AddComponent<SbFrameEnd>();
		}
	}

	private void LateUpdate()
	{
		long timestamp = Stopwatch.GetTimestamp();
		try
		{
			SbRig.LateUpdateFallback();
		}
		catch (Exception e)
		{
			SbMain.LogThrottledException("SbFrameEnd.LateUpdate", e);
		}
		try
		{
			SbSkin.FinishSameFrameJobs();
		}
		catch (Exception e3)
		{
			SbMain.LogThrottledException("SbFrameEnd.SameFrame", e3);
		}
		SbRig.NoteFrameEnd((float)((double)(Stopwatch.GetTimestamp() - timestamp) * 1000.0 / (double)Stopwatch.Frequency));
		try
		{
			SbRig.OffCheckCompare();
		}
		catch (Exception e2)
		{
			SbMain.LogThrottledException("SbFrameEnd.OffCheck", e2);
		}
		MfNodesFollow.FrameEnd();
	}
}
