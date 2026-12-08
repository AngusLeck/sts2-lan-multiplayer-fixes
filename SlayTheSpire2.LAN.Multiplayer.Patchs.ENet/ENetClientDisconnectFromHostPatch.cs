using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetClient), "DisconnectFromHost")]
internal class ENetClientDisconnectFromHostPatch
{
	private static bool Prefix(ENetClient __instance, NetError reason, bool now)
	{
		LanClientResumeService.Instance.DisconnectFromHost(__instance, reason, now);
		return false;
	}
}
