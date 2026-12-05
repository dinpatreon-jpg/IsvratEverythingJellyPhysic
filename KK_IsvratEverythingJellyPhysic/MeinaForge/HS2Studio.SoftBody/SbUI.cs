using System.Collections.Generic;
using KKAPI.Chara;
using MeinaForge;
using UnityEngine;

namespace HS2Studio.SoftBody;

/// <summary>
/// SoftBody's Studio side that is not drawing: registers the character
/// behaviour (SbChara), handles the global on / off switch every frame, and
/// finds the SbChara of the character on screen. The window-facing part is
/// SbUI.Jelly.cs.
/// </summary>
internal static partial class SbUI
{

	private static Texture2D _logo;
    private static bool _lastGloballyEnabled = true;

	private static readonly List<SbBulk> _bulksSnapshot = new List<SbBulk>();

	private static readonly HashSet<SbChara> _ownerScratch = new HashSet<SbChara>();

	private static int _charaFrame = -1;

	private static ChaControl _charaOwner;

	private static SbChara _charaCached;

	internal static void Init()
	{
		CharacterApi.RegisterExtraBehaviour<SbChara>("hs2.hs2studio.softbody");
		_logo = SbIcon.CreateLogo();
	}

	internal static void OnUpdate()
	{
		SbRig.CopyBulksTo(_bulksSnapshot);
		List<SbBulk> bulksSnapshot = _bulksSnapshot;
		bool globallyEnabled = SbMain.GloballyEnabled;
		if (_lastGloballyEnabled && !globallyEnabled)
		{
			HashSet<SbChara> ownerScratch = _ownerScratch;
			ownerScratch.Clear();
			foreach (SbBulk item in bulksSnapshot)
			{
				SbBulkFrame.RestoreDrivenBonesToRestLocal(item);
				if (item.Source != null)
				{
					SbRig.TryReinitDynamicBone(item.Source);
				}
			}
			for (int i = 0; i < SbChara.LiveCharas.Count; i++)
			{
				SbChara sbChara = SbChara.LiveCharas[i];
				if (!(sbChara == null))
				{
					ownerScratch.Add(sbChara);
					sbChara.TeardownForOff();
				}
			}
			SbMain.RestoreFixedDeltaTime();
			SbMain.Log.LogInfo("[SoftBody] Switched to global OFF. Characters fully released:" + ownerScratch.Count + ", returned to vanilla");
		}
		else if (!_lastGloballyEnabled && globallyEnabled)
		{
			SbMain.ApplyFixedDeltaTimeOverride();
			SbSkin.ResetWorkerHangFatal("global OFF->ON (R15-1)");
			HashSet<SbChara> ownerScratch2 = _ownerScratch;
			ownerScratch2.Clear();
			for (int j = 0; j < SbChara.LiveCharas.Count; j++)
			{
				SbChara sbChara2 = SbChara.LiveCharas[j];
				if (!(sbChara2 == null))
				{
					ownerScratch2.Add(sbChara2);
					if (sbChara2.WritesSuspended)
					{
						sbChara2.ClearEmergencyAndRebuild("global OFF->ON");
					}
					else
					{
						sbChara2.RequestRebuild("global OFF->ON");
					}
				}
			}
			if (ownerScratch2.Count > 0)
			{
				SbMain.Log.LogInfo("[SoftBody] Returned to global ON. Characters:" + ownerScratch2.Count + ", rebuild requested");
			}
		}
		_lastGloballyEnabled = globallyEnabled;
	}

	internal static bool IsGroupDisabled(SbBulk bulk)
	{
		if (bulk == null || bulk.Owner == null)
		{
			return false;
		}
		SbGroupSettings settings = bulk.Settings;
		if (settings != null)
		{
			return !settings.Active;
		}
		return true;
	}

	internal static SbChara CharaOf(MfTarget target)
	{
		ChaControl chaControl = ((target.Kind == MfTargetKind.Character) ? target.Character : null);
		if (_charaFrame == Time.frameCount && (object)chaControl == _charaOwner)
		{
			return _charaCached;
		}
		_charaFrame = Time.frameCount;
		_charaOwner = chaControl;
		_charaCached = ((chaControl != null) ? chaControl.GetComponent<SbChara>() : null);
		return _charaCached;
	}
}
