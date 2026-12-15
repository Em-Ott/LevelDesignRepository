using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Tools > Bake All Phases bakes the lighting of the open scene and saves it.
/// In a room with PhaseLightmaps (Kitchen, Living Room) every phase is baked on its own: only that phase's
/// parent object is turned on, then its lightmaps, light probes and reflections are saved into
/// Assets/Lighting/[scene]/[phase] and PhaseLightmaps is pointed at the new results.
/// Any other scene (the Shelter) is baked once, the normal way.
/// </summary>
public static class PhaseLightingBaker
{
    private const string MenuPath = "Tools/Bake All Phases";
    private const string LogTag = "[Bake All Phases]";

    /// <summary>
    /// Light shafts and dust are see-through volumes. Baked into the reflections they would show up
    /// as glowing fog on every shiny surface, so they are hidden while the reflections bake.
    /// </summary>
    private static readonly string[] HiddenFromReflections = { "Custom/Light Shaft", "Custom/Dust Mote" };

    private struct PhaseParent
    {
        public GamePhases Phase;
        public GameObject Parent;
    }

    [MenuItem(MenuPath, true)]
    private static bool CanBake()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && !Lightmapping.isRunning;
    }

    [MenuItem(MenuPath)]
    private static void BakeAllPhases()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        PhaseLightmaps phaseLightmaps = Object.FindFirstObjectByType<PhaseLightmaps>(FindObjectsInactive.Include);
        List<PhaseParent> phases = FindPhaseParents();

        if (phaseLightmaps == null || phases.Count == 0)
        {
            if (Lightmapping.Bake())
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"{LogTag} - {scene.name} baked");
            }
            return;
        }

        BakePhases(scene, phaseLightmaps, phases);
    }

    /// <summary>
    /// Reads each phase's parent object from the room's tracker, the same objects it turns on and off in game.
    /// </summary>
    private static List<PhaseParent> FindPhaseParents()
    {
        KitchenTracker kitchen = Object.FindFirstObjectByType<KitchenTracker>(FindObjectsInactive.Include);
        if (kitchen != null)
        {
            return ReadParents(kitchen,
                ("FirstEat", GamePhases.Eat_First),
                ("SecondEat", GamePhases.Eat_Second),
                ("ThirdEat", GamePhases.Eat_Third),
                ("DeathScene", GamePhases.Death));
        }

        LivingRoomTracker livingRoom = Object.FindFirstObjectByType<LivingRoomTracker>(FindObjectsInactive.Include);
        if (livingRoom != null)
        {
            return ReadParents(livingRoom,
                ("FirstPlay", GamePhases.Play_First),
                ("SecondPlay", GamePhases.Play_Second),
                ("ThirdPlay", GamePhases.Play_Third));
        }

        return new List<PhaseParent>();
    }

    private static List<PhaseParent> ReadParents(Object tracker, params (string Field, GamePhases Phase)[] fields)
    {
        SerializedObject serializedTracker = new SerializedObject(tracker);
        List<PhaseParent> parents = new List<PhaseParent>();
        foreach ((string field, GamePhases phase) in fields)
        {
            GameObject parent = serializedTracker.FindProperty(field)?.objectReferenceValue as GameObject;
            if (parent == null)
            {
                Debug.LogWarning($"{LogTag} - {tracker.GetType().Name} has no object for {phase}, skipping it");
                continue;
            }
            parents.Add(new PhaseParent { Phase = phase, Parent = parent });
        }
        return parents;
    }

    private static void BakePhases(Scene scene, PhaseLightmaps phaseLightmaps, List<PhaseParent> phases)
    {
        Dictionary<GameObject, bool> wasActive = phases.ToDictionary(p => p.Parent, p => p.Parent.activeSelf);
        AmbientMode ambientMode = RenderSettings.ambientMode;
        Color ambientLight = RenderSettings.ambientLight;

        List<PhaseLightingData> baked = new List<PhaseLightingData>();
        string firstLayout = null;
        GamePhases firstPhase = default;
        Renderer fixture = phaseLightmaps.LightFixture;
        Material originalMaterial = fixture != null ? fixture.sharedMaterial : null;

        try
        {
            // Leave the preview phase in the scene lighting data after the final bake.
            foreach (PhaseParent phase in phases.OrderBy(p => wasActive[p.Parent]))
            {
                foreach (PhaseParent other in phases)
                {
                    other.Parent.SetActive(other.Parent == phase.Parent);
                }

                string folder = $"Assets/Lighting/{scene.name}/{phase.Phase}";
                string dataPath = $"{folder}/{scene.name} {phase.Phase}.asset";
                PhaseLightingData data = AssetDatabase.LoadAssetAtPath<PhaseLightingData>(dataPath);

                phaseLightmaps.SetFixture(data);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = data != null ? data.AmbientColor : ambientLight;

                Lightmapping.Clear();
                if (!Lightmapping.Bake())
                {
                    Debug.LogWarning($"{LogTag} - stopped at {phase.Phase}. The phases before it were saved; run it again to finish.");
                    return;
                }

                // Every phase has to place objects in the lightmaps the same way, since PhaseLightmaps keeps one layout.
                string layout = DescribeLayout(scene);
                if (firstLayout == null)
                {
                    firstLayout = layout;
                    firstPhase = phase.Phase;
                }
                else if (layout != firstLayout)
                {
                    Debug.LogWarning($"{LogTag} - {phase.Phase} placed objects in the lightmaps differently from {firstPhase}. Lightmapped objects should sit outside the phase parents.");
                }

                baked.Add(SavePhase(phase, folder, dataPath, data));
                Debug.Log($"{LogTag} - {scene.name} {phase.Phase} baked");
            }

            SaveLayout(scene, phaseLightmaps, baked);
        }
        finally
        {
            foreach (KeyValuePair<GameObject, bool> pair in wasActive)
            {
                pair.Key.SetActive(pair.Value);
            }
            if (fixture != null)
            {
                fixture.sharedMaterial = originalMaterial;
            }
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientLight;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"{LogTag} - {scene.name} done: {string.Join(", ", baked.Select(d => d.Phase))}");
    }

    /// <summary>
    /// Copies the lightmaps and light probes that were just baked into the phase's folder, then bakes its reflections.
    /// </summary>
    private static PhaseLightingData SavePhase(PhaseParent phase, string folder, string dataPath, PhaseLightingData data)
    {
        CreateFolder(folder);
        LightmapData[] lightmaps = LightmapSettings.lightmaps;
        List<Texture2D> colors = new List<Texture2D>();
        List<Texture2D> directions = new List<Texture2D>();
        for (int i = 0; i < lightmaps.Length; i++)
        {
            colors.Add(CopyTexture(lightmaps[i].lightmapColor, $"{folder}/Lightmap-{i}"));
            if (lightmaps[i].lightmapDir != null)
            {
                directions.Add(CopyTexture(lightmaps[i].lightmapDir, $"{folder}/Lightmap-{i}-dir"));
            }
        }

        SphericalHarmonicsL2[] probes = LightmapSettings.lightProbes != null
            ? LightmapSettings.lightProbes.bakedProbes
            : new SphericalHarmonicsL2[0];
        float[] coefficients = new float[probes.Length * 27];
        for (int p = 0; p < probes.Length; p++)
        {
            for (int channel = 0; channel < 3; channel++)
            {
                for (int k = 0; k < 9; k++)
                {
                    coefficients[p * 27 + channel * 9 + k] = probes[p][channel, k];
                }
            }
        }

        if (data == null)
        {
            data = ScriptableObject.CreateInstance<PhaseLightingData>();
            AssetDatabase.CreateAsset(data, dataPath);
        }
        data.Phase = phase.Phase;
        data.LightmapColor = colors.ToArray();
        data.LightmapDirection = directions.ToArray();
        data.AmbientColor = RenderSettings.ambientLight;
        data.ProbeCoefficients = coefficients;
        EditorUtility.SetDirty(data);

        BakeReflections(phase, folder);
        return data;
    }

    private static Texture2D CopyTexture(Texture2D source, string pathWithoutExtension)
    {
        string sourcePath = AssetDatabase.GetAssetPath(source);
        string path = pathWithoutExtension + Path.GetExtension(sourcePath);
        if (File.Exists(path))
        {
            // Keep existing GUIDs and per-platform importer settings on a rebake.
            File.Copy(sourcePath, path, true);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
        else if (!AssetDatabase.CopyAsset(sourcePath, path))
        {
            throw new IOException($"Cannot copy {sourcePath} to {path}");
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static void BakeReflections(PhaseParent phase, string folder)
    {
        ReflectionProbe probe = phase.Parent.GetComponentInChildren<ReflectionProbe>();
        if (probe == null)
        {
            return;
        }

        List<GameObject> hidden = phase.Parent.GetComponentsInChildren<Renderer>()
            .Where(r => r.sharedMaterials.Any(m => m != null && HiddenFromReflections.Contains(m.shader.name)))
            .Select(r => r.gameObject)
            .Distinct()
            .ToList();

        string path = $"{folder}/Reflections.exr";
        bool bakedProbe;
        try
        {
            foreach (GameObject effect in hidden)
            {
                effect.SetActive(false);
            }
            bakedProbe = Lightmapping.BakeReflectionProbe(probe, path);
        }
        finally
        {
            foreach (GameObject effect in hidden)
            {
                effect.SetActive(true);
            }
        }

        if (!bakedProbe)
        {
            Debug.LogWarning($"{LogTag} - the reflections of {phase.Phase} did not bake");
            return;
        }

        AssetDatabase.ImportAsset(path);
        probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(path);
        EditorUtility.SetDirty(probe);
    }

    /// <summary>
    /// Records where every lightmapped object sits in the lightmaps, so PhaseLightmaps can put it back in game.
    /// </summary>
    private static void SaveLayout(Scene scene, PhaseLightmaps phaseLightmaps, List<PhaseLightingData> baked)
    {
        List<MeshRenderer> renderers = LightmappedRenderers(scene, true).ToList();

        SerializedObject serialized = new SerializedObject(phaseLightmaps);
        WriteArray(serialized.FindProperty("PhaseLighting"), baked.OrderBy(d => (int)d.Phase).ToList(), (p, v) => p.objectReferenceValue = v);
        WriteArray(serialized.FindProperty("LightmappedRenderers"), renderers, (p, v) => p.objectReferenceValue = v);
        WriteArray(serialized.FindProperty("LightmapIndices"), renderers, (p, v) => p.intValue = v.lightmapIndex);
        WriteArray(serialized.FindProperty("LightmapScaleOffsets"), renderers, (p, v) => p.vector4Value = v.lightmapScaleOffset);
        serialized.ApplyModifiedProperties();
    }

    private static void WriteArray<T>(SerializedProperty array, IList<T> values, System.Action<SerializedProperty, T> write)
    {
        array.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
        {
            write(array.GetArrayElementAtIndex(i), values[i]);
        }
    }

    private static string DescribeLayout(Scene scene)
    {
        StringBuilder layout = new StringBuilder();
        foreach (MeshRenderer renderer in LightmappedRenderers(scene, false))
        {
            layout.AppendLine($"{renderer.GetInstanceID()} {renderer.lightmapIndex} {renderer.lightmapScaleOffset.ToString("F6")}");
        }
        return layout.ToString();
    }

    private static IEnumerable<MeshRenderer> LightmappedRenderers(Scene scene, bool includeInactive)
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(includeInactive))
            .Where(r => r.lightmapIndex >= 0 && r.lightmapIndex < 0xFFFE);
    }

    private static void CreateFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        CreateFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
