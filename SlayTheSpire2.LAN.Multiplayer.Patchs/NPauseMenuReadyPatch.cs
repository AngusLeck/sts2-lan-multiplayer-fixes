using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.PauseMenu;
using MegaCrit.Sts2.addons.mega_text;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(NPauseMenu), "_Ready")]
internal class NPauseMenuReadyPatch
{
	public const string ButtonName = "RestartEncounter";

	private const int DuplicateWithoutSignals = 14;

	private static void Prefix(NPauseMenu __instance)
	{
		AddButton(__instance.GetNode<Control>("%ButtonContainer"));
	}

	internal static NPauseMenuButton? AddButton(Control buttonContainer)
	{
		NPauseMenuButton nodeOrNull = buttonContainer.GetNodeOrNull<NPauseMenuButton>("SaveAndQuit");
		if (nodeOrNull == null)
		{
			Log.Error("[LAN] The pause menu has no SaveAndQuit button to copy, so there's no Restart Encounter");
			return null;
		}
		NPauseMenuButton nPauseMenuButton = (NPauseMenuButton)nodeOrNull.Duplicate(14);
		nPauseMenuButton.Name = "RestartEncounter";
		buttonContainer.AddChildSafely(nPauseMenuButton);
		buttonContainer.MoveChild(nPauseMenuButton, nodeOrNull.GetIndex());
		nPauseMenuButton.GetNode<MegaLabel>("Label").SetTextAutoSize(new LocString("gameplay_ui", "SlayTheSpire2.LAN.Multiplayer.RESTART_ENCOUNTER").GetFormattedText());
		nPauseMenuButton.Connect(NClickableControl.SignalName.Released, Callable.From((NButton _) =>
		{
			TaskHelper.RunSafely(ConfirmRestart());
		}));
		return nPauseMenuButton;
	}

	private static async Task ConfirmRestart()
	{
		NGenericPopup nGenericPopup = NGenericPopup.Create();
		if (nGenericPopup != null)
		{
			NModalContainer.Instance?.Add(nGenericPopup);
			if (await nGenericPopup.WaitForConfirmation(new LocString("gameplay_ui", "SlayTheSpire2.LAN.Multiplayer.RESTART_ENCOUNTER_CONFIRM.body"), new LocString("gameplay_ui", "SlayTheSpire2.LAN.Multiplayer.RESTART_ENCOUNTER_CONFIRM.header"), new LocString("main_menu_ui", "GENERIC_POPUP.cancel"), new LocString("main_menu_ui", "GENERIC_POPUP.confirm")))
			{
				await LanRestartService.Instance.RestartAsHost();
			}
		}
	}
}
