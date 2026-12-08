using System.Collections.Generic;
using System.Linq;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Screens.PauseMenu;
using MegaCrit.Sts2.Core.Runs;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

internal static class RestartEncounterButton
{
	internal static void Refresh(Control buttonContainer, IRunState? runState, bool log)
	{
		NPauseMenuButton nPauseMenuButton = buttonContainer.GetNodeOrNull<NPauseMenuButton>("RestartEncounter");
		if (nPauseMenuButton == null)
		{
			Log.Warn("[LAN] The pause menu had no Restart Encounter button, adding it now");
			nPauseMenuButton = NPauseMenuReadyPatch.AddButton(buttonContainer);
			if (nPauseMenuButton == null)
			{
				return;
			}
		}
		INetGameService netService = RunManager.Instance.NetService;
		bool flag = (nPauseMenuButton.Visible = netService != null && netService.Type == NetGameType.Host && LanRestartService.CanRestart(netService));
		if (runState != null)
		{
			if (!runState.IsGameOver)
			{
				nPauseMenuButton.Enable();
			}
			else
			{
				nPauseMenuButton.Disable();
			}
		}
		if (log)
		{
			Log.Info($"[LAN] Pause menu opened as {netService?.Type.ToString() ?? "no net service"} on {netService?.Platform.ToString() ?? "no platform"}: Restart Encounter " + (flag ? "shown" : "hidden, it's for hosts of LAN and Steam games only"));
		}
		List<NPauseMenuButton> list = (from b in buttonContainer.GetChildren().OfType<NPauseMenuButton>()
			where b.Visible
			select b).ToList();
		for (int num = 0; num < list.Count; num++)
		{
			list[num].FocusNeighborLeft = list[num].GetPath();
			list[num].FocusNeighborRight = list[num].GetPath();
			list[num].FocusNeighborTop = list[(num + list.Count - 1) % list.Count].GetPath();
			list[num].FocusNeighborBottom = list[(num + 1) % list.Count].GetPath();
		}
	}
}
