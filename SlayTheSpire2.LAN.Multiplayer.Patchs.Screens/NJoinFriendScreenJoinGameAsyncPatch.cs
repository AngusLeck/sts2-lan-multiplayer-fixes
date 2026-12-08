using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NJoinFriendScreen), "JoinGameAsync")]
internal class NJoinFriendScreenJoinGameAsyncPatch
{
	private static bool Prefix(Control ____loadingOverlay, ref Task __result)
	{
		if (!____loadingOverlay.Visible)
		{
			return true;
		}
		Log.Warn("Already joining a game, ignoring another join");
		__result = Task.CompletedTask;
		return false;
	}
}
