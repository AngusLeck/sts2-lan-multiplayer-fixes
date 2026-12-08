using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal class AddressLineEdit : NMegaLineEdit
{
	public struct AddressInfo(bool isValid, string? address, ushort? port)
	{
		public bool IsValid = isValid;

		public string? Address = address;

		public ushort? Port = port;
	}

	public new class MethodName : NMegaLineEdit.MethodName
	{
		public new static readonly StringName _Ready = "_Ready";

		public static readonly StringName OnTextChanged = "OnTextChanged";
	}

	public new class PropertyName : NMegaLineEdit.PropertyName
	{
	}

	public new class SignalName : NMegaLineEdit.SignalName
	{
	}

	public override void _Ready()
	{
		base._Ready();
		TextChanged += OnTextChanged;
	}

	public AddressInfo GetAddressInfo()
	{
		if (!NetAddressHelper.TryParse(Text, out NetAddressHelper.ParsedAddress parsedAddress))
		{
			return default;
		}
		return new AddressInfo(isValid: true, parsedAddress.Host, parsedAddress.Port);
	}

	private void OnTextChanged(string newText)
	{
		Modulate = Colors.White;
		if (!GetAddressInfo().IsValid)
		{
			Modulate = Colors.Red;
		}
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<MethodInfo> GetGodotMethodList()
	{
		return new List<MethodInfo>(2)
		{
			new MethodInfo(MethodName._Ready, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.OnTextChanged, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.String, "newText", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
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
		return base.InvokeGodotClassMethod(in method, args, out ret);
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
