using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Unlocks;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Messages;

[HarmonyPatch(typeof(StartRunLobbyPlayer), "Deserialize")]
internal class StartRunLobbyPlayerDeserializePatch
{
	private static bool Prefix(ref StartRunLobbyPlayer __instance, PacketReader reader)
	{
		__instance.id = reader.ReadULong();
		__instance.slotId = (int)PacketHelper.ReadVarInt(reader);
		__instance.character = reader.ReadModel<CharacterModel>();
		__instance.unlockState = reader.Read<SerializableUnlockState>();
		__instance.maxStandardAscension = reader.ReadInt(8);
		__instance.maxBlitzAscension = reader.ReadInt(8);
		__instance.isRotatingDread = reader.ReadBool();
		__instance.isModded = reader.ReadBool();
		__instance.isReady = reader.ReadBool();
		return false;
	}
}
