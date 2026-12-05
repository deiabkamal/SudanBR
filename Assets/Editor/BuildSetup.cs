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
    const string VersionFile = GenDir + "/version.txt";
    const int SceneVersion = 4;
    static string litShader = "Standard";
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    static BuildSetup()
    {
        if (System.IO.File.Exists(VersionFile) && System.IO.File.ReadAllText(VersionFile).Trim() == SceneVersion.ToString()) return;
        try { PreExport(); }
        catch (System.Exception e) { Debug.LogError("[SudanBR] Auto setup failed: " + e); }
    }

    [MenuItem("SudanBR/Build Prototype Scene")]
    public static void PreExport()
    {
        mats.Clear();
        if (AssetDatabase.IsValidFolder(GenDir)) AssetDatabase.DeleteAsset(GenDir);
        AssetDatabase.CreateFolder("Assets", "Generated");
        SetupPipeline();
        SetupPlayer();
        BuildScene();
        AssetDatabase.SaveAssets();
        System.IO.File.WriteAllText(VersionFile, SceneVersion.ToString());
        Debug.Log("[SudanBR] Prototype scene generated, version " + SceneVersion);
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
            asset.msaaSampleCount = 2;
            asset.supportsHDR = true;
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
        PlayerSettings.bundleVersion = "0.3.0";
        PlayerSettings.Android.bundleVersionCode = 3;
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
        Prim(PrimitiveType.Cube, "Riverbed", new Vector3(0, -1.7f, 70), new Vector3(300, 1, 60), sand, world);
        // Gentle ramps so players can wade into the shallow Nile and climb out again
        var southRamp = Prim(PrimitiveType.Cube, "RampSouth", new Vector3(0, -0.86f, 42.5f), new Vector3(300, 0.5f, 5.2f), sand, world, true);
        southRamp.transform.rotation = Quaternion.Euler(13.5f, 0, 0);
        var northRamp = Prim(PrimitiveType.Cube, "RampNorth", new Vector3(0, -0.86f, 97.5f), new Vector3(300, 0.5f, 5.2f), grass, world, true);
        northRamp.transform.rotation = Quaternion.Euler(-13.5f, 0, 0);
        // Invisible map edges
        foreach (var (pos, size) in new[] {
            (new Vector3(-150, 20, 70), new Vector3(1, 60, 460)), (new Vector3(150, 20, 70), new Vector3(1, 60, 460)),
            (new Vector3(0, 20, -160), new Vector3(300, 60, 1)), (new Vector3(0, 20, 175), new Vector3(300, 60, 1)) })
        {
            var edge = Prim(PrimitiveType.Cube, "MapEdge", pos, size, sand, world, true);
            Object.DestroyImmediate(edge.GetComponent<MeshRenderer>());
        }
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

        // Auto rickshaws: real 3D model (AI-generated from a reference photo), with a cube fallback
        var rickMesh = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Rickshaw/Rickshaw.obj");
        var rickTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/Rickshaw/Rickshaw_Albedo.png");
        var rickMat = Mat("Rickshaw", Color.white, 0.55f, 0.1f);
        if (rickTex != null)
        {
            if (rickMat.HasProperty("_BaseMap")) rickMat.SetTexture("_BaseMap", rickTex);
            rickMat.mainTexture = rickTex;
        }
        var rickSpots = new[] {
            (new Vector3(8, 0f, 24), 15f), (new Vector3(-36, 0f, 28), -80f), (new Vector3(2.5f, 0.3f, 60), 180f),
            (new Vector3(52, 0f, 18), 100f), (new Vector3(-70, 0f, -2), 30f), (new Vector3(30, 0f, -30), -20f) };
        foreach (var (pos, yaw) in rickSpots)
        {
            if (rickMesh != null)
            {
                var r = (GameObject)PrefabUtility.InstantiatePrefab(rickMesh);
                r.name = "Rickshaw";
                r.transform.SetParent(world, false);
                r.transform.localScale = Vector3.one * 2.6f;
                r.transform.position = pos + Vector3.up * 0.93f;
                r.transform.rotation = Quaternion.Euler(0, yaw, 0);
                foreach (var mr in r.GetComponentsInChildren<MeshRenderer>()) mr.sharedMaterial = rickMat;
                var box = r.AddComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = new Vector3(0.58f, 0.71f, 1f);
                r.AddComponent<Vehicle>();
            }
            else
            {
                var body = Prim(PrimitiveType.Cube, "RickshawFallback", pos + Vector3.up * 1.1f, new Vector3(1.6f, 1.4f, 2.8f), Mat("RickYellow", new Color(0.98f, 0.8f, 0.1f), 0.7f), world);
                body.transform.rotation = Quaternion.Euler(0, yaw, 0);
            }
        }

        // Felucca on the Nile
        Prim(PrimitiveType.Cube, "Felucca", new Vector3(-30, -0.5f, 62), new Vector3(2, 0.6f, 7), Mat("Wood", new Color(0.55f, 0.32f, 0.18f), 0.3f), world, false);
        Prim(PrimitiveType.Cube, "Sail", new Vector3(-30, 3.5f, 62), new Vector3(0.05f, 7f, 4f), Mat("Sail", new Color(0.96f, 0.93f, 0.85f), 0.1f), world, false);

        // Loot templates (disabled; the GameManager clones them across the map)
        GameObject LootTemplate(string name, Loot.Kind kind, Vector3 size, Material m)
        {
            var go = Prim(PrimitiveType.Cube, name, new Vector3(0, -50, 0), size, m, null, false);
            go.AddComponent<Loot>().kind = kind;
            go.SetActive(false);
            return go;
        }
        var ammoT = LootTemplate("LootAmmo", Loot.Kind.Ammo, new Vector3(0.6f, 0.35f, 0.4f), Mat("LootAmmo", new Color(0.85f, 0.7f, 0.15f), 0.5f, 0.4f));
        var medT = LootTemplate("LootMedkit", Loot.Kind.Medkit, new Vector3(0.5f, 0.35f, 0.5f), Mat("LootMed", new Color(0.95f, 0.95f, 0.95f), 0.4f));
        var armorT = LootTemplate("LootArmor", Loot.Kind.Armor, new Vector3(0.6f, 0.7f, 0.25f), Mat("LootArmor", new Color(0.2f, 0.45f, 0.85f), 0.5f, 0.3f));

        // Bot template
        var bot = Prim(PrimitiveType.Capsule, "BotTemplate", new Vector3(0, -50, 0), Vector3.one, Mat("BotOutfit", new Color(0.6f, 0.35f, 0.25f), 0.25f));
        Object.DestroyImmediate(bot.GetComponent<Collider>());
        var bcc = bot.AddComponent<CharacterController>();
        bcc.height = 2f; bcc.radius = 0.4f; bcc.stepOffset = 0.45f;
        Prim(PrimitiveType.Cube, "Gun", new Vector3(0.35f, -49.8f, 0.5f), new Vector3(0.12f, 0.15f, 0.8f), steel, bot.transform, false);
        Prim(PrimitiveType.Sphere, "Head", new Vector3(0, -49.3f, 0), new Vector3(0.55f, 0.3f, 0.55f), Mat("Scarf", new Color(0.85f, 0.78f, 0.62f), 0.1f), bot.transform, false);
        bot.AddComponent<Health>();
        bot.AddComponent<Bot>();
        bot.SetActive(false);

        // Safe zone (transparent blue cylinder)
        var zoneMat = new Material(Shader.Find(litShader == "Standard" ? "Standard" : "Universal Render Pipeline/Unlit"));
        Color zc = new Color(0.25f, 0.55f, 1f, 0.22f);
        zoneMat.color = zc;
        if (zoneMat.HasProperty("_BaseColor")) zoneMat.SetColor("_BaseColor", zc);
        zoneMat.SetFloat("_Surface", 1f);
        zoneMat.SetFloat("_Blend", 0f);
        zoneMat.SetFloat("_Cull", 0f);
        zoneMat.SetFloat("_ZWrite", 0f);
        zoneMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        zoneMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        zoneMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        zoneMat.SetOverrideTag("RenderType", "Transparent");
        zoneMat.renderQueue = 3000;
        AssetDatabase.CreateAsset(zoneMat, GenDir + "/M_Zone.mat");
        var zone = Prim(PrimitiveType.Cylinder, "SafeZone", new Vector3(0, 0, 10), new Vector3(300, 40, 300), zoneMat, null, false);
        zone.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        zone.AddComponent<Zone>();

        // Player (starts in the sky, parachuting) and third-person camera
        var player = Prim(PrimitiveType.Capsule, "Player", new Vector3(0, 120f, -30), Vector3.one, Mat("Outfit", new Color(0.42f, 0.45f, 0.3f), 0.25f));
        Object.DestroyImmediate(player.GetComponent<Collider>());
        var cc = player.AddComponent<CharacterController>();
        cc.height = 2f; cc.radius = 0.4f; cc.stepOffset = 0.45f;
        Prim(PrimitiveType.Sphere, "Scarf", new Vector3(0, 120.65f, -30), new Vector3(0.6f, 0.25f, 0.6f), mats["Scarf"], player.transform, false);
        Prim(PrimitiveType.Cube, "Gun", new Vector3(0.35f, 119.8f, -29.5f), new Vector3(0.12f, 0.15f, 0.8f), steel, player.transform, false);
        var playerHealth = player.AddComponent<Health>();

        var rig = new GameObject("CameraRig").transform;
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(rig, false);
        camGo.transform.localPosition = new Vector3(0.7f, 0.35f, -4f);
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 62f;
        cam.farClipPlane = 450f;
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();

        var pc = player.AddComponent<PlayerController>();
        pc.cameraRig = rig;

        // Cinematic look: ACES tone mapping, warm grade, soft bloom, light vignette
        try
        {
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, GenDir + "/PostFX.asset");
            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.6f); bloom.threshold.Override(1.0f);
            var grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.Override(0.25f); grade.contrast.Override(12f); grade.saturation.Override(15f);
            grade.colorFilter.Override(new Color(1f, 0.95f, 0.88f));
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.22f);
            foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
            var vol = new GameObject("PostFX").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }
        catch (System.Exception e) { Debug.LogWarning("[SudanBR] Post-processing skipped: " + e.Message); }

        // Match manager
        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.player = playerHealth;
        gm.playerController = pc;
        gm.botTemplate = bot;
        gm.ammoTemplate = ammoT;
        gm.medkitTemplate = medT;
        gm.armorTemplate = armorT;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}
