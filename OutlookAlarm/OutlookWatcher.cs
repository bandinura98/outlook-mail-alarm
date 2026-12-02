using System;
using System.Runtime.InteropServices;

namespace OutlookAlarm;

/// <summary>
/// Bilgisayardaki klasik Outlook programına (COM) bağlanıp gelen kutusundaki
/// okunmamış mail sayısını okur. Outlook kapalıysa arka planda kendisi başlatır.
/// </summary>
internal sealed class OutlookWatcher : IDisposable
{
    private const int OlFolderInbox = 6;
    private dynamic? _app;
    private dynamic? _inbox;

    public string? LastError { get; private set; }

    /// <returns>Okunmamış sayısı; Outlook'a ulaşılamazsa null.</returns>
    public int? ReadUnread()
    {
        try
        {
            if (_inbox == null)
            {
                EnsureOutlookRunning();
                var type = Type.GetTypeFromProgID("Outlook.Application")
                           ?? throw new InvalidOperationException("Klasik Outlook kurulu değil.");
                _app = Activator.CreateInstance(type);
                dynamic ns = _app!.GetNamespace("MAPI");
                _inbox = ns.GetDefaultFolder(OlFolderInbox);
            }
            int count = _inbox!.UnReadItemCount;
            LastError = null;
            return count;
        }
        catch (COMException ex) when ((uint)ex.HResult is 0x80010001 or 0x8001010A)
        {
            // Outlook meşgul (ör. açık bir iletişim kutusu) — bir sonraki turda tekrar dene
            LastError = "Outlook meşgul, bekleniyor...";
            return null;
        }
        catch (Exception ex)
        {
            // Outlook kapatılmış / bağlantı koptu: sıfırla, sonraki turda yeniden bağlan
            LastError = ex.Message;
            Release();
            return null;
        }
    }

    private DateTime _lastLaunch = DateTime.MinValue;

    // Click-to-Run Office'te COM, Outlook'u kendisi başlatamıyor: kapalıysa simge durumunda biz açalım.
    private void EnsureOutlookRunning()
    {
        if (System.Diagnostics.Process.GetProcessesByName("OUTLOOK").Length > 0) return;
        if (DateTime.Now - _lastLaunch < TimeSpan.FromSeconds(90)) throw new InvalidOperationException("Outlook açılıyor...");
        _lastLaunch = DateTime.Now;
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("outlook.exe")
        {
            UseShellExecute = true,
            WindowStyle = System.Diagnostics.ProcessWindowStyle.Minimized,
        });
        throw new InvalidOperationException("Outlook açılıyor...");
    }

    private void Release()
    {
        try { if (_inbox != null) Marshal.FinalReleaseComObject(_inbox); } catch { }
        try { if (_app != null) Marshal.FinalReleaseComObject(_app); } catch { }
        _inbox = null;
        _app = null;
    }

    public void Dispose() => Release();
}
