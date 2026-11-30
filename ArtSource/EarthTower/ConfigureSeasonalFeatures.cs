using System;
using System.Collections.Generic;
using System.Linq;
using _Project._Scripts.Items;
using _Project._Scripts.MapSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Enemy = _Project._Scripts.Enemy.Enemy;
using Object = UnityEngine.Object;

// Run with Unity's script command after authoring or rebuilding the seasonal stage prefabs.
public static class ConfigureSeasonalFeatures
{
    private const string TowerPrefabs = "Assets/_Project/_Prefabs/EarthTower";
    private const string SettingsPath = "Assets/_Project/_Data/_SO/MapData/SeasonalFeatureSettings.asset";
    private const string MaterialFolder = "Assets/_Project/_Mat/EarthTowerSeasonal";
    private const string FeatureName = "SeasonalFeature";
    private const float SafeEdge = 3.65f;
    private const float LedgeWidth = 1.35f;
    private const float LedgeGap = 0.22f;

    public static object Main()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Author seasonal prefabs in Edit Mode.");

        var settings = AssetDatabase.LoadAssetAtPath<SeasonalFeatureSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<SeasonalFeatureSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/_Project/_Mat", "EarthTowerSeasonal");

        var results = new List<object>();
        foreach (MapType season in Enum.GetValues(typeof(MapType)))
        {
            string[] stages = AssetDatabase.FindAssets("t:Prefab", new[] { $"{TowerPrefabs}/{season}/Stages50m" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path).ToArray();
            if (stages.Length != 18) throw new InvalidOperationException($"Expected 18 {season} stages, got {stages.Length}.");
            var art = new SeasonArt(season);
            foreach (string path in stages)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    results.Add(Configure(root, season, settings, art));
                    if (PrefabUtility.SaveAsPrefabAsset(root, path) == null)
                        throw new InvalidOperationException($"Could not save {path}.");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }
        AssetDatabase.SaveAssets();
        return results;
    }

    private static object Configure(GameObject root, MapType season, SeasonalFeatureSettings settings, SeasonArt art)
    {
        Transform stageRoot = root.transform;
        MapStage stage = root.GetComponent<MapStage>();
        var oldFeature = stage.SeasonalFeature;
        if (oldFeature != null) Object.DestroyImmediate(oldFeature.gameObject);

        Vector3 relativeSpawn = stageRoot.InverseTransformPoint(stage.PlayerSpawnPoint.FeetPosition);
        Vector3 normal = Mathf.Abs(relativeSpawn.x) > Mathf.Abs(relativeSpawn.z)
            ? Vector3.right * Mathf.Sign(relativeSpawn.x) : Vector3.forward * Mathf.Sign(relativeSpawn.z);
        Vector3 tangent = Vector3.Cross(normal, Vector3.up);
        BoxCollider[] allPlatforms = stageRoot.Find("Platforms").GetComponentsInChildren<BoxCollider>(true)
            .Where(box => box.name.StartsWith("Platform_", StringComparison.Ordinal))
            .ToArray();
        var platforms = allPlatforms
            .Select(box => new Landing(stageRoot, box, tangent, normal))
            .Where(landing => landing.Depth > 3f).OrderBy(landing => landing.TopY).ToArray();

        bool isLedge = season == MapType.Spring || season == MapType.Winter;
        Landing anchor = null;
        Landing upper = null;
        float ledgeX = 0f;
        var candidateRows = Enumerable.Range(1, platforms.Length - 3)
            .OrderBy(i => (platforms[i].HasEnemy ? 1 : 0) + (platforms[i + 1].HasEnemy ? 1 : 0))
            .ThenBy(i => Mathf.Abs(platforms[i].TopY - 19f));
        foreach (int row in candidateRows)
        {
            Landing lowerCandidate = platforms[row];
            Landing upperCandidate = platforms[row + 1];
            if (season == MapType.Spring && row == 1) continue;

            if (isLedge)
            {
                float side = lowerCandidate.X < 0f ? 1f : -1f;
                float candidateX = lowerCandidate.X + side * (lowerCandidate.HalfWidth + LedgeGap + LedgeWidth * 0.5f);
                if (Mathf.Abs(candidateX) + LedgeWidth * 0.5f > SafeEdge) continue;
                ledgeX = candidateX;
            }
            anchor = lowerCandidate;
            upper = upperCandidate;
            break;
        }
        if (anchor == null) throw new InvalidOperationException($"No clear internal feature location in {root.name}.");
        MoveEncounters(anchor.Box, upper.Box, platforms);

