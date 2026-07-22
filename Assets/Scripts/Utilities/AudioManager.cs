using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// AudioManager.cs - Manages all audio in the game.
/// Uses object pooling for SFX, supports music crossfade,
/// and provides volume controls.
/// 
/// Usage: AudioManager.Instance.PlaySFX("cash_register");
/// </summary>
public class AudioManager : MonoBehaviour
{
    #region ─── SERIALIZED FIELDS ────────────────────────────────
    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource ambientSource;

    [Header("Music Tracks")]
    [SerializeField] private AudioClip[] musicTracks;
    [SerializeField] private float musicVolume = 0.7f;
    [SerializeField] private float sfxVolume = 0.8f;
    [SerializeField] private float musicCrossfadeDuration = 2f;

    [Header("SFX Pooling")]
    [SerializeField] private int sfxPoolSize = 10;
    [SerializeField] private GameObject sfxSourcePrefab;

    [Header("Default SFX")]
    [SerializeField] private AudioClip defaultClickSound;
    #endregion

    #region ─── PRIVATE FIELDS ──────────────────────────────────
    private Dictionary<string, AudioClip> _sfxClips = new Dictionary<string, AudioClip>();
    private List<AudioSource> _sfxPool = new List<AudioSource>();
    private int _currentTrackIndex = -1;
    private Coroutine _crossfadeCoroutine;
    private bool _isMusicPaused;
    #endregion

    #region ─── PROPERTIES ──────────────────────────────────────
    public float MusicVolume
    {
        get => musicVolume;
        set
        {
            musicVolume = Mathf.Clamp01(value);
            if (musicSource != null)
                musicSource.volume = musicVolume;
        }
    }

    public float SFXVolume
    {
        get => sfxVolume;
        set
        {
            sfxVolume = Mathf.Clamp01(value);
            if (sfxSource != null)
                sfxSource.volume = sfxVolume;
        }
    }

    public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;
    public bool IsMusicPaused => _isMusicPaused;
    #endregion

    #region ─── UNITY LIFECYCLE ─────────────────────────────────
    private void Awake()
    {
        InitializeAudio();
    }

    private void Start()
    {
        // Load SFX clips from Resources/SFX folder
        LoadSFXClips();

        // Start playing random music track
        if (musicTracks.Length > 0)
        {
            PlayRandomMusic();
        }
    }

    /// <summary>
    /// Initializes audio sources and SFX pool.
    /// </summary>
    private void InitializeAudio()
    {
        // Create audio sources if not assigned
        if (musicSource == null)
        {
            GameObject musicObj = new GameObject("MusicSource");
            musicObj.transform.SetParent(transform);
            musicSource = musicObj.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            GameObject sfxObj = new GameObject("SFXSource");
            sfxObj.transform.SetParent(transform);
            sfxSource = sfxObj.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }

        if (ambientSource == null)
        {
            GameObject ambObj = new GameObject("AmbientSource");
            ambObj.transform.SetParent(transform);
            ambientSource = ambObj.AddComponent<AudioSource>();
            ambientSource.loop = true;
            ambientSource.playOnAwake = false;
            ambientSource.volume = 0.3f;
        }

        // Set initial volumes
        musicSource.volume = musicVolume;
        sfxSource.volume = sfxVolume;

        // Create SFX pool
        if (sfxSourcePrefab != null)
        {
            for (int i = 0; i < sfxPoolSize; i++)
            {
                GameObject poolObj = Instantiate(sfxSourcePrefab, transform);
                AudioSource poolSource = poolObj.GetComponent<AudioSource>();
                if (poolSource != null)
                {
                    poolSource.playOnAwake = false;
                    _sfxPool.Add(poolSource);
                    poolObj.SetActive(false);
                }
            }
        }
    }

    /// <summary>
    /// Loads all SFX clips from Resources/Audio/SFX.
    /// </summary>
    private void LoadSFXClips()
    {
        AudioClip[] clips = Resources.LoadAll<AudioClip>("Audio/SFX");
        foreach (var clip in clips)
        {
            if (!_sfxClips.ContainsKey(clip.name))
            {
                _sfxClips[clip.name] = clip;
            }
        }
        Debug.Log($"[AudioManager] Loaded {_sfxClips.Count} SFX clips.");
    }
    #endregion

    #region ─── SFX ─────────────────────────────────────────────
    /// <summary>
    /// Plays a SFX by name.
    /// </summary>
    public void PlaySFX(string clipName)
    {
        if (string.IsNullOrEmpty(clipName)) return;

        AudioClip clip = GetSFXClip(clipName);
        if (clip == null)
        {
            Debug.LogWarning($"[AudioManager] SFX clip not found: {clipName}");
            return;
        }

        // Try to use pooled source for overlapping sounds
        AudioSource poolSource = GetAvailablePoolSource();
        if (poolSource != null)
        {
            poolSource.gameObject.SetActive(true);
            poolSource.clip = clip;
            poolSource.volume = sfxVolume;
            poolSource.Play();
            StartCoroutine(ReturnToPoolAfterPlay(poolSource, clip.length));
        }
        else
        {
            // Fallback to main SFX source
            sfxSource.PlayOneShot(clip, sfxVolume);
        }
    }

