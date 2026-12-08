using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class LanHostResumeService
{
	private class ClientSession(ulong token)
	{
		public readonly ulong Token = token;

		public readonly LanReliableLink Link = new LanReliableLink();

		public bool ClientResumes;

		public bool Suspended;

		public ulong SuspendedAtMsec;
	}

	private class HostSessions
	{
		public readonly Dictionary<ulong, ClientSession> Clients = new Dictionary<ulong, ClientSession>();

		public readonly HashSet<ENetPacketPeer> ResumedPeers = new HashSet<ENetPacketPeer>();
	}

	private static readonly Lazy<LanHostResumeService> Lazy = new Lazy<LanHostResumeService>(() => new LanHostResumeService());

	private static readonly AccessTools.FieldRef<ENetHost, ENetConnection?> RefConnection = AccessTools.FieldRefAccess<ENetHost, ENetConnection>("_connection");

	private static readonly AccessTools.FieldRef<ENetHost, MegaCrit.Sts2.Core.Logging.Logger> RefLogger = AccessTools.FieldRefAccess<ENetHost, MegaCrit.Sts2.Core.Logging.Logger>("_logger");

	private static readonly FieldInfo ConnectedPeersField = AccessTools.Field(typeof(ENetHost), "_connectedPeers");

	private static readonly Type ClientConnectionType = AccessTools.Inner(typeof(ENetHost), "ClientConnection");

	private static readonly FieldInfo ConnectionNetIdField = AccessTools.Field(ClientConnectionType, "netId");

	private static readonly FieldInfo ConnectionPeerField = AccessTools.Field(ClientConnectionType, "peer");

	private static readonly MethodInfo DoClientHandshakeMethod = AccessTools.Method(typeof(ENetHost), "DoClientHandshake");

	private static readonly MethodInfo HandleClientDisconnectionMethod = AccessTools.Method(typeof(ENetHost), "HandleClientDisconnection");

	private static readonly int ReliableChannel = NetTransferMode.Reliable.ToChannelId();

	private static readonly int ReliableFlags = ENetUtil.FlagsFromMode(NetTransferMode.Reliable);

	private readonly ConditionalWeakTable<ENetHost, HostSessions> _hosts = new ConditionalWeakTable<ENetHost, HostSessions>();

	private readonly ThrottledErrorLog _errorLog = new ThrottledErrorLog();

	public static LanHostResumeService Instance => Lazy.Value;

	private LanHostResumeService()
	{
	}

	public void OnClientAccepted(ENetHost host, ulong netId, ENetPacketPeer peer)
	{
		ulong token = (ulong)Random.Shared.NextInt64();
		_hosts.GetOrCreateValue(host).Clients[netId] = new ClientSession(token);
		peer.Send(ReliableChannel, LanResumePacketHelper.FromHello(token), ReliableFlags);
	}

	public bool IsResumedPeer(ENetHost host, ENetPacketPeer peer)
	{
		if (_hosts.TryGetValue(host, out HostSessions value))
		{
			return value.ResumedPeers.Contains(peer);
		}
		return false;
	}

	public void Update(ENetHost host)
	{
		ENetConnection connection = RefConnection(host) ?? throw new InvalidOperationException("Must call StartHost first!");
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(host);
		HostSessions orCreateValue = _hosts.GetOrCreateValue(host);
		ENetServiceData? output;
		while (connection.TryService(out output))
		{
			ENetServiceData value = output.Value;
			ENetConnection.EventType type = value.type;
			ENetConnection.EventType num = type - -1;
			if ((ulong)num <= 4uL)
			{
				switch ((int)num)
				{
				case 0:
					_errorLog.Error(logger, "Got error from ENetConnection!");
					break;
				case 2:
					logger.Info($"Incoming connection from {value.peer.GetRemoteAddress()}:{value.peer.GetRemotePort()}");
					TaskHelper.RunSafely((Task)DoClientHandshakeMethod.Invoke(host, new object[1] { value.peer }));
					break;
				case 3:
					OnPeerDisconnected(host, orCreateValue, value);
					break;
				case 4:
					OnPacketReceived(host, orCreateValue, value);
					break;
				}
			}
		}
		ulong ticksMsec = Time.GetTicksMsec();
		ulong? num2 = null;
		ulong num3 = ticksMsec;
		foreach (var (num5, clientSession2) in orCreateValue.Clients.ToList())
		{
			int num6 = IndexOfNetId(host, num5);
			if (num6 < 0)
			{
				orCreateValue.Clients.Remove(num5);
			}
			else if (clientSession2.Suspended)
			{
				if (clientSession2.SuspendedAtMsec <= num3)
				{
					num2 = num5;
					num3 = clientSession2.SuspendedAtMsec;
				}
			}
			else if (clientSession2.ClientResumes && clientSession2.Link.ShouldSendAck(ticksMsec))
			{
				PeerAt(host, num6).Send(NetTransferMode.Unreliable.ToChannelId(), LanResumePacketHelper.FromAck(clientSession2.Link.ReceivedCount), ENetUtil.FlagsFromMode(NetTransferMode.Unreliable));
			}
		}
		if (num2.HasValue)
		{
			LocString locString = new LocString("gameplay_ui", "SlayTheSpire2.LAN.Multiplayer.WAITING_FOR_PLAYER");
			locString.Add("Player", LanPlayerNameService.Instance.PlayerNames.GetValueOrDefault(num2.Value) ?? num2.Value.ToString());
			ConnectionStatusOverlay.Show(locString, ticksMsec - num3);
		}
	}

	public bool SendMessageToClient(ENetHost host, ulong peerId, byte[] bytes, int length, NetTransferMode mode, int channel)
	{
		if (RefConnection(host) == null)
		{
			throw new InvalidOperationException("Must call StartHost first!");
		}
		int num = IndexOfNetId(host, peerId);
		if (num < 0)
		{
			return false;
		}
		byte[] allBytes = ENetPacket.FromAppMessage(bytes, length).AllBytes;
		ClientSession value = null;
		if (_hosts.TryGetValue(host, out HostSessions value2) && value2.Clients.TryGetValue(peerId, out value) && channel == ReliableChannel)
		{
			value.Link.RecordSent(allBytes);
		}
		if (value == null || !value.Suspended)
		{
			PeerAt(host, num).Send(channel, allBytes, ENetUtil.FlagsFromMode(mode));
		}
		return true;
	}

	public void DisconnectClient(ENetHost host, ulong peerId, NetError reason, bool now, bool notifyHandler)
	{
		RefLogger(host).Info($"Disconnecting client {peerId}, reason: {reason}. Now: {now}");
		if (RefConnection(host) == null)
		{
			throw new InvalidOperationException("Must call StartHost first!");
		}
		int num = IndexOfNetId(host, peerId);
		if (num < 0)
		{
			return;
		}
		ClientSession value = null;
		_hosts.TryGetValue(host, out HostSessions value2);
		value2?.Clients.Remove(peerId, out value);
		object obj = ConnectedPeers(host)[num];
		if (value == null || !value.Suspended)
		{
			ENetPacketPeer eNetPacketPeer = PeerAt(host, num);
			if (now)
			{
				RetirePeer(eNetPacketPeer);
			}
			else
			{
				ENetPacket eNetPacket = ENetPacket.FromDisconnection(new ENetDisconnection
				{
					reason = reason
				});
				eNetPacketPeer.Send(0, eNetPacket.AllBytes, 1);
				eNetPacketPeer.PeerDisconnectLater(4997454);
			}
		}
		HandleClientDisconnectionMethod.Invoke(host, new object[3] { obj, reason, notifyHandler });
	}

	public void OnStopped(ENetHost host)
	{
		_hosts.Remove(host);
		ConnectionStatusOverlay.Hide();
	}

	public bool DropStaleClient(ENetHost host, ulong netId)
	{
		int num = IndexOfNetId(host, netId);
		if (num < 0)
		{
			return false;
		}
		ClientSession value = null;
		_hosts.TryGetValue(host, out HostSessions value2);
		value2?.Clients.TryGetValue(netId, out value);
		if ((value == null || !value.Suspended) && PeerAt(host, num).IsActive())
		{
			return false;
		}
		value2?.Clients.Remove(netId);
		RefLogger(host).Info($"Player {netId} joined again, dropping their old connection");
		HandleClientDisconnectionMethod.Invoke(host, new object[3]
		{
			ConnectedPeers(host)[num],
			NetError.UnknownNetworkError,
			true
		});
		return true;
	}

	private static void OnPeerDisconnected(ENetHost host, HostSessions sessions, ENetServiceData data)
	{
		sessions.ResumedPeers.Remove(data.peer);
		int num = IndexOfPeer(host, data.peer);
		if (num < 0)
		{
			return;
		}
		ulong num2 = NetIdAt(host, num);
		bool flag = LanResumePacketHelper.IsGracefulDisconnect(data);
		if (sessions.Clients.TryGetValue(num2, out ClientSession value) && value != null && value.ClientResumes)
		{
			LanReliableLink link = value.Link;
			if (link != null && !link.Overflowed && !flag)
			{
				value.Suspended = true;
				value.SuspendedAtMsec = Time.GetTicksMsec();
				RefLogger(host).Info($"Lost the connection to player {num2}, waiting for them to reconnect");
				return;
			}
		}
		sessions.Clients.Remove(num2);
		RefLogger(host).Info($"Player {num2} disconnected{(flag ? "" : " and can't resume")}");
		HandleClientDisconnectionMethod.Invoke(host, new object[3]
		{
			ConnectedPeers(host)[num],
			flag ? NetError.Quit : NetError.UnknownNetworkError,
			true
		});
	}

	private static void OnPacketReceived(ENetHost host, HostSessions sessions, ENetServiceData data)
	{
		if (LanResumePacketHelper.TryGetType(data.packetData, out var type))
		{
			switch (type)
			{
			case LanResumePacketType.Ack:
			{
				ClientSession clientSession = ClientByPeer(host, sessions, data.peer);
				if (clientSession != null)
				{
					clientSession.ClientResumes = true;
					clientSession.Link.Acknowledge(LanResumePacketHelper.AsULong(data.packetData));
				}
				break;
			}
			case LanResumePacketType.ResumeRequest:
				Resume(host, sessions, data.peer, LanResumePacketHelper.AsResumeRequest(data.packetData));
				break;
			default:
				RefLogger(host).Warn($"Got unexpected {type} packet from a client");
				break;
			}
		}
		else
		{
			if (LanResumePacketHelper.IsReliableAppMessage(data))
			{
				ClientByPeer(host, sessions, data.peer)?.Link.RecordReceived();
			}
			ENetHostReversePatches.HandlePacketReceived(host, data);
		}
	}

	private static void Resume(ENetHost host, HostSessions sessions, ENetPacketPeer peer, ENetLanResumeRequest request)
	{
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(host);
		sessions.ResumedPeers.Add(peer);
		int num = IndexOfNetId(host, request.netId);
		sessions.Clients.TryGetValue(request.netId, out ClientSession value);
		string text;
		if (num < 0 || value == null)
		{
			text = "no such session";
		}
		else if (value.Token != request.token)
		{
			text = "wrong token";
		}
		else
		{
			text = ((!value.Link.CanResumeFrom(request.receivedCount)) ? "messages it missed are gone" : null);
		}
		if (text != null)
		{
			logger.Warn($"Refused to resume player {request.netId}: {text}");
			peer.Send(ReliableChannel, LanResumePacketHelper.FromResumeResponse(new ENetLanResumeResponse
			{
				accepted = false
			}), ReliableFlags);
			peer.PeerDisconnectLater(4997454);
			return;
		}
		ENetPacketPeer eNetPacketPeer = PeerAt(host, num);
		if (eNetPacketPeer != peer && eNetPacketPeer.IsActive())
		{
			RetirePeer(eNetPacketPeer);
		}
		SetPeerAt(host, num, peer);
		ulong num2 = (value.Suspended ? (Time.GetTicksMsec() - value.SuspendedAtMsec) : 0);
		value.Suspended = false;
		peer.Send(ReliableChannel, LanResumePacketHelper.FromResumeResponse(new ENetLanResumeResponse
		{
			accepted = true,
			receivedCount = value.Link.ReceivedCount
		}), ReliableFlags);
		List<byte[]> list = value.Link.Resume(request.receivedCount);
		foreach (byte[] item in list)
		{
			peer.Send(ReliableChannel, item, ReliableFlags);
		}
		logger.Info($"Player {request.netId} reconnected after {(double)num2 / 1000.0:0.0}s awake, resent {list.Count} messages");
	}

	public static void RetirePeer(ENetPacketPeer peer)
	{
		peer.PeerDisconnect(4997454);
	}

	private static ClientSession? ClientByPeer(ENetHost host, HostSessions sessions, ENetPacketPeer peer)
	{
		int num = IndexOfPeer(host, peer);
		if (num >= 0)
		{
			return sessions.Clients.GetValueOrDefault(NetIdAt(host, num));
		}
		return null;
	}

	private static IList ConnectedPeers(ENetHost host)
	{
		return (IList)ConnectedPeersField.GetValue(host);
	}

	private static int IndexOfNetId(ENetHost host, ulong netId)
	{
		IList list = ConnectedPeers(host);
		for (int i = 0; i < list.Count; i++)
		{
			if ((ulong)ConnectionNetIdField.GetValue(list[i]) == netId)
			{
				return i;
			}
		}
		return -1;
	}

	private static int IndexOfPeer(ENetHost host, ENetPacketPeer peer)
	{
		IList list = ConnectedPeers(host);
		for (int i = 0; i < list.Count; i++)
		{
			if (ConnectionPeerField.GetValue(list[i]) == peer)
			{
				return i;
			}
		}
		return -1;
	}

	private static ulong NetIdAt(ENetHost host, int index)
	{
		return (ulong)ConnectionNetIdField.GetValue(ConnectedPeers(host)[index]);
	}

	private static ENetPacketPeer PeerAt(ENetHost host, int index)
	{
		return (ENetPacketPeer)ConnectionPeerField.GetValue(ConnectedPeers(host)[index]);
	}

	private static void SetPeerAt(ENetHost host, int index, ENetPacketPeer peer)
	{
		IList list = ConnectedPeers(host);
		object obj = list[index];
		ConnectionPeerField.SetValue(obj, peer);
		list[index] = obj;
	}
}