        var marker = new GameObject(FeatureName);
        marker.transform.SetParent(stageRoot, false);
        Vector3 zoneSize = Vector3.zero;
        ParticleSystem particles = null;
        LineRenderer bloomRing = null;
        if (isLedge)
        {
            marker.transform.localRotation = Quaternion.LookRotation(-normal);
            marker.transform.localPosition = tangent * ledgeX + normal * anchor.Depth + Vector3.up * anchor.TopY;
            marker.layer = anchor.Box.gameObject.layer;
            var support = marker.AddComponent<BoxCollider>();
            support.size = new Vector3(LedgeWidth, 0.30f, 1.38f);
            support.center = Vector3.down * support.size.y * 0.5f;
            support.sharedMaterial = anchor.Box.sharedMaterial;
            Block(marker.transform, "Ledge", support.center, support.size, art.Base);
            Block(marker.transform, "Top", new Vector3(0f, -0.025f, 0f), new Vector3(LedgeWidth, 0.05f, 1.38f), art.Accent);
            if (season == MapType.Spring)
            {
                Block(marker.transform, "Flower center", new Vector3(0f, 0.006f, 0f), new Vector3(0.18f, 0.015f, 0.18f), art.Base);
                for (int i = 0; i < 4; i++)
                {
                    float angle = i * (Mathf.PI * 0.5f);
                    Vector3 petal = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.22f;
                    Block(marker.transform, "Flower petal " + i, petal + Vector3.up * 0.006f,
                        new Vector3(0.18f, 0.015f, 0.18f), art.Signal, Quaternion.Euler(0f, 45f, 0f));
                }
                particles = AddParticles(marker.transform, season, art.Particles, Vector3.one);
                bloomRing = AddLine(marker.transform, "Bloom pulse", art.Signal, 0.07f);
                bloomRing.useWorldSpace = true;
                bloomRing.enabled = false;
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    float length = 0.20f + 0.12f * (i == 1 ? 2 : 1);
                    Block(marker.transform, "Icicle " + i, new Vector3((i - 1) * 0.38f, -0.29f - length * 0.5f, -0.53f),
                        new Vector3(0.13f, length, 0.11f), art.Signal, Quaternion.Euler(0f, 0f, (i - 1) * 7f));
                }
                Block(marker.transform, "Ice glint", new Vector3(0.02f, 0.008f, 0f), new Vector3(0.12f, 0.018f, 0.76f),
                    art.Signal, Quaternion.Euler(0f, -39f, 0f));
            }
        }
        else
        {
            float midpoint = (anchor.TopY + upper.TopY) * 0.5f;
            float x = Mathf.Clamp((anchor.X + upper.X) * 0.5f, -1.55f, 1.55f);
            marker.transform.localPosition = tangent * x + normal * anchor.Depth + Vector3.up * midpoint;
            marker.transform.localRotation = Quaternion.LookRotation(normal);
            zoneSize = new Vector3(season == MapType.Summer ? 2.3f : 3.6f, upper.TopY - anchor.TopY - 1.25f, 1.45f);
            particles = AddParticles(marker.transform, season, art.Particles, zoneSize);
            if (season == MapType.Summer)
            {
                LineRenderer ring = AddLine(marker.transform, "Updraft ring", art.Signal, 0.075f);
                DrawGuide(ring, zoneSize);
            }
        }

