using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// BreastPhysicsController (com.snw.bepinex.breastphysicscontroller) tunes
/// the game's breast and butt DynamicBone_Ver02 of a character it is enabled
/// for: before it writes its own gravity and bone values it keeps the game's
/// (its ParamBackup), and puts them back when it is switched off. Where this
/// plugin moves a part, that DynamicBone does not run, so its values reach
/// only the rest shape and gravity read here (SbAuthoredShape.Apply,
/// SbBulk.CapturePose); there the game's own values are used, read from that
/// kept copy, so the part keeps its shape and its motion is not restarted by
/// a change in that plugin's window. With the part off here the DynamicBone
/// runs again, with that plugin's values. Only read; nothing of it is changed.
/// </summary>
internal static class SbBreastPhysicsController
{
	internal const string Guid = "com.snw.bepinex.breastphysicscontroller";

	private static BaseUnityPlugin plugin;

	private static float nextLook;

	private static bool unreadable;

	private static Type controllerType;

	private static FieldInfo backupField;

	private static PropertyInfo bustTaken;

	private static PropertyInfo hipTaken;

	private static FieldInfo bustField;

	private static FieldInfo hipField;

	private static FieldInfo bustGravity;

	private static FieldInfo hipGravity;

	private static Func<object, object> bustParticles;

	private static Func<object, object> hipParticles;

	private static FieldInfo boneElasticity;

	private static FieldInfo boneStiffness;

