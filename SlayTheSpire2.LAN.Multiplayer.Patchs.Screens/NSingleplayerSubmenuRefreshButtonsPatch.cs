using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NSingleplayerSubmenu), "RefreshButtons")]
internal class NSingleplayerSubmenuRefreshButtonsPatch
{
	private static void Postfix(NSubmenuButton ____dailyButton, NSubmenuButton ____blitzButton, NSubmenuButton ____customButton)
	{
		____dailyButton.SetEnabled(enabled: true);
		____blitzButton.SetEnabled(enabled: true);
		____customButton.SetEnabled(enabled: true);
		____dailyButton.RefreshLabels();
		____blitzButton.RefreshLabels();
		____customButton.RefreshLabels();
	}
}
