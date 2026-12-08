using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Saves.Runs;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Messages;

[HarmonyPatch(typeof(LobbyBeginRunMessage), "Deserialize")]
internal class LobbyBeginRunMessageDeserializePatch
{
	private static bool Prefix(ref LobbyBeginRunMessage __instance, PacketReader reader)
	{
		__instance.playersInLobby = PacketHelper.ReadList<StartRunLobbyPlayer>(reader);
		__instance.seed = reader.ReadString();
		__instance.modifiers = reader.ReadList<SerializableModifier>();
		__instance.act1 = reader.ReadString();
		return false;
	}
}
