using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CatNoisePicker : MonoBehaviour
{
    [SerializeField] private AudioSource _audioSource;
    // The list should contain at least 5 elemtns.
    [SerializeField] private List<AudioClip> _kittenSounds; // Most of the elements should be hiss, and 1 or 2 meows
    [SerializeField] private List<AudioClip> _adultSounds;  // More meows, and purrs
    [SerializeField] private List<AudioClip> _elderSounds;  // Meows, purrs and yowls
    [SerializeField] private List<AudioClip> _lastPlaySounds; // last living room, half meows and half hisses
    [SerializeField] private AudioClip _kittenPurr;
    [SerializeField] private AudioClip _adultPurr;
    [SerializeField] private AudioClip _elderPurr;
    [System.Serializable]
    private struct ClipLevel
    {
        public AudioClip Clip;
        [Range(-24f, 0f)] public float GainDb;
        [Tooltip("Zero keeps the original bandwidth.")] public float LowPassHz;
    }

    [SerializeField] private ClipLevel[] _levels = System.Array.Empty<ClipLevel>();
    private float _baseVolume;
    private float _purrVolume;
    private AudioLowPassFilter _hissFilter;
    [SerializeField] private PlayerAge _playerAge;
    private SceneProgression _sceneProgression;

    void Start()
    {
        if (_playerAge == null)
        {
            _playerAge = GetComponent<PlayerAge>();
        }

        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
        }

        _baseVolume = _audioSource.volume;
        _sceneProgression = GameObject.FindGameObjectWithTag("SceneProgressor").GetComponent<SceneProgression>();
    }

    /// <summary>
    /// Gets a random clip from the corresponding cat age.
    /// </summary>
    /// <returns></returns>
    private AudioClip ClipForAge()
    {
        AudioClip clip = null;
        switch (_playerAge.Age)
        {
            case Age.Kitten:
                clip = _kittenSounds[Random.Range(0, _kittenSounds.Count)];
                break;
            case Age.Adult:
                clip = _adultSounds[Random.Range(0, _adultSounds.Count)];
                break;
            case Age.Sick:
                if (_sceneProgression.Phase == GamePhases.Play_Third)
                {
                    clip = _lastPlaySounds[Random.Range(0, _lastPlaySounds.Count)];
                }
                else
                {
                    clip = _elderSounds[Random.Range(0, _elderSounds.Count)];
                }
                break;
        }

        return clip;
    }

    // Called when the cat eats or plays
    public void Purr()
    {
        switch (_playerAge.Age)
        {
            case Age.Kitten:
                PlayVoice(_kittenPurr);
                break;
            case Age.Adult:
                PlayVoice(_adultPurr);
                break;
            case Age.Sick:
                PlayVoice(_elderPurr);
                break;
        }
    }

    private void PlayVoice(AudioClip clip)
    {
        if (clip == null || _audioSource.mute) return;
        float volume = _baseVolume;
        if (_hissFilter != null) _hissFilter.enabled = false;
        foreach (var level in _levels)
        {
            if (level.Clip != clip) continue;
            volume *= Mathf.Pow(10f, level.GainDb / 20f);
            if (level.LowPassHz > 0f && Application.platform != RuntimePlatform.WebGLPlayer)
            {
                if (_hissFilter == null) _hissFilter = _audioSource.gameObject.AddComponent<AudioLowPassFilter>();
                _hissFilter.enabled = true;
                _hissFilter.lowpassResonanceQ = 0.71f;
                _hissFilter.cutoffFrequency = level.LowPassHz;
            }
            break;
        }
        _purrVolume = clip == _kittenPurr || clip == _adultPurr || clip == _elderPurr ? volume : 0f;
        _audioSource.clip = clip;
        _audioSource.volume = volume;
        _audioSource.Play();
    }

    private void LateUpdate()
    {
        if (_hissFilter != null && _hissFilter.enabled && !_audioSource.isPlaying) _hissFilter.enabled = false;
        // Let the first breath carry across the blink without filling the entire time card.
        if (_purrVolume <= 0f || !_audioSource.isPlaying) return;
        float tail = Mathf.InverseLerp(0.75f, 2.65f, _audioSource.time);
        float ceiling = Mathf.SmoothStep(_purrVolume, 0f, tail);
        _audioSource.volume = Mathf.Min(_audioSource.volume, ceiling);
        if (tail >= 1f) _audioSource.Stop();
    }

    private void PlayClip(bool clipsadded)
    {
        if (clipsadded)
        {
            PlayVoice(ClipForAge());
        }

        Debug.Log($"[CatNoisePicker] - clip was supposed to play for age: {_playerAge.Age}");

    }

    public void InPain()
    {
        PlayVoice(_kittenSounds[0]);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            PlayClip(true);
        }
    }
}
