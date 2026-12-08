using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetHost), "StopHost")]
internal class ENetHostStopHostPatch
{
	private static void Postfix(ENetHost __instance)
	{
		LanHostResumeService.Instance.OnStopped(__instance);
		LanDiscoveryService.Instance.StopResponding();
	}
}
