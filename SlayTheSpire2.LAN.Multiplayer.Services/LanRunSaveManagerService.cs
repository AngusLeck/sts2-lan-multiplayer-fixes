using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using MegaCrit.Sts2.Core.Saves.Migrations;
using SlayTheSpire2.LAN.Multiplayer.Models;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class LanRunSaveManagerService
{
	public record SaveInfo(string Slot, SerializableRun? Run, ReadSaveStatus Status);

	private static readonly Lazy<LanRunSaveManagerService> Lazy = new Lazy<LanRunSaveManagerService>(() => new LanRunSaveManagerService());

	private const string SavesFolder = "lan_runs";

	private const string SaveExtension = ".save";

	private const string NamesExtension = ".names.json";

	private const string LegacySaveFile = "current_lan_run_mp.save";

	private const string LegacyNamesFile = "current_lan_run_mp_player_names.json";

	public static LanRunSaveManagerService Instance => Lazy.Value;

	private SaveManager ProfileIdProvider => SaveManager.Instance;

	private ISaveStore SaveStore => Traverse.Create(ProfileIdProvider).Field("_saveStore").GetValue<ISaveStore>();

	private MigrationManager MigrationManager => Traverse.Create(ProfileIdProvider).Field("_migrationManager").GetValue<MigrationManager>();

	private string SavesDir => RunSaveManager.GetRunSavePath(ProfileIdProvider.CurrentProfileId, "lan_runs");

	public string? CurrentSlot { get; private set; }

	public string CurrentMultiplayerRunSavePath => SavePath(CurrentSlot ?? StartNewSlot());

	public string CurrentMultiplayerRunPlayerNamesPath => NamesPath(CurrentSlot ?? StartNewSlot());

	public bool HasMultiplayerRunSave => ListSlots().Count > 0;

	private LanRunSaveManagerService()
	{
	}

	public string StartNewSlot()
	{
		CurrentSlot = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
		return CurrentSlot;
	}

	public void UseSlot(string slot)
	{
		CurrentSlot = slot;
	}

	public bool SlotExists(string slot)
	{
		return SaveStore.FileExists(SavePath(slot));
	}

	public void PrepareToWrite()
	{
		SaveStore.CreateDirectory(SavesDir);
	}

	private string SavePath(string slot)
	{
		return SavesDir + "/" + slot + ".save";
	}

	private string NamesPath(string slot)
	{
		return SavesDir + "/" + slot + ".names.json";
	}

	public List<string> ListSlots()
	{
		MigrateLegacySave();
		if (!SaveStore.DirectoryExists(SavesDir))
		{
			return new List<string>();
		}
		return (from name in SaveStore.GetFilesInDirectory(SavesDir).Select(Path.GetFileName).OfType<string>()
			where name.EndsWith(".save")
			select name).Select((string name) =>
		{
			int length = ".save".Length;
			return name.Substring(0, name.Length - length);
		}).ToList();
	}

	public List<SaveInfo> ListSaves()
	{
		return (from save in ListSlots().Select((string slot) =>
			{
				ReadSaveResult<SerializableRun> readSaveResult = MigrationManager.LoadSave<SerializableRun>(SavePath(slot));
				return new SaveInfo(slot, readSaveResult.Success ? readSaveResult.SaveData : null, readSaveResult.Status);
			})
			orderby save.Run?.SaveTime ?? 0 descending, save.Slot descending
			select save).ToList();
	}

	public ReadSaveResult<SerializableRun> LoadAndCanonicalizeMultiplayerRunSave(string slot, ulong localPlayerId)
	{
		ReadSaveResult<SerializableRun> readSaveResult = LoadMultiplayerRunSave(slot);
		if (readSaveResult != null && readSaveResult.Success && readSaveResult.SaveData != null)
		{
			try
			{
				LanPlayerNameService instance = LanPlayerNameService.Instance;
				SerializableRun data = RunManager.CanonicalizeSave(readSaveResult.SaveData, localPlayerId);
				string text = SaveStore.ReadFile(NamesPath(slot));
				if (!string.IsNullOrEmpty(text))
				{
					instance.PlayerNames = JsonSerializer.Deserialize<PlayerNames>(text) ?? new PlayerNames();
				}
				instance.SetHostPlayerName();
				return new ReadSaveResult<SerializableRun>(data, ReadSaveStatus.Success);
			}
			catch (Exception value)
			{
				Log.Error($"LAN run save {slot} failed validation: {value}");
				return new ReadSaveResult<SerializableRun>(ReadSaveStatus.ValidationFailed, $"Save file validation failed: {value}");
			}
		}
		return readSaveResult;
	}

	public ReadSaveResult<SerializableRun> LoadMultiplayerRunSave(string slot)
	{
		string text = SavePath(slot);
		ReadSaveResult<SerializableRun> readSaveResult = MigrationManager.LoadSave<SerializableRun>(text);
		if (readSaveResult.Success)
		{
			return readSaveResult;
		}
		if (readSaveResult.Status == ReadSaveStatus.FileNotFound)
		{
			Log.Info("LAN run save file not found at " + text);
		}
		else if (!readSaveResult.Status.IsRecoverable())
		{
			Log.Error($"Failed to load LAN run save {slot}: status={readSaveResult.Status} msg={readSaveResult.ErrorMessage}");
		}
		else
		{
			Log.Warn($"LAN run save {slot} had recoverable issues: status={readSaveResult.Status} msg={readSaveResult.ErrorMessage}");
		}
		return readSaveResult;
	}

	public void DeleteCurrentMultiplayerRun()
	{
		if (CurrentSlot != null)
		{
			DeleteSlot(CurrentSlot);
		}
	}

	public void DeleteSlot(string slot)
	{
		SaveStore.DeleteFile(SavePath(slot));
		SaveStore.DeleteFile(SavePath(slot) + ".backup");
		SaveStore.DeleteFile(NamesPath(slot));
		SaveStore.DeleteFile(NamesPath(slot) + ".backup");
		Log.Info("Deleted LAN run save " + slot);
	}

	private void MigrateLegacySave()
	{
		int currentProfileId = ProfileIdProvider.CurrentProfileId;
		string runSavePath = RunSaveManager.GetRunSavePath(currentProfileId, "current_lan_run_mp.save");
		if (!SaveStore.FileExists(runSavePath))
		{
			return;
		}
		try
		{
			string text = SaveStore.GetLastModifiedTime(runSavePath).UtcDateTime.ToString("yyyyMMdd-HHmmss-fff");
			SaveStore.CreateDirectory(SavesDir);
			SaveStore.WriteFile(SavePath(text), SaveStore.ReadFile(runSavePath) ?? string.Empty);
			string runSavePath2 = RunSaveManager.GetRunSavePath(currentProfileId, "current_lan_run_mp_player_names.json");
			if (SaveStore.FileExists(runSavePath2))
			{
				SaveStore.WriteFile(NamesPath(text), SaveStore.ReadFile(runSavePath2) ?? string.Empty);
				SaveStore.DeleteFile(runSavePath2);
				SaveStore.DeleteFile(runSavePath2 + ".backup");
			}
			SaveStore.DeleteFile(runSavePath);
			SaveStore.DeleteFile(runSavePath + ".backup");
			Log.Info("Moved the LAN run save into slot " + text);
		}
		catch (Exception value)
		{
			Log.Error($"Couldn't move the old LAN run save into a slot: {value}");
		}
	}
}
