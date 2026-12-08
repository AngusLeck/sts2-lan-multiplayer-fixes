using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Screens.Blitz;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Nodes.Screens.CustomRun;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Nodes.Screens.Dread;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Components;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch]
internal class RunScreenInitializeAsHostPatchs
{
	private static IEnumerable<MethodInfo> TargetMethods()
	{
		yield return typeof(NCharacterSelectScreen).GetMethod("InitializeMultiplayerAsHost", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NDailyRunScreen).GetMethod("InitializeMultiplayerAsHost", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NCustomRunScreen).GetMethod("InitializeMultiplayerAsHost", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NBlitzScreen).GetMethod("InitializeMultiplayerAsHost", BindingFlags.Instance | BindingFlags.Public);
		yield return typeof(NDreadScreen).GetMethod("InitializeMultiplayerAsHost", BindingFlags.Instance | BindingFlags.Public);
	}

	private static void Prefix(NSubmenu __instance, INetGameService gameService)
	{
		if (gameService.Platform != PlatformType.None)
		{
			return;
		}
		RunScreenService instance = RunScreenService.Instance;
		if (!(__instance is NCharacterSelectScreen characterSelectScreen))
		{
			if (!(__instance is NDailyRunScreen dailyRunScreen))
			{
				if (!(__instance is NCustomRunScreen customRunScreen))
				{
					if (!(__instance is NBlitzScreen blitzScreen))
					{
						if (__instance is NDreadScreen dreadScreen)
						{
							instance.DreadScreen = dreadScreen;
						}
					}
					else
					{
						instance.BlitzScreen = blitzScreen;
					}
				}
				else
				{
					instance.CustomRunScreen = customRunScreen;
				}
			}
			else
			{
				instance.DailyRunScreen = dailyRunScreen;
			}
		}
		else
		{
			instance.CharacterSelectScreen = characterSelectScreen;
		}
	}

	private static void Postfix(NSubmenu __instance, INetGameService gameService)
	{
		if (__instance.GetNode("IPAddressPanel") is IPAddressInfoPanel iPAddressInfoPanel)
		{
			if (gameService.Platform == PlatformType.None)
			{
				iPAddressInfoPanel.Initialize();
				iPAddressInfoPanel.Visible = true;
			}
			else
			{
				iPAddressInfoPanel.Visible = false;
			}
		}
	}
}
