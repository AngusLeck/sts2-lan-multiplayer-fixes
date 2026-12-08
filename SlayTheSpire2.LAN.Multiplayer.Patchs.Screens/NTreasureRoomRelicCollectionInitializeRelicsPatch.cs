using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Runs;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NTreasureRoomRelicCollection), "InitializeRelics")]
internal class NTreasureRoomRelicCollectionInitializeRelicsPatch
{
	private const int Separation = 42;

	private static void Prefix(List<Control> ____holderLayouts)
	{
		int num = RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics?.Count ?? 0;
		if (____holderLayouts.Count == 0 || num <= ____holderLayouts.Count)
		{
			return;
		}
		NTreasureRoomRelicHolder nTreasureRoomRelicHolder = ____holderLayouts.SelectMany((Control layout) => layout.GetChildren().OfType<NTreasureRoomRelicHolder>()).LastOrDefault();
		if (nTreasureRoomRelicHolder != null)
		{
			Node parent = ____holderLayouts[____holderLayouts.Count - 1].GetParent();
			while (____holderLayouts.Count < num - 1)
			{
				Control control = new Control
				{
					Name = $"LanEmptyLayout{____holderLayouts.Count + 1}",
					Visible = false
				};
				parent.AddChildSafely(control);
				____holderLayouts.Add(control);
			}
			GridContainer gridContainer = new GridContainer
			{
				Name = $"LanGridLayout{num}",
				Columns = Math.Min((num + 1) / 2, 6),
				Visible = false
			};
			gridContainer.AddThemeConstantOverride("h_separation", 42);
			gridContainer.AddThemeConstantOverride("v_separation", 42);
			Vector2 customMinimumSize = nTreasureRoomRelicHolder.CustomMinimumSize.Max(nTreasureRoomRelicHolder.Size);
			for (int num2 = 0; num2 < num; num2++)
			{
				NTreasureRoomRelicHolder nTreasureRoomRelicHolder2 = (NTreasureRoomRelicHolder)nTreasureRoomRelicHolder.Duplicate();
				nTreasureRoomRelicHolder2.Name = $"LanRelicHolder{num2 + 1}";
				nTreasureRoomRelicHolder2.Visible = true;
				nTreasureRoomRelicHolder2.CustomMinimumSize = customMinimumSize;
				gridContainer.AddChildSafely(nTreasureRoomRelicHolder2);
			}
			parent.AddChildSafely(gridContainer);
			gridContainer.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center, Control.LayoutPresetMode.Minsize);
			gridContainer.GrowHorizontal = Control.GrowDirection.Both;
			gridContainer.GrowVertical = Control.GrowDirection.Both;
			____holderLayouts.Add(gridContainer);
		}
	}
}
