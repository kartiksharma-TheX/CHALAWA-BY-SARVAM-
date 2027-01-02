using UnityEngine;
using UnityEngine.Audio;
using Apex.Progression;

namespace Apex.Audio
{
    /// <summary>
    /// Central audio service. Engine loop pitch follows RPM (and rises under nitro),
    /// drift tyres loop while sliding, one-shot SFX for countdown/nitro/impacts/UI,
    /// and an original synthwave menu loop. Volume buses: master / music / sfx.
    /// All clips are original generated WAVs in Resources/Audio (see ASSET_MANIFEST).
    /// </summary>
    public static class ApexAudio
    {
        public static AudioClip EngineClip(string profile) => Load("Audio/Engines/" + Sanitize(profile), true);
        public static AudioClip NitroWhoosh => Load("Audio/SFX/nitro_burst", false);
        public static AudioClip ScreechLoop => Load("Audio/SFX/tyre_screech_loop", true);
        public static AudioClip WindLoop => Load("Audio/SFX/wind_loop", true);
        public static AudioClip RainLoop => Load("Audio/SFX/rain_loop", true);
        public static AudioClip CollisionThud => Load("Audio/SFX/collision_thud", false);
        public static AudioClip CountdownBeep => Load("Audio/SFX/countdown_beep", false);
        public static AudioClip CountdownGo => Load("Audio/SFX/countdown_go", false);
        public static AudioClip WinSting => Load("Audio/SFX/victory_sting", false);
        public static AudioClip LoseSting => Load("Audio/SFX/defeat_sting", false);
        public static AudioClip UiClick => Load("Audio/SFX/ui_click", false);
        public static AudioClip UpgradeBuy => Load("Audio/SFX/upgrade_buy", false);
        public static AudioClip MenuTheme => Load("Audio/Music/menu_theme", true);
        public static AudioClip RaceTheme => Load("Audio/Music/race_theme", true);

        /// <summary>Full CC0 soundtrack (Kevin MacLeod via FreePD). Resources/Audio/Music/{Menu,Race}. Falls back to the generated themes.</summary>
        public static AudioClip[] MenuTracks()
        {
            var clips = Resources.LoadAll<AudioClip>("Audio/Music/Menu");
            return clips != null && clips.Length > 0 ? clips : new[] { MenuTheme };
        }

        public static AudioClip[] RaceTracks()
        {
            var clips = Resources.LoadAll<AudioClip>("Audio/Music/Race");
            return clips != null && clips.Length > 0 ? clips : new[] { RaceTheme };
        }

        public static AudioClip PickRandom(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];
            int idx = UnityEngine.Random.Range(0, clips.Length);
            return clips[idx];
        }

        private static string Sanitize(string key)
        {
            if (string.IsNullOrEmpty(key)) return "i4-turbo";
            var chars = key.ToLowerInvariant().ToCharArray();
            var sb = new System.Text.StringBuilder(chars.Length);
            foreach (var c in chars) sb.Append(char.IsLetterOrDigit(c) || c == '-' ? c : '-');
            return sb.ToString();
        }

        private static AudioClip Load(string path, bool loop)
        {
            var clip = Resources.Load<AudioClip>(path);
            if (clip == null) Debug.LogWarning($"[ApexAudio] Missing clip: {path}");
            return clip;
        }

        public static void ApplyVolumes(SettingsProfile settings)
        {
            AudioListener.volume = Mathf.Clamp01(settings != null ? settings.masterVolume : 0.8f);
        }

