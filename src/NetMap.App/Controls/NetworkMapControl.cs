using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using NetMap.Services;
using NetMap.ViewModels;

namespace NetMap.Controls;

/// <summary>
/// Hafif ağ haritası: router merkezde, cihazlar halkalar üzerinde. Animasyon kullanmaz;
/// yalnızca veri değiştiğinde yeniden çizilir (düşük donanımda da akıcı).
/// </summary>
public sealed class NetworkMapControl : Control
{
    private const double NodeRadius = 22;
    private const double CenterRadius = 30;
    private const double IconSize = 22;
    private const double LabelFontSize = 11;
    private const double LabelOffset = 6;
    private const double RingSpacingFactor = 2.9;
    private const double MinRingGap = 78;
    private const double OuterMargin = 46;
    private const double StatusDotRadius = 5;
    private const double SelectionRingWidth = 3;
    private const int MaxLabelChars = 16;

    public static readonly StyledProperty<IEnumerable<DeviceItemViewModel>?> DevicesProperty =
        AvaloniaProperty.Register<NetworkMapControl, IEnumerable<DeviceItemViewModel>?>(nameof(Devices));

    public static readonly StyledProperty<DeviceItemViewModel?> SelectedProperty =
        AvaloniaProperty.Register<NetworkMapControl, DeviceItemViewModel?>(nameof(Selected), defaultBindingMode: BindingMode.TwoWay);

    private readonly List<(DeviceItemViewModel Device, Point Center, double Radius)> _layout = [];
    private INotifyCollectionChanged? _observed;
    private readonly HashSet<DeviceItemViewModel> _subscribed = [];
    private readonly Typeface _typeface = new("Inter");

    static NetworkMapControl()
    {
        AffectsRender<NetworkMapControl>(DevicesProperty, SelectedProperty);
    }

    public NetworkMapControl() => Cursor = new Cursor(StandardCursorType.Hand);

    public IEnumerable<DeviceItemViewModel>? Devices
    {
        get => GetValue(DevicesProperty);
        set => SetValue(DevicesProperty, value);
    }

    public DeviceItemViewModel? Selected
    {
        get => GetValue(SelectedProperty);
        set => SetValue(SelectedProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DevicesProperty) Observe(change.NewValue as IEnumerable<DeviceItemViewModel>);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Observe(null); // bellek sızıntısını önle
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Observe(Devices);
    }

    private void Observe(IEnumerable<DeviceItemViewModel>? devices)
    {
        if (_observed is not null) _observed.CollectionChanged -= OnCollectionChanged;
        foreach (var d in _subscribed) d.PropertyChanged -= OnDeviceChanged;
        _subscribed.Clear();
        _observed = devices as INotifyCollectionChanged;
        if (_observed is not null) _observed.CollectionChanged += OnCollectionChanged;
        if (devices is not null)
            foreach (var d in devices) Subscribe(d);
        InvalidateVisual();
    }

