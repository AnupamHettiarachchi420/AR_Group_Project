using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class LoopValleyTerrainTools
{
    const string TreePath = "Assets/_Project/Prefabs/Environment/Tree_Simple.prefab";
    const int TreeCount = 90;
    const float MinTreeDistance = 26f;

    static Terrain GetTerrain()
    {
        Terrain t = null;
        if (Selection.activeGameObject != null)
            t = Selection.activeGameObject.GetComponent<Terrain>();
        if (t == null) t = Terrain.activeTerrain;
        if (t == null)
            EditorUtility.DisplayDialog("Loop Valley", "Select the terrain first.", "OK");
        return t;
    }

    // Finds the farm from the crop plots in the scene (world X and Z).
    static void FindFarm(out Vector2 centre, out float radius)
    {
        centre = new Vector2(0f, -3f);
        radius = 10f;

        CropPlot[] plots = Object.FindObjectsByType<CropPlot>();
        if (plots.Length == 0) return;

        Vector2 sum = Vector2.zero;
        foreach (var p in plots)
            sum += new Vector2(p.transform.position.x, p.transform.position.z);
        centre = sum / plots.Length;

        float max = 0f;
        foreach (var p in plots)
        {
            float d = Vector2.Distance(centre, new Vector2(p.transform.position.x, p.transform.position.z));
            if (d > max) max = d;
        }
        radius = max + 5f;
    }

    [MenuItem("Loop Valley/Auto Paint Selected Terrain")]
    static void AutoPaint()
    {
        Terrain terrain = GetTerrain();
        if (terrain == null) return;

        TerrainData td = terrain.terrainData;
        int layers = td.terrainLayers.Length;
        if (layers < 3)
        {
            EditorUtility.DisplayDialog("Loop Valley",
                "Add three terrain layers first, in this order: base ground, dirt, rock.", "OK");
            return;
        }

        FindFarm(out Vector2 farmCentre, out float farmRadius);
        Undo.RegisterCompleteObjectUndo(td, "Auto paint terrain");

        int res = td.alphamapResolution;
        float[,,] map = new float[res, res, layers];
        Vector3 size = td.size;
        Vector3 origin = terrain.transform.position;

        for (int y = 0; y < res; y++)
        {
            for (int x = 0; x < res; x++)
            {
                float nx = (float)x / (res - 1);
                float ny = (float)y / (res - 1);
                float height = td.GetInterpolatedHeight(nx, ny);
                float steep = td.GetSteepness(nx, ny);

                float wx = origin.x + nx * size.x;
                float wz = origin.z + ny * size.z;

                float rock = Mathf.Clamp01((steep - 22f) / 10f);
                rock = Mathf.Max(rock, Mathf.Clamp01((height - 7f) / 3f) * 0.7f);

                float noise = Mathf.PerlinNoise(wx * 0.2f + 100f, wz * 0.2f + 100f);
                float d = Vector2.Distance(new Vector2(wx, wz), farmCentre) + (noise - 0.5f) * 4f;
                float dirt = Mathf.Clamp01(1f - (d - farmRadius * 0.6f) / (farmRadius * 0.4f));
                dirt *= 1f - rock;

                float baseGround = Mathf.Clamp01(1f - rock - dirt);

                map[y, x, 0] = baseGround;
                map[y, x, 1] = dirt;
                map[y, x, 2] = rock;
            }
        }

        td.SetAlphamaps(0, 0, map);
        Debug.Log("Terrain painted around a farm at " + farmCentre + ", radius " + farmRadius.ToString("0.0"));
    }

    [MenuItem("Loop Valley/Scatter Trees On Selected Terrain")]
    static void ScatterTrees()
    {
        Terrain terrain = GetTerrain();
        if (terrain == null) return;

        TerrainData td = terrain.terrainData;
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TreePath);
        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Loop Valley", "Tree prefab not found at " + TreePath, "OK");
            return;
        }

        Undo.RegisterCompleteObjectUndo(td, "Scatter trees");

        TreePrototype[] protos = td.treePrototypes;
        int index = -1;
        for (int i = 0; i < protos.Length; i++)
            if (protos[i].prefab == prefab) index = i;

        if (index < 0)
        {
            var list = new List<TreePrototype>(protos);
            list.Add(new TreePrototype { prefab = prefab });
            td.treePrototypes = list.ToArray();
            index = list.Count - 1;
        }

        Vector3 size = td.size;
        var rng = new System.Random(12345);
        var trees = new List<TreeInstance>();
        int attempts = 0;

        while (trees.Count < TreeCount && attempts < 20000)
        {
            attempts++;
            float nx = (float)rng.NextDouble();
            float ny = (float)rng.NextDouble();
            float wx = (nx - 0.5f) * size.x;
            float wz = (ny - 0.5f) * size.z;

            if (Mathf.Sqrt(wx * wx + wz * wz) < MinTreeDistance) continue;
            if (td.GetSteepness(nx, ny) > 35f) continue;

            float scale = Mathf.Lerp(0.8f, 1.4f, (float)rng.NextDouble());
            trees.Add(new TreeInstance
            {
                position = new Vector3(nx, td.GetInterpolatedHeight(nx, ny) / size.y, ny),
                prototypeIndex = index,
                widthScale = scale,
                heightScale = scale,
                color = Color.white,
                lightmapColor = Color.white,
                rotation = (float)rng.NextDouble() * Mathf.PI * 2f
            });
        }

        td.SetTreeInstances(trees.ToArray(), true);
        terrain.Flush();
        Debug.Log("Placed " + trees.Count + " trees.");
    }
}