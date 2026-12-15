using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A room keeps one set of baked lighting per phase.
/// When the room loads, this puts on the lightmaps, light probes and ambient color
/// that were baked for the current phase.
/// </summary>
public class PhaseLightmaps : MonoBehaviour
{
    [SerializeField] private PhaseLightingData[] PhaseLighting;
    [SerializeField] private Renderer Fixture;
    public Renderer LightFixture => Fixture;
    private LightProbes runtimeProbes;

    /// <summary>
    /// Where each lightmapped object sits in the lightmaps. Every phase was baked with the same layout,
    /// so it is put back here in case the scene's own lighting gets rebaked later.
    /// </summary>
    [SerializeField] private Renderer[] LightmappedRenderers;
    [SerializeField] private int[] LightmapIndices;
    [SerializeField] private Vector4[] LightmapScaleOffsets;

    public void SetFixture(PhaseLightingData data)
    {
        if (Fixture != null && data != null && data.FixtureMaterial != null)
        {
            Fixture.sharedMaterial = data.FixtureMaterial;
        }
    }

    private void OnDestroy()
    {
        if (runtimeProbes != null)
        {
            Destroy(runtimeProbes);
        }
    }

    private void Start()
    {
        GameObject progressor = GameObject.FindGameObjectWithTag("SceneProgressor");
        if (progressor == null)
        {
            return;
        }

        GamePhases phase = progressor.GetComponent<SceneProgression>().Phase;
        foreach (PhaseLightingData data in PhaseLighting)
        {
            if (data != null && data.Phase == phase)
            {
                Apply(data);
                Debug.Log($"[PhaseLightmaps] - lighting set to {phase}");
                return;
            }
        }
    }

    private void Apply(PhaseLightingData data)
    {
        SetFixture(data);
        LightmapData[] lightmaps = new LightmapData[data.LightmapColor.Length];
        for (int i = 0; i < lightmaps.Length; i++)
        {
            lightmaps[i] = new LightmapData
            {
                lightmapColor = data.LightmapColor[i],
                lightmapDir = i < data.LightmapDirection.Length ? data.LightmapDirection[i] : null
            };
        }
        LightmapSettings.lightmaps = lightmaps;

        for (int i = 0; i < LightmappedRenderers.Length; i++)
        {
            if (LightmappedRenderers[i] != null)
            {
                LightmappedRenderers[i].lightmapIndex = LightmapIndices[i];
                LightmappedRenderers[i].lightmapScaleOffset = LightmapScaleOffsets[i];
            }
        }

        LightProbes sceneProbes = LightmapSettings.lightProbes;
        if (sceneProbes != null && data.ProbeCoefficients != null && data.ProbeCoefficients.Length == sceneProbes.count * 27)
        {
            runtimeProbes = Instantiate(sceneProbes);
            SphericalHarmonicsL2[] coefficients = runtimeProbes.bakedProbes;
            for (int p = 0; p < coefficients.Length; p++)
            {
                for (int channel = 0; channel < 3; channel++)
                {
                    for (int k = 0; k < 9; k++)
                    {
                        coefficients[p][channel, k] = data.ProbeCoefficients[p * 27 + channel * 9 + k];
                    }
                }
            }
            runtimeProbes.bakedProbes = coefficients;
            LightmapSettings.lightProbes = runtimeProbes;
        }

        RenderSettings.ambientLight = data.AmbientColor;
    }
}
