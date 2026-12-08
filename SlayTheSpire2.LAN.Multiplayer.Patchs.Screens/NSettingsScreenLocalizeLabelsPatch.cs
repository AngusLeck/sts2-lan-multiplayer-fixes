using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NSettingsScreen), "LocalizeLabels")]
internal class NSettingsScreenLocalizeLabelsPatch
{
	[HarmonyReversePatch(HarmonyReversePatchType.Original)]
	[HarmonyPatch(typeof(NSettingsScreen), "LocHelper")]
	private static void LocHelper(Node settingsLineNode, LocString locString)
	{
		throw new NotImplementedException();
	}

	private static void Prefix(NSettingsScreen __instance)
	{
		VBoxContainer content = __instance.GetNode<NSettingsPanel>("%GeneralSettings").Content;
		LocHelper(content.GetNode<Node>("HostPort"), new LocString("settings_ui", "SlayTheSpire2.LAN.Multiplayer.HOST_PORT"));
		LocHelper(content.GetNode<Node>("HostMaxPlayers"), new LocString("settings_ui", "SlayTheSpire2.LAN.Multiplayer.HOST_MAX_PLAYERS"));
		LocHelper(content.GetNode<Node>("PlayerName"), new LocString("settings_ui", "SlayTheSpire2.LAN.Multiplayer.PLAYER_NAME"));
		LocHelper(content.GetNode<Node>("NetID"), new LocString("settings_ui", "SlayTheSpire2.LAN.Multiplayer.NET_ID"));
	}
}
