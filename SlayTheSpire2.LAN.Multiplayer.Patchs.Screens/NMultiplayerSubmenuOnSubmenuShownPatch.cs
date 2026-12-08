using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NMultiplayerSubmenu), "OnSubmenuShown")]
internal class NMultiplayerSubmenuOnSubmenuShownPatch
{
	private static void Postfix(NMultiplayerSubmenu __instance)
	{
		LanHostHelper.RefreshButtons(__instance);
	}
}
