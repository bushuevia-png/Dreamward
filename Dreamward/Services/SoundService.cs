using System;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using Dreamward.Models;

namespace Dreamward.Services;

/// <summary>
/// Автономный звуковой движок (8-битные SFX + фоновая музыка для 5 локаций).
/// Использует WPF MediaPlayer с генерацией WAV во временную папку — музыка и звуки
/// текста/шагов воспроизводятся одновременно без внешних файлов.
/// </summary>
public static class SoundService
{
    private const int SampleRate = 22050;
    private static readonly string AudioCacheDir = Path.Combine(Path.GetTempPath(), "dreamward_audio");
    private static readonly ConcurrentDictionary<string, Uri> FileCache = new();

    private static MediaPlayer? _bgmPlayer;
    private static MediaPlayer? _sfxPlayer;
    private static MediaPlayer? _blipPlayer;
    private static LocationType? _currentMusicLocation;

    private static double _musicVolume = 0.25;
    private static double _sfxVolume = 0.50;

    public static double MusicVolume
    {
        get => _musicVolume;
        set
        {
            _musicVolume = Math.Clamp(value, 0.0, 1.0);
            Dispatch(() =>
            {
                if (_bgmPlayer is not null)
                    _bgmPlayer.Volume = _musicVolume;
            });
        }
    }

    public static double SfxVolume
    {
        get => _sfxVolume;
        set
        {
            _sfxVolume = Math.Clamp(value, 0.0, 1.0);
            Dispatch(() =>
            {
                if (_sfxPlayer is not null)
                    _sfxPlayer.Volume = _sfxVolume;
                if (_blipPlayer is not null)
                    _blipPlayer.Volume = _sfxVolume * 0.65;
            });
        }
    }

    public static bool IsMuted { get; set; }

    public static void PlayStep() => PlaySfx("step", () => GenerateTone(165, 0.04, 0.14, WaveType.Triangle));
    public static void PlayTextBlip() => PlayBlip("blip", () => GenerateTone(460, 0.032, 0.16, WaveType.Square));
    public static void PlayMenuMove() => PlaySfx("menu_move", () => GenerateTone(580, 0.035, 0.18, WaveType.Square));
    public static void PlayMenuSelect() => PlaySfx("menu_select", () => GenerateArpeggio(new[] { 660.0, 990.0 }, 0.035, 0.20));
    public static void PlayMenuCancel() => PlaySfx("menu_cancel", () => GenerateTone(320, 0.055, 0.18, WaveType.Square));
    public static void PlayInteract() => PlaySfx("interact", () => GenerateTone(660, 0.07, 0.18, WaveType.Square));
    public static void PlaySave() => PlaySfx("save", () => GenerateArpeggio(new[] { 523.25, 659.25, 783.99, 1046.5 }, 0.08, 0.22));
    public static void PlayHit() => PlaySfx("hit", () => GenerateNoiseBurst(0.11, 0.25));
    public static void PlayHeal() => PlaySfx("heal", () => GenerateArpeggio(new[] { 440.0, 554.37, 659.25 }, 0.07, 0.18));
    public static void PlayBattleStart() => PlaySfx("battle", () => GenerateArpeggio(new[] { 440.0, 293.66, 220.0 }, 0.09, 0.22));
    public static void PlayAlert() => PlaySfx("alert", () => GenerateTone(880, 0.09, 0.20, WaveType.Square));
    public static void PlayTransition() => PlaySfx("transition", () => GenerateSweep(320, 90, 0.22, 0.16));

    public static void PlayLocationMusic(LocationType location)
    {
        if (IsMuted)
        {
            StopMusic();
            return;
        }

        if (_currentMusicLocation == location && _bgmPlayer is not null)
            return;

        _currentMusicLocation = location;
        string key = $"bgm_{location}";

        Dispatch(() =>
        {
            try
            {
                Uri uri = ResolveLocationMusicUri(location, key);
                if (_bgmPlayer is null)
                {
                    _bgmPlayer = new MediaPlayer { Volume = _musicVolume };
                    _bgmPlayer.MediaEnded += (_, _) =>
                    {
                        if (!IsMuted && _bgmPlayer is not null)
                        {
                            _bgmPlayer.Position = TimeSpan.Zero;
                            _bgmPlayer.Play();
                        }
                    };
                }
                _bgmPlayer.Stop();
                _bgmPlayer.Open(uri);
                _bgmPlayer.Play();
            }
            catch
            {
                // Безопасное игнорирование в среде без аудиодрайвера (автотесты)
            }
        });
    }

