using System;
using UnityEngine;

[Serializable]
public class RoomDialogue
{
    [Serializable]
    public struct Line
    {
        public AudioClip Clip;
        [Min(0)] public float Start;
        public bool IsVet;
    }

    public Line[] Shelter;
    public AudioClip Invite, Reassure, CallHome, CallAlice, Farewell;

    private Transform _owner, _vet, _actor, _head;
    private AudioSource[] _voices;
    private AudioLowPassFilter _tone;
    private AudioReverbFilter _reflections;
    private Vector3 _cage, _initialPosition;
    private double _start;
    private GamePhases _phase;
    private bool _walking;
    private float _fade;

    public float TimeInRoom => (float)(AudioSettings.dspTime - _start);
    public const float FarewellLead = 0.65f;
    public const float ReassureDelay = 4.65f;

    // These emitters live in the room and leave with it, including pending scheduled lines.
    public void Begin(GamePhases phase, Transform listener, float eyesOpen)
    {
        _phase = phase;
        _start = AudioSettings.dspTime;
        _fade = 1f;
        _walking = false;
        _voices = null;
        _tone = null;
        _reflections = null;
        _actor = null;
        _head = null;
        _owner = null;
        _vet = null;
        if (phase == GamePhases.InShelter)
        {
            _cage = listener.position;
            _owner = new GameObject("Visitor").transform;
            _vet = new GameObject("Vet").transform;
            foreach (Line line in Shelter)
            {
                Schedule(line.IsVet ? _vet : _owner, line.Clip, line.Start);
            }
            AddRoom(_vet, 0.82f, -1350f);
            AddTone(_vet, 8200f);
        }
        else if (phase == GamePhases.Eat_First || phase == GamePhases.Eat_Second ||
                 phase == GamePhases.Eat_Third || phase == GamePhases.Play_Third)
        {
            // Wait until KitchenTracker / LivingRoomTracker has enabled the correct owner.
            var person = UnityEngine.Object.FindFirstObjectByType<OwnerAnimator>();
            if (person != null)
            {
                _actor = person.transform;
                _initialPosition = _actor.position;
                var rig = person.GetComponentInChildren<Animator>();
                if (rig != null && rig.isHuman) _head = rig.GetBoneTransform(HumanBodyBones.Head);
            }

            _owner = new GameObject("Owner voice").transform;
            if (phase == GamePhases.Eat_First)
            {
                Schedule(_owner, Invite, eyesOpen + 0.15f);
                Schedule(_owner, Reassure, eyesOpen + ReassureDelay);
            }
            else if (phase == GamePhases.Eat_Second || phase == GamePhases.Eat_Third)
            {
                Schedule(_owner, phase == GamePhases.Eat_Second ? CallHome : CallAlice, eyesOpen);
            }
        }
        if (_owner != null)
        {
            _voices = _owner.GetComponents<AudioSource>();
            if (_voices.Length > 0)
            {
                _reflections = _vet != null ? AddRoom(_owner, 0.82f, -1450f) : AddRoom(_owner, 0.48f, -1740f);
                _tone = AddTone(_owner, 16000f);
            }
        }
    }

