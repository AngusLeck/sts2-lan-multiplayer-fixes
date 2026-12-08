using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetHost), "SendMessageToClient")]
internal class ENetHostSendMessageToClientPatch
{
	private static bool Prefix(ENetHost __instance, ulong peerId, byte[] bytes, int length, NetTransferMode mode, int channel)
	{
		return !LanHostResumeService.Instance.SendMessageToClient(__instance, peerId, bytes, length, mode, channel);
	}
}
