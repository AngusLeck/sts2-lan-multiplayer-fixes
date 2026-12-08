using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Runs;
using SlayTheSpire2.LAN.Multiplayer.Components;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NMultiplayerHostSubmenu), "StartHost")]
internal class NMultiplayerHostSubmenuStartHostPatch
{
	private static bool Prefix(NMultiplayerHostSubmenu __instance, GameMode gameMode, bool isCustom)
	{
		if (!(__instance is LanMultiplayerHostSubmenu lanMultiplayerHostSubmenu))
		{
			return true;
		}
		lanMultiplayerHostSubmenu.StartLanHost(gameMode, isCustom);
		return false;
	}
}
