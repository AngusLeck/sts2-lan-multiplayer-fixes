using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamHost), "SendMessageToClient")]
internal class SteamHostSendMessageToClientPatch
{
	private static bool Prefix(SteamHost __instance, ulong peerId, byte[] bytes, int length, NetTransferMode mode)
	{
		return SteamHostResumeService.Instance.BeforeSendMessageToClient(__instance, peerId, bytes, length, mode);
	}
}
