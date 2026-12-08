using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.addons.mega_text;

namespace SlayTheSpire2.LAN.Multiplayer.Components;

internal static class ConnectionStatusOverlay
{
	private const ulong HideAfterMsec = 1000uL;

	private static CanvasLayer? _layer;

	private static Label? _label;

	private static ulong _lastShownMsec;

	private static bool _subscribed;

	public static void Show(LocString text, ulong elapsedMsec)
	{
		if (!GodotObject.IsInstanceValid(_layer))
		{
			Create();
		}
		ulong num = elapsedMsec / 1000;
		string text2 = $"{text.GetFormattedText()} {num / 60}:{num % 60:00}";
		if (_label.Text != text2)
		{
			_label.Text = text2;
		}
		_layer.Visible = true;
		_lastShownMsec = Time.GetTicksMsec();
	}

	public static void Hide()
	{
		if (GodotObject.IsInstanceValid(_layer))
		{
			_layer.Visible = false;
		}
	}

	private static void Create()
	{
		SceneTree sceneTree = (SceneTree)Engine.GetMainLoop();
		_layer = new CanvasLayer
		{
			Layer = 100,
			Visible = false
		};
		PanelContainer panelContainer = new PanelContainer();
		panelContainer.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
		panelContainer.GrowHorizontal = Control.GrowDirection.Both;
		panelContainer.OffsetTop = 24f;
		panelContainer.MouseFilter = Control.MouseFilterEnum.Ignore;
		panelContainer.AddThemeStyleboxOverride("panel", new StyleBoxFlat
		{
			BgColor = new Color(Colors.Black, 0.7f),
			CornerRadiusTopLeft = 8,
			CornerRadiusTopRight = 8,
			CornerRadiusBottomLeft = 8,
			CornerRadiusBottomRight = 8,
			ContentMarginLeft = 24f,
			ContentMarginRight = 24f,
			ContentMarginTop = 10f,
			ContentMarginBottom = 10f
		});
		_label = new Label
		{
			HorizontalAlignment = HorizontalAlignment.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_label.AddThemeColorOverride("font_color", new Color(1f, 0.922f, 0.761f));
		_label.AddThemeFontOverride(ThemeConstants.Label.Font, GD.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres"));
		_label.AddThemeFontSizeOverride(ThemeConstants.Label.FontSize, 26);
		_label.ApplyLocaleFontSubstitution(FontType.Regular, ThemeConstants.Label.Font);
		panelContainer.AddChild(_label, forceReadableName: false, Node.InternalMode.Disabled);
		_layer.AddChild(panelContainer, forceReadableName: false, Node.InternalMode.Disabled);
		sceneTree.Root.CallDeferred(Node.MethodName.AddChild, _layer);
		if (!_subscribed)
		{
			sceneTree.ProcessFrame += HideWhenStale;
			_subscribed = true;
		}
	}

	private static void HideWhenStale()
	{
		if (GodotObject.IsInstanceValid(_layer) && _layer.Visible && Time.GetTicksMsec() - _lastShownMsec > 1000)
		{
			_layer.Visible = false;
		}
	}
}
