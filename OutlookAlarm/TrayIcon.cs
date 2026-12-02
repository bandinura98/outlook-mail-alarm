using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace OutlookAlarm;

/// <summary>Sağ alttaki bildirim alanı (sistem tepsisi) simgesi ve menüsü.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private IntPtr _hIcon;
    private int? _shownCount = -1;

    public TrayIcon(MainWindow window)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("📬 Outlook'u göster", null, (_, _) => window.ShowFromTray());
        menu.Items.Add("🔥 Alarmı test et", null, async (_, _) => await window.TestAlarmAsync());

        var startup = new Forms.ToolStripMenuItem("Windows açılınca başlat")
        {
            Checked = AutoStart.IsEnabled,
            CheckOnClick = true,
        };
        startup.CheckedChanged += (_, _) => AutoStart.Set(startup.Checked);
        menu.Items.Add(startup);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Çıkış", null, (_, _) => window.ExitApp());

        _icon = new Forms.NotifyIcon { ContextMenuStrip = menu, Visible = true };
        _icon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) window.ShowFromTray(); };
        SetCount(null);
    }

    public void Balloon(string title, string text) =>
        _icon.ShowBalloonTip(5000, title, text, Forms.ToolTipIcon.Info);

    /// <summary>Simgeyi zarf + okunmamış sayısı rozeti olarak çizer.</summary>
    public void SetCount(int? count)
    {
        if (count == _shownCount) return;
        _shownCount = count;

        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            var body = count is null ? Color.FromArgb(140, 140, 140) : Color.FromArgb(255, 120, 0);
            using (var b = new SolidBrush(body)) g.FillRectangle(b, 1, 7, 30, 21);
            using (var pen = new Pen(Color.White, 2.6f) { LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(2, 8), new PointF(16, 19), new PointF(30, 8) });

            if (count > 0)
            {
                string s = count > 99 ? "99" : count.Value.ToString();
                using var red = new SolidBrush(Color.FromArgb(220, 0, 0));
                g.FillEllipse(red, 13, 0, 19, 19);
                using var f = new Font("Segoe UI", s.Length > 1 ? 10f : 12f, FontStyle.Bold, GraphicsUnit.Pixel);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(s, f, Brushes.White, new RectangleF(13, 0, 19, 19), sf);
            }
        }

        IntPtr h = bmp.GetHicon();
        _icon.Icon = Icon.FromHandle(h);
        if (_hIcon != IntPtr.Zero) DestroyIcon(_hIcon);
        _hIcon = h;

        _icon.Text = count is null
            ? "Outlook Mail Alarmı — giriş bekleniyor"
            : $"Outlook Mail Alarmı — {count} okunmamış mail";
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        if (_hIcon != IntPtr.Zero) DestroyIcon(_hIcon);
    }

    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr h);
}

/// <summary>Windows açılışında otomatik başlatma (HKCU\...\Run).</summary>
internal static class AutoStart
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "OutlookAlarm";

    public static bool IsEnabled
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            return k?.GetValue(Name) is string;
        }
    }

    public static void Set(bool on)
    {
        using var k = Registry.CurrentUser.OpenSubKey(Key, writable: true) ?? Registry.CurrentUser.CreateSubKey(Key);
        if (on) k.SetValue(Name, $"\"{Environment.ProcessPath}\" --tray");
        else k.DeleteValue(Name, throwOnMissingValue: false);
    }
}
