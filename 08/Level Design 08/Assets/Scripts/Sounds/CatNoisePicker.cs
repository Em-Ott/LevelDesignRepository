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
                _audioSource.clip = _kittenPurr;
                break;
            case Age.Adult:
                _audioSource.clip = _adultPurr;
                break;
            case Age.Sick:
                _audioSource.clip = _elderPurr;
                break;
        }

        _audioSource.Play();
        Debug.Log($"[CatNoisePicker] - purr for age: {_playerAge.Age}");
    }

    private void PlayClip(bool clipsadded)
    {
        if (clipsadded)
        {
            _audioSource.clip = ClipForAge();
            _audioSource.Play();
        }

        Debug.Log($"[CatNoisePicker] - clip was supposed to play for age: {_playerAge.Age}");

    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            PlayClip(true);
        }
    }
}
