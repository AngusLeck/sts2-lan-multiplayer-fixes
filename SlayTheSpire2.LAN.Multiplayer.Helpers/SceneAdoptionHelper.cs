using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Helpers;

namespace SlayTheSpire2.LAN.Multiplayer.Helpers;

internal static class SceneAdoptionHelper
{
	public static void Adopt(Node sceneRoot, Node newRoot)
	{
		List<Node> list = new List<Node>();
		CollectOwnedNodes(sceneRoot, sceneRoot, list);
		foreach (Node child in sceneRoot.GetChildren())
		{
			child.Reparent(newRoot, keepGlobalTransform: false);
		}
		foreach (Node item in list)
		{
			item.Owner = newRoot;
		}
		sceneRoot.QueueFreeSafely();
	}

	private static void CollectOwnedNodes(Node node, Node owner, List<Node> ownedNodes)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child.Owner == owner)
			{
				ownedNodes.Add(child);
			}
			CollectOwnedNodes(child, owner, ownedNodes);
		}
	}
}
