using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// Recording. A frame-by-frame recorder (VideoExport and the like) sets
/// Time.captureFramerate: game time then steps by exactly 1/fps a frame,
/// however long the frame takes to draw and save. The physics runs on game
/// time in substeps of fixed length and gives the same motion at any frame
/// rate, live or recorded. While a recorder holds the clock, what saves
/// frame time at the cost of showing the flesh a frame late or at half
/// rate is off as well, since a frame's cost does not show in the result:
/// every character is solved every frame (no reduced-rate far solve), a
/// solve that is not done at the frame's end is waited for, and the flesh
/// is shown in the frame it is solved for (Contact > Same frame for
/// everyone).
/// </summary>
internal static class SbClock
{
	/// <summary>The longest frame the physics follows in full live: past it
	/// (a hitch, a load) the rest of the time is let go rather than solved
	/// as one leap.</summary>
	internal const float LongestLive = 0.1f;

	/// <summary>The longest frame the physics follows in full while a
	/// recorder holds the clock: its frames are never hitches, so a
	/// recording at as few as 4 frames a second keeps the scene's
	/// time.</summary>
	internal const float LongestCapture = 0.25f;

	/// <summary>The longest frame the physics follows in full now (the
	/// solver threads read it too).</summary>
	internal static float Longest => Capturing ? LongestCapture : LongestLive;

	/// <summary>No solve span is longer than this: the caller bounds it at
	/// the longest frame followed plus at most one substep of its part's
	/// rate (SbVolume.GridSteps); a longer one is a broken value.</summary>
	internal const float LongestSpan = 0.5f;

	/// <summary>A recorder holds the clock (read on the main thread once a
	/// frame, SbMain.Update; the solver threads read this copy).</summary>
	internal static volatile bool Capturing;

	/// <summary>This frame's time, whatever Time.timeScale says: the
	/// recorder's step while recording, the frame's own real time
	/// otherwise.</summary>
	internal static float UnscaledDelta
	{
		get
		{
			int fps = Time.captureFramerate;
			return (fps > 0) ? (1f / (float)fps) : Time.unscaledDeltaTime;
		}
	}

	private static int _recFrames;

	private static float _recRealStart;

	internal static void Frame()
	{
		bool capturing = Time.captureFramerate > 0;
		if (capturing != Capturing)
		{
			LogRecording(capturing);
		}
		if (capturing)
		{
			_recFrames++;
		}
		Capturing = capturing;
	}

	/// <summary>Debug mode: a recorder took or let go of the clock - when,
	/// at what rate, and how fast it really drew (the log then says which
	/// lines came from the recording).</summary>
	private static void LogRecording(bool start)
	{
		float now = Time.realtimeSinceStartup;
		if (start)
		{
			_recFrames = 0;
			_recRealStart = now;
			SbMain.LogDetail("[SoftBody][Rec] recording started: game time steps 1/" + Time.captureFramerate + " s a frame (frame " + Time.frameCount + ")");
			return;
		}
		float real = Mathf.Max(1E-04f, now - _recRealStart);
		SbMain.LogDetail("[SoftBody][Rec] recording stopped: " + _recFrames + " frames, " + (_recFrames / real).ToString("F1") + " drawn a second (frame " + Time.frameCount + ")");
	}
}
