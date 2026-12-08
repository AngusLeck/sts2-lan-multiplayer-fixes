using System;
using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Runs;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(RunLobby), MethodType.Constructor, new Type[]
{
	typeof(GameMode),
	typeof(INetGameService),
	typeof(IRunLobbyListener),
	typeof(IPlayerCollection),
	typeof(IEnumerable<RunLobbyPlayer>)
})]
internal class RunLobbyConstructorRestartEncounterPatch
{
	private static void Postfix(INetGameService netService)
	{
		if (netService != null && netService.Type == NetGameType.Client && LanRestartService.CanRestart(netService))
		{
			netService.RegisterMessageHandler<LanRestartEncounterMessage>(LanRestartService.Instance.HandleLanRestartEncounterMessage);
		}
	}
}
