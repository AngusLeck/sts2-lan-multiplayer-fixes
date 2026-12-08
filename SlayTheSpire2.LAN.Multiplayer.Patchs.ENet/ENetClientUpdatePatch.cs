using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetClient), "Update")]
internal class ENetClientUpdatePatch
{
	private static bool Prefix(ENetClient __instance)
	{
		LanClientResumeService.Instance.Update(__instance);
		return false;
	}
}
