using System;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media.SpeechSynthesis;

namespace OutlookAlarm;

/// <summary>Bildirim melodisi + Windows'un Türkçe sesiyle anons.</summary>
internal static class AlarmSound
{
    private static readonly Lazy<byte[]> Jingle = new(BuildJingle);
    private static SoundPlayer? _player;
    private static CancellationTokenSource? _cts;

    public static async Task PlayAsync(int count)
    {
        Stop();
        var cts = _cts = new CancellationTokenSource();

        Play(Jingle.Value);
        var speech = SynthesizeAsync("Mail geldi! Açılmamış mailiniz var.");
        try { await Task.Delay(2900, cts.Token); } catch (TaskCanceledException) { return; }

        byte[]? wav = await speech;
        if (wav != null && !cts.IsCancellationRequested) Play(wav);
    }

    public static void Stop()
    {
        _cts?.Cancel();
        _player?.Stop();
    }

    private static void Play(byte[] wav)
    {
        _player?.Stop();
        _player = new SoundPlayer(new MemoryStream(wav));
        _player.Play(); // asenkron
    }

    private static async Task<byte[]?> SynthesizeAsync(string text)
    {
        try
        {
            using var synth = new SpeechSynthesizer();
            var tr = SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Language.StartsWith("tr", StringComparison.OrdinalIgnoreCase));
            if (tr != null) synth.Voice = tr;
            using var stream = await synth.SynthesizeTextToStreamAsync(text);
            using var input = stream.AsStreamForRead();
            using var ms = new MemoryStream();
            await input.CopyToAsync(ms);
            return ms.ToArray();
        }
        catch
        {
            return null;
        }
    }

    // E5 G5 B5 E6 B5 E6 G6, iki kez
    private static byte[] BuildJingle()
    {
        const int rate = 44100;
        double[] notes = { 659, 784, 988, 1319, 988, 1319, 1568 };
        int total = (int)(rate * 3.0);
        var buf = new double[total];
        for (int rep = 0; rep < 2; rep++)
            for (int i = 0; i < notes.Length; i++)
            {
                double f = notes[i];
                int start = (int)((rep * 1.4 + i * 0.13) * rate);
                for (int n = 0; n < (int)(0.45 * rate) && start + n < total; n++)
                {
                    double t = (double)n / rate;
                    double env = Math.Min(1, t / 0.01) * Math.Exp(-t * 9);
                    double tri = 2 / Math.PI * Math.Asin(Math.Sin(2 * Math.PI * f * t));
                    buf[start + n] += env * (0.6 * tri + 0.3 * Math.Sin(4 * Math.PI * f * t));
                }
            }
        double peak = buf.Max(Math.Abs);

        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        int dataLen = total * 2;
        w.Write("RIFF"u8); w.Write(36 + dataLen); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1);
        w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(dataLen);
        foreach (double x in buf) w.Write((short)(x / peak * 30000));
        w.Flush();
        return ms.ToArray();
    }
}
