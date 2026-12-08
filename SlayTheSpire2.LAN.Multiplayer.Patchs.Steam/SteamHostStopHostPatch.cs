using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamHost), "StopHost")]
internal class SteamHostStopHostPatch
{
	private static void Postfix(SteamHost __instance)
	{
		SteamHostResumeService.Instance.OnStopped(__instance);
	}
}
