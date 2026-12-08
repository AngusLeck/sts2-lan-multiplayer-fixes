using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch]
internal class ENetHostReversePatches
{
	[HarmonyReversePatch(HarmonyReversePatchType.Original)]
	[HarmonyPatch(typeof(ENetHost), "HandlePacketReceived")]
	internal static void HandlePacketReceived(ENetHost instance, ENetServiceData data)
	{
		throw new NotImplementedException();
	}
}
