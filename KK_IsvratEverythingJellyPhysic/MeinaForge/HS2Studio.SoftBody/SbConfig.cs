using BepInEx.Configuration;

namespace HS2Studio.SoftBody;

/// <summary>The mesh engine's settings: the plugin's .cfg, sections
/// "SoftBody - ...".</summary>
internal sealed class SbConfig
{

	private readonly ConfigFile _file;

	internal SbConfig(ConfigFile file)
	{
		_file = file;
	}

	internal ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description)
	{
		return _file.Bind("SoftBody - " + section, key, defaultValue, description);
	}

	internal ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, ConfigDescription description)
	{
		return _file.Bind("SoftBody - " + section, key, defaultValue, description);
	}
}
