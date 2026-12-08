using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(NMainMenu), "_Ready")]
internal class NMainMenuReadyRestartEncounterPatch
{
	private static void Postfix(NMainMenu __instance)
	{
		Callable.From(() =>
		{
			LanRestartService.Instance.OnMainMenuReady(__instance);
		}).CallDeferred();
	}
}