        public static float MusicGain(SettingsProfile s) => Mathf.Clamp01(s?.musicVolume ?? 0.7f);
        public static float SfxGain(SettingsProfile s) => Mathf.Clamp01(s?.sfxVolume ?? 0.85f);
    }

    /// <summary>
    /// Per-vehicle audio rig: engine loop with RPM pitch tracking, skid loop with
    /// slip-driven volume, nitro burst one-shot, and impact thuds. Attach to the
    /// player car; the race coordinator feeds it telemetry each frame.
    /// </summary>
    public sealed class VehicleAudioRig : MonoBehaviour
    {
        private AudioSource _engine, _skid, _wind;
        private bool _nitroWasActive;

        public void Configure(string engineProfile, bool rainAmbience)
        {
            _engine = EnsureSource("EngineLoop", ApexAudio.EngineClip(engineProfile), true, 0.9f);
            _skid = EnsureSource("SkidLoop", ApexAudio.ScreechLoop, true, 0f);
            _wind = EnsureSource("WindLoop", rainAmbience ? ApexAudio.RainLoop : ApexAudio.WindLoop, true, 0.12f);
            if (_engine != null && _engine.clip != null) _engine.Play();
            _skid?.Play();
            _wind?.Play();
        }

        public void Tick(float rpmNormalized, bool drifting, bool nitroActive, float speed01)
        {
            if (_engine != null && _engine.clip != null)
            {
                _engine.pitch = Mathf.Lerp(0.72f, 1.9f, Mathf.Clamp01(rpmNormalized)) * (nitroActive ? 1.12f : 1f);
                _engine.volume = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(rpmNormalized));
            }
            if (_skid != null)
            {
                float target = drifting ? 0.55f : 0f;
                _skid.volume = Mathf.MoveTowards(_skid.volume, target, Time.deltaTime * 3.5f);
            }
            if (_wind != null)
                _wind.volume = Mathf.Lerp(0.06f, 0.35f, Mathf.Clamp01(speed01));

            if (nitroActive && !_nitroWasActive)
            {
                var sfx = ApexAudio.NitroWhoosh;
                if (sfx != null) AudioSource.PlayClipAtPoint(sfx, transform.position, 0.9f);
            }
            _nitroWasActive = nitroActive;
        }

        public void PlayCollision()
        {
            var sfx = ApexAudio.CollisionThud;
            if (sfx != null) AudioSource.PlayClipAtPoint(sfx, transform.position, 0.8f);
        }

        private AudioSource EnsureSource(string name, AudioClip clip, bool loop, float volume)
        {
            var go = new GameObject(name, typeof(AudioSource));
            go.transform.SetParent(transform, false);
            var src = go.GetComponent<AudioSource>();
            src.clip = clip;
            src.loop = loop;
            src.volume = volume;
            src.spatialBlend = 0f;   // cockpit-adjacent: 2D mix keeps it loud and clear
            src.playOnAwake = false;
            return src;
        }
    }

    /// <summary>Menu music driver — attaches to the menu bootstrap and loops the theme.</summary>
    public sealed class MenuMusic : MonoBehaviour
    {
        private AudioSource _source;

        public void Play()
        {
            var clip = ApexAudio.PickRandom(ApexAudio.MenuTracks());
            if (clip == null) return;
            if (_source == null)
            {
                var go = new GameObject("MenuMusic", typeof(AudioSource));
                go.transform.SetParent(transform, false);
                _source = go.GetComponent<AudioSource>();
                _source.clip = clip;
                _source.loop = true;
                _source.spatialBlend = 0f;
                _source.playOnAwake = false;
            }
            var progression = Apex.Core.ServiceLocator.TryResolve<ProgressionService>(out var p) ? p : null;
            _source.volume = ApexAudio.MusicGain(progression?.Profile.settings) * 0.85f;
            if (!_source.isPlaying) _source.Play();
        }

        public void Stop() => _source?.Stop();
    }

    /// <summary>Race soundtrack driver — attaches to the race coordinator and plays a random CC0 race track.</summary>
    public sealed class RaceMusic : MonoBehaviour
    {
        private AudioSource _source;

        public void Play()
        {
            var clip = ApexAudio.PickRandom(ApexAudio.RaceTracks());
            if (clip == null) return;
            if (_source == null)
            {
                var go = new GameObject("RaceMusic", typeof(AudioSource));
                go.transform.SetParent(transform, false);
                _source = go.GetComponent<AudioSource>();
                _source.loop = true;
                _source.spatialBlend = 0f;
                _source.playOnAwake = false;
            }
            var progression = Apex.Core.ServiceLocator.TryResolve<ProgressionService>(out var p) ? p : null;
            _source.clip = clip;
            _source.volume = ApexAudio.MusicGain(progression?.Profile.settings) * 0.8f;
            if (!_source.isPlaying) _source.Play();
        }

        public void Stop() => _source?.Stop();
    }
}
