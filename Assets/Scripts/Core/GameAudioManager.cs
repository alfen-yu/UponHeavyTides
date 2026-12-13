using System.Collections;
using UnityEngine;

namespace UponHeavyTides.Core
{
    public class GameAudioManager : MonoBehaviour
    {
        public static GameAudioManager Instance { get; private set; }

        [Header("Background Music")]
        [SerializeField] private AudioClip calmBgmClip;
        [SerializeField] private AudioClip suspenseBgmClip;
        [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.35f;
        [SerializeField] private float fadeDuration = 1.2f;

        [Header("Sound Effects")]
        [SerializeField] private AudioClip jumpSfxClip;
        [SerializeField] private AudioClip collectSfxClip;
        [SerializeField] private AudioClip clueRevealSfxClip;
        [SerializeField] private float clueRevealMaxDuration = 10f;
        [SerializeField] private AudioClip shellReturnSfxClip;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.75f;

        private AudioSource bgmSource;
        private AudioSource sfxSource;
        private AudioSource clueSource;
        private Coroutine fadeCoroutine;
        private Coroutine clueStopCoroutine;
        private AudioClip currentBgmClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            bgmSource.spatialBlend = 0f;
            bgmSource.volume = bgmVolume;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = sfxVolume;

            clueSource = gameObject.AddComponent<AudioSource>();
            clueSource.loop = false;
            clueSource.playOnAwake = false;
            clueSource.spatialBlend = 0f;
            clueSource.volume = sfxVolume;
        }

        public void PlayCalmMusic()
        {
            PlayBGM(calmBgmClip);
        }

        public void PlaySuspenseMusic()
        {
            PlayBGM(suspenseBgmClip);
        }

        private void PlayBGM(AudioClip targetClip)
        {
            if (targetClip == null || bgmSource == null) return;
            if (currentBgmClip == targetClip && bgmSource.isPlaying) return;

            currentBgmClip = targetClip;

            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            fadeCoroutine = StartCoroutine(CrossfadeBgmRoutine(targetClip));
        }

        private IEnumerator CrossfadeBgmRoutine(AudioClip nextClip)
        {
            if (bgmSource.isPlaying)
            {
                float startVol = bgmSource.volume;
                float t = 0f;
                while (t < fadeDuration * 0.5f)
                {
                    t += Time.deltaTime;
                    bgmSource.volume = Mathf.Lerp(startVol, 0f, t / (fadeDuration * 0.5f));
                    yield return null;
                }
                bgmSource.Stop();
            }

            bgmSource.clip = nextClip;
            bgmSource.volume = 0f;
            bgmSource.Play();

            float tIn = 0f;
            while (tIn < fadeDuration * 0.5f)
            {
                tIn += Time.deltaTime;
                bgmSource.volume = Mathf.Lerp(0f, bgmVolume, tIn / (fadeDuration * 0.5f));
                yield return null;
            }
            bgmSource.volume = bgmVolume;
        }

        public void PlayJumpSFX()
        {
            PlaySFX(jumpSfxClip, 0.55f);
        }

        public void PlayCollectSFX()
        {
            PlaySFX(collectSfxClip, 0.85f);
        }

        public void PlayClueRevealSFX()
        {
            if (clueRevealSfxClip == null || clueSource == null) return;
            if (clueStopCoroutine != null) StopCoroutine(clueStopCoroutine);

            clueSource.Stop();
            clueSource.clip = clueRevealSfxClip;
            clueSource.volume = sfxVolume * 0.9f;
            clueSource.time = 0f;
            clueSource.Play();

            if (clueRevealMaxDuration > 0f)
            {
                clueStopCoroutine = StartCoroutine(StopClueAfterDurationRoutine(clueRevealMaxDuration));
            }
        }

        private IEnumerator StopClueAfterDurationRoutine(float duration)
        {
            float fadeOutTime = Mathf.Min(1.0f, duration * 0.2f);
            float playTime = Mathf.Max(0f, duration - fadeOutTime);
            yield return new WaitForSeconds(playTime);

            float startVol = clueSource.volume;
            float t = 0f;
            while (t < fadeOutTime && clueSource.isPlaying)
            {
                t += Time.deltaTime;
                clueSource.volume = Mathf.Lerp(startVol, 0f, t / fadeOutTime);
                yield return null;
            }
            clueSource.Stop();
            clueSource.volume = sfxVolume * 0.9f;
        }

        public void PlayShellReturnSFX()
        {
            PlaySFX(shellReturnSfxClip, 0.9f);
        }

        public void PlayMusicClip(AudioClip clip)
        {
            PlayBGM(clip);
        }

        public void PlaySFXClip(AudioClip clip, float scale = 1f)
        {
            PlaySFX(clip, scale);
        }

        private void PlaySFX(AudioClip clip, float scale = 1f)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, sfxVolume * scale);
        }
    }
}
