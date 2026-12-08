using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetHost), "DoClientHandshake")]
internal class ENetHostDoClientHandshakePatch
{
	private static bool Prefix(ENetHost __instance, ENetPacketPeer peer, MegaCrit.Sts2.Core.Logging.Logger ____logger, IList ____receivedHandshakes, IList ____connectedPeers, INetHostHandler ____handler, ref Task __result)
	{
		__result = TaskHelper.RunSafely(DoClientHandshake(__instance, ____logger, ____receivedHandshakes, ____connectedPeers, ____handler, peer));
		return false;
	}

	private static async Task DoClientHandshake(ENetHost eNetHost, MegaCrit.Sts2.Core.Logging.Logger logger, IList receivedHandshakes, IList connectedPeers, INetHostHandler handler, ENetPacketPeer peer)
	{
		peer.SetTimeout(24, 20000, 20000);
		int timeoutTimer = 0;
		object handshake = null;
		while (handshake == null)
		{
			foreach (object receivedHandshake in receivedHandshakes)
			{
				if (Traverse.Create(receivedHandshake).Field("conn").Field("peer")
					.GetValue() == peer)
				{
					handshake = receivedHandshake;
					break;
				}
			}
			if (handshake == null)
			{
				if (LanHostResumeService.Instance.IsResumedPeer(eNetHost, peer))
				{
					return;
				}
				await Task.Delay(100);
				timeoutTimer += 100;
				if (timeoutTimer >= 10000)
				{
					logger.Error("Timed out waiting for a handshake from " + peer.GetRemoteAddress() + "!");
					LanHostResumeService.RetirePeer(peer);
					return;
				}
			}
		}
		object value = Traverse.Create(handshake).Field("conn").GetValue();
		ulong value2 = Traverse.Create(value).Field("netId").GetValue<ulong>();
		ENetPacketPeer value3 = Traverse.Create(value).Field("peer").GetValue<ENetPacketPeer>();
		HashSet<ulong> hashSet = new HashSet<ulong>(eNetHost.ConnectedPeerIds);
		if (hashSet.Contains(value2) && LanHostResumeService.Instance.DropStaleClient(eNetHost, value2))
		{
			hashSet.Remove(value2);
		}
		if (hashSet.Contains(value2))
		{
			uint num;
			for (num = 1000u; hashSet.Contains(num); num += 1000)
			{
			}
			logger.Info($"Second client attempted to connect with peer ID {value2}, disconnecting them and return new NetId:{num}");
			ENetPacket eNetPacket = LanHandshakeResponseHelper.FromLanHandshakeResponse(new ENetLanHandshakeResponse
			{
				netId = value2,
				newNetId = num,
				status = ENetHandshakeStatus.IdCollision
			});
			value3.Send(0, eNetPacket.AllBytes, 1);
			value3.PeerDisconnectLater();
		}
		else
		{
			logger.Debug($"Acknowledging handshake for peer with ID {value2}");
			ENetPacket eNetPacket2 = LanHandshakeResponseHelper.FromLanHandshakeResponse(new ENetLanHandshakeResponse
			{
				netId = value2,
				newNetId = value2,
				status = ENetHandshakeStatus.Success
			});
			value3.Send(0, eNetPacket2.AllBytes, 1);
			LanHostResumeService.Instance.OnClientAccepted(eNetHost, value2, value3);
			connectedPeers.Add(value);
			handler.OnPeerConnected(value2);
		}
	}
}
