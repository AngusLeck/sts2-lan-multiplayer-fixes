using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using SlayTheSpire2.LAN.Multiplayer.Components;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch]
internal class RunScreenInitializeSingleplayerPatchs
{
	private static IEnumerable<MethodInfo> TargetMethods()
	{
		yield return typeof(NCharacterSelectScreen).GetMethod("InitializeSingleplayer", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NDailyRunScreen).GetMethod("InitializeSingleplayer", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NCustomRunScreen).GetMethod("InitializeSingleplayer", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NBlitzScreen).GetMethod("InitializeSingleplayer", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NDreadScreen).GetMethod("InitializeSingleplayer", BindingFlags.Instance | BindingFlags.Public);
	}

	private static void Postfix(NSubmenu __instance)
	{
		if (__instance.GetNode("IPAddressPanel") is IPAddressInfoPanel iPAddressInfoPanel)
		{
			iPAddressInfoPanel.Visible = false;
		}
	}
}
