using HarmonyLib;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(RunManager), "OnEnded")]
internal class RunManagerOnEndedPatch
{
	internal static bool EndingLanRun;

	private static void Prefix(RunManager __instance)
	{
		EndingLanRun = __instance.NetService.Platform == PlatformType.None;
	}

	private static void Finalizer()
	{
		EndingLanRun = false;
	}
}