    public static void StopMusic()
    {
        _currentMusicLocation = null;
        Dispatch(() =>
        {
            try { _bgmPlayer?.Stop(); } catch { }
        });
    }

    private static void PlaySfx(string key, Func<byte[]> generator)
    {
        if (IsMuted) return;
        Dispatch(() =>
        {
            try
            {
                Uri uri = GetOrCreateWavUri(key, generator);
                _sfxPlayer ??= new MediaPlayer { Volume = _sfxVolume };
                _sfxPlayer.Stop();
                _sfxPlayer.Open(uri);
                _sfxPlayer.Play();
            }
            catch { }
        });
    }

    private static void PlayBlip(string key, Func<byte[]> generator)
    {
        if (IsMuted) return;
        Dispatch(() =>
        {
            try
            {
                Uri uri = GetOrCreateWavUri(key, generator);
                _blipPlayer ??= new MediaPlayer { Volume = _sfxVolume * 0.65 };
                _blipPlayer.Stop();
                _blipPlayer.Open(uri);
                _blipPlayer.Play();
            }
            catch { }
        });
    }

    private static void Dispatch(Action action)
    {
        var app = Application.Current;
        if (app is null) return;
        if (app.Dispatcher.CheckAccess())
            action();
        else
            app.Dispatcher.BeginInvoke(action);
    }

    private static Uri ResolveLocationMusicUri(LocationType location, string fallbackKey)
    {
        string baseName = location switch
        {
            LocationType.WhiteNook => "white_nook",
            LocationType.PaperForest => "paper_forest",
            LocationType.SugarBeach => "sugar_beach",
            LocationType.ToyParking => "toy_parking",
            LocationType.ShadowCastle => "shadow_castle",
            _ => "white_nook"
        };

        string musicDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Music");
        foreach (string ext in new[] { ".mp3", ".wav", ".wma" })
        {
            string customPath = Path.Combine(musicDir, baseName + ext);
            if (File.Exists(customPath))
            {
                return new Uri(customPath, UriKind.Absolute);
            }
        }

        return GetOrCreateWavUri(fallbackKey, () => GenerateLocationMusic(location));
    }

    private static Uri GetOrCreateWavUri(string key, Func<byte[]> generator)
    {
        return FileCache.GetOrAdd(key, k =>
        {
            Directory.CreateDirectory(AudioCacheDir);
            string path = Path.Combine(AudioCacheDir, $"{k}.wav");
            if (!File.Exists(path))
            {
                File.WriteAllBytes(path, generator());
            }
            return new Uri(path, UriKind.Absolute);
        });
    }

    private enum WaveType { Square, Triangle, Sine }

    /// <summary>
    /// Генерирует атмосферные зацикленные мелодии в духе OMORI для каждой из 5 локаций.
    /// </summary>
    private static byte[] GenerateLocationMusic(LocationType location)
    {
        (double[] notes, double tempoSec, WaveType wave, double vol) = location switch
        {
            // White Nook: тихий, минималистичный, слегка отстранённый гул / колыбельная
            LocationType.WhiteNook => (
                new[] { 261.63, 0, 329.63, 0, 293.66, 0, 246.94, 0, 261.63, 0, 0, 0, 196.00, 0, 0, 0 },
                0.38, WaveType.Sine, 0.22),

            // Paper Forest: лёгкая воздушная мелодия в духе Headspace
            LocationType.PaperForest => (
                new[] { 392.00, 440.00, 493.88, 587.33, 523.25, 493.88, 440.00, 392.00,
                        329.63, 392.00, 440.00, 523.25, 493.88, 440.00, 392.00, 0 },
                0.28, WaveType.Triangle, 0.20),

            // Sugar Beach: мягкая тёплая пентатоника
            LocationType.SugarBeach => (
                new[] { 523.25, 0, 659.25, 587.33, 523.25, 440.00, 392.00, 0,
                        440.00, 523.25, 587.33, 659.25, 587.33, 0, 523.25, 0 },
                0.26, WaveType.Sine, 0.20),

            // Toy Parking: задумчивая низкая мелодия
            LocationType.ToyParking => (
                new[] { 220.00, 261.63, 246.94, 220.00, 196.00, 0, 220.00, 246.94,
                        261.63, 220.00, 196.00, 164.81, 196.00, 0, 0, 0 },
                0.32, WaveType.Triangle, 0.20),

            // Shadow Castle: напряжённая готическая тема в миноре
            LocationType.ShadowCastle => (
                new[] { 146.83, 174.61, 220.00, 207.65, 196.00, 174.61, 164.81, 0,
                        146.83, 164.81, 174.61, 220.00, 233.08, 220.00, 174.61, 0 },
                0.30, WaveType.Square, 0.10),

            _ => (new[] { 261.63, 0 }, 0.4, WaveType.Sine, 0.18)
        };

        int perNote = (int)(SampleRate * tempoSec);
        short[] pcm = new short[perNote * notes.Length];

        for (int n = 0; n < notes.Length; n++)
        {
            double freq = notes[n];
            for (int i = 0; i < perNote; i++)
            {
                if (freq <= 0)
                {
                    pcm[n * perNote + i] = 0;
                    continue;
                }

                double t = (double)i / SampleRate;
                double progress = (double)i / perNote;
                // Мягкая атака и затухание, чтобы не было щелчков на стыках нот
                double attack = Math.Min(1.0, progress * 12.0);
                double release = Math.Min(1.0, (1.0 - progress) * 4.5);
                double env = attack * release;

                double phase = 2 * Math.PI * freq * t;
                double sample = wave switch
                {
                    WaveType.Square => Math.Sin(phase) >= 0 ? 1.0 : -1.0,
                    WaveType.Triangle => 2.0 / Math.PI * Math.Asin(Math.Sin(phase)),
                    _ => Math.Sin(phase)
                };

                // Лёгкий басовый подтон на сильную долю
                double pad = 0.25 * Math.Sin(Math.PI * freq * t);
                pcm[n * perNote + i] = (short)((sample * 0.8 + pad) * env * vol * short.MaxValue);
            }
        }

        return BuildWav(pcm);
    }