    private void Subscribe(DeviceItemViewModel d)
    {
        if (_subscribed.Add(d)) d.PropertyChanged += OnDeviceChanged;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            Observe(Devices);
            return;
        }
        if (e.NewItems is not null) foreach (DeviceItemViewModel d in e.NewItems) Subscribe(d);
        if (e.OldItems is not null)
            foreach (DeviceItemViewModel d in e.OldItems)
                if (_subscribed.Remove(d)) d.PropertyChanged -= OnDeviceChanged;
        InvalidateVisual();
    }

    private void OnDeviceChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    private void ComputeLayout()
    {
        _layout.Clear();
        var all = Devices?.ToList() ?? [];
        if (all.Count == 0) return;
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var hub = all.FirstOrDefault(d => d.IsGateway) ?? all[0];
        _layout.Add((hub, center, CenterRadius));

        var others = all.Where(d => d != hub).ToList();
        var maxRadius = Math.Max(MinRingGap, Math.Min(Bounds.Width, Bounds.Height) / 2 - OuterMargin);

        // 1) Halkalara dağıt (çevre uzunluğuna göre kapasite)
        var rings = new List<(double Radius, int Count)>();
        var placed = 0;
        for (var ring = 1; placed < others.Count; ring++)
        {
            var radius = CenterRadius + ring * MinRingGap;
            var capacity = Math.Max(6, (int)(2 * Math.PI * radius / (NodeRadius * RingSpacingFactor)));
            var count = Math.Min(capacity, others.Count - placed);
            rings.Add((radius, count));
            placed += count;
        }

        // 2) Alana sığmıyorsa tüm halkaları orantılı küçült
        var outer = rings.Count > 0 ? rings[^1].Radius : 0;
        var scale = outer > maxRadius ? maxRadius / outer : 1;

        var index = 0;
        for (var r = 0; r < rings.Count; r++)
        {
            var (radius, count) = rings[r];
            radius *= scale;
            var offset = r % 2 == 1 ? Math.PI / count : 0; // komşu halkaları kaydır: çizgiler çakışmasın
            for (var i = 0; i < count; i++)
            {
                var angle = -Math.PI / 2 + offset + 2 * Math.PI * i / count;
                var p = new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
                _layout.Add((others[index++], p, NodeRadius));
            }
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size)); // tıklama alanı
        ComputeLayout();
        if (_layout.Count == 0) return;

        var hubCenter = _layout[0].Center;
        var linePen = new Pen(Palette.Line, 1.5);
        var offlinePen = new Pen(Palette.Line, 1.2, new DashStyle([4, 4], 0));
        foreach (var (device, center, _) in _layout.Skip(1))
            context.DrawLine(device.IsOnline ? linePen : offlinePen, hubCenter, center);

        foreach (var (device, center, radius) in _layout)
        {
            var isSelected = device == Selected;
            var fill = device.IsGateway ? Palette.Accent : Palette.Surface2;
            var border = new Pen(isSelected ? Palette.Cyan : device.IsSelf ? Palette.Cyan : Palette.Line, isSelected ? SelectionRingWidth : 1.5);
            context.DrawEllipse(fill, border, center, radius, radius);

            var iconBrush = device.IsGateway ? Brushes.White : device.IsOnline ? Palette.Text : Palette.TextSecondary;
            var scale = (device.IsGateway ? IconSize * 1.2 : IconSize) / 24.0;
            var size = 24 * scale;
            using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(center.X - size / 2, center.Y - size / 2)))
                context.DrawGeometry(iconBrush, null, device.Icon);

            // durum noktası
            var dot = new Point(center.X + radius * 0.72, center.Y - radius * 0.72);
            context.DrawEllipse(device.StatusBrush, new Pen(Palette.Surface, 2), dot, StatusDotRadius, StatusDotRadius);

            var name = device.DisplayName.Length > MaxLabelChars ? device.DisplayName[..(MaxLabelChars - 1)] + "…" : device.DisplayName;
            DrawCentered(context, name, new Point(center.X, center.Y + radius + LabelOffset), device.IsOnline ? Palette.Text : Palette.TextSecondary, FontWeight.SemiBold);
            DrawCentered(context, device.IpText, new Point(center.X, center.Y + radius + LabelOffset + LabelFontSize + 3), Palette.TextSecondary, FontWeight.Normal);
        }
    }

    private void DrawCentered(DrawingContext context, string text, Point topCenter, IBrush brush, FontWeight weight)
    {
        var ft = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(_typeface.FontFamily, FontStyle.Normal, weight), LabelFontSize, brush);
        context.DrawText(ft, new Point(topCenter.X - ft.Width / 2, topCenter.Y));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var p = e.GetPosition(this);
        DeviceItemViewModel? hit = null;
        foreach (var (device, center, radius) in _layout)
        {
            var dx = p.X - center.X;
            var dy = p.Y - center.Y;
            if (dx * dx + dy * dy <= (radius + 6) * (radius + 6)) hit = device;
        }
        Selected = hit;
        e.Handled = true;
    }
}
