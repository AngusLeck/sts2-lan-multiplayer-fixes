using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetHost), "StartHost")]
internal class ENetHostStartHostPatch
{
	private static bool Prefix(ushort port, int maxClients, MegaCrit.Sts2.Core.Logging.Logger ____logger, ref ENetConnection? ____connection, ref bool ____isConnected, ref NetErrorInfo? __result)
	{
		____connection = new ENetConnection();
		Error error = ____connection.CreateHostBound("*", port, maxClients);
		if (error != Error.Ok)
		{
			____logger.Error($"Failed to create host! {error}");
			__result = new NetErrorInfo(error);
			return false;
		}
		____isConnected = true;
		LanDiscoveryService.Instance.StartResponding(port);
		return false;
	}
}
