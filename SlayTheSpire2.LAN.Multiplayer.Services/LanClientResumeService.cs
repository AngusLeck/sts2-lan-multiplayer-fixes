using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Patchs.ENet;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class LanClientResumeService
{
	private class Session(string ip, ushort port, ulong netId)
	{
		public readonly LanReliableLink Link = new LanReliableLink();

		public readonly string Ip = ip;

		public readonly ushort Port = port;

		public readonly ulong NetId = netId;

		public ulong? Token;

		public bool Reconnecting;

		public ulong LostAtMsec;

		public int Attempts;

		public ulong NextAttemptMsec;

		public ulong AttemptStartMsec;

		public ENetConnection? PendingConnection;

		public ENetPacketPeer? PendingPeer;

		public ulong LastUpdateTicksMsec;

		public long LastUpdateWallMsec;
	}

	private static readonly Lazy<LanClientResumeService> Lazy = new Lazy<LanClientResumeService>(() => new LanClientResumeService());

	private const ulong AttemptTimeoutMsec = 5000uL;

	private const ulong RetryDelayMsec = 1000uL;

	private const long SleepGapMsec = 5000L;

	private static readonly AccessTools.FieldRef<ENetClient, ENetConnection?> RefConnection = AccessTools.FieldRefAccess<ENetClient, ENetConnection>("_connection");

	private static readonly AccessTools.FieldRef<ENetClient, ENetPacketPeer?> RefPeer = AccessTools.FieldRefAccess<ENetClient, ENetPacketPeer>("_peer");

	private static readonly AccessTools.FieldRef<ENetClient, bool> RefIsConnected = AccessTools.FieldRefAccess<ENetClient, bool>("_isConnected");

	private static readonly AccessTools.FieldRef<ENetClient, MegaCrit.Sts2.Core.Logging.Logger> RefLogger = AccessTools.FieldRefAccess<ENetClient, MegaCrit.Sts2.Core.Logging.Logger>("_logger");

	private static readonly AccessTools.FieldRef<NetClient, INetClientHandler> RefHandler = AccessTools.FieldRefAccess<NetClient, INetClientHandler>("_handler");

	private static readonly int ReliableChannel = NetTransferMode.Reliable.ToChannelId();

	private static readonly int ReliableFlags = ENetUtil.FlagsFromMode(NetTransferMode.Reliable);

	private readonly ConditionalWeakTable<ENetClient, Session> _sessions = new ConditionalWeakTable<ENetClient, Session>();

	private readonly ThrottledErrorLog _errorLog = new ThrottledErrorLog();

	public static LanClientResumeService Instance => Lazy.Value;

	private LanClientResumeService()
	{
	}

	public void OnConnected(ENetClient client, string ip, ushort port, ulong netId)
	{
		_sessions.AddOrUpdate(client, new Session(ip, port, netId));
	}

	public string? HostAddress(INetGameService netService)
	{
		if (!(netService is NetClientGameService { NetClient: ENetClient netClient }) || !_sessions.TryGetValue(netClient, out Session value))
		{
			return null;
		}
		return value.Ip;
	}

	public void Deliver(ENetClient client, ENetServiceData data)
	{
		if (RefIsConnected(client) && LanResumePacketHelper.IsReliableAppMessage(data) && _sessions.TryGetValue(client, out Session value))
		{
			value.Link.RecordReceived();
		}
		ENetClientConnectToHostPatch.HandleMessageReceived(client, data);
	}

	public void Update(ENetClient client)
	{
		if (RefConnection(client) == null)
		{
			throw new InvalidOperationException("Must call ConnectToHost first and wait for connection!");
		}
		_sessions.TryGetValue(client, out Session value);
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(client);
		if (value != null)
		{
			long? num = SleptSinceLastUpdate(value);
			if (num.HasValue)
			{
				long valueOrDefault = num.GetValueOrDefault();
				if (value != null)
				{
					ulong? token = value.Token;
					if (token.HasValue)
					{
						LanReliableLink link = value.Link;
						if (link != null && !link.Overflowed && RefIsConnected(client))
						{
							logger.Info($"Woke after about {valueOrDefault / 1000}s asleep, reconnecting to the host now");
							if (value.Reconnecting)
							{
								EndAttempt(value, 0uL);
							}
							else
							{
								BeginReconnect(client, value);
							}
						}
					}
				}
			}
		}
		if (value != null && value.Reconnecting)
		{
			UpdateReconnect(client, value);
			return;
		}
		while (true)
		{
			ENetPacketPeer eNetPacketPeer = RefPeer(client);
			if (eNetPacketPeer == null || !eNetPacketPeer.IsActive())
			{
				break;
			}
			ENetConnection eNetConnection = RefConnection(client);
			if (eNetConnection == null || !eNetConnection.TryService(out var output))
			{
				break;
			}
			ENetServiceData value2 = output.Value;
			ENetConnection.EventType type = value2.type;
			ENetConnection.EventType num2 = type - -1;
			if ((ulong)num2 > 4uL)
			{
				continue;
			}
			switch ((int)num2)
			{
			case 0:
				_errorLog.Error(logger, "Got error from ENetConnection!");
				break;
			case 2:
				logger.Debug("Received connect on client");
				break;
			case 3:
				logger.Debug($"Received disconnect on client. Already disconnected: {!RefIsConnected(client)}");
				if (!RefIsConnected(client))
				{
					break;
				}
				if (value != null)
				{
					ulong? token = value.Token;
					if (token.HasValue)
					{
						LanReliableLink link = value.Link;
						if (link != null && !link.Overflowed && !LanResumePacketHelper.IsGracefulDisconnect(value2))
						{
							BeginReconnect(client, value);
							return;
						}
					}
				}
				RefIsConnected(client) = false;
				RefHandler(client).OnDisconnectedFromHost(client.HostNetId, new NetErrorInfo(NetError.UnknownNetworkError, selfInitiated: false));
				break;
			case 4:
			{
				if (LanResumePacketHelper.TryGetType(value2.packetData, out var type2))
				{
					HandleResumePacket(client, value, type2, value2.packetData);
				}
				else
				{
					Deliver(client, value2);
				}
				break;
			}
			}
		}
		if (value != null)
		{
			ulong? token = value.Token;
			if (token.HasValue && RefIsConnected(client) && value.Link.ShouldSendAck(Time.GetTicksMsec()))
			{
				SendAck(RefPeer(client), value);
			}
		}
	}

	public void SendMessageToHost(ENetClient client, byte[] bytes, int length, NetTransferMode mode, int channel)
	{
		if (!RefIsConnected(client))
		{
			throw new InvalidOperationException("Tried to send message to host while disconnected!");
		}
		if (RefConnection(client) == null)
		{
			throw new InvalidOperationException("Must call ConnectToHost first and wait for connection!");
		}
		byte[] allBytes = ENetPacket.FromAppMessage(bytes, length).AllBytes;
		_sessions.TryGetValue(client, out Session value);
		if (value != null && channel == ReliableChannel)
		{
			value.Link.RecordSent(allBytes);
		}
		if (value == null || !value.Reconnecting)
		{
			RefPeer(client)?.Send(channel, allBytes, ENetUtil.FlagsFromMode(mode));
		}
	}

	public void DisconnectFromHost(ENetClient client, NetError reason, bool now)
	{
		_sessions.TryGetValue(client, out Session value);
		_sessions.Remove(client);
		ENetConnection eNetConnection = RefConnection(client);
		ENetPacketPeer eNetPacketPeer = RefPeer(client);
		bool flag = value?.Reconnecting ?? false;
		if (flag)
		{
			value.PendingPeer?.PeerDisconnectNow(4997454);
			value.PendingConnection?.Destroy();
			ConnectionStatusOverlay.Hide();
		}
		else
		{
			if (now)
			{
				eNetPacketPeer?.PeerDisconnectNow(4997454);
			}
			else
			{
				ENetPacket eNetPacket = ENetPacket.FromDisconnection(new ENetDisconnection
				{
					reason = reason
				});
				eNetPacketPeer?.Send(ReliableChannel, eNetPacket.AllBytes, ReliableFlags);
				eNetConnection?.Flush();
				eNetPacketPeer?.PeerDisconnect(4997454);
			}
			eNetConnection?.Flush();
		}
		if (RefIsConnected(client))
		{
			RefIsConnected(client) = false;
			RefHandler(client).OnDisconnectedFromHost(client.HostNetId, new NetErrorInfo(reason, selfInitiated: true));
			if (!flag)
			{
				eNetConnection?.Destroy();
			}
		}
	}

	private void HandleResumePacket(ENetClient client, Session? session, LanResumePacketType type, byte[] packetData)
	{
		switch (type)
		{
		case LanResumePacketType.Hello:
			if (session != null)
			{
				session.Token = LanResumePacketHelper.AsULong(packetData);
				RefLogger(client).Info("Host can resume this session if the connection drops");
				SendAck(RefPeer(client), session);
				return;
			}
			break;
		case LanResumePacketType.Ack:
			if (session != null)
			{
				session.Link.Acknowledge(LanResumePacketHelper.AsULong(packetData));
				return;
			}
			break;
		}
		RefLogger(client).Warn($"Got unexpected {type} packet while connected to the host");
	}

	private static void SendAck(ENetPacketPeer? peer, Session session)
	{
		peer?.Send(NetTransferMode.Unreliable.ToChannelId(), LanResumePacketHelper.FromAck(session.Link.ReceivedCount), ENetUtil.FlagsFromMode(NetTransferMode.Unreliable));
	}

	private static long? SleptSinceLastUpdate(Session session)
	{
		ulong ticksMsec = Time.GetTicksMsec();
		long num = DateTime.UtcNow.Ticks / 10000;
		bool flag = session.LastUpdateTicksMsec == 0;
		long num2 = num - session.LastUpdateWallMsec - (long)(ticksMsec - session.LastUpdateTicksMsec);
		session.LastUpdateTicksMsec = ticksMsec;
		session.LastUpdateWallMsec = num;
		if (flag || num2 < 5000)
		{
			return null;
		}
		return num2;
	}

	private static void BeginReconnect(ENetClient client, Session session)
	{
		ulong ticksMsec = Time.GetTicksMsec();
		session.Reconnecting = true;
		session.LostAtMsec = ticksMsec;
		session.NextAttemptMsec = ticksMsec;
		session.Attempts = 0;
		RefConnection(client)?.Destroy();
		RefLogger(client).Info($"Lost the connection to the host at {session.Ip}:{session.Port}, reconnecting");
	}

	private void UpdateReconnect(ENetClient client, Session session)
	{
		ulong ticksMsec = Time.GetTicksMsec();
		ConnectionStatusOverlay.Show(new LocString("gameplay_ui", "SlayTheSpire2.LAN.Multiplayer.RECONNECTING_TO_HOST"), ticksMsec - session.LostAtMsec);
		if (session.PendingConnection == null)
		{
			if (ticksMsec < session.NextAttemptMsec)
			{
				return;
			}
			StartAttempt(client, session, ticksMsec);
		}
		ENetServiceData? output;
		while (session.PendingConnection != null && session.PendingConnection.TryService(out output))
		{
			ENetServiceData value = output.Value;
			ENetConnection.EventType type = value.type;
			ENetConnection.EventType num = type - 1;
			if ((ulong)num > 2uL)
			{
				continue;
			}
			switch ((int)num)
			{
			case 0:
			{
				byte[] packet = LanResumePacketHelper.FromResumeRequest(new ENetLanResumeRequest
				{
					netId = session.NetId,
					token = session.Token.Value,
					receivedCount = session.Link.ReceivedCount
				});
				session.PendingPeer.Send(ReliableChannel, packet, ReliableFlags);
				break;
			}
			case 1:
				RefLogger(client).Info($"Reconnect attempt {session.Attempts} was turned away");
				EndAttempt(session, ticksMsec);
				return;
			case 2:
			{
				if (LanResumePacketHelper.TryGetType(value.packetData, out var type2) && type2 == LanResumePacketType.ResumeResponse)
				{
					FinishAttempt(client, session, LanResumePacketHelper.AsResumeResponse(value.packetData), ticksMsec);
					return;
				}
				break;
			}
			}
		}
		if (session.PendingConnection != null && ticksMsec - session.AttemptStartMsec >= 5000)
		{
			EndAttempt(session, ticksMsec);
		}
	}

	private static void StartAttempt(ENetClient client, Session session, ulong now)
	{
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(client);
		ENetConnection eNetConnection = new ENetConnection();
		Error error = eNetConnection.CreateHost();
		if (error != Error.Ok)
		{
			logger.Warn($"Couldn't create an ENet host to reconnect with: {error}");
			session.NextAttemptMsec = now + 1000;
			return;
		}
		ENetPacketPeer eNetPacketPeer = eNetConnection.ConnectToHost(session.Ip, session.Port);
		if (eNetPacketPeer == null)
		{
			eNetConnection.Destroy();
			session.NextAttemptMsec = now + 1000;
			return;
		}
		session.PendingConnection = eNetConnection;
		session.PendingPeer = eNetPacketPeer;
		session.AttemptStartMsec = now;
		session.Attempts++;
		if (session.Attempts <= 3 || session.Attempts % 10 == 0)
		{
			logger.Info($"Reconnect attempt {session.Attempts} to {session.Ip}:{session.Port}");
		}
	}

	private static void EndAttempt(Session session, ulong now)
	{
		session.PendingConnection?.Destroy();
		session.PendingPeer = null;
		session.PendingConnection = null;
		session.NextAttemptMsec = now + 1000;
	}

	private void FinishAttempt(ENetClient client, Session session, ENetLanResumeResponse response, ulong now)
	{
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(client);
		if (!response.accepted || !session.Link.CanResumeFrom(response.receivedCount))
		{
			logger.Warn($"The host wouldn't resume this session (accepted: {response.accepted}), disconnecting");
			session.PendingPeer?.PeerDisconnectNow(4997454);
			session.PendingConnection?.Destroy();
			session.PendingPeer = null;
			session.PendingConnection = null;
			session.Reconnecting = false;
			_sessions.Remove(client);
			ConnectionStatusOverlay.Hide();
			RefIsConnected(client) = false;
			RefHandler(client).OnDisconnectedFromHost(client.HostNetId, new NetErrorInfo(NetError.UnknownNetworkError, selfInitiated: false));
			return;
		}
		RefConnection(client) = session.PendingConnection;
		RefPeer(client) = session.PendingPeer;
		session.PendingConnection = null;
		session.PendingPeer = null;
		session.Reconnecting = false;
		ENetPacketPeer eNetPacketPeer = RefPeer(client);
		List<byte[]> list = session.Link.Resume(response.receivedCount);
		foreach (byte[] item in list)
		{
			eNetPacketPeer.Send(ReliableChannel, item, ReliableFlags);
		}
		SendAck(eNetPacketPeer, session);
		ConnectionStatusOverlay.Hide();
		logger.Info($"Reconnected to the host after {(double)(now - session.LostAtMsec) / 1000.0:0.0}s awake, resent {list.Count} messages");
	}
}
