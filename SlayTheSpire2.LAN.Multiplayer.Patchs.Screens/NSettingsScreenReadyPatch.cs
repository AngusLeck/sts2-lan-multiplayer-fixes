using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.Settings;
using MegaCrit.Sts2.addons.mega_text;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NSettingsScreen), "_Ready")]
internal class NSettingsScreenReadyPatch
{
	[HarmonyReversePatch(HarmonyReversePatchType.Original)]
	[HarmonyPatch(typeof(NSettingsPanel), "RefreshSize")]
	private static void RefreshSize(NSettingsPanel instance)
	{
		throw new NotImplementedException();
	}

	private static void Prefix(NSettingsScreen __instance)
	{
		Node node = __instance.GetNode("%Modding");
		Node parent = node.GetParent();
		ColorRect colorRect = (ColorRect)__instance.GetNode("%ModdingDivider").Duplicate();
		colorRect.Name = "HostPortDivider";
		colorRect.Visible = true;
		parent.AddChildSafely(colorRect);
		parent.MoveChild(colorRect, node.GetIndex() + 1);
		MarginContainer marginContainer = (MarginContainer)node.Duplicate();
		marginContainer.Name = "HostPort";
		marginContainer.RemoveChildSafely(marginContainer.GetNode("ModdingButton"));
		marginContainer.Visible = true;
		SpinBox spinBox = new SpinBox
		{
			Name = "HostPortInput",
			CustomMinimumSize = new Vector2(324f, 64f),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
			Step = 1.0,
			MinValue = 0.0,
			MaxValue = 65535.0
		};
		spinBox.GetLineEdit().Alignment = HorizontalAlignment.Center;
		marginContainer.AddChildSafely(spinBox);
		spinBox.Value = (int)SettingsService.Instance.SettingsModel.HostPort;
		spinBox.ValueChanged += (double value) =>
		{
			SettingsService.Instance.SettingsModel.HostPort = (ushort)value;
			SettingsService.Instance.WriteSettings();
		};
		parent.AddChildSafely(marginContainer);
		parent.MoveChild(marginContainer, colorRect.GetIndex() + 1);
		((MegaRichTextLabel)marginContainer.GetNode("Label")).SetTextAutoSize("Host Port");
		ColorRect colorRect2 = (ColorRect)__instance.GetNode("%ModdingDivider").Duplicate();
		colorRect2.Name = "HostMaxPlayersDivider";
		colorRect2.Visible = true;
		parent.AddChildSafely(colorRect2);
		parent.MoveChild(colorRect2, node.GetIndex() + 1);
		MarginContainer marginContainer2 = (MarginContainer)node.Duplicate();
		marginContainer2.Name = "HostMaxPlayers";
		marginContainer2.RemoveChildSafely(marginContainer2.GetNode("ModdingButton"));
		marginContainer2.Visible = true;
		SpinBox spinBox2 = new SpinBox
		{
			Name = "HostMaxPlayersInput",
			CustomMinimumSize = new Vector2(324f, 64f),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
			Step = 1.0,
			MinValue = 2.0
		};
		spinBox2.GetLineEdit().Alignment = HorizontalAlignment.Center;
		marginContainer2.AddChildSafely(spinBox2);
		spinBox2.Value = SettingsService.Instance.SettingsModel.HostMaxPlayers;
		spinBox2.ValueChanged += (double value) =>
		{
			SettingsService.Instance.SettingsModel.HostMaxPlayers = (int)value;
			SettingsService.Instance.WriteSettings();
		};
		parent.AddChildSafely(marginContainer2);
		parent.MoveChild(marginContainer2, colorRect2.GetIndex() + 1);
		((MegaRichTextLabel)marginContainer2.GetNode("Label")).SetTextAutoSize("Host Max Players");
		ColorRect colorRect3 = (ColorRect)__instance.GetNode("%ModdingDivider").Duplicate();
		colorRect3.Name = "PlayerNameDivider";
		colorRect3.Visible = true;
		parent.AddChildSafely(colorRect3);
		parent.MoveChild(colorRect3, node.GetIndex() + 1);
		MarginContainer marginContainer3 = (MarginContainer)node.Duplicate();
		marginContainer3.Name = "PlayerName";
		marginContainer3.RemoveChildSafely(marginContainer3.GetNode("ModdingButton"));
		marginContainer3.Visible = true;
		MarginContainer marginContainer4 = new MarginContainer();
		marginContainer3.AddChildSafely(marginContainer4);
		marginContainer4.AddThemeConstantOverride("margin_right", 18);
		PlayerNameLineEdit playerNameInput = new PlayerNameLineEdit
		{
			Name = "PlayerNameInput",
			CustomMinimumSize = new Vector2(308f, 64f),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
			Alignment = HorizontalAlignment.Center,
			MaxLength = 16
		};
		marginContainer4.AddChildSafely(playerNameInput);
		playerNameInput.Text = SettingsService.Instance.SettingsModel.PlayerName;
		playerNameInput.TextChanged += (string value) =>
		{
			if (playerNameInput.IsEmpty || !playerNameInput.IsInvalid)
			{
				SettingsService.Instance.SettingsModel.PlayerName = value;
				LanPlayerNameService.Instance.SetHostPlayerName();
				SettingsService.Instance.WriteSettings();
			}
		};
		parent.AddChildSafely(marginContainer3);
		parent.MoveChild(marginContainer3, colorRect3.GetIndex() + 1);
		((MegaRichTextLabel)marginContainer3.GetNode("Label")).SetTextAutoSize("Player Name");
		ColorRect colorRect4 = (ColorRect)__instance.GetNode("%ModdingDivider").Duplicate();
		colorRect4.Name = "NetIDDivider";
		colorRect4.Visible = true;
		parent.AddChildSafely(colorRect4);
		parent.MoveChild(colorRect4, node.GetIndex() + 1);
		MarginContainer marginContainer5 = (MarginContainer)node.Duplicate();
		marginContainer5.Name = "NetID";
		marginContainer5.RemoveChildSafely(marginContainer5.GetNode("ModdingButton"));
		marginContainer5.Visible = true;
		SpinBox spinBox3 = new SpinBox
		{
			Name = "NetIDInput",
			CustomMinimumSize = new Vector2(324f, 64f),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd,
			Step = 1.0,
			MinValue = 2.0,
			MaxValue = 1.8446744073709552E+19
		};
		spinBox3.GetLineEdit().Alignment = HorizontalAlignment.Center;
		marginContainer5.AddChildSafely(spinBox3);
		spinBox3.Value = SettingsService.Instance.SettingsModel.NetId;
		spinBox3.ValueChanged += (double value) =>
		{
			SettingsService.Instance.SettingsModel.NetId = (ulong)value;
			SettingsService.Instance.WriteSettings();
		};
		((MegaRichTextLabel)marginContainer5.GetNode("Label")).SetTextAutoSize("NetID");
		parent.AddChildSafely(marginContainer5);
		parent.MoveChild(marginContainer5, colorRect4.GetIndex() + 1);
		RefreshSize((NSettingsPanel)parent.GetParent());
	}
}
