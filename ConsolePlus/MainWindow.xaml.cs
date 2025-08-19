using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ConsolePlus;

public partial class MainWindow : Window
{
    private readonly List<ModuleView> _moduleViews = new();
    private readonly List<string> _ports = new();
    private (int rows, int cols) _layout = (1, 1);

    public MainWindow()
    {
        InitializeComponent();
        Title = "ConsolePlus - Serial Grid";
        Loaded += (_, _) => InitUiDefaults();
        Closing += (_, _) => Cleanup();
    }

    private void InitUiDefaults()
    {
        // Defaults: DisplayCount=1, Layout=1x1
        DisplayCountBox.SelectedIndex = 0; // 1
        // Select layout 1x1
        LayoutBox.SelectedIndex = 0;
        ScanPorts();
        BuildGrid();
    }

    private void Cleanup()
    {
        foreach (var mv in _moduleViews)
            mv.Dispose();
    }

    private void Scan_Click(object sender, RoutedEventArgs e)
    {
        ScanPorts();
        // Push ports to all modules
        foreach (var mv in _moduleViews)
            mv.AvailablePorts = _ports;
    }

    private void ScanPorts()
    {
        _ports.Clear();
        try
        {
            _ports.AddRange(SerialPort.GetPortNames().OrderBy(n => n));
        }
        catch { /* ignore */ }
    }

    private void DisplayCountBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        BuildGrid();
    }

    private void LayoutBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _layout = LayoutFromSelection();
        ApplyLayout();
    }

    private (int rows, int cols) LayoutFromSelection()
    {
        var item = (ComboBoxItem?)LayoutBox.SelectedItem;
        var tag = (string?)item?.Tag ?? "1x1";
        return tag switch
        {
            "2x1" => (1, 2),
            "1x2" => (2, 1),
            "2x2" => (2, 2),
            "1x3" => (3, 1),
            "2x3" => (3, 2),
            "3x1" => (1, 3),
            "3x2" => (2, 3),
            _ => (1, 1)
        };
    }

    private int SelectedDisplayCount()
    {
        var item = (ComboBoxItem?)DisplayCountBox.SelectedItem;
        if (item?.Content is string s && int.TryParse(s, out var n)) return n;
        return 1;
    }

    private void BuildGrid()
    {
        var desired = SelectedDisplayCount();
        // Adjust module views count
        while (_moduleViews.Count < desired)
        {
            var mv = new ModuleView { Margin = new Thickness(4) };
            mv.AvailablePorts = _ports;
            _moduleViews.Add(mv);
        }
        while (_moduleViews.Count > desired)
        {
            var last = _moduleViews[^1];
            last.Dispose();
            _moduleViews.RemoveAt(_moduleViews.Count - 1);
        }
        ApplyLayout();
    }

    private void ApplyLayout()
    {
        var (rows, cols) = LayoutFromSelection();
        _layout = (rows, cols);
        ModuleGrid.Rows = rows;
        ModuleGrid.Columns = cols;
        ModuleGrid.Children.Clear();
        // Fill cells in order; excess cells remain empty
        foreach (var mv in _moduleViews)
            ModuleGrid.Children.Add(mv);
    }
}
