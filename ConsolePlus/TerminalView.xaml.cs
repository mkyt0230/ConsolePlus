using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ConsolePlus;

public partial class TerminalView : UserControl, IDisposable
{
    private Process? _proc;
    private readonly StringBuilder _buffer = new();
    private CancellationTokenSource? _cts;

    public TerminalView()
    {
        InitializeComponent();
        Unloaded += (_, _) => StopShell();
    }

    public void StartShell(string exePath)
    {
        StopShell();

        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        };

        _proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
        _proc.Exited += (_, _) => AppendLine("[process exited]");
        _proc.Start();

        _cts = new CancellationTokenSource();
        _ = PumpAsync(_proc.StandardOutput, _cts.Token);
        _ = PumpAsync(_proc.StandardError, _cts.Token);
    }

    public void StopShell()
    {
        try
        {
            _cts?.Cancel();
            if (_proc is { HasExited: false })
            {
                try { _proc.StandardInput.WriteLine("exit"); _proc.StandardInput.Flush(); }
                catch { /* ignore */ }
                _proc.Kill(true);
            }
        }
        catch { /* ignore */ }
        finally
        {
            _proc?.Dispose();
            _proc = null;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private async Task PumpAsync(System.IO.TextReader reader, CancellationToken token)
    {
        var buf = new char[2048];
        while (!token.IsCancellationRequested)
        {
            int n;
            try { n = await reader.ReadAsync(buf, 0, buf.Length).ConfigureAwait(false); }
            catch { break; }
            if (n <= 0) break;
            Append(new string(buf, 0, n));
        }
    }

    private void Append(string text)
    {
        Dispatcher.Invoke(() =>
        {
            _buffer.Append(text);
            Output.Text = _buffer.ToString();
            Output.CaretIndex = Output.Text.Length;
            Output.ScrollToEnd();
        });
    }

    private void AppendLine(string line) => Append(line + Environment.NewLine);

    private void Send_Click(object sender, RoutedEventArgs e) => SendInputLine();

    private void Input_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter)
        {
            e.Handled = true;
            SendInputLine();
        }
    }

    private void SendInputLine()
    {
        var line = Input.Text;
        Input.Clear();
        if (_proc is { HasExited: false })
        {
            try
            {
                _proc.StandardInput.WriteLine(line);
                _proc.StandardInput.Flush();
            }
            catch
            {
                AppendLine("[failed to write to process]");
            }
        }
    }

    public void Clear()
    {
        _buffer.Clear();
        Output.Clear();
    }

    public void Dispose()
    {
        StopShell();
    }
}

