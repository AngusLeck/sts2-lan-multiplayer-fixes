using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Messages;

[HarmonyPatch(typeof(StartRunLobbyPlayer), "Serialize")]
internal class StartRunLobbyPlayerSerializePatch
{
	private static bool Prefix(StartRunLobbyPlayer __instance, PacketWriter writer)
	{
		writer.WriteULong(__instance.id);
		PacketHelper.WriteVarInt(writer, (uint)__instance.slotId);
		writer.WriteModel(__instance.character);
		writer.Write(__instance.unlockState);
		writer.WriteInt(__instance.maxStandardAscension, 8);
		writer.WriteInt(__instance.maxBlitzAscension, 8);
		writer.WriteBool(__instance.isRotatingDread);
		writer.WriteBool(__instance.isModded);
		writer.WriteBool(__instance.isReady);
		return false;
	}
}
