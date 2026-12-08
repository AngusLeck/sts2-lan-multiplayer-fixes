using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Connection;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(JoinFlow), "OnDisconnected")]
internal class JoinFlowOnDisconnectedPatch
{
	private static void Postfix(JoinFlow __instance, NetErrorInfo info)
	{
		INetClientGameService netService = __instance.NetService;
		if (netService != null && netService.Platform == PlatformType.None)
		{
			TaskCompletionSource<LanPlayerNameResponseMessage> lanPlayerNameCompletion = LanPlayerNameService.Instance.LanPlayerNameCompletion;
			Task<LanPlayerNameResponseMessage> task = lanPlayerNameCompletion?.Task;
			if (task != null && !task.IsCompleted)
			{
				ClientConnectionFailedException exception = new ClientConnectionFailedException($"Unexpectedly disconnected from host while joining. Reason: {info.GetReason()}", info);
				lanPlayerNameCompletion.SetException(exception);
			}
		}
	}
}
