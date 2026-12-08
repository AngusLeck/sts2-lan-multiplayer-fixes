using HarmonyLib;
using MegaCrit.Sts2.Core.Daily;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Messages;

[HarmonyPatch(typeof(ClientLobbyJoinResponseMessage), "Deserialize")]
internal class ClientLobbyJoinResponseMessageDeserializePatch
{
	private static bool Prefix(ref ClientLobbyJoinResponseMessage __instance, PacketReader reader)
	{
		__instance.playersInLobby = PacketHelper.ReadList<StartRunLobbyPlayer>(reader);
		if (reader.ReadBool())
		{
			__instance.dailyTime = reader.Read<TimeServerResult>();
		}
		if (reader.ReadBool())
		{
			__instance.seed = reader.ReadString();
		}
		__instance.gameMode = reader.ReadEnum<GameMode>();
		__instance.isCustom = reader.ReadBool();
		__instance.ascension = reader.ReadInt(5);
		__instance.modifiers = reader.ReadList<SerializableModifier>();
		return false;
	}
}
