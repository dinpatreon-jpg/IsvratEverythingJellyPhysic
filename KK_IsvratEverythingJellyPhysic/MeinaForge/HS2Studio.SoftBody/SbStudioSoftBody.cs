using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// Studio Soft Body (org.codex.koikatsu.studiosoftbody), another plugin for
/// soft breasts: on a character it is switched on for it lays its own copy
/// of her body mesh on the renderer and deforms that, and when it lets go it
/// puts back the mesh it found there. Two plugins on one body mesh undo each
/// other's work, so a character it has stands paused here
/// (SbChara.StudioSoftBodyHolds) until it lets her go. Only read: its list
/// of characters (its plugin's bodies, each with Root, her ChaControl's
/// transform) and the names of its mesh copies; nothing of it is changed.
/// </summary>
internal static class SbStudioSoftBody
{
	internal const string Guid = "org.codex.koikatsu.studiosoftbody";

	/// <summary>The name ends of its copies of a body and a garment.</summary>
	private const string BodyTag = " [C2 external deformation research]";

	private const string GarmentTag = " [soft body garment follow]";

	private static BaseUnityPlugin plugin;

	private static FieldInfo bodiesField;

	private static FieldInfo rootField;

	private static bool listUnreadable;

	private static float nextLook;

	private static float nextRead;

	/// <summary>Its characters, read at most five times a second.</summary>
	private static readonly List<Transform> held = new List<Transform>(2);

	private static readonly Dictionary<int, bool> theirs = new Dictionary<int, bool>();

	private sealed class Parked
	{
		internal SkinnedMeshRenderer Smr;

		internal Mesh Ours;

		internal Mesh Original;
	}

	private static readonly List<Parked> parked = new List<Parked>();

	/// <summary>Whether Studio Soft Body is loaded (looked for every 2 s until
	/// it is found).</summary>
	internal static bool Present
	{
		get
		{
			if (plugin != null)
			{
				return true;
			}
			float now = Time.unscaledTime;
			if (now < nextLook)
			{
				return false;
			}
			nextLook = now + 2f;
			if (!BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(Guid, out var info) || info == null || info.Instance == null)
			{
				return false;
			}
			plugin = info.Instance;
			BindList();
			SbMain.Log.LogInfo("[SoftBody] Studio Soft Body " + ((info.Metadata != null) ? info.Metadata.Version.ToString() : "?") + " found: a character it is switched on for stands paused here until it lets her go" + (listUnreadable ? " (its character list cannot be read in this version - the body mesh it lays on her is watched instead)" : ""));
			return true;
		}
	}

	private static void BindList()
	{
		bodiesField = null;
		rootField = null;
		try
		{
			Type type = plugin.GetType();
			FieldInfo field = type.GetField("bodies", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null && typeof(IList).IsAssignableFrom(field.FieldType) && field.FieldType.IsGenericType)
			{
				Type[] args = field.FieldType.GetGenericArguments();
				FieldInfo root = (args.Length == 1) ? args[0].GetField("Root", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) : null;
				if (root != null && root.FieldType == typeof(Transform))
				{
					bodiesField = field;
					rootField = root;
				}
			}
		}
		catch (Exception)
		{
			bodiesField = null;
			rootField = null;
		}
		listUnreadable = bodiesField == null || rootField == null;
	}

	/// <summary>Whether Studio Soft Body has the character whose ChaControl
	/// is cha (its list) or lies on her body renderer (its mesh copy).</summary>
	internal static bool Holds(ChaControl cha, SkinnedMeshRenderer body)
	{
		if (cha == null || !Present)
		{
			return false;
		}
		ReadList();
		Transform t = cha.transform;
		for (int i = 0; i < held.Count; i++)
		{
			if (held[i] == t)
			{
				return true;
			}
		}
		return body != null && IsTheirs(body.sharedMesh);
	}

