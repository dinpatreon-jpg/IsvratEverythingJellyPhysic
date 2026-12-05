using BepInEx.Configuration;
using BepInEx.Logging;

namespace MeinaForge;

/// <summary>
/// The plugin's log, for both engines and the window. A line goes out only
/// while "Debug mode (log)" is on (General, off by default) - and then every
/// line does, the detailed traces of both engines included. Off, the plugin
/// writes nothing to the log at all. One switch, checked here, instead of a
/// check at every call.
/// </summary>
internal sealed class MfLog
{
	private static ConfigEntry<bool> _debugMode;

	private readonly ManualLogSource _src;

	internal MfLog(ManualLogSource src)
	{
		_src = src;
	}

	/// <summary>The BepInEx source under it (the live log file listens on it).</summary>
	internal ManualLogSource Source => _src;

	/// <summary>"Debug mode (log)" is on.</summary>
	internal static bool On
	{
		get
		{
			if (_debugMode != null)
			{
				return _debugMode.Value;
			}
			return false;
		}
	}

	/// <summary>The switch itself, for the windows.</summary>
	internal static ConfigEntry<bool> Entry => _debugMode;

	internal static void Bind(ConfigFile config)
	{
		_debugMode = config.Bind("General", "Debug mode (log)", false, "Writes the plugin's log: start-up, the characters and bones it finds, settings carried over, problems, and the detailed traces of both engines (a lot of text). Off: the plugin writes nothing to the log.");
	}

	internal void LogInfo(object data)
	{
		if (On && _src != null)
		{
			_src.LogInfo(data);
		}
	}

	internal void LogMessage(object data)
	{
		if (On && _src != null)
		{
			_src.LogMessage(data);
		}
	}

	internal void LogWarning(object data)
	{
		if (On && _src != null)
		{
			_src.LogWarning(data);
		}
	}

	internal void LogError(object data)
	{
		if (On && _src != null)
		{
			_src.LogError(data);
		}
	}
}
