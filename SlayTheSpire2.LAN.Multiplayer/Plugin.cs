using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace SlayTheSpire2.LAN.Multiplayer;

[ModInitializer("Initialize")]
public class Plugin
{
	private static void Initialize()
	{
		Harmony harmony = new Harmony("SlayTheSpire2.LAN.Multiplayer");
		List<string> list = new List<string>();
		foreach (Type item in from type in AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly)
			where type.HasHarmonyAttribute()
			select type)
		{
			try
			{
				harmony.CreateClassProcessor(item).Patch();
			}
			catch (Exception value)
			{
				list.Add(item.Name);
				Log.Error($"[LAN] Couldn't apply patch {item.FullName}: {value}");
			}
		}
		if (list.Count > 0)
		{
			Log.Error($"[LAN] {list.Count} patches failed to apply, so parts of the mod won't work: " + string.Join(", ", list));
		}
	}
}
