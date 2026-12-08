using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.PauseMenu;
using MegaCrit.Sts2.Core.Runs;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(NPauseMenu), "OnSubmenuOpened")]
internal class NPauseMenuOnSubmenuOpenedPatch
{
	private static void Postfix(Control ____buttonContainer, IRunState? ____runState)
	{
		RestartEncounterButton.Refresh(____buttonContainer, ____runState, log: true);
	}
}
