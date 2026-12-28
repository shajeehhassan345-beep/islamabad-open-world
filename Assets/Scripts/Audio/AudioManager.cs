using UnityEngine;
using IslamabadOpenWorld.Characters;
using IslamabadOpenWorld.Core;
using IslamabadOpenWorld.Vehicles;

namespace IslamabadOpenWorld.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private AudioSource engineSource;
        private AudioSource sirenSource;
        private AudioSource screechSource;
        private AudioSource sfxSource;
        private AudioSource musicSource;

        private AudioClip clickClip, hornClip, crashClip, jingleClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitSourcesAndClips();
        }

        private void InitSourcesAndClips()
        {
            engineSource = CreateLoopSource("EngineAudio", CreateEngineClip(), 0.28f);
            sirenSource = CreateLoopSource("SirenAudio", CreateSirenClip(), 0.22f);
            screechSource = CreateLoopSource("ScreechAudio", CreateNoiseClip(0.5f, 1800f), 0.16f);
            musicSource = CreateLoopSource("MusicAudio", CreateAmbientMusicClip(), 0.25f);

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            clickClip = CreateToneClip(0.06f, 880f, true);
            hornClip = CreateToneClip(0.28f, 410f, false);
            crashClip = CreateNoiseClip(0.32f, 260f);
            jingleClip = CreateJingleClip();

            musicSource.Play();
        }

        private AudioSource CreateLoopSource(string name, AudioClip clip, float vol)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.volume = vol;
            return src;
        }

        private void Update()
        {
            float sfxVol = GameManager.Instance != null ? GameManager.Instance.Settings.sfxVolume : 0.85f;
            float musVol = GameManager.Instance != null ? GameManager.Instance.Settings.musicVolume : 0.65f;
            musicSource.volume = musVol * 0.35f;

            ThirdPersonController player = CharacterSwitchSystem.Instance?.ActiveCharacter;
            bool inCar = player != null && player.IsInVehicle && player.CurrentVehicle != null;

            if (inCar)
            {
                VehicleController vc = player.CurrentVehicle;
                if (!engineSource.isPlaying) engineSource.Play();
                engineSource.pitch = Mathf.Lerp(0.75f, 2.25f, vc.EngineRpmNormalized);
                engineSource.volume = sfxVol * 0.32f;

                if (vc.IsDrifting)
                {
                    if (!screechSource.isPlaying) screechSource.Play();
                    screechSource.volume = sfxVol * 0.22f;
                }
                else if (screechSource.isPlaying)
                {
                    screechSource.Stop();
                }
            }
            else
            {
                if (engineSource.isPlaying) engineSource.Stop();
                if (screechSource.isPlaying) screechSource.Stop();
            }

            bool sirenNeeded = (GameManager.Instance != null && GameManager.Instance.WantedLevel > 0) ||
                               (inCar && player.CurrentVehicle.SirenActive);
            if (sirenNeeded)
            {
                if (!sirenSource.isPlaying) sirenSource.Play();
                sirenSource.volume = sfxVol * 0.25f;
            }
            else if (sirenSource.isPlaying)
            {
                sirenSource.Stop();
            }
        }

        public void PlayUIClick() => sfxSource?.PlayOneShot(clickClip, 0.5f);
        public void PlayHornSound() => sfxSource?.PlayOneShot(hornClip, 0.55f);
        public void PlayCrashSound(float intensity) => sfxSource?.PlayOneShot(crashClip, Mathf.Clamp01(intensity) * 0.75f);
        public void PlayMissionPassedJingle() => sfxSource?.PlayOneShot(jingleClip, 0.85f);

        private static AudioClip CreateEngineClip()
        {
            int sr = 22050;
            int len = sr / 2;
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                data[i] = (Mathf.Sin(2f * Mathf.PI * 75f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.3f) * 0.45f;
            }
            AudioClip clip = AudioClip.Create("EngineLoop", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSirenClip()
        {
            int sr = 22050;
            int len = sr;
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float freq = Mathf.Lerp(620f, 940f, Mathf.Sin(t * Mathf.PI * 2f) * 0.5f + 0.5f);
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.32f;
            }
            AudioClip clip = AudioClip.Create("SirenLoop", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateToneClip(float dur, float freq, bool decay)
        {
            int sr = 22050;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = decay ? (1f - i / (float)len) : 1f;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.4f;
            }
            AudioClip clip = AudioClip.Create("Tone", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseClip(float dur, float modFreq)
        {
            int sr = 22050;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float env = 1f - i / (float)len;
                data[i] = Random.Range(-1f, 1f) * env * 0.35f;
            }
            AudioClip clip = AudioClip.Create("Noise", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateJingleClip()
        {
            int sr = 22050;
            int len = sr;
            float[] data = new float[len];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            for (int i = 0; i < len; i++)
            {
                int n = Mathf.Min(3, (i * 4) / len);
                float t = i / (float)sr;
                data[i] = Mathf.Sin(2f * Mathf.PI * notes[n] * t) * 0.35f * (1f - (i % (len / 4)) / (float)(len / 4) * 0.5f);
            }
            AudioClip clip = AudioClip.Create("Jingle", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientMusicClip()
        {
            int sr = 22050;
            int len = sr * 4;
            float[] data = new float[len];
            float[] chord = { 220f, 277.18f, 329.63f, 440f };
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float sum = 0f;
                for (int c = 0; c < chord.Length; c++)
                    sum += Mathf.Sin(2f * Mathf.PI * chord[c] * t) * 0.12f;
                data[i] = sum * (0.7f + 0.3f * Mathf.Sin(t * Mathf.PI * 0.5f));
            }
            AudioClip clip = AudioClip.Create("AmbientMusic", len, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
