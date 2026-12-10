using System.Collections.Generic;
using UnityEngine;

public class WalkingSoundSFX : MonoBehaviour
{
    public List<AudioClip> audioClips;
    public AudioClip currentClip { get; set; } // 0 = tile, 1 = floor, 2 = carpet
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private float _minSpeed = 0.2f;
    private Rigidbody _rigidBody;

    void Start()
    {
        _rigidBody = GetComponentInChildren<Rigidbody>();
    }

    void Update()
    {
        Vector3 velocity = _rigidBody.linearVelocity;
        velocity.y = 0;

        if (velocity.magnitude > _minSpeed && currentClip != null)
        {
            if (_audioSource.clip != currentClip)
            {
                _audioSource.clip = currentClip;
                _audioSource.Play();
            }
            else if (!_audioSource.isPlaying)
            {
                _audioSource.UnPause();
            }
        }
        else if (_audioSource.isPlaying)
        {
            _audioSource.Pause();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Check if the object entering the trigger has a specific tag
        if (other.gameObject.name == "Carpet")
        {
            currentClip = audioClips[2];
            Debug.Log("On Carpet");

        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Check if the object entering the trigger has a specific tag
        if (other.gameObject.name == "Carpet")
        {
            currentClip = audioClips[1];
            Debug.Log("Off Carpet");

        }
    }
}
