using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(NMultiplayerLoadGameScreen), "_Process")]
internal class NMultiplayerLoadGameScreenProcessPatch
{
	private static void Postfix(LoadRunLobby? ____runLobby, NConfirmButton ____confirmButton)
	{
		LanRestartService.Instance.ReadyUp(____runLobby, ____confirmButton);
	}
}
