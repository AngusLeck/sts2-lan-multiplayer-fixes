using System;
using System.Text.Json;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

/// <summary>
/// Gives the modded profile your real progress back.
///
/// The first time the game runs modded it copies your saves into "modded/", but only on disk. The cloud sync
/// that runs on the next launch sees those files aren't in Steam Cloud and deletes them, leaving a brand-new
/// profile: Daily, Blitz and Dread locked, Ascension 0, no run history.
///
/// This runs after that sync and before progress loads. For each profile, once, if the unmodded progress has
/// more playtime than the modded one, it copies progress and prefs through the game's own save store (so they
/// reach Steam Cloud and survive the next sync) and run history locally (kept because the profile IDs now match).
/// The modded progress it replaces is kept next to it as progress.save.pre-lan-restore.
/// </summary>
[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.InitProgressData))]
internal class SaveManagerInitProgressDataRestorePatch
{
	private const string RestoredMarkerSuffix = ".lan-restored";

	private const string ReplacedBackupSuffix = ".pre-lan-restore";

	private static void Prefix(ISaveStore ____saveStore)
	{
		if (!UserDataPathProvider.IsRunningModded)
		{
			return;
		}
		ISaveStore localStore = ____saveStore is CloudSaveStore cloudSaveStore ? cloudSaveStore.LocalStore : ____saveStore;
		for (int profileId = 1; profileId <= 3; profileId++)
		{
			try
			{
				RestoreProfile(profileId, ____saveStore, localStore);
			}
			catch (Exception exception)
			{
				Log.Error($"[LAN] Couldn't restore unmodded progress into modded profile {profileId}: {exception}");
			}
		}
	}

	private static void RestoreProfile(int profileId, ISaveStore saveStore, ISaveStore localStore)
	{
		string unmoddedProgressPath = ProgressSaveManager.GetProgressPathForProfile(profileId, false);
		string moddedProgressPath = ProgressSaveManager.GetProgressPathForProfile(profileId, true);
		string markerPath = moddedProgressPath + RestoredMarkerSuffix;
		if (localStore.FileExists(markerPath) || !localStore.FileExists(unmoddedProgressPath))
		{
			return;
		}
		string? unmoddedProgress = localStore.ReadFile(unmoddedProgressPath);
		if (string.IsNullOrWhiteSpace(unmoddedProgress))
		{
			return;
		}
		string? moddedProgress = localStore.FileExists(moddedProgressPath) ? localStore.ReadFile(moddedProgressPath) : null;
		double unmoddedPlaytime = ReadPlaytime(unmoddedProgress);
		double moddedPlaytime = string.IsNullOrWhiteSpace(moddedProgress) ? -1.0 : ReadPlaytime(moddedProgress);
		if (moddedPlaytime >= unmoddedPlaytime)
		{
			localStore.WriteFile(markerPath, "modded progress was already ahead; nothing restored");
			return;
		}
		Log.Info($"[LAN] Modded profile {profileId} has {moddedPlaytime:0}s playtime vs {unmoddedPlaytime:0}s unmodded; restoring your unmodded progress into it");
		if (!string.IsNullOrWhiteSpace(moddedProgress))
		{
			localStore.WriteFile(moddedProgressPath + ReplacedBackupSuffix, moddedProgress);
		}
		saveStore.WriteFile(moddedProgressPath, unmoddedProgress);
		localStore.WriteFile(moddedProgressPath + ".backup", unmoddedProgress);
		CopyIfPresent(saveStore, localStore, PrefsSaveManager.GetPrefsPath(profileId, false), PrefsSaveManager.GetPrefsPath(profileId, true));
		int historyFilesCopied = CopyHistory(localStore, RunHistorySaveManager.GetHistoryPath(profileId, false), RunHistorySaveManager.GetHistoryPath(profileId, true));
		localStore.WriteFile(markerPath, $"restored from unmodded progress at {DateTimeOffset.Now:O}");
		Log.Info($"[LAN] Restored modded profile {profileId}: progress, prefs and {historyFilesCopied} run history files");
	}

	private static void CopyIfPresent(ISaveStore saveStore, ISaveStore localStore, string sourcePath, string destinationPath)
	{
		if (!localStore.FileExists(sourcePath))
		{
			return;
		}
		string? content = localStore.ReadFile(sourcePath);
		if (!string.IsNullOrWhiteSpace(content))
		{
			saveStore.WriteFile(destinationPath, content);
		}
	}

	private static int CopyHistory(ISaveStore localStore, string sourceDirectory, string destinationDirectory)
	{
		if (!localStore.DirectoryExists(sourceDirectory))
		{
			return 0;
		}
		if (!localStore.DirectoryExists(destinationDirectory))
		{
			localStore.CreateDirectory(destinationDirectory);
		}
		int filesCopied = 0;
		foreach (string fileName in localStore.GetFilesInDirectory(sourceDirectory))
		{
			string destinationPath = destinationDirectory + "/" + fileName;
			if (localStore.FileExists(destinationPath))
			{
				continue;
			}
			string? content = localStore.ReadFile(sourceDirectory + "/" + fileName);
			if (content != null)
			{
				localStore.WriteFile(destinationPath, content);
				filesCopied++;
			}
		}
		return filesCopied;
	}

	private static double ReadPlaytime(string progressJson)
	{
		try
		{
			using JsonDocument document = JsonDocument.Parse(progressJson);
			if (document.RootElement.TryGetProperty("total_playtime", out JsonElement playtime) && playtime.TryGetDouble(out double seconds))
			{
				return seconds;
			}
		}
		catch (JsonException)
		{
		}
		return 0.0;
	}
}
