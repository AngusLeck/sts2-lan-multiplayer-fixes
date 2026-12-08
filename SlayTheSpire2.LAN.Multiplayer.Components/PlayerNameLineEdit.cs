using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal class PlayerNameLineEdit : NMegaLineEdit
{
	public new class MethodName : NMegaLineEdit.MethodName
	{
		public new static readonly StringName _Ready = "_Ready";

		public static readonly StringName OnTextChanged = "OnTextChanged";

		public static readonly StringName GetPlayerNameIsInvalid = "GetPlayerNameIsInvalid";
	}

	public new class PropertyName : NMegaLineEdit.PropertyName
	{
		public static readonly StringName IsInvalid = "IsInvalid";

		public static readonly StringName IsEmpty = "IsEmpty";
	}

	public new class SignalName : NMegaLineEdit.SignalName
	{
	}

	public bool IsInvalid => GetPlayerNameIsInvalid(Text);

	public bool IsEmpty => string.IsNullOrEmpty(Text);

	[GeneratedRegex("[\\x00-\\x1F\\x7F<>:\"/\\\\|?*\\x0B\\x0C\\x0D&;`#$%^+={}]")]
	[GeneratedCode("System.Text.RegularExpressions.Generator", "9.0.15.404")]
	private static Regex InvalidCharsRegex()
	{
		return _003CRegexGenerator_g_003EFB74ABF34D43A480D982A1FE0F0E46789689FA08E43A8DBD574DC1BB80E358413__InvalidCharsRegex_0.Instance;
	}

	public override void _Ready()
	{
		base._Ready();
		TextChanged += OnTextChanged;
	}

	private void OnTextChanged(string newText)
	{
		Modulate = Colors.White;
		if (!string.IsNullOrEmpty(newText) && GetPlayerNameIsInvalid(newText))
		{
			Modulate = Colors.Red;
		}
	}

	public static bool GetPlayerNameIsInvalid(string playerName)
	{
		if (!string.IsNullOrWhiteSpace(playerName) && !playerName.StartsWith(' '))
		{
			return InvalidCharsRegex().IsMatch(playerName);
		}
		return true;
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<MethodInfo> GetGodotMethodList()
	{
		return new List<MethodInfo>(3)
		{
			new MethodInfo(MethodName._Ready, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.OnTextChanged, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.String, "newText", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null),
			new MethodInfo(MethodName.GetPlayerNameIsInvalid, new PropertyInfo(Variant.Type.Bool, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal | MethodFlags.Static, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.String, "playerName", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null)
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
		if (method == MethodName.OnTextChanged && args.Count == 1)
		{
			OnTextChanged(VariantUtils.ConvertTo<string>(in args[0]));
			ret = default;
			return true;
		}
		if (method == MethodName.GetPlayerNameIsInvalid && args.Count == 1)
		{
			ret = VariantUtils.CreateFrom<bool>(GetPlayerNameIsInvalid(VariantUtils.ConvertTo<string>(in args[0])));
			return true;
		}
		return base.InvokeGodotClassMethod(in method, args, out ret);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static bool InvokeGodotClassStaticMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.GetPlayerNameIsInvalid && args.Count == 1)
		{
			ret = VariantUtils.CreateFrom<bool>(GetPlayerNameIsInvalid(VariantUtils.ConvertTo<string>(in args[0])));
			return true;
		}
		ret = default;
		return false;
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool HasGodotClassMethod(in godot_string_name method)
	{
		if (method == MethodName._Ready)
		{
			return true;
		}
		if (method == MethodName.OnTextChanged)
		{
			return true;
		}
		if (method == MethodName.GetPlayerNameIsInvalid)
		{
			return true;
		}
		return base.HasGodotClassMethod(in method);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool GetGodotClassPropertyValue(in godot_string_name name, out godot_variant value)
	{
		bool from;
		if (name == PropertyName.IsInvalid)
		{
			from = IsInvalid;
			value = VariantUtils.CreateFrom(in from);
			return true;
		}
		if (name == PropertyName.IsEmpty)
		{
			from = IsEmpty;
			value = VariantUtils.CreateFrom(in from);
			return true;
		}
		return base.GetGodotClassPropertyValue(in name, out value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<PropertyInfo> GetGodotPropertyList()
	{
		return new List<PropertyInfo>
		{
			new PropertyInfo(Variant.Type.Bool, PropertyName.IsInvalid, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Bool, PropertyName.IsEmpty, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false)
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
