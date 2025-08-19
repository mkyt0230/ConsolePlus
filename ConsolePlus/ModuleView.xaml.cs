using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;

namespace ConsolePlus;

public partial class ModuleView : UserControl, IDisposable
{
    private SerialPort? _port;
    private readonly StringBuilder _buffer = new();
    private CancellationTokenSource? _cts;

    public ModuleView()
    {
        InitializeComponent();

        // Defaults
        Utf8Radio.IsChecked = true;
        foreach (var b in new[] { 9600, 19200, 38400, 57600, 115200 })
            BaudBox.Items.Add(b.ToString());
        BaudBox.SelectedItem = "115200";
        foreach (var n in new[] { 7, 8 })
            DataBitsBox.Items.Add(n.ToString());
        DataBitsBox.SelectedItem = "8";
        foreach (var p in Enum.GetNames(typeof(Parity)))
            ParityBox.Items.Add(p);
        ParityBox.SelectedItem = Parity.None.ToString();
        foreach (var s in Enum.GetNames(typeof(StopBits)))
            StopBitsBox.Items.Add(s);
        StopBitsBox.SelectedItem = StopBits.One.ToString();

        Unloaded += (_, _) => Dispose();
    }

    public IList<string> AvailablePorts
    {
        get => PortBox.Items.OfType<string>().ToList();
        set
        {
            var selected = PortBox.SelectedItem as string;
            PortBox.Items.Clear();
            foreach (var p in value)
                PortBox.Items.Add(p);
            if (selected != null && value.Contains(selected))
                PortBox.SelectedItem = selected;
            else if (PortBox.Items.Count > 0)
                PortBox.SelectedIndex = 0;
        }
    }

    private void Append(string text)
    {
        Dispatcher.Invoke(() =>
        {
            // Update font size if changed
            if (double.TryParse(FontSizeBox.Text, out var fs) && fs > 0)
                Display.FontSize = fs;

            _buffer.Append(text);
            Display.Text = _buffer.ToString();
            Display.CaretIndex = Display.Text.Length;
            Display.ScrollToEnd();
        });
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        _buffer.Clear();
        Display.Clear();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var sfd = new SaveFileDialog
        {
            Title = "名前を付けて保存",
            Filter = "Text (*.txt)|*.txt|All files (*.*)|*.*",
            FileName = string.IsNullOrWhiteSpace(NameBox.Text) ? "log.txt" : NameBox.Text + ".txt"
        };
        if (sfd.ShowDialog() == true)
        {
            File.WriteAllText(sfd.FileName, Display.Text, Encoding.UTF8);
        }
    }

    private void ConnectToggle_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton tb)
        {
            try
            {
                OpenPort();
                tb.Content = "切断";
            }
            catch (Exception ex)
            {
                tb.IsChecked = false;
                tb.Content = "接続";
                MessageBox.Show($"接続に失敗しました: {ex.Message}", "ConsolePlus");
            }
        }
    }

    private void ConnectToggle_Unchecked(object sender, RoutedEventArgs e)
    {
        ClosePort();
        if (sender is ToggleButton tb) tb.Content = "接続";
    }

    private void OpenPort()
    {
        ClosePort();
        var portName = PortBox.SelectedItem as string ?? throw new InvalidOperationException("ポート未選択");
        var baud = int.Parse((string)BaudBox.SelectedItem!);
        var dataBits = int.Parse((string)DataBitsBox.SelectedItem!);
        var parity = Enum.Parse<Parity>((string)ParityBox.SelectedItem!);
        var stopBits = Enum.Parse<StopBits>((string)StopBitsBox.SelectedItem!);

        _port = new SerialPort(portName, baud, parity, dataBits, stopBits)
        {
            Encoding = Encoding.UTF8,
            NewLine = "\n"
        };
        _port.Open();
        _cts = new CancellationTokenSource();
        _ = Task.Run(() => ReadLoopAsync(_cts.Token));
    }

    private void ClosePort()
    {
        try { _cts?.Cancel(); } catch { }
        try { _port?.Close(); } catch { }
        try { _port?.Dispose(); } catch { }
        _port = null;
        _cts?.Dispose();
        _cts = null;
    }

    private enum EncMode { Ascii, Utf8, Hex }

    private EncMode GetMode()
    {
        return Dispatcher.Invoke(() =>
        {
            if (HexRadio.IsChecked == true) return EncMode.Hex;
            if (Utf8Radio.IsChecked == true) return EncMode.Utf8;
            return EncMode.Ascii;
        });
    }

    private async Task ReadLoopAsync(CancellationToken token)
    {
        var buf = new byte[4096];
        while (!token.IsCancellationRequested)
        {
            int n;
            try
            {
                n = await _port!.BaseStream.ReadAsync(buf, 0, buf.Length, token).ConfigureAwait(false);
            }
            catch { break; }
            if (n <= 0) break;

            var chunk = buf.AsSpan(0, n).ToArray();
            switch (GetMode())
            {
                case EncMode.Hex:
                    Append(string.Join(" ", chunk.Select(b => b.ToString("X2"))));
                    break;
                case EncMode.Utf8:
                    Append(Encoding.UTF8.GetString(chunk));
                    break;
                default:
                    Append(Encoding.ASCII.GetString(chunk));
                    break;
            }

            // UI update cadence is naturally throttled by dispatcher; 60fps target implied by UI thread
        }
    }

    private void Send_Click(object sender, RoutedEventArgs e) => SendCurrentLine();

    private void SendBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter)
        {
            e.Handled = true;
            SendCurrentLine();
        }
    }

    private void SendCurrentLine()
    {
        var line = SendBox.Text;
        SendBox.Clear();
        if (_port == null || !_port.IsOpen) return;

        try
        {
            if (HexRadio.IsChecked == true)
            {
                // Interpret as hex string: e.g., "01 0A FF"
                var bytes = ParseHex(line);
                _port.Write(bytes, 0, bytes.Length);
            }
            else if (Utf8Radio.IsChecked == true)
            {
                var bytes = Encoding.UTF8.GetBytes(line + "\n");
                _port.Write(bytes, 0, bytes.Length);
            }
            else
            {
                var bytes = Encoding.ASCII.GetBytes(line + "\r\n");
                _port.Write(bytes, 0, bytes.Length);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"送信に失敗しました: {ex.Message}", "ConsolePlus");
        }
    }

    private static byte[] ParseHex(string s)
    {
        var parts = s.Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var list = new List<byte>(parts.Length);
        foreach (var p in parts)
        {
            if (byte.TryParse(p, System.Globalization.NumberStyles.HexNumber, null, out var b))
                list.Add(b);
        }
        return list.ToArray();
    }

    public void Dispose()
    {
        ClosePort();
    }
}
