using System.IO;
using BepInEx.Configuration;

namespace HS2Studio.SoftBody;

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

	internal bool Remove(ConfigDefinition key)
	{
		return _file.Remove(new ConfigDefinition("SoftBody - " + key.Section, key.Key));
	}

	internal bool Contains(string section, string key)
	{
		try
		{
			if (!File.Exists(_file.ConfigFilePath))
			{
				return false;
			}
			bool flag = false;
			string[] array = File.ReadAllLines(_file.ConfigFilePath);
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].Trim();
				if (text.StartsWith("["))
				{
					flag = text == "[SoftBody - " + section + "]";
				}
				else if (flag && text.StartsWith(key + " ="))
				{
					return true;
				}
			}
		}
		catch
		{
		}
		return false;
	}

	internal void Save()
	{
		_file.Save();
	}
}
