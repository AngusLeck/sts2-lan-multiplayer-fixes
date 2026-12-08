using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

[HarmonyPatch(typeof(ENetClient), "ConnectToHost")]
internal class ENetClientConnectToHostPatch
{
	[HarmonyReversePatch(HarmonyReversePatchType.Original)]
	[HarmonyPatch(typeof(ENetClient), "HandleMessageReceived")]
	internal static void HandleMessageReceived(ENetClient instance, ENetServiceData data)
	{
		throw new NotImplementedException();
	}

	private static bool Prefix(ENetClient __instance, ulong netId, string ip, ushort port, CancellationToken cancelToken, MegaCrit.Sts2.Core.Logging.Logger ____logger, INetClientHandler ____handler, ref Task<NetErrorInfo?> __result)
	{
		__result = TaskGenericHelper.RunSafely(ConnectToHost(__instance, ____logger, ____handler, netId, ip, port, cancelToken));
		return false;
	}

	private static async Task<NetErrorInfo?> ConnectToHost(ENetClient eNetClient, MegaCrit.Sts2.Core.Logging.Logger logger, INetClientHandler handler, ulong netId, string ip, ushort port, CancellationToken cancelToken)
	{
		List<ENetServiceData> bufferedPackets;
		ulong num;
		while (true)
		{
			ENetConnection connection = new ENetConnection();
			Traverse.Create(eNetClient).Field("_connection").SetValue(connection);
			Error error = connection.CreateHost();
			if (error != Error.Ok)
			{
				logger.Error($"Couldn't open a socket to connect with: {error}");
				return new NetErrorInfo(NetError.UnknownNetworkError, selfInitiated: false);
			}
			logger.Info($"Connecting to {NetAddressHelper.FormatEndPoint(ip, port)} as net ID {netId}; this device is at {LanDiscoveryService.DescribeLocalAddresses()}");
			ENetPacketPeer peer = connection.ConnectToHost(ip, port);
			if (peer == null)
			{
				logger.Error($"Couldn't start a connection to {NetAddressHelper.FormatEndPoint(ip, port)}");
				return new NetErrorInfo(NetError.UnknownNetworkError, selfInitiated: false);
			}
			Traverse.Create(eNetClient).Field("_peer").SetValue(peer);
			int timeoutTimer = 0;
			ENetServiceData? output;
			while (!connection.TryService(out output) || !output.HasValue || output.GetValueOrDefault().type != ENetConnection.EventType.Connect)
			{
				await Task.Delay(100, cancelToken);
				if (cancelToken.IsCancellationRequested)
				{
					eNetClient.DisconnectFromHost(NetError.CancelledJoin);
					logger.Warn("User cancelled join flow");
					return null;
				}
				timeoutTimer += 100;
				if (timeoutTimer > 10000)
				{
					peer.Reset();
					logger.Error($"Connection to {NetAddressHelper.FormatEndPoint(ip, port)} timed out: nothing answered within 10 seconds");
					return new NetErrorInfo(NetError.Timeout, selfInitiated: false);
				}
			}
			if (peer.GetState() != ENetPacketPeer.PeerState.Connected)
			{
				logger.Error($"Connection to {NetAddressHelper.FormatEndPoint(ip, port)} failed!");
				return new NetErrorInfo(NetError.UnknownNetworkError, selfInitiated: false);
			}
			logger.Info($"Connected to {NetAddressHelper.FormatEndPoint(ip, port)}");
			bufferedPackets = new List<ENetServiceData>();
			NetErrorInfo? result;
			(result, num) = await SendAndWaitForNetIdAck(eNetClient, logger, peer, connection, netId, bufferedPackets, cancelToken);
			if (!result.HasValue)
			{
				break;
			}
			peer.PeerDisconnect();
			if (result.Value.GetReason() == NetError.Kicked)
			{
				netId = num;
				continue;
			}
			return result;
		}
		Traverse.Create(eNetClient).Field("_netId").SetValue(num);
		Traverse.Create(eNetClient).Field("_isConnected").SetValue(true);
		LanClientResumeService.Instance.OnConnected(eNetClient, ip, port, num);
		handler.OnConnectedToHost();
		foreach (ENetServiceData item in bufferedPackets)
		{
			LanClientResumeService.Instance.Deliver(eNetClient, item);
		}
		return null;
	}

	private static async Task<(NetErrorInfo?, ulong)> SendAndWaitForNetIdAck(ENetClient eNetClient, MegaCrit.Sts2.Core.Logging.Logger logger, ENetPacketPeer peer, ENetConnection connection, ulong netId, List<ENetServiceData> bufferedPackets, CancellationToken cancelToken)
	{
		logger.Info($"Sending handshake with net ID {netId}");
		ENetPacket eNetPacket = ENetPacket.FromHandshakeRequest(new ENetHandshakeRequest
		{
			netId = netId
		});
		peer.Send(0, eNetPacket.AllBytes, 1);
		bool receivedAck = false;
		int timeoutTimer = 0;
		while (!receivedAck)
		{
			await Task.Delay(100, cancelToken);
			if (cancelToken.IsCancellationRequested)
			{
				logger.Warn("User cancelled join flow");
				eNetClient.DisconnectFromHost(NetError.CancelledJoin);
				return (null, netId);
			}
			if (connection.TryService(out var output) && output.HasValue && output.GetValueOrDefault().type == ENetConnection.EventType.Receive)
			{
				ENetPacket eNetPacket2 = new ENetPacket(output.Value.packetData);
				if (eNetPacket2.PacketType == ENetPacketType.ApplicationMessage)
				{
					bufferedPackets.Add(output.Value);
					continue;
				}
				ENetLanHandshakeResponse eNetLanHandshakeResponse = LanHandshakeResponseHelper.AsLanHandshakeResponse(eNetPacket2);
				if (eNetLanHandshakeResponse.netId != netId)
				{
					logger.Error($"Received net ID ({eNetLanHandshakeResponse.netId}) during handshake that did not match ours!");
					return (new NetErrorInfo(NetError.InternalError, selfInitiated: false), netId);
				}
				if (eNetLanHandshakeResponse.status == ENetHandshakeStatus.IdCollision)
				{
					logger.Warn($"NetID:{netId} already occupied, Next try host send new NetID:{eNetLanHandshakeResponse.newNetId}");
					return (new NetErrorInfo(NetError.Kicked, selfInitiated: false), eNetLanHandshakeResponse.newNetId);
				}
				if (eNetLanHandshakeResponse.status != ENetHandshakeStatus.Success)
				{
					logger.Error($"Received non-success code during handshake ({eNetLanHandshakeResponse.status})!");
					return (new NetErrorInfo(NetError.Kicked, selfInitiated: false), netId);
				}
				receivedAck = true;
			}
			timeoutTimer += 100;
			if (timeoutTimer > 10000)
			{
				logger.Error("Timed out waiting for " + peer.GetRemoteAddress() + " to acknowledge the handshake!");
				eNetClient.DisconnectFromHost(NetError.Timeout);
				return (new NetErrorInfo(NetError.Timeout, selfInitiated: false), netId);
			}
		}
		return (null, netId);
	}
}
