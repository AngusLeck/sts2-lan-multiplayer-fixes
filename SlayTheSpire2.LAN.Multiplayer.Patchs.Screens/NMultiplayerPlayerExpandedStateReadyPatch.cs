using System;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NMultiplayerPlayerExpandedState), "_Ready")]
internal class NMultiplayerPlayerExpandedStateReadyPatch
{
	[HarmonyReversePatch(HarmonyReversePatchType.Original)]
	[HarmonyPatch(typeof(NMapDrawings), "GetDrawingStateForPlayer")]
	private static object GetDrawingStateForPlayer(NMapDrawings instance, ulong playerId)
	{
		throw new NotImplementedException();
	}

	private static void Prefix(NMultiplayerPlayerExpandedState __instance, Player ____player)
	{
		if (____player.NetId == RunManager.Instance.NetService.NetId)
		{
			return;
		}
		Node node = __instance.GetNode("ScreenContents/Container");
		NLibraryStatTickbox nLibraryStatTickbox = PreloadManager.Cache.GetScene(SceneHelper.GetScenePath("screens/card_library/card_library_tickbox")).Instantiate<NLibraryStatTickbox>(PackedScene.GenEditState.Disabled);
		nLibraryStatTickbox.Name = "DisableDrawing";
		nLibraryStatTickbox.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
		((MarginContainer)node.GetNode("MarginContainer")).RemoveThemeConstantOverride("margin_top");
		node.AddChildSafely(nLibraryStatTickbox);
		node.MoveChild(nLibraryStatTickbox, 0);
		nLibraryStatTickbox.SetLabel(new LocString("gameplay_ui", "SlayTheSpire2.LAN.Multiplayer.DISABLE_DRAWING").GetFormattedText());
		LanMapDrawingsService lanMapDrawingsService = LanMapDrawingsService.Instance;
		nLibraryStatTickbox.IsTicked = lanMapDrawingsService.DisableDrawingHashSet.Contains(____player.NetId);
		nLibraryStatTickbox.Toggled += (NTickbox tickBox) =>
		{
			if (NMapScreen.Instance != null)
			{
				SubViewport value = Traverse.Create(GetDrawingStateForPlayer(NMapScreen.Instance.Drawings, ____player.NetId)).Field("drawViewport").GetValue<SubViewport>();
				if (value != null)
				{
					if (tickBox.IsTicked)
					{
						foreach (Line2D item in value.GetChildren().OfType<Line2D>())
						{
							item.Visible = false;
						}
						lanMapDrawingsService.DisableDrawingHashSet.Add(____player.NetId);
					}
					else
					{
						foreach (Line2D item2 in value.GetChildren().OfType<Line2D>())
						{
							item2.Visible = true;
						}
						lanMapDrawingsService.DisableDrawingHashSet.Remove(____player.NetId);
					}
				}
			}
		};
	}
}
