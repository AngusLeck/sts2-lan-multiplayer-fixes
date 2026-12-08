using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Messages;

[HarmonyPatch(typeof(ClientLobbyJoinResponseMessage), "Serialize")]
internal class ClientLobbyJoinResponseMessageSerializePatch
{
	private static bool Prefix(ClientLobbyJoinResponseMessage __instance, PacketWriter writer)
	{
		if (__instance.playersInLobby == null)
		{
			throw new InvalidOperationException("Tried to serialize ClientSlotGrantedMessage with null list!");
		}
		PacketHelper.WriteList(writer, __instance.playersInLobby);
		writer.WriteBool(__instance.dailyTime.HasValue);
		if (__instance.dailyTime.HasValue)
		{
			writer.Write(__instance.dailyTime.Value);
		}
		writer.WriteBool(__instance.seed != null);
		if (__instance.seed != null)
		{
			writer.WriteString(__instance.seed);
		}
		writer.WriteEnum(__instance.gameMode);
		writer.WriteBool(__instance.isCustom);
		writer.WriteInt(__instance.ascension, 5);
		writer.WriteList(__instance.modifiers);
		return false;
	}
}
