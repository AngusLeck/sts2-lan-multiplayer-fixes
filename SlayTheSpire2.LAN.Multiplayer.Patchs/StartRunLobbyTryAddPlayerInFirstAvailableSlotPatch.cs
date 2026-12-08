using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Runs;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(StartRunLobby), "TryAddPlayerInFirstAvailableSlot")]
internal class StartRunLobbyTryAddPlayerInFirstAvailableSlotPatch
{
	private static void Prefix(StartRunLobby __instance, ref int maxStandardAscension, ref int maxBlitzAscension)
	{
		if (__instance.NetService.Type.IsMultiplayer() && __instance.GameMode != GameMode.Daily)
		{
			maxStandardAscension = 10;
			maxBlitzAscension = 5;
		}
	}
}
