using System;
using System.Buffers.Binary;
using Godot.Collections;
using MegaCrit.Sts2.Core.Multiplayer.Transport.ENet;
using SlayTheSpire2.LAN.Multiplayer.Models;

namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal class LanResumePacketHelper
{
	public const int GracefulDisconnectData = 4997454;

	public const int ReliableFlags = 1;

	public static bool TryGetType(byte[] packetData, out LanResumePacketType type)
	{
		type = (LanResumePacketType)0;
		if (packetData.Length == 0 || !Enum.IsDefined(typeof(LanResumePacketType), packetData[0]))
		{
			return false;
		}
		type = (LanResumePacketType)packetData[0];
		return true;
	}

	public static bool IsReliableAppMessage(ENetServiceData data)
	{
		if (data.channel == 0 && data.packetData.Length != 0)
		{
			return data.packetData[0] == 3;
		}
		return false;
	}

	public static bool IsGracefulDisconnect(ENetServiceData data)
	{
		Godot.Collections.Array originalData = data.originalData;
		if (originalData != null && originalData.Count > 2)
		{
			return data.originalData[2].AsInt32() == 4997454;
		}
		return false;
	}

	public static byte[] FromHello(ulong token)
	{
		return WithULongs(LanResumePacketType.Hello, token);
	}

	public static byte[] FromAck(ulong receivedCount)
	{
		return WithULongs(LanResumePacketType.Ack, receivedCount);
	}

	public static ulong AsULong(byte[] packetData)
	{
		return BinaryPrimitives.ReadUInt64BigEndian(packetData.AsSpan(1, 8));
	}

	public static byte[] FromResumeRequest(ENetLanResumeRequest request)
	{
		return WithULongs(LanResumePacketType.ResumeRequest, request.netId, request.token, request.receivedCount);
	}

	public static ENetLanResumeRequest AsResumeRequest(byte[] packetData)
	{
		Span<byte> span = packetData.AsSpan();
		return new ENetLanResumeRequest
		{
			netId = BinaryPrimitives.ReadUInt64BigEndian(span.Slice(1, 8)),
			token = BinaryPrimitives.ReadUInt64BigEndian(span.Slice(9, 8)),
			receivedCount = BinaryPrimitives.ReadUInt64BigEndian(span.Slice(17, 8))
		};
	}

	public static byte[] FromResumeResponse(ENetLanResumeResponse response)
	{
		byte[] array = new byte[10]
		{
			67,
			response.accepted ? ((byte)1) : ((byte)0),
			0,
			0,
			0,
			0,
			0,
			0,
			0,
			0
		};
		BinaryPrimitives.WriteUInt64BigEndian(array.AsSpan(2, 8), response.receivedCount);
		return array;
	}

	public static ENetLanResumeResponse AsResumeResponse(byte[] packetData)
	{
		return new ENetLanResumeResponse
		{
			accepted = (packetData[1] == 1),
			receivedCount = BinaryPrimitives.ReadUInt64BigEndian(packetData.AsSpan(2, 8))
		};
	}

	private static byte[] WithULongs(LanResumePacketType type, params ulong[] values)
	{
		byte[] array = new byte[1 + values.Length * 8];
		array[0] = (byte)type;
		for (int i = 0; i < values.Length; i++)
		{
			BinaryPrimitives.WriteUInt64BigEndian(array.AsSpan(1 + i * 8, 8), values[i]);
		}
		return array;
	}
}
