using Blitz.Net.Audio;
using Blitz.Net.Audio.OpenAL;

namespace NusantaraHeroes.Audio;

public enum MusicMood : byte
{
    Silent = 0,
    ArchipelagoTitle = 1,
    KeratonExploration = 2,
    TacticalBattle = 3,
    ColossalBoss = 4
}

public enum GameSfx : byte
{
    UiClick = 0,
    GongTurnEnd = 1,
    KerisSlash = 2,
    ArrowShot = 3,
    SpellChime = 4,
    GoldClink = 5,
    BossRoar = 6,
    VictoryFanfare = 7
}

/// <summary>
/// Procedural Indonesian Gamelan (Pelog &amp; Slendro bronze metallophone + Gong Ageng + Kendang)
/// soundtrack and SFX engine powered by Blitz.Net.Audio and OpenAL Soft with safe silent fallback.
/// </summary>
public sealed class GamelanAudioEngine : IDisposable
{
    private const int SampleRate = 44100;

    private readonly AudioMixer _mixer;
    private readonly IAudioOutput _output;
    private readonly Dictionary<GameSfx, AudioClip> _sfx = [];
    private readonly Dictionary<MusicMood, AudioClip> _music = [];
    private MusicMood _currentMood = MusicMood.Silent;
    private bool _muted;
    private bool _disposed;

    public bool IsMuted
    {
        get => _muted;
        set
        {
            _muted = value;
            _mixer.Master.Muted = value;
        }
    }

    public string BackendName => _output.Name;

    public GamelanAudioEngine(bool headlessSilent = false)
    {
        _mixer = new AudioMixer(SampleRate, maxVoices: 32, masterLimiter: true);
        _mixer.Music.Volume = 0.42f;
        _mixer.Sfx.Volume = 0.65f;
        _mixer.Ui.Volume = 0.55f;

        PrecomputeSoundBank();

        if (headlessSilent)
        {
            _output = new SilentAudioOutput();
        }
        else
        {
            _output = OpenALAudioOutput.CreateOrFallback(_mixer);
            _output.Start(_mixer);
        }
    }

    public void SetMood(MusicMood mood)
    {
        if (_disposed || mood == _currentMood) return;
        _currentMood = mood;
        if (mood == MusicMood.Silent)
        {
            _mixer.StopMusic(0.6f);
            return;
        }
        if (_music.TryGetValue(mood, out var clip))
        {
            _mixer.PlayMusic(clip, crossfadeSeconds: 0.9f, volume: 0.7f, loop: true);
        }
    }

    public void PlaySfx(GameSfx sfx, float volume = 1f, float pitch = 1f)
    {
        if (_disposed || _muted) return;
        if (_sfx.TryGetValue(sfx, out var clip))
        {
            var bus = sfx == GameSfx.UiClick ? _mixer.Ui : _mixer.Sfx;
            _mixer.Play(clip, volume: volume, pitch: pitch, bus: bus);
        }
    }

    private void PrecomputeSoundBank()
    {
        // Procedural SFX combining SfxSynth + bronze Gamelan synthesis
        _sfx[GameSfx.UiClick] = SynthesizeBronzeHit(660f, 0.09f, 0.35f, shimmerHz: 5f);
        _sfx[GameSfx.GongTurnEnd] = SynthesizeGongAgeng(82f, 2.4f, 0.85f);
        _sfx[GameSfx.KerisSlash] = SfxSynth.Generate(SfxPreset.Hit, seed: 42, sampleRate: SampleRate);
        _sfx[GameSfx.ArrowShot] = SfxSynth.Generate(SfxPreset.Laser, seed: 77, sampleRate: SampleRate);
        _sfx[GameSfx.SpellChime] = SynthesizeSpellArpeggio();
        _sfx[GameSfx.GoldClink] = SfxSynth.Generate(SfxPreset.Coin, seed: 108, sampleRate: SampleRate);
        _sfx[GameSfx.BossRoar] = SfxSynth.Generate(SfxPreset.Explosion, seed: 666, sampleRate: SampleRate);
        _sfx[GameSfx.VictoryFanfare] = SynthesizePelogFanfare();

        // Compact looping Gamelan music themes (synthesized once at startup in <30ms)
        // Pelog Nem scale frequencies (Hz): 1=261.6, 2=286, 3=314, 5=392, 6=428, 1'=523.2, 2'=572, 3'=628
        float[] pelog = [261.6f, 286f, 314f, 392f, 428f, 523.2f, 572f, 628f];
        // Slendro scale frequencies (Hz): 1=264, 2=304, 3=348, 5=404, 6=462, 1'=528, 2'=608
        float[] slendro = [264f, 304f, 348f, 404f, 462f, 528f, 608f, 696f];

        _music[MusicMood.ArchipelagoTitle] = SynthesizeGamelanLoop(
            pelog,
            [0, 2, 3, 5, 4, 3, 2, 0, 1, 3, 4, 6, 5, 3, 2, 0],
            bpm: 78f,
            withKendang: false);

        _music[MusicMood.KeratonExploration] = SynthesizeGamelanLoop(
            pelog,
            [3, 4, 5, 3, 2, 0, 2, 3, 5, 6, 5, 4, 3, 2, 1, 0],
            bpm: 92f,
            withKendang: false);

        _music[MusicMood.TacticalBattle] = SynthesizeGamelanLoop(
            slendro,
            [0, 3, 4, 5, 6, 4, 3, 1, 0, 2, 4, 6, 5, 4, 2, 0],
            bpm: 132f,
            withKendang: true);

        _music[MusicMood.ColossalBoss] = SynthesizeGamelanLoop(
            slendro,
            [0, 0, 4, 3, 5, 4, 2, 1, 0, 3, 5, 6, 4, 3, 1, 0],
            bpm: 148f,
            withKendang: true);
    }

