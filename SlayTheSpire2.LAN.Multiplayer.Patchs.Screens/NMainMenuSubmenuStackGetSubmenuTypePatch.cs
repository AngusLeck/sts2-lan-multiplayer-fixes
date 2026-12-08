using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using SlayTheSpire2.LAN.Multiplayer.Components;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NMainMenuSubmenuStack), "GetSubmenuType", new Type[] { typeof(Type) })]
internal class NMainMenuSubmenuStackGetSubmenuTypePatch
{
	private static bool Prefix(NMainMenuSubmenuStack __instance, Type type, ref NSubmenu __result)
	{
		if (type == typeof(LanMultiplayerHostSubmenu))
		{
			LanMultiplayerHostSubmenu nodeOrNull = __instance.GetNodeOrNull<LanMultiplayerHostSubmenu>("LANMultiplayerHostSubmenu");
			if (nodeOrNull != null)
			{
				__result = nodeOrNull;
				return false;
			}
			nodeOrNull = LanMultiplayerHostSubmenu.Create();
			if (nodeOrNull != null)
			{
				nodeOrNull.Name = "LANMultiplayerHostSubmenu";
				nodeOrNull.Visible = false;
				__instance.AddChildSafely(nodeOrNull);
				__result = nodeOrNull;
				return false;
			}
		}
		if (type == typeof(LanSaveListSubmenu))
		{
			LanSaveListSubmenu lanSaveListSubmenu = __instance.GetNodeOrNull<LanSaveListSubmenu>("LANSaveListSubmenu");
			if (lanSaveListSubmenu == null)
			{
				lanSaveListSubmenu = LanSaveListSubmenu.Create();
				if (lanSaveListSubmenu == null)
				{
					return true;
				}
				lanSaveListSubmenu.Name = "LANSaveListSubmenu";
				lanSaveListSubmenu.Visible = false;
				__instance.AddChildSafely(lanSaveListSubmenu);
			}
			__result = lanSaveListSubmenu;
			return false;
		}
		return true;
	}
}
