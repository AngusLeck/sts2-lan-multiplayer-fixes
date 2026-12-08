using System;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(CombatStateSynchronizer), "StartSync")]
internal class CombatStateSynchronizerStartSyncPatch
{
	private const int TimeoutSeconds = 30;

	private const int ResendIntervalSeconds = 5;

	private static readonly AccessTools.FieldRef<CombatStateSynchronizer, SerializableRunRngSet?> RefRngSet = AccessTools.FieldRefAccess<CombatStateSynchronizer, SerializableRunRngSet>("_rngSet");

	private static readonly AccessTools.FieldRef<CombatStateSynchronizer, SerializableRelicGrabBag?> RefSharedRelicGrabBag = AccessTools.FieldRefAccess<CombatStateSynchronizer, SerializableRelicGrabBag>("_sharedRelicGrabBag");

	private static void Postfix(CombatStateSynchronizer __instance, Logger ____logger, INetGameService ____netService, TaskCompletionSource? ____syncCompletionSource)
	{
		if (____syncCompletionSource != null && !____syncCompletionSource.Task.IsCompleted)
		{
			TaskHelper.RunSafely(WatchSync(__instance, ____logger, ____netService, ____syncCompletionSource));
		}
	}

	private static async Task WatchSync(CombatStateSynchronizer instance, Logger logger, INetGameService netService, TaskCompletionSource syncCompletionSource)
	{
		DateTime startTime = DateTime.Now;
		DateTime lastResendTime = DateTime.Now;
		while (!syncCompletionSource.Task.IsCompleted)
		{
			await Task.Delay(100);
			if (syncCompletionSource.Task.IsCompleted)
			{
				break;
			}
			if ((DateTime.Now - startTime).TotalSeconds > 30.0)
			{
				logger.Warn("Receive all sync messages timeout, skip waiting for all clients");
				syncCompletionSource.TrySetResult();
				break;
			}
			if (netService.Type == NetGameType.Host && !((DateTime.Now - lastResendTime).TotalSeconds <= 5.0))
			{
				SerializableRunRngSet serializableRunRngSet = RefRngSet(instance);
				SerializableRelicGrabBag serializableRelicGrabBag = RefSharedRelicGrabBag(instance);
				if (serializableRunRngSet != null && serializableRelicGrabBag != null)
				{
					logger.Debug("Resend rng sync message");
					netService.SendMessage(new SyncRngMessage
					{
						rng = serializableRunRngSet,
						sharedRelicGrabBag = serializableRelicGrabBag
					});
					lastResendTime = DateTime.Now;
				}
			}
		}
	}
}
