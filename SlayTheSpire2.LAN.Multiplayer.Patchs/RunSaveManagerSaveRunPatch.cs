using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(RunSaveManager), "SaveRun", new Type[]
{
	typeof(SerializableRun),
	typeof(bool)
})]
internal class RunSaveManagerSaveRunPatch
{
	private static bool Prefix(SerializableRun save, bool isMultiplayer, bool ____forceSynchronous, ISaveStore ____saveStore, Action? ___Saved, ref Task __result)
	{
		if (!isMultiplayer || save.PlatformType != PlatformType.None)
		{
			return true;
		}
		__result = TaskHelper.RunSafely(SaveRun(save, ____forceSynchronous, ____saveStore, ___Saved));
		return false;
	}

	private static async Task SaveRun(SerializableRun value, bool forceSynchronous, ISaveStore saveStore, Action? saved)
	{
		LanRunSaveManagerService instance = LanRunSaveManagerService.Instance;
		string savePath = instance.CurrentMultiplayerRunSavePath;
		string playerNamesPath = instance.CurrentMultiplayerRunPlayerNamesPath;
		instance.PrepareToWrite();
		using MemoryStream stream = new MemoryStream();
		if (forceSynchronous)
		{
			await JsonSerializer.SerializeAsync((Stream)stream, value, JsonSerializationUtility.GetTypeInfo<SerializableRun>(), default(CancellationToken));
		}
		else
		{
			await JsonSerializer.SerializeAsync((Stream)stream, value, JsonSerializationUtility.GetTypeInfo<SerializableRun>(), CancellationToken.None);
		}
		stream.Seek(0L, SeekOrigin.Begin);
		await saveStore.WriteFileAsync(savePath, stream.ToArray());
		LanPlayerNameService instance2 = LanPlayerNameService.Instance;
		using MemoryStream playerNamesStream = new MemoryStream();
		if (forceSynchronous)
		{
			await JsonSerializer.SerializeAsync((Stream)playerNamesStream, instance2.PlayerNames, PlayerNamesContext.Default.PlayerNames, default(CancellationToken));
		}
		else
		{
			await JsonSerializer.SerializeAsync((Stream)playerNamesStream, instance2.PlayerNames, PlayerNamesContext.Default.PlayerNames, CancellationToken.None);
		}
		playerNamesStream.Seek(0L, SeekOrigin.Begin);
		await saveStore.WriteFileAsync(playerNamesPath, playerNamesStream.ToArray());
		saved?.Invoke();
	}
}
