using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using SlayTheSpire2.LAN.Multiplayer.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Messages;

[HarmonyPatch(typeof(LobbyBeginRunMessage), "Serialize")]
internal class LobbyBeginRunMessageSerializePatch
{
	private static bool Prefix(LobbyBeginRunMessage __instance, PacketWriter writer)
	{
		if (__instance.playersInLobby == null)
		{
			throw new InvalidOperationException("Tried to serialize ClientSlotGrantedMessage with null list!");
		}
		PacketHelper.WriteList(writer, __instance.playersInLobby);
		writer.WriteString(__instance.seed);
		writer.WriteList(__instance.modifiers);
		writer.WriteString(__instance.act1);
		return false;
	}
}
