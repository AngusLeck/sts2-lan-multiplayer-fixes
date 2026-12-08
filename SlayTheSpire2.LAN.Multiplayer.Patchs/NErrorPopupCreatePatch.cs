using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(NErrorPopup), "Create", new Type[] { typeof(NetErrorInfo) })]
internal class NErrorPopupCreatePatch
{
	private static bool Prefix(NetErrorInfo info, ref NErrorPopup? __result)
	{
		if (!LanRestartService.Instance.ShouldHideError(info))
		{
			return true;
		}
		__result = null;
		return false;
	}
}
