using System.Collections.Generic;
using System.ComponentModel;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.addons.mega_text;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal class IPAddressLabel : MegaLabel
{
	public new class MethodName : MegaLabel.MethodName
	{
		public new static readonly StringName _Ready = "_Ready";

		public new static readonly StringName _Notification = "_Notification";

		public static readonly StringName SetLocalization = "SetLocalization";

		public static readonly StringName RefreshLabel = "RefreshLabel";
	}

	public new class PropertyName : MegaLabel.PropertyName
	{
		public static readonly StringName _locKeyPrefix = "_locKeyPrefix";
	}

	public new class SignalName : MegaLabel.SignalName
	{
	}

	private string? _locKeyPrefix;

	public override void _Ready()
	{
		AutoSizeEnabled = false;
		MinFontSize = 24;
		AddThemeColorOverride("font_color", new Color(1f, 0.922f, 0.761f));
		AddThemeColorOverride("font_shadow_color", new Color(Colors.Black, 0.251f));
		Font font = GD.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres");
		AddThemeFontOverride("font", font);
		AddThemeFontSizeOverride("font_size", 23);
		base._Ready();
	}

	public override void _Notification(int what)
	{
		if ((long)what == 2010 && IsNodeReady())
		{
			RefreshLabel();
		}
		base._Notification(what);
	}

	public void SetLocalization(string locKeyPrefix)
	{
		_locKeyPrefix = locKeyPrefix;
		RefreshLabel();
	}

	private void RefreshLabel()
	{
		if (_locKeyPrefix != null)
		{
			LocString locString = new LocString("main_menu_ui", _locKeyPrefix);
			SetTextAutoSize(locString.GetFormattedText());
			this.ApplyLocaleFontSubstitution(FontType.Regular, ThemeConstants.Label.Font);
		}
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<MethodInfo> GetGodotMethodList()
	{
		return new List<MethodInfo>(4)
		{
			new MethodInfo(MethodName._Ready, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName._Notification, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.Int, "what", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null),
			new MethodInfo(MethodName.SetLocalization, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.String, "locKeyPrefix", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null),
			new MethodInfo(MethodName.RefreshLabel, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName._Ready && args.Count == 0)
		{
			_Ready();
			ret = default;
			return true;
		}
		if (method == MethodName._Notification && args.Count == 1)
		{
			_Notification(VariantUtils.ConvertTo<int>(in args[0]));
			ret = default;
			return true;
		}
		if (method == MethodName.SetLocalization && args.Count == 1)
		{
			SetLocalization(VariantUtils.ConvertTo<string>(in args[0]));
			ret = default;
			return true;
		}
		if (method == MethodName.RefreshLabel && args.Count == 0)
		{
			RefreshLabel();
			ret = default;
			return true;
		}
		return base.InvokeGodotClassMethod(in method, args, out ret);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool HasGodotClassMethod(in godot_string_name method)
	{
		if (method == MethodName._Ready)
		{
			return true;
		}
		if (method == MethodName._Notification)
		{
			return true;
		}
		if (method == MethodName.SetLocalization)
		{
			return true;
		}
		if (method == MethodName.RefreshLabel)
		{
			return true;
		}
		return base.HasGodotClassMethod(in method);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool SetGodotClassPropertyValue(in godot_string_name name, in godot_variant value)
	{
		if (name == PropertyName._locKeyPrefix)
		{
			_locKeyPrefix = VariantUtils.ConvertTo<string>(in value);
			return true;
		}
		return base.SetGodotClassPropertyValue(in name, in value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool GetGodotClassPropertyValue(in godot_string_name name, out godot_variant value)
	{
		if (name == PropertyName._locKeyPrefix)
		{
			value = VariantUtils.CreateFrom(in _locKeyPrefix);
			return true;
		}
		return base.GetGodotClassPropertyValue(in name, out value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<PropertyInfo> GetGodotPropertyList()
	{
		return new List<PropertyInfo>
		{
			new PropertyInfo(Variant.Type.String, PropertyName._locKeyPrefix, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void SaveGodotObjectData(GodotSerializationInfo info)
	{
		base.SaveGodotObjectData(info);
		info.AddProperty(PropertyName._locKeyPrefix, Variant.From(in _locKeyPrefix));
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void RestoreGodotObjectData(GodotSerializationInfo info)
	{
		base.RestoreGodotObjectData(info);
		if (info.TryGetProperty(PropertyName._locKeyPrefix, out var value))
		{
			_locKeyPrefix = value.As<string>();
		}
	}
}
