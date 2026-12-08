using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.PauseMenu;
using MegaCrit.Sts2.Core.Runs;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(NPauseMenu), "Initialize")]
internal class NPauseMenuInitializePatch
{
	private static void Postfix(Control ____buttonContainer, IRunState runState)
	{
		RestartEncounterButton.Refresh(____buttonContainer, runState, log: false);
	}
}
