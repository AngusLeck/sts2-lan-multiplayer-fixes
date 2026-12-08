using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetHost), "Update")]
internal class ENetHostUpdatePatch
{
	private static bool Prefix(ENetHost __instance)
	{
		LanHostResumeService.Instance.Update(__instance);
		LanDiscoveryService.Instance.Respond();
		return false;
	}
}
