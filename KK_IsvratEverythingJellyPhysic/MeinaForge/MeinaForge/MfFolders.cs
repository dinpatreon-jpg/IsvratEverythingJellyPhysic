using System;
using System.Collections.Generic;
using System.IO;

namespace MeinaForge;

/// <summary>Bone presets of the stand-alone EverythingJelly: its preset files
/// (UserData\EverythingJelly\*.jelly.txt) are copied once into this plugin's
/// preset folder, so they show up in its list. Only files matching the
/// pattern, from that folder alone (no subfolders, nothing else in it); the
/// old folder and its files are left as they are, and the copy runs only
/// while the new folder does not exist yet.</summary>
internal static class MfFolders
{
	private static readonly HashSet<string> _done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	internal static void CarryOver(string oldDir, string newDir, string pattern)
	{
		if (string.IsNullOrEmpty(newDir) || !_done.Add(newDir))
		{
			return;
		}
		try
		{
			if (string.IsNullOrEmpty(oldDir) || Directory.Exists(newDir) || !Directory.Exists(oldDir))
			{
				return;
			}
			string[] files = Directory.GetFiles(oldDir, pattern, SearchOption.TopDirectoryOnly);
			if (files.Length == 0)
			{
				return;
			}
			Directory.CreateDirectory(newDir);
			foreach (string file in files)
			{
				File.Copy(file, Path.Combine(newDir, Path.GetFileName(file)), overwrite: false);
			}
			if (MfPlugin.Log != null)
			{
				MfPlugin.Log.LogInfo("[IsvratJelly] Copied " + files.Length + " preset file(s) (" + pattern + ") from " + oldDir + " to " + newDir + " (the old folder is left as it is)");
			}
		}
		catch (Exception ex)
		{
			if (MfPlugin.Log != null)
			{
				MfPlugin.Log.LogInfo("[IsvratJelly] Could not copy the presets of " + oldDir + ": " + ex.Message);
			}
		}
	}
}
