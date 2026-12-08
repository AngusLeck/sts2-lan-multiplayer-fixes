using System.Collections.Generic;
using System.ComponentModel;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.addons.mega_text;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal class JoinButton : NJoinFriendRefreshButton
{
	public new class MethodName : NJoinFriendRefreshButton.MethodName
	{
		public static readonly StringName Create = "Create";

		public new static readonly StringName _Ready = "_Ready";
	}

	public new class PropertyName : NJoinFriendRefreshButton.PropertyName
	{
		public new static readonly StringName Hotkeys = "Hotkeys";
	}

	public new class SignalName : NJoinFriendRefreshButton.SignalName
	{
	}

	protected override string[] Hotkeys => new string[1] { MegaInput.viewMap };

	public static JoinButton Create(NJoinFriendRefreshButton joinFriendRefreshButton)
	{
		JoinButton joinButton = new JoinButton
		{
			CustomMinimumSize = new Vector2(150f, 50f),
			SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
			MouseFilter = MouseFilterEnum.Stop,
			Material = (Material)joinFriendRefreshButton.Material.Duplicate()
		};
		NinePatchRect ninePatchRect = new NinePatchRect
		{
			Name = "Background",
			MouseFilter = MouseFilterEnum.Ignore,
			Texture = GD.Load<CompressedTexture2D>("res://images/ui/tiny_nine_patch.png"),
			PatchMarginLeft = 12,
			PatchMarginTop = 12,
			PatchMarginRight = 12,
			PatchMarginBottom = 12,
			Modulate = joinFriendRefreshButton.SelfModulate,
			Material = joinButton.Material
		};
		joinButton.AddChildSafely(ninePatchRect);
		ninePatchRect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize);
		foreach (Node child in joinFriendRefreshButton.GetChildren())
		{
			joinButton.AddChildSafely(child.Duplicate());
		}
		Control node = joinButton.GetNode<Control>("HotkeyIcon");
		node.Owner = joinButton;
		node.Position += (joinButton.CustomMinimumSize - joinFriendRefreshButton.Size) / 2f;
		return joinButton;
	}

	public override void _Ready()
	{
		base._Ready();
		GetNode<MegaLabel>("Label").SetTextAutoSize(new LocString("main_menu_ui", "JOIN.title").GetFormattedText());
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<MethodInfo> GetGodotMethodList()
	{
		return new List<MethodInfo>(2)
		{
			new MethodInfo(MethodName.Create, new PropertyInfo(Variant.Type.Object, "", PropertyHint.None, "", PropertyUsageFlags.Default, new StringName("Control"), exported: false), MethodFlags.Normal | MethodFlags.Static, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.Object, "joinFriendRefreshButton", PropertyHint.None, "", PropertyUsageFlags.Default, new StringName("Control"), exported: false)
			}, null),
			new MethodInfo(MethodName._Ready, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.Create && args.Count == 1)
		{
			ret = VariantUtils.CreateFrom<JoinButton>(Create(VariantUtils.ConvertTo<NJoinFriendRefreshButton>(in args[0])));
			return true;
		}
		if (method == MethodName._Ready && args.Count == 0)
		{
			_Ready();
			ret = default;
			return true;
		}
		return base.InvokeGodotClassMethod(in method, args, out ret);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static bool InvokeGodotClassStaticMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.Create && args.Count == 1)
		{
			ret = VariantUtils.CreateFrom<JoinButton>(Create(VariantUtils.ConvertTo<NJoinFriendRefreshButton>(in args[0])));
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
		return base.HasGodotClassMethod(in method);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool GetGodotClassPropertyValue(in godot_string_name name, out godot_variant value)
	{
		if (name == PropertyName.Hotkeys)
		{
			value = VariantUtils.CreateFrom<string[]>(Hotkeys);
			return true;
		}
		return base.GetGodotClassPropertyValue(in name, out value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<PropertyInfo> GetGodotPropertyList()
	{
		return new List<PropertyInfo>
		{
			new PropertyInfo(Variant.Type.PackedStringArray, PropertyName.Hotkeys, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false)
		};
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