    private static AudioClip SynthesizeBronzeHit(float freq, float duration, float gain, float shimmerHz)
    {
        int samples = (int)(SampleRate * duration);
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-t * (5.2f / duration)) * MathF.Min(1f, t * 250f);
            float ombak = 1f + 0.14f * MathF.Sin(2f * MathF.PI * shimmerHz * t);
            // Bronze metallophone partials: fundamental + 2.76x inharmonic overtone + octave
            float wave = MathF.Sin(2f * MathF.PI * freq * t) * 0.65f
                       + MathF.Sin(2f * MathF.PI * (freq * 2.01f) * t) * 0.22f
                       + MathF.Sin(2f * MathF.PI * (freq * 2.76f) * t) * 0.13f * MathF.Exp(-t * 14f);
            data[i] = wave * env * ombak * gain;
        }
        return new AudioClip(data, channels: 1, sampleRate: SampleRate, name: "BronzeHit");
    }

    private static AudioClip SynthesizeGongAgeng(float baseFreq, float duration, float gain)
    {
        int samples = (int)(SampleRate * duration);
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)SampleRate;
            float attack = MathF.Min(1f, t * 35f);
            float decay = MathF.Exp(-t * 1.45f);
            // Signature Javanese Gong Ageng slow undulating beat ("ombak") ~2.2 Hz
            float ombak = 0.72f + 0.28f * MathF.Sin(2f * MathF.PI * 2.2f * t);
            float s = MathF.Sin(2f * MathF.PI * baseFreq * t) * 0.68f
                    + MathF.Sin(2f * MathF.PI * (baseFreq * 1.505f) * t) * 0.22f
                    + MathF.Sin(2f * MathF.PI * (baseFreq * 2.02f) * t) * 0.10f;
            data[i] = Math.Clamp(s * attack * decay * ombak * gain, -0.95f, 0.95f);
        }
        return new AudioClip(data, channels: 1, sampleRate: SampleRate, name: "GongAgeng");
    }

    private static AudioClip SynthesizeSpellArpeggio()
    {
        float[] notes = [392f, 428f, 523.2f, 628f, 784f];
        float duration = 0.75f;
        int samples = (int)(SampleRate * duration);
        var data = new float[samples];
        for (int n = 0; n < notes.Length; n++)
        {
            int start = (int)(n * 0.08f * SampleRate);
            float f = notes[n];
            for (int i = start; i < samples; i++)
            {
                float t = (i - start) / (float)SampleRate;
                float env = MathF.Exp(-t * 6.5f) * MathF.Min(1f, t * 200f);
                data[i] += (MathF.Sin(2f * MathF.PI * f * t) + 0.35f * MathF.Sin(2f * MathF.PI * f * 2f * t)) * env * 0.22f;
            }
        }
        return new AudioClip(data, channels: 1, sampleRate: SampleRate, name: "SpellChime");
    }

    private static AudioClip SynthesizePelogFanfare()
    {
        float[] notes = [261.6f, 314f, 392f, 523.2f, 628f];
        float duration = 1.6f;
        int samples = (int)(SampleRate * duration);
        var data = new float[samples];
        for (int n = 0; n < notes.Length; n++)
        {
            int start = (int)(n * 0.14f * SampleRate);
            float f = notes[n];
            for (int i = start; i < samples; i++)
            {
                float t = (i - start) / (float)SampleRate;
                float env = MathF.Exp(-t * 2.5f) * MathF.Min(1f, t * 180f);
                data[i] += MathF.Sin(2f * MathF.PI * f * t) * env * 0.25f;
            }
        }
        return new AudioClip(data, channels: 1, sampleRate: SampleRate, name: "VictoryFanfare");
    }

    private static AudioClip SynthesizeGamelanLoop(float[] scale, int[] pattern, float bpm, bool withKendang)
    {
        float beatSeconds = 60f / bpm;
        float totalSeconds = pattern.Length * beatSeconds;
        int totalSamples = (int)(SampleRate * totalSeconds);
        var stereo = new float[totalSamples * 2];

        for (int step = 0; step < pattern.Length; step++)
        {
            int start = (int)(step * beatSeconds * SampleRate);
            float noteFreq = scale[pattern[step] % scale.Length];
            int noteLen = (int)(beatSeconds * 2.2f * SampleRate);

            // Saron / Gender melody note
            float pan = (step % 2 == 0) ? -0.25f : 0.25f;
            float lGain = (1f - pan) * 0.5f;
            float rGain = (1f + pan) * 0.5f;

            for (int i = 0; i < noteLen; i++)
            {
                int idx = (start + i) % totalSamples;
                float t = i / (float)SampleRate;
                float env = MathF.Exp(-t * 3.8f) * MathF.Min(1f, t * 220f);
                float ombak = 1f + 0.1f * MathF.Sin(2f * MathF.PI * 3.8f * t);
                float sample = (MathF.Sin(2f * MathF.PI * noteFreq * t) * 0.65f
                              + MathF.Sin(2f * MathF.PI * noteFreq * 2.008f * t) * 0.20f
                              + MathF.Sin(2f * MathF.PI * noteFreq * 0.5f * t) * 0.15f) * env * ombak * 0.22f;
                stereo[idx * 2] += sample * lGain;
                stereo[idx * 2 + 1] += sample * rGain;
            }

            // Gong Ageng on beat 0, Kempul on beat 8
            if (step == 0 || step == 8)
            {
                float gongFreq = step == 0 ? 78f : 117f;
                int gongLen = (int)(beatSeconds * 4.5f * SampleRate);
                for (int i = 0; i < gongLen; i++)
                {
                    int idx = (start + i) % totalSamples;
                    float t = i / (float)SampleRate;
                    float env = MathF.Exp(-t * 1.15f) * MathF.Min(1f, t * 30f);
                    float ombak = 0.72f + 0.28f * MathF.Sin(2f * MathF.PI * 2.1f * t);
                    float g = (MathF.Sin(2f * MathF.PI * gongFreq * t) * 0.75f
                             + MathF.Sin(2f * MathF.PI * gongFreq * 1.503f * t) * 0.25f) * env * ombak * 0.24f;
                    stereo[idx * 2] += g;
                    stereo[idx * 2 + 1] += g;
                }
            }

            // Kendang drum pulse for battle music
            if (withKendang && step % 2 == 0)
            {
                int drumLen = (int)(0.14f * SampleRate);
                float baseF = (step % 4 == 0) ? 130f : 195f;
                for (int i = 0; i < drumLen; i++)
                {
                    int idx = (start + i) % totalSamples;
                    float t = i / (float)SampleRate;
                    float pitchDrop = baseF * MathF.Exp(-t * 10f) + 55f;
                    float env = MathF.Exp(-t * 22f);
                    float d = MathF.Sin(2f * MathF.PI * pitchDrop * t) * env * 0.26f;
                    stereo[idx * 2] += d;
                    stereo[idx * 2 + 1] += d;
                }
            }
        }

        for (int i = 0; i < stereo.Length; i++)
            stereo[i] = Math.Clamp(stereo[i], -0.92f, 0.92f);

        return new AudioClip(stereo, channels: 2, sampleRate: SampleRate, name: "GamelanTheme");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _output.Stop();
        _output.Dispose();
    }

    private sealed class SilentAudioOutput : IAudioOutput
    {
        public string Name => "Silent";
        public bool IsRunning { get; private set; }
        public void Start(AudioMixer mixer) => IsRunning = true;
        public void Stop() => IsRunning = false;
        public void Dispose() => IsRunning = false;
    }
}
