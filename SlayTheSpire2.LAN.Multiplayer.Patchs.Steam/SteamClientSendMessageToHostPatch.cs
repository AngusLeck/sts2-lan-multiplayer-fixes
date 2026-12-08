using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Steam;

[HarmonyPatch(typeof(SteamClient), "SendMessageToHost")]
internal class SteamClientSendMessageToHostPatch
{
	private static bool Prefix(SteamClient __instance, byte[] bytes, int length, NetTransferMode mode)
	{
		SteamClientResumeService.Instance.SendMessageToHost(__instance, bytes, length, mode);
		return false;
	}
}
