using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(JoinFlow), "Cancel")]
internal class JoinFlowCancelPatch
{
	private static void Postfix(JoinFlow __instance)
	{
		INetClientGameService netService = __instance.NetService;
		if (netService != null && netService.Platform == PlatformType.None)
		{
			TaskCompletionSource<LanPlayerNameResponseMessage> lanPlayerNameCompletion = LanPlayerNameService.Instance.LanPlayerNameCompletion;
			Task<LanPlayerNameResponseMessage> task = lanPlayerNameCompletion?.Task;
			if (task != null && !task.IsCompleted)
			{
				lanPlayerNameCompletion.SetCanceled();
			}
		}
	}
}
