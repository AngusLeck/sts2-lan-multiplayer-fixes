using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal class PacketHelper
{
	private static readonly Action<PacketWriter, int> SetPacketWriterBitPosition;

	private static readonly Action<PacketReader, int> SetPacketReaderBitPosition;

	private static readonly Action<byte[], byte[], int, int> WriteBytes;

	private static readonly Action<byte[], int, byte[], int> ReadBits;

	private static readonly AccessTools.FieldRef<PacketWriter, byte[]> RefPacketWriterTempBuffer;

	private static readonly AccessTools.FieldRef<PacketReader, byte[]> RefPacketReaderTempBuffer;

	static PacketHelper()
	{
		SetPacketWriterBitPosition = AccessTools.MethodDelegate<Action<PacketWriter, int>>(typeof(PacketWriter).GetProperty("BitPosition", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public)?.SetMethod);
		SetPacketReaderBitPosition = AccessTools.MethodDelegate<Action<PacketReader, int>>(typeof(PacketReader).GetProperty("BitPosition", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public)?.SetMethod);
		WriteBytes = AccessTools.MethodDelegate<Action<byte[], byte[], int, int>>(AccessTools.TypeByName("MegaCrit.Sts2.Core.Multiplayer.Serialization.BitSerializationUtil").GetMethod("WriteBytes", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public));
		ReadBits = AccessTools.MethodDelegate<Action<byte[], int, byte[], int>>(AccessTools.TypeByName("MegaCrit.Sts2.Core.Multiplayer.Serialization.BitSerializationUtil").GetMethod("ReadBits", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public));
		RefPacketWriterTempBuffer = AccessTools.FieldRefAccess<PacketWriter, byte[]>("_tempBuffer");
		RefPacketReaderTempBuffer = AccessTools.FieldRefAccess<PacketReader, byte[]>("_tempBuffer");
	}

	public static void WriteList<T>(PacketWriter instance, IReadOnlyList<T> list) where T : IPacketSerializable, new()
	{
		WriteVarInt(instance, (uint)list.Count);
		foreach (T item in list)
		{
			instance.Write(item);
		}
	}

	public static void WriteVarInt(PacketWriter writer, uint val)
	{
		byte[] array = RefPacketWriterTempBuffer(writer);
		Span<byte> span = array.AsSpan();
		int num = 0;
		while (val >= 128)
		{
			span[num++] = (byte)((val & 0x7F) | 0x80);
			val >>= 7;
		}
		span[num++] = (byte)val;
		int num2 = num * 8;
		WriteBytes(array, writer.Buffer, writer.BitPosition, num2);
		SetPacketWriterBitPosition(writer, writer.BitPosition + num2);
	}

	public static List<T> ReadList<T>(PacketReader reader) where T : IPacketSerializable, new()
	{
		List<T> list = new List<T>();
		uint num = ReadVarInt(reader);
		for (int i = 0; i < num; i++)
		{
			list.Add(reader.Read<T>());
		}
		return list;
	}

	public static uint ReadVarInt(PacketReader reader)
	{
		byte[] array = RefPacketReaderTempBuffer(reader);
		uint num = 0u;
		int num2 = 0;
		while (true)
		{
			Array.Clear(array);
			ReadBits(reader.Buffer, reader.BitPosition, array, 8);
			SetPacketReaderBitPosition(reader, reader.BitPosition + 8);
			num |= (uint)((array[0] & 0x7F) << num2);
			if ((array[0] & 0x80) == 0)
			{
				break;
			}
			num2 += 7;
			if (num2 >= 35)
			{
				throw new Exception("VarInt Invalid");
			}
		}
		return num;
	}
}