    /// <summary>
    /// Plays a SFX at a specific world position.
    /// </summary>
    public void PlaySFXAtPosition(string clipName, Vector3 position)
    {
        AudioClip clip = GetSFXClip(clipName);
        if (clip == null) return;

        AudioSource.PlayClipAtPoint(clip, position, sfxVolume);
    }

    /// <summary>
    /// Gets a clip by name, with fallback to default click.
    /// </summary>
    private AudioClip GetSFXClip(string name)
    {
        if (_sfxClips.ContainsKey(name))
            return _sfxClips[name];

        // Try to load on demand
        AudioClip clip = Resources.Load<AudioClip>($"Audio/SFX/{name}");
        if (clip != null)
        {
            _sfxClips[name] = clip;
            return clip;
        }

        // Fallback to default click
        return defaultClickSound;
    }

    /// <summary>
    /// Gets an available audio source from the pool.
    /// </summary>
    private AudioSource GetAvailablePoolSource()
    {
        foreach (var source in _sfxPool)
        {
            if (!source.isPlaying)
                return source;
        }
        return null;
    }

    /// <summary>
    /// Returns a pooled source to inactive after playing.
    /// </summary>
    private IEnumerator ReturnToPoolAfterPlay(AudioSource source, float delay)
    {
        yield return new WaitForSeconds(delay + 0.1f);
        if (source != null)
        {
            source.Stop();
            source.gameObject.SetActive(false);
        }
    }
    #endregion

    #region ─── MUSIC ───────────────────────────────────────────
    /// <summary>
    /// Plays a music track by index.
    /// </summary>
    public void PlayMusic(int trackIndex)
    {
        if (trackIndex < 0 || trackIndex >= musicTracks.Length) return;
        if (musicSource == null) return;

        if (_crossfadeCoroutine != null)
            StopCoroutine(_crossfadeCoroutine);

        _crossfadeCoroutine = StartCoroutine(CrossfadeMusic(trackIndex));
    }

    /// <summary>
    /// Plays a random music track.
    /// </summary>
    public void PlayRandomMusic()
    {
        if (musicTracks.Length == 0) return;

        int newIndex;
        do
        {
            newIndex = UnityEngine.Random.Range(0, musicTracks.Length);
        } while (newIndex == _currentTrackIndex && musicTracks.Length > 1);

        PlayMusic(newIndex);
    }

    /// <summary>
    /// Crossfades between current and new music track.
    /// </summary>
    private IEnumerator CrossfadeMusic(int newIndex)
    {
        if (musicSource.isPlaying)
        {
            // Fade out
            float startVolume = musicSource.volume;
            float elapsed = 0f;
            while (elapsed < musicCrossfadeDuration)
            {
                elapsed += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / musicCrossfadeDuration);
                yield return null;
            }
            musicSource.Stop();
        }

        // Switch track
        _currentTrackIndex = newIndex;
        musicSource.clip = musicTracks[newIndex];
        musicSource.Play();

        // Fade in
        float fadeElapsed = 0f;
        while (fadeElapsed < musicCrossfadeDuration)
        {
            fadeElapsed += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(0f, musicVolume, fadeElapsed / musicCrossfadeDuration);
            yield return null;
        }

        musicSource.volume = musicVolume;
        _crossfadeCoroutine = null;
    }

    /// <summary>
    /// Stops music playback.
    /// </summary>
    public void StopMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
            _isMusicPaused = false;
        }
    }

    /// <summary>
    /// Pauses music.
    /// </summary>
    public void PauseMusic()
    {
        if (musicSource != null)
        {
            musicSource.Pause();
            _isMusicPaused = true;
        }
    }

    /// <summary>
    /// Resumes music.
    /// </summary>
    public void ResumeMusic()
    {
        if (musicSource != null && _isMusicPaused)
        {
            musicSource.UnPause();
            _isMusicPaused = false;
        }
    }
    #endregion

    #region ─── AMBIENT ─────────────────────────────────────────
    /// <summary>
    /// Plays ambient sound (e.g., store ambiance).
    /// </summary>
    public void PlayAmbient(AudioClip ambientClip)
    {
        if (ambientSource != null && ambientClip != null)
        {
            ambientSource.clip = ambientClip;
            ambientSource.Play();
        }
    }

    /// <summary>
    /// Stops ambient sound.
    /// </summary>
    public void StopAmbient()
    {
        if (ambientSource != null)
            ambientSource.Stop();
    }
    #endregion

    #region ─── SAVE/LOAD ───────────────────────────────────────
    /// <summary>
    /// Loads audio settings from save data.
    /// </summary>
    public void LoadSettings(float musicVol, float sfxVol, bool vibration)
    {
        MusicVolume = musicVol;
        SFXVolume = sfxVol;
    }
    #endregion
}
