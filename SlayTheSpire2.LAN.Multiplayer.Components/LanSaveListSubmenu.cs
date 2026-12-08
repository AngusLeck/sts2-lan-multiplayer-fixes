using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.addons.mega_text;
using SlayTheSpire2.LAN.Multiplayer.Helpers;
using SlayTheSpire2.LAN.Multiplayer.Models;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal class LanSaveListSubmenu : NSubmenu
{
	public new class MethodName : NSubmenu.MethodName
	{
		public static readonly StringName Create = "Create";

		public new static readonly StringName _Ready = "_Ready";

		public new static readonly StringName OnSubmenuOpened = "OnSubmenuOpened";

		public static readonly StringName Refresh = "Refresh";

		public static readonly StringName CreateButton = "CreateButton";

		public static readonly StringName Escape = "Escape";
	}

	public new class PropertyName : NSubmenu.PropertyName
	{
		public new static readonly StringName InitialFocusedControl = "InitialFocusedControl";

		public static readonly StringName _loadingOverlay = "_loadingOverlay";

		public static readonly StringName _emptyLabel = "_emptyLabel";

		public static readonly StringName _rows = "_rows";

		public static readonly StringName _firstButton = "_firstButton";

		public static readonly StringName _busy = "_busy";
	}

	public new class SignalName : NSubmenu.SignalName
	{
	}

	private static readonly string ScenePath = SceneHelper.GetScenePath("screens/join_friend_submenu");

	private const int RowHeight = 104;

	private Control _loadingOverlay;

	private MegaLabel _emptyLabel;

	private VBoxContainer _rows;

	private Control? _firstButton;

	private bool _busy;

	protected override Control? InitialFocusedControl => _firstButton;

	public static LanSaveListSubmenu? Create()
	{
		if (TestMode.IsOn)
		{
			return null;
		}
		NJoinFriendScreen sceneRoot = PreloadManager.Cache.GetScene(ScenePath).Instantiate<NJoinFriendScreen>(PackedScene.GenEditState.Disabled);
		LanSaveListSubmenu lanSaveListSubmenu = new LanSaveListSubmenu();
		lanSaveListSubmenu.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize);
		SceneAdoptionHelper.Adopt(sceneRoot, lanSaveListSubmenu);
		return lanSaveListSubmenu;
	}

	public override void _Ready()
	{
		ConnectSignals();
		_loadingOverlay = GetNode<Control>("%LoadingOverlay");
		GetNode<MegaLabel>("TitleLabel").SetTextAutoSize(new LocString("main_menu_ui", "SlayTheSpire2.LAN.Multiplayer.SAVES_TITLE").GetFormattedText());
		GetNode<Control>("%RefreshButton").Visible = false;
		GetNode<Control>("%LoadingIndicator").Visible = false;
		GetNode<Control>("%ButtonContainer").Visible = false;
		_emptyLabel = GetNode<MegaLabel>("%NoFriendsText");
		_emptyLabel.SetTextAutoSize(new LocString("main_menu_ui", "SlayTheSpire2.LAN.Multiplayer.NO_SAVES").GetFormattedText());
		_emptyLabel.Visible = false;
		ScrollContainer scrollContainer = new ScrollContainer
		{
			Name = "SaveScroll",
			HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
			FollowFocus = true,
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			SizeFlagsVertical = SizeFlags.ExpandFill
		};
		_rows = new VBoxContainer
		{
			Name = "SaveRows",
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		_rows.AddThemeConstantOverride("separation", 8);
		scrollContainer.AddChildSafely(_rows);
		GetNode("Panel/MarginContainer").AddChildSafely(scrollContainer);
	}

	public override void OnSubmenuOpened()
	{
		base.OnSubmenuOpened();
		_busy = false;
		Refresh();
	}

	private void Refresh()
	{
		foreach (Node child in _rows.GetChildren())
		{
			child.QueueFreeSafely();
		}
		_firstButton = null;
		List<LanRunSaveManagerService.SaveInfo> list = LanRunSaveManagerService.Instance.ListSaves();
		_emptyLabel.Visible = list.Count == 0;
		foreach (LanRunSaveManagerService.SaveInfo item in list)
		{
			_rows.AddChildSafely(CreateRow(item));
		}
		Callable.From(() =>
		{
			_firstButton?.TryGrabFocus();
		}).CallDeferred();
	}

	private Control CreateRow(LanRunSaveManagerService.SaveInfo save)
	{
		HBoxContainer hBoxContainer = new HBoxContainer();
		hBoxContainer.CustomMinimumSize = new Vector2(0f, 104f);
		hBoxContainer.AddThemeConstantOverride("separation", 12);
		NJoinFriendButton nJoinFriendButton = CreateButton(DescribeSave(save), new Vector2(560f, 104f));
		nJoinFriendButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		nJoinFriendButton.Connect(NClickableControl.SignalName.Released, Callable.From((NButton _) =>
		{
			Load(save);
		}));
		hBoxContainer.AddChildSafely(nJoinFriendButton);
		if (_firstButton == null)
		{
			_firstButton = nJoinFriendButton;
		}
		NJoinFriendButton nJoinFriendButton2 = CreateButton("[center]" + new LocString("main_menu_ui", "SlayTheSpire2.LAN.Multiplayer.DELETE").GetFormattedText() + "[/center]", new Vector2(200f, 104f));
		nJoinFriendButton2.Connect(NClickableControl.SignalName.Released, Callable.From((NButton _) =>
		{
			TaskHelper.RunSafely(Delete(save));
		}));
		hBoxContainer.AddChildSafely(nJoinFriendButton2);
		return hBoxContainer;
	}

	private static NJoinFriendButton CreateButton(string text, Vector2 minimumSize)
	{
		NJoinFriendButton button = NJoinFriendButton.Create(0uL);
		button.CustomMinimumSize = minimumSize;
		button.Ready += () =>
		{
			button.GetNode<MegaRichTextLabel>("%Text").Text = text;
			NinePatchRect node = button.GetNode<NinePatchRect>("Image");
			if (minimumSize.X < (float)(node.PatchMarginLeft + node.PatchMarginRight))
			{
				int patchMarginRight = (node.PatchMarginLeft = (int)(minimumSize.X / 2f) - 8);
				node.PatchMarginRight = patchMarginRight;
			}
		};
		return button;
	}

	private static string DescribeSave(LanRunSaveManagerService.SaveInfo save)
	{
		SerializableRun run = save.Run;
		if (run != null)
		{
			string text = string.Join(", ", run.Players.Select((SerializablePlayer player) =>
			{
				try
				{
					ModelId characterId = player.CharacterId;
					return ((object)characterId != null) ? ModelDb.GetById<CharacterModel>(characterId).Title.GetFormattedText() : "?";
				}
				catch (Exception)
				{
					return player.CharacterId?.ToString() ?? "?";
				}
			}));
			string text2;
			if (run.DailyTime.HasValue)
			{
				text2 = "DAILY_MP";
			}
			else
			{
				string text3 = ((!run.IsCustomGame) ? (run.GameMode switch
				{
					GameMode.Blitz => "BLITZ_MP", 
					GameMode.Dread => "DREAD_MP", 
					_ => "STANDARD_MP", 
				}) : "CUSTOM_MP");
				text2 = text3;
			}
			string text4 = text2;
			string formattedText = new LocString("main_menu_ui", text4 + ".title").GetFormattedText();
			LocString locString = new LocString("main_menu_ui", "MULTIPLAYER_LOAD_MENU.ACT");
			locString.Add("act", run.CurrentActIndex + 1);
			LocString locString2 = new LocString("main_menu_ui", "MULTIPLAYER_LOAD_MENU.FLOOR");
			locString2.Add("floor", run.VisitedMapCoords.Count);
			LocString locString3 = new LocString("main_menu_ui", "DAILY_RUN_MENU.ASCENSION");
			locString3.Add("ascension", run.Ascension);
			string value = DateTimeOffset.FromUnixTimeSeconds(run.SaveTime).ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
			return $"[center][font_size=30]{Escape(text)}  ·  {formattedText}[/font_size]\n[font_size=24]{locString.GetFormattedText()}  ·  {locString2.GetFormattedText()}  ·  {locString3.GetFormattedText()}  ·  {value}[/font_size][/center]";
		}
		return $"[center][font_size=28]{save.Slot}\n({save.Status})[/font_size][/center]";
	}

	private static string Escape(string text)
	{
		return text.Replace("[", "[lb]");
	}

	private void Load(LanRunSaveManagerService.SaveInfo save)
	{
		if (!_busy)
		{
			SettingsModel settingsModel = SettingsService.Instance.SettingsModel;
			if (!LanHostHelper.StartLoad(save.Slot, _loadingOverlay, _stack, settingsModel.HostPort, settingsModel.HostMaxPlayers))
			{
				Refresh();
			}
		}
	}

	private async Task Delete(LanRunSaveManagerService.SaveInfo save)
	{
		if (_busy)
		{
			return;
		}
		_busy = true;
		try
		{
			if (await LanHostHelper.TryAbandonLanRun(save.Slot))
			{
				Refresh();
			}
		}
		finally
		{
			_busy = false;
		}
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<MethodInfo> GetGodotMethodList()
	{
		return new List<MethodInfo>(6)
		{
			new MethodInfo(MethodName.Create, new PropertyInfo(Variant.Type.Object, "", PropertyHint.None, "", PropertyUsageFlags.Default, new StringName("Control"), exported: false), MethodFlags.Normal | MethodFlags.Static, null, null),
			new MethodInfo(MethodName._Ready, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.OnSubmenuOpened, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.Refresh, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.CreateButton, new PropertyInfo(Variant.Type.Object, "", PropertyHint.None, "", PropertyUsageFlags.Default, new StringName("Control"), exported: false), MethodFlags.Normal | MethodFlags.Static, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.String, "text", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
				new PropertyInfo(Variant.Type.Vector2, "minimumSize", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null),
			new MethodInfo(MethodName.Escape, new PropertyInfo(Variant.Type.String, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal | MethodFlags.Static, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.String, "text", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.Create && args.Count == 0)
		{
			ret = VariantUtils.CreateFrom<LanSaveListSubmenu>(Create());
			return true;
		}
		if (method == MethodName._Ready && args.Count == 0)
		{
			_Ready();
			ret = default;
			return true;
		}
		if (method == MethodName.OnSubmenuOpened && args.Count == 0)
		{
			OnSubmenuOpened();
			ret = default;
			return true;
		}
		if (method == MethodName.Refresh && args.Count == 0)
		{
			Refresh();
			ret = default;
			return true;
		}
		if (method == MethodName.CreateButton && args.Count == 2)
		{
			ret = VariantUtils.CreateFrom<NJoinFriendButton>(CreateButton(VariantUtils.ConvertTo<string>(in args[0]), VariantUtils.ConvertTo<Vector2>(in args[1])));
			return true;
		}
		if (method == MethodName.Escape && args.Count == 1)
		{
			ret = VariantUtils.CreateFrom<string>(Escape(VariantUtils.ConvertTo<string>(in args[0])));
			return true;
		}
		return base.InvokeGodotClassMethod(in method, args, out ret);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static bool InvokeGodotClassStaticMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.Create && args.Count == 0)
		{
			ret = VariantUtils.CreateFrom<LanSaveListSubmenu>(Create());
			return true;
		}
		if (method == MethodName.CreateButton && args.Count == 2)
		{
			ret = VariantUtils.CreateFrom<NJoinFriendButton>(CreateButton(VariantUtils.ConvertTo<string>(in args[0]), VariantUtils.ConvertTo<Vector2>(in args[1])));
			return true;
		}
		if (method == MethodName.Escape && args.Count == 1)
		{
			ret = VariantUtils.CreateFrom<string>(Escape(VariantUtils.ConvertTo<string>(in args[0])));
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
		if (method == MethodName.OnSubmenuOpened)
		{
			return true;
		}
		if (method == MethodName.Refresh)
		{
			return true;
		}
		if (method == MethodName.CreateButton)
		{
			return true;
		}
		if (method == MethodName.Escape)
		{
			return true;
		}
		return base.HasGodotClassMethod(in method);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool SetGodotClassPropertyValue(in godot_string_name name, in godot_variant value)
	{
		if (name == PropertyName._loadingOverlay)
		{
			_loadingOverlay = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._emptyLabel)
		{
			_emptyLabel = VariantUtils.ConvertTo<MegaLabel>(in value);
			return true;
		}
		if (name == PropertyName._rows)
		{
			_rows = VariantUtils.ConvertTo<VBoxContainer>(in value);
			return true;
		}
		if (name == PropertyName._firstButton)
		{
			_firstButton = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._busy)
		{
			_busy = VariantUtils.ConvertTo<bool>(in value);
			return true;
		}
		return base.SetGodotClassPropertyValue(in name, in value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool GetGodotClassPropertyValue(in godot_string_name name, out godot_variant value)
	{
		if (name == PropertyName.InitialFocusedControl)
		{
			value = VariantUtils.CreateFrom<Control>(InitialFocusedControl);
			return true;
		}
		if (name == PropertyName._loadingOverlay)
		{
			value = VariantUtils.CreateFrom(in _loadingOverlay);
			return true;
		}
		if (name == PropertyName._emptyLabel)
		{
			value = VariantUtils.CreateFrom(in _emptyLabel);
			return true;
		}
		if (name == PropertyName._rows)
		{
			value = VariantUtils.CreateFrom(in _rows);
			return true;
		}
		if (name == PropertyName._firstButton)
		{
			value = VariantUtils.CreateFrom(in _firstButton);
			return true;
		}
		if (name == PropertyName._busy)
		{
			value = VariantUtils.CreateFrom(in _busy);
			return true;
		}
		return base.GetGodotClassPropertyValue(in name, out value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<PropertyInfo> GetGodotPropertyList()
	{
		return new List<PropertyInfo>
		{
			new PropertyInfo(Variant.Type.Object, PropertyName._loadingOverlay, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._emptyLabel, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._rows, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._firstButton, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Bool, PropertyName._busy, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName.InitialFocusedControl, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void SaveGodotObjectData(GodotSerializationInfo info)
	{
		base.SaveGodotObjectData(info);
		info.AddProperty(PropertyName._loadingOverlay, Variant.From(in _loadingOverlay));
		info.AddProperty(PropertyName._emptyLabel, Variant.From(in _emptyLabel));
		info.AddProperty(PropertyName._rows, Variant.From(in _rows));
		info.AddProperty(PropertyName._firstButton, Variant.From(in _firstButton));
		info.AddProperty(PropertyName._busy, Variant.From(in _busy));
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void RestoreGodotObjectData(GodotSerializationInfo info)
	{
		base.RestoreGodotObjectData(info);
		if (info.TryGetProperty(PropertyName._loadingOverlay, out var value))
		{
			_loadingOverlay = value.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._emptyLabel, out var value2))
		{
			_emptyLabel = value2.As<MegaLabel>();
		}
		if (info.TryGetProperty(PropertyName._rows, out var value3))
		{
			_rows = value3.As<VBoxContainer>();
		}
		if (info.TryGetProperty(PropertyName._firstButton, out var value4))
		{
			_firstButton = value4.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._busy, out var value5))
		{
			_busy = value5.As<bool>();
		}
	}
}
