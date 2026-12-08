using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamHost), "Update")]
internal class SteamHostUpdatePatch
{
	private static bool Prefix(SteamHost __instance)
	{
		SteamHostResumeService.Instance.Update(__instance);
		return false;
	}
}
