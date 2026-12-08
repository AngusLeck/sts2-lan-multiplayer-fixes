using System;
using System.Collections.Generic;

namespace SlayTheSpire2.LAN.Multiplayer.Services;

internal class LanMapDrawingsService
{
	private static readonly Lazy<LanMapDrawingsService> Lazy = new Lazy<LanMapDrawingsService>(() => new LanMapDrawingsService());

	public readonly HashSet<ulong> DisableDrawingHashSet = new HashSet<ulong>();

	public static LanMapDrawingsService Instance => Lazy.Value;

	private LanMapDrawingsService()
	{
	}
}
