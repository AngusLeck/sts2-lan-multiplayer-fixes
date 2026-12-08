using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;
using Steamworks;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient), "OnNetStatusChanged")]
internal class SteamClientOnNetStatusChangedPatch
{
	private static bool Prefix(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient __instance, SteamNetConnectionStatusChangedCallback_t data)
	{
		return SteamClientResumeService.Instance.OnNetStatusChanged(__instance, data);
	}
}