	private static void ReadList()
	{
		float now = Time.unscaledTime;
		if (listUnreadable || now < nextRead)
		{
			return;
		}
		nextRead = now + 0.2f;
		held.Clear();
		if (plugin == null || !plugin.isActiveAndEnabled)
		{
			return;
		}
		try
		{
			if (bodiesField.GetValue(plugin) is IList list)
			{
				for (int i = 0; i < list.Count; i++)
				{
					object b = list[i];
					Transform root = (b != null) ? (rootField.GetValue(b) as Transform) : null;
					if (root != null)
					{
						held.Add(root);
					}
				}
			}
		}
		catch (Exception ex)
		{
			listUnreadable = true;
			held.Clear();
			SbMain.Log.LogInfo("[SoftBody] Studio Soft Body's character list could not be read (" + ex.GetType().Name + "): the body mesh it lays on a character is watched instead");
		}
	}

	/// <summary>Whether mesh is a Studio Soft Body copy (by its name, read
	/// once per mesh).</summary>
	internal static bool IsTheirs(Mesh mesh)
	{
		if (mesh == null || plugin == null)
		{
			return false;
		}
		int id = mesh.GetInstanceID();
		if (theirs.TryGetValue(id, out var value))
		{
			return value;
		}
		if (theirs.Count > 512)
		{
			theirs.Clear();
		}
		string name = mesh.name;
		value = name != null && (name.EndsWith(BodyTag, StringComparison.Ordinal) || name.EndsWith(GarmentTag, StringComparison.Ordinal));
		theirs[id] = value;
		return value;
	}

	/// <summary>
	/// Whether ours (a mesh of this plugin's that smr drew) must be kept
	/// instead of destroyed: Studio Soft Body holds smr now and may have taken
	/// ours as the mesh it puts back when it lets go - destroyed, the
	/// character would be left without that part. Kept until it lets go
	/// (Sweep); original is the game's own mesh, put back then.
	/// </summary>
	internal static bool Keep(SkinnedMeshRenderer smr, Mesh ours, Mesh original)
	{
		if (smr == null || ours == null || !IsTheirs(smr.sharedMesh))
		{
			return false;
		}
		for (int i = 0; i < parked.Count; i++)
		{
			if (parked[i].Ours == ours)
			{
				return true;
			}
		}
		parked.Add(new Parked
		{
			Smr = smr,
			Ours = ours,
			Original = original
		});
		SbMain.Log.LogInfo("[SoftBody] " + smr.name + ": Studio Soft Body holds it - this plugin's mesh is kept for it to put back, not destroyed");
		return true;
	}

	/// <summary>
	/// Once Studio Soft Body lets go of a renderer: the mesh it put back is
	/// this plugin's kept one - the game's own goes back in its place - or
	/// another, and the kept one is not needed. Every frame while anything
	/// is kept (SbMain.Update) and before a character it let go builds again.
	/// </summary>
	internal static void Sweep()
	{
		for (int i = parked.Count - 1; i >= 0; i--)
		{
			Parked p = parked[i];
			if (p.Ours == null)
			{
				parked.RemoveAt(i);
				continue;
			}
			if (p.Smr == null)
			{
				UnityEngine.Object.Destroy(p.Ours);
				parked.RemoveAt(i);
				continue;
			}
			Mesh now = p.Smr.sharedMesh;
			if (IsTheirs(now))
			{
				continue;
			}
			parked.RemoveAt(i);
			if (now != p.Ours)
			{
				UnityEngine.Object.Destroy(p.Ours);
				continue;
			}
			if (p.Original == null)
			{
				SbMain.Log.LogInfo("[SoftBody] " + p.Smr.name + ": Studio Soft Body let go and put back this plugin's mesh; the game's own is gone, so that one stays");
				continue;
			}
			p.Smr.sharedMesh = p.Original;
			UnityEngine.Object.Destroy(p.Ours);
			MfNodesFollow.MeshSwapped(p.Smr);
			SbRenderSync.SyncForBody(p.Smr);
			SbMain.Log.LogInfo("[SoftBody] " + p.Smr.name + ": Studio Soft Body let go - the game's own mesh is back in place of the one this plugin kept for it");
		}
	}
}
