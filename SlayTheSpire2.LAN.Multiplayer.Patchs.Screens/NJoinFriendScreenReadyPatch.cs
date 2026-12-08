using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Connection;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NJoinFriendScreen), "_Ready")]
internal class NJoinFriendScreenReadyPatch
{
	private static void Prefix(NJoinFriendScreen __instance)
	{
		NinePatchRect node = __instance.GetNode<NinePatchRect>("Panel");
		NinePatchRect ninePatchRect = new NinePatchRect
		{
			Name = "LANPanel",
			Texture = node.Texture,
			SelfModulate = node.SelfModulate,
			PatchMarginTop = 12,
			PatchMarginBottom = 12,
			PatchMarginLeft = 12,
			PatchMarginRight = 12
		};
		ninePatchRect.SetAnchorsPreset(Control.LayoutPreset.Center);
		ninePatchRect.OffsetLeft = 450f;
		ninePatchRect.OffsetTop = -338f;
		ninePatchRect.OffsetRight = 790f;
		ninePatchRect.OffsetBottom = 338f;
		VBoxContainer vBoxContainer = new VBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center
		};
		vBoxContainer.AddThemeConstantOverride("separation", 24);
		ninePatchRect.AddChildSafely(vBoxContainer);
		vBoxContainer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.Minsize);
		AddressLineEdit addressLineEdit = new AddressLineEdit
		{
			Name = "AddressInput",
			Text = SettingsService.Instance.SettingsModel.IPAddress,
			Alignment = HorizontalAlignment.Center,
			CustomMinimumSize = new Vector2(300f, 50f),
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
		};
		vBoxContainer.AddChildSafely(addressLineEdit);
		JoinButton joinButton = JoinButton.Create(__instance.GetNode<NJoinFriendRefreshButton>("RefreshButton"));
		joinButton.Name = "JointButton";
		vBoxContainer.AddChildSafely(joinButton);
		joinButton.Connect(NClickableControl.SignalName.Released, Callable.From((NClickableControl _) =>
		{
			AddressLineEdit.AddressInfo addressInfo = addressLineEdit.GetAddressInfo();
			if (addressInfo.IsValid && addressInfo.Address != null)
			{
				Log.Info("Joining " + addressLineEdit.Text + " from the address box");
				Join(addressInfo.Address, addressInfo.Port ?? 33771);
			}
		}));
		__instance.AddChildSafely(LanLobbyList.Create(__instance, (LanDiscoveryService.FoundGame game) =>
		{
			Log.Info($"Joining LAN game \"{game.HostName}\" at {NetAddressHelper.FormatEndPoint(game.Address, game.Port)}");
			addressLineEdit.Text = NetAddressHelper.FormatForAddressBox(game.Address, game.Port, 33771);
			Join(game.Address, game.Port);
		}));
		MegaLabel megaLabel = (MegaLabel)__instance.GetNode("TitleLabel").Duplicate();
		megaLabel.CustomMinimumSize = new Vector2(300f, 0f);
		megaLabel.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
		ninePatchRect.AddChildSafely(megaLabel);
		megaLabel.SetTextAutoSize("LAN IP:");
		__instance.AddChildSafely(ninePatchRect);
		void Join(string address, ushort port)
		{
			SettingsService.Instance.SettingsModel.IPAddress = addressLineEdit.Text;
			SettingsService.Instance.WriteSettings();
			DisplayServer.WindowSetTitle("Slay The Spire 2 (Client)");
			TaskHelper.RunSafely(__instance.JoinGameAsync(new ENetClientConnectionInitializer(SettingsService.Instance.SettingsModel.NetId, address, port)));
		}
	}
}
