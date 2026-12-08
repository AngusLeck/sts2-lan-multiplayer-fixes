using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamClient), "Update")]
internal class SteamClientUpdatePatch
{
	private static bool Prefix(SteamClient __instance)
	{
		SteamClientResumeService.Instance.Update(__instance);
		return false;
	}
}
