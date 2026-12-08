using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NSingleplayerSubmenu), "RefreshButtons")]
internal class NSingleplayerSubmenuRefreshButtonsPatch
{
	private static void Postfix(NSubmenuButton ____dailyButton, NSubmenuButton ____blitzButton, NSubmenuButton ____customButton, NSubmenuButton ____dreadButton, Godot.Control __instance)
	{
		____dailyButton.SetEnabled(enabled: true);
		____blitzButton.SetEnabled(enabled: true);
		____customButton.SetEnabled(enabled: true);
		____dreadButton.SetEnabled(enabled: true);
		if (!____dreadButton.Visible)
		{
			____dreadButton.Visible = true;
			__instance.GetNode<Godot.Control>("%ButtonContainer").Scale = Godot.Vector2.One * 0.85f;
		}
		____dailyButton.RefreshLabels();
		____blitzButton.RefreshLabels();
		____customButton.RefreshLabels();
	}
}
