using System;
using System.Collections.Generic;
using System.IO;

namespace MeinaForge;

/// <summary>User folders moved to UserData\\IsvratEverythingJellyPhysic with the rename:
/// the files of the old folder are copied over once (the old folder is left
/// as it was), so presets saved before keep showing up.</summary>
internal static class MfFolders
{
	private static readonly HashSet<string> _done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	internal static void CarryOver(string oldDir, string newDir)
	{
		if (string.IsNullOrEmpty(newDir) || !_done.Add(newDir))
		{
			return;
		}
		try
		{
			if (string.IsNullOrEmpty(oldDir) || string.IsNullOrEmpty(newDir) || Directory.Exists(newDir) || !Directory.Exists(oldDir))
			{
				return;
			}
			Copy(oldDir, newDir);
			if (MfPlugin.Log != null)
			{
				MfPlugin.Log.LogInfo("[IsvratJelly] Copied " + oldDir + " to " + newDir + " (old folder left in place)");
			}
		}
		catch (Exception ex)
		{
			if (MfPlugin.Log != null)
			{
				MfPlugin.Log.LogInfo("[IsvratJelly] Could not copy " + oldDir + ": " + ex.Message);
			}
		}
	}

	private static void Copy(string from, string to)
	{
		Directory.CreateDirectory(to);
		string[] files = Directory.GetFiles(from);
		foreach (string text in files)
		{
			string text2 = Path.Combine(to, Path.GetFileName(text));
			if (!File.Exists(text2))
			{
				File.Copy(text, text2);
			}
		}
		string[] directories = Directory.GetDirectories(from);
		foreach (string text3 in directories)
		{
			Copy(text3, Path.Combine(to, Path.GetFileName(text3)));
		}
	}
}
