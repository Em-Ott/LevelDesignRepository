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
    [SerializeField, Range(0f, 0.1f)] private float _dayBirds = 0.012f;
    [SerializeField, Range(0f, 0.1f)] private float _distantBirds = 0.008f;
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
    [SerializeField] private RoomDialogue _dialogue = new RoomDialogue();

    private SceneProgression _sceneProgression;
    private Transform _listener;
    private AudioLowPassFilter _roomTone;
    private bool _sayingGoodbye;

    void Start()
    {
        DontDestroyOnLoad(this.gameObject);
        if (Application.platform != RuntimePlatform.WebGLPlayer)
        {
            // Only the background sources share this object. Voices stay on their speakers.
            _roomTone = gameObject.AddComponent<AudioLowPassFilter>();
            _roomTone.lowpassResonanceQ = 0.71f;
            _roomTone.enabled = false;
        }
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
        _listener = null;
        if (_roomTone != null)
        {
            _roomTone.enabled = _sceneProgression.Phase == GamePhases.Play_Third;
            _roomTone.cutoffFrequency = 12500f;
        }
        _sayingGoodbye = false;
        _stepsSource.Stop();
        _stepsSource.panStereo = 0f;
        StartCoroutine(BeginDialogue(_sceneProgression.Phase));
        Debug.Log($"[AudioManager] - {scene.name}, phase: {_sceneProgression.Phase}");

        switch (_sceneProgression.Phase)
        {
            case GamePhases.InShelter:
                _stepsSource.clip = _shelterSteps;
                _stepsSource.PlayDelayed(4.4f);
                ChangeClip(_ambienceSource, _shelterAmbience, 0.55f);
                ChangeClip(_extraSource, _shelterLights, 0.14f);
                ChangeClip(_musicSource, null, 0f);
                break;
            case GamePhases.Eat_First:
                _stepsSource.clip = _kitchenSteps;
                ChangeClip(_ambienceSource, _kitchenAmbience, 1f);
                ChangeClip(_extraSource, _birds, _dayBirds);
                StartCoroutine(KitchenScore(_tenseMusic, 0.12f, _dialogue.Reassure, RoomDialogue.ReassureDelay));
                break;
            case GamePhases.Play_First:
                // night, nothing outside the window
                ChangeClip(_ambienceSource, _livingRoomAmbience, 0.25f);
                ChangeClip(_extraSource, null, 0f);
                StartCoroutine(FirstPiano());
                break;
            case GamePhases.Eat_Second:
                ChangeClip(_ambienceSource, _kitchenAmbience, 1f);
                ChangeClip(_extraSource, _birds, _distantBirds);
                StartCoroutine(KitchenScore(_peacefulMusic, 0.18f, _dialogue.CallHome));
                break;
            case GamePhases.Play_Second:
                ChangeClip(_ambienceSource, _livingRoomAmbience, 0.25f);
                ChangeClip(_extraSource, _birds, _dayBirds);
                ChangeClip(_musicSource, _playfulMusic, 0.27f);
                break;
            case GamePhases.Eat_Third:
                // dark outside
                ChangeClip(_ambienceSource, _kitchenAmbience, 1f);
                ChangeClip(_extraSource, null, 0f);
                StartCoroutine(KitchenScore(_peacefulMusic, 0.15f, _dialogue.CallAlice));
                break;
            case GamePhases.Play_Third:
                ChangeClip(_ambienceSource, _livingRoomAmbience, 0.21f);
                ChangeClip(_extraSource, _birds, _distantBirds);
                ChangeClip(_musicSource, _playfulMusic, 0.22f);
                StartCoroutine(FadeOutLater(_musicSource, _lastPlayMusicTime, _lastPlayFadeTime));
                break;
            case GamePhases.Death:
                SilencePlayer();
                _extraSource.Stop();
                _musicSource.Stop();
                _ambienceSource.Stop();
                StartCoroutine(Tomorrow());
                break;
            case GamePhases.End:
                ChangeClip(_ambienceSource, null, 0f);
                ChangeClip(_extraSource, null, 0f);
                ChangeClip(_musicSource, null, 0f);
                break;
        }
    }

    private IEnumerator FirstPiano()
    {
        yield return SwapClip(_musicSource, null, 0f);
        // Let us hear the room from under the table before the first chord.
        while (_dialogue.TimeInRoom < _sceneProgression.ScreenBlink.OpenTime + 0.65f) yield return null;
        yield return SwapClip(_musicSource, _playfulMusic, 0.24f);
    }

    private IEnumerator KitchenScore(AudioClip music, float level, AudioClip lastLine, float offset = 0f)
    {
        yield return SwapClip(_musicSource, music, level);
        if (lastLine == null || _listener == null) yield break;
        float open = _sceneProgression.ScreenBlink.OpenTime;
        while (_dialogue.TimeInRoom < open - 0.9f) yield return null;
        // Hold the same bed through the pauses on the other end of the phone.
        yield return Fade(_musicSource, level * 0.71f, 0.9f);
        if (lastLine == _dialogue.CallHome)
        {
            while (_dialogue.TimeInRoom < open + 9.5f) yield return null;
            yield return Fade(_musicSource, level * 0.54f, 1.35f);
            while (_dialogue.TimeInRoom < open + 19f) yield return null;
            yield return Fade(_musicSource, level * 0.71f, 1.6f);
        }
        while (_dialogue.TimeInRoom < open + offset + lastLine.length + 0.35f) yield return null;
        yield return Fade(_musicSource, level, 2f);
    }

    private IEnumerator Tomorrow()
    {
        float open = _sceneProgression.ScreenBlink.OpenTime;
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, open - 0.45f));
        _ambienceSource.clip = _whiteNoise;
        _ambienceSource.volume = 0f;
        _ambienceSource.Play();
        yield return Fade(_ambienceSource, 0.9f, 3.45f);
        yield return Fade(_ambienceSource, 0.67f, 20f);
        yield return Fade(_ambienceSource, 0f, 7f);
        _ambienceSource.Stop();
    }

    private IEnumerator BeginDialogue(GamePhases phase)
    {
        yield return null;
        _listener = Camera.main != null ? Camera.main.transform : null;
        if (_listener == null) yield break;
        _dialogue.Begin(phase, _listener, _sceneProgression.ScreenBlink.OpenTime);
        if (phase == GamePhases.InShelter)
        {
            // Pull the barking behind the conversation, then leave space for the promise.
            while (_dialogue.TimeInRoom < 6f) yield return null;
            yield return Fade(_ambienceSource, 0.16f);
            while (_dialogue.TimeInRoom < 33f) yield return null;
            StartCoroutine(Fade(_extraSource, 0.055f, 3.5f));
            yield return Fade(_ambienceSource, 0.055f, 3.5f);
        }
    }

    private void LateUpdate()
    {
        if (_listener != null) _dialogue.Follow(_sceneProgression.Phase, _listener, _stepsSource);
    }

    public bool TryPlayFarewell(System.Action onFinished)
    {
        if (_sayingGoodbye) return true;
        if (!_dialogue.StartFarewell()) return false;
        _sayingGoodbye = true;
        StopAllCoroutines();
        StartCoroutine(Farewell(onFinished));
        return true;
    }

    private IEnumerator Farewell(System.Action onFinished)
    {
        // Let the last purr be heard on the catch, then clear the first words.
        if (_sceneProgression.PlayerObj != null)
        {
            foreach (AudioSource source in _sceneProgression.PlayerObj.GetComponents<AudioSource>())
            {
                StartCoroutine(Fade(source, 0f, RoomDialogue.FarewellLead - 0.05f));
            }
        }
        StartCoroutine(Fade(_musicSource, 0f, RoomDialogue.FarewellLead));
        StartCoroutine(Fade(_extraSource, 0f, 1.6f));
        while (_dialogue.TimeInRoom < RoomDialogue.FarewellLead) yield return null;
        SilencePlayer();
        // The room recedes through "Mittens" and is gone by "I'm here for you".
        float start = _ambienceSource.volume;
        while (_dialogue.TimeInRoom < 8.2f)
        {
            float t = _dialogue.TimeInRoom;
            if (_roomTone != null)
                _roomTone.cutoffFrequency = Mathf.SmoothStep(12500f, 850f, Mathf.InverseLerp(1.8f, 6.1f, t));
            _ambienceSource.volume = Mathf.SmoothStep(start, 0f, Mathf.InverseLerp(2.3f, 8.2f, t));
            yield return null;
        }
        _ambienceSource.Stop();
        while (_dialogue.TimeInRoom < _dialogue.Farewell.length + 1.5f) yield return null;
        onFinished();
    }

    private void SilencePlayer()
    {
        if (_sceneProgression.PlayerObj == null) return;
        foreach (AudioSource source in _sceneProgression.PlayerObj.GetComponents<AudioSource>())
        {
            source.Stop();
            source.mute = true;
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

    private IEnumerator Fade(AudioSource source, float volume, float seconds = -1f)
    {
        if (seconds < 0f) seconds = _fadeTime;
        float start = source.volume;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            source.volume = Mathf.SmoothStep(start, volume, t / seconds);
            yield return null;
        }

        source.volume = volume;
    }

    private IEnumerator FadeOutLater(AudioSource source, float wait, float fadeTime)
    {
        yield return new WaitForSecondsRealtime(wait);

        yield return Fade(source, 0f, fadeTime);
        source.Stop();
    }
}
