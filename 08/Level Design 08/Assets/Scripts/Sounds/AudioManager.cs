using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource _ambienceSource;
    [SerializeField] private AudioSource _extraSource; // birds, shelter lights
    [SerializeField] private AudioSource _musicSource;
    [SerializeField] private AudioSource _stepsSource;
    [SerializeField] private float _fadeTime = 1f;

    [Header("Ambience")]
    [SerializeField] private AudioClip _shelterAmbience;
    [SerializeField] private AudioClip _shelterLights;
    [SerializeField] private AudioClip _kitchenAmbience;
    [SerializeField] private AudioClip _livingRoomAmbience;
    [SerializeField] private AudioClip _birds;
    [SerializeField] private AudioClip _whiteNoise;

    [Header("Human Footsteps")]
    [SerializeField] private AudioClip _shelterSteps;
    [SerializeField] private AudioClip _kitchenSteps;

    [Header("Music")]
    [SerializeField] private AudioClip _tenseMusic;
    [SerializeField] private AudioClip _playfulMusic;
    [SerializeField] private AudioClip _peacefulMusic;
    [SerializeField] private float _lastPlayMusicTime = 8f; // music fades out after this in the last living room
    [SerializeField] private float _lastPlayFadeTime = 6f;

    private SceneProgression _sceneProgression;

    void Start()
    {
        DontDestroyOnLoad(this.gameObject);
        _sceneProgression = GameObject.FindGameObjectWithTag("SceneProgressor").GetComponent<SceneProgression>();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StopAllCoroutines();
        _stepsSource.Stop();
        Debug.Log($"[AudioManager] - {scene.name}, phase: {_sceneProgression.Phase}");

        switch (_sceneProgression.Phase)
        {
            case GamePhases.InShelter:
                _stepsSource.clip = _shelterSteps;
                _stepsSource.PlayDelayed(0.35f);
                ChangeClip(_ambienceSource, _shelterAmbience, 0.8f);
                ChangeClip(_extraSource, _shelterLights, 0.2f);
                ChangeClip(_musicSource, null, 0f);
                break;
            case GamePhases.Eat_First:
                // Let the time card clear before the footsteps start.
                _stepsSource.clip = _kitchenSteps;
                _stepsSource.PlayDelayed(4f);
                ChangeClip(_ambienceSource, _kitchenAmbience, 1f);
                ChangeClip(_extraSource, _birds, 0.3f);
                ChangeClip(_musicSource, _tenseMusic, 0.3f);
                break;
            case GamePhases.Play_First:
                // night, nothing outside the window
                ChangeClip(_ambienceSource, _livingRoomAmbience, 0.25f);
                ChangeClip(_extraSource, null, 0f);
                ChangeClip(_musicSource, _playfulMusic, 0.3f);
                break;
            case GamePhases.Eat_Second:
                ChangeClip(_ambienceSource, _kitchenAmbience, 1f);
                ChangeClip(_extraSource, _birds, 0.2f);
                ChangeClip(_musicSource, _peacefulMusic, 0.18f);
                break;
            case GamePhases.Play_Second:
                ChangeClip(_ambienceSource, _livingRoomAmbience, 0.25f);
                ChangeClip(_extraSource, _birds, 0.3f);
                ChangeClip(_musicSource, _playfulMusic, 0.3f);
                break;
            case GamePhases.Eat_Third:
                // dark outside
                ChangeClip(_ambienceSource, _kitchenAmbience, 1f);
                ChangeClip(_extraSource, null, 0f);
                ChangeClip(_musicSource, _peacefulMusic, 0.15f);
                break;
            case GamePhases.Play_Third:
                ChangeClip(_ambienceSource, _livingRoomAmbience, 0.25f);
                ChangeClip(_extraSource, _birds, 0.2f);
                ChangeClip(_musicSource, _playfulMusic, 0.3f);
                StartCoroutine(FadeOutLater(_musicSource, _lastPlayMusicTime, _lastPlayFadeTime));
                break;
            case GamePhases.Death:
                // Fade the last purr under the blink so only white noise carries into the empty kitchen.
                if (_sceneProgression.PlayerObj != null)
                {
                    foreach (AudioSource source in _sceneProgression.PlayerObj.GetComponents<AudioSource>())
                    {
                        ChangeClip(source, null, 0f);
                    }
                }
                ChangeClip(_ambienceSource, _whiteNoise, 1f);
                ChangeClip(_extraSource, null, 0f);
                ChangeClip(_musicSource, null, 0f);
                break;
            case GamePhases.End:
                ChangeClip(_ambienceSource, null, 0f);
                ChangeClip(_extraSource, null, 0f);
                ChangeClip(_musicSource, null, 0f);
                break;
        }
    }

    private void ChangeClip(AudioSource source, AudioClip clip, float volume)
    {
        if (source.clip == clip && source.isPlaying)
        {
            StartCoroutine(Fade(source, volume));
            return;
        }

        StartCoroutine(SwapClip(source, clip, volume));
    }

    private IEnumerator SwapClip(AudioSource source, AudioClip clip, float volume)
    {
        if (source.isPlaying)
        {
            yield return Fade(source, 0f);
            source.Stop();
        }

        source.clip = clip;
        if (clip == null)
        {
            yield break;
        }

        source.volume = 0f;
        source.Play();
        yield return Fade(source, volume);
    }

    private IEnumerator Fade(AudioSource source, float volume)
    {
        float start = source.volume;
        for (float t = 0f; t < _fadeTime; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(start, volume, t / _fadeTime);
            yield return null;
        }

        source.volume = volume;
    }

    private IEnumerator FadeOutLater(AudioSource source, float wait, float fadeTime)
    {
        yield return new WaitForSecondsRealtime(wait);

        float start = source.volume;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.Lerp(start, 0f, t / fadeTime);
            yield return null;
        }

        source.Stop();
    }
}
