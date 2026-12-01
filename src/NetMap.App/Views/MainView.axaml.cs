using Avalonia;
using Avalonia.Controls;
using NetMap.ViewModels;

namespace NetMap.Views;

public partial class MainView : UserControl
{
    /// <summary>Bu genişliğin altında telefon düzeni (alt menü) kullanılır.</summary>
    private const double CompactWidthThreshold = 760;

    public MainView() => InitializeComponent();

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        if (DataContext is MainViewModel vm) vm.IsCompact = e.NewSize.Width < CompactWidthThreshold;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is not { } top) return;

        // Android geri tuşu: detay ekranındaysak önceki sayfaya dön
        top.BackRequested += (_, args) =>
        {
            if (DataContext is MainViewModel { CanGoBack: true } vm)
            {
                vm.GoBack();
                args.Handled = true;
            }
        };

        // Telefonlarda durum çubuğu / çentik alanının altına içerik koyma
        if (top.InsetsManager is { } insets)
        {
            Root.Margin = insets.SafeAreaPadding;
            insets.SafeAreaChanged += (_, a) => Root.Margin = a.SafeAreaPadding;
        }
    }
}
