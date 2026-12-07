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
    [SerializeField] private PlayerAge _playerAge;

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
    }

    /// <summary>
    /// Gets a random clip from the corresponding cat age.
    /// </summary>
    /// <returns></returns>
    private AudioClip ClipForAge()
    {
        int num = (int)Random.Range(0, 2);
        AudioClip clip = null;
        switch (_playerAge.Age)
        {
            case Age.Kitten:
                clip = _kittenSounds[num];
                break;
            case Age.Adult:
                clip = _adultSounds[num];
                break;
            case Age.Sick:
                clip = _elderSounds[num];
                break;
        }

        return clip;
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
            PlayClip(false);
        }
    }
}
