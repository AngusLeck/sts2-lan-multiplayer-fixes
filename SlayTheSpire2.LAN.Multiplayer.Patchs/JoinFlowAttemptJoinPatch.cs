using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(JoinFlow), "AttemptJoin")]
internal class JoinFlowAttemptJoinPatch
{
	private static void Postfix(JoinFlow __instance, ref Task<ClientLobbyJoinResponseMessage> __result)
	{
		__result = TaskGenericHelper.RunSafely(AttemptJoin(__instance, __result));
	}

	private static async Task<ClientLobbyJoinResponseMessage> AttemptJoin(JoinFlow joinFlow, Task<ClientLobbyJoinResponseMessage> clientLobbyJoinResponseMessage)
	{
		ClientLobbyJoinResponseMessage result = await clientLobbyJoinResponseMessage;
		INetClientGameService netService = joinFlow.NetService;
		if (netService == null || netService.Platform != PlatformType.None)
		{
			return result;
		}
		LanPlayerNameService instance = LanPlayerNameService.Instance;
		joinFlow.NetService.RegisterMessageHandler<LanPlayerNameResponseMessage>(instance.HandleLanPlayerNameResponseMessage);
		await instance.AttemptPlayerName(joinFlow.NetService);
		return result;
	}
}
