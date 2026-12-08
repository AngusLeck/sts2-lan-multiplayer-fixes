using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Platform.Null;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch(typeof(NullPlatformUtilStrategy), "GetPlayerName")]
internal class NullPlatformUtilStrategyGetPlayerNamePatch
{
	private static bool Prefix(ulong playerId, List<NullMultiplayerName>? ____mpNames, ref string __result)
	{
		if (____mpNames != null)
		{
			foreach (NullMultiplayerName ____mpName in ____mpNames)
			{
				if (____mpName.netId == playerId)
				{
					__result = ____mpName.name;
					return false;
				}
			}
		}
		if (LanPlayerNameService.Instance.PlayerNames.TryGetValue(playerId, out string value))
		{
			__result = value;
			return false;
		}
		__result = playerId switch
		{
			1uL => "Test Host", 
			1000uL => "Test Client 1", 
			2000uL => "Test Client 2", 
			3000uL => "Test Client 3", 
			_ => playerId.ToString(), 
		};
		return false;
	}
}
