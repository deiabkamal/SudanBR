using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Builds the whole prototype from code, so no one has to open the Unity editor.
// Runs automatically when the editor loads the project (no Pre-export setting needed).
// BuildSetup.PreExport can still be set as a Pre-export method, it is safe to run twice.
[InitializeOnLoad]
public static class BuildSetup
{
    const string GenDir = "Assets/Generated";
    const string ScenePath = GenDir + "/Khartoum_Prototype.unity";
    static string litShader = "Standard";
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    static BuildSetup()
    {
        if (System.IO.File.Exists(ScenePath)) return;
        try { PreExport(); }
        catch (System.Exception e) { Debug.LogError("[SudanBR] Auto setup failed: " + e); }
    }

    [MenuItem("SudanBR/Build Prototype Scene")]
    public static void PreExport()
    {
        if (!AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.CreateFolder("Assets", "Generated");
        SetupPipeline();
        SetupPlayer();
        BuildScene();
        AssetDatabase.SaveAssets();
        Debug.Log("[SudanBR] Prototype scene generated.");
    }

    static void SetupPipeline()
    {
        try
        {
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, GenDir + "/URP_Renderer.asset");
            var asset = UniversalRenderPipelineAsset.Create(data);
            asset.shadowDistance = 70f;
            asset.renderScale = 1f;
            AssetDatabase.CreateAsset(asset, GenDir + "/URP_Mobile.asset");
            GraphicsSettings.defaultRenderPipeline = asset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            litShader = "Universal Render Pipeline/Lit";
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SudanBR] URP setup failed, using built-in pipeline: " + e.Message);
            litShader = "Standard";
        }
    }

    static void SetupPlayer()
    {
        PlayerSettings.companyName = "Diab Games";
        PlayerSettings.productName = "SudanBR";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.diabgames.sudanbr");
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.Android.bundleVersionCode = 1;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
    }

    static Material Mat(string name, Color c, float smooth = 0.3f, float metal = 0f)
    {
        if (mats.TryGetValue(name, out var m)) return m;
        m = new Material(Shader.Find(litShader)) { color = c };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        AssetDatabase.CreateAsset(m, GenDir + "/M_" + name + ".mat");
        mats[name] = m;
        return m;
    }

    static GameObject Prim(PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material m, Transform parent = null, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(t);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Random.InitState(2026);

        // Golden-hour sky and light
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetColor("_SkyTint", new Color(1f, 0.62f, 0.35f));
        sky.SetColor("_GroundColor", new Color(0.55f, 0.45f, 0.35f));
        sky.SetFloat("_AtmosphereThickness", 1.6f);
        sky.SetFloat("_Exposure", 1.2f);
        AssetDatabase.CreateAsset(sky, GenDir + "/M_Sky.mat");
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.95f, 0.72f, 0.5f);
        RenderSettings.ambientEquatorColor = new Color(0.8f, 0.6f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.35f, 0.28f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.98f, 0.75f, 0.5f);
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 260f;

        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.78f, 0.52f);
        sun.intensity = 1.6f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(14f, -30f, 0f);
        RenderSettings.sun = sun;

        var world = new GameObject("Khartoum").transform;

        // Banks and the Nile (river runs east-west between z=40 and z=100)
        var sand = Mat("Corniche", new Color(0.82f, 0.7f, 0.52f), 0.15f);
        var grass = Mat("Grass", new Color(0.42f, 0.55f, 0.28f), 0.1f);
        Prim(PrimitiveType.Cube, "SouthBank", new Vector3(0, -0.5f, -60), new Vector3(300, 1, 200), sand, world);
        Prim(PrimitiveType.Cube, "NorthBank", new Vector3(0, -0.5f, 200), new Vector3(300, 1, 200), grass, world);
        Prim(PrimitiveType.Cube, "Nile", new Vector3(0, -1.2f, 70), new Vector3(300, 1, 60), Mat("Nile", new Color(0.18f, 0.42f, 0.52f), 0.92f), world, false);
        Prim(PrimitiveType.Cube, "Riverbed", new Vector3(0, -3f, 70), new Vector3(300, 1, 60), sand, world);
        Prim(PrimitiveType.Cube, "CornicheWalk", new Vector3(0, 0.02f, 34), new Vector3(300, 0.1f, 12), Mat("Paving", new Color(0.86f, 0.8f, 0.7f), 0.35f), world, false);

        // Steel truss bridge across the Nile
        var steel = Mat("Steel", new Color(0.24f, 0.26f, 0.28f), 0.55f, 0.7f);
        var bridge = new GameObject("Bridge").transform;
        bridge.SetParent(world, false);
        Prim(PrimitiveType.Cube, "Deck", new Vector3(0, 0.15f, 70), new Vector3(10, 0.3f, 76), Mat("Asphalt", new Color(0.2f, 0.2f, 0.21f), 0.2f), bridge);
        for (int side = -1; side <= 1; side += 2)
        {
            Prim(PrimitiveType.Cube, "TopChord", new Vector3(side * 5f, 6f, 70), new Vector3(0.4f, 0.4f, 76), steel, bridge, false);
            Prim(PrimitiveType.Cube, "Rail", new Vector3(side * 5f, 1f, 70), new Vector3(0.3f, 0.3f, 76), steel, bridge);
            for (int i = 0; i < 12; i++)
            {
                float z = 35f + i * 6.4f;
                var d = Prim(PrimitiveType.Cube, "Diagonal", new Vector3(side * 5f, 3.1f, z), new Vector3(0.25f, 7.2f, 0.25f), steel, bridge, false);
                d.transform.rotation = Quaternion.Euler(i % 2 == 0 ? 25f : -25f, 0, 0);
                Prim(PrimitiveType.Cube, "Post", new Vector3(side * 5f, 3.1f, z), new Vector3(0.25f, 6f, 0.25f), steel, bridge, false);
            }
        }
        for (int i = 0; i < 6; i++)
            Prim(PrimitiveType.Cube, "Brace", new Vector3(0, 6f, 36 + i * 13.6f), new Vector3(10, 0.3f, 0.3f), steel, bridge, false);

        // Landmark: egg-shaped hotel on the north bank
        var glass = Mat("Glass", new Color(0.45f, 0.58f, 0.68f), 0.9f, 0.6f);
        Prim(PrimitiveType.Sphere, "EggHotel", new Vector3(55, 15, 135), new Vector3(16, 30, 12), glass, world);
        for (int i = 0; i < 8; i++)
            Prim(PrimitiveType.Cylinder, "EggBand", new Vector3(55, 4 + i * 3.4f, 135), new Vector3(15.6f - Mathf.Abs(i - 3.5f) * 1.6f, 0.08f, 11.7f - Mathf.Abs(i - 3.5f) * 1.2f), steel, world, false);

        // Mosque with minaret
        var white = Mat("WhiteStone", new Color(0.95f, 0.92f, 0.86f), 0.25f);
        Prim(PrimitiveType.Cube, "MosqueHall", new Vector3(-55, 4, 130), new Vector3(18, 8, 14), white, world);
        Prim(PrimitiveType.Sphere, "MosqueDome", new Vector3(-55, 9, 130), new Vector3(10, 8, 10), Mat("Dome", new Color(0.3f, 0.62f, 0.55f), 0.6f, 0.3f), world, false);
        Prim(PrimitiveType.Cylinder, "Minaret", new Vector3(-44, 12, 124), new Vector3(2, 12, 2), white, world);
        Prim(PrimitiveType.Sphere, "MinaretTop", new Vector3(-44, 24.5f, 124), new Vector3(2.4f, 3, 2.4f), white, world, false);

        // Colourful houses on the south bank, with ornate iron doors
        Color[] wall = {
            new Color(0.93f, 0.78f, 0.45f), new Color(0.85f, 0.5f, 0.38f), new Color(0.55f, 0.72f, 0.78f),
            new Color(0.95f, 0.88f, 0.75f), new Color(0.62f, 0.78f, 0.55f), new Color(0.88f, 0.62f, 0.62f) };
        Color[] door = { new Color(0.15f, 0.45f, 0.4f), new Color(0.2f, 0.32f, 0.6f), new Color(0.6f, 0.2f, 0.18f) };
        for (int i = 0; i < 24; i++)
        {
            float x = -110 + (i % 8) * 30 + Random.Range(-4f, 4f);
            float z = 8 - (i / 8) * 28 + Random.Range(-3f, 3f);
            float h = Random.Range(4f, 9f);
            var house = Prim(PrimitiveType.Cube, "House", new Vector3(x, h / 2, z), new Vector3(12, h, 10), Mat("Wall" + i % wall.Length, wall[i % wall.Length], 0.15f), world);
            Prim(PrimitiveType.Cube, "Door", new Vector3(x, 1.4f, z + 5.05f), new Vector3(2.2f, 2.8f, 0.1f), Mat("Door" + i % door.Length, door[i % door.Length], 0.5f, 0.6f), house.transform.parent, false);
            Prim(PrimitiveType.Cube, "Parapet", new Vector3(x, h + 0.3f, z), new Vector3(12.4f, 0.6f, 10.4f), white, house.transform.parent, false);
        }

        // Date palms and neem trees along the corniche
        var trunk = Mat("Trunk", new Color(0.45f, 0.33f, 0.22f), 0.1f);
        var frond = Mat("Frond", new Color(0.26f, 0.48f, 0.2f), 0.2f);
        var neem = Mat("Neem", new Color(0.32f, 0.52f, 0.24f), 0.15f);
        for (int i = 0; i < 14; i++)
        {
            float x = -120 + i * 18 + Random.Range(-3f, 3f);
            if (Mathf.Abs(x) < 9) x += 14;
            float z = 30 + Random.Range(-2f, 2f);
            if (i % 3 == 2)
            {
                Prim(PrimitiveType.Cylinder, "NeemTrunk", new Vector3(x, 2, z), new Vector3(0.8f, 2, 0.8f), trunk, world);
                Prim(PrimitiveType.Sphere, "NeemCrown", new Vector3(x, 6, z), new Vector3(7, 5, 7), neem, world, false);
                continue;
            }
            float th = Random.Range(7f, 10f);
            Prim(PrimitiveType.Cylinder, "PalmTrunk", new Vector3(x, th / 2, z), new Vector3(0.6f, th / 2, 0.6f), trunk, world);
            for (int f = 0; f < 6; f++)
            {
                var fr = Prim(PrimitiveType.Sphere, "Frond", new Vector3(x, th, z), new Vector3(1.2f, 0.25f, 5f), frond, world, false);
                fr.transform.rotation = Quaternion.Euler(18f, f * 60f, 0);
                fr.transform.position += fr.transform.forward * 2.2f;
            }
        }

        // Auto rickshaw (yellow and black)
        var rick = new GameObject("Rickshaw").transform;
        rick.SetParent(world, false);
        Prim(PrimitiveType.Cube, "Body", new Vector3(8, 1.1f, 22), new Vector3(1.6f, 1.4f, 2.8f), Mat("RickYellow", new Color(0.98f, 0.8f, 0.1f), 0.7f), rick);
        Prim(PrimitiveType.Cube, "Roof", new Vector3(8, 2.05f, 22), new Vector3(1.7f, 0.12f, 2.9f), Mat("RickBlack", new Color(0.06f, 0.06f, 0.06f), 0.6f), rick, false);
        foreach (var wp in new[] { new Vector3(8, 0.35f, 23.2f), new Vector3(7.2f, 0.35f, 20.9f), new Vector3(8.8f, 0.35f, 20.9f) })
        {
            var w = Prim(PrimitiveType.Cylinder, "Wheel", wp, new Vector3(0.7f, 0.12f, 0.7f), mats["RickBlack"], rick, false);
            w.transform.rotation = Quaternion.Euler(0, 0, 90);
        }

        // Felucca on the Nile
        Prim(PrimitiveType.Cube, "Felucca", new Vector3(-30, -0.5f, 62), new Vector3(2, 0.6f, 7), Mat("Wood", new Color(0.55f, 0.32f, 0.18f), 0.3f), world, false);
        Prim(PrimitiveType.Cube, "Sail", new Vector3(-30, 3.5f, 62), new Vector3(0.05f, 7f, 4f), Mat("Sail", new Color(0.96f, 0.93f, 0.85f), 0.1f), world, false);

        // Practice targets
        var dummy = Mat("Target", new Color(0.75f, 0.25f, 0.2f), 0.3f);
        Vector3[] tp = { new Vector3(-10, 1, 20), new Vector3(22, 1, 18), new Vector3(0, 1.3f, 55), new Vector3(-25, 1, -5), new Vector3(30, 1, 25), new Vector3(2, 1.3f, 85) };
        foreach (var p in tp)
            Prim(PrimitiveType.Capsule, "Target", p, Vector3.one, dummy, world).AddComponent<Target>();

        // Player and third-person camera
        var player = Prim(PrimitiveType.Capsule, "Player", new Vector3(0, 1.1f, 20), Vector3.one, Mat("Outfit", new Color(0.42f, 0.45f, 0.3f), 0.25f));
        Object.DestroyImmediate(player.GetComponent<Collider>());
        var cc = player.AddComponent<CharacterController>();
        cc.height = 2f; cc.radius = 0.4f; cc.stepOffset = 0.45f;
        Prim(PrimitiveType.Sphere, "Scarf", new Vector3(0, 1.75f, 20), new Vector3(0.6f, 0.25f, 0.6f), Mat("Scarf", new Color(0.85f, 0.78f, 0.62f), 0.1f), player.transform, false);

        var rig = new GameObject("CameraRig").transform;
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(rig, false);
        camGo.transform.localPosition = new Vector3(0.7f, 0.35f, -4f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 62f;
        cam.farClipPlane = 400f;
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();

        var pc = player.AddComponent<PlayerController>();
        pc.cameraRig = rig;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}
