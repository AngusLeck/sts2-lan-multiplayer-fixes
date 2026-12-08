using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Connection;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Transport.Steam;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using Steamworks;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class LanRestartService
{
	private enum Stage
	{
		None,
		HostRehosting,
		HostWaitingForPlayers,
		ClientRejoining,
		ClientInLobby
	}

	private static readonly Lazy<LanRestartService> Lazy = new Lazy<LanRestartService>(() => new LanRestartService());

	private const ulong TimeoutMsec = 120000uL;

	private const int SteamSocketCloseWaitMsec = 2500;

	private const int MaxSteamJoinAttempts = 4;

	private const ulong SteamJoinRetryMsec = 2000uL;

	private Stage _stage;

	private ulong _startedMsec;

	private PlatformType _platform;

	private string? _hostAddress;

	private ulong _hostSteamId;

	private ulong? _oldLobbyId;

	private int _steamJoinAttempts;

	private ulong _nextSteamJoinMsec;

	public static LanRestartService Instance => Lazy.Value;

	private LanRestartService()
	{
	}

	public static bool CanRestart(INetGameService netService)
	{
		PlatformType platform = netService.Platform;
		if ((uint)platform <= 1u)
		{
			return true;
		}
		return false;
	}

	private bool IsActive(Stage stage)
	{
		if (_stage == Stage.None || Time.GetTicksMsec() - _startedMsec <= 120000)
		{
			return _stage == stage;
		}
		Log.Warn($"Gave up restarting the encounter at {_stage}");
		_stage = Stage.None;
		return false;
	}

	public async Task RestartAsHost()
	{
		_platform = RunManager.Instance.NetService.Platform;
		Log.Info($"Restarting the encounter: hosting the save again ({_platform})");
		RunManager.Instance.NetService.SendMessage<LanRestartEncounterMessage>(default);
		_stage = Stage.HostRehosting;
		_startedMsec = Time.GetTicksMsec();
		NRunMusicController.Instance?.StopMusic();
		await NGame.Instance.ReturnToMainMenu();
	}

	public void HandleLanRestartEncounterMessage(LanRestartEncounterMessage message, ulong senderId)
	{
		INetGameService netService = RunManager.Instance.NetService;
		_platform = netService.Platform;
		if (_platform == PlatformType.Steam)
		{
			if (!(netService is NetClientGameService { NetClient: MegaCrit.Sts2.Core.Multiplayer.Transport.Steam.SteamClient netClient }))
			{
				return;
			}
			_hostSteamId = netClient.HostNetId;
			_oldLobbyId = netClient.LobbyId?.m_SteamID;
			_steamJoinAttempts = 0;
			_nextSteamJoinMsec = 0uL;
			Log.Info($"Steam host {_hostSteamId} is restarting the encounter, joining its new lobby once it's up");
		}
		else
		{
			_hostAddress = LanClientResumeService.Instance.HostAddress(netService);
			if (_hostAddress == null)
			{
				return;
			}
			Log.Info("Host at " + _hostAddress + " is restarting the encounter, rejoining it once it's back");
		}
		_stage = Stage.ClientRejoining;
		_startedMsec = Time.GetTicksMsec();
	}

	public bool ShouldHideError(NetErrorInfo info)
	{
		if (info.GetReason() != NetError.Quit || !IsActive(Stage.ClientRejoining))
		{
			if (_platform == PlatformType.Steam && _steamJoinAttempts < 4)
			{
				return IsActive(Stage.ClientInLobby);
			}
			return false;
		}
		return true;
	}

	public void OnMainMenuReady(NMainMenu mainMenu)
	{
		if (IsActive(Stage.HostRehosting))
		{
			NMultiplayerSubmenu multiplayerSubmenu = mainMenu.OpenMultiplayerSubmenu();
			_stage = Stage.HostWaitingForPlayers;
			if (_platform == PlatformType.Steam)
			{
				TaskHelper.RunSafely(RehostSteamSaveSoon(multiplayerSubmenu));
			}
			else if (!RehostLanSave(multiplayerSubmenu))
			{
				_stage = Stage.None;
			}
		}
		else if (IsActive(Stage.ClientRejoining))
		{
			mainMenu.OpenMultiplayerSubmenu().OnJoinFriendsPressed();
		}
	}

	private static bool RehostLanSave(NMultiplayerSubmenu multiplayerSubmenu)
	{
		LanRunSaveManagerService instance = LanRunSaveManagerService.Instance;
		string currentSlot = instance.CurrentSlot;
		if (currentSlot == null || !instance.SlotExists(currentSlot))
		{
			Log.Warn("No LAN save to host for the restart");
			return false;
		}
		Traverse traverse = Traverse.Create(multiplayerSubmenu);
		SettingsModel settingsModel = SettingsService.Instance.SettingsModel;
		return LanHostHelper.StartLoad(currentSlot, traverse.Field("_loadingOverlay").GetValue<Control>(), traverse.Field("_stack").GetValue<NSubmenuStack>(), settingsModel.HostPort, settingsModel.HostMaxPlayers);
	}

	private async Task RehostSteamSaveSoon(NMultiplayerSubmenu multiplayerSubmenu)
	{
		await Task.Delay(2500);
		if (IsActive(Stage.HostWaitingForPlayers) && GodotObject.IsInstanceValid(multiplayerSubmenu) && !RehostSteamSave(multiplayerSubmenu))
		{
			_stage = Stage.None;
		}
	}

	private static bool RehostSteamSave(NMultiplayerSubmenu multiplayerSubmenu)
	{
		ReadSaveResult<SerializableRun> readSaveResult = SaveManager.Instance.LoadAndCanonicalizeMultiplayerRunSave(PlatformUtil.GetLocalPlayerId(PlatformType.Steam));
		if (!readSaveResult.Success || readSaveResult.SaveData == null)
		{
			Log.Warn($"No Steam multiplayer save to host for the restart (status={readSaveResult.Status})");
			NErrorPopup nErrorPopup = NErrorPopup.CreateForRunSave(readSaveResult.Status);
			if (nErrorPopup != null)
			{
				NModalContainer.Instance?.Add(nErrorPopup);
			}
			return false;
		}
		multiplayerSubmenu.StartHost(readSaveResult.SaveData);
		return true;
	}

	public void JoinRestartedGame(IReadOnlyList<LanDiscoveryService.FoundGame> games, Action<LanDiscoveryService.FoundGame> join)
	{
		if (_platform == PlatformType.None && IsActive(Stage.ClientRejoining))
		{
			LanDiscoveryService.FoundGame foundGame = games.FirstOrDefault((LanDiscoveryService.FoundGame game) => game.Address == _hostAddress);
			if (foundGame != null)
			{
				_stage = Stage.ClientInLobby;
				join(foundGame);
			}
		}
	}

	public void JoinRestartedSteamGame(NJoinFriendScreen screen)
	{
		if (_platform == PlatformType.Steam && IsActive(Stage.ClientRejoining) && Time.GetTicksMsec() >= _nextSteamJoinMsec && SteamFriends.GetFriendGamePlayed(new CSteamID(_hostSteamId), out var pFriendGameInfo))
		{
			ulong steamID = pFriendGameInfo.m_steamIDLobby.m_SteamID;
			if (steamID != 0L && steamID != _oldLobbyId)
			{
				_stage = Stage.ClientInLobby;
				_steamJoinAttempts++;
				Log.Info($"Joining Steam host {_hostSteamId}'s new lobby {steamID} (attempt {_steamJoinAttempts})");
				TaskHelper.RunSafely(JoinSteamLobby(screen, steamID));
			}
		}
	}

	private async Task JoinSteamLobby(NJoinFriendScreen screen, ulong lobbyId)
	{
		await screen.JoinGameAsync(SteamClientConnectionInitializer.FromLobby(lobbyId));
		if (IsActive(Stage.ClientInLobby) && GodotObject.IsInstanceValid(screen) && screen.IsVisibleInTree() && _steamJoinAttempts < 4)
		{
			Log.Info($"Couldn't join lobby {lobbyId} yet, trying again");
			_stage = Stage.ClientRejoining;
			_nextSteamJoinMsec = Time.GetTicksMsec() + 2000;
		}
	}

	public void ReadyUp(LoadRunLobby? lobby, NButton confirmButton)
	{
		if (lobby != null && confirmButton.IsEnabled && lobby.NetService.Type switch
		{
			NetGameType.Host => IsActive(Stage.HostWaitingForPlayers) && lobby.PlayerCount >= lobby.Run.Players.Count, 
			NetGameType.Client => IsActive(Stage.ClientInLobby), 
			_ => false, 
		})
		{
			_stage = Stage.None;
			confirmButton.EmitSignal(NClickableControl.SignalName.Released, confirmButton);
		}
	}
}
