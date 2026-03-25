using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LongYinEditor.Models;
using LongYinEditor.Services;

namespace LongYinEditor.Views;

public partial class MemoryEditorView : UserControl
{
    private readonly MemoryEditorService _memService = new();
    private readonly ObservableCollection<MemoryEntry> _memoryEntries = new();
    private List<nint> _scanResults = new();
    private bool _isFirstScan = true;

    public MemoryEditorView()
    {
        InitializeComponent();
        MemoryGrid.ItemsSource = _memoryEntries;
        _memService.OnValuesRefreshed += () => Dispatcher.Invoke(() => MemoryGrid.Items.Refresh());
        LanguageService.LanguageChanged += ApplyLanguage;
        ApplyLanguage();
    }

    public void ApplyLanguage()
    {
        var L = (string key) => LanguageService.Get(key);

        // Process section
        ProcessStatusText.Text = _memService.IsAttached
            ? (_memService.ProcessStatus ?? L("status.attached"))
            : L("mem.not_attached");
        AttachButton.Content = L("mem.attach");
        DetachButton.Content = L("mem.detach");

        // Memory values
        MemValuesHeader.Text = L("mem.values_title");
        MemColName.Header = L("mem.col_name");
        MemColCategory.Header = L("mem.col_category");
        MemColAddress.Header = L("mem.col_address");
        MemColCurrent.Header = L("mem.col_current");
        MemColNew.Header = L("mem.col_new");
        MemColLock.Header = L("mem.col_lock");

        // Scanner
        ScannerHeader.Text = L("mem.scanner_title");
        ScannerDesc.Text = L("mem.scanner_desc");
        ScanTypeLabel.Text = L("mem.type");
        ScanValueLabel.Text = L("mem.value");
        ScanLabelLabel.Text = L("mem.label");
        FirstScanButton.Content = L("mem.first_scan");
        NextScanButton.Content = L("mem.next_scan");
        ResetScanButton.Content = L("mem.reset");
        AddSelectedButton.Content = L("mem.add_selected");

        // Manual entry
        ManualLabel.Text = L("mem.manual");
        ManualNameLabel.Text = L("mem.name");
        ManualAddButton.Content = L("mem.add");

        // Bottom
        WriteAllButton.Content = L("mem.write_all");

        // Update scan result count text if no results
        if (_scanResults.Count == 0)
            ScanResultCount.Text = L("mem.no_results");
    }

    private void Attach_Click(object sender, RoutedEventArgs e)
    {
        var result = _memService.Attach();
        ProcessStatusText.Text = _memService.ProcessStatus ?? "Unknown";
        StatusDot.Fill = result ? new SolidColorBrush(Color.FromRgb(0x2e, 0xcc, 0x71))
                                : new SolidColorBrush(Color.FromRgb(0xe7, 0x4c, 0x3c));
        AttachButton.IsEnabled = !result;
        DetachButton.IsEnabled = result;
        _memService.RegisterEntries(_memoryEntries);
        SetStatus(result
            ? LanguageService.Get("status.attached")
            : (_memService.ProcessStatus ?? LanguageService.Get("status.attach_failed")));
    }

    private void Detach_Click(object sender, RoutedEventArgs e)
    {
        _memService.Detach();
        ProcessStatusText.Text = LanguageService.Get("mem.not_attached");
        StatusDot.Fill = new SolidColorBrush(Color.FromRgb(0xe7, 0x4c, 0x3c));
        AttachButton.IsEnabled = true;
        DetachButton.IsEnabled = false;
        SetStatus(LanguageService.Get("status.detached"));
    }

