using UnityEngine;

/// <summary>
/// The baked lighting of a room in one phase: its lightmaps, light probe coefficients and ambient color.
/// Each phase is baked with only its own parent object turned on, then saved into one of these.
/// </summary>
public class PhaseLightingData : ScriptableObject
{
    public GamePhases Phase;
    public Texture2D[] LightmapColor;
    public Texture2D[] LightmapDirection;
    public Color AmbientColor;
    public Material FixtureMaterial;

    /// <summary>
    /// 27 values per probe: 9 coefficients for red, then green, then blue.
    /// </summary>
    [HideInInspector] public float[] ProbeCoefficients;
}
