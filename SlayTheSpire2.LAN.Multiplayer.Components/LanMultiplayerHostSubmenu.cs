using System.Collections.Generic;
using System.ComponentModel;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal class LanMultiplayerHostSubmenu : NMultiplayerHostSubmenu
{
	public new class MethodName : NMultiplayerHostSubmenu.MethodName
	{
		public new static readonly StringName Create = "Create";

		public new static readonly StringName _Ready = "_Ready";

		public static readonly StringName StartLanHost = "StartLanHost";
	}

	public new class PropertyName : NMultiplayerHostSubmenu.PropertyName
	{
	}

	public new class SignalName : NMultiplayerHostSubmenu.SignalName
	{
	}

	private static readonly string ScenePath = SceneHelper.GetScenePath("screens/multiplayer_host_submenu");

	private static readonly AccessTools.FieldRef<NMultiplayerHostSubmenu, Control> RefLoadingOverlay = AccessTools.FieldRefAccess<NMultiplayerHostSubmenu, Control>("_loadingOverlay");

	public new static LanMultiplayerHostSubmenu? Create()
	{
		if (TestMode.IsOn)
		{
			return null;
		}
		NMultiplayerHostSubmenu sceneRoot = PreloadManager.Cache.GetScene(ScenePath).Instantiate<NMultiplayerHostSubmenu>(PackedScene.GenEditState.Disabled);
		LanMultiplayerHostSubmenu lanMultiplayerHostSubmenu = new LanMultiplayerHostSubmenu();
		lanMultiplayerHostSubmenu.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize);
		SceneAdoptionHelper.Adopt(sceneRoot, lanMultiplayerHostSubmenu);
		return lanMultiplayerHostSubmenu;
	}

	public override void _Ready()
	{
		base._Ready();
	}

	public void StartLanHost(GameMode gameMode, bool isCustom)
	{
		SettingsModel settingsModel = SettingsService.Instance.SettingsModel;
		LanHostHelper.StartHost(gameMode, isCustom, RefLoadingOverlay(this), _stack, settingsModel.HostPort, settingsModel.HostMaxPlayers);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<MethodInfo> GetGodotMethodList()
	{
		return new List<MethodInfo>(3)
		{
			new MethodInfo(MethodName.Create, new PropertyInfo(Variant.Type.Object, "", PropertyHint.None, "", PropertyUsageFlags.Default, new StringName("Control"), exported: false), MethodFlags.Normal | MethodFlags.Static, null, null),
			new MethodInfo(MethodName._Ready, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.StartLanHost, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.Int, "gameMode", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
				new PropertyInfo(Variant.Type.Bool, "isCustom", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.Create && args.Count == 0)
		{
			ret = VariantUtils.CreateFrom<LanMultiplayerHostSubmenu>(Create());
			return true;
		}
		if (method == MethodName._Ready && args.Count == 0)
		{
			_Ready();
			ret = default;
			return true;
		}
		if (method == MethodName.StartLanHost && args.Count == 2)
		{
			StartLanHost(VariantUtils.ConvertTo<GameMode>(in args[0]), VariantUtils.ConvertTo<bool>(in args[1]));
			ret = default;
			return true;
		}
		return base.InvokeGodotClassMethod(in method, args, out ret);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static bool InvokeGodotClassStaticMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.Create && args.Count == 0)
		{
			ret = VariantUtils.CreateFrom<LanMultiplayerHostSubmenu>(Create());
			return true;
		}
		ret = default;
		return false;
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool HasGodotClassMethod(in godot_string_name method)
	{
		if (method == MethodName.Create)
		{
			return true;
		}
		if (method == MethodName._Ready)
		{
			return true;
		}
		if (method == MethodName.StartLanHost)
		{
			return true;
		}
		return base.HasGodotClassMethod(in method);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void SaveGodotObjectData(GodotSerializationInfo info)
	{
		base.SaveGodotObjectData(info);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void RestoreGodotObjectData(GodotSerializationInfo info)
	{
		base.RestoreGodotObjectData(info);
	}
}
