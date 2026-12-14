using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MeinaForge;

/// <summary>
/// Keeps input over the MeinaForge window from reaching Studio: the camera
/// (Harmony prefixes on CameraControl) and Studio's own UI underneath.
///
/// The EventSystem is never disabled while the mouse is over the window:
/// EventSystem.current would then be null, or a system without an input
/// module, and other plugins read it every frame without a check -
/// LockOnPlugin's hotkeys and KKAPI's tooltips would throw a
/// NullReferenceException per frame.
///
/// The EventSystem stays on, exactly as the game set it up. Only the
/// input its modules read is swapped for <see cref="MfBlockedInput"/> (BaseInput
/// is the hook Unity's own modules read the mouse and keys through): pointer
/// far off screen, no buttons, no axes. Nothing under the window is hovered or
/// clicked, and EventSystem.current / currentInputModule are always the real
/// ones.
/// </summary>
internal static class MfInputBlocker
{
	private static bool _blocked;

	private static Harmony harmony;

	private static FieldInfo _inputOverride;

	private static MfBlockedInput _blockedInput;

	/// <summary>Modules whose input was swapped, with what they had before.</summary>
	private static readonly List<KeyValuePair<BaseInputModule, BaseInput>> _swapped = new List<KeyValuePair<BaseInputModule, BaseInput>>();

	private static readonly List<BaseInputModule> _modules = new List<BaseInputModule>();

	internal static void Init()
	{
		if (MfInputBlocker.harmony != null)
		{
			return;
		}
		Type typeFromHandle = typeof(Studio.CameraControl);
		MethodInfo[] array = new MethodInfo[3];
		string[] array2 = new string[3] { "InputMouseProc", "InputMouseWheelZoomProc", "InputKeyProc" };
		for (int i = 0; i < array2.Length; i++)
		{
			array[i] = AccessTools.DeclaredMethod(typeFromHandle, array2[i], Type.EmptyTypes);
			if (array[i] == null || array[i].ReturnType != typeof(bool))
			{
				throw new MissingMethodException(typeFromHandle.FullName, array2[i]);
			}
		}
		Harmony harmony = new Harmony("isvratjelly.input");
		try
		{
			HarmonyMethod prefix = new HarmonyMethod(typeof(MfInputBlocker), "InputPrefix");
			MethodInfo[] array3 = array;
			foreach (MethodInfo original in array3)
			{
				harmony.Patch(original, prefix);
			}
			MfInputBlocker.harmony = harmony;
		}
		catch
		{
			MethodInfo[] array3 = array;
			foreach (MethodInfo original2 in array3)
			{
				harmony.Unpatch(original2, HarmonyPatchType.Prefix, harmony.Id);
			}
			throw;
		}
		_inputOverride = AccessTools.Field(typeof(BaseInputModule), "m_InputOverride");
		if (_inputOverride == null)
		{
			MfPlugin.Log.LogWarning("[IsvratJelly] BaseInputModule.m_InputOverride not found - Studio's UI under the window is not blocked");
		}
	}

	private static bool InputPrefix(ref bool __result)
	{
		if (!_blocked)
		{
			return true;
		}
		__result = false;
		return false;
	}

	internal static void Tick(bool wantBlocked, bool pressed = false)
	{
		_blocked = wantBlocked;
		if (wantBlocked)
		{
			BlockUi();
			if (pressed)
			{
				LetGoOfStudioField();
			}
		}
		else
		{
			RestoreUi();
		}
	}

	internal static void Shutdown()
	{
		Tick(wantBlocked: false);
		if (harmony != null)
		{
			harmony.UnpatchSelf();
			harmony = null;
		}
	}

	private static void BlockUi()
	{
		if (_inputOverride == null)
		{
			return;
		}
		try
		{
			EventSystem current = EventSystem.current;
			if (current == null)
			{
				return;
			}
			if (_blockedInput == null)
			{
				GameObject gameObject = new GameObject("IsvratJelly blocked input");
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				gameObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector | HideFlags.DontSaveInEditor | HideFlags.NotEditable;
				_blockedInput = gameObject.AddComponent<MfBlockedInput>();
			}
			current.GetComponents(_modules);
			for (int i = 0; i < _modules.Count; i++)
			{
				BaseInputModule baseInputModule = _modules[i];
				if (baseInputModule == null || IsSwapped(baseInputModule))
				{
					continue;
				}
				BaseInput baseInput = _inputOverride.GetValue(baseInputModule) as BaseInput;
				if (baseInput == _blockedInput)
				{
					continue;
				}
				_swapped.Add(new KeyValuePair<BaseInputModule, BaseInput>(baseInputModule, baseInput));
				_inputOverride.SetValue(baseInputModule, _blockedInput);
			}
			_modules.Clear();
		}
		catch (Exception ex)
		{
			MfPlugin.Log.LogInfo("[IsvratJelly] Could not block Studio's UI under the window: " + ex.Message);
		}
	}

	/// <summary>A press in the window: a text field of Studio's UI that had
	/// focus lets it go, as clicking anywhere else in Studio would. Only
	/// passing over the window leaves it focused.</summary>
	private static void LetGoOfStudioField()
	{
		try
		{
			EventSystem current = EventSystem.current;
			if (current != null && current.currentSelectedGameObject != null && !current.alreadySelecting)
			{
				current.SetSelectedGameObject(null);
			}
		}
		catch (Exception ex)
		{
			MfPlugin.Log.LogInfo("[IsvratJelly] Could not let go of Studio's field: " + ex.Message);
		}
	}

	private static bool IsSwapped(BaseInputModule m)
	{
		for (int i = 0; i < _swapped.Count; i++)
		{
			if (_swapped[i].Key == m)
			{
				return true;
			}
		}
		return false;
	}

	private static void RestoreUi()
	{
		if (_swapped.Count == 0)
		{
			return;
		}
		for (int i = 0; i < _swapped.Count; i++)
		{
			try
			{
				BaseInputModule key = _swapped[i].Key;
				if (key != null && _inputOverride.GetValue(key) as BaseInput == _blockedInput)
				{
					_inputOverride.SetValue(key, _swapped[i].Value);
				}
			}
			catch
			{
			}
		}
		_swapped.Clear();
	}
}

/// <summary>
/// The input Studio's UI sees while the pointer is over the MeinaForge window:
/// the pointer is far off screen and nothing is pressed. Unity's own modules
/// read the mouse and the keys only through BaseInput, so this is all it takes.
/// </summary>
internal sealed class MfBlockedInput : BaseInput
{
	private static readonly Vector2 Away = new Vector2(-100000f, -100000f);

	public override Vector2 mousePosition => Away;

	public override Vector2 mouseScrollDelta => Vector2.zero;

	public override int touchCount => 0;

	public override bool GetMouseButtonDown(int button)
	{
		return false;
	}

	public override bool GetMouseButtonUp(int button)
	{
		return false;
	}

	public override bool GetMouseButton(int button)
	{
		return false;
	}

	public override float GetAxisRaw(string axisName)
	{
		return 0f;
	}

	public override bool GetButtonDown(string buttonName)
	{
		return false;
	}
}
