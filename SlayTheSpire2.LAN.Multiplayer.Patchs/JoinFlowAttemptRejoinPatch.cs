using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(JoinFlow), "AttemptRejoin")]
internal class JoinFlowAttemptRejoinPatch
{
	private static void Postfix(JoinFlow __instance, ref Task<ClientRejoinResponseMessage> __result)
	{
		__result = TaskGenericHelper.RunSafely(AttemptRejoin(__instance, __result));
	}

	private static async Task<ClientRejoinResponseMessage> AttemptRejoin(JoinFlow joinFlow, Task<ClientRejoinResponseMessage> clientRejoinResponseMessage)
	{
		ClientRejoinResponseMessage result = await clientRejoinResponseMessage;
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
