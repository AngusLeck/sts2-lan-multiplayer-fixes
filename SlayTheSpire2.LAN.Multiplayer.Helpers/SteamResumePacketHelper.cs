using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using Steamworks;

namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal static class SteamResumePacketHelper
{
	private const byte Marker = 245;

	public const int ResumingCloseReason = 2577;

	private static readonly nint[] MessageBuffer = new nint[64];

	public static byte[] Wrap(byte[] lanResumePacket)
	{
		byte[] array = new byte[lanResumePacket.Length + 1];
		array[0] = 245;
		lanResumePacket.CopyTo(array, 1);
		return array;
	}

	public static bool TryUnwrap(byte[] message, out LanResumePacketType type, out byte[] lanResumePacket)
	{
		type = (LanResumePacketType)0;
		lanResumePacket = Array.Empty<byte>();
		if (message.Length < 2 || message[0] != 245 || !Enum.IsDefined(typeof(LanResumePacketType), message[1]))
		{
			return false;
		}
		type = (LanResumePacketType)message[1];
		lanResumePacket = message[1..];
		return true;
	}

	public static bool IsDeliberateClose(ESteamNetworkingConnectionState state, int endReason)
	{
		if (state == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer && endReason >= 1000 && endReason < 3000)
		{
			return endReason != 2577;
		}
		return false;
	}

	public static bool IsClosed(ESteamNetworkingConnectionState state)
	{
		if ((uint)(state - 4) <= 1u)
		{
			return true;
		}
		return false;
	}

	public static EResult Send(HSteamNetConnection conn, byte[] bytes, int length, NetTransferMode mode)
	{
		GCHandle gCHandle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
		try
		{
			long pOutMessageNumber;
			return SteamNetworkingSockets.SendMessageToConnection(conn, gCHandle.AddrOfPinnedObject(), (uint)length, SteamUtil.FlagsFromMode(mode), out pOutMessageNumber);
		}
		finally
		{
			gCHandle.Free();
		}
	}

	public static EResult SendResumePacket(HSteamNetConnection conn, byte[] lanResumePacket, NetTransferMode mode)
	{
		byte[] array = Wrap(lanResumePacket);
		return Send(conn, array, array.Length, mode);
	}

	public static List<SteamReceivedMessage> Receive(HSteamNetConnection conn)
	{
		List<SteamReceivedMessage> list = new List<SteamReceivedMessage>();
		int num;
		do
		{
			num = SteamNetworkingSockets.ReceiveMessagesOnConnection(conn, MessageBuffer, MessageBuffer.Length);
			for (int i = 0; i < num; i++)
			{
				nint num2 = MessageBuffer[i];
				try
				{
					SteamNetworkingMessage_t steamNetworkingMessage_t = Marshal.PtrToStructure<SteamNetworkingMessage_t>(num2);
					byte[] array = new byte[steamNetworkingMessage_t.m_cbSize];
					Marshal.Copy(steamNetworkingMessage_t.m_pData, array, 0, steamNetworkingMessage_t.m_cbSize);
					list.Add(new SteamReceivedMessage(steamNetworkingMessage_t.m_identityPeer.GetSteamID().m_SteamID, array, SteamUtil.ModeFromFlags(steamNetworkingMessage_t.m_nFlags), steamNetworkingMessage_t.m_nChannel));
				}
				catch (Exception value)
				{
					Log.Error($"[LAN] Failed to read Steam message {i + 1} of {num}: {value}");
				}
				finally
				{
					SteamNetworkingMessage_t.Release(num2);
				}
			}
		}
		while (num == MessageBuffer.Length);
		return list;
	}
}