	/// <summary>Whether BreastPhysicsController is loaded (looked for every
	/// 2 s until it is found).</summary>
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
			Bind();
			SbMain.Log.LogInfo("[SoftBody] BreastPhysicsController " + ((info.Metadata != null) ? info.Metadata.Version.ToString() : "?") + " found: where this plugin moves the breasts or the butt, their rest shape keeps the game's own values; BreastPhysicsController's values work where that part is off here" + (unreadable ? " (its kept game values cannot be read in this version - its own values are used for the rest shape)" : ""));
			return true;
		}
	}

	private static void Bind()
	{
		try
		{
			Assembly asm = plugin.GetType().Assembly;
			controllerType = asm.GetType("BreastPhysicsController.ParamCharaController");
			Type boneType = asm.GetType("BreastPhysicsController.ParamBone");
			backupField = controllerType?.GetField("paramBackup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			Type backupType = backupField?.FieldType;
			bustTaken = backupType?.GetProperty("backupedBust", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			hipTaken = backupType?.GetProperty("backupedHip", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			bustField = backupType?.GetField("bust", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			hipField = backupType?.GetField("hip", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			bustGravity = bustField?.FieldType.GetField("gravity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			hipGravity = hipField?.FieldType.GetField("gravity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			bustParticles = Getter(bustField?.FieldType, "particles");
			hipParticles = Getter(hipField?.FieldType, "particles");
			boneElasticity = boneType?.GetField("Elasticity", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			boneStiffness = boneType?.GetField("Stiffness", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		}
		catch (Exception)
		{
			controllerType = null;
		}
		unreadable = controllerType == null || backupField == null || bustTaken == null || hipTaken == null || bustField == null || hipField == null || bustGravity == null || hipGravity == null || bustParticles == null || hipParticles == null || boneElasticity == null || boneStiffness == null || bustGravity.FieldType != typeof(Vector3) || hipGravity.FieldType != typeof(Vector3) || boneElasticity.FieldType != typeof(float) || boneStiffness.FieldType != typeof(float);
	}

	/// <summary>A property or a field named name (the breast copy has a
	/// property, the butt copy a field).</summary>
	private static Func<object, object> Getter(Type type, string name)
	{
		if (type == null)
		{
			return null;
		}
		PropertyInfo p = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (p != null && p.GetIndexParameters().Length == 0 && p.GetGetMethod(nonPublic: true) != null)
		{
			return (object o) => p.GetValue(o, null);
		}
		FieldInfo f = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (f != null)
		{
			return (object o) => f.GetValue(o);
		}
		return null;
	}

	/// <summary>
	/// The game's own gravity, elasticity and stiffness of the bulk's
	/// DynamicBone into bulk.GameGravity / GameElasticity / GameStiffness:
	/// what it holds, or the game's values BreastPhysicsController keeps
	/// while it has its own in it (bulk.BpcOwn). The DynamicBone's Force
	/// goes on top of the gravity, as the game adds the two (KKPE pushes a
	/// breast with it). Every Apply; read again only when what the
	/// DynamicBone holds changes, so a still part costs one small sum.
	/// </summary>
	internal static void GameValues(SbBulk bulk, List<DynamicBone_Ver02.Particle> list)
	{
		DynamicBone_Ver02 db = bulk.Source;
		int n = list.Count;
		if (bulk.GameElasticity.Length != n)
		{
			bulk.GameElasticity = new float[n];
			bulk.GameStiffness = new float[n];
			bulk.HeldKeyValid = false;
		}
		Vector3 g = db.Gravity;
		Vector3 f = db.Force;
		float key = g.x * 3.1f + g.y * 7.3f + g.z * 11.7f + f.x * 5.3f + f.y * 13.1f + f.z * 17.9f;
		for (int i = 0; i < n; i++)
		{
			DynamicBone_Ver02.Particle p = list[i];
			key += (float)(i + 1) * (p.Elasticity * 1.37f + p.Stiffness * 2.71f);
		}
		if (bulk.HeldKeyValid && key == bulk.HeldKey)
		{
			return;
		}
		bulk.HeldKeyValid = true;
		bulk.HeldKey = key;
		CopyHeld(bulk, list, g);
		bool own = Present && !unreadable && bulk.Owner != null && ReadKept(bulk.Owner.ChaControl, bulk);
		if (!own)
		{
			// A read that failed part way leaves nothing of it behind.
			CopyHeld(bulk, list, g);
		}
		bulk.GameGravity += f;
		if (own != bulk.BpcOwn)
		{
			bulk.BpcOwn = own;
			if (bulk.IsLeft && bulk.Owner != null)
			{
				string part = bulk.IsMune ? "breast" : "butt";
				SbMain.Log.LogInfo("[IsvratJelly] " + bulk.Owner.name + (own ? (": BreastPhysicsController has its own values in the " + part + " DynamicBone - this plugin moves the " + part + " with the game's values for its rest shape; BreastPhysicsController's work again when the " + part + " zone here is off") : (": BreastPhysicsController's values are out of the " + part + " DynamicBone")));
			}
		}
	}

	private static void CopyHeld(SbBulk bulk, List<DynamicBone_Ver02.Particle> list, Vector3 gravity)
	{
		bulk.GameGravity = gravity;
		for (int i = 0; i < list.Count; i++)
		{
			bulk.GameElasticity[i] = list[i].Elasticity;
			bulk.GameStiffness[i] = list[i].Stiffness;
		}
	}

	/// <summary>Reads the game's values BreastPhysicsController keeps for
	/// the bulk's part, if it has its own in the DynamicBone now.</summary>
	private static bool ReadKept(ChaControl cha, SbBulk bulk)
	{
		if (cha == null)
		{
			return false;
		}
		try
		{
			Component c = cha.GetComponent(controllerType);
			if (c == null)
			{
				return false;
			}
			object backup = backupField.GetValue(c);
			if (backup == null || !(bool)(bulk.IsMune ? bustTaken : hipTaken).GetValue(backup, null))
			{
				return false;
			}
			object kept = (bulk.IsMune ? bustField : hipField).GetValue(backup);
			if (kept == null)
			{
				return false;
			}
			if (!((bulk.IsMune ? bustParticles : hipParticles)(kept) is Array bones) || bones.Length == 0)
			{
				return false;
			}
			bulk.GameGravity = (Vector3)(bulk.IsMune ? bustGravity : hipGravity).GetValue(kept);
			int m = Mathf.Min(bones.Length, bulk.GameElasticity.Length);
			for (int i = 0; i < m; i++)
			{
				object b = bones.GetValue(i);
				if (b != null)
				{
					bulk.GameElasticity[i] = (float)boneElasticity.GetValue(b);
					bulk.GameStiffness[i] = (float)boneStiffness.GetValue(b);
				}
			}
			return true;
		}
		catch (Exception ex)
		{
			unreadable = true;
			SbMain.Log.LogInfo("[SoftBody] BreastPhysicsController's kept game values could not be read (" + ex.GetType().Name + "): its own values are used for the rest shape");
			return false;
		}
	}

	/// <summary>Whether BreastPhysicsController has its own values in a
	/// part this plugin moves on the character (the zone page says so).</summary>
	internal static bool HasOwn(SbChara chara, bool mune)
	{
		if (chara == null || plugin == null)
		{
			return false;
		}
		List<SbBulk> bulks = chara.Bulks;
		for (int i = 0; i < bulks.Count; i++)
		{
			SbBulk b = bulks[i];
			if (b != null && b.IsMune == mune && b.BpcOwn)
			{
				return true;
			}
		}
		return false;
	}
}
