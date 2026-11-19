using System;
using System.IO;
using UnityEngine;

// Original instrumental loops and sound effects, rendered offline so gameplay only plays clips.
internal static class GameAudioSynthesis
{
    private const int Rate = 24000;
    private const double Tau = 2 * Math.PI;
    private static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };
    private static readonly int[] Dorian = { 0, 2, 3, 5, 7, 9, 10 };
    private static readonly int[] Desert = { 0, 1, 4, 5, 7, 8, 10 };
    private enum Voice { Strings, Bell, Lute, Bass, Reed }

    private sealed class Score
    {
        public readonly int Tempo, Tonic;
        public readonly int[] Scale, Progression, Motif;

        public Score(int tempo, int tonic, int[] scale, int[] progression, int[] motif)
        {
            Tempo = tempo;
            Tonic = tonic;
            Scale = scale;
            Progression = progression;
            Motif = motif;
        }

        public int Note(int degree, int octave = 0)
            => Tonic + Scale[degree % Scale.Length] + 12 * (octave + degree / Scale.Length);
    }

    public static void WriteMusic(AudioManager.Track track, string path)
    {
        Score score = track switch
        {
            AudioManager.Track.Menu => new Score(82, 50, Minor,
                new[] { 0, 3, 5, 4, 0, 5, 2, 4 }, new[] { 4, -1, 6, 7, -1, 6, 4, 2 }),
            AudioManager.Track.Forest => new Score(103, 52, Dorian,
                new[] { 0, 3, 2, 6, 0, 3, 4, 0 }, new[] { 4, 7, -1, 6, 5, 2, -1, 3 }),
            AudioManager.Track.Desert => new Score(90, 50, Desert,
                new[] { 0, 1, 0, 6, 0, 5, 1, 0 }, new[] { 7, 8, 9, -1, 8, 7, 4, -1 }),
            AudioManager.Track.Arena => new Score(88, 45, Minor,
                new[] { 0, 5, 0, 1, 0, 5, 3, 4 }, new[] { 4, -1, -1, 2, -1, 7, -1, 6 }),
            AudioManager.Track.Boss => new Score(128, 45, Minor,
                new[] { 0, 0, 5, 6, 0, 3, 5, 4 }, new[] { 7, -1, 4, 7, 6, 4, -1, 2 }),
            _ => new Score(146, 43, Desert,
                new[] { 0, 1, 0, 5, 0, 1, 6, 5 }, new[] { 7, 4, 7, -1, 8, 9, 8, 4 })
        };

        const int bars = 16;
        double beat = 60.0 / score.Tempo;
        var mix = new Render(beat * bars * 4, stereo: true, loop: true, seed: 409 + (int)track);
        bool battle = track == AudioManager.Track.Boss || track == AudioManager.Track.FinalBoss;
        bool final = track == AudioManager.Track.FinalBoss;
        bool desert = track == AudioManager.Track.Desert;
        bool arena = track == AudioManager.Track.Arena;
        bool forest = track == AudioManager.Track.Forest;
        for (int bar = 0; bar < bars; bar++)
        {
            double start = 4 * beat * bar;
            int root = score.Progression[bar % score.Progression.Length];
            int third = score.Note(root + 2);
            int fifth = score.Note(root + 4);
            int bass = score.Note(root, -1);
            mix.Note(start, beat * 4.3, score.Note(root), Voice.Strings, battle ? .11 : .145, -.42);
            mix.Note(start + beat * .05, beat * 4.15, third, Voice.Strings, .082, .45);
            mix.Note(start + beat * .15, beat * 3.9, fifth, Voice.Strings, .08, -.14);

            for (int step = 0; step < 8; step++)
            {
                double hit = start + beat * (step * .5 + (step % 2 == 1 ? .035 : 0));
                if (battle || step == 0 || (step == 4 && !arena))
                {
                    int pitch = battle && step % 4 == 3 ? fifth - 12 : bass;
                    mix.Note(hit, beat * (battle ? .46 : 1.45), pitch, Voice.Bass, step % 4 == 0 ? .24 : .13);
                }

                if (step == 0 || step == 4 || (battle && (step == 3 || step == 6)))
                {
                    if (battle || desert || arena || forest)
                        Kick(mix, hit, battle ? .31 : forest ? .085 : .16);
                }
                if (battle && (step == 2 || step == 6) || desert && step == 5)
                {
                    mix.Sweep(hit, .115, desert ? 231 : 178, 87, .12, .002, 2.3, .23);
                    mix.Noise(hit, .17, .15, 500, 5700, .23, 2.7);
                }
                else if (battle || forest && step % 2 == 1 || desert && step == 7)
                    mix.Noise(hit, .065, battle ? .089 : .037, 3300, 8500, -.44, 3.8);

                int degree = score.Motif[(step + (bar % 4 == 2 ? 2 : 0)) % 8];
                if (degree < 0 || arena && bar % 2 == 1 || !battle && !forest && bar % 4 == 3 && step > 4)
                    continue;
                int melody = score.Note(degree, track == AudioManager.Track.Menu ? 1 : 0);
                if (bar % 8 >= 4 && step == 7) melody = fifth;
                Voice voice = desert || forest ? Voice.Lute : battle ? Voice.Reed : Voice.Bell;
                double duration = beat * (voice == Voice.Reed ? .51 : 1.07);
                double volume = (step == 0 || step == 4 ? .16 : .116) * (arena ? .76 : 1);
                mix.Note(hit, duration, melody, voice, volume, -.2);
                mix.Note(hit + beat * .75, duration, melody, voice, volume * .21, .52);
                if (final && step % 2 == 0 || bar % 4 == 3 && step == 0)
                    mix.Note(hit, beat * .77, melody + 12, Voice.Bell, volume * .41, .39);
            }
            if (bar % 4 == 3)
            {
                mix.Noise(start + beat * 3.34, beat * .65, battle ? .135 : .05, 820, 4850, .22, .6);
                mix.Note(start + beat * 3.5, beat * 1.1, score.Note(4), Voice.Lute, .07, .4);
            }
        }
        mix.Write(path, .72f);
    }

    public static void WriteEffect(SoundCue cue, string path)
    {
        double duration = cue switch
        {
            SoundCue.Ui => .11, SoundCue.Step => .16, SoundCue.Hit => .17, SoundCue.Pause => .24,
            SoundCue.FireStream => .72, SoundCue.MeteorImpact or SoundCue.BossShock => .82,
            SoundCue.BossWindup or SoundCue.BossLaunch or SoundCue.BossExplosion => .69,
            SoundCue.LevelUp or SoundCue.Chest => .84, SoundCue.BossRoots => .58,
            SoundCue.BossSummon or SoundCue.BossDefeat or SoundCue.Portal => 1.26,
            SoundCue.Victory => 3.05, SoundCue.Defeat => 2.64,
            _ => .37
        };
        var sound = new Render(duration, stereo: false, loop: false, seed: 113 + (int)cue);
        switch (cue)
        {
            case SoundCue.Ui: Chime(sound, 0, .105, .42, 77); break;
            case SoundCue.Pause: Chime(sound, 0, .24, .35, 76, 69); break;
            case SoundCue.Jump:
                sound.Sweep(0, .26, 172, 430, .37, .015, 1.8, 0, .13);
                sound.Noise(0, .16, .19, 440, 3650);
                break;
            case SoundCue.Step:
                Kick(sound, 0, .22);
                sound.Noise(0, .142, .43, 360, 3800, 0, 5);
                sound.Noise(.025, .075, .12, 2800, 7450);
                break;
            case SoundCue.Land:
                Kick(sound, 0, .55);
                sound.Noise(.012, .23, .34, 190, 2750);
                break;
            case SoundCue.WaterShot: Bubbles(sound, .32, 615, 3); break;
            case SoundCue.WaterWhirl:
                Bubbles(sound, .35, 450, 6);
                sound.Noise(0, .35, .28, 420, 6500);
                break;
            case SoundCue.WaterPool:
                Bubbles(sound, .32, 292, 4);
                sound.Noise(0, .3, .26, 380, 3400);
                break;
            case SoundCue.FireShot:
                sound.Noise(0, .31, .53, 180, 4300);
                sound.Sweep(0, .25, 280, 83, .32, .008, 2.6, 0, .4);
                break;
            case SoundCue.FireStream:
                sound.Noise(0, .71, .56, 180, 3700, 0, 1.25, .055, 19);
                sound.Noise(0, .67, .18, 2700, 7800, 0, 1.2, .06, 13);
                break;
            case SoundCue.MeteorCast: Chime(sound, 0, .365, .44, 57, 62, 69); break;
            case SoundCue.MeteorImpact: Impact(sound, .81, .7); break;
            case SoundCue.Hit:
                sound.Sweep(0, .145, 158, 74, .43, .002, 3.6);
                sound.Noise(0, .13, .42, 270, 5000, 0, 5);
                break;
            case SoundCue.Critical:
                Impact(sound, .33, .48);
                Chime(sound, 0, .36, .33, 81, 86);
                sound.Noise(0, .125, .23, 3500, 8800);
                break;
            case SoundCue.Hurt:
                sound.Sweep(0, .33, 230, 73, .51, .006, 2.2, 0, .45);
                sound.Noise(0, .25, .37, 350, 2100, 0, 2.2);
                break;
            case SoundCue.EnemyAttack:
                sound.Noise(0, .34, .59, 140, 3900, 0, 2.3, .075);
                sound.Sweep(.025, .23, 97, 42, .39, .012, 1.4, 0, .45);
                break;
            case SoundCue.EnemyDefeat:
                Impact(sound, .35, .45);
                sound.Noise(.10, .2, .25, 900, 4000, 0, 3, .006, 31);
                break;
            case SoundCue.LevelUp: Chime(sound, 0, .81, .53, 67, 71, 74, 79, 83, 86); break;
            case SoundCue.Chest:
                sound.Noise(0, .23, .28, 390, 5300, 0, 2.1, .01, 28);
                Chime(sound, .19, .63, .52, 65, 69, 72, 77);
                break;
            case SoundCue.Reward: Chime(sound, 0, .36, .46, 74, 81, 86); break;
            case SoundCue.Portal:
                sound.Sweep(0, 1.23, 207, 870, .25, .085, 1.26, 0, .18);
                sound.Noise(.05, 1.15, .24, 380, 5700, 0, 1.25, .21);
                Chime(sound, .16, 1.08, .31, 57, 62, 64, 69, 74);
                break;
            case SoundCue.BossSummon:
                sound.Sweep(0, 1.25, 44, 111, .52, .17, 1.1, 0, .43);
                sound.Noise(0, 1.21, .41, 120, 2450, 0, 1.1, .21, 11);
                Impact(sound, .7, .52, .35);
                break;
            case SoundCue.BossWindup:
                sound.Sweep(0, .67, 49, 184, .47, .09, 1.05, 0, .52);
                sound.Noise(.02, .65, .39, 390, 3750, 0, 1.15, .14, 17);
                break;
            case SoundCue.BossMelee:
                sound.Noise(0, .25, .43, 310, 4750, 0, 2, .02);
                Impact(sound, .35, .72);
                break;
            case SoundCue.BossRoots:
                Impact(sound, .54, .55);
                sound.Noise(.042, .52, .44, 860, 3800, 0, 2.2, .014, 36);
                break;
            case SoundCue.BossLaunch:
                sound.Noise(0, .65, .48, 260, 4930, 0, 1.3, .018);
                sound.Sweep(0, .62, 510, 106, .4, .018, 1.5, 0, .31);
                break;
            case SoundCue.BossShock:
                Impact(sound, .8, .73);
                sound.Sweep(.07, .71, 82, 36, .52, .045, 1.48, 0, .47);
                break;
            case SoundCue.BossExplosion:
                Impact(sound, .68, .82);
                sound.Noise(.06, .59, .39, 910, 7950, 0, 2.1, .008, 32);
                break;
            case SoundCue.BossDefeat:
                Impact(sound, 1.19, .72);
                sound.Sweep(0, 1.24, 127, 34, .46, .035, 1.6, 0, .42);
                break;
            case SoundCue.Victory:
                Fanfare(sound, true);
                break;
            case SoundCue.Defeat:
                Fanfare(sound, false);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(cue), cue, "Falta diseñar este sonido.");
        }
        sound.Write(path, cue == SoundCue.Step || cue == SoundCue.Ui ? .52f : .81f);
    }

    private static void Chime(Render mix, double start, double duration, double level, params int[] notes)
    {
        double spacing = duration * .54 / notes.Length;
        for (int i = 0; i < notes.Length; i++)
            mix.Note(start + i * spacing, duration - i * spacing, notes[i], Voice.Bell, level * Math.Pow(.87, i));
    }

    private static void Fanfare(Render mix, bool victory)
    {
        int[] notes = victory ? new[] { 62, 69, 74, 78, 81, 86 } : new[] { 65, 62, 57, 53, 50 };
        for (int i = 0; i < notes.Length; i++)
        {
            double start = i * (victory ? .225 : .295);
            mix.Note(start, i == notes.Length - 1 ? 1.5 : .76, notes[i], Voice.Bell, .28);
            mix.Note(start, .88, notes[i] - 12, Voice.Strings, .15);
        }
        mix.Note(.67, 1.83, victory ? 50 : 38, Voice.Strings, .25);
        mix.Note(.79, 1.75, victory ? 57 : 45, Voice.Strings, .19);
        if (victory) { Kick(mix, .22, .38); Kick(mix, 1.13, .28); }
    }

    private static void Kick(Render mix, double start, double level)
        => mix.Sweep(start, .26, 116, 41, level, .004, 3.1, 0, .18);

    private static void Impact(Render mix, double duration, double level, double start = 0)
    {
        mix.Sweep(start, duration, 104, 31, level, .005, 2.85, 0, .25);
        mix.Noise(start, duration, level * .92, 120, 5350, 0, 3.3);
    }

    private static void Bubbles(Render mix, double duration, double pitch, int count)
    {
        for (int i = 0; i < count; i++)
        {
            double frequency = pitch * (1 + .24 * Math.Sin(i * 2.2));
            mix.Sweep(duration * .62 * i / count, duration * .36, frequency, frequency * 1.83,
                .47 / Math.Sqrt(i + 1), .008, 2.2, 0, .19);
        }
        mix.Noise(0, duration, .26, 580, 7400, 0, 2.1);
    }

    private sealed class Render
    {
        private readonly float[] left;
        private readonly float[] right;
        private readonly bool loop;
        private readonly System.Random random;

        public Render(double seconds, bool stereo, bool loop, int seed)
        {
            left = new float[(int)Math.Round(seconds * Rate)];
            if (stereo) right = new float[left.Length];
            this.loop = loop;
            random = new System.Random(seed);
        }

        public void Note(double start, double duration, int midi, Voice voice, double gain, double pan = 0)
        {
            double frequency = 440 * Math.Pow(2, (midi - 69) / 12.0);
            double attack = voice == Voice.Strings ? .29 : voice == Voice.Reed ? .036 : .007;
            double release = voice == Voice.Strings ? .45 : .13;
            Blend(start, duration, gain, pan, (time, progress) =>
            {
                double phase = Tau * frequency * time;
                double envelope = Edge(time, duration, attack, release);
                switch (voice)
                {
                    case Voice.Strings:
                        return envelope * (Math.Sin(phase) * .45 + Math.Sin(phase * 1.004) * .32
                            + Math.Sin(phase * 2.003) * .15 + Math.Sin(phase * 3.01) * .07);
                    case Voice.Bell:
                        return envelope * Math.Exp(-2.9 * progress) * (.74 * Math.Sin(phase)
                            + .16 * Math.Exp(-6 * progress) * Math.Sin(phase * 2.76) + .11 * Math.Sin(phase * 2.01));
                    case Voice.Lute:
                        return envelope * Math.Exp(-4.2 * progress) * (.64 * Math.Sin(phase) +
                            .24 * Math.Sin(phase * 2) + .13 * Math.Exp(-3 * progress) * Math.Sin(phase * 3));
                    case Voice.Reed:
                        double vibrato = Math.Sin(Tau * 5.3 * time) * .13;
                        return envelope * (.55 * Math.Sin(phase + vibrato) + .24 * Math.Sin(2 * phase)
                            + .12 * Math.Sin(3 * phase) + .08 * Math.Sin(5 * phase));
                    default:
                        return envelope * (1 - .6 * progress) * (.82 * Math.Sin(phase) + .15 * Math.Sin(2 * phase));
                }
            });
        }

        public void Sweep(double start, double duration, double from, double to, double gain,
            double attack, double decay, double pan = 0, double harmonic = 0)
        {
            double ratio = Math.Log(to / from);
            Blend(start, duration, gain, pan, (time, progress) =>
            {
                double phase = Tau * from * duration * (Math.Exp(ratio * progress) - 1) / ratio;
                return (Math.Sin(phase) + harmonic * Math.Sin(2 * phase)) *
                    Edge(time, duration, attack, .045) * Math.Exp(-decay * progress);
            });
        }

        public void Noise(double start, double duration, double gain, double low, double high, double pan = 0,
            double decay = 2.1, double attack = .006, double flutter = 0)
        {
            double lowFilter = 1 - Math.Exp(-Tau * low / Rate);
            double highFilter = 1 - Math.Exp(-Tau * high / Rate);
            double lowState = 0, highState = 0;
            Blend(start, duration, gain, pan, (time, progress) =>
            {
                double sample = random.NextDouble() * 2 - 1;
                lowState += lowFilter * (sample - lowState);
                highState += highFilter * (sample - highState);
                double pulse = flutter > 0 ? .64 + .36 * Math.Sin(Tau * flutter * time) : 1;
                return (highState - lowState) * pulse * Math.Exp(-decay * progress) *
                    Edge(time, duration, attack, .034);
            });
        }

        private static double Edge(double time, double duration, double attack, double release)
            => Math.Min(1, time / attack) * Math.Min(1, (duration - time) / release);

        private void Blend(double start, double duration, double gain, double pan, Func<double, double, double> voice)
        {
            int first = (int)Math.Round(start * Rate);
            int count = (int)Math.Ceiling(duration * Rate);
            double angle = (pan + 1) * Math.PI * .25;
            float leftGain = (float)(gain * (right == null ? 1 : Math.Cos(angle)));
            float rightGain = (float)(gain * Math.Sin(angle));
            for (int frame = 0; frame < count; frame++)
            {
                int index = first + frame;
                if (index >= left.Length)
                {
                    if (!loop) break;
                    index %= left.Length;
                }
                double time = frame / (double)Rate;
                float value = (float)voice(time, time / duration);
                left[index] += value * leftGain;
                if (right != null) right[index] += value * rightGain;
            }
        }

        public void Write(string path, float targetPeak)
        {
            float peak = 0;
            for (int i = 0; i < left.Length; i++)
            {
                peak = Mathf.Max(peak, Mathf.Abs(left[i]));
                if (right != null) peak = Mathf.Max(peak, Mathf.Abs(right[i]));
            }
            if (peak <= .0001f) throw new InvalidOperationException($"Audio vacío: {path}");
            float scale = targetPeak * short.MaxValue / peak;
            short channels = (short)(right == null ? 1 : 2);
            int bytes = left.Length * channels * sizeof(short);
            using var output = new BinaryWriter(File.Create(path));
            output.Write(0x46464952); // RIFF
            output.Write(36 + bytes);
            output.Write(0x45564157); // WAVE
            output.Write(0x20746D66); // fmt
            output.Write(16);
            output.Write((short)1);
            output.Write(channels);
            output.Write(Rate);
            output.Write(Rate * channels * sizeof(short));
            output.Write((short)(channels * sizeof(short)));
            output.Write((short)16);
            output.Write(0x61746164); // data
            output.Write(bytes);
            for (int i = 0; i < left.Length; i++)
            {
                output.Write((short)Mathf.RoundToInt(left[i] * scale));
                if (right != null) output.Write((short)Mathf.RoundToInt(right[i] * scale));
            }
        }
    }
}
