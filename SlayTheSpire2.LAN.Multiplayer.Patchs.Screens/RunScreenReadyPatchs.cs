using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using SlayTheSpire2.LAN.Multiplayer.Components;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch]
internal class RunScreenReadyPatchs
{
	private static IEnumerable<MethodInfo> TargetMethods()
	{
		yield return typeof(NCharacterSelectScreen).GetMethod("_Ready", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NDailyRunScreen).GetMethod("_Ready", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NCustomRunScreen).GetMethod("_Ready", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NBlitzScreen).GetMethod("_Ready", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NDreadScreen).GetMethod("_Ready", BindingFlags.Instance | BindingFlags.Public);
	}

	private static void Prefix(NSubmenu __instance)
	{
		IPAddressInfoPanel iPAddressInfoPanel = IPAddressInfoPanel.Create();
		iPAddressInfoPanel.Name = "IPAddressPanel";
		iPAddressInfoPanel.Visible = false;
		__instance.AddChildSafely(iPAddressInfoPanel);
	}
}
