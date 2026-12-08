using System.Collections.Generic;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Models;

public struct LanPlayerNameResponseMessage : INetMessage, IPacketSerializable
{
	public PlayerNames playerNames;

	public bool ShouldBroadcast => false;

	public NetTransferMode Mode => NetTransferMode.Reliable;

	public LogLevel LogLevel => LogLevel.Info;

	public bool ShouldBuffer => false;

	public void Serialize(PacketWriter writer)
	{
		PacketHelper.WriteVarInt(writer, (uint)playerNames.Count);
		foreach (KeyValuePair<ulong, string> playerName in playerNames)
		{
			writer.WriteULong(playerName.Key);
			writer.WriteString(playerName.Value);
		}
	}

	public void Deserialize(PacketReader reader)
	{
		uint num = PacketHelper.ReadVarInt(reader);
		playerNames = new PlayerNames();
		for (int i = 0; i < num; i++)
		{
			playerNames.Add(reader.ReadULong(), reader.ReadString());
		}
	}
}
