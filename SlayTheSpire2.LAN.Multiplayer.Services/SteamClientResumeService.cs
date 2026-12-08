using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using MegaCrit.Sts2.Core.Platform.Steam;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using Steamworks;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class SteamClientResumeService
{
	private class Session(uint connection, ulong hostId)
	{
		public readonly LanReliableLink Link = new LanReliableLink();

		public uint Connection = connection;

		public readonly ulong HostId = hostId;

		public ulong? Token;

		public bool Reconnecting;

		public ulong LostAtMsec;

		public int Attempts;

		public ulong NextAttemptMsec;

		public ulong AttemptStartMsec;

		public HSteamNetConnection? Pending;

		public bool PendingConnected;

		public ulong LastUpdateTicksMsec;

		public long LastUpdateWallMsec;
	}

	private static readonly Lazy<SteamClientResumeService> Lazy = new Lazy<SteamClientResumeService>(() => new SteamClientResumeService());

	private const ulong AttemptTimeoutMsec = 15000uL;

	private const ulong RetryDelayMsec = 2000uL;

	private const long SleepGapMsec = 5000L;

	private static readonly AccessTools.FieldRef<MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient, HSteamNetConnection?> RefConn = AccessTools.FieldRefAccess<MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient, HSteamNetConnection?>("_conn");

	private static readonly AccessTools.FieldRef<MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient, bool> RefIsConnected = AccessTools.FieldRefAccess<MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient, bool>("_isConnected");

	private static readonly AccessTools.FieldRef<MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient, MegaCrit.Sts2.Core.Logging.Logger> RefLogger = AccessTools.FieldRefAccess<MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient, MegaCrit.Sts2.Core.Logging.Logger>("_logger");

	private static readonly AccessTools.FieldRef<NetClient, INetClientHandler> RefHandler = AccessTools.FieldRefAccess<NetClient, INetClientHandler>("_handler");

	private static readonly FieldInfo ConnectingField = AccessTools.Field(typeof(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient), "_connectingTaskCompletionSource");

	private static readonly MethodInfo DisconnectFromHostInternalMethod = AccessTools.Method(typeof(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient), "DisconnectFromHostInternal");

	private readonly ConditionalWeakTable<MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient, Session> _sessions = new ConditionalWeakTable<MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient, Session>();

	public static SteamClientResumeService Instance => Lazy.Value;

	private SteamClientResumeService()
	{
	}

	private Session? EnsureSession(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client)
	{
		_sessions.TryGetValue(client, out Session value);
		if (value != null && value.Reconnecting)
		{
			return value;
		}
		HSteamNetConnection? hSteamNetConnection = RefConn(client);
		if (hSteamNetConnection.HasValue)
		{
			HSteamNetConnection valueOrDefault = hSteamNetConnection.GetValueOrDefault();
			if (value == null || value.Connection != valueOrDefault.m_HSteamNetConnection)
			{
				value = new Session(valueOrDefault.m_HSteamNetConnection, client.HostNetId);
				_sessions.AddOrUpdate(client, value);
			}
			return value;
		}
		return value;
	}

	private static bool IsEstablished(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client)
	{
		if (RefIsConnected(client))
		{
			return ConnectingField.GetValue(client) == null;
		}
		return false;
	}

	public void Update(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client)
	{
		Session session = EnsureSession(client);
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(client);
		if (session != null)
		{
			long? num = SleptSinceLastUpdate(session);
			if (num.HasValue)
			{
				long valueOrDefault = num.GetValueOrDefault();
				if (session != null)
				{
					ulong? token = session.Token;
					if (token.HasValue)
					{
						LanReliableLink link = session.Link;
						if (link != null && !link.Overflowed && IsEstablished(client))
						{
							logger.Info($"Woke after about {valueOrDefault / 1000}s asleep, reconnecting to the host now");
							if (session.Reconnecting)
							{
								EndAttempt(session, 0uL);
							}
							else
							{
								BeginReconnect(client, session);
							}
						}
					}
				}
			}
		}
		if (session != null && session.Reconnecting)
		{
			UpdateReconnect(client, session);
			return;
		}
		HSteamNetConnection? hSteamNetConnection = RefConn(client);
		if (!hSteamNetConnection.HasValue)
		{
			return;
		}
		HSteamNetConnection valueOrDefault2 = hSteamNetConnection.GetValueOrDefault();
		foreach (SteamReceivedMessage item in SteamResumePacketHelper.Receive(valueOrDefault2))
		{
			Deliver(client, session, item);
		}
		if (session != null)
		{
			ulong? token = session.Token;
			if (token.HasValue && IsEstablished(client) && session.Link.ShouldSendAck(Time.GetTicksMsec()))
			{
				SendAck(valueOrDefault2, session);
			}
		}
	}

	private static void Deliver(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client, Session? session, SteamReceivedMessage message)
	{
		if (SteamResumePacketHelper.TryUnwrap(message.Data, out LanResumePacketType type, out byte[] lanResumePacket))
		{
			switch (type)
			{
			case LanResumePacketType.Hello:
				if (session != null)
				{
					session.Token = LanResumePacketHelper.AsULong(lanResumePacket);
					RefLogger(client).Info("Host can resume this session if the connection drops");
					HSteamNetConnection? hSteamNetConnection = RefConn(client);
					if (hSteamNetConnection.HasValue)
					{
						HSteamNetConnection valueOrDefault = hSteamNetConnection.GetValueOrDefault();
						SendAck(valueOrDefault, session);
					}
					break;
				}
				goto default;
			case LanResumePacketType.Ack:
				if (session != null)
				{
					session.Link.Acknowledge(LanResumePacketHelper.AsULong(lanResumePacket));
					break;
				}
				goto default;
			default:
				RefLogger(client).Warn($"Got unexpected {type} packet while connected to the host");
				break;
			}
		}
		else
		{
			if (session != null && message.Mode == NetTransferMode.Reliable)
			{
				session.Link.RecordReceived();
			}
			RefHandler(client).OnPacketReceived(message.Sender, message.Data, message.Mode, message.Channel);
		}
	}

	public void SendMessageToHost(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client, byte[] bytes, int length, NetTransferMode mode)
	{
		Session session = EnsureSession(client);
		if (session != null && mode == NetTransferMode.Reliable)
		{
			session.Link.RecordSent(bytes.AsSpan(0, length).ToArray());
		}
		if (session == null || !session.Reconnecting)
		{
			EResult eResult = SteamResumePacketHelper.Send(RefConn(client).Value, bytes, length, mode);
			if (eResult != EResult.k_EResultOK)
			{
				RefLogger(client).Warn($"Failed to send message length {length}: {eResult}");
			}
		}
	}

	public bool OnNetStatusChanged(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client, SteamNetConnectionStatusChangedCallback_t data)
	{
		if (!_sessions.TryGetValue(client, out Session value))
		{
			return true;
		}
		ESteamNetworkingConnectionState eState = data.m_info.m_eState;
		HSteamNetConnection? pending;
		if (value.Reconnecting)
		{
			pending = value.Pending;
			if (pending.HasValue)
			{
				HSteamNetConnection valueOrDefault = pending.GetValueOrDefault();
				if (valueOrDefault.m_HSteamNetConnection == data.m_hConn.m_HSteamNetConnection)
				{
					if (eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected)
					{
						value.PendingConnected = true;
						SteamResumePacketHelper.SendResumePacket(valueOrDefault, LanResumePacketHelper.FromResumeRequest(new ENetLanResumeRequest
						{
							netId = client.NetId,
							token = value.Token.Value,
							receivedCount = value.Link.ReceivedCount
						}), NetTransferMode.Reliable);
					}
					else if (SteamResumePacketHelper.IsClosed(eState))
					{
						RefLogger(client).Info($"Reconnect attempt {value.Attempts} failed: {data.m_info.m_eEndReason}, {data.m_info.m_szEndDebug}");
						EndAttempt(value, Time.GetTicksMsec());
					}
					return false;
				}
			}
			return false;
		}
		pending = RefConn(client);
		if (pending.HasValue && pending.GetValueOrDefault().m_HSteamNetConnection == data.m_hConn.m_HSteamNetConnection && SteamResumePacketHelper.IsClosed(eState) && IsEstablished(client) && value != null)
		{
			ulong? token = value.Token;
			if (token.HasValue)
			{
				LanReliableLink link = value.Link;
				if (link != null && !link.Overflowed && !SteamResumePacketHelper.IsDeliberateClose(eState, data.m_info.m_eEndReason))
				{
					RefLogger(client).Info($"Steam connection to the host dropped ({data.m_info.m_eEndReason}, {data.m_info.m_szEndDebug})");
					BeginReconnect(client, value);
					return false;
				}
			}
		}
		return true;
	}

	public void BeforeDisconnectFromHost(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client)
	{
		if (!_sessions.TryGetValue(client, out Session value))
		{
			return;
		}
		_sessions.Remove(client);
		if (value.Reconnecting)
		{
			HSteamNetConnection? pending = value.Pending;
			if (pending.HasValue)
			{
				HSteamNetConnection valueOrDefault = pending.GetValueOrDefault();
				SteamNetworkingSockets.CloseConnection(valueOrDefault, 1000, null, bEnableLinger: false);
			}
			ConnectionStatusOverlay.Hide();
		}
	}

	private static void SendAck(HSteamNetConnection conn, Session session)
	{
		SteamResumePacketHelper.SendResumePacket(conn, LanResumePacketHelper.FromAck(session.Link.ReceivedCount), NetTransferMode.Unreliable);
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

	private static void BeginReconnect(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client, Session session)
	{
		ulong ticksMsec = Time.GetTicksMsec();
		session.Reconnecting = true;
		session.LostAtMsec = ticksMsec;
		session.NextAttemptMsec = ticksMsec;
		session.Attempts = 0;
		HSteamNetConnection? hSteamNetConnection = RefConn(client);
		if (hSteamNetConnection.HasValue)
		{
			HSteamNetConnection valueOrDefault = hSteamNetConnection.GetValueOrDefault();
			SteamNetworkingSockets.CloseConnection(valueOrDefault, 2577, "Reconnecting", bEnableLinger: false);
		}
		RefLogger(client).Info($"Lost the connection to the host ({session.HostId}), reconnecting");
	}

	private void UpdateReconnect(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client, Session session)
	{
		ulong ticksMsec = Time.GetTicksMsec();
		ConnectionStatusOverlay.Show(new LocString("gameplay_ui", "SlayTheSpire2.LAN.Multiplayer.RECONNECTING_TO_HOST"), ticksMsec - session.LostAtMsec);
		if (!session.Pending.HasValue)
		{
			if (ticksMsec >= session.NextAttemptMsec)
			{
				StartAttempt(client, session, ticksMsec);
			}
			return;
		}
		if (session.PendingConnected)
		{
			List<SteamReceivedMessage> list = SteamResumePacketHelper.Receive(session.Pending.Value);
			for (int i = 0; i < list.Count; i++)
			{
				if (!SteamResumePacketHelper.TryUnwrap(list[i].Data, out LanResumePacketType type, out byte[] lanResumePacket) || type != LanResumePacketType.ResumeResponse)
				{
					continue;
				}
				if (FinishAttempt(client, session, LanResumePacketHelper.AsResumeResponse(lanResumePacket), ticksMsec))
				{
					for (int j = i + 1; j < list.Count; j++)
					{
						Deliver(client, session, list[j]);
					}
				}
				return;
			}
		}
		if (session.Pending.HasValue && ticksMsec - session.AttemptStartMsec >= 15000)
		{
			RefLogger(client).Info($"Reconnect attempt {session.Attempts} timed out");
			EndAttempt(session, ticksMsec);
		}
	}

	private static void StartAttempt(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client, Session session, ulong now)
	{
		SteamNetworkingIdentity identityRemote = new CSteamID(session.HostId).ToNetId();
		session.Pending = SteamNetworkingSockets.ConnectP2P(ref identityRemote, 0, 0, null);
		session.PendingConnected = false;
		session.AttemptStartMsec = now;
		session.Attempts++;
		if (session.Attempts <= 3 || session.Attempts % 10 == 0)
		{
			RefLogger(client).Info($"Reconnect attempt {session.Attempts} to the host ({session.HostId})");
		}
	}

	private static void EndAttempt(Session session, ulong now)
	{
		HSteamNetConnection? pending = session.Pending;
		if (pending.HasValue)
		{
			HSteamNetConnection valueOrDefault = pending.GetValueOrDefault();
			SteamNetworkingSockets.CloseConnection(valueOrDefault, 2577, null, bEnableLinger: false);
		}
		session.Pending = null;
		session.PendingConnected = false;
		session.NextAttemptMsec = now + 2000;
	}

	private bool FinishAttempt(MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient client, Session session, ENetLanResumeResponse response, ulong now)
	{
		MegaCrit.Sts2.Core.Logging.Logger logger = RefLogger(client);
		HSteamNetConnection value = session.Pending.Value;
		if (!response.accepted || !session.Link.CanResumeFrom(response.receivedCount))
		{
			logger.Warn($"The host wouldn't resume this session (accepted: {response.accepted}), disconnecting");
			_sessions.Remove(client);
			ConnectionStatusOverlay.Hide();
			RefConn(client) = value;
			DisconnectFromHostInternalMethod.Invoke(client, new object[4]
			{
				SteamDisconnectionReason.MiscTimeout,
				"The host couldn't resume the session",
				true,
				false
			});
			return false;
		}
		RefConn(client) = value;
		session.Connection = value.m_HSteamNetConnection;
		session.Pending = null;
		session.PendingConnected = false;
		session.Reconnecting = false;
		List<byte[]> list = session.Link.Resume(response.receivedCount);
		foreach (byte[] item in list)
		{
			SteamResumePacketHelper.Send(value, item, item.Length, NetTransferMode.Reliable);
		}
		SendAck(value, session);
		ConnectionStatusOverlay.Hide();
		logger.Info($"Reconnected to the host after {(double)(now - session.LostAtMsec) / 1000.0:0.0}s awake, resent {list.Count} messages");
		return true;
	}
}
