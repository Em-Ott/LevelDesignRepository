using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using TMPro;

public class ScreenBlink : MonoBehaviour
{
    [SerializeField] private Material blinkMaterial;
    [SerializeField] private float blinkDuration = 0.25f;
    [SerializeField] private TMP_Text Text;
    [SerializeField] private float HoldDuration;
    private Queue<string> _passageOfTimeText;
    public float OpenTime => HoldDuration + blinkDuration * 0.5f;

    private static readonly int BlinkProgressID = Shader.PropertyToID("_Blink_Amount");

    public void Start()
    {
        blinkMaterial.SetFloat(BlinkProgressID, 0f);
        _passageOfTimeText = new Queue<string>();
        _passageOfTimeText.Enqueue("3 Days Later");
        _passageOfTimeText.Enqueue("1 Month Later");
        _passageOfTimeText.Enqueue("4 Years Later");
        _passageOfTimeText.Enqueue("4 Years Later");
        _passageOfTimeText.Enqueue("6 Years Later");
        _passageOfTimeText.Enqueue("1 Year Later");
        _passageOfTimeText.Enqueue("Tomorrow");

        if (Text == null)
        {
            Text = GetComponentInChildren<TMP_Text>();
        }

        Text.enabled = false;
    }

    public void TriggerBlink(string location, SceneProgression sceneProgression)
    {
        StopAllCoroutines();
        if (Text != null) Text.enabled = false;
        StartCoroutine(BlinkSequenceRoutine(HoldDuration, location, sceneProgression));
    }

    private IEnumerator BlinkSequenceRoutine(float holdTime, string location, SceneProgression scene)
    {
        float halfDuration = Mathf.Max(0.01f, blinkDuration * 0.5f);

        // 1. Close eyes
        for (float t = 0f; t < halfDuration; t += Time.unscaledDeltaTime)
        {
            blinkMaterial.SetFloat(BlinkProgressID, Mathf.Clamp01(t / halfDuration));
            yield return null;
        }
        blinkMaterial.SetFloat(BlinkProgressID, 1.5f);
        yield return new WaitForSecondsRealtime(0.05f);
        SwitchScene(location, scene);

        // 2. Show passage of time text while eyes are closed
        if (Text != null && _passageOfTimeText.Count > 0)
        {
            Text.text = _passageOfTimeText.Dequeue();
            Text.enabled = true;
        }

        yield return new WaitForSecondsRealtime(holdTime);

        if (Text != null)
        {
            Text.enabled = false;
        }

        // 3. Open eyes
        for (float t = 0f; t < halfDuration; t += Time.unscaledDeltaTime)
        {
            blinkMaterial.SetFloat(BlinkProgressID, 1f - Mathf.Clamp01(t / halfDuration));
            yield return null;
        }
        blinkMaterial.SetFloat(BlinkProgressID, 0f);
    }

    private void OnDestroy()
    {
        // Reset material asset in Editor so it doesn't stay stuck closed after Play Mode
        if (blinkMaterial != null)
        {
            blinkMaterial.SetFloat(BlinkProgressID, 0f);
        }
    }

    private void SwitchScene(string location, SceneProgression progression)
    {
        switch (location)
        {
            case "Kitchen":
                progression.ToKitchen();
                break;
            case "Living Room":
                progression.ToLivingRoom();
                break;
            case "End":
                progression.ToKitchen();
                break;
        }
    }
}
