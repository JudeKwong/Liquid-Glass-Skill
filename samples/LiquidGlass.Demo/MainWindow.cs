using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace LiquidGlass.Demo;

/// <summary>
/// 一整块液态玻璃面板（窗口本身就是玻璃），右侧是实时参数面板。
/// 按住左侧的拖动条移动窗口，右键退出。
/// </summary>
public sealed class MainWindow : Window
{
    private readonly LiquidGlassLayer _glass = new();
    private readonly GlassMaterial _material = GlassMaterial.Liquid();
    private readonly TextBlock _status = new();
    private readonly StackPanel _sliders = new();
    private readonly Dictionary<string, RadioButton> _modeButtons = new(StringComparer.OrdinalIgnoreCase);
    private string _mode = GlassMode.LiquidPreset;

    public MainWindow()
    {
        Title = "LiquidGlass 示例";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Width = 780;
        Height = 360;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI");
        Foreground = Brushes.White;

        _glass.Material = _material.Clone();
        _glass.CornerRadius = 40;
        _glass.IsActive = false;

        var root = new Grid();
        root.Children.Add(_glass);
        root.Children.Add(BuildContent());
        Content = root;

        Loaded += OnLoaded;
        Closed += OnClosed;
        MouseRightButtonUp += (_, _) => Close();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // 关键：把窗口排除出屏幕捕获，否则抓到的是自己，玻璃会把自己折进去
        var hwnd = new WindowInteropHelper(this).Handle;
        if (!DesktopBackdropCapture.ExcludeFromCapture(hwnd, true))
        {
            _status.Text = "当前系统无法把窗口排除出屏幕捕获，已退回不透明外观。";
            return;
        }
        _glass.IsActive = true;
        UpdateStatus();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _glass.IsActive = false;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero) DesktopBackdropCapture.ExcludeFromCapture(hwnd, false);
    }

    private UIElement BuildContent()
    {
        var grid = new Grid { Margin = new Thickness(30, 24, 30, 24) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(300) });

        // 左：标题、说明、拖动手柄
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(new TextBlock
        {
            Text = "Liquid Glass",
            FontSize = 32,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8),
        });
        left.Children.Add(new TextBlock
        {
            Text = "拖动这块玻璃，背后的一切都会跟着折射。\n建议把播放器或网页拖到它后面，看边沿的位移与色散。",
            FontSize = 12.5,
            Opacity = 0.82,
            LineHeight = 21,
        });

        _status.FontSize = 11.5;
        _status.Opacity = 0.62;
        _status.Margin = new Thickness(0, 16, 0, 0);
        _status.TextWrapping = TextWrapping.Wrap;
        left.Children.Add(_status);

        var handle = new Border
        {
            Height = 56,
            Background = Brushes.Transparent,
            Margin = new Thickness(0, 10, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        handle.MouseLeftButtonDown += (_, e) => { DragMove(); e.Handled = true; };
        handle.Child = new TextBlock
        {
            Text = "⠿ 按住这里拖动",
            FontSize = 11.5,
            Opacity = 0.5,
            VerticalAlignment = VerticalAlignment.Center,
        };
        left.Children.Add(handle);
        Grid.SetColumn(left, 0);
        grid.Children.Add(left);

        // 右：模式与参数
        var right = new StackPanel();
        right.Children.Add(Header("模式"));
        right.Children.Add(BuildModeRow());
        right.Children.Add(Header("参数"));
        right.Children.Add(_sliders);
        BuildSliders();
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);

        return grid;
    }

    private static TextBlock Header(string text) => new()
    {
        Text = text,
        FontSize = 11,
        Opacity = 0.55,
        Margin = new Thickness(0, 10, 0, 6),
    };

    private UIElement BuildModeRow()
    {
        var panel = new WrapPanel();
        AddMode(panel, GlassMode.LiquidPreset, "通透");
        AddMode(panel, GlassMode.Frosted, "磨砂");
        AddMode(panel, GlassMode.Custom, "自定义");
        return panel;
    }

    private void AddMode(Panel panel, string mode, string label)
    {
        var radio = new RadioButton
        {
            Content = label,
            GroupName = "glass-mode",
            Margin = new Thickness(0, 0, 14, 0),
            FontSize = 12.5,
            IsChecked = mode == GlassMode.LiquidPreset,
        };
        radio.Checked += (_, _) => ApplyPreset(mode);
        _modeButtons[mode] = radio;
        panel.Children.Add(radio);
    }

    private void ApplyPreset(string mode)
    {
        _mode = mode;
        var source = mode switch
        {
            GlassMode.Frosted => GlassMaterial.Frosted(),
            GlassMode.Custom => null,
            _ => GlassMaterial.Liquid(),
        };
        if (source is not null) CopyInto(source, _material);
        Refresh();
    }

    private void BuildSliders()
    {
        AddSlider("透明度", 0, 1, _material.Transparency, v => _material.Transparency = v);
        AddSlider("模糊", 0, 1, _material.Blur, v => _material.Blur = v);
        AddSlider("折射", 0, 60, _material.Refraction, v => _material.Refraction = v);
        AddSlider("边沿", 2, 40, _material.Edge, v => _material.Edge = v);
        AddSlider("色散", 0, 0.8, _material.Dispersion, v => _material.Dispersion = v);
        AddSlider("高光", 0, 1.5, _material.Highlight, v => _material.Highlight = v);
    }

    private void AddSlider(string name, double min, double max, double value, Action<double> setter)
    {
        var row = new StackPanel { Margin = new Thickness(0, 0, 0, 7) };
        var label = new TextBlock { Text = $"{name}  {value:0.##}", FontSize = 12 };
        var slider = new Slider
        {
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, min, max),
            Width = 280,
            HorizontalAlignment = HorizontalAlignment.Left,
            IsSnapToTickEnabled = true,
            TickFrequency = (max - min) / 100,
        };
        slider.ValueChanged += (_, e) =>
        {
            setter(e.NewValue);
            label.Text = $"{name}  {e.NewValue:0.##}";
            _mode = GlassMode.Custom;
            Refresh();
        };
        row.Children.Add(label);
        row.Children.Add(slider);
        _sliders.Children.Add(row);
    }

    private void Refresh()
    {
        _material.Normalize();
        // 卡片式用法没有投影空间：留白为 0 时投影只会在边缘压出一道黑边
        _material.Shadow = 0;
        _material.Preset = _mode;
        _glass.Material = _material.Clone();
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var m = _material;
        _status.Text = string.Format(CultureInfo.InvariantCulture,
            "模式 {0} · 透明度 {1:0.00} · 模糊 {2:0.00} · 折射 {3:0} · 边沿 {4:0} · 色散 {5:0.00} · 高光 {6:0.00}",
            _mode, m.Transparency, m.Blur, m.Refraction, m.Edge, m.Dispersion, m.Highlight);
    }

    private static void CopyInto(GlassMaterial from, GlassMaterial to)
    {
        to.Transparency = from.Transparency;
        to.Blur = from.Blur;
        to.Refraction = from.Refraction;
        to.Edge = from.Edge;
        to.Dispersion = from.Dispersion;
        to.Highlight = from.Highlight;
        to.Shadow = from.Shadow;
        to.Tint = from.Tint;
    }
}