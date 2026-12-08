using Godot;
using Godot.Collections;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NOverlayStack), "Remove")]
internal class NOverlayStackRemovePatch
{
	private static bool Prefix(NOverlayStack __instance, IOverlayScreen screen)
	{
		if (!(screen is GodotObject godotObject) || !GodotObject.IsInstanceValid(godotObject))
		{
			return false;
		}
		foreach (Dictionary signalConnection in godotObject.GetSignalConnectionList("Completed"))
		{
			if (signalConnection["callable"].AsCallable().Target == __instance)
			{
				Log.Debug("NOverlayStack.Remove called twice, preventing crash.");
				return false;
			}
		}
		return true;
	}
}
