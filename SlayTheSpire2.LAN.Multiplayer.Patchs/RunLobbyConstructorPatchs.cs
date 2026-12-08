using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Platform;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Patchs;

[HarmonyPatch]
internal class RunLobbyConstructorPatchs
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		Type[] array = new Type[3]
		{
			typeof(StartRunLobby),
			typeof(RunLobby),
			typeof(LoadRunLobby)
		};
		Type[] array2 = array;
		foreach (Type type in array2)
		{
			List<ConstructorInfo> list = (from constructor in type.GetConstructors(BindingFlags.Instance | BindingFlags.Public)
				where constructor.GetParameters().Any((ParameterInfo parameter) => parameter.Name == "netService" && parameter.ParameterType == typeof(INetGameService))
				select constructor).ToList();
			if (list.Count == 0)
			{
				throw new MissingMethodException(type.FullName, ".ctor(..., INetGameService netService, ...)");
			}
			foreach (ConstructorInfo item in list)
			{
				yield return item;
			}
		}
	}

	private static void Prefix(INetGameService netService)
	{
		if (netService.Platform == PlatformType.None)
		{
			LanPlayerNameService instance = LanPlayerNameService.Instance;
			instance.NetService = netService;
			netService.UnregisterMessageHandler<LanPlayerNameResponseMessage>(instance.HandleLanPlayerNameResponseMessage);
			netService.RegisterMessageHandler<LanPlayerNameResponseMessage>(instance.HandleLanPlayerNameResponseMessage);
			if (netService.Type == NetGameType.Host)
			{
				netService.UnregisterMessageHandler<LanPlayerNameRequestMessage>(instance.HandleLanPlayerNameRequestMessage);
				netService.RegisterMessageHandler<LanPlayerNameRequestMessage>(instance.HandleLanPlayerNameRequestMessage);
			}
		}
	}
}
