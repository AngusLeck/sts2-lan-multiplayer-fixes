using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NMultiplayerSubmenu), "UpdateButtons")]
internal class NMultiplayerSubmenuUpdateButtonsPatch
{
	private static void Postfix()
	{
		LanMultiplayerSubmenuButtonService instance = LanMultiplayerSubmenuButtonService.Instance;
		if (instance.LanHostButton != null)
		{
			instance.LanHostButton.Visible = true;
		}
		if (instance.LanLoadButton != null)
		{
			instance.LanLoadButton.Visible = LanRunSaveManagerService.Instance.HasMultiplayerRunSave;
			DescribeLoadButton(instance.LanLoadButton);
		}
	}

	internal static void DescribeLoadButton(NSubmenuButton lanLoadButton)
	{
		Traverse.Create(lanLoadButton).Field("_description").GetValue<MegaRichTextLabel>()
			.Text = new LocString("main_menu_ui", "SlayTheSpire2.LAN.Multiplayer.LAN_LOAD_DESCRIPTION").GetFormattedText();
	}
}