        var feature = marker.AddComponent<SeasonalFeature>();
        var featureData = new SerializedObject(feature);
        featureData.FindProperty("season").enumValueIndex = (int)season;
        featureData.FindProperty("settings").objectReferenceValue = settings;
        featureData.FindProperty("zoneSize").vector3Value = zoneSize;
        featureData.FindProperty("particles").objectReferenceValue = particles;
        featureData.FindProperty("bloomRing").objectReferenceValue = bloomRing;
        featureData.ApplyModifiedPropertiesWithoutUndo();

        var stageData = new SerializedObject(stage);
        stageData.FindProperty("seasonalFeature").objectReferenceValue = feature;
        stageData.ApplyModifiedPropertiesWithoutUndo();
        var itemData = new SerializedObject(root.GetComponent<StageItemSpawner>());
        var exclusions = itemData.FindProperty("seasonalExclusions");
        exclusions.arraySize = 2;
        exclusions.GetArrayElementAtIndex(0).objectReferenceValue = anchor.Box.transform.Find("ShieldSpawnPoint");
        exclusions.GetArrayElementAtIndex(1).objectReferenceValue = upper.Box.transform.Find("ShieldSpawnPoint");
        itemData.ApplyModifiedPropertiesWithoutUndo();
        return new { stage = root.name, location = marker.transform.localPosition.ToString(), anchor = anchor.Box.name, exit = upper.Box.name };
    }

    private static void MoveEncounters(BoxCollider anchor, BoxCollider upper, Landing[] platforms)
    {
        foreach (BoxCollider protectedBox in new[] { anchor, upper })
        foreach (Enemy enemy in protectedBox.GetComponentsInChildren<Enemy>(true))
        {
            var destination = platforms.Skip(1).Take(platforms.Length - 2)
                .Where(landing => landing.Box != anchor && landing.Box != upper && !landing.HasEnemy)
                .OrderBy(landing => Mathf.Abs(landing.Box.transform.position.y - protectedBox.transform.position.y))
                .Select(landing => landing.Box).FirstOrDefault();
            if (destination == null)
                throw new InvalidOperationException($"No free platform to move the encounter on {protectedBox.name}.");

            float worldPatrolSpeed = enemy.GetComponent<_Project._Scripts.Enemy.HedgehogEnemy>().MoveSpeed
                * Mathf.Abs(protectedBox.transform.lossyScale.x);
            enemy.transform.SetParent(destination.transform, true);
            enemy.transform.localPosition = destination.center + Vector3.up * (destination.size.y * 0.5f + 0.02f);
            var enemyData = new SerializedObject(enemy);
            enemyData.FindProperty("moveSpeed").floatValue = worldPatrolSpeed / Mathf.Abs(destination.transform.lossyScale.x);
            enemyData.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private sealed class Landing
    {
        public readonly BoxCollider Box;
        public readonly float X;
        public readonly float TopY;
        public readonly float Depth;
        public readonly float HalfWidth;
        public bool HasEnemy => Box.GetComponentInChildren<Enemy>(true) != null;

        public Landing(Transform stage, BoxCollider box, Vector3 tangent, Vector3 normal)
        {
            Box = box;
            Vector3 center = stage.InverseTransformPoint(box.transform.TransformPoint(box.center));
            X = Vector3.Dot(center, tangent);
            Depth = Vector3.Dot(center, normal);
            TopY = stage.InverseTransformPoint(box.transform.TransformPoint(box.center + Vector3.up * box.size.y * 0.5f)).y;
            Vector3 width = stage.InverseTransformVector(box.transform.TransformVector(Vector3.right * box.size.x));
            HalfWidth = Mathf.Abs(Vector3.Dot(width, tangent)) * 0.5f;
        }
    }

    private sealed class SeasonArt
    {
        public readonly Material Base;
        public readonly Material Accent;
        public readonly Material Signal;
        public readonly Material Particles;

        public SeasonArt(MapType season)
        {
            var colors = season switch
            {
                MapType.Spring => (new Color(0.63f, 0.23f, 0.43f), new Color(0.97f, 0.56f, 0.74f), new Color(1f, 0.87f, 0.91f)),
                MapType.Summer => (Color.clear, Color.clear, new Color(0.64f, 1f, 0.88f)),
                MapType.Fall => (Color.clear, Color.clear, new Color(1f, 0.56f, 0.19f)),
                _ => (new Color(0.28f, 0.54f, 0.76f), new Color(0.56f, 0.83f, 0.97f), new Color(0.88f, 0.98f, 1f)),
            };
            if (season == MapType.Spring || season == MapType.Winter)
            {
                Base = LoadMaterial(season + "_Base", colors.Item1);
                Accent = LoadMaterial(season + "_Accent", colors.Item2);
            }
            if (season != MapType.Fall) Signal = LoadMaterial(season + "_Signal", colors.Item3);
            if (season != MapType.Winter) Particles = LoadMaterial(season + "_Particles", colors.Item3, true);
        }
    }

    private static Material LoadMaterial(string name, Color color, bool particles = false)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader shader = Shader.Find(particles ? "Universal Render Pipeline/Particles/Unlit" : "Universal Render Pipeline/Unlit");
        if (shader == null) throw new InvalidOperationException($"Missing the URP shader for {name}.");
        material = new Material(shader) { name = name, color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material,
        Quaternion rotation = default)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        Object.DestroyImmediate(block.GetComponent<Collider>());
        block.transform.SetParent(parent, false);
        block.transform.localPosition = position;
        block.transform.localRotation = rotation == default ? Quaternion.identity : rotation;
        block.transform.localScale = size;
        MeshRenderer renderer = block.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static LineRenderer AddLine(Transform parent, string name, Material material, float width)
    {
        var line = new GameObject(name).AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = width;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = material;
        return line;
    }

    private static void DrawGuide(LineRenderer line, Vector3 size)
    {
        const int segments = 24;
        line.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * (2f * Mathf.PI / segments);
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * size.x * 0.5f, Mathf.Sin(angle) * size.y * 0.5f, 0.36f));
        }
    }

    private static ParticleSystem AddParticles(Transform parent, MapType season, Material material, Vector3 zoneSize)
    {
        var particles = new GameObject("Seasonal particles").AddComponent<ParticleSystem>();
        particles.transform.SetParent(parent, false);
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        bool bloom = season == MapType.Spring;
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = !bloom;
        main.simulationSpace = bloom ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.startLifetime = bloom ? new ParticleSystem.MinMaxCurve(0.23f, 0.45f) : new ParticleSystem.MinMaxCurve(0.55f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.065f, season == MapType.Fall ? 0.20f : 0.14f);
        main.startSpeed = bloom ? new ParticleSystem.MinMaxCurve(0.9f, 2.6f) : new ParticleSystem.MinMaxCurve(0f);
        main.startRotation = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
        main.maxParticles = 48;
        var shape = particles.shape;
        shape.shapeType = bloom ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Box;
        shape.radius = 0.11f;
        if (!bloom)
        {
            shape.scale = new Vector3(zoneSize.x * 0.65f, zoneSize.y * 0.58f, 0.48f);
            shape.position = new Vector3(0f, season == MapType.Summer ? -0.45f : 0f, 0.18f);
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = 0f;
            velocity.y = season == MapType.Summer ? 1.8f : -0.28f;
            velocity.z = 0f;
        }
        var emission = particles.emission;
        emission.enabled = !bloom;
        emission.rateOverTime = season == MapType.Fall ? 21f : 15f;
        var spin = particles.rotationOverLifetime;
        spin.enabled = true;
        spin.z = new ParticleSystem.MinMaxCurve(-2.0f, 2.0f);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return particles;
    }
}
