using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using KKAPI.Studio;
using KKAPI.Studio.SaveLoad;
using KKAPI.Studio.UI;
using Studio;
using UnityEngine;

namespace MeinaForge;

/// <summary>
/// Hosts the plugin's window (HS2Studio.SoftBody.IejQuick) in Studio: the
/// open shortcut, the window's place on screen, the
/// character it shows (the one selected in the Workspace) and the input
/// blocking under it.
///
/// Config, section [UI]: UiScale (window size), OpenShortcut, QuickX /
/// QuickY (window position).
/// </summary>
internal static class MfShell
{
	private const int WindowId = 880421;

	private static ConfigEntry<float> _cfgScale;

	private static ConfigEntry<KeyboardShortcut> _cfgShortcut;

	private static ConfigEntry<float> _cfgX;

	private static ConfigEntry<float> _cfgY;

	private static bool _open;

	private static Rect _rect = new Rect(140f, 140f, 480f, 760f);

	private static bool _dropKeyboardFocus;

	private static bool _pointerCaptured;

	private static readonly MfTarget _target = new MfTarget();

	private static int _targetFrame = -1;

	/// <summary>The character the window showed last; kept while it stays
	/// among the selected ones, so a multi-selection does not jump around.</summary>
	private static OCIChar _followed;

	private static readonly HashSet<string> _errors = new HashSet<string>();

	internal static bool QuickOpen => _open;

	internal static float UiScale => (_cfgScale != null) ? _cfgScale.Value : 1f;

	/// <summary>The window size setting (settings page: Window / Size).</summary>
	internal static float UiScaleSetting
	{
		get
		{
			return UiScale;
		}
		set
		{
			if (_cfgScale != null)
			{
				_cfgScale.Value = Mathf.Clamp(value, 0.6f, 2f);
			}
		}
	}

	private static float S(float v)
	{
		return MfTheme.S(v);
	}

	internal static void Init(BaseUnityPlugin plugin)
	{
		ConfigFile config = plugin.Config;
		_cfgScale = config.Bind("UI", "UiScale", 1f, "Size of the window (settings page: Window / Size).");
		_cfgShortcut = config.Bind("UI", "OpenShortcut", KeyboardShortcut.Empty, "Shortcut that opens and closes the IsvratEverythingJellyPhysic window (none by default). Ignored while typing.");
		_cfgX = config.Bind("UI", "QuickX", 140f, "Window position (X).");
		_cfgY = config.Bind("UI", "QuickY", 140f, "Window position (Y).");
		_rect.x = _cfgX.Value;
		_rect.y = _cfgY.Value;
		StudioSaveLoadApi.SceneLoad += delegate(object s, SceneLoadEventArgs e)
		{
			if (e.Operation != SceneOperationKind.Import)
			{
				_followed = null;
				_targetFrame = -1;
			}
		};
	}

	// ------------------------------------------------------------------
	// Open / close
	// ------------------------------------------------------------------

	private static void ApplyOpen(bool isOn)
	{
		_open = isOn;
		if (!isOn)
		{
			MfInputBlocker.Tick(wantBlocked: false);
			_dropKeyboardFocus = true;
		}
	}

	/// <summary>Shows or hides the window (no toolbar button in Studio's
	/// left menu; Ctrl+J and the OpenShortcut open it).</summary>
	internal static void ToggleQuick()
	{
		SetOpen(!_open);
	}

	private static void SetOpen(bool open)
	{
		if (_open != open)
		{
			ApplyOpen(open);
		}
	}

	internal static void OnUpdate()
	{
		// The OpenShortcut set to Ctrl+J itself would toggle the window twice
		// in one frame: the bone engine opens it on its GUI hotkey too.
		if (ShortcutDown(_cfgShortcut) && !SameAsGuiHotkey())
		{
			ToggleQuick();
		}
	}

