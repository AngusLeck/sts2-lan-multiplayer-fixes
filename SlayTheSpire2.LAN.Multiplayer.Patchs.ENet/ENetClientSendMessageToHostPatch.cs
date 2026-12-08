using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetClient), "SendMessageToHost")]
internal class ENetClientSendMessageToHostPatch
{
	private static bool Prefix(ENetClient __instance, byte[] bytes, int length, NetTransferMode mode, int channel)
	{
		LanClientResumeService.Instance.SendMessageToHost(__instance, bytes, length, mode, channel);
		return false;
	}
}
