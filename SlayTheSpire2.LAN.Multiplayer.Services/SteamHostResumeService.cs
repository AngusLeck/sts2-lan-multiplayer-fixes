using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using Steamworks;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class SteamHostResumeService
{
	private class ClientSession(ulong token)
	{
		public readonly ulong Token = token;

		public readonly LanReliableLink Link = new LanReliableLink();

		public bool ClientResumes;

		public bool Suspended;

		public ulong SuspendedAtMsec;
	}

	private class PendingConnection(HSteamNetConnection conn, SteamNetworkingIdentity identity, ulong sinceMsec)
	{
		public readonly HSteamNetConnection Conn = conn;

		public readonly SteamNetworkingIdentity Identity = identity;

		public readonly ulong SinceMsec = sinceMsec;
	}

	private class HostSessions
	{
		public readonly Dictionary<ulong, ClientSession> Clients = new Dictionary<ulong, ClientSession>();

		public readonly Dictionary<ulong, PendingConnection> Pending = new Dictionary<ulong, PendingConnection>();
	}

	private static readonly Lazy<SteamHostResumeService> Lazy = new Lazy<SteamHostResumeService>(() => new SteamHostResumeService());

	private const ulong PendingTimeoutMsec = 30000uL;

	private static readonly AccessTools.FieldRef<SteamHost, MegaCrit.Sts2.Core.Logging.Logger> RefLogger = AccessTools.FieldRefAccess<SteamHost, MegaCrit.Sts2.Core.Logging.Logger>("_logger");

	private static readonly AccessTools.FieldRef<NetHost, INetHostHandler> RefHandler = AccessTools.FieldRefAccess<NetHost, INetHostHandler>("_handler");

	private static readonly FieldInfo ConnectionsField = AccessTools.Field(typeof(SteamHost), "_connections");

	private static readonly Type ClientConnectionType = AccessTools.Inner(typeof(SteamHost), "ClientConnection");

	private static readonly FieldInfo ConnectionConnField = AccessTools.Field(ClientConnectionType, "conn");

	private static readonly FieldInfo ConnectionNetIdField = AccessTools.Field(ClientConnectionType, "netId");

	private readonly ConditionalWeakTable<SteamHost, HostSessions> _hosts = new ConditionalWeakTable<SteamHost, HostSessions>();

	public static SteamHostResumeService Instance => Lazy.Value;

	private SteamHostResumeService()
	{
	}

	public bool HasSession(SteamHost host, ulong steamId)
	{
		if (_hosts.TryGetValue(host, out HostSessions value))
		{
			return value.Clients.ContainsKey(steamId);
		}
		return false;
	}

	public bool OnNetStatusChanged(SteamHost host, SteamNetConnectionStatusChangedCallback_t data)
	{
		HostSessions orCreateValue = _hosts.GetOrCreateValue(host);
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(host);
		ulong steamID = data.m_info.m_identityRemote.GetSteamID64();
		ESteamNetworkingConnectionState eState = data.m_info.m_eState;
		if (orCreateValue.Pending.TryGetValue(steamID, out PendingConnection value) && value.Conn.m_HSteamNetConnection == data.m_hConn.m_HSteamNetConnection)
		{
			if (SteamResumePacketHelper.IsClosed(eState))
			{
				logger.Info($"Player {steamID}'s new connection closed before saying anything");
				SteamNetworkingSockets.CloseConnection(value.Conn, 1000, null, bEnableLinger: false);
				orCreateValue.Pending.Remove(steamID);
			}
			return false;
		}
		switch (eState)
		{
		case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
			if (orCreateValue.Clients.ContainsKey(steamID))
			{
				if (orCreateValue.Pending.Remove(steamID, out PendingConnection value3))
				{
					SteamNetworkingSockets.CloseConnection(value3.Conn, 1000, null, bEnableLinger: false);
				}
				orCreateValue.Pending[steamID] = new PendingConnection(data.m_hConn, data.m_info.m_identityRemote, Time.GetTicksMsec());
				logger.Info($"Player {steamID} connected again, waiting to see whether they're resuming");
				return false;
			}
			orCreateValue.Clients[steamID] = new ClientSession((ulong)Random.Shared.NextInt64());
			return true;
		case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
		case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
		{
			if (IndexOfConn(host, data.m_hConn) < 0)
			{
				return true;
			}
			orCreateValue.Clients.TryGetValue(steamID, out ClientSession value2);
			if (value2 != null && value2.ClientResumes)
			{
				LanReliableLink link = value2.Link;
				if (link != null && !link.Overflowed && !value2.Suspended && !SteamResumePacketHelper.IsDeliberateClose(eState, data.m_info.m_eEndReason))
				{
					SteamNetworkingSockets.CloseConnection(data.m_hConn, 2577, null, bEnableLinger: false);
					value2.Suspended = true;
					value2.SuspendedAtMsec = Time.GetTicksMsec();
					logger.Info($"Lost the connection to player {steamID} ({data.m_info.m_eEndReason}, {data.m_info.m_szEndDebug}), waiting for them to reconnect");
					return false;
				}
			}
			orCreateValue.Clients.Remove(steamID);
			return true;
		}
		default:
			return true;
		}
	}

	public void AfterNetStatusChanged(SteamHost host, SteamNetConnectionStatusChangedCallback_t data)
	{
		if (data.m_info.m_eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected && IndexOfConn(host, data.m_hConn) >= 0 && _hosts.TryGetValue(host, out HostSessions value) && value.Clients.TryGetValue(data.m_info.m_identityRemote.GetSteamID64(), out ClientSession value2))
		{
			SteamResumePacketHelper.SendResumePacket(data.m_hConn, LanResumePacketHelper.FromHello(value2.Token), NetTransferMode.Reliable);
		}
	}

	public void Update(SteamHost host)
	{
		HostSessions orCreateValue = _hosts.GetOrCreateValue(host);
		ulong ticksMsec = Time.GetTicksMsec();
		foreach (var (conn, key) in Connections(host))
		{
			orCreateValue.Clients.TryGetValue(key, out ClientSession value);
			if (value != null && value.Suspended)
			{
				continue;
			}
			foreach (SteamReceivedMessage item in SteamResumePacketHelper.Receive(conn))
			{
				Deliver(host, value, item);
			}
			if (value != null && value.ClientResumes && value.Link.ShouldSendAck(ticksMsec))
			{
				SteamResumePacketHelper.SendResumePacket(conn, LanResumePacketHelper.FromAck(value.Link.ReceivedCount), NetTransferMode.Unreliable);
			}
		}
		ulong key2;
		foreach (KeyValuePair<ulong, PendingConnection> item2 in orCreateValue.Pending.ToList())
		{
			item2.Deconstruct(out key2, out var value2);
			ulong steamId = key2;
			PendingConnection pending = value2;
			UpdatePending(host, orCreateValue, steamId, pending, ticksMsec);
		}
		ulong? num = null;
		ulong num2 = ticksMsec;
		foreach (KeyValuePair<ulong, ClientSession> client in orCreateValue.Clients)
		{
			client.Deconstruct(out key2, out var value3);
			ulong value4 = key2;
			ClientSession clientSession = value3;
			if (clientSession.Suspended && clientSession.SuspendedAtMsec <= num2)
			{
				num = value4;
				num2 = clientSession.SuspendedAtMsec;
			}
		}
		if (num.HasValue)
		{
			LocString locString = new LocString("gameplay_ui", "SlayTheSpire2.LAN.Multiplayer.WAITING_FOR_PLAYER");
			locString.Add("Player", PlatformUtil.GetPlayerNameRaw(PlatformType.Steam, num.Value));
			ConnectionStatusOverlay.Show(locString, ticksMsec - num2);
		}
	}

	private static void Deliver(SteamHost host, ClientSession? client, SteamReceivedMessage message)
	{
		if (SteamResumePacketHelper.TryUnwrap(message.Data, out LanResumePacketType type, out byte[] lanResumePacket))
		{
			if (type == LanResumePacketType.Ack && client != null)
			{
				client.ClientResumes = true;
				client.Link.Acknowledge(LanResumePacketHelper.AsULong(lanResumePacket));
				return;
			}
			RefLogger(host).Warn($"Got unexpected {type} packet from player {message.Sender}");
		}
		else
		{
			if (client != null && message.Mode == NetTransferMode.Reliable)
			{
				client.Link.RecordReceived();
			}
			RefHandler(host).OnPacketReceived(message.Sender, message.Data, message.Mode, message.Channel);
		}
	}

	private void UpdatePending(SteamHost host, HostSessions sessions, ulong steamId, PendingConnection pending, ulong now)
	{
		List<SteamReceivedMessage> list = SteamResumePacketHelper.Receive(pending.Conn);
		if (list.Count == 0)
		{
			if (now - pending.SinceMsec >= 30000)
			{
				RefLogger(host).Info($"Player {steamId}'s new connection said nothing, closing it");
				SteamNetworkingSockets.CloseConnection(pending.Conn, 1000, null, bEnableLinger: false);
				sessions.Pending.Remove(steamId);
			}
			return;
		}
		sessions.Pending.Remove(steamId);
		ClientSession clientSession;
		if (SteamResumePacketHelper.TryUnwrap(list[0].Data, out LanResumePacketType type, out byte[] lanResumePacket) && type == LanResumePacketType.ResumeRequest)
		{
			clientSession = Resume(host, sessions, steamId, pending, LanResumePacketHelper.AsResumeRequest(lanResumePacket));
		}
		else
		{
			clientSession = JoinAgain(host, sessions, steamId, pending);
			Deliver(host, clientSession, list[0]);
		}
		if (clientSession != null)
		{
			for (int i = 1; i < list.Count; i++)
			{
				Deliver(host, clientSession, list[i]);
			}
		}
	}

	private ClientSession? Resume(SteamHost host, HostSessions sessions, ulong steamId, PendingConnection pending, ENetLanResumeRequest request)
	{
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(host);
		int num = IndexOfNetId(host, steamId);
		sessions.Clients.TryGetValue(steamId, out ClientSession value);
		string text;
		if (num < 0 || value == null)
		{
			text = "no such session";
		}
		else if (request.netId != steamId)
		{
			text = "wrong player";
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
			logger.Warn($"Refused to resume player {steamId}: {text}");
			SteamResumePacketHelper.SendResumePacket(pending.Conn, LanResumePacketHelper.FromResumeResponse(new ENetLanResumeResponse
			{
				accepted = false
			}), NetTransferMode.Reliable);
			SteamNetworkingSockets.CloseConnection(pending.Conn, 1000, "Couldn't resume", bEnableLinger: true);
			return null;
		}
		if (!value.Suspended)
		{
			SteamNetworkingSockets.CloseConnection(ConnAt(host, num), 2577, "Replaced", bEnableLinger: false);
		}
		SetConnAt(host, num, pending.Conn);
		ulong num2 = (value.Suspended ? (Time.GetTicksMsec() - value.SuspendedAtMsec) : 0);
		value.Suspended = false;
		SteamResumePacketHelper.SendResumePacket(pending.Conn, LanResumePacketHelper.FromResumeResponse(new ENetLanResumeResponse
		{
			accepted = true,
			receivedCount = value.Link.ReceivedCount
		}), NetTransferMode.Reliable);
		List<byte[]> list = value.Link.Resume(request.receivedCount);
		foreach (byte[] item in list)
		{
			SteamResumePacketHelper.Send(pending.Conn, item, item.Length, NetTransferMode.Reliable);
		}
		logger.Info($"Player {steamId} reconnected after {(double)num2 / 1000.0:0.0}s, resent {list.Count} messages");
		return value;
	}

	private ClientSession JoinAgain(SteamHost host, HostSessions sessions, ulong steamId, PendingConnection pending)
	{
		RefLogger(host).Info($"Player {steamId} joined again, dropping their old connection");
		int num = IndexOfNetId(host, steamId);
		if (num >= 0)
		{
			SteamNetworkingSockets.CloseConnection(ConnAt(host, num), 1000, null, bEnableLinger: false);
			ConnectionsList(host).RemoveAt(num);
			RefHandler(host).OnPeerDisconnected(steamId, new NetErrorInfo(NetError.UnknownNetworkError, selfInitiated: false));
		}
		ClientSession clientSession = new ClientSession((ulong)Random.Shared.NextInt64());
		sessions.Clients[steamId] = clientSession;
		object obj = Activator.CreateInstance(ClientConnectionType);
		ConnectionConnField.SetValue(obj, pending.Conn);
		ConnectionNetIdField.SetValue(obj, pending.Identity);
		ConnectionsList(host).Add(obj);
		RefHandler(host).OnPeerConnected(steamId);
		SteamResumePacketHelper.SendResumePacket(pending.Conn, LanResumePacketHelper.FromHello(clientSession.Token), NetTransferMode.Reliable);
		return clientSession;
	}

	public bool BeforeSendMessageToClient(SteamHost host, ulong peerId, byte[] bytes, int length, NetTransferMode mode)
	{
		if (!_hosts.TryGetValue(host, out HostSessions value) || !value.Clients.TryGetValue(peerId, out ClientSession value2) || IndexOfNetId(host, peerId) < 0)
		{
			return true;
		}
		if (mode == NetTransferMode.Reliable)
		{
			value2.Link.RecordSent(bytes.AsSpan(0, length).ToArray());
		}
		return !value2.Suspended;
	}

	public void OnClientDisconnected(SteamHost host, ulong peerId)
	{
		if (_hosts.TryGetValue(host, out HostSessions value))
		{
			value.Clients.Remove(peerId);
			if (value.Pending.Remove(peerId, out PendingConnection value2))
			{
				SteamNetworkingSockets.CloseConnection(value2.Conn, 1000, null, bEnableLinger: false);
			}
		}
	}

	public void OnStopped(SteamHost host)
	{
		if (_hosts.TryGetValue(host, out HostSessions value))
		{
			foreach (PendingConnection value2 in value.Pending.Values)
			{
				SteamNetworkingSockets.CloseConnection(value2.Conn, 1000, null, bEnableLinger: false);
			}
		}
		_hosts.Remove(host);
		ConnectionStatusOverlay.Hide();
	}

	private static IList ConnectionsList(SteamHost host)
	{
		return (IList)ConnectionsField.GetValue(host);
	}

	private static List<(HSteamNetConnection Conn, ulong SteamId)> Connections(SteamHost host)
	{
		List<(HSteamNetConnection, ulong)> list = new List<(HSteamNetConnection, ulong)>();
		foreach (object item in ConnectionsList(host))
		{
			list.Add(((HSteamNetConnection)ConnectionConnField.GetValue(item), ((SteamNetworkingIdentity)ConnectionNetIdField.GetValue(item)).GetSteamID64()));
		}
		return list;
	}

	private static int IndexOfConn(SteamHost host, HSteamNetConnection conn)
	{
		return Connections(host).FindIndex(((HSteamNetConnection Conn, ulong SteamId) c) => c.Conn.m_HSteamNetConnection == conn.m_HSteamNetConnection);
	}

	private static int IndexOfNetId(SteamHost host, ulong steamId)
	{
		return Connections(host).FindIndex(((HSteamNetConnection Conn, ulong SteamId) c) => c.SteamId == steamId);
	}

	private static HSteamNetConnection ConnAt(SteamHost host, int index)
	{
		return (HSteamNetConnection)ConnectionConnField.GetValue(ConnectionsList(host)[index]);
	}

	private static void SetConnAt(SteamHost host, int index, HSteamNetConnection conn)
	{
		IList list = ConnectionsList(host);
		object obj = list[index];
		ConnectionConnField.SetValue(obj, conn);
		list[index] = obj;
	}
}
