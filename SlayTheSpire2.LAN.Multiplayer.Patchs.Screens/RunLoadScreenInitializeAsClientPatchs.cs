using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch]
internal class RunLoadScreenInitializeAsClientPatchs
{
	private static IEnumerable<MethodInfo> TargetMethods()
	{
		yield return typeof(NMultiplayerLoadGameScreen).GetMethod("InitializeAsClient", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NDailyRunLoadScreen).GetMethod("InitializeAsClient", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NCustomRunLoadScreen).GetMethod("InitializeAsClient", BindingFlags.Instance | BindingFlags.Public);
	}

	private static void Prefix(NSubmenu __instance, INetGameService gameService)
	{
		if (gameService.Platform != PlatformType.None)
		{
			return;
		}
		RunScreenService instance = RunScreenService.Instance;
		if (!(__instance is NMultiplayerLoadGameScreen multiplayerLoadGameScreen))
		{
			if (!(__instance is NDailyRunLoadScreen dailyRunLoadScreen))
			{
				if (__instance is NCustomRunLoadScreen customRunLoadScreen)
				{
					instance.CustomRunLoadScreen = customRunLoadScreen;
				}
			}
			else
			{
				instance.DailyRunLoadScreen = dailyRunLoadScreen;
			}
		}
		else
		{
			instance.MultiplayerLoadGameScreen = multiplayerLoadGameScreen;
		}
	}
}
