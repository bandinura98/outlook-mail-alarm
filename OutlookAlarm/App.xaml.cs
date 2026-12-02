using System;
using System.Linq;
using System.Threading;
using System.Windows;

namespace OutlookAlarm;

public partial class App : Application
{
    private const string MutexName = "OutlookAlarm_SingleInstance";
    private const string ShowEventName = "OutlookAlarm_ShowWindow";

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;

    private async void OnStartup(object sender, StartupEventArgs e)
    {
        // Sadece alarmı dene:  OutlookAlarm.exe --test 3
        int testIdx = Array.IndexOf(e.Args, "--test");
        if (testIdx >= 0)
        {
            int n = testIdx + 1 < e.Args.Length && int.TryParse(e.Args[testIdx + 1], out var c) ? c : 3;
            await FireOverlay.ShowAsync(n);
            Shutdown();
            return;
        }

        // Tek örnek: ikinci kez açılırsa, çalışan pencereyi öne getir.
        _mutex = new Mutex(true, MutexName, out bool first);
        if (!first)
        {
            try { EventWaitHandle.OpenExisting(ShowEventName).Set(); } catch { }
            Shutdown();
            return;
        }

        bool startHidden = e.Args.Contains("--tray");
        var window = new MainWindow(startHidden);
        window.Show();

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        var listener = new Thread(() =>
        {
            while (_showEvent.WaitOne())
                Dispatcher.Invoke(window.ShowFromTray);
        }) { IsBackground = true };
        listener.Start();
    }
}
