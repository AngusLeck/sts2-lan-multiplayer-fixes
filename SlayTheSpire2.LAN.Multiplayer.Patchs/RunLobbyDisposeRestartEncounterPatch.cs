using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(RunLobby), "Dispose")]
internal class RunLobbyDisposeRestartEncounterPatch
{
	private static void Prefix(INetGameService ____netService)
	{
		if (____netService != null && ____netService.Type == NetGameType.Client && LanRestartService.CanRestart(____netService))
		{
			____netService.UnregisterMessageHandler<LanRestartEncounterMessage>(LanRestartService.Instance.HandleLanRestartEncounterMessage);
		}
	}
}
