using System;
using System.Reflection;
using UnityEngine;

namespace MeinaForge;

internal static class MfAutoTranslator
{
	private const string CoreAssembly = "XUnity.AutoTranslator.Plugin.Core";

	private static bool _resolved;

	private static float _nextResolve;

	private static FieldInfo _current;

	private static MethodInfo _disable;

	private static MethodInfo _enable;

	private static MethodInfo _isDisabled;

	private static PropertyInfo _destination;

	private static object _plugin;

	private static Action _disableCall;

	private static Action _enableCall;

	private static Func<bool> _isDisabledCall;

	private static void Resolve()
	{
		if (_resolved)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup < _nextResolve)
		{
			return;
		}
		_nextResolve = realtimeSinceStartup + 1f;
		Assembly assembly = CoreOfLoadedPlugin();
		if (assembly == null)
		{
			if (realtimeSinceStartup > 60f)
			{
				_resolved = true;
			}
			return;
		}
		_resolved = true;
		Type type = assembly.GetType("XUnity.AutoTranslator.Plugin.Core.AutoTranslationPlugin");
		if (type != null)
		{
			_current = type.GetField("Current", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			_disable = type.GetMethod("DisableAutoTranslator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			_enable = type.GetMethod("EnableAutoTranslator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
			_isDisabled = type.GetMethod("IsTemporarilyDisabled", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		}
		Type type2 = assembly.GetType("XUnity.AutoTranslator.Plugin.Core.AutoTranslatorSettings");
		if (type2 != null)
		{
			_destination = type2.GetProperty("DestinationLanguage", BindingFlags.Static | BindingFlags.Public);
		}
	}

	/// <summary>The Core assembly of the AutoTranslator plugin BepInEx already
	/// loaded, or null. Release 1.0: no AppDomain scan - the plugin is found by
	/// its GUID in the chainloader, and its Core assembly through the Core
	/// interface its BepInEx wrapper implements (IPluginEnvironment). Nothing
	/// is loaded here.</summary>
	private static Assembly CoreOfLoadedPlugin()
	{
		try
		{
			if (!BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue("gravydevsupreme.xunity.autotranslator", out var info) || info == null || info.Instance == null)
			{
				return null;
			}
			Type t = info.Instance.GetType();
			foreach (Type face in t.GetInterfaces())
			{
				if (face.Assembly.GetName().Name == CoreAssembly)
				{
					return face.Assembly;
				}
			}
			for (Type b = t; b != null; b = b.BaseType)
			{
				foreach (FieldInfo f in b.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
				{
					if (f.FieldType.Assembly.GetName().Name == CoreAssembly)
					{
						return f.FieldType.Assembly;
					}
				}
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool Bind()
	{
		Resolve();
		if (_plugin != null)
		{
			return true;
		}
		if (_current == null || _disable == null || _enable == null)
		{
			return false;
		}
		object value = _current.GetValue(null);
		if (value == null)
		{
			return false;
		}
		_disableCall = (Action)Delegate.CreateDelegate(typeof(Action), value, _disable, throwOnBindFailure: false);
		_enableCall = (Action)Delegate.CreateDelegate(typeof(Action), value, _enable, throwOnBindFailure: false);
		if (_isDisabled != null && _isDisabled.ReturnType == typeof(bool))
		{
			_isDisabledCall = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), value, _isDisabled, throwOnBindFailure: false);
		}
		if (_disableCall == null || _enableCall == null)
		{
			_current = null;
			return false;
		}
		_plugin = value;
		return true;
	}

	internal static bool Suspend()
	{
		try
		{
			if (!Bind())
			{
				return false;
			}
			if (_isDisabledCall != null && _isDisabledCall())
			{
				return false;
			}
			_disableCall();
			return true;
		}
		catch (Exception ex)
		{
			_current = null;
			_plugin = null;
			MfPlugin.Log.LogInfo("[IsvratJelly] Cannot use AutoTranslator pause: " + ex.Message);
			return false;
		}
	}

	internal static void Resume(bool suspended)
	{
		if (!suspended)
		{
			return;
		}
		try
		{
			_enableCall();
		}
		catch
		{
		}
	}

	internal static int DestinationLanguage()
	{
		try
		{
			Resolve();
			if (_destination == null || _current == null || _current.GetValue(null) == null)
			{
				return -1;
			}
			string text = _destination.GetValue(null, null) as string;
			if (string.IsNullOrEmpty(text))
			{
				return -1;
			}
			text = text.Trim().ToLowerInvariant();
			if (text == "ja" || text.StartsWith("ja-"))
			{
				return 0;
			}
			if (text == "en" || text.StartsWith("en-"))
			{
				return 1;
			}
			switch (text)
			{
			default:
				if (!text.StartsWith("zh-hant"))
				{
					if (text == "zh" || text.StartsWith("zh-"))
					{
						return 2;
					}
					return -1;
				}
				goto case "zh-tw";
			case "zh-tw":
			case "zh-hk":
			case "zh-mo":
				return 3;
			}
		}
		catch
		{
			return -1;
		}
	}
}