    private void FirstScan_Click(object sender, RoutedEventArgs e)
    {
        if (!_memService.IsAttached)
        {
            MessageBox.Show(LanguageService.Get("dlg.not_attached_msg"),
                LanguageService.Get("dlg.not_attached_title"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var valueText = ScanValueBox.Text.Trim();
        if (string.IsNullOrEmpty(valueText)) return;

        SetStatus(LanguageService.Get("status.scanning"));

        var isFloat = ScanTypeCombo.SelectedIndex == 1;

        if (isFloat)
        {
            if (!float.TryParse(valueText, out var floatVal)) return;
            _scanResults = _memService.ScanForFloat(floatVal, maxResults: 5000);
        }
        else
        {
            if (!int.TryParse(valueText, out var intVal)) return;
            _scanResults = _memService.ScanForInt32(intVal, maxResults: 5000);
        }

        _isFirstScan = false;
        NextScanButton.IsEnabled = true;
        UpdateScanResultsUI();
        SetStatus(string.Format(LanguageService.Get("status.first_scan_done"), _scanResults.Count));
    }

    private void NextScan_Click(object sender, RoutedEventArgs e)
    {
        if (_isFirstScan || _scanResults.Count == 0) return;

        var valueText = ScanValueBox.Text.Trim();
        if (string.IsNullOrEmpty(valueText)) return;

        var isFloat = ScanTypeCombo.SelectedIndex == 1;

        if (isFloat)
        {
            if (!float.TryParse(valueText, out var floatVal)) return;
            _scanResults = _memService.FilterScanFloat(_scanResults, floatVal);
        }
        else
        {
            if (!int.TryParse(valueText, out var intVal)) return;
            _scanResults = _memService.FilterScanInt32(_scanResults, intVal);
        }

        UpdateScanResultsUI();
        SetStatus(string.Format(LanguageService.Get("status.next_scan_done"), _scanResults.Count));
    }

    private void ResetScan_Click(object sender, RoutedEventArgs e)
    {
        _scanResults.Clear();
        _isFirstScan = true;
        NextScanButton.IsEnabled = false;
        ScanResultsList.Items.Clear();
        ScanResultCount.Text = LanguageService.Get("mem.no_results");
        SetStatus(LanguageService.Get("status.scan_reset"));
    }

    private void UpdateScanResultsUI()
    {
        ScanResultsList.Items.Clear();
        ScanResultCount.Text = string.Format(LanguageService.Get("status.addr_found"), _scanResults.Count);

        var isFloat = ScanTypeCombo.SelectedIndex == 1;
        foreach (var addr in _scanResults.Take(200))
        {
            string valueDisplay;
            if (isFloat)
                valueDisplay = _memService.ReadFloat(addr).ToString("F2");
            else
                valueDisplay = _memService.ReadInt32(addr).ToString();

            ScanResultsList.Items.Add($"0x{addr:X} = {valueDisplay}");
        }

        if (_scanResults.Count > 200)
            ScanResultsList.Items.Add($"... and {_scanResults.Count - 200} more");
    }

    private void AddToTable_Click(object sender, RoutedEventArgs e)
    {
        if (ScanResultsList.SelectedItem is not string selected) return;

        var parts = selected.Split(new[] { " = " }, StringSplitOptions.None);
        if (parts.Length < 1) return;

        var addrStr = parts[0].Replace("0x", "").Trim();
        if (!long.TryParse(addrStr, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var addr))
            return;

        var isFloat = ScanTypeCombo.SelectedIndex == 1;
        var label = string.IsNullOrWhiteSpace(ScanLabelBox.Text)
            ? $"Scanned_{addrStr}"
            : ScanLabelBox.Text;

        var entry = new MemoryEntry
        {
            DisplayName = label,
            Category = "Scanned",
            Address = (nint)addr,
            ValueType = isFloat ? typeof(float) : typeof(int),
            CurrentValue = parts.Length > 1 ? parts[1] : "?"
        };

        _memoryEntries.Add(entry);
        _memService.RegisterEntries(_memoryEntries);
        SetStatus(string.Format(LanguageService.Get("status.added_addr"), label, addr.ToString("X")));
    }

    private void AddManualAddress_Click(object sender, RoutedEventArgs e)
    {
        var addrStr = ManualAddressBox.Text.Trim().Replace("0x", "").Replace("0X", "");
        if (!long.TryParse(addrStr, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var addr))
        {
            MessageBox.Show(LanguageService.Get("dlg.invalid_addr"), "Error",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var name = string.IsNullOrWhiteSpace(ManualNameBox.Text)
            ? $"Addr_{addrStr}" : ManualNameBox.Text;

        var typeIndex = ManualTypeCombo.SelectedIndex;
        var valueType = typeIndex switch
        {
            1 => typeof(float),
            2 => typeof(long),
            3 => typeof(double),
            _ => typeof(int)
        };

        var entry = new MemoryEntry
        {
            DisplayName = name,
            Category = "Manual",
            Address = (nint)addr,
            ValueType = valueType,
            CurrentValue = _memService.IsAttached ? _memService.ReadEntry(new MemoryEntry { Address = (nint)addr, ValueType = valueType }) : "?"
        };

        _memoryEntries.Add(entry);
        _memService.RegisterEntries(_memoryEntries);
        ManualAddressBox.Clear();
        ManualNameBox.Clear();
        SetStatus(string.Format(LanguageService.Get("status.added_addr"), name, addr.ToString("X")));
    }

    private void WriteAllValues_Click(object sender, RoutedEventArgs e)
    {
        if (!_memService.IsAttached)
        {
            MessageBox.Show(LanguageService.Get("dlg.not_attached_msg"),
                LanguageService.Get("dlg.not_attached_title"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        int written = 0;
        foreach (var entry in _memoryEntries)
        {
            if (!string.IsNullOrWhiteSpace(entry.NewValue) && entry.Address != nint.Zero)
            {
                if (_memService.WriteEntry(entry, entry.NewValue))
                    written++;
            }
        }

        SetStatus(string.Format(LanguageService.Get("status.written"), written));
    }

    private void SetStatus(string message)
    {
        if (Window.GetWindow(this) is MainWindow mainWindow)
            mainWindow.SetStatus(message);
    }
}
