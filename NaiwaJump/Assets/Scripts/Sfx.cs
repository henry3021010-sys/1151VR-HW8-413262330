using UnityEngine;

namespace NaiwaJump
{
    /// <summary>用程式合成的簡單音效。</summary>
    public class Sfx : MonoBehaviour
    {
        const int Rate = 44100;
        AudioSource src;
        AudioClip jump, fly, crack, over, win, click;
        public bool Muted;

        void Awake()
        {
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            jump = Notes("jump", 0, 0.10f, (520, 830, 0.15f));
            fly = Notes("fly", 1, 0.12f, (600, 900, 0.12f), (900, 1440, 0.2f));
            crack = Notes("crack", 3, 0.07f, (180, 90, 0.18f));
            over = Notes("over", 1, 0.13f, (440, 310, 0.2f), (300, 150, 0.35f));
            win = Notes("win", 1, 0.12f, (523, 523, 0.13f), (659, 659, 0.13f), (784, 784, 0.13f), (1047, 1047, 0.4f));
            click = Notes("click", 2, 0.05f, (700, 700, 0.06f));
        }

        static AudioClip Notes(string name, int wave, float vol, params (float f0, float f1, float dur)[] notes)
        {
            int total = 0;
            foreach (var n in notes) total += (int)(Rate * n.dur);
            var data = new float[total];
            int o = 0;
            double ph = 0;
            foreach (var n in notes)
            {
                int len = (int)(Rate * n.dur);
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)len;
                    float f = n.f0 * Mathf.Pow(n.f1 / n.f0, t);
                    ph += 2 * Mathf.PI * f / Rate;
                    float p = (float)(ph % (2 * Mathf.PI)) / (2 * Mathf.PI);
                    float s;
                    switch (wave)
                    {
                        case 1: s = 1f - 4f * Mathf.Abs(p - 0.5f); break;          // 三角波
                        case 2: s = p < 0.5f ? 1f : -1f; break;                    // 方波
                        case 3: s = 2f * p - 1f; break;                            // 鋸齒波
                        default: s = Mathf.Sin((float)ph); break;                  // 正弦波
                    }
                    float env = Mathf.Min(1f, i / 200f) * (1f - t) * (1f - t);
                    data[o + i] = s * vol * env;
                }
                o += len;
            }
            var clip = AudioClip.Create(name, total, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void Play(AudioClip c) { if (!Muted && c != null) src.PlayOneShot(c); }
        public void Jump() => Play(jump);
        public void Fly() => Play(fly);
        public void Crack() => Play(crack);
        public void Over() => Play(over);
        public void Win() => Play(win);
        public void Click() => Play(click);
    }
}
