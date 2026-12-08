using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;
using Steamworks;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamHost), "IsInLobby")]
internal class SteamHostIsInLobbyPatch
{
	private static bool Prefix(SteamHost __instance, SteamNetworkingIdentity id, ref bool __result)
	{
		if (!SteamHostResumeService.Instance.HasSession(__instance, id.GetSteamID64()))
		{
			return true;
		}
		__result = true;
		return false;
	}
}
