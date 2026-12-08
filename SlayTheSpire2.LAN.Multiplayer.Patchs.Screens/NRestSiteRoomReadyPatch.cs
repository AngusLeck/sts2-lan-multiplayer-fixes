using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs.Screens;

[HarmonyPatch(typeof(NRestSiteRoom), "_Ready")]
internal class NRestSiteRoomReadyPatch
{
	private static void Prefix(NRestSiteRoom __instance, IRunState ____runState, List<Control> ____characterContainers)
	{
		if (____runState.Players.Count <= 4)
		{
			return;
		}
		Node node = __instance.GetNode("BgContainer");
		Control character = (Control)node.GetNode("Character_3");
		Control character2 = (Control)node.GetNode("Character_1");
		Control character3 = (Control)node.GetNode("Character_4");
		Control character4 = (Control)node.GetNode("Character_2");
		for (int i = 4; i < ____runState.Players.Count; i++)
		{
			if (i % 2 == 0)
			{
				if (i % 4 == 0)
				{
					AddCharacter(node, ref character, ____characterContainers, i, isLeft: true);
				}
				else
				{
					AddCharacter(node, ref character2, ____characterContainers, i, isLeft: true);
				}
			}
			else if (i % 4 == 1)
			{
				AddCharacter(node, ref character3, ____characterContainers, i, isLeft: false);
			}
			else
			{
				AddCharacter(node, ref character4, ____characterContainers, i, isLeft: false);
			}
		}
	}

	private static void Postfix(NRestSiteRoom __instance, IRunState ____runState)
	{
		if (____runState.Players.Count <= 4)
		{
			return;
		}
		Node child = __instance.GetNode("BgContainer").GetChild(0);
		Control restSite = FindLog(child, "RestSiteLLog");
		Control restSite2 = FindLog(child, "RestSiteRLog");
		if (restSite == null || restSite2 == null)
		{
			return;
		}
		for (int i = 4; i < ____runState.Players.Count; i++)
		{
			if (i % 2 == 0 && i % 4 == 0)
			{
				AddRestSite(child, ref restSite, isLeft: true);
			}
			else if (i % 4 == 1)
			{
				AddRestSite(child, ref restSite2, isLeft: false);
			}
		}
	}

	private static Control? FindLog(Node restSiteBackground, string namePrefix)
	{
		return restSiteBackground.GetChildren().OfType<TextureRect>().FirstOrDefault((TextureRect child) => child.Name.ToString().StartsWith(namePrefix));
	}

	private static void AddRestSite(Node restSiteBackground, ref Control restSite, bool isLeft)
	{
		int toIndex = restSite.GetIndex() + 1;
		restSite = (Control)restSite.Duplicate();
		restSite.Position = new Vector2(isLeft ? (restSite.Position.X - 200f) : (restSite.Position.X + 200f), restSite.Position.Y - 50f);
		restSiteBackground.AddChildSafely(restSite);
		restSite.MoveChild(restSite, toIndex);
	}

	private static void AddCharacter(Node bgContainer, ref Control character, List<Control> characterContainers, int index, bool isLeft)
	{
		int toIndex = character.GetIndex() + 1;
		character = (Control)character.Duplicate();
		character.Name = $"Character_{index + 1}";
		bgContainer.AddChildSafely(character);
		bgContainer.MoveChild(character, toIndex);
		character.Position = new Vector2(isLeft ? (character.Position.X - 200f) : (character.Position.X + 200f), character.Position.Y - 50f);
		characterContainers.Add(character);
	}
}
