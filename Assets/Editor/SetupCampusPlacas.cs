#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using IF360;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupCampusPlacas
{
    private const string FbxPath = "Assets/Models/Placa_Campus/Placa_Campus.fbx";
    private const string MatsDir = "Assets/Models/Placa_Campus/Materials";
    private const string PrefabDir = "Assets/Prefabs";
    private const string PrefabPath = "Assets/Prefabs/Placa_Campus.prefab";
    private const string CampusScenePath = "Assets/Scenes/Campus.unity";
    private const string GroupName = "Placas_Campus";
    private const string FontPath = "Assets/RoleUI/Resources/RoleUI/Rubik-Medium SDF.asset";
    private const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private sealed class BuildingSignSpec
    {
        public string objectName;
        public string signTitle;
        public string description;
    }

    private static readonly BuildingSignSpec[] TargetBuildings =
    {
        new BuildingSignSpec
        {
            objectName = "academia",
            signTitle = "Academia",
            description = "Espaço voltado à prática de atividades físicas, musculação e promoção da saúde e bem-estar da comunidade acadêmica."
        },
        new BuildingSignSpec
        {
            objectName = "almoxarifado",
            signTitle = "Almoxarifado",
            description = "Setor responsável pelo recebimento, armazenamento e controle de materiais e equipamentos do campus. Também abriga o SET (Setor de Tecnologia da Informação)."
        },
        new BuildingSignSpec
        {
            objectName = "GINASIO",
            signTitle = "Ginásio",
            description = "Ginásio poliesportivo utilizado para aulas de Educação Física, treinos, torneios esportivos e grandes eventos do campus."
        },
        new BuildingSignSpec
        {
            objectName = "MANÁ(completo)",
            signTitle = "Lanchonete Maná",
            description = "Espaço de convivência e alimentação onde estudantes e servidores podem adquirir lanches e refeições rápidas entre as aulas."
        },
        new BuildingSignSpec
        {
            objectName = "secretaria",
            signTitle = "Secretaria",
            description = "Setor responsável pelos registros acadêmicos dos estudantes: matrículas, históricos escolares, declarações, transferências e emissão de diplomas."
        }
    };

    [MenuItem("Tools/IFNMG 360/Aplicar Placas e Atualizar Dialogos")]
    public static void RunAllMenu()
    {
        RunAll();
    }

    public static void RunAllBatch()
    {
        RunAll();
    }

    public static void RunAll()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 1. Sync all 12 NPC dialogues from CriarDialogosNPCs
        CriarDialogosNPCs.AtualizarTodos();

        // 2. Build/update Placa_Campus prefab
        GameObject prefab = CreateOrUpdateSignPrefab(out Vector3 frontNormal);
        if (prefab == null)
        {
            Debug.LogError("[SetupCampusPlacas] Falha ao criar prefab Placa_Campus.");
            return;
        }

        // 3. Open Campus scene and place signs
        Scene scene = EditorSceneManager.OpenScene(CampusScenePath, OpenSceneMode.Single);
        PlaceSignsInScene(scene, prefab, frontNormal);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[SetupCampusPlacas] Concluído com sucesso.");
    }

    private static GameObject CreateOrUpdateSignPrefab(out Vector3 frontNormal)
    {
        frontNormal = Vector3.back;

        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbxAsset == null)
        {
            Debug.LogError("[SetupCampusPlacas] FBX não encontrado em: " + FbxPath);
            return null;
        }

        Directory.CreateDirectory(MatsDir);
        Directory.CreateDirectory(PrefabDir);

        Material matMetal = EnsureMaterial(
            MatsDir + "/Placa_Metal_Cinza.mat",
            new Color(0.45f, 0.46f, 0.48f, 1f),
            metallic: 0.75f,
            smoothness: 0.62f);

        Material matGreen = EnsureMaterial(
            MatsDir + "/Placa_Verde.mat",
            new Color(0.015f, 0.38f, 0.13f, 1f),
            metallic: 0.02f,
            smoothness: 0.40f);

        Material matWhite = EnsureMaterial(
            MatsDir + "/Placa_Borda_Branca.mat",
            new Color(0.95f, 0.95f, 0.95f, 1f),
            metallic: 0.0f,
            smoothness: 0.45f);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = "Placa_Campus";
        instance.transform.position = Vector3.zero;
        instance.transform.rotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        MeshRenderer painelRenderer = null;
        MeshRenderer barraRenderer = null;

        foreach (MeshRenderer mr in instance.GetComponentsInChildren<MeshRenderer>(true))
        {
            string n = mr.gameObject.name;
            if (n.IndexOf("Painel", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                mr.sharedMaterial = matGreen;
                painelRenderer = mr;
            }
            else if (n.IndexOf("Borda", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                mr.sharedMaterial = matWhite;
            }
            else
            {
                mr.sharedMaterial = matMetal;
                if (n.IndexOf("Barra", StringComparison.OrdinalIgnoreCase) >= 0)
                    barraRenderer = mr;
            }
        }

        if (painelRenderer == null)
        {
            Debug.LogError("[SetupCampusPlacas] Painel_Verde não encontrado no FBX.");
            UnityEngine.Object.DestroyImmediate(instance);
            return null;
        }

        Bounds pb = painelRenderer.bounds;
        if (barraRenderer != null)
        {
            Bounds bb = barraRenderer.bounds;
            frontNormal = pb.center.z <= bb.center.z ? Vector3.back : Vector3.forward;
        }
        Debug.Log($"[SetupCampusPlacas] Painel bounds center={pb.center} size={pb.size} min={pb.min} max={pb.max} frontNormal={frontNormal}");

        // Configure TextMeshPro 3D on the front of the green board
        GameObject textGo = new GameObject("TextoPlaca");
        textGo.transform.SetParent(instance.transform, false);

        float frontZ = frontNormal.z < 0f ? pb.min.z - 0.008f : pb.max.z + 0.008f;
        textGo.transform.localPosition = new Vector3(pb.center.x, pb.center.y, frontZ);
        // TextMeshPro readable face is -transform.forward, so LookRotation(-frontNormal) aims readable side toward frontNormal.
        textGo.transform.localRotation = Quaternion.LookRotation(-frontNormal, Vector3.up);

        TextMeshPro tmp = textGo.AddComponent<TextMeshPro>();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
        if (font != null) tmp.font = font;

        tmp.text = "Prédio";
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.97f, 0.97f, 0.97f, 1f);
        tmp.fontStyle = FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 2.0f;
        tmp.fontSizeMax = 4.2f;

        RectTransform rt = textGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(Mathf.Max(1.0f, pb.size.x - 0.36f), Mathf.Max(0.5f, pb.size.y - 0.30f));

        // Physical collider (frame/posts) + Trigger collider (PlacaInformativa)
        SphereCollider triggerCol = instance.AddComponent<SphereCollider>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 4.2f;
        triggerCol.center = new Vector3(0f, 1.2f, 0f);

        instance.AddComponent<PlacaInformativa>();

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
        AssetDatabase.SaveAssets();
        return savedPrefab;
    }

    private static Material EnsureMaterial(string path, Color albedo, float metallic, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader std = Shader.Find("Standard");
            mat = new Material(std);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_Color", albedo);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void PlaceSignsInScene(Scene scene, GameObject prefab, Vector3 frontNormal)
    {
        GameObject oldGroup = GameObject.Find(GroupName);
        if (oldGroup != null) UnityEngine.Object.DestroyImmediate(oldGroup);

        GameObject group = new GameObject(GroupName);
        SceneManager.MoveGameObjectToScene(group, scene);

        GameObject modelosRoot = GameObject.Find("Mapa_IFNMG_Prototipo/Modelos_IFNMG");
        if (modelosRoot == null)
        {
            Debug.LogError("[SetupCampusPlacas] Mapa_IFNMG_Prototipo/Modelos_IFNMG não encontrado.");
            return;
        }

        List<Transform> roads = CollectRoads();
        Terrain terrain = Terrain.activeTerrain;

        foreach (BuildingSignSpec spec in TargetBuildings)
        {
            Transform building = modelosRoot.transform.Find(spec.objectName);
            if (building == null)
            {
                Debug.LogError("[SetupCampusPlacas] Prédio não encontrado: " + spec.objectName);
                continue;
            }

            Bounds bBounds = ComputeRendererBounds(building);
            Vector3 centerXZ = new Vector3(bBounds.center.x, 0f, bBounds.center.z);

            Transform nearestRoad = FindNearestRoad(centerXZ, roads);
            Vector3 roadXZ = nearestRoad != null ? new Vector3(nearestRoad.position.x, 0f, nearestRoad.position.z) : Vector3.zero;
            Vector3 dirToRoad = (roadXZ - centerXZ);
            dirToRoad.y = 0f;
            if (dirToRoad.sqrMagnitude < 0.01f) dirToRoad = Vector3.back;
            dirToRoad.Normalize();

            Vector3 facadeHit = FindFacadePointTowardRoad(building, bBounds, dirToRoad);
            Vector3 signPos = new Vector3(facadeHit.x, 0f, facadeHit.z) + dirToRoad * 4.5f;

            // Keep sign slightly clear of road edge if road is closer than facade + 4.5m
            float distFacadeToRoad = Vector3.Distance(new Vector3(facadeHit.x, 0f, facadeHit.z), roadXZ);
            if (nearestRoad != null && distFacadeToRoad < 7.0f)
            {
                signPos = new Vector3(facadeHit.x, 0f, facadeHit.z) + dirToRoad * Mathf.Max(2.2f, distFacadeToRoad * 0.45f);
            }

            signPos.y = SampleGroundHeight(terrain, signPos);

            GameObject signObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group.transform);
            signObj.name = "Placa_" + SanitizeName(spec.signTitle);
            signObj.transform.position = signPos;
            signObj.transform.rotation = Quaternion.FromToRotation(frontNormal, dirToRoad);

            // Set 3D sign text & lock AutoSize
            TextMeshPro tmp = signObj.GetComponentInChildren<TextMeshPro>(true);
            if (tmp != null)
            {
                tmp.text = spec.signTitle;
                tmp.enableAutoSizing = true;
                tmp.ForceMeshUpdate();
                float fitted = tmp.fontSize;
                tmp.enableAutoSizing = false;
                tmp.fontSize = fitted;
                EditorUtility.SetDirty(tmp);
            }

            // Set PlacaInformativa fields via SerializedObject
            PlacaInformativa info = signObj.GetComponent<PlacaInformativa>();
            if (info != null)
            {
                SerializedObject so = new SerializedObject(info);
                so.FindProperty("titulo").stringValue = spec.signTitle;
                so.FindProperty("texto").stringValue = spec.description;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(info);
            }

            Debug.Log($"[SetupCampusPlacas] '{spec.signTitle}' ({spec.objectName}) -> pos={signPos} rotY={signObj.transform.eulerAngles.y:F1} road={(nearestRoad != null ? nearestRoad.name : "none")} facadeHit={facadeHit}");
        }
    }

    private static List<Transform> CollectRoads()
    {
        var list = new List<Transform>();
        GameObject vias = GameObject.Find("Mapa_IFNMG_Prototipo/Vias");
        if (vias == null) return list;
        foreach (Transform t in vias.transform)
        {
            if (t.name.StartsWith("Road_", StringComparison.Ordinal))
                list.Add(t);
        }
        return list;
    }

    private static Transform FindNearestRoad(Vector3 centerXZ, List<Transform> roads)
    {
        Transform best = null;
        float bestDist = float.MaxValue;
        foreach (Transform r in roads)
        {
            Vector3 p = new Vector3(r.position.x, 0f, r.position.z);
            float d = (p - centerXZ).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = r;
            }
        }
        return best;
    }

    private static Bounds ComputeRendererBounds(Transform root)
    {
        Renderer[] rs = root.GetComponentsInChildren<Renderer>(true);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    private static Vector3 FindFacadePointTowardRoad(Transform building, Bounds bBounds, Vector3 dirToRoad)
    {
        // Temporarily attach MeshColliders to building meshes so we can raycast against exact geometry (works for rotated buildings too).
        var tempColliders = new List<MeshCollider>();
        foreach (MeshFilter mf in building.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            if (mf.GetComponent<Collider>() == null)
            {
                MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                tempColliders.Add(mc);
            }
        }

        Physics.SyncTransforms();

        float maxSpan = bBounds.size.magnitude + 50f;
        Vector3 bestHit = bBounds.center + dirToRoad * (Mathf.Abs(dirToRoad.x) * bBounds.extents.x + Mathf.Abs(dirToRoad.z) * bBounds.extents.z);
        bool foundHit = false;
        float bestDot = float.MinValue;

        // Cast rays at multiple heights across the building width toward the center
        Vector3 right = Vector3.Cross(Vector3.up, dirToRoad).normalized;
        float[] heights = { bBounds.min.y + 1.5f, bBounds.min.y + 3.0f, bBounds.min.y + 4.8f, bBounds.center.y };
        float[] offsets = { 0f, -5f, 5f, -10f, 10f, -15f, 15f };

        Collider[] buildingCols = building.GetComponentsInChildren<Collider>(true);
        foreach (float h in heights)
        {
            foreach (float lat in offsets)
            {
                Vector3 origin = new Vector3(bBounds.center.x, h, bBounds.center.z) + dirToRoad * maxSpan + right * lat;
                Ray ray = new Ray(origin, -dirToRoad);
                foreach (Collider col in buildingCols)
                {
                    if (col.Raycast(ray, out RaycastHit hit, maxSpan * 1.5f))
                    {
                        float proj = Vector3.Dot(hit.point - bBounds.center, dirToRoad);
                        if (!foundHit || proj > bestDot)
                        {
                            bestDot = proj;
                            bestHit = hit.point;
                            foundHit = true;
                        }
                    }
                }
            }
        }

        foreach (MeshCollider mc in tempColliders)
        {
            if (mc != null) UnityEngine.Object.DestroyImmediate(mc);
        }

        return bestHit;
    }

    private static float SampleGroundHeight(Terrain terrain, Vector3 pos)
    {
        if (terrain != null)
            return terrain.SampleHeight(pos) + terrain.transform.position.y;
        return 0f;
    }

    private static string SanitizeName(string s)
    {
        return s.Replace(" ", "_").Replace("á", "a").Replace("Á", "A").Replace("ã", "a").Replace("é", "e").Replace("í", "i");
    }

    public static void BuildWindowsDevBatch()
    {
        string outputPath = "Builds/Windows_Dev_NPCFix/RoleNoCampus.exe";
        Directory.CreateDirectory("Builds/Windows_Dev_NPCFix");

        var scenes = new List<string>();
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (s.enabled) scenes.Add(s.path);
        }

        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development | BuildOptions.CleanBuildCache
        };

        UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
        UnityEditor.Build.Reporting.BuildSummary summary = report.summary;
        Debug.Log($"[BuildWindowsDevBatch] result={summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings} sizeMB={(summary.totalSize / (1024f * 1024f)):F2} duration={summary.totalTime.TotalSeconds:F1}s");
        if (summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorApplication.Exit(1);
        }
    }
}
#endif
