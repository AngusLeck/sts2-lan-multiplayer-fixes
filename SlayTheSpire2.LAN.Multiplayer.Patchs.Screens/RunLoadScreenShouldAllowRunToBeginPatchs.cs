using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch]
internal class RunLoadScreenShouldAllowRunToBeginPatchs
{
	private static IEnumerable<MethodInfo> TargetMethods()
	{
		yield return typeof(NDailyRunLoadScreen).GetMethod("ShouldAllowRunToBegin", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NCustomRunLoadScreen).GetMethod("ShouldAllowRunToBegin", BindingFlags.Instance | BindingFlags.Public);
	}

	private static bool Prefix(LoadRunLobby ____lobby, ref Task<bool> __result)
	{
		if (____lobby.NetService.Platform == PlatformType.None)
		{
			__result = TaskGenericHelper.RunSafely(RunScreenService.ShouldAllowRunToBegin(____lobby));
			return false;
		}
		return true;
	}
}
