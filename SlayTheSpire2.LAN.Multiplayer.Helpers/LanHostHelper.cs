using System;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Daily;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal class LanHostHelper
{
	private static readonly Action<NMultiplayerSubmenu> UpdateButtons;

	static LanHostHelper()
	{
		UpdateButtons = AccessTools.MethodDelegate<Action<NMultiplayerSubmenu>>(typeof(NMultiplayerSubmenu).GetMethod("UpdateButtons", BindingFlags.Instance | BindingFlags.NonPublic));
	}

	public static void StartHost(GameMode gameMode, bool isCustom, Control loadingOverlay, NSubmenuStack stack, ushort port, int maxPlayers)
	{
		loadingOverlay.Visible = true;
		try
		{
			NetHostGameService netHostGameService = new NetHostGameService(PeerVersionInfo.LocalDefault());
			NetErrorInfo? netErrorInfo = null;
			netHostGameService.StartENetHost(port, maxPlayers + 1);
			Log.Info($"HostGame open on port:{port}");
			if (!netErrorInfo.HasValue)
			{
				LanRunSaveManagerService.Instance.StartNewSlot();
				if (isCustom)
				{
					NCustomRunScreen submenuType = stack.GetSubmenuType<NCustomRunScreen>();
					submenuType.InitializeMultiplayerAsHost(netHostGameService, maxPlayers);
					stack.Push(submenuType);
					return;
				}
				switch (gameMode)
				{
				case GameMode.Standard:
				{
					NCharacterSelectScreen submenuType5 = stack.GetSubmenuType<NCharacterSelectScreen>();
					submenuType5.InitializeMultiplayerAsHost(netHostGameService, maxPlayers);
					stack.Push(submenuType5);
					break;
				}
				case GameMode.Daily:
				{
					NDailyRunScreen submenuType4 = stack.GetSubmenuType<NDailyRunScreen>();
					submenuType4.InitializeMultiplayerAsHost(netHostGameService);
					stack.Push(submenuType4);
					break;
				}
				case GameMode.Blitz:
				{
					NBlitzScreen submenuType3 = stack.GetSubmenuType<NBlitzScreen>();
					submenuType3.InitializeMultiplayerAsHost(netHostGameService, maxPlayers);
					stack.Push(submenuType3);
					break;
				}
				case GameMode.Dread:
				{
					NDreadScreen submenuType2 = stack.GetSubmenuType<NDreadScreen>();
					submenuType2.InitializeMultiplayerAsHost(netHostGameService, maxPlayers);
					stack.Push(submenuType2);
					break;
				}
				default:
					throw new InvalidOperationException($"Can't host game mode {gameMode}");
				}
			}
			else
			{
				NErrorPopup nErrorPopup = NErrorPopup.Create(netErrorInfo.Value);
				if (nErrorPopup != null)
				{
					NModalContainer.Instance?.Add(nErrorPopup);
				}
			}
		}
		catch
		{
			NErrorPopup nErrorPopup2 = NErrorPopup.Create(new NetErrorInfo(NetError.InternalError, selfInitiated: false));
			if (nErrorPopup2 != null)
			{
				NModalContainer.Instance?.Add(nErrorPopup2);
			}
			throw;
		}
		finally
		{
			loadingOverlay.Visible = false;
		}
	}

	public static void StartHost(SerializableRun run, Control loadingOverlay, NSubmenuStack stack, ushort port, int maxPlayers)
	{
		loadingOverlay.Visible = true;
		try
		{
			NetHostGameService netHostGameService = new NetHostGameService(PeerVersionInfo.LocalDefault());
			NetErrorInfo? netErrorInfo = null;
			netHostGameService.StartENetHost(port, maxPlayers + 1);
			Log.Info($"HostGame open on port:{port}");
			if (!netErrorInfo.HasValue)
			{
				if (run.GameMode == GameMode.Daily)
				{
					NDailyRunLoadScreen submenuType = stack.GetSubmenuType<NDailyRunLoadScreen>();
					submenuType.InitializeAsHost(netHostGameService, run);
					stack.Push(submenuType);
				}
				else if (run.IsCustomGame)
				{
					NCustomRunLoadScreen submenuType2 = stack.GetSubmenuType<NCustomRunLoadScreen>();
					submenuType2.InitializeAsHost(netHostGameService, run);
					stack.Push(submenuType2);
				}
				else
				{
					NMultiplayerLoadGameScreen submenuType3 = stack.GetSubmenuType<NMultiplayerLoadGameScreen>();
					submenuType3.InitializeAsHost(netHostGameService, run);
					stack.Push(submenuType3);
				}
			}
			else
			{
				NErrorPopup nErrorPopup = NErrorPopup.Create(netErrorInfo.Value);
				if (nErrorPopup != null)
				{
					NModalContainer.Instance?.Add(nErrorPopup);
				}
			}
		}
		finally
		{
			loadingOverlay.Visible = false;
		}
	}

	public static bool StartLoad(string slot, Control loadingOverlay, NSubmenuStack stack, ushort port, int maxPlayers)
	{
		ReadSaveResult<SerializableRun> readSaveResult = LanRunSaveManagerService.Instance.LoadAndCanonicalizeMultiplayerRunSave(slot, PlatformUtil.GetLocalPlayerId(PlatformType.None));
		if (!readSaveResult.Success || readSaveResult.SaveData == null)
		{
			Log.Warn($"LAN run save {slot} could not be loaded (status={readSaveResult.Status})");
			NErrorPopup nErrorPopup = NErrorPopup.CreateForRunSave(readSaveResult.Status);
			if (nErrorPopup != null)
			{
				NModalContainer.Instance?.Add(nErrorPopup);
			}
			NModalContainer.Instance?.ShowBackstop();
			return false;
		}
		LanRunSaveManagerService.Instance.UseSlot(slot);
		StartHost(readSaveResult.SaveData, loadingOverlay, stack, port, maxPlayers);
		return true;
	}

	public static async Task<bool> TryAbandonLanRun(string slot)
	{
		LocString header = new LocString("main_menu_ui", "SlayTheSpire2.LAN.Multiplayer.DELETE_SAVE_CONFIRM.header");
		LocString body = new LocString("main_menu_ui", "SlayTheSpire2.LAN.Multiplayer.DELETE_SAVE_CONFIRM.body");
		LocString yesButton = new LocString("main_menu_ui", "GENERIC_POPUP.confirm");
		LocString noButton = new LocString("main_menu_ui", "GENERIC_POPUP.cancel");
		NGenericPopup nGenericPopup = NGenericPopup.Create();
		if (nGenericPopup != null)
		{
			NModalContainer.Instance?.Add(nGenericPopup);
		}
		bool flag = nGenericPopup == null;
		if (!flag)
		{
			flag = !(await nGenericPopup.WaitForConfirmation(body, header, noButton, yesButton));
		}
		if (flag)
		{
			return false;
		}
		ulong localPlayerId = PlatformUtil.GetLocalPlayerId(PlatformType.None);
		ReadSaveResult<SerializableRun> readSaveResult = LanRunSaveManagerService.Instance.LoadAndCanonicalizeMultiplayerRunSave(slot, localPlayerId);
		if (readSaveResult != null && readSaveResult.Success && readSaveResult.SaveData != null)
		{
			try
			{
				SerializableRun saveData = readSaveResult.SaveData;
				SaveManager.Instance.UpdateProgressWithRunData(saveData, victory: false);
				RunHistoryUtilities.CreateRunHistoryEntry(saveData, victory: false, isAbandoned: true, saveData.PlatformType);
				if (saveData.DailyTime.HasValue)
				{
					int score = ScoreUtility.CalculateDailyScore(saveData, localPlayerId, isVictory: false);
					TaskHelper.RunSafely(DailyRunUtility.UploadScore(saveData.DailyTime.Value, score, saveData.Players));
				}
			}
			catch (Exception value)
			{
				Log.Error($"ERROR: Failed to upload run history/metrics: {value}");
			}
		}
		else
		{
			Log.Error($"ERROR: Failed to load LAN run save {slot}: status={readSaveResult.Status}. Deleting it...");
		}
		LanRunSaveManagerService.Instance.DeleteSlot(slot);
		return true;
	}

	public static void RefreshButtons(NMultiplayerSubmenu instance)
	{
		UpdateButtons(instance);
	}
}
