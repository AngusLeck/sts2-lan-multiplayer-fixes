using System;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class RunScreenService
{
	private static readonly Lazy<RunScreenService> Lazy = new Lazy<RunScreenService>(() => new RunScreenService());

	public NCharacterSelectScreen? CharacterSelectScreen;

	public NDailyRunScreen? DailyRunScreen;

	public NCustomRunScreen? CustomRunScreen;

	public NBlitzScreen? BlitzScreen;

	public NDreadScreen? DreadScreen;

	public NMultiplayerLoadGameScreen? MultiplayerLoadGameScreen;

	public NDailyRunLoadScreen? DailyRunLoadScreen;

	public NCustomRunLoadScreen? CustomRunLoadScreen;

	public static RunScreenService Instance => Lazy.Value;

	private RunScreenService()
	{
	}

	public static async Task<bool> ShouldAllowRunToBegin(LoadRunLobby runLobby)
	{
		if (runLobby.PlayerCount >= runLobby.Run.Players.Count)
		{
			return true;
		}
		LocString locString = new LocString("gameplay_ui", "CONFIRM_LOAD_SAVE.body");
		locString.Add("MissingCount", runLobby.Run.Players.Count - runLobby.PlayerCount);
		NGenericPopup nGenericPopup = NGenericPopup.Create();
		if (nGenericPopup != null)
		{
			NModalContainer.Instance?.Add(nGenericPopup);
			NVerticalPopup value = Traverse.Create(nGenericPopup).Field("_verticalPopup").GetValue<NVerticalPopup>();
			value.YesButton.Visible = false;
			value.NoButton.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
			value.NoButton.OffsetLeft = -90f;
			value.NoButton.OffsetTop = -152f;
			value.NoButton.OffsetRight = 90f;
			value.NoButton.OffsetBottom = -80f;
			await nGenericPopup.WaitForConfirmation(locString, new LocString("gameplay_ui", "CONFIRM_LOAD_SAVE.header"), new LocString("gameplay_ui", "CONFIRM_LOAD_SAVE.cancel"), new LocString("gameplay_ui", "CONFIRM_LOAD_SAVE.confirm"));
		}
		return false;
	}
}
