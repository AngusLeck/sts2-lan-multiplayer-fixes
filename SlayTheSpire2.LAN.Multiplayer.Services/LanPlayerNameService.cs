using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.addons.mega_text;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Models;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class LanPlayerNameService
{
	private static readonly Lazy<LanPlayerNameService> Lazy = new Lazy<LanPlayerNameService>(() => new LanPlayerNameService());

	public PlayerNames PlayerNames = GetDefaultPlayerNames();

	public INetGameService? NetService;

	public TaskCompletionSource<LanPlayerNameResponseMessage>? LanPlayerNameCompletion;

	public static LanPlayerNameService Instance => Lazy.Value;

	private LanPlayerNameService()
	{
	}

	public void SetHostPlayerName()
	{
		if (!PlayerNameLineEdit.GetPlayerNameIsInvalid(SettingsService.Instance.SettingsModel.PlayerName))
		{
			PlayerNames[1uL] = SettingsService.Instance.SettingsModel.PlayerName;
		}
		else
		{
			PlayerNames.Remove(1uL);
		}
	}

	public void SetDefaultPlayerNames()
	{
		PlayerNames = GetDefaultPlayerNames();
	}

	private static PlayerNames GetDefaultPlayerNames()
	{
		if (PlayerNameLineEdit.GetPlayerNameIsInvalid(SettingsService.Instance.SettingsModel.PlayerName))
		{
			return new PlayerNames();
		}
		return new PlayerNames { 
		{
			1uL,
			SettingsService.Instance.SettingsModel.PlayerName
		} };
	}

	public void HandleLanPlayerNameResponseMessage(LanPlayerNameResponseMessage lanPlayerNameResponseMessage, ulong senderId)
	{
		PlayerNames = lanPlayerNameResponseMessage.playerNames;
		UpdatePlayerName();
		LanPlayerNameCompletion?.SetResult(lanPlayerNameResponseMessage);
	}

	public void HandleLanPlayerNameRequestMessage(LanPlayerNameRequestMessage lanPlayerNameRequestMessage, ulong senderId)
	{
		if (PlayerNameLineEdit.GetPlayerNameIsInvalid(lanPlayerNameRequestMessage.playerName))
		{
			NetService?.SendMessage(new LanPlayerNameResponseMessage
			{
				playerNames = PlayerNames
			}, senderId);
			return;
		}
		PlayerNames[senderId] = lanPlayerNameRequestMessage.playerName;
		UpdatePlayerName();
		NetService?.SendMessage(new LanPlayerNameResponseMessage
		{
			playerNames = PlayerNames
		});
	}

	public async Task AttemptPlayerName(INetClientGameService gameService)
	{
		LanPlayerNameCompletion = new TaskCompletionSource<LanPlayerNameResponseMessage>();
		LanPlayerNameRequestMessage message = new LanPlayerNameRequestMessage
		{
			playerName = SettingsService.Instance.SettingsModel.PlayerName
		};
		gameService.SendMessage(message);
		await LanPlayerNameCompletion.Task;
		LanPlayerNameCompletion = null;
	}

	private static void UpdatePlayerName()
	{
		RunScreenService instance = RunScreenService.Instance;
		if (instance.CharacterSelectScreen != null)
		{
			UpdateNameplateLabel(instance.CharacterSelectScreen);
		}
		if (instance.DailyRunScreen != null)
		{
			UpdateNameplateLabel(instance.DailyRunScreen);
		}
		if (instance.CustomRunScreen != null)
		{
			UpdateNameplateLabel(instance.CustomRunScreen);
		}
		if (instance.BlitzScreen != null)
		{
			UpdateNameplateLabel(instance.BlitzScreen);
		}
		if (instance.DreadScreen != null)
		{
			UpdateNameplateLabel(instance.DreadScreen);
		}
		if (instance.MultiplayerLoadGameScreen != null)
		{
			UpdateNameplateLabel(instance.MultiplayerLoadGameScreen);
		}
		if (instance.DailyRunLoadScreen != null)
		{
			UpdateNameplateLabel(instance.DailyRunLoadScreen);
		}
		if (instance.CustomRunLoadScreen != null)
		{
			UpdateNameplateLabel(instance.CustomRunLoadScreen);
		}
	}

	private static void UpdateNameplateLabel(Control container)
	{
		foreach (NRemoteLobbyPlayer item in Traverse.Create(container).Field("_remotePlayerContainer").Field("_nodes")
			.GetValue<List<NRemoteLobbyPlayer>>())
		{
			MegaLabel value = Traverse.Create(item).Field("_nameplateLabel").GetValue<MegaLabel>();
			if (GodotObject.IsInstanceValid(value))
			{
				value.SetTextAutoSize(PlatformUtil.GetPlayerNameRaw(PlatformType.None, item.PlayerId));
			}
		}
	}
}
