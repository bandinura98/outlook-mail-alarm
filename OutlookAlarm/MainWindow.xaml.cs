using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace OutlookAlarm;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly OutlookWatcher _outlook = new();
    private readonly TrayIcon _tray;

    private int? _lastCount;
    private bool _alarmRunning;
    private bool _reallyExit;
    private bool _balloonShown;

    public MainWindow(bool startHidden)
    {
        InitializeComponent();
        _tray = new TrayIcon(this);
        _poll.Tick += async (_, _) => await PollAsync();
        Loaded += async (_, _) =>
        {
            if (startHidden) { _balloonShown = true; HideToTray(); }
            _poll.Start();
            await PollAsync();
        };
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized) { WindowState = WindowState.Normal; HideToTray(); }
        };
    }

    private async Task PollAsync()
    {
        if (_alarmRunning) return;
        int? count = _outlook.ReadUnread();
        _tray.SetCount(count);

        if (count is null)
        {
            CountText.Text = "–";
            StatusText.Text = "⚠ Outlook'a bağlanılamadı, tekrar deneniyor... " + _outlook.LastError;
            return;
        }

        CountText.Text = count.Value.ToString();
        if (_lastCount is int last && count > last)
        {
            _lastCount = count;
            StatusText.Text = $"🔥 YENİ MAİL! ({DateTime.Now:HH:mm:ss})";
            await RunAlarmAsync(count.Value);
        }
        _lastCount = count;
        StatusText.Text = $"✅ Klasik Outlook dinleniyor — son kontrol {DateTime.Now:HH:mm:ss}";
    }

    private async Task RunAlarmAsync(int count)
    {
        if (_alarmRunning) return;
        _alarmRunning = true;
        try { await FireOverlay.ShowAsync(count); }
        finally { _alarmRunning = false; }
    }

    public Task TestAlarmAsync() => RunAlarmAsync(_lastCount ?? 3);

    private async void Test_Click(object sender, RoutedEventArgs e) => await TestAlarmAsync();
    private void Hide_Click(object sender, RoutedEventArgs e) => HideToTray();

    private void OpenOutlook_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo("outlook.exe") { UseShellExecute = true }); }
        catch (Exception ex) { StatusText.Text = "Outlook açılamadı: " + ex.Message; }
    }

    // ------------------------------------------------------------ tepsi
    public void HideToTray()
    {
        Hide();
        if (!_balloonShown)
        {
            _balloonShown = true;
            _tray.Balloon("Outlook Mail Alarmı",
                "Arka planda dinlemeye devam ediyorum. Açmak için sağ alttaki simgeye tıklayın.");
        }
    }

    public void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    public void ExitApp()
    {
        _reallyExit = true;
        _poll.Stop();
        _tray.Dispose();
        _outlook.Dispose();
        Close();
        Application.Current.Shutdown();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_reallyExit)
        {
            e.Cancel = true;   // X'e basınca kapanmasın, tepsiye düşsün
            HideToTray();
        }
        base.OnClosing(e);
    }
}
