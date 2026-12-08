using System;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class LanMultiplayerSubmenuButtonService
{
	private static readonly Lazy<LanMultiplayerSubmenuButtonService> Lazy = new Lazy<LanMultiplayerSubmenuButtonService>(() => new LanMultiplayerSubmenuButtonService());

	public NSubmenuButton? LanHostButton;

	public NSubmenuButton? LanLoadButton;

	public static LanMultiplayerSubmenuButtonService Instance => Lazy.Value;

	private LanMultiplayerSubmenuButtonService()
	{
	}
}
