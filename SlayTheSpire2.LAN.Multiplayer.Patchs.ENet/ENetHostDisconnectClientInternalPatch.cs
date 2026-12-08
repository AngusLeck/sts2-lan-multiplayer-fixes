using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetHost), "DisconnectClientInternal")]
internal class ENetHostDisconnectClientInternalPatch
{
	private static bool Prefix(ENetHost __instance, ulong peerId, NetError reason, bool now, bool notifyHandler)
	{
		LanHostResumeService.Instance.DisconnectClient(__instance, peerId, reason, now, notifyHandler);
		return false;
	}
}