    // Keep effects on each speaker so neither the score nor the room bed is reverberated.
    private static AudioReverbFilter AddRoom(Transform speaker, float decay, float wet)
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer) return null;
        var room = speaker.gameObject.AddComponent<AudioReverbFilter>();
        room.reverbPreset = AudioReverbPreset.User;
        room.dryLevel = 0f;
        room.room = wet;
        room.roomHF = -680f;
        room.decayTime = decay;
        room.decayHFRatio = 0.63f;
        room.reflectionsLevel = -250f;
        room.reflectionsDelay = 0.011f;
        room.reverbLevel = -360f;
        room.reverbDelay = 0.019f;
        return room;
    }

    private static AudioLowPassFilter AddTone(Transform speaker, float cutoff)
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer) return null;
        var filter = speaker.gameObject.AddComponent<AudioLowPassFilter>();
        filter.lowpassResonanceQ = 0.71f;
        filter.cutoffFrequency = cutoff;
        return filter;
    }

    private void Schedule(Transform speaker, AudioClip clip, float offset)
    {
        if (clip == null) return;
        AudioSource voice = speaker.gameObject.AddComponent<AudioSource>();
        voice.clip = clip;
        voice.playOnAwake = false;
        voice.priority = 16;
        voice.dopplerLevel = 0f;
        voice.spatialBlend = 0.8f;
        voice.spread = 38f;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.minDistance = _vet != null ? 5.5f : 2.6f;
        voice.maxDistance = _vet != null ? 27f : 18f;
        voice.PlayScheduled(_start + offset);
    }

    public bool StartFarewell()
    {
        if (_phase != GamePhases.Play_Third || _owner == null || Farewell == null) return false;
        _start = AudioSettings.dspTime;
        Schedule(_owner, Farewell, FarewellLead);
        _voices = _owner.GetComponents<AudioSource>();
        _reflections = AddRoom(_owner, 0.32f, -1820f);
        _tone = AddTone(_owner, 15500f);
        return true;
    }

    public void Follow(GamePhases phase, Transform listener, AudioSource steps)
    {
        if (_owner == null) return;
        float t = TimeInRoom;
        if (_vet != null)
        {
            // Fixed world axes: turning the cat's head must not rotate the corridor.
            float approach = Mathf.SmoothStep(0f, 1f, (t - 4f) / 19f);
            float near = Mathf.SmoothStep(0f, 1f, (t - 22.8f) / 3.5f);
            _vet.position = _cage + new Vector3(Mathf.Lerp(10f, 2.8f, approach), 1.7f, -9f);
            _owner.position = Vector3.Lerp(_vet.position + Vector3.left * 1.6f,
                _cage + new Vector3(-0.4f, 0.65f, -5.6f), near);
            if (_tone != null) _tone.cutoffFrequency = Mathf.Lerp(7800f, 15800f, near);
            if (_reflections != null) _reflections.room = Mathf.Lerp(-1450f, -2180f, near);
            steps.panStereo = Vector3.Dot(listener.right, (_vet.position - listener.position).normalized) * 0.8f;
        }
        else
        {
            if (_head != null) _owner.position = _head.position;
            else _owner.position = _actor != null ? _actor.position + Vector3.up * 1.9f : listener.position;
            if (_phase == GamePhases.Eat_First && !_walking && _actor != null &&
                Vector3.Distance(_actor.position, _initialPosition) > 0.08f)
            {
                _walking = true;
                steps.Play();
            }
            if (_walking)
            {
                Vector3 direction = (_owner.position - listener.position).normalized;
                steps.panStereo = Vector3.Dot(listener.right, direction) * 0.7f;
            }
        }

        // A player can eat in the middle of a call. Fade as the eyes close.
        if (phase != _phase)
        {
            _fade = Mathf.MoveTowards(_fade, 0f, Time.unscaledDeltaTime / 0.32f);
            foreach (AudioSource source in _voices) source.volume = _fade;
            return;
        }
        if (_phase == GamePhases.Play_Third && _voices.Length > 0)
        {
            float focus = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3.8f, 10.5f, t));
            foreach (AudioSource source in _voices)
                source.spatialBlend = Mathf.Lerp(0.8f, 0.12f, focus);
            if (_reflections != null) _reflections.room = Mathf.Lerp(-1820f, -6500f, focus);
        }
        else if (_vet == null && _tone != null)
        {
            Vector3 offset = _owner.position - listener.position;
            float behind = Mathf.Max(0f, -Vector3.Dot(listener.forward, offset.normalized));
            float distance = Mathf.InverseLerp(2.6f, 9f, offset.magnitude);
            float cutoff = Mathf.Lerp(16500f, 9000f, distance) * (1f - 0.32f * behind);
            _tone.cutoffFrequency = Mathf.Lerp(_tone.cutoffFrequency, cutoff, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
        }
    }
}
