using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Godot.Bridge;
using Godot.NativeInterop;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using SlayTheSpire2.LAN.Multiplayer.Services;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal class IPAddressInfoPanel : Control
{
	public new class MethodName : Control.MethodName
	{
		public static readonly StringName Create = "Create";

		public static readonly StringName AddAddressElement = "AddAddressElement";

		public static readonly StringName AddAddressContainer = "AddAddressContainer";

		public new static readonly StringName _Ready = "_Ready";

		public static readonly StringName UpdateController = "UpdateController";

		public static readonly StringName Initialize = "Initialize";

		public static readonly StringName OnMouseEntered = "OnMouseEntered";

		public static readonly StringName OnMouseExited = "OnMouseExited";

		public static readonly StringName ShowBox = "ShowBox";

		public static readonly StringName HideBox = "HideBox";

		public new static readonly StringName _ExitTree = "_ExitTree";
	}

	public new class PropertyName : Control.PropertyName
	{
		public static readonly StringName _content = "_content";

		public static readonly StringName _menu = "_menu";

		public static readonly StringName _box = "_box";

		public static readonly StringName _loading = "_loading";

		public static readonly StringName _copiedLabel = "_copiedLabel";

		public static readonly StringName _ipAddress = "_ipAddress";

		public static readonly StringName _ipAddressTitleLabel = "_ipAddressTitleLabel";

		public static readonly StringName _ipAddressLabel = "_ipAddressLabel";

		public static readonly StringName _ipv6Address = "_ipv6Address";

		public static readonly StringName _ipv6AddressTitleLabel = "_ipv6AddressTitleLabel";

		public static readonly StringName _ipv6AddressLabel = "_ipv6AddressLabel";

		public static readonly StringName _localIPAddress = "_localIPAddress";

		public static readonly StringName _localIPAddressTitleLabel = "_localIPAddressTitleLabel";

		public static readonly StringName _localIPAddressContainer = "_localIPAddressContainer";
	}

	public new class SignalName : Control.SignalName
	{
	}

	private Control? _content;

	private Control? _menu;

	private Control? _box;

	private Control? _loading;

	private CopiedLabel? _copiedLabel;

	private Control? _ipAddress;

	private IPAddressLabel? _ipAddressTitleLabel;

	private IPAddressLabel? _ipAddressLabel;

	private Control? _ipv6Address;

	private IPAddressLabel? _ipv6AddressTitleLabel;

	private IPAddressLabel? _ipv6AddressLabel;

	private Control? _localIPAddress;

	private IPAddressLabel? _localIPAddressTitleLabel;

	private Control? _localIPAddressContainer;

	private CancellationTokenSource? _cancellationTokenSource;

	private static readonly System.Net.Http.HttpClient HttpClient = new System.Net.Http.HttpClient();

	public static IPAddressInfoPanel Create()
	{
		IPAddressInfoPanel iPAddressInfoPanel = new IPAddressInfoPanel();
		iPAddressInfoPanel.MouseFilter = MouseFilterEnum.Ignore;
		iPAddressInfoPanel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize);
		VBoxContainer vBoxContainer = new VBoxContainer
		{
			Name = "Content",
			MouseFilter = MouseFilterEnum.Stop
		};
		iPAddressInfoPanel.AddChildSafely(vBoxContainer);
		Control control = new Control
		{
			Name = "Menu",
			CustomMinimumSize = new Vector2(300f, 24f),
			MouseFilter = MouseFilterEnum.Pass
		};
		vBoxContainer.AddChildSafely(control);
		NinePatchRect ninePatchRect = new NinePatchRect
		{
			Name = "Background",
			MouseFilter = MouseFilterEnum.Ignore,
			Texture = GD.Load<CompressedTexture2D>("res://images/ui/tiny_nine_patch.png"),
			PatchMarginLeft = 12,
			PatchMarginTop = 12,
			PatchMarginRight = 12,
			PatchMarginBottom = 12,
			Modulate = new Color(Colors.Black, 0.471f)
		};
		control.AddChildSafely(ninePatchRect);
		ninePatchRect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize);
		TextureRect textureRect = new TextureRect
		{
			Name = "Icon",
			MouseFilter = MouseFilterEnum.Ignore
		};
		Image image = new Image();
		image.LoadSvgFromString("<svg xmlns=\"http://www.w3.org/2000/svg\" height=\"24px\" viewBox=\"0 -960 960 960\" width=\"24px\" fill=\"#FFFFFF\"><path d=\"M120-240v-80h720v80H120Zm0-200v-80h720v80H120Zm0-200v-80h720v80H120Z\"/></svg>");
		textureRect.Texture = ImageTexture.CreateFromImage(image);
		control.AddChildSafely(textureRect);
		textureRect.SetAnchorsPreset(LayoutPreset.Center);
		textureRect.OffsetLeft = -12f;
		textureRect.OffsetTop = -12f;
		textureRect.OffsetRight = 12f;
		textureRect.OffsetBottom = 12f;
		PanelContainer panelContainer = new PanelContainer
		{
			Name = "Box",
			MouseFilter = MouseFilterEnum.Ignore,
			Modulate = new Color(Colors.White, 0f)
		};
		panelContainer.AddThemeStyleboxOverride(stylebox: new StyleBoxTexture
		{
			Texture = GD.Load<CompressedTexture2D>("res://images/ui/tiny_nine_patch.png"),
			TextureMarginLeft = 12f,
			TextureMarginTop = 12f,
			TextureMarginRight = 12f,
			TextureMarginBottom = 12f,
			ContentMarginLeft = 12f,
			ContentMarginTop = 12f,
			ContentMarginRight = 12f,
			ContentMarginBottom = 12f,
			ModulateColor = new Color(Colors.Black, 0.471f)
		}, name: "panel");
		vBoxContainer.AddChildSafely(panelContainer);
		VBoxContainer vBoxContainer2 = new VBoxContainer
		{
			Name = "Container",
			MouseFilter = MouseFilterEnum.Ignore,
			Alignment = BoxContainer.AlignmentMode.Center
		};
		vBoxContainer2.AddThemeConstantOverride("separation", 8);
		panelContainer.AddChildSafely(vBoxContainer2);
		vBoxContainer2.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize);
		Control control2 = new Control
		{
			Name = "Loading",
			CustomMinimumSize = new Vector2(64f, 64f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		vBoxContainer2.AddChildSafely(control2);
		LoadingIcon loadingIcon = new LoadingIcon
		{
			MouseFilter = MouseFilterEnum.Ignore
		};
		control2.AddChildSafely(loadingIcon);
		loadingIcon.SetAnchorsPreset(LayoutPreset.Center);
		loadingIcon.OffsetLeft = -32f;
		loadingIcon.OffsetTop = -32f;
		loadingIcon.OffsetRight = 32f;
		loadingIcon.OffsetBottom = 32f;
		AddAddressElement(vBoxContainer2, "IPAddress", "SlayTheSpire2.LAN.Multiplayer.IP_ADDRESS_TITLE", isTrim: false);
		AddAddressElement(vBoxContainer2, "IPV6IPAddress", "SlayTheSpire2.LAN.Multiplayer.IPV6_ADDRESS_TITLE", isTrim: true);
		AddAddressContainer(vBoxContainer2, "LocalIPAddress", "SlayTheSpire2.LAN.Multiplayer.LOCAL_IP_ADDRESS_TITLE");
		vBoxContainer.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop, LayoutPresetMode.Minsize);
		CopiedLabel child = new CopiedLabel
		{
			Name = "CopiedLabel",
			MouseFilter = MouseFilterEnum.Ignore
		};
		iPAddressInfoPanel.AddChildSafely(child);
		return iPAddressInfoPanel;
	}

	private static void AddAddressElement(Node container, string name, string locKeyPrefix, bool isTrim)
	{
		HBoxContainer hBoxContainer = new HBoxContainer
		{
			Name = name,
			CustomMinimumSize = new Vector2(0f, 24f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		IPAddressLabel iPAddressLabel = new IPAddressLabel
		{
			Name = "TitleLabel",
			MouseFilter = MouseFilterEnum.Ignore
		};
		hBoxContainer.AddChildSafely(iPAddressLabel);
		iPAddressLabel.SetLocalization(locKeyPrefix);
		IPAddressLabel iPAddressLabel2 = new IPAddressLabel
		{
			Name = "Label",
			MouseFilter = MouseFilterEnum.Ignore
		};
		if (isTrim)
		{
			iPAddressLabel2.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			iPAddressLabel2.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
		}
		hBoxContainer.AddChildSafely(iPAddressLabel2);
		container.AddChildSafely(hBoxContainer);
	}

	private static void AddAddressContainer(Node container, string name, string locKeyPrefix)
	{
		VBoxContainer vBoxContainer = new VBoxContainer
		{
			Name = name,
			CustomMinimumSize = new Vector2(0f, 24f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		IPAddressLabel iPAddressLabel = new IPAddressLabel
		{
			Name = "TitleLabel",
			HorizontalAlignment = HorizontalAlignment.Center
		};
		vBoxContainer.AddChildSafely(iPAddressLabel);
		iPAddressLabel.SetLocalization(locKeyPrefix);
		VBoxContainer child = new VBoxContainer
		{
			Name = "Container",
			MouseFilter = MouseFilterEnum.Ignore,
			Alignment = BoxContainer.AlignmentMode.Center
		};
		vBoxContainer.AddChildSafely(child);
		container.AddChildSafely(vBoxContainer);
	}

	public override void _Ready()
	{
		_content = GetNode<Control>("Content");
		_menu = GetNode<Control>("Content/Menu");
		_box = GetNode<Control>("Content/Box");
		_loading = GetNode<Control>("Content/Box/Container/Loading");
		_ipAddress = GetNode<Control>("Content/Box/Container/IPAddress");
		_ipAddressTitleLabel = _ipAddress.GetNode<IPAddressLabel>("TitleLabel");
		_ipAddressLabel = _ipAddress.GetNode<IPAddressLabel>("Label");
		_copiedLabel = GetNode<CopiedLabel>("CopiedLabel");
		_ipAddress.GuiInput += (InputEvent inputEvent) =>
		{
			if (inputEvent is InputEventMouseButton inputEventMouseButton && inputEventMouseButton.ButtonIndex == MouseButton.Left && inputEventMouseButton.Pressed && !string.IsNullOrEmpty(_ipAddressLabel.Text))
			{
				DisplayServer.ClipboardSet(_ipAddressLabel.Text);
				_copiedLabel.Show(inputEventMouseButton.GlobalPosition);
			}
		};
		_ipv6Address = GetNode<Control>("Content/Box/Container/IPV6IPAddress");
		_ipv6AddressTitleLabel = _ipv6Address.GetNode<IPAddressLabel>("TitleLabel");
		_ipv6AddressLabel = _ipv6Address.GetNode<IPAddressLabel>("Label");
		_ipv6Address.GuiInput += (InputEvent inputEvent) =>
		{
			if (inputEvent is InputEventMouseButton inputEventMouseButton && inputEventMouseButton.ButtonIndex == MouseButton.Left && inputEventMouseButton.Pressed && !string.IsNullOrEmpty(_ipv6AddressLabel.Text))
			{
				DisplayServer.ClipboardSet(_ipv6AddressLabel.Text);
				_copiedLabel.Show(inputEventMouseButton.GlobalPosition);
			}
		};
		_localIPAddress = GetNode<Control>("Content/Box/Container/LocalIPAddress");
		_localIPAddressTitleLabel = _localIPAddress.GetNode<IPAddressLabel>("TitleLabel");
		_localIPAddressContainer = _localIPAddress.GetNode<Control>("Container");
		UpdateController();
		_menu.MouseEntered += OnMouseEntered;
		_content.MouseExited += OnMouseExited;
		NControllerManager.Instance?.Connect(NControllerManager.SignalName.MouseDetected, Callable.From(UpdateController));
		NControllerManager.Instance?.Connect(NControllerManager.SignalName.ControllerDetected, Callable.From(UpdateController));
		NInputManager.Instance?.Connect(NInputManager.SignalName.InputRebound, Callable.From(UpdateController));
	}

	private void UpdateController()
	{
		NControllerManager? instance = NControllerManager.Instance;
		if (instance != null && instance.IsUsingDirectionalNavigation)
		{
			ShowBox();
		}
	}

	public void Initialize()
	{
		_cancellationTokenSource?.Cancel();
		_cancellationTokenSource?.Dispose();
		_cancellationTokenSource = new CancellationTokenSource();
		TaskHelper.RunSafely(InitializeAsync(_cancellationTokenSource.Token));
	}

	private async Task InitializeAsync(CancellationToken cancellationToken)
	{
		if (_ipAddress == null || _localIPAddress == null || _ipv6Address == null || _loading == null || _content == null || _localIPAddressContainer == null)
		{
			Log.Error("IPAddressInfoPanel has null element");
			return;
		}
		_ipAddress.Visible = false;
		_localIPAddress.Visible = false;
		_ipv6Address.Visible = false;
		foreach (Node child in _localIPAddressContainer.GetChildren())
		{
			child.QueueFreeSafely();
		}
		_loading.Visible = true;
		_content.Size = _content.CustomMinimumSize;
		string ipAddress = string.Empty;
		ushort port = SettingsService.Instance.SettingsModel.HostPort;
		bool hasIPAddress = false;
		try
		{
			ipAddress = await HttpClient.GetStringAsync("https://api-ipv4.ip.sb/ip", cancellationToken);
			if (!string.IsNullOrEmpty(ipAddress))
			{
				_ipAddressLabel?.SetTextAutoSize($"{ipAddress.Replace("\n", string.Empty)}:{port}");
				hasIPAddress = true;
			}
		}
		catch (OperationCanceledException ex)
		{
			Log.Debug(ex.Message);
		}
		catch (Exception ex2)
		{
			Log.Warn(ex2.Message);
		}
		bool hasLocalIPAddress = false;
		foreach (string item in GetLocalIPAddress())
		{
			if (!(item != ipAddress))
			{
				continue;
			}
			IPAddressLabel ipAddressLabel = new IPAddressLabel
			{
				MouseFilter = MouseFilterEnum.Pass,
				HorizontalAlignment = HorizontalAlignment.Center
			};
			ipAddressLabel.SetTextAutoSize($"{item}:{port}");
			_localIPAddressContainer.AddChildSafely(ipAddressLabel);
			ipAddressLabel.GuiInput += (InputEvent inputEvent) =>
			{
				if (inputEvent is InputEventMouseButton inputEventMouseButton && inputEventMouseButton.ButtonIndex == MouseButton.Left && inputEventMouseButton.Pressed && !string.IsNullOrEmpty(ipAddressLabel.Text))
				{
					DisplayServer.ClipboardSet(ipAddressLabel.Text);
					_copiedLabel?.Show(inputEventMouseButton.GlobalPosition);
				}
			};
			hasLocalIPAddress = true;
		}
		bool hasIPV6Address = false;
		try
		{
			string text = await HttpClient.GetStringAsync("https://api-ipv6.ip.sb/ip", cancellationToken);
			_ipv6AddressLabel?.SetTextAutoSize($"[{text.Replace("\n", string.Empty)}]:{port}");
			hasIPV6Address = true;
		}
		catch (OperationCanceledException ex3)
		{
			Log.Debug(ex3.Message);
		}
		catch (Exception ex4)
		{
			Log.Warn(ex4.Message);
		}
		_loading.Visible = false;
		_ipAddress.Visible = hasIPAddress;
		_localIPAddress.Visible = hasLocalIPAddress;
		_ipv6Address.Visible = hasIPV6Address;
		_content.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop, LayoutPresetMode.Minsize);
	}

	private static IEnumerable<string> GetLocalIPAddress()
	{
		NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
		foreach (NetworkInterface networkInterface in allNetworkInterfaces)
		{
			if (networkInterface.OperationalStatus != OperationalStatus.Up || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback || networkInterface.Name.Contains("vEthernet"))
			{
				continue;
			}
			foreach (UnicastIPAddressInformation unicastAddress in networkInterface.GetIPProperties().UnicastAddresses)
			{
				if (unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork)
				{
					yield return unicastAddress.Address.ToString();
				}
			}
		}
	}

	private void OnMouseEntered()
	{
		NControllerManager? instance = NControllerManager.Instance;
		if (instance == null || !instance.IsUsingDirectionalNavigation)
		{
			ShowBox();
		}
	}

	private void OnMouseExited()
	{
		NControllerManager? instance = NControllerManager.Instance;
		if (instance == null || !instance.IsUsingDirectionalNavigation)
		{
			HideBox();
		}
	}

	private void ShowBox()
	{
		if (_box != null && _ipAddress != null && _localIPAddress != null && _ipv6Address != null)
		{
			_box.Modulate = new Color(Colors.White);
			_ipAddress.MouseFilter = MouseFilterEnum.Pass;
			_localIPAddress.MouseFilter = MouseFilterEnum.Pass;
			_ipv6Address.MouseFilter = MouseFilterEnum.Pass;
		}
	}

	private void HideBox()
	{
		if (_box != null && _ipAddress != null && _localIPAddress != null && _ipv6Address != null)
		{
			_box.Modulate = new Color(Colors.White, 0f);
			_ipAddress.MouseFilter = MouseFilterEnum.Ignore;
			_localIPAddress.MouseFilter = MouseFilterEnum.Ignore;
			_ipv6Address.MouseFilter = MouseFilterEnum.Ignore;
		}
	}

	public override void _ExitTree()
	{
		_cancellationTokenSource?.Cancel();
		_cancellationTokenSource?.Dispose();
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<MethodInfo> GetGodotMethodList()
	{
		return new List<MethodInfo>(11)
		{
			new MethodInfo(MethodName.Create, new PropertyInfo(Variant.Type.Object, "", PropertyHint.None, "", PropertyUsageFlags.Default, new StringName("Control"), exported: false), MethodFlags.Normal | MethodFlags.Static, null, null),
			new MethodInfo(MethodName.AddAddressElement, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal | MethodFlags.Static, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.Object, "container", PropertyHint.None, "", PropertyUsageFlags.Default, new StringName("Node"), exported: false),
				new PropertyInfo(Variant.Type.String, "name", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
				new PropertyInfo(Variant.Type.String, "locKeyPrefix", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
				new PropertyInfo(Variant.Type.Bool, "isTrim", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null),
			new MethodInfo(MethodName.AddAddressContainer, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal | MethodFlags.Static, new List<PropertyInfo>
			{
				new PropertyInfo(Variant.Type.Object, "container", PropertyHint.None, "", PropertyUsageFlags.Default, new StringName("Node"), exported: false),
				new PropertyInfo(Variant.Type.String, "name", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false),
				new PropertyInfo(Variant.Type.String, "locKeyPrefix", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false)
			}, null),
			new MethodInfo(MethodName._Ready, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.UpdateController, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.Initialize, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.OnMouseEntered, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.OnMouseExited, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.ShowBox, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName.HideBox, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null),
			new MethodInfo(MethodName._ExitTree, new PropertyInfo(Variant.Type.Nil, "", PropertyHint.None, "", PropertyUsageFlags.Default, exported: false), MethodFlags.Normal, null, null)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool InvokeGodotClassMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.Create && args.Count == 0)
		{
			ret = VariantUtils.CreateFrom<IPAddressInfoPanel>(Create());
			return true;
		}
		if (method == MethodName.AddAddressElement && args.Count == 4)
		{
			AddAddressElement(VariantUtils.ConvertTo<Node>(in args[0]), VariantUtils.ConvertTo<string>(in args[1]), VariantUtils.ConvertTo<string>(in args[2]), VariantUtils.ConvertTo<bool>(in args[3]));
			ret = default;
			return true;
		}
		if (method == MethodName.AddAddressContainer && args.Count == 3)
		{
			AddAddressContainer(VariantUtils.ConvertTo<Node>(in args[0]), VariantUtils.ConvertTo<string>(in args[1]), VariantUtils.ConvertTo<string>(in args[2]));
			ret = default;
			return true;
		}
		if (method == MethodName._Ready && args.Count == 0)
		{
			_Ready();
			ret = default;
			return true;
		}
		if (method == MethodName.UpdateController && args.Count == 0)
		{
			UpdateController();
			ret = default;
			return true;
		}
		if (method == MethodName.Initialize && args.Count == 0)
		{
			Initialize();
			ret = default;
			return true;
		}
		if (method == MethodName.OnMouseEntered && args.Count == 0)
		{
			OnMouseEntered();
			ret = default;
			return true;
		}
		if (method == MethodName.OnMouseExited && args.Count == 0)
		{
			OnMouseExited();
			ret = default;
			return true;
		}
		if (method == MethodName.ShowBox && args.Count == 0)
		{
			ShowBox();
			ret = default;
			return true;
		}
		if (method == MethodName.HideBox && args.Count == 0)
		{
			HideBox();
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
	internal static bool InvokeGodotClassStaticMethod(in godot_string_name method, NativeVariantPtrArgs args, out godot_variant ret)
	{
		if (method == MethodName.Create && args.Count == 0)
		{
			ret = VariantUtils.CreateFrom<IPAddressInfoPanel>(Create());
			return true;
		}
		if (method == MethodName.AddAddressElement && args.Count == 4)
		{
			AddAddressElement(VariantUtils.ConvertTo<Node>(in args[0]), VariantUtils.ConvertTo<string>(in args[1]), VariantUtils.ConvertTo<string>(in args[2]), VariantUtils.ConvertTo<bool>(in args[3]));
			ret = default;
			return true;
		}
		if (method == MethodName.AddAddressContainer && args.Count == 3)
		{
			AddAddressContainer(VariantUtils.ConvertTo<Node>(in args[0]), VariantUtils.ConvertTo<string>(in args[1]), VariantUtils.ConvertTo<string>(in args[2]));
			ret = default;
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
		if (method == MethodName.AddAddressElement)
		{
			return true;
		}
		if (method == MethodName.AddAddressContainer)
		{
			return true;
		}
		if (method == MethodName._Ready)
		{
			return true;
		}
		if (method == MethodName.UpdateController)
		{
			return true;
		}
		if (method == MethodName.Initialize)
		{
			return true;
		}
		if (method == MethodName.OnMouseEntered)
		{
			return true;
		}
		if (method == MethodName.OnMouseExited)
		{
			return true;
		}
		if (method == MethodName.ShowBox)
		{
			return true;
		}
		if (method == MethodName.HideBox)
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
		if (name == PropertyName._content)
		{
			_content = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._menu)
		{
			_menu = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._box)
		{
			_box = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._loading)
		{
			_loading = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._copiedLabel)
		{
			_copiedLabel = VariantUtils.ConvertTo<CopiedLabel>(in value);
			return true;
		}
		if (name == PropertyName._ipAddress)
		{
			_ipAddress = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._ipAddressTitleLabel)
		{
			_ipAddressTitleLabel = VariantUtils.ConvertTo<IPAddressLabel>(in value);
			return true;
		}
		if (name == PropertyName._ipAddressLabel)
		{
			_ipAddressLabel = VariantUtils.ConvertTo<IPAddressLabel>(in value);
			return true;
		}
		if (name == PropertyName._ipv6Address)
		{
			_ipv6Address = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._ipv6AddressTitleLabel)
		{
			_ipv6AddressTitleLabel = VariantUtils.ConvertTo<IPAddressLabel>(in value);
			return true;
		}
		if (name == PropertyName._ipv6AddressLabel)
		{
			_ipv6AddressLabel = VariantUtils.ConvertTo<IPAddressLabel>(in value);
			return true;
		}
		if (name == PropertyName._localIPAddress)
		{
			_localIPAddress = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		if (name == PropertyName._localIPAddressTitleLabel)
		{
			_localIPAddressTitleLabel = VariantUtils.ConvertTo<IPAddressLabel>(in value);
			return true;
		}
		if (name == PropertyName._localIPAddressContainer)
		{
			_localIPAddressContainer = VariantUtils.ConvertTo<Control>(in value);
			return true;
		}
		return base.SetGodotClassPropertyValue(in name, in value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override bool GetGodotClassPropertyValue(in godot_string_name name, out godot_variant value)
	{
		if (name == PropertyName._content)
		{
			value = VariantUtils.CreateFrom(in _content);
			return true;
		}
		if (name == PropertyName._menu)
		{
			value = VariantUtils.CreateFrom(in _menu);
			return true;
		}
		if (name == PropertyName._box)
		{
			value = VariantUtils.CreateFrom(in _box);
			return true;
		}
		if (name == PropertyName._loading)
		{
			value = VariantUtils.CreateFrom(in _loading);
			return true;
		}
		if (name == PropertyName._copiedLabel)
		{
			value = VariantUtils.CreateFrom(in _copiedLabel);
			return true;
		}
		if (name == PropertyName._ipAddress)
		{
			value = VariantUtils.CreateFrom(in _ipAddress);
			return true;
		}
		if (name == PropertyName._ipAddressTitleLabel)
		{
			value = VariantUtils.CreateFrom(in _ipAddressTitleLabel);
			return true;
		}
		if (name == PropertyName._ipAddressLabel)
		{
			value = VariantUtils.CreateFrom(in _ipAddressLabel);
			return true;
		}
		if (name == PropertyName._ipv6Address)
		{
			value = VariantUtils.CreateFrom(in _ipv6Address);
			return true;
		}
		if (name == PropertyName._ipv6AddressTitleLabel)
		{
			value = VariantUtils.CreateFrom(in _ipv6AddressTitleLabel);
			return true;
		}
		if (name == PropertyName._ipv6AddressLabel)
		{
			value = VariantUtils.CreateFrom(in _ipv6AddressLabel);
			return true;
		}
		if (name == PropertyName._localIPAddress)
		{
			value = VariantUtils.CreateFrom(in _localIPAddress);
			return true;
		}
		if (name == PropertyName._localIPAddressTitleLabel)
		{
			value = VariantUtils.CreateFrom(in _localIPAddressTitleLabel);
			return true;
		}
		if (name == PropertyName._localIPAddressContainer)
		{
			value = VariantUtils.CreateFrom(in _localIPAddressContainer);
			return true;
		}
		return base.GetGodotClassPropertyValue(in name, out value);
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	internal static List<PropertyInfo> GetGodotPropertyList()
	{
		return new List<PropertyInfo>
		{
			new PropertyInfo(Variant.Type.Object, PropertyName._content, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._menu, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._box, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._loading, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._copiedLabel, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._ipAddress, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._ipAddressTitleLabel, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._ipAddressLabel, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._ipv6Address, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._ipv6AddressTitleLabel, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._ipv6AddressLabel, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._localIPAddress, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._localIPAddressTitleLabel, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false),
			new PropertyInfo(Variant.Type.Object, PropertyName._localIPAddressContainer, PropertyHint.None, "", PropertyUsageFlags.ScriptVariable, exported: false)
		};
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void SaveGodotObjectData(GodotSerializationInfo info)
	{
		base.SaveGodotObjectData(info);
		info.AddProperty(PropertyName._content, Variant.From(in _content));
		info.AddProperty(PropertyName._menu, Variant.From(in _menu));
		info.AddProperty(PropertyName._box, Variant.From(in _box));
		info.AddProperty(PropertyName._loading, Variant.From(in _loading));
		info.AddProperty(PropertyName._copiedLabel, Variant.From(in _copiedLabel));
		info.AddProperty(PropertyName._ipAddress, Variant.From(in _ipAddress));
		info.AddProperty(PropertyName._ipAddressTitleLabel, Variant.From(in _ipAddressTitleLabel));
		info.AddProperty(PropertyName._ipAddressLabel, Variant.From(in _ipAddressLabel));
		info.AddProperty(PropertyName._ipv6Address, Variant.From(in _ipv6Address));
		info.AddProperty(PropertyName._ipv6AddressTitleLabel, Variant.From(in _ipv6AddressTitleLabel));
		info.AddProperty(PropertyName._ipv6AddressLabel, Variant.From(in _ipv6AddressLabel));
		info.AddProperty(PropertyName._localIPAddress, Variant.From(in _localIPAddress));
		info.AddProperty(PropertyName._localIPAddressTitleLabel, Variant.From(in _localIPAddressTitleLabel));
		info.AddProperty(PropertyName._localIPAddressContainer, Variant.From(in _localIPAddressContainer));
	}

	[EditorBrowsable(EditorBrowsableState.Never)]
	protected override void RestoreGodotObjectData(GodotSerializationInfo info)
	{
		base.RestoreGodotObjectData(info);
		if (info.TryGetProperty(PropertyName._content, out var value))
		{
			_content = value.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._menu, out var value2))
		{
			_menu = value2.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._box, out var value3))
		{
			_box = value3.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._loading, out var value4))
		{
			_loading = value4.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._copiedLabel, out var value5))
		{
			_copiedLabel = value5.As<CopiedLabel>();
		}
		if (info.TryGetProperty(PropertyName._ipAddress, out var value6))
		{
			_ipAddress = value6.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._ipAddressTitleLabel, out var value7))
		{
			_ipAddressTitleLabel = value7.As<IPAddressLabel>();
		}
		if (info.TryGetProperty(PropertyName._ipAddressLabel, out var value8))
		{
			_ipAddressLabel = value8.As<IPAddressLabel>();
		}
		if (info.TryGetProperty(PropertyName._ipv6Address, out var value9))
		{
			_ipv6Address = value9.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._ipv6AddressTitleLabel, out var value10))
		{
			_ipv6AddressTitleLabel = value10.As<IPAddressLabel>();
		}
		if (info.TryGetProperty(PropertyName._ipv6AddressLabel, out var value11))
		{
			_ipv6AddressLabel = value11.As<IPAddressLabel>();
		}
		if (info.TryGetProperty(PropertyName._localIPAddress, out var value12))
		{
			_localIPAddress = value12.As<Control>();
		}
		if (info.TryGetProperty(PropertyName._localIPAddressTitleLabel, out var value13))
		{
			_localIPAddressTitleLabel = value13.As<IPAddressLabel>();
		}
		if (info.TryGetProperty(PropertyName._localIPAddressContainer, out var value14))
		{
			_localIPAddressContainer = value14.As<Control>();
		}
	}
}
