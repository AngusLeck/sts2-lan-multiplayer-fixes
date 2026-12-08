using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamClient), "DisconnectFromHost")]
internal class SteamClientDisconnectFromHostPatch
{
	private static void Prefix(SteamClient __instance)
	{
		SteamClientResumeService.Instance.BeforeDisconnectFromHost(__instance);
	}
}
