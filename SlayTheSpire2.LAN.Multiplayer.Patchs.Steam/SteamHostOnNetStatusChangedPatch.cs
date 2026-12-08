using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;
using Steamworks;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamHost), "OnNetStatusChanged")]
internal class SteamHostOnNetStatusChangedPatch
{
	private static bool Prefix(SteamHost __instance, SteamNetConnectionStatusChangedCallback_t data)
	{
		return SteamHostResumeService.Instance.OnNetStatusChanged(__instance, data);
	}

	private static void Postfix(SteamHost __instance, SteamNetConnectionStatusChangedCallback_t data)
	{
		SteamHostResumeService.Instance.AfterNetStatusChanged(__instance, data);
	}
}
