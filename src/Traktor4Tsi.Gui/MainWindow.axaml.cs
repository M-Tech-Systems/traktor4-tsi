using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Rendering.Composition;
using Traktor4Tsi.Core;

namespace Traktor4Tsi.Gui;

public partial class MainWindow : Window
{
    // The "M-Tech phosphor terminal" brand colors -- see App.axaml for the
    // DynamicResource brushes these feed. Default is green; the Amber toggle
    // in the title bar swaps to these amber values instead.
    private static readonly Color GreenPhosphor = Color.Parse("#3BFF6B");
    private static readonly Color GreenPhosphorDim = Color.Parse("#1E8A3C");
    private static readonly Color AmberPhosphor = Color.Parse("#FFB000");
    private static readonly Color AmberPhosphorDim = Color.Parse("#8A5E00");

    public MainWindow()
    {
        InitializeComponent();

        // Default the catalog path to the one shipped in this repo/release, if we can find it.
        string? guess = FindBundledCatalog();
        if (guess is not null)
            CatalogPathBox.Text = guess;

        InitEditorTab();
    }

    private void OnThemeToggleChanged(object? sender, RoutedEventArgs e)
    {
        bool amber = AmberToggle.IsChecked == true;
        Color fg = amber ? AmberPhosphor : GreenPhosphor;
        Color dim = amber ? AmberPhosphorDim : GreenPhosphorDim;

        var resources = Application.Current!.Resources;
        ((SolidColorBrush)resources["PhosphorBrush"]!).Color = fg;
        ((SolidColorBrush)resources["PhosphorDimBrush"]!).Color = dim;

        ApplyCrtEffects(CrtToggle.IsChecked == true, fg);
    }

    /// <summary>
    /// Entirely optional, off by default -- a faint tiled scanline overlay
    /// plus a soft colored glow on the title/log text. Never forced on;
    /// toggled by CrtToggle only.
    /// </summary>
    private void ApplyCrtEffects(bool enabled, Color glowColor)
    {
        if (!enabled)
        {
            ScanlineOverlay.IsVisible = false;
            TitleText.Effect = null;
            LogBox.Effect = null;
            return;
        }

        ScanlineOverlay.IsVisible = true;
        ScanlineOverlay.Background ??= BuildScanlineBrush();

        TitleText.Effect = new DropShadowEffect { Color = glowColor, BlurRadius = 8, OffsetX = 0, OffsetY = 0, Opacity = 0.9 };
        LogBox.Effect = new DropShadowEffect { Color = glowColor, BlurRadius = 5, OffsetX = 0, OffsetY = 0, Opacity = 0.55 };
    }

    private static IBrush BuildScanlineBrush()
    {
        const int tileHeight = 3;
        var size = new PixelSize(2, tileHeight);
        var rtb = new RenderTargetBitmap(size, new Vector(96, 96));
        using (var ctx = rtb.CreateDrawingContext())
        {
            ctx.FillRectangle(Brushes.Transparent, new Rect(0, 0, 2, tileHeight));
            ctx.FillRectangle(new SolidColorBrush(Colors.Black, 0.35), new Rect(0, tileHeight - 1, 2, 1));
        }

        return new ImageBrush(rtb)
        {
            TileMode = TileMode.Tile,
            Stretch = Stretch.None,
            SourceRect = new RelativeRect(0, 0, 2, tileHeight, RelativeUnit.Absolute),
            DestinationRect = new RelativeRect(0, 0, 2, tileHeight, RelativeUnit.Absolute),
        };
    }

    private static string? FindBundledCatalog()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "data", "traktor_commands_catalog_v4.5.1.json"),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "traktor_commands_catalog_v4.5.1.json"),
        };
        foreach (var c in candidates)
        {
            var full = Path.GetFullPath(c);
            if (File.Exists(full))
                return full;
        }
        return null;
    }

    private async Task<IStorageFile?> OpenTsiFileAsync()
    {
        var topLevel = TopLevel.GetTopLevel(this)!;
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a .tsi file",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("Traktor Settings (*.tsi)") { Patterns = new[] { "*.tsi" } } },
        });
        return files.Count > 0 ? files[0] : null;
    }

    private async void OnBrowseSource(object? sender, RoutedEventArgs e)
    {
        var file = await OpenTsiFileAsync();
        if (file is not null)
            SourcePathBox.Text = file.Path.LocalPath;
    }

    private async void OnBrowseCatalog(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this)!;
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a command catalog JSON file",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("JSON (*.json)") { Patterns = new[] { "*.json" } } },
        });
        if (files.Count > 0)
            CatalogPathBox.Text = files[0].Path.LocalPath;
    }

    private async void OnBrowseOutput(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this)!;
        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save .tsi as…",
            SuggestedFileName = "traktor4tsi-output.tsi",
            FileTypeChoices = new[] { new FilePickerFileType("Traktor Settings (*.tsi)") { Patterns = new[] { "*.tsi" } } },
        });
        if (file is not null)
            OutputPathBox.Text = file.Path.LocalPath;
    }

    private void ShowResult(Operations.Result result)
    {
        LogBox.Text = (result.Success ? "OK\n\n" : "FAILED\n\n") + result.Report;
    }

    private void ShowError(Exception ex)
    {
        LogBox.Text = $"ERROR: {ex.GetType().Name}: {ex.Message}";
    }

    private void OnRoundtripCheck(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SourcePathBox.Text)) { LogBox.Text = "Pick a source/template .tsi file first."; return; }
        try { ShowResult(Operations.RoundtripCheck(SourcePathBox.Text)); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void OnInspect(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SourcePathBox.Text)) { LogBox.Text = "Pick a source/template .tsi file first."; return; }
        try { ShowResult(Operations.Inspect(SourcePathBox.Text)); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void OnMakeTestMapping(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SourcePathBox.Text) || string.IsNullOrWhiteSpace(OutputPathBox.Text))
        {
            LogBox.Text = "Pick both a source/template .tsi file and an output path first.";
            return;
        }
        try { ShowResult(Operations.MakeTestMapping(SourcePathBox.Text, OutputPathBox.Text)); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void OnGenerateFullMapping(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(SourcePathBox.Text) || string.IsNullOrWhiteSpace(CatalogPathBox.Text) || string.IsNullOrWhiteSpace(OutputPathBox.Text))
        {
            LogBox.Text = "Pick a source/template .tsi file, a catalog JSON, and an output path first.";
            return;
        }
        try { ShowResult(Operations.GenerateFullMapping(SourcePathBox.Text, CatalogPathBox.Text, OutputPathBox.Text)); }
        catch (Exception ex) { ShowError(ex); }
    }
}
