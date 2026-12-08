using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.addons.mega_text;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal class LanLobbyList : Node
{
	public new class MethodName : Node.MethodName
	{
		public new static readonly StringName _Process = "_Process";

		public new static readonly StringName _ExitTree = "_ExitTree";
	}

	public new class PropertyName : Node.PropertyName
	{
		public static readonly StringName _screen = "_screen";
	}

	public new class SignalName : Node.SignalName
	{
	}

	private static readonly AccessTools.FieldRef<NJoinFriendScreen, Control> RefButtonContainer = AccessTools.FieldRefAccess<NJoinFriendScreen, Control>("_buttonContainer");

	private static readonly AccessTools.FieldRef<NJoinFriendScreen, MegaLabel> RefNoFriendsLabel = AccessTools.FieldRefAccess<NJoinFriendScreen, MegaLabel>("_noFriendsLabel");

	private readonly Dictionary<string, NJoinFriendButton> _buttons = new Dictionary<string, NJoinFriendButton>();

	private NJoinFriendScreen _screen;

	private Action<LanDiscoveryService.FoundGame> _join;

	public static LanLobbyList Create(NJoinFriendScreen screen, Action<LanDiscoveryService.FoundGame> join)
	{
		return new LanLobbyList
		{
			Name = "LanLobbyList",
			_screen = screen,
			_join = join
		};
	}

	public override void _Process(double delta)
	{
		if (!_screen.IsVisibleInTree())
		{
			LanDiscoveryService.Instance.StopScanning();
			return;
		}
		Control control = RefButtonContainer(_screen);
		if (!GodotObject.IsInstanceValid(control))
		{
			return;
		}
		List<LanDiscoveryService.FoundGame> list = (from game in LanDiscoveryService.Instance.Scan()
			where !game.InRun
			orderby game.HostName, game.Address
			select game).ToList();
		HashSet<string> hashSet = list.Select(Key).ToHashSet();
		bool flag = false;
		foreach (var (text2, nJoinFriendButton2) in _buttons.ToList())
		{
			bool flag2 = !GodotObject.IsInstanceValid(nJoinFriendButton2) || nJoinFriendButton2.IsQueuedForDeletion();
			if (flag2 || !hashSet.Contains(text2))
			{
				if (!flag2)
				{
					nJoinFriendButton2.QueueFreeSafely();
				}
				_buttons.Remove(text2);
				flag = true;
			}
		}
		foreach (LanDiscoveryService.FoundGame item in list.Where((LanDiscoveryService.FoundGame game) => !_buttons.ContainsKey(Key(game))))
		{
			NJoinFriendButton nJoinFriendButton3 = CreateButton(item);
			control.AddChildSafely(nJoinFriendButton3);
			_buttons[Key(item)] = nJoinFriendButton3;
			flag = true;
		}
		if (flag)
		{
			int num = 0;
			foreach (LanDiscoveryService.FoundGame item2 in list)
			{
				NJoinFriendButton nJoinFriendButton4 = _buttons[Key(item2)];
				if (nJoinFriendButton4.GetParent() == control)
				{
					control.MoveChild(nJoinFriendButton4, num++);
				}
			}
			RefNoFriendsLabel(_screen).Visible = control.GetChildren().All((Node child) => child.IsQueuedForDeletion());
			ActiveScreenContext.Instance.Update();
		}
		LanRestartService.Instance.JoinRestartedGame(list, _join);
		LanRestartService.Instance.JoinRestartedSteamGame(_screen);
	}

	public override void _ExitTree()
	{
		LanDiscoveryService.Instance.StopScanning();
		base._ExitTree();
	}

	private NJoinFriendButton CreateButton(LanDiscoveryService.FoundGame game)
	{
		NJoinFriendButton button = NJoinFriendButton.Create(0uL);
		button.Ready += () =>
		{
			button.GetNode<MegaRichTextLabel>("%Text").Text = "[center]" + game.HostName.Replace("[", "[lb]") + "  [color=#8fd0ff]LAN[/color][/center]";
		};
		button.Connect(NClickableControl.SignalName.Released, Callable.From((NButton _) =>
		{
			_join(game);
		}));
		return button;
	}

	private static string Key(LanDiscoveryService.FoundGame game)
	{
		return $"{game.Address}:{game.Port} {game.HostName}";
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<MethodInfo> GetGodotMethodList()
	{
		return new List<MethodInfo>(2)
		{
			new MethodInfo(MethodName._Process, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.Float, "delta", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null),
			new MethodInfo(MethodName._ExitTree, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName._Process && args.Count == 1)
		{
			_Process(VariantUtils.ConvertTo<double>(in args[0]));
			ret = default;
			return true;
		}
		if (method == MethodName._ExitTree && args.Count == 0)
		{
			_ExitTree();
			ret = default;
			return true;
		}
		return base.InvokeGodotClassMethod(in method, args, out ret);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool HasGodotClassMethod(in godot_string_name method)
	{
		if (method == MethodName._Process)
		{
			return true;
		}
		if (method == MethodName._ExitTree)
		{
			return true;
		}
		return base.HasGodotClassMethod(in method);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool SetGodotClassPropertyValue(in godot_string_name name, in godot_variant value)
	{
		if (name == PropertyName._screen)
		{
			_screen = VariantUtils.ConvertTo<NJoinFriendScreen>(in value);
			return true;
		}
		return base.SetGodotClassPropertyValue(in name, in value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool GetGodotClassPropertyValue(in godot_string_name name, out godot_variant value)
	{
		if (name == PropertyName._screen)
		{
			value = VariantUtils.CreateFrom(in _screen);
			return true;
		}
		return base.GetGodotClassPropertyValue(in name, out value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<PropertyInfo> GetGodotPropertyList()
	{
		return new List<PropertyInfo>
		{
			new PropertyInfo(Variant.Type.Object, PropertyName._screen, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void SaveGodotObjectData(GodotSerializationInfo info)
	{
		base.SaveGodotObjectData(info);
		info.AddProperty(PropertyName._screen, Variant.From(in _screen));
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void RestoreGodotObjectData(GodotSerializationInfo info)
	{
		base.RestoreGodotObjectData(info);
		if (info.TryGetProperty(PropertyName._screen, out var value))
		{
			_screen = value.As<NJoinFriendScreen>();
		}
	}
}
