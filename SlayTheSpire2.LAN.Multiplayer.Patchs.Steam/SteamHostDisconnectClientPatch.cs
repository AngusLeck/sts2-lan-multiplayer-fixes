using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamHost), "DisconnectClient")]
internal class SteamHostDisconnectClientPatch
{
	private static void Prefix(SteamHost __instance, ulong peerId)
	{
		SteamHostResumeService.Instance.OnClientDisconnected(__instance, peerId);
	}
}