    private static byte[] GenerateTone(double freq, double durationSec, double volume, WaveType wave)
    {
        int samples = (int)(SampleRate * durationSec);
        short[] pcm = new short[samples];
        for (int i = 0; i < samples; i++)
        {
            double t = (double)i / SampleRate;
            double env = 1.0 - (double)i / samples;
            double phase = 2 * Math.PI * freq * t;
            double sample = wave switch
            {
                WaveType.Square => Math.Sin(phase) >= 0 ? 1.0 : -1.0,
                WaveType.Triangle => 2.0 / Math.PI * Math.Asin(Math.Sin(phase)),
                _ => Math.Sin(phase)
            };
            pcm[i] = (short)(sample * env * volume * short.MaxValue);
        }
        return BuildWav(pcm);
    }

    private static byte[] GenerateArpeggio(double[] freqs, double noteDurationSec, double volume)
    {
        int perNote = (int)(SampleRate * noteDurationSec);
        short[] pcm = new short[perNote * freqs.Length];
        for (int n = 0; n < freqs.Length; n++)
        {
            for (int i = 0; i < perNote; i++)
            {
                double t = (double)i / SampleRate;
                double env = 1.0 - (double)i / perNote;
                double sample = Math.Sin(2 * Math.PI * freqs[n] * t) >= 0 ? 1.0 : -1.0;
                pcm[n * perNote + i] = (short)(sample * env * volume * short.MaxValue);
            }
        }
        return BuildWav(pcm);
    }

    private static byte[] GenerateSweep(double startFreq, double endFreq, double durationSec, double volume)
    {
        int samples = (int)(SampleRate * durationSec);
        short[] pcm = new short[samples];
        double phase = 0;
        for (int i = 0; i < samples; i++)
        {
            double progress = (double)i / samples;
            double freq = startFreq + (endFreq - startFreq) * progress;
            phase += 2 * Math.PI * freq / SampleRate;
            double env = 1.0 - progress;
            pcm[i] = (short)(Math.Sin(phase) * env * volume * short.MaxValue);
        }
        return BuildWav(pcm);
    }

    private static byte[] GenerateNoiseBurst(double durationSec, double volume)
    {
        int samples = (int)(SampleRate * durationSec);
        short[] pcm = new short[samples];
        var rng = new Random(1);
        for (int i = 0; i < samples; i++)
        {
            double env = 1.0 - (double)i / samples;
            double sample = rng.NextDouble() * 2.0 - 1.0;
            pcm[i] = (short)(sample * env * volume * short.MaxValue);
        }
        return BuildWav(pcm);
    }

    private static byte[] BuildWav(short[] pcm)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        int dataSize = pcm.Length * 2;
        bw.Write(Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(36 + dataSize);
        bw.Write(Encoding.ASCII.GetBytes("WAVE"));
        bw.Write(Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(SampleRate);
        bw.Write(SampleRate * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write(Encoding.ASCII.GetBytes("data"));
        bw.Write(dataSize);
        foreach (short s in pcm) bw.Write(s);
        return ms.ToArray();
    }
}
