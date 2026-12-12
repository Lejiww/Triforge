using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ZeldaAssetEditor.Controls;
using ZeldaAssetEditor.Core;
using Microsoft.Win32;

namespace ZeldaAssetEditor;

public partial class MainWindow : Window
{
    private AssetFile _assetFile;
    private AssetInfo _selectedAsset;
    private int _selectedSubIndex;
    private Color[] _currentPalette;
    private byte[] _currentPixels;
    private int _currentPixelW, _currentPixelH;
    private List<UndoEntry> _undoStack = new();
    private List<UndoEntry> _redoStack = new();
    private DispatcherTimer _animTimer;
    private int _animFrame;
    private int _animFrameCount;
    private List<byte[]> _animFrames;
    private bool _isModified;

    public MainWindow()
    {
        InitializeComponent();
        _assetFile = new AssetFile();
        _animTimer = new DispatcherTimer();
        _animTimer.Tick += AnimTimer_Tick;
        _currentPalette = SnesPalette.GetDefaultPalette();
        SetupEventHandlers();
        UpdateTitle();
        try
        {
            TryAutoLoad();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Auto-load failed: {ex.Message}";
            System.IO.File.WriteAllText(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "editor_error.log"),
                $"{DateTime.Now}: {ex}\n");
        }
    }

    private void SetupEventHandlers()
    {
        SpriteCanvas.PixelChanged += SpriteCanvas_PixelChanged;
        SpriteCanvas.PixelHovered += SpriteCanvas_PixelHovered;
        SpritePalette.ColorSelected += SpritePalette_ColorSelected;
        SpritePalette.ColorDoubleClicked += SpritePalette_ColorDoubleClicked;
        PaletteEditor.ColorSelected += PaletteEditor_ColorSelected;
        PaletteEditor.ColorDoubleClicked += PaletteEditor_ColorDoubleClicked;
    }

    private void TryAutoLoad()
    {
        string[] searchPaths = {
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "zelda3_assets.dat"),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "Assets", "zelda3_assets.dat"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "zelda3_assets.dat"),
        };
        foreach (var p in searchPaths)
        {
            if (File.Exists(p))
            {
                LoadFile(Path.GetFullPath(p));
                return;
            }
        }
    }

    private void UpdateTitle()
    {
        string mod = _isModified ? " *" : "";
        string file = _assetFile.IsLoaded ? $" - {Path.GetFileName(_assetFile.FilePath)}" : "";
        Title = $"Zelda 3 Asset Editor{file}{mod}";
    }

    private void SetModified()
    {
        _isModified = true;
        UpdateTitle();
    }

    // ===================== FILE OPERATIONS =====================

    private void LoadFile(string path)
    {
        try
        {
            _assetFile.Load(path);
            PopulateAssetTree();
            _isModified = false;
            UpdateTitle();
            StatusText.Text = $"Loaded: {path} ({_assetFile.Entries.Length} assets)";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Menu_Open(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Zelda 3 Assets|zelda3_assets.dat|All Files|*.*",
            Title = "Open zelda3_assets.dat"
        };
        if (dlg.ShowDialog() == true)
            LoadFile(dlg.FileName);
    }

    private void Menu_Save(object sender, RoutedEventArgs e)
    {
        if (!_assetFile.IsLoaded) return;
        ApplyCurrentEdits();
        try
        {
            _assetFile.Save(_assetFile.FilePath);
            _isModified = false;
            UpdateTitle();
            StatusText.Text = "Saved successfully.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to save: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Menu_SaveAs(object sender, RoutedEventArgs e)
    {
        if (!_assetFile.IsLoaded) return;
        ApplyCurrentEdits();
        var dlg = new SaveFileDialog
        {
            Filter = "Zelda 3 Assets|zelda3_assets.dat|All Files|*.*",
            FileName = "zelda3_assets.dat"
        };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                _assetFile.Save(dlg.FileName);
                _isModified = false;
                UpdateTitle();
                StatusText.Text = $"Saved to: {dlg.FileName}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void Menu_ExportPng(object sender, RoutedEventArgs e)
    {
        if (_selectedAsset == null || _currentPixels == null) return;
        var dlg = new SaveFileDialog
        {
            Filter = "PNG Image|*.png",
            FileName = $"{_selectedAsset.Name}.png"
        };
        if (dlg.ShowDialog() == true)
        {
            ExportCurrentAsPng(dlg.FileName);
            StatusText.Text = $"Exported: {dlg.FileName}";
        }
    }

    private void Menu_ImportPng(object sender, RoutedEventArgs e)
    {
        if (_selectedAsset == null) return;
        var dlg = new OpenFileDialog { Filter = "PNG Image|*.png" };
        if (dlg.ShowDialog() == true)
        {
            ImportPng(dlg.FileName);
        }
    }

    private void Menu_Exit(object sender, RoutedEventArgs e) => Close();

    private void Menu_Undo(object sender, RoutedEventArgs e) => Undo();
    private void Menu_Redo(object sender, RoutedEventArgs e) => Redo();

    private void ExportCurrentAsPng(string path)
    {
        if (_currentPixels == null || _currentPixelW == 0) return;
        var bmp = new WriteableBitmap(_currentPixelW, _currentPixelH, 96, 96, PixelFormats.Bgra32, null);
        var buf = new byte[_currentPixelW * _currentPixelH * 4];
        for (int i = 0; i < _currentPixelW * _currentPixelH; i++)
        {
            var c = _currentPalette[Math.Min(_currentPixels[i], _currentPalette.Length - 1)];
            buf[i * 4 + 0] = c.B;
            buf[i * 4 + 1] = c.G;
            buf[i * 4 + 2] = c.R;
            buf[i * 4 + 3] = _currentPixels[i] == 0 ? (byte)0 : (byte)255;
        }
        bmp.WritePixels(new Int32Rect(0, 0, _currentPixelW, _currentPixelH), buf, _currentPixelW * 4, 0);
        using var fs = new FileStream(path, FileMode.Create);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        encoder.Save(fs);
    }

    private void ImportPng(string path)
    {
        try
        {
            var bmp = new BitmapImage(new Uri(path));
            var conv = new FormatConvertedBitmap(bmp, PixelFormats.Bgra32, null, 0);
            int w = conv.PixelWidth, h = conv.PixelHeight;
            var px = new byte[w * h * 4];
            conv.CopyPixels(px, w * 4, 0);

            // Map to nearest palette colors
            var pixels = new byte[w * h];
            for (int i = 0; i < w * h; i++)
            {
                Color c = Color.FromArgb(px[i * 4 + 3], px[i * 4 + 2], px[i * 4 + 1], px[i * 4 + 0]);
                pixels[i] = FindNearestColor(c, _currentPalette);
            }
            _currentPixels = pixels;
            _currentPixelW = w;
            _currentPixelH = h;
            SpriteCanvas.SetPixels(pixels, w, h);
            SetModified();
            StatusText.Text = $"Imported {w}x{h} image from {Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Import failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private byte FindNearestColor(Color c, Color[] palette)
    {
        if (c.A < 128) return 0;
        int best = 1;
        int bestDist = int.MaxValue;
        for (int i = 1; i < palette.Length; i++)
        {
            int dr = c.R - palette[i].R;
            int dg = c.G - palette[i].G;
            int db = c.B - palette[i].B;
            int dist = dr * dr + dg * dg + db * db;
            if (dist < bestDist) { bestDist = dist; best = i; }
        }
        return (byte)best;
    }

    // ===================== UNDO/REDO =====================

    private void PushUndo(string desc, int assetIdx, byte[] oldData)
    {
        _undoStack.Add(new UndoEntry(desc, assetIdx, oldData));
        _redoStack.Clear();
        if (_undoStack.Count > 100) _undoStack.RemoveAt(0);
    }

    private void Undo()
    {
        if (_undoStack.Count == 0) return;
        var entry = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        var current = _assetFile.GetAssetData(entry.AssetIndex);
        _redoStack.Add(new UndoEntry(entry.Description, entry.AssetIndex, current));
        _assetFile.SetAssetData(entry.AssetIndex, entry.Data);
        RefreshCurrentView();
        StatusText.Text = $"Undo: {entry.Description}";
    }

    private void Redo()
    {
        if (_redoStack.Count == 0) return;
        var entry = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        var current = _assetFile.GetAssetData(entry.AssetIndex);
        _undoStack.Add(new UndoEntry(entry.Description, entry.AssetIndex, current));
        _assetFile.SetAssetData(entry.AssetIndex, entry.Data);
        RefreshCurrentView();
        StatusText.Text = $"Redo: {entry.Description}";
    }

    // ===================== ASSET TREE =====================

    private void PopulateAssetTree()
    {
        AssetTree.Items.Clear();
        var categories = AssetDatabase.ByCategory;
        foreach (var cat in categories.OrderBy(c => c.Key.ToString()))
        {
            var catNode = new TreeViewItem
            {
                Header = $"\U0001F4C1 {cat.Key}",
                Tag = cat.Key,
                IsExpanded = false,
                Foreground = FindResource("TextBrush") as Brush
            };
            foreach (var asset in cat.Value)
            {
                int size = (int)_assetFile.Entries[asset.Index].Size;
                string icon = GetAssetIcon(asset.Type);
                var item = new TreeViewItem
                {
                    Header = $"{icon} [{asset.Index:D3}] {asset.Name} ({FormatSize(size)})",
                    Tag = asset,
                    Foreground = FindResource("TextBrush") as Brush
                };

                // Add sub-items for indexed assets
                if (asset.IsIndexed && size > 2)
                {
                    int subCount = GetSubAssetCount(asset);
                    if (subCount > 0)
                    {
                        for (int i = 0; i < Math.Min(subCount, 256); i++)
                        {
                            item.Items.Add(new TreeViewItem
                            {
                                Header = $"    #{i:D3}",
                                Tag = new SubAssetRef(asset, i),
                                Foreground = FindResource("DimTextBrush") as Brush
                            });
                        }
                    }
                }
                catNode.Items.Add(item);
            }
            AssetTree.Items.Add(catNode);
        }
    }

    private int GetSubAssetCount(AssetInfo asset)
    {
        var data = _assetFile.GetAssetData(asset.Index);
        if (data == null || data.Length < 2) return 0;
        ushort mx = BitConverter.ToUInt16(data, data.Length - 2);
        if (mx >= 8192) mx -= 8192;
        return Math.Min((int)mx, 512);
    }

    private string GetAssetIcon(AssetType type) => type switch
    {
        AssetType.SoundBank => "\U0001F3B5",
        AssetType.SpriteGfx or AssetType.BgGfx or AssetType.LinkGraphics => "\U0001F3A8",
        AssetType.Palette => "\U0001F308",
        AssetType.Tilemap => "\U0001F5FA",
        AssetType.DungeonData => "\U0001F3F0",
        AssetType.DialogueData => "\U0001F4AC",
        AssetType.OverworldData or AssetType.BirdTravel or AssetType.WhirlpoolData => "\U0001F30D",
        AssetType.EndingData => "\U0001F3AC",
        AssetType.EntranceData or AssetType.StartingPoint or AssetType.ExitData => "\U0001F6AA",
        AssetType.EnemyData or AssetType.OverworldSprites => "\U0001F47E",
        _ => "\U0001F4C4"
    };

    private string FormatSize(int size)
    {
        if (size >= 1024) return $"{size / 1024.0:F1} KB";
        return $"{size} B";
    }

    private void AssetTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is not TreeViewItem item) return;

        if (item.Tag is AssetInfo asset)
        {
            _selectedAsset = asset;
            _selectedSubIndex = -1;
            LoadAssetIntoEditor(asset, -1);
        }
        else if (item.Tag is SubAssetRef sub)
        {
            _selectedAsset = sub.Asset;
            _selectedSubIndex = sub.SubIndex;
            LoadAssetIntoEditor(sub.Asset, sub.SubIndex);
        }
    }

    // ===================== EDITOR LOADING =====================

    private void LoadAssetIntoEditor(AssetInfo asset, int subIndex)
    {
        if (!_assetFile.IsLoaded) return;

        byte[] data;
        try
        {
            data = _assetFile.GetAssetData(asset.Index);
        }
        catch (Exception ex)
        {
            StatusText.Text = $"ERROR loading asset {asset.Index}: {ex.Message}";
            return;
        }

        int size = data.Length;
        StatusText.Text = $"Asset {asset.Index}: {asset.Name} | {asset.Type} | {FormatSize(size)} | Offset: 0x{_assetFile.Entries[asset.Index].Offset:X}";

        // Always populate hex view
        LoadHexView(data);

        // Load appropriate editor based on asset type
        try
        {
        switch (asset.Type)
        {
            case AssetType.SpriteGfx:
                LoadSpriteGfx(asset, data, subIndex, 3);
                EditorTabs.SelectedIndex = 0;
                break;
            case AssetType.BgGfx:
                LoadSpriteGfx(asset, data, subIndex, 2);
                EditorTabs.SelectedIndex = 0;
                break;
            case AssetType.LinkGraphics:
                LoadLinkGraphics(data);
                EditorTabs.SelectedIndex = 0;
                break;
            case AssetType.Palette:
                LoadPaletteEditor(asset, data);
                EditorTabs.SelectedIndex = 1;
                break;
            case AssetType.Tilemap:
                LoadTilemapViewer(asset, data);
                EditorTabs.SelectedIndex = 2;
                break;
            case AssetType.DungeonData:
            case AssetType.EntranceData:
            case AssetType.StartingPoint:
            case AssetType.ExitData:
            case AssetType.EnemyData:
            case AssetType.OverworldSprites:
            case AssetType.OverworldData:
            case AssetType.BirdTravel:
            case AssetType.MapData:
            case AssetType.MiscData:
            case AssetType.WhirlpoolData:
            case AssetType.OverworldSecrets:
                LoadDataTable(asset, data);
                EditorTabs.SelectedIndex = 4;
                break;
            case AssetType.DialogueData:
                LoadDataTable(asset, data);
                EditorTabs.SelectedIndex = 4;
                break;
            case AssetType.SoundBank:
                LoadHexView(data);
                EditorTabs.SelectedIndex = 5;
                break;
            case AssetType.EndingData:
                LoadDataTable(asset, data);
                EditorTabs.SelectedIndex = 4;
                break;
        }
        }
        catch (Exception ex)
        {
            StatusText.Text = $"ERROR displaying asset {asset.Index} ({asset.Name}): {ex.Message}";
        }
    }

    // ===================== SPRITE EDITOR =====================

    private void LoadSpriteGfx(AssetInfo asset, byte[] assetData, int subIndex, int bpp)
    {
        byte[] sheetData;
        if (asset.IsIndexed && subIndex >= 0)
        {
            sheetData = ExtractSubAsset(assetData, subIndex);
            if (sheetData == null) { StatusText.Text += " | Sub-asset not found"; return; }
        }
        else if (asset.IsIndexed)
        {
            sheetData = ExtractSubAsset(assetData, 0);
            if (sheetData == null)
            {
                // Fallback: show raw data as tiles
                sheetData = assetData;
            }
        }
        else
        {
            sheetData = assetData;
        }

        // Decompress if needed (sprite sheets are 0x600 bytes raw for 3bpp)
        byte[] decoded;
        try
        {
            if (bpp == 3 && sheetData.Length != 0x600)
            {
                decoded = SnesGraphics.Decompress(sheetData, 0);
                if (decoded == null || decoded.Length == 0) decoded = sheetData;
            }
            else
            {
                decoded = sheetData;
            }
        }
        catch
        {
            decoded = sheetData;
        }

        int bytesPerTile = SnesGraphics.BytesPerTile(bpp);
        int tileCount = decoded.Length / bytesPerTile;
        if (tileCount == 0) tileCount = 1;

        int tilesWide = 16;
        int tilesHigh = (tileCount + tilesWide - 1) / tilesWide;
        int pixW = tilesWide * 8;
        int pixH = tilesHigh * 8;

        var pixels = new byte[pixW * pixH];
        for (int t = 0; t < tileCount && t * bytesPerTile + bytesPerTile <= decoded.Length; t++)
        {
            var tile = SnesGraphics.DecodeTile(decoded, t * bytesPerTile, bpp);
            int tx = (t % tilesWide) * 8;
            int ty = (t / tilesWide) * 8;
            for (int py = 0; py < 8; py++)
                for (int px = 0; px < 8; px++)
                    pixels[(ty + py) * pixW + (tx + px)] = tile[py * 8 + px];
        }

        _currentPixels = pixels;
        _currentPixelW = pixW;
        _currentPixelH = pixH;

        // Load appropriate palette
        LoadDefaultPaletteForAsset(asset);

        SpriteCanvas.SetPixels(pixels, pixW, pixH);
        SpriteCanvas.SetPalette(_currentPalette);

        SpritePalette.SetColors(_currentPalette);

        // Populate sub-sheet list with thumbnails
        SubSheetList.Items.Clear();
        if (asset.IsIndexed)
        {
            int count = GetSubAssetCount(asset);
            for (int i = 0; i < Math.Min(count, 256); i++)
            {
                var sp = new StackPanel { Orientation = Orientation.Vertical, Margin = new Thickness(1) };
                // Try to create thumbnail
                try
                {
                    byte[] subData = ExtractSubAsset(assetData, i);
                    if (subData != null && subData.Length > 0)
                    {
                        byte[] subDecoded = subData;
                        if (bpp == 3 && subData.Length != 0x600)
                        {
                            try { subDecoded = SnesGraphics.Decompress(subData, 0) ?? subData; } catch { }
                        }
                        var thumb = CreateFrameThumbnail(subDecoded, bpp);
                        var img = new System.Windows.Controls.Image
                        {
                            Source = thumb, Width = 48, Height = 48,
                            Margin = new Thickness(0, 0, 0, 2)
                        };
                        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
                        sp.Children.Add(img);
                    }
                }
                catch { }
                sp.Children.Add(new System.Windows.Controls.TextBlock
                {
                    Text = $"#{i:D3}",
                    Foreground = FindResource("DimTextBrush") as Brush,
                    FontSize = 9,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                SubSheetList.Items.Add(new ListBoxItem
                {
                    Content = sp, Tag = i, Padding = new Thickness(2)
                });
            }
            if (subIndex >= 0 && subIndex < SubSheetList.Items.Count)
                SubSheetList.SelectedIndex = subIndex;
        }

        SpriteInfoLabel.Text = $"{tileCount} tiles | {pixW}x{pixH}px | {bpp}bpp";
    }

    private void LoadLinkGraphics(byte[] data)
    {
        // Link graphics are in a special 4bpp format, 28KB
        int bpp = 4;
        int bytesPerTile = 32;
        int tileCount = data.Length / bytesPerTile;
        int tilesWide = 16;
        int tilesHigh = (tileCount + tilesWide - 1) / tilesWide;
        int pixW = tilesWide * 8;
        int pixH = tilesHigh * 8;

        var pixels = new byte[pixW * pixH];
        for (int t = 0; t < tileCount && t * bytesPerTile + bytesPerTile <= data.Length; t++)
        {
            var tile = SnesGraphics.DecodeTile(data, t * bytesPerTile, bpp);
            int tx = (t % tilesWide) * 8;
            int ty = (t / tilesWide) * 8;
            for (int py = 0; py < 8; py++)
                for (int px = 0; px < 8; px++)
                    pixels[(ty + py) * pixW + (tx + px)] = tile[py * 8 + px];
        }

        _currentPixels = pixels;
        _currentPixelW = pixW;
        _currentPixelH = pixH;

        // Link's default palette (green tunic)
        LoadPaletteFromAsset(80, 0); // kPalette_MainSpr, first palette

        SpriteCanvas.SetPixels(pixels, pixW, pixH);
        SpriteCanvas.SetPalette(_currentPalette);
        SpritePalette.SetColors(_currentPalette);
        SubSheetList.Items.Clear();
        SpriteInfoLabel.Text = $"{tileCount} tiles | {pixW}x{pixH}px | 4bpp | Link Graphics";
    }

    private void LoadDefaultPaletteForAsset(AssetInfo asset)
    {
        // Use PaletteSelector if user has made a choice
        if (PaletteSelector.SelectedIndex >= 0)
        {
            int[] palAssetMap = { 80, 79, 87, 82, 83, 86, 84, 81, 85, 92, 93, 90, 91, 88, 89 };
            int idx = PaletteSelector.SelectedIndex;
            if (idx < palAssetMap.Length)
            {
                LoadPaletteFromAsset(palAssetMap[idx], 0);
                return;
            }
        }
        // Auto-select best palette based on asset type
        if (asset.Type == AssetType.LinkGraphics)
        {
            // Link uses ArmorAndGloves set 0 (green tunic)
            LoadPaletteFromAsset(81, 0);
        }
        else if (asset.Type == AssetType.SpriteGfx)
        {
            // General sprites use MainSpr palette set 0
            LoadPaletteFromAsset(80, 0);
        }
        else if (asset.Type == AssetType.BgGfx)
        {
            LoadPaletteFromAsset(79, 0);
        }
        else
        {
            _currentPalette = SnesPalette.GetDefaultPalette();
        }
    }

    private void LoadPaletteFromAsset(int paletteAssetIndex, int paletteNumber)
    {
        if (!_assetFile.IsLoaded) { _currentPalette = SnesPalette.GetDefaultPalette(); return; }
        try
        {
            var palData = _assetFile.GetAssetData(paletteAssetIndex);

            // SNES palettes in zelda3 assets are stored as 15-color sets (30 bytes)
            // Color 0 (transparent) is not stored, we add it ourselves
            int setSize = 30; // 15 colors × 2 bytes
            int numSets = palData.Length / setSize;

            if (numSets > 0 && paletteNumber < numSets)
            {
                int offset = paletteNumber * setSize;
                _currentPalette = new Color[16];
                _currentPalette[0] = Color.FromArgb(0, 0, 0, 0); // transparent
                for (int c = 0; c < 15 && offset + c * 2 + 1 < palData.Length; c++)
                {
                    ushort raw = (ushort)(palData[offset + c * 2] | (palData[offset + c * 2 + 1] << 8));
                    _currentPalette[c + 1] = SnesPalette.SnesColorToColor(raw);
                }
            }
            else if (palData.Length >= 32)
            {
                // Fallback: try 16-color decode (some assets like HUD use 32-byte palettes)
                _currentPalette = SnesPalette.DecodePalette(palData, 0);
                _currentPalette[0] = Color.FromArgb(0, 0, 0, 0);
            }
            else
            {
                _currentPalette = SnesPalette.GetDefaultPalette();
            }
        }
        catch
        {
            _currentPalette = SnesPalette.GetDefaultPalette();
        }
    }

    private byte[] ExtractSubAsset(byte[] assetData, int subIndex)
    {
        if (assetData == null || assetData.Length < 4) return null;
        try
        {
            ushort mx = BitConverter.ToUInt16(assetData, assetData.Length - 2);
            bool use32 = mx >= 8192;
            if (use32) mx -= 8192;
            if (subIndex < 0 || subIndex >= mx) return null;

            int end = assetData.Length - 2;
            int leftOff, rightOff;
            if (!use32)
            {
                if (mx * 2 > end) return null;
                leftOff = subIndex == 0 ? mx * 2 : mx * 2 + BitConverter.ToUInt16(assetData, subIndex * 2 - 2);
                rightOff = subIndex == mx - 1 ? end : mx * 2 + BitConverter.ToUInt16(assetData, subIndex * 2);
            }
            else
            {
                if (mx * 4 > end) return null;
                leftOff = subIndex == 0 ? (int)(mx * 4) : (int)(mx * 4 + BitConverter.ToUInt32(assetData, subIndex * 4 - 4));
                rightOff = subIndex == mx - 1 ? end : (int)(mx * 4 + BitConverter.ToUInt32(assetData, subIndex * 4));
            }

            if (leftOff < 0 || rightOff < 0 || leftOff > rightOff || rightOff > end || leftOff > end) return null;
            int size = rightOff - leftOff;
            if (size <= 0 || size > assetData.Length) return null;
            var result = new byte[size];
            Array.Copy(assetData, leftOff, result, 0, size);
            return result;
        }
        catch
        {
            return null;
        }
    }

    private void SubSheetList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SubSheetList.SelectedItem is ListBoxItem item && item.Tag is int idx && _selectedAsset != null)
        {
            _selectedSubIndex = idx;
            var data = _assetFile.GetAssetData(_selectedAsset.Index);
            int bpp = _selectedAsset.Bpp > 0 ? _selectedAsset.Bpp : 3;
            LoadSpriteGfx(_selectedAsset, data, idx, bpp);
        }
    }

    private void SpriteCanvas_PixelChanged(object sender, PixelChangedEventArgs e)
    {
        SetModified();
    }

    private void SpriteCanvas_PixelHovered(object sender, PixelEventArgs e)
    {
        if (e.X >= 0 && e.X < _currentPixelW && e.Y >= 0 && e.Y < _currentPixelH)
            PixelPosLabel.Text = $"X:{e.X} Y:{e.Y} | Tile:{e.X / 8},{e.Y / 8} | Color:{e.ColorIndex:X}";
        else
            PixelPosLabel.Text = "";
    }

    private void SpritePalette_ColorSelected(object sender, PaletteColorEventArgs e)
    {
        SpriteCanvas.SelectedColorIndex = e.Index;
        SelectedColorRect.Fill = new SolidColorBrush(e.Color);
        SelectedColorLabel.Text = $"Color {e.Index:X}: R={e.Color.R} G={e.Color.G} B={e.Color.B}";
    }

    private void SpritePalette_ColorDoubleClicked(object sender, PaletteColorEventArgs e)
    {
        EditPaletteColor(SpritePalette, e.Index);
    }

    // ===================== PALETTE EDITOR =====================

    private void LoadPaletteEditor(AssetInfo asset, byte[] data)
    {
        // Detect format: 30-byte sets (15 colors) or 32-byte sets (16 colors)
        int setSize = 30;
        int numPalettes = data.Length / setSize;
        bool is30byte = true;
        // Some palette assets (like HUD=92, OwMap=93) may use 32-byte format
        if (asset.Index == 92 || asset.Index == 93 || data.Length % 32 == 0 && data.Length % 30 != 0)
        {
            setSize = 32;
            numPalettes = data.Length / setSize;
            is30byte = false;
        }
        if (numPalettes == 0) numPalettes = 1;

        // Load all colors into the palette editor
        var allColors = new Color[numPalettes * 16];
        for (int p = 0; p < numPalettes; p++)
        {
            int offset = p * setSize;
            if (is30byte)
            {
                allColors[p * 16] = Color.FromArgb(0, 0, 0, 0); // transparent
                for (int c = 0; c < 15 && offset + c * 2 + 1 < data.Length; c++)
                {
                    ushort raw = (ushort)(data[offset + c * 2] | (data[offset + c * 2 + 1] << 8));
                    allColors[p * 16 + c + 1] = SnesPalette.SnesColorToColor(raw);
                }
            }
            else if (offset + 32 <= data.Length)
            {
                var pal = SnesPalette.DecodePalette(data, offset);
                Array.Copy(pal, 0, allColors, p * 16, 16);
            }
        }
        PaletteEditor.SetColors(allColors);
        PaletteInfoLabel.Text = $"{numPalettes} palette(s) | {data.Length} bytes | {(is30byte ? "15-color" : "16-color")} format";

        PaletteSetSelector.Items.Clear();
        for (int i = 0; i < numPalettes; i++)
            PaletteSetSelector.Items.Add($"Palette {i}");
        if (PaletteSetSelector.Items.Count > 0)
            PaletteSetSelector.SelectedIndex = 0;
    }

    private void PaletteEditor_ColorSelected(object sender, PaletteColorEventArgs e)
    {
        RedSlider.Value = e.Color.R;
        GreenSlider.Value = e.Color.G;
        BlueSlider.Value = e.Color.B;
        UpdateColorPreview();
    }

    private void PaletteEditor_ColorDoubleClicked(object sender, PaletteColorEventArgs e)
    {
        EditPaletteColor(PaletteEditor, e.Index);
    }

    private void EditPaletteColor(PaletteGrid grid, int index)
    {
        var colors = grid.Colors;
        if (index < 0 || index >= colors.Length) return;
        // Use RGB sliders to set color - user adjusts sliders and clicks Apply
        RedSlider.Value = colors[index].R;
        GreenSlider.Value = colors[index].G;
        BlueSlider.Value = colors[index].B;
        UpdateColorPreview();
    }

    private void ColorSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        UpdateColorPreview();
    }

    private void UpdateColorPreview()
    {
        byte r = (byte)RedSlider.Value;
        byte g = (byte)GreenSlider.Value;
        byte b = (byte)BlueSlider.Value;
        var color = Color.FromRgb(r, g, b);
        ColorPreviewRect.Fill = new SolidColorBrush(color);
        ushort snes = SnesPalette.ColorToSnesColor(color);
        SnesColorValue.Text = $"${snes:X4}";
        HexColorValue.Text = $"#{r:X2}{g:X2}{b:X2}";
    }

    private void ApplyColorButton_Click(object sender, RoutedEventArgs e)
    {
        var color = Color.FromRgb((byte)RedSlider.Value, (byte)GreenSlider.Value, (byte)BlueSlider.Value);
        int idx = PaletteEditor.SelectedIndex;
        if (idx >= 0 && idx < PaletteEditor.Colors.Length)
        {
            PaletteEditor.SetColor(idx, color);
            SetModified();
        }
    }

    private void ResetColorButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedAsset != null)
        {
            var data = _assetFile.GetAssetData(_selectedAsset.Index);
            LoadPaletteEditor(_selectedAsset, data);
        }
    }

    // ===================== TILEMAP VIEWER =====================

    private void LoadTilemapViewer(AssetInfo asset, byte[] data)
    {
        // Display tilemap as a raw byte visualization
        int width = 256;
        int height = Math.Max(1, data.Length / width);
        if (height * width > data.Length) height = data.Length / width;
        if (height == 0) { width = data.Length; height = 1; }

        var bmp = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
        var buf = new byte[width * height * 4];
        for (int i = 0; i < width * height && i < data.Length; i++)
        {
            byte v = data[i];
            buf[i * 4 + 0] = v;
            buf[i * 4 + 1] = v;
            buf[i * 4 + 2] = v;
            buf[i * 4 + 3] = 255;
        }
        bmp.WritePixels(new Int32Rect(0, 0, width, height), buf, width * 4, 0);
        TilemapImage.Source = bmp;
        TilemapImage.Width = width * 2;
        TilemapImage.Height = height * 2;
        RenderOptions.SetBitmapScalingMode(TilemapImage, BitmapScalingMode.NearestNeighbor);
        TilemapInfoLabel.Text = $"{width}x{height} | {data.Length} bytes";
    }

    // ===================== ANIMATION PREVIEW =====================

    private void LoadAnimationFrames(AssetInfo asset, byte[] assetData, int bpp)
    {
        _animFrames = new List<byte[]>();
        int subCount = asset.IsIndexed ? GetSubAssetCount(asset) : 1;
        for (int i = 0; i < Math.Min(subCount, 64); i++)
        {
            byte[] sub = asset.IsIndexed ? ExtractSubAsset(assetData, i) : assetData;
            if (sub == null) continue;
            if (bpp == 3 && sub.Length != 0x600)
            {
                var dec = SnesGraphics.Decompress(sub, 0);
                if (dec != null && dec.Length > 0) sub = dec;
            }
            _animFrames.Add(sub);
        }
        _animFrameCount = _animFrames.Count;
        _animFrame = 0;
        FrameCountLabel.Text = $"Frame: 0 / {_animFrameCount}";

        // Populate frame strip
        FrameStrip.Items.Clear();
        for (int i = 0; i < _animFrameCount; i++)
        {
            var thumb = CreateFrameThumbnail(_animFrames[i], bpp);
            FrameStrip.Items.Add(new ListBoxItem
            {
                Content = new Image { Source = thumb, Width = 64, Height = 64 },
                Tag = i,
                Padding = new Thickness(2)
            });
        }
    }

    private BitmapSource CreateFrameThumbnail(byte[] sheetData, int bpp)
    {
        int bpt = SnesGraphics.BytesPerTile(bpp);
        int tileCount = Math.Min(4, sheetData.Length / bpt);
        int tw = 2, th = 2;
        int w = tw * 8, h = th * 8;
        var bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgra32, null);
        var buf = new byte[w * h * 4];
        for (int t = 0; t < tileCount && t * bpt + bpt <= sheetData.Length; t++)
        {
            var tile = SnesGraphics.DecodeTile(sheetData, t * bpt, bpp);
            int tx = (t % tw) * 8;
            int ty = (t / tw) * 8;
            for (int py = 0; py < 8; py++)
                for (int px = 0; px < 8; px++)
                {
                    int ci = tile[py * 8 + px];
                    var c = ci < _currentPalette.Length ? _currentPalette[ci] : Colors.Magenta;
                    int bi = ((ty + py) * w + (tx + px)) * 4;
                    buf[bi + 0] = c.B; buf[bi + 1] = c.G; buf[bi + 2] = c.R;
                    buf[bi + 3] = ci == 0 ? (byte)0 : (byte)255;
                }
        }
        bmp.WritePixels(new Int32Rect(0, 0, w, h), buf, w * 4, 0);
        return bmp;
    }

    private void PlayAnim_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedAsset == null) return;
        if (_animFrames == null || _animFrames.Count == 0)
        {
            var data = _assetFile.GetAssetData(_selectedAsset.Index);
            int bpp = _selectedAsset.Bpp > 0 ? _selectedAsset.Bpp : 3;
            LoadAnimationFrames(_selectedAsset, data, bpp);
        }
        if (_animFrames.Count == 0) return;
        _animTimer.Interval = TimeSpan.FromMilliseconds(1000.0 / Math.Max(1, FpsSlider.Value));
        _animTimer.Start();
    }

    private void StopAnim_Click(object sender, RoutedEventArgs e)
    {
        _animTimer.Stop();
    }

    private void AnimTimer_Tick(object sender, EventArgs e)
    {
        if (_animFrames == null || _animFrames.Count == 0) return;
        _animFrame = (_animFrame + 1) % _animFrames.Count;
        int bpp = _selectedAsset?.Bpp > 0 ? _selectedAsset.Bpp : 3;
        var thumb = CreateFrameThumbnail(_animFrames[_animFrame], bpp);
        AnimPreview.Source = thumb;
        AnimPreview.Width = 128;
        AnimPreview.Height = 128;
        RenderOptions.SetBitmapScalingMode(AnimPreview, BitmapScalingMode.NearestNeighbor);
        FrameCountLabel.Text = $"Frame: {_animFrame} / {_animFrames.Count}";
    }

    private void FpsSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_animTimer != null && _animTimer.IsEnabled)
            _animTimer.Interval = TimeSpan.FromMilliseconds(1000.0 / Math.Max(1, FpsSlider.Value));
        if (FpsLabel != null)
            FpsLabel.Text = $"{(int)FpsSlider.Value} FPS";
    }

    // ===================== DATA TABLE EDITOR =====================

    private void LoadDataTable(AssetInfo asset, byte[] data)
    {
        DataTable.Columns.Clear();
        DataTable.Items.Clear();

        bool isHex = HexDisplayToggle?.IsChecked == true;
        int cols = 16;
        if (ColCountSelector?.SelectedItem is ComboBoxItem ci && int.TryParse(ci.Content?.ToString(), out int cc))
            cols = cc;

        // Add offset column
        DataTable.Columns.Add(new DataGridTextColumn
        {
            Header = "Offset",
            Binding = new System.Windows.Data.Binding("[0]"),
            IsReadOnly = true,
            Foreground = FindResource("DimTextBrush") as Brush
        });

        for (int c = 0; c < cols; c++)
        {
            DataTable.Columns.Add(new DataGridTextColumn
            {
                Header = isHex ? $"{c:X}" : $"{c}",
                Binding = new System.Windows.Data.Binding($"[{c + 1}]"),
                Width = 40
            });
        }

        int rows = (data.Length + cols - 1) / cols;
        for (int r = 0; r < rows; r++)
        {
            var row = new string[cols + 1];
            row[0] = $"0x{r * cols:X4}";
            for (int c = 0; c < cols; c++)
            {
                int idx = r * cols + c;
                if (idx < data.Length)
                    row[c + 1] = isHex ? $"{data[idx]:X2}" : $"{data[idx]}";
                else
                    row[c + 1] = "";
            }
            DataTable.Items.Add(row);
        }

        DataTableInfoLabel.Text = $"{data.Length} bytes | {rows} rows x {cols} cols";
    }

    private void HexDisplayToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_selectedAsset != null && _assetFile.IsLoaded)
        {
            var data = _assetFile.GetAssetData(_selectedAsset.Index);
            LoadDataTable(_selectedAsset, data);
        }
    }

    private void ColCountSelector_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_selectedAsset != null && _assetFile.IsLoaded)
        {
            var data = _assetFile.GetAssetData(_selectedAsset.Index);
            LoadDataTable(_selectedAsset, data);
        }
    }

    // ===================== HEX EDITOR =====================

    private void LoadHexView(byte[] data)
    {
        var sb = new System.Text.StringBuilder();
        int cols = 16;
        for (int i = 0; i < data.Length; i += cols)
        {
            sb.Append($"{i:X6}: ");
            for (int j = 0; j < cols; j++)
            {
                if (i + j < data.Length)
                    sb.Append($"{data[i + j]:X2} ");
                else
                    sb.Append("   ");
                if (j == 7) sb.Append(' ');
            }
            sb.Append("| ");
            for (int j = 0; j < cols && i + j < data.Length; j++)
            {
                byte b = data[i + j];
                sb.Append(b >= 32 && b < 127 ? (char)b : '.');
            }
            sb.AppendLine();
        }
        HexView.Text = sb.ToString();
        HexInfoLabel.Text = $"{data.Length} bytes";
    }

    // ===================== ZOOM CONTROLS =====================

    private void ZoomIn_Click(object sender, RoutedEventArgs e)
    {
        SpriteCanvas.Zoom = Math.Min(SpriteCanvas.Zoom + 1, 32);
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        SpriteCanvas.Zoom = Math.Max(SpriteCanvas.Zoom - 1, 1);
    }

    private void GridToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (SpriteCanvas != null)
        {
            SpriteCanvas.ShowGrid = GridToggle?.IsChecked == true;
            SpriteCanvas.ShowTileGrid = TileGridToggle?.IsChecked == true;
        }
    }

    // ===================== PALETTE SELECTOR =====================

    private void PaletteSelector_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (PaletteSelector.SelectedIndex < 0 || !_assetFile.IsLoaded) return;
        // Map ComboBox index to actual palette asset index
        int[] palAssetMap = { 80, 79, 87, 82, 83, 86, 84, 81, 85, 92, 93, 90, 91, 88, 89 };
        int idx = PaletteSelector.SelectedIndex;
        if (idx < palAssetMap.Length)
        {
            LoadPaletteFromAsset(palAssetMap[idx], 0);
            SpriteCanvas.SetPalette(_currentPalette);
            SpritePalette.SetColors(_currentPalette);
        }
    }

    // ===================== APPLY EDITS =====================

    private void ApplyCurrentEdits()
    {
        if (_selectedAsset == null || !_assetFile.IsLoaded) return;

        // If editing sprite graphics, encode pixels back
        if (_selectedAsset.Type == AssetType.SpriteGfx || _selectedAsset.Type == AssetType.BgGfx ||
            _selectedAsset.Type == AssetType.LinkGraphics)
        {
            if (_currentPixels != null)
            {
                int bpp = _selectedAsset.Bpp > 0 ? _selectedAsset.Bpp : 3;
                if (_selectedAsset.Type == AssetType.LinkGraphics) bpp = 4;
                int bytesPerTile = SnesGraphics.BytesPerTile(bpp);
                int tilesWide = 16;
                int tilesHigh = _currentPixelH / 8;
                int tileCount = tilesWide * tilesHigh;

                var encoded = new byte[tileCount * bytesPerTile];
                for (int t = 0; t < tileCount; t++)
                {
                    int tx = (t % tilesWide) * 8;
                    int ty = (t / tilesWide) * 8;
                    var tile = new byte[64];
                    for (int py = 0; py < 8; py++)
                        for (int px = 0; px < 8; px++)
                        {
                            int si = (ty + py) * _currentPixelW + (tx + px);
                            if (si < _currentPixels.Length) tile[py * 8 + px] = _currentPixels[si];
                        }
                    var enc = SnesGraphics.EncodeTile(tile, bpp);
                    Array.Copy(enc, 0, encoded, t * bytesPerTile, bytesPerTile);
                }

                // For non-indexed assets, replace directly
                if (!_selectedAsset.IsIndexed || _selectedAsset.Type == AssetType.LinkGraphics)
                {
                    var old = _assetFile.GetAssetData(_selectedAsset.Index);
                    PushUndo("Edit sprite", _selectedAsset.Index, old);
                    _assetFile.SetAssetData(_selectedAsset.Index, encoded);
                }
            }
        }

        // If editing palettes, encode colors back
        if (_selectedAsset.Type == AssetType.Palette)
        {
            var colors = PaletteEditor.Colors;
            if (colors != null && colors.Length > 0)
            {
                var encoded = SnesPalette.EncodePalette(colors);
                var old = _assetFile.GetAssetData(_selectedAsset.Index);
                PushUndo("Edit palette", _selectedAsset.Index, old);
                _assetFile.SetAssetData(_selectedAsset.Index, encoded);
            }
        }
    }

    private void RefreshCurrentView()
    {
        if (_selectedAsset != null)
            LoadAssetIntoEditor(_selectedAsset, _selectedSubIndex);
    }

    // ===================== KEYBOARD SHORTCUTS =====================

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.O: Menu_Open(this, e); e.Handled = true; break;
                case Key.S: Menu_Save(this, e); e.Handled = true; break;
                case Key.Z: Undo(); e.Handled = true; break;
                case Key.Y: Redo(); e.Handled = true; break;
                case Key.E: Menu_ExportPng(this, e); e.Handled = true; break;
            }
        }
        base.OnKeyDown(e);
    }

    // ===================== EXPORT ALL =====================

    private void Menu_ExportAll(object sender, RoutedEventArgs e)
    {
        if (!_assetFile.IsLoaded) return;
        var dlg = new SaveFileDialog
        {
            Filter = "Directory|*.dir",
            FileName = "export_here",
            Title = "Select export directory (save in desired folder)"
        };
        if (dlg.ShowDialog() != true) return;

        string dir = Path.GetDirectoryName(dlg.FileName);
        int count = 0;
        for (int i = 0; i < AssetDatabase.AllAssets.Length; i++)
        {
            var asset = AssetDatabase.AllAssets[i];
            var data = _assetFile.GetAssetData(i);
            string path = Path.Combine(dir, $"{i:D3}_{asset.Name}.bin");
            File.WriteAllBytes(path, data);
            count++;
        }
        StatusText.Text = $"Exported {count} assets to {dir}";
        MessageBox.Show($"Exported {count} assets.", "Export Complete", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Menu_About(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "Zelda 3 Asset Editor\nFor zelda3_assets.dat (snesrev/zelda3 format)\n\nPart of the Triforge project.",
            "About", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_isModified)
        {
            var result = MessageBox.Show("You have unsaved changes. Save before closing?",
                "Unsaved Changes", MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
                Menu_Save(this, null);
            else if (result == MessageBoxResult.Cancel)
                e.Cancel = true;
        }
        _animTimer.Stop();
        base.OnClosing(e);
    }
}

// Helper types
record SubAssetRef(AssetInfo Asset, int SubIndex);
record UndoEntry(string Description, int AssetIndex, byte[] Data);
