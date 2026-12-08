using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.addons.mega_text;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NMultiplayerSubmenu), "_Ready")]
internal class NMultiplayerSubmenuReadyPatch
{
	private static void Prefix(NMultiplayerSubmenu __instance)
	{
		Node node = __instance.GetNode("ButtonContainer");
		NSubmenuButton nSubmenuButton = (NSubmenuButton)node.GetNode("HostButton").Duplicate();
		NSubmenuButtonDuplicateMaterial(nSubmenuButton);
		node.AddChildSafely(nSubmenuButton);
		node.MoveChild(nSubmenuButton, 1);
		nSubmenuButton.SetLocalization("HOST");
		nSubmenuButton.SetIcon("host");
		MegaLabel value = Traverse.Create(nSubmenuButton).Field("_title").GetValue<MegaLabel>();
		value.SetTextAutoSize("LAN " + value.Text);
		nSubmenuButton.Connect(NClickableControl.SignalName.Released, Callable.From((NButton _) =>
		{
			Traverse traverse = Traverse.Create(__instance);
			SettingsModel settingsModel = SettingsService.Instance.SettingsModel;
			NSubmenuStack value3 = traverse.Field("_stack").GetValue<NSubmenuStack>();
			if (SaveManager.Instance.Progress.NumberOfRuns > 0)
			{
				value3.PushSubmenuType<LanMultiplayerHostSubmenu>();
			}
			else
			{
				LanHostHelper.StartHost(GameMode.Standard, isCustom: false, traverse.Field("_loadingOverlay").GetValue<Control>(), value3, settingsModel.HostPort, settingsModel.HostMaxPlayers);
			}
		}));
		LanMultiplayerSubmenuButtonService.Instance.LanHostButton = nSubmenuButton;
		NSubmenuButton nSubmenuButton2 = (NSubmenuButton)node.GetNode("LoadButton").Duplicate();
		NSubmenuButtonDuplicateMaterial(nSubmenuButton2);
		node.AddChildSafely(nSubmenuButton2);
		node.MoveChild(nSubmenuButton2, 2);
		nSubmenuButton2.SetLocalization("MP_LOAD");
		nSubmenuButton2.SetIcon("load");
		MegaLabel value2 = Traverse.Create(nSubmenuButton2).Field("_title").GetValue<MegaLabel>();
		value2.SetTextAutoSize("LAN " + value2.Text);
		NMultiplayerSubmenuUpdateButtonsPatch.DescribeLoadButton(nSubmenuButton2);
		nSubmenuButton2.Connect(NClickableControl.SignalName.Released, Callable.From((NButton _) =>
		{
			Traverse.Create(__instance).Field("_stack").GetValue<NSubmenuStack>()
				.PushSubmenuType<LanSaveListSubmenu>();
		}));
		LanMultiplayerSubmenuButtonService.Instance.LanLoadButton = nSubmenuButton2;
	}

	private static void NSubmenuButtonDuplicateMaterial(NSubmenuButton nSubmenuButton)
	{
		Control node = nSubmenuButton.GetNode<Control>("BgPanel");
		node.Material = (Material)node.Material.Duplicate();
	}
}