	private static bool ShortcutDown(ConfigEntry<KeyboardShortcut> entry)
	{
		if (entry == null)
		{
			return false;
		}
		KeyboardShortcut value = entry.Value;
		return value.MainKey != 0 && value.IsDown() && !TypingInField();
	}

	private static bool SameAsGuiHotkey()
	{
		ConfigEntry<KeyboardShortcut> gui = KK_BellyThighPhysics.BellyThighPhysicsPlugin.GuiHotkey;
		return gui != null && _cfgShortcut != null && gui.Value.Equals(_cfgShortcut.Value);
	}

	/// <summary>A text field has the keyboard (IMGUI or uGUI): shortcuts wait.</summary>
	internal static bool TypingInField()
	{
		if (GUIUtility.keyboardControl != 0)
		{
			return true;
		}
		try
		{
			UnityEngine.EventSystems.EventSystem current = UnityEngine.EventSystems.EventSystem.current;
			GameObject selected = (current != null) ? current.currentSelectedGameObject : null;
			if (selected == null)
			{
				return false;
			}
			foreach (Component component in selected.GetComponents<Component>())
			{
				if (component == null)
				{
					continue;
				}
				PropertyInfo focused = component.GetType().GetProperty("isFocused");
				if (focused != null && focused.PropertyType == typeof(bool) && (bool)focused.GetValue(component, null))
				{
					return true;
				}
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	// ------------------------------------------------------------------
	// The character on screen
	// ------------------------------------------------------------------

	private static void UpdateTarget()
	{
		if (_targetFrame == Time.frameCount)
		{
			return;
		}
		_targetFrame = Time.frameCount;
		ChaControl before = _target.Character;
		OCIChar first = null;
		OCIChar kept = null;
		foreach (ObjectCtrlInfo o in StudioAPI.GetSelectedObjects())
		{
			if (o is OCIChar c && c.charInfo != null)
			{
				if (first == null)
				{
					first = c;
				}
				if (c == _followed)
				{
					kept = c;
				}
			}
		}
		OCIChar shown = kept ?? first;
		_followed = shown ?? _followed;
		_target.Kind = (shown != null) ? MfTargetKind.Character : MfTargetKind.None;
		_target.Character = (shown != null) ? shown.charInfo : null;
		_target.Name = (shown != null) ? NameOf(shown) : "";
		if ((object)before != _target.Character)
		{
			GUIUtility.hotControl = 0;
		}
	}

	private static string NameOf(OCIChar c)
	{
		if (c.treeNodeObject != null)
		{
			return c.treeNodeObject.textName;
		}
		return (c.charInfo != null) ? c.charInfo.name : "";
	}

	// ------------------------------------------------------------------
	// Drawing
	// ------------------------------------------------------------------

	// ------------------------------------------------------------------
	// The config is written once a press in the window ends
	// ------------------------------------------------------------------

	/// <summary>The config file held unwritten while a mouse button pressed
	/// in the window is down: a slider drag or a window move changes values
	/// on every step, and BepInEx writes the whole file on each change.</summary>
	private static ConfigFile _heldFile;

	private static bool _heldDirty;

	private static void ConfigHold()
	{
		ConfigFile f = (_cfgX != null) ? _cfgX.ConfigFile : null;
		if (f == null || _heldFile != null || !f.SaveOnConfigSet)
		{
			return;
		}
		_heldFile = f;
		_heldDirty = false;
		f.SettingChanged += OnHeldChanged;
		f.SaveOnConfigSet = false;
	}

	private static void OnHeldChanged(object sender, SettingChangedEventArgs e)
	{
		_heldDirty = true;
	}

	/// <summary>Writes the held file once, if anything changed in it.</summary>
	private static void ConfigHoldRelease()
	{
		ConfigFile f = _heldFile;
		if (f == null)
		{
			return;
		}
		_heldFile = null;
		f.SettingChanged -= OnHeldChanged;
		f.SaveOnConfigSet = true;
		if (_heldDirty)
		{
			_heldDirty = false;
			try
			{
				f.Save();
				// With a scene open the save wrote the scene's values too:
				// the user's own go back into the file.
				KK_BellyThighPhysics.JellySceneSettings.AfterHeldSave(f);
			}
			catch (Exception ex)
			{
				MfPlugin.Log?.LogWarning("Config save failed: " + ex.Message);
			}
		}
	}

	internal static void OnGUI()
	{
		if (_dropKeyboardFocus)
		{
			_dropKeyboardFocus = false;
			GUIUtility.keyboardControl = 0;
		}
		MfTheme.ClearHotControlIfWindowHidden(_open);
		if (!_open || !StudioAPI.InsideStudio)
		{
			ConfigHoldRelease();
			MfInputBlocker.Tick(wantBlocked: false);
			return;
		}
		UpdateTarget();
		MfTheme.Begin(UiScale);
		bool over = DrawWindow();
		if (over && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)))
		{
			_pointerCaptured = true;
			ConfigHold();
		}
		if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2))
		{
			_pointerCaptured = false;
			ConfigHoldRelease();
		}
		MfInputBlocker.Tick(over || _pointerCaptured, _pointerCaptured);
	}

	/// <summary>Draws the window; true while the mouse is over it.</summary>
	private static bool DrawWindow()
	{
		_rect.width = HS2Studio.SoftBody.IejQuick.Width;
		_rect.height = HS2Studio.SoftBody.IejQuick.Height;
		_rect.x = Mathf.Round(Mathf.Clamp(_rect.x, 0f - (_rect.width - S(60f)), (float)Screen.width - S(60f)));
		_rect.y = Mathf.Round(Mathf.Clamp(_rect.y, 0f, Mathf.Max(0f, (float)Screen.height - S(60f))));
		MfTheme.Shadow(_rect, 14f, 22f, 0.5f);
		_rect = GUI.Window(WindowId, _rect, WindowBody, GUIContent.none, GUIStyle.none);
		if (_cfgX != null)
		{
			_cfgX.Value = _rect.x;
			_cfgY.Value = _rect.y;
		}
		Vector2 mouse = new Vector2(Input.mousePosition.x, (float)Screen.height - Input.mousePosition.y);
		return _rect.Contains(mouse);
	}

	private static void WindowBody(int id)
	{
		GUISettings settings = GUI.skin.settings;
		Color selectionColor = settings.selectionColor;
		Color cursorColor = settings.cursorColor;
		settings.selectionColor = MfTheme.WithA(HS2Studio.SoftBody.IejKit.Pink, 0.42f);
		settings.cursorColor = HS2Studio.SoftBody.IejKit.Ink;
		// The window draws its own English text: AutoTranslator stays out.
		bool suspended = MfAutoTranslator.Suspend();
		try
		{
			MfTheme.BeginWindow();
			Rect rect = new Rect(0f, 0f, _rect.width, _rect.height);
			HS2Studio.SoftBody.IejKit.Frame(rect);
			HS2Studio.SoftBody.IejQuick.Draw(_rect.width, _rect.height, _target, delegate
			{
				SetOpen(open: false);
			});
			MfTheme.DrawTooltip(rect);
			GUI.DragWindow(HS2Studio.SoftBody.IejQuick.DragRect(_rect.width));
		}
		catch (ExitGUIException)
		{
			throw;
		}
		catch (Exception ex)
		{
			string text = ex.GetType().Name + ": " + ex.Message;
			if (_errors.Count < 20 && _errors.Add(text))
			{
				MfPlugin.Log.LogInfo("[IsvratJelly] Exception drawing the window: " + text + " / " + ex.StackTrace);
			}
			GUIUtility.ExitGUI();
		}
		finally
		{
			MfAutoTranslator.Resume(suspended);
			settings.selectionColor = selectionColor;
			settings.cursorColor = cursorColor;
		}
	}
}
