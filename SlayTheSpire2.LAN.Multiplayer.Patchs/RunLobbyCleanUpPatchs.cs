using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch]
internal class RunLobbyCleanUpPatchs
{
	[HarmonyPatch(typeof(RunLobby), "Dispose")]
	internal class RunLobbyDisposePatch
	{
		private static void Prefix(INetGameService ____netService)
		{
			if (____netService.Platform == PlatformType.None)
			{
				LanPlayerNameService instance = LanPlayerNameService.Instance;
				instance.SetDefaultPlayerNames();
				____netService.UnregisterMessageHandler<LanPlayerNameResponseMessage>(instance.HandleLanPlayerNameResponseMessage);
				if (____netService.Type == NetGameType.Host)
				{
					____netService.UnregisterMessageHandler<LanPlayerNameRequestMessage>(instance.HandleLanPlayerNameRequestMessage);
				}
			}
		}
	}

	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return typeof(StartRunLobby).GetMethod("CleanUp", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(LoadRunLobby).GetMethod("CleanUp", BindingFlags.Instance | BindingFlags.Public);
	}

	private static void Prefix(object __instance, bool disconnectSession)
	{
		INetGameService value = Traverse.Create(__instance).Property("NetService").GetValue<INetGameService>();
		if (value.Platform == PlatformType.None)
		{
			LanPlayerNameService instance = LanPlayerNameService.Instance;
			if (disconnectSession)
			{
				instance.SetDefaultPlayerNames();
			}
			value.UnregisterMessageHandler<LanPlayerNameResponseMessage>(instance.HandleLanPlayerNameResponseMessage);
			if (value.Type == NetGameType.Host)
			{
				value.UnregisterMessageHandler<LanPlayerNameRequestMessage>(instance.HandleLanPlayerNameRequestMessage);
			}
		}
	}
}
