using System.Collections.Generic;
using UnityEngine;

public class WalkingSoundSFX : MonoBehaviour
{
    public List<AudioClip> audioClips;
    public AudioClip currentClip { get; set; } // 0 = tile, 1 = floor, 2 = carpet
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private float _minSpeed = 0.2f;
    private Rigidbody _rigidBody;
    private PlayerAge _age;
    private float _baseVolume;
    private float _lastGroundContact = float.NegativeInfinity;

    void Start()
    {
        _rigidBody = GetComponentInChildren<Rigidbody>();
        _age = GetComponent<PlayerAge>();
        _baseVolume = _audioSource.volume;
    }

    void Update()
    {
        Vector3 velocity = _rigidBody.linearVelocity;
        velocity.y = 0;

        float speed = velocity.magnitude;
        bool grounded = Time.fixedTime - _lastGroundContact <= Time.fixedDeltaTime * 2f;
        if (grounded && speed > _minSpeed && currentClip != null)
        {
            _audioSource.volume = _baseVolume * (_age != null && _age.Age == Age.Sick ? 0.76f : 1f);
            _audioSource.pitch = Mathf.Clamp(0.7f + speed * 0.12f, 0.78f, 1.2f);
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

    private void OnCollisionStay(Collision collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                _lastGroundContact = Time.fixedTime;
                break;
            }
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
