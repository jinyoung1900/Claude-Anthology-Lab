using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

// Menu: Luna > Build Kitchen Scene
// Builds Assets/LunaKitchen/LunaKitchen.unity from the camera rig in LunaMain.unity plus a themed kitchen:
// Luna in the window, gaze labels (EN/KO/FI), floor teleport, head-tilt grab/carry/drop, water + fire = cloud,
// apple + fire = pie, egg + fire = fried egg, and a recipe board. Safe to run again: it rebuilds the scene.
public static class LunaKitchenBuilder
{
    const string Root = "Assets/LunaKitchen";
    const string GenDir = Root + "/Generated";
    const string MatDir = GenDir + "/Materials";
    const string ScenePath = Root + "/LunaKitchen.unity";
    const string MoonModel = "Assets/SkyModels/Moon/Moon.obj";
    static readonly string[] RulerScenes = {
        "Packages/com.vrsystems.cardboard-calibration/Runtime/Ruler/Ruler_Scene_xdpi.unity",
        "Packages/com.vrsystems.cardboard-calibration/Runtime/Ruler/Ruler_Scene_ydpi.unity" };
    const string SourceScene = "Assets/LunaMain/LunaMain.unity";
    const string FontPath = Root + "/Fonts/NotoSansKR-Regular.otf";
    const string FontAssetPath = Root + "/Fonts/NotoSansKR SDF.asset";
    const string Furn = "Assets/Kenney Models/kenney_furniture-kit/Models/FBX format/";
    const string Food = "Assets/Kenney Models/kenney_food-kit/Models/FBX format/";
    const string Pets = "Assets/Kenney Models/kenney_cube-pets_1.0/Models/FBX format/";
    const string Holiday = "Assets/Kenney Models/kenney_holiday-kit/Models/FBX format/";
    const string Nature = "Assets/Kenney Models/KenneyNature/Models/FBX format/";
    const string CloudModel = "Assets/SkyModels/Cloud/cloud_02.obj";
    const string ApkName = "LunaKitchen.apk";

    // Kenney furniture already faces -Z (towards the player), so no extra turn is needed.
    const float BackWallYaw = 0f;
    const float EyeHeight = 1.35f; // child-sized eye height

    const float MinX = -2.5f, MaxX = 2.5f, MinZ = -2f, MaxZ = 3f, RoomH = 2.7f;

    static TMP_FontAsset font;

    enum Fit { Height, Width, Max }

    // ---------------------------------------------------------------- menu
    [MenuItem("Luna/Build Kitchen Scene", priority = 0)]
    public static void Build()
    {
        string log = Path.GetFullPath("LunaCaptures/build_log.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(log));
        try
        {
            BuildInner();
            File.WriteAllText(log, "OK " + System.DateTime.Now);
        }
        catch (System.Exception e)
        {
            File.WriteAllText(log, "FAILED " + System.DateTime.Now + "\n" + e);
            Debug.LogException(e);
        }
    }

    static void BuildInner()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(Root); EnsureFolder(GenDir); EnsureFolder(MatDir);
        font = GetOrCreateFont();

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) AssetDatabase.DeleteAsset(ScenePath);
        if (!AssetDatabase.CopyAsset(SourceScene, ScenePath)) { Debug.LogError("[Luna] Could not copy " + SourceScene); return; }
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Camera cam = null;
        foreach (GameObject go in scene.GetRootGameObjects())
            if (cam == null && go.CompareTag("MainCamera") && go.GetComponent<Camera>()) cam = go.GetComponent<Camera>();
        if (cam == null) { Debug.LogError("[Luna] No Main Camera in " + SourceScene); return; }
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go != cam.gameObject) Object.DestroyImmediate(go);

        // ---------- player rig
        Transform rig = new GameObject("PlayerRig").transform;
        rig.position = new Vector3(0f, 0f, 0.4f);
        cam.transform.SetParent(rig, false);
        cam.transform.localPosition = new Vector3(0f, EyeHeight, 0f);
        cam.transform.localRotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.06f, 0.2f);
        cam.nearClipPlane = 0.05f;
        if (!cam.GetComponent<LunaEditorHeadSim>()) cam.gameObject.AddComponent<LunaEditorHeadSim>();

        CameraInteract ci = cam.GetComponentInChildren<CameraInteract>(true);
        if (ci)
        {
            var so = new SerializedObject(ci);
            so.FindProperty("player").objectReferenceValue = rig;
            so.FindProperty("playerHeight").floatValue = EyeHeight;
            so.FindProperty("interactLayer").intValue = ~(1 << 2); // skip "Ignore Raycast" (mix zones)
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else Debug.LogWarning("[Luna] CameraInteract not found under the Main Camera.");

        GameObject fade = Prim(PrimitiveType.Quad, "BlinkFade", cam.transform, false);
        fade.transform.localPosition = new Vector3(0f, 0f, 0.1f);
        fade.transform.localScale = Vector3.one;
        var fadeR = fade.GetComponent<Renderer>();
        fadeR.sharedMaterial = SpriteMat("BlinkFade", new Color(0, 0, 0, 0));
        fadeR.sortingOrder = 100;

        // ---------- lighting
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.58f, 0.56f);
        var dl = new GameObject("Soft Light").AddComponent<Light>();
        dl.type = LightType.Directional; dl.intensity = 0.55f; dl.color = new Color(1f, 0.95f, 0.88f); dl.shadows = LightShadows.None;
        dl.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        var lamp = new GameObject("Ceiling Light").AddComponent<Light>();
        lamp.type = LightType.Point; lamp.range = 7f; lamp.intensity = 1.1f; lamp.color = new Color(1f, 0.9f, 0.78f); lamp.shadows = LightShadows.None;
        lamp.transform.position = new Vector3(0f, 2.35f, 0.6f);

        // ---------- room
        Transform env = new GameObject("Kitchen").transform;
        Material wood = Mat("Floor Wood", new Color(0.80f, 0.56f, 0.34f));
        Material wall = Mat("Wall Cream", new Color(0.96f, 0.92f, 0.86f));
        Material wallSide = Mat("Wall Blush", new Color(0.95f, 0.88f, 0.86f));
        Material ceiling = Mat("Ceiling", new Color(0.93f, 0.9f, 0.95f));
        Material tile = Mat("Tile White", new Color(0.97f, 0.97f, 0.97f), gloss: 0.5f);
        Material grout = Mat("Tile Grout", new Color(0.82f, 0.82f, 0.84f));
        Material white = Mat("Frame White", Color.white);
        Material pink = Mat("Curtain Pink", new Color(0.97f, 0.71f, 0.78f));
        Material shelfWood = Mat("Shelf Wood", new Color(0.62f, 0.42f, 0.26f));

        GameObject floor = Box("Floor", env, new Vector3(0f, -0.05f, 0.5f), new Vector3(MaxX - MinX, 0.1f, MaxZ - MinZ), wood);
        for (int i = 0; i < 12; i++) // plank lines
            Box("Plank Line", env, new Vector3(MinX + 0.42f * (i + 1), 0.001f, 0.5f), new Vector3(0.012f, 0.002f, MaxZ - MinZ), Mat("Plank Line", new Color(0.66f, 0.44f, 0.26f)), false);
        Box("Ceiling", env, new Vector3(0f, RoomH + 0.05f, 0.5f), new Vector3(MaxX - MinX, 0.1f, MaxZ - MinZ), ceiling);
        Box("Back Wall", env, new Vector3(0f, RoomH / 2f, MaxZ + 0.05f), new Vector3(MaxX - MinX + 0.2f, RoomH, 0.1f), wall);
        Box("Front Wall", env, new Vector3(0f, RoomH / 2f, MinZ - 0.05f), new Vector3(MaxX - MinX + 0.2f, RoomH, 0.1f), wall);
        Box("Left Wall", env, new Vector3(MinX - 0.05f, RoomH / 2f, 0.5f), new Vector3(0.1f, RoomH, MaxZ - MinZ), wallSide);

        // right wall with a window (z 0.2..1.4, y 1.0..2.0)
        float wz0 = 0.2f, wz1 = 1.4f, wy0 = 1.0f, wy1 = 2.0f, rx = MaxX + 0.05f;
        Box("Right Wall Low", env, new Vector3(rx, wy0 / 2f, 0.5f), new Vector3(0.1f, wy0, MaxZ - MinZ), wallSide);
        Box("Right Wall High", env, new Vector3(rx, (wy1 + RoomH) / 2f, 0.5f), new Vector3(0.1f, RoomH - wy1, MaxZ - MinZ), wallSide);
        Box("Right Wall A", env, new Vector3(rx, (wy0 + wy1) / 2f, (MinZ + wz0) / 2f), new Vector3(0.1f, wy1 - wy0, wz0 - MinZ), wallSide);
        Box("Right Wall B", env, new Vector3(rx, (wy0 + wy1) / 2f, (wz1 + MaxZ) / 2f), new Vector3(0.1f, wy1 - wy0, MaxZ - wz1), wallSide);
        Box("Window Sill", env, new Vector3(MaxX - 0.02f, wy0 - 0.03f, (wz0 + wz1) / 2f), new Vector3(0.22f, 0.06f, wz1 - wz0 + 0.2f), white);
        Box("Window Top", env, new Vector3(MaxX, wy1 + 0.03f, (wz0 + wz1) / 2f), new Vector3(0.14f, 0.06f, wz1 - wz0 + 0.12f), white);
        Box("Window Side A", env, new Vector3(MaxX, (wy0 + wy1) / 2f, wz0 - 0.03f), new Vector3(0.14f, wy1 - wy0, 0.06f), white);
        Box("Window Side B", env, new Vector3(MaxX, (wy0 + wy1) / 2f, wz1 + 0.03f), new Vector3(0.14f, wy1 - wy0, 0.06f), white);
        Box("Window Cross V", env, new Vector3(MaxX + 0.03f, (wy0 + wy1) / 2f, (wz0 + wz1) / 2f), new Vector3(0.04f, wy1 - wy0, 0.03f), white, false);
        Box("Curtain A", env, new Vector3(MaxX - 0.08f, (wy0 + wy1) / 2f + 0.1f, wz0 - 0.2f), new Vector3(0.05f, 1.3f, 0.28f), pink);
        Box("Curtain B", env, new Vector3(MaxX - 0.08f, (wy0 + wy1) / 2f + 0.1f, wz1 + 0.2f), new Vector3(0.05f, 1.3f, 0.28f), pink);

        // night sky outside
        Transform outside = new GameObject("Outside").transform;
        GameObject sky = Prim(PrimitiveType.Quad, "Night Sky", outside, false);
        sky.transform.position = new Vector3(8f, 3f, 0.8f); sky.transform.rotation = Quaternion.Euler(0f, 90f, 0f); sky.transform.localScale = new Vector3(30f, 14f, 1f);
        sky.GetComponent<Renderer>().sharedMaterial = Mat("Night Sky", new Color(0.12f, 0.1f, 0.3f), unlit: true);
        Box("Hill", outside, new Vector3(6f, 0.2f, 0.8f), new Vector3(5f, 1.4f, 20f), Mat("Hill", new Color(0.12f, 0.3f, 0.2f), unlit: true), false);
        Material starMat = Mat("Star", new Color(1f, 0.97f, 0.8f), unlit: true);
        var rnd = new System.Random(7);
        for (int i = 0; i < 40; i++)
        {
            GameObject s = Prim(PrimitiveType.Sphere, "Star", outside, false);
            s.transform.position = new Vector3(7.8f, 1.2f + (float)rnd.NextDouble() * 4.5f, -5f + (float)rnd.NextDouble() * 12f);
            s.transform.localScale = Vector3.one * (0.03f + (float)rnd.NextDouble() * 0.04f);
            s.GetComponent<Renderer>().sharedMaterial = starMat;
        }

        // ---------- Luna (the moon teacher) in the window
        Transform luna = new GameObject("Luna").transform;
        luna.position = new Vector3(MaxX + 0.75f, 1.45f, (wz0 + wz1) / 2f);
        luna.rotation = Quaternion.Euler(0f, -90f, 0f); // face into the room (-X)
        // body = the real (cratered) moon model from Assets/SkyModels, centred on Luna, with a soft glowing moon material
        Material moonMat = MoonMat();
        GameObject body = Model(MoonModel, "Body", luna, 0.64f, Fit.Max, 0f);
        body.transform.position += luna.position - BoundsOf(body).center;
        foreach (var r in body.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = moonMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        Material eyeMat = Mat("Luna Eye", new Color(0.25f, 0.17f, 0.1f), unlit: true);
        Material cheekMat = Mat("Luna Cheek", new Color(1f, 0.62f, 0.55f), unlit: true);
        LunaFace(luna, body, eyeMat, cheekMat);
        // soft key light just in front of Luna so her craters get shading (short range, stays outside the window)
        var moonKey = new GameObject("Luna Key Light").AddComponent<Light>();
        moonKey.type = LightType.Point; moonKey.color = new Color(1f, 0.95f, 0.8f); moonKey.range = 0.9f; moonKey.intensity = 2.2f; moonKey.shadows = LightShadows.None;
        moonKey.transform.SetParent(luna, false); moonKey.transform.localPosition = new Vector3(-0.25f, 0.35f, 0.45f);
        luna.gameObject.AddComponent<SphereCollider>().radius = 0.33f;
        luna.gameObject.AddComponent<LunaTalk>().interactModeOverride = InteractMode.Press; // press on Luna = hint
        Word(luna.gameObject, "Luna (moon)", "달", "kuu", "moon");
        var lunaAudio = luna.gameObject.AddComponent<AudioSource>(); lunaAudio.playOnAwake = false;
        var guide = luna.gameObject.AddComponent<LunaGuide>();
        var gso = new SerializedObject(guide); gso.FindProperty("audioSource").objectReferenceValue = lunaAudio; gso.FindProperty("bobHeight").floatValue = 0.04f; gso.ApplyModifiedPropertiesWithoutUndo();
        var glow = new GameObject("Luna Glow").AddComponent<Light>();
        glow.type = LightType.Point; glow.color = new Color(1f, 0.85f, 0.45f); glow.range = 3.5f; glow.intensity = 1.3f; glow.shadows = LightShadows.None;
        glow.transform.position = new Vector3(MaxX - 0.4f, 1.6f, (wz0 + wz1) / 2f);

        // ---------- kitchen counter along the back wall (laid out left -> right)
        Transform counter = new GameObject("Counter").transform;
        counter.SetParent(env, false);
        float cursor = MinX + 0.05f;
        Transform fridge = Furniture("kitchenFridge", "Fridge", counter, 1.85f, ref cursor);
        Transform stove = Furniture("kitchenStove", "Stove", counter, 0.9f, ref cursor);
        Transform cabA = Furniture("kitchenCabinet", "Cabinet A", counter, 0.9f, ref cursor);
        Transform sink = Furniture("kitchenSink", "Sink", counter, 0.9f, ref cursor);
        Transform cabB = Furniture("kitchenCabinetDrawer", "Cabinet B", counter, 0.9f, ref cursor);
        Transform cabC = Furniture("kitchenCabinet", "Cabinet C", counter, 0.9f, ref cursor);
        float counterTop = BoundsOf(cabA.gameObject).max.y;
        float counterFrontZ = BoundsOf(cabA.gameObject).min.z;
        float counterMidZ = BoundsOf(cabA.gameObject).center.z;

        // tiled backsplash
        float bsX0 = BoundsOf(stove.gameObject).min.x, bsX1 = BoundsOf(cabC.gameObject).max.x;
        Box("Backsplash", env, new Vector3((bsX0 + bsX1) / 2f, counterTop + 0.3f, MaxZ - 0.01f), new Vector3(bsX1 - bsX0, 0.6f, 0.02f), tile, false);
        Transform tileLines = new GameObject("Tile Lines").transform;
        tileLines.SetParent(env, false);
        for (float x = bsX0 + 0.15f; x < bsX1 - 0.05f; x += 0.15f)
            Box("Tile Line V", tileLines, new Vector3(x, counterTop + 0.3f, MaxZ - 0.025f), new Vector3(0.008f, 0.6f, 0.004f), grout, false);
        for (float y = counterTop + 0.15f; y < counterTop + 0.6f; y += 0.15f)
            Box("Tile Line H", tileLines, new Vector3((bsX0 + bsX1) / 2f, y, MaxZ - 0.025f), new Vector3(bsX1 - bsX0, 0.008f, 0.004f), grout, false);

        // shelf with jars over the sink side
        float shelfX0 = BoundsOf(sink.gameObject).min.x, shelfX1 = BoundsOf(cabC.gameObject).max.x;
        float shelfY = counterTop + 0.95f;
        Box("Shelf", env, new Vector3((shelfX0 + shelfX1) / 2f, shelfY, MaxZ - 0.13f), new Vector3(shelfX1 - shelfX0, 0.04f, 0.26f), shelfWood);
        string[] jars = { "bottle-oil", "can", "mug", "carton", "cup" };
        for (int i = 0; i < jars.Length; i++)
        {
            Transform j = new GameObject("Shelf " + jars[i]).transform; j.SetParent(env, false);
            j.position = new Vector3(Mathf.Lerp(shelfX0 + 0.15f, shelfX1 - 0.15f, i / (float)(jars.Length - 1)), shelfY + 0.02f, MaxZ - 0.13f);
            Model(Food + jars[i] + ".fbx", "Model", j, 0.2f, Fit.Height, 0f);
        }

        // table + chair + bowl by the window
        Transform tableT = new GameObject("Table").transform; tableT.SetParent(env, false); tableT.position = new Vector3(1.75f, 0f, 0.8f);
        Model(Furn + "table.fbx", "Model", tableT, 0.75f, Fit.Height, 90f); BoxFromBounds(tableT.gameObject);
        float tableTop = BoundsOf(tableT.gameObject).max.y;
        Transform chairT = new GameObject("Chair").transform; chairT.SetParent(env, false); chairT.position = new Vector3(1.0f, 0f, 0.8f);
        Model(Furn + "chair.fbx", "Model", chairT, 0.85f, Fit.Height, -90f); BoxFromBounds(chairT.gameObject); // seat faces the table
        Transform bowlT = new GameObject("Fruit Bowl").transform; bowlT.SetParent(env, false); bowlT.position = new Vector3(1.75f, tableTop, 1.05f);
        Model(Food + "bowl.fbx", "Model", bowlT, 0.3f, Fit.Max, 0f);
        Transform plantT = new GameObject("Plant").transform; plantT.SetParent(env, false); plantT.position = new Vector3(1.75f, tableTop, 0.45f);
        Model(Furn + "plantSmall1.fbx", "Model", plantT, 0.3f, Fit.Height, 0f);
        Transform rugT = new GameObject("Rug").transform; rugT.SetParent(env, false); rugT.position = new Vector3(0f, 0.003f, 0.6f);
        Model(Furn + "rugRounded.fbx", "Model", rugT, 1.8f, Fit.Width, 0f);

        // ---------- game manager
        GameObject gm = new GameObject("GameManager");
        gm.AddComponent<LunaCardboardStartup>(); // QR viewer scan, gear + close buttons
        gm.AddComponent<LunaXRBoot>();           // starts Cardboard once after the calibration ruler scenes
        gm.AddComponent<AudioSource>().playOnAwake = false;
        gm.AddComponent<WordSpeaker>();
        PlayArea pa = gm.AddComponent<PlayArea>();
        var paso = new SerializedObject(pa);
        paso.FindProperty("center").vector3Value = new Vector3(0f, RoomH / 2f, 0.5f);
        paso.FindProperty("size").vector3Value = new Vector3(MaxX - MinX - 0.1f, RoomH, MaxZ - MinZ - 0.1f);
        paso.FindProperty("fallThresholdY").floatValue = -0.5f;
        paso.ApplyModifiedPropertiesWithoutUndo();

        // ---------- ingredients
        Transform items = new GameObject("Words").transform;
        float stoveX = BoundsOf(stove.gameObject).center.x;

        // fire on the stove (look + mix, not grabbable)
        GameObject fire = new GameObject("Fire");
        fire.transform.SetParent(items, false);
        fire.transform.position = new Vector3(stoveX, counterTop, counterMidZ - 0.05f);
        Transform fireModel = new GameObject("Model").transform; fireModel.SetParent(fire.transform, false);
        GameObject burner = Prim(PrimitiveType.Cylinder, "Burner", fireModel, false);
        burner.transform.localPosition = new Vector3(0f, 0.008f, 0f); burner.transform.localScale = new Vector3(0.22f, 0.008f, 0.22f);
        burner.GetComponent<Renderer>().sharedMaterial = Mat("Burner", new Color(0.2f, 0.2f, 0.22f));
        Transform flame = new GameObject("Flame").transform; flame.SetParent(fireModel, false);
        GameObject outer = Prim(PrimitiveType.Sphere, "Outer", flame, false);
        outer.transform.localPosition = new Vector3(0f, 0.1f, 0f); outer.transform.localScale = new Vector3(0.12f, 0.2f, 0.12f);
        outer.GetComponent<Renderer>().sharedMaterial = Mat("Flame Orange", new Color(1f, 0.5f, 0.15f), unlit: true);
        GameObject inner = Prim(PrimitiveType.Sphere, "Inner", flame, false);
        inner.transform.localPosition = new Vector3(0f, 0.075f, -0.035f); inner.transform.localScale = new Vector3(0.065f, 0.12f, 0.065f);
        inner.GetComponent<Renderer>().sharedMaterial = Mat("Flame Yellow", new Color(1f, 0.88f, 0.35f), unlit: true);
        var fl = new GameObject("Fire Light").AddComponent<Light>(); fl.transform.SetParent(fire.transform, false); fl.transform.localPosition = new Vector3(0f, 0.25f, -0.1f);
        fl.type = LightType.Point; fl.color = new Color(1f, 0.6f, 0.25f); fl.range = 1.4f; fl.intensity = 1.2f; fl.shadows = LightShadows.None;
        var flick = flame.gameObject.AddComponent<LunaFlame>(); flick.flameLight = fl;
        var fireCol = fire.AddComponent<BoxCollider>(); fireCol.center = new Vector3(0f, 0.15f, 0f); fireCol.size = new Vector3(0.34f, 0.3f, 0.34f);
        GrabbableWord fireWord = WordItem(fire, "fire", "fire", "불", "tuli", physics: false);
        fireWord.canGrab = false;
        GameObject zone = new GameObject("Mix Zone"); zone.layer = 2;
        zone.transform.SetParent(fire.transform, false); zone.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        var zc = zone.AddComponent<SphereCollider>(); zc.radius = 0.38f; zc.isTrigger = true;
        zone.AddComponent<LunaMixZone>().owner = fireWord;

        // water glass on the counter next to the stove
        GameObject water = new GameObject("Water");
        water.transform.SetParent(items, false);
        water.transform.position = new Vector3(BoundsOf(cabA.gameObject).center.x, counterTop + 0.005f, counterMidZ - 0.08f);
        Transform wm = new GameObject("Model").transform; wm.SetParent(water.transform, false);
        GameObject glass = Model(Food + "glass.fbx", "Glass", wm, 0.17f, Fit.Height, 0f);
        Material clearGlass = GlassMat();
        foreach (var r in glass.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = clearGlass; r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        // water shaped to the inside of the (tapered) glass, so it never pokes through the walls
        GameObject liquid = new GameObject("Liquid");
        liquid.transform.SetParent(wm, false);
        liquid.AddComponent<MeshFilter>().sharedMesh = LiquidMeshFor(glass, 0.07f, 0.55f, 0.84f);
        liquid.AddComponent<MeshRenderer>().sharedMaterial = Mat("Water Blue", new Color(0.4f, 0.72f, 1f), gloss: 0.85f);
        BoxFromBounds(water);
        WordItem(water, "water", "water", "물", "vesi").respawnWhenUsed = true;

        // egg on the right counter
        GameObject egg = new GameObject("Egg");
        egg.transform.SetParent(items, false);
        egg.transform.position = new Vector3(BoundsOf(cabC.gameObject).center.x, counterTop + 0.005f, counterMidZ - 0.08f);
        Transform em = new GameObject("Model").transform; em.SetParent(egg.transform, false);
        Model(Food + "egg.fbx", "Egg", em, 0.11f, Fit.Height, 0f);
        BoxFromBounds(egg);
        WordItem(egg, "egg", "egg", "달걀", "muna").respawnWhenUsed = true;

        // apple in the fruit bowl
        GameObject apple = new GameObject("Apple");
        apple.transform.SetParent(items, false);
        apple.transform.position = new Vector3(1.75f, tableTop + 0.01f, 1.05f);
        Transform am = new GameObject("Model").transform; am.SetParent(apple.transform, false);
        Model(Food + "apple.fbx", "Apple", am, 0.13f, Fit.Height, 0f);
        BoxFromBounds(apple);
        WordItem(apple, "apple", "apple", "사과", "omena").respawnWhenUsed = true;

        // table lamp on the counter right of the sink
        GameObject lampItem = new GameObject("Lamp");
        lampItem.transform.SetParent(items, false);
        lampItem.transform.position = new Vector3(BoundsOf(cabB.gameObject).center.x, counterTop + 0.005f, counterMidZ - 0.05f);
        Transform lm = new GameObject("Model").transform; lm.SetParent(lampItem.transform, false);
        Model(Furn + "lampRoundTable.fbx", "Lamp", lm, 0.32f, Fit.Height, 0f);
        BoxFromBounds(lampItem);
        WordItem(lampItem, "lamp", "lamp", "램프", "lamppu").respawnWhenUsed = true;
        var lampLight = new GameObject("Lamp Light").AddComponent<Light>();
        lampLight.transform.SetParent(lampItem.transform, false); lampLight.transform.localPosition = new Vector3(0f, 0.25f, -0.05f);
        lampLight.type = LightType.Point; lampLight.color = new Color(1f, 0.9f, 0.65f); lampLight.range = 0.9f; lampLight.intensity = 0.8f; lampLight.shadows = LightShadows.None;

        // ---------- pantry table (left side of the room) with the new ingredients
        Transform pantryT = new GameObject("Pantry Table").transform; pantryT.SetParent(env, false); pantryT.position = new Vector3(-1.35f, 0f, -0.35f);
        Model(Furn + "tableCloth.fbx", "Model", pantryT, 0.75f, Fit.Height, 90f); BoxFromBounds(pantryT.gameObject);
        Bounds ptB = BoundsOf(pantryT.gameObject);
        float pTop = ptB.max.y;
        System.Func<int, int, int, Vector3> slot = (row, i, n) =>
        {
            float z = ptB.center.z + (row == 0 ? 0.17f : -0.17f) * Mathf.Min(1f, ptB.size.z / 0.7f);
            float x0 = ptB.min.x + 0.14f, x1 = ptB.max.x - 0.14f;
            float x = n == 1 ? ptB.center.x : Mathf.Lerp(x0, x1, i / (float)(n - 1));
            return new Vector3(x, pTop + 0.005f, z);
        };
        GameObject carrot = Ingredient(items, "Carrot", Food + "carrot.fbx", 0.17f, Fit.Max, slot(0, 0, 4), "carrot", "당근", "porkkana");
        GameObject banana = Ingredient(items, "Banana", Food + "banana.fbx", 0.17f, Fit.Max, slot(0, 1, 4), "banana", "바나나", "banaani");
        GameObject milk = Ingredient(items, "Milk", Food + "carton.fbx", 0.19f, Fit.Height, slot(0, 2, 4), "milk", "우유", "maito");
        GameObject honey = Ingredient(items, "Honey", Food + "honey.fbx", 0.13f, Fit.Height, slot(0, 3, 4), "honey", "꿀", "hunaja");
        GameObject strawberry = Ingredient(items, "Strawberry", Food + "strawberry.fbx", 0.1f, Fit.Max, slot(1, 0, 3), "strawberry", "딸기", "mansikka");
        GameObject cheese = Ingredient(items, "Cheese", Food + "cheese.fbx", 0.13f, Fit.Max, slot(1, 1, 3), "cheese", "치즈", "juusto");
        GameObject flower = Ingredient(items, "Flower", Nature + "flower_yellowA.fbx", 0.2f, Fit.Height, slot(1, 2, 3), "flower", "꽃", "kukka");

        // sink tap: look + TILT to turn the water on/off
        // find the faucet in the Kenney sink mesh: the vertices that stick up above the counter top
        Bounds faucetB; Vector3 spout;
        FindFaucet(sink.gameObject, counterTop, out faucetB, out spout);
        GameObject tap = new GameObject("Tap");
        tap.transform.SetParent(items, false);
        tap.transform.position = faucetB.center;
        var tapCol = tap.AddComponent<BoxCollider>();
        tapCol.size = Vector3.Max(faucetB.size + new Vector3(0.04f, 0.04f, 0.04f), new Vector3(0.12f, 0.12f, 0.12f));
        float waterTop = spout.y - 0.005f, waterBottom = counterTop - 0.12f;   // from the spout down into the basin
        float waterLen = Mathf.Max(0.05f, waterTop - waterBottom);
        GameObject stream = Prim(PrimitiveType.Cylinder, "Water Stream", tap.transform, false);
        stream.transform.position = new Vector3(spout.x, waterTop - waterLen / 2f, spout.z);
        stream.transform.localScale = new Vector3(0.018f, waterLen / 2f, 0.018f);   // Unity cylinder is 2 units tall
        stream.GetComponent<Renderer>().sharedMaterial = SpriteMat("Tap Water", new Color(0.55f, 0.8f, 1f, 0.75f));
        GameObject splashGO = new GameObject("Splash");
        splashGO.transform.SetParent(tap.transform, false); splashGO.transform.position = new Vector3(spout.x, waterBottom + 0.01f, spout.z);
        Debug.Log("[Luna] Faucet bounds " + faucetB + ", spout tip " + spout.ToString("F3"));
        // Jack's hand-placed tap position (dragged in the editor on 11 Dec 2026); water + splash move with it.
        tap.transform.position = new Vector3(0.528f, 0.808f, 2.718f);
        tap.transform.rotation = new Quaternion(-0.02321173f, 0.0057231416f, 0.00013288205f, 0.9997142f);
        // the water now sits low in the basin, so lift the look-at box up over the faucet (above the counter top)
        tapCol.center = new Vector3(0f, 0.13f, -0.02f); tapCol.size = new Vector3(0.16f, 0.2f, 0.16f);
        ParticleSystem splash = MakeSparkle(splashGO);
        var spm = splash.main; spm.loop = true; spm.startColor = new Color(0.7f, 0.88f, 1f); spm.startSize = 0.015f; spm.startSpeed = 0.5f; spm.startLifetime = 0.35f; spm.gravityModifier = 1.5f;
        var spe = splash.emission; spe.rateOverTime = 60f; spe.SetBursts(new ParticleSystem.Burst[0]);
        var sps = splash.shape; sps.radius = 0.02f;
        var tapAudio = tap.AddComponent<AudioSource>();
        tapAudio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/tap_water.ogg");
        tapAudio.loop = true; tapAudio.playOnAwake = false; tapAudio.volume = 0.35f; tapAudio.spatialBlend = 1f; tapAudio.minDistance = 0.6f; tapAudio.maxDistance = 6f;
        var tapComp = tap.AddComponent<LunaTap>();
        tapComp.interactModeOverride = InteractMode.Twist;
        tapComp.stream = stream; tapComp.splash = splash; tapComp.sound = tapAudio;
        Word(tap, "tap", "수도꼭지", "hana");

        // ---------- results (hidden until mixed)
        GameObject cloud = new GameObject("Cloud");
        cloud.transform.SetParent(items, false);
        cloud.transform.position = fire.transform.position + Vector3.up * 0.4f;
        Transform cm = new GameObject("Model").transform; cm.SetParent(cloud.transform, false);
        GameObject cloudModel = Model(CloudModel, "Cloud", cm, 0.42f, Fit.Max, 0f);
        foreach (var r in cloudModel.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Mat("Cloud White", new Color(0.97f, 0.97f, 1f), unlit: true);
        BoxFromBounds(cloud);
        GrabbableWord cloudWord = WordItem(cloud, "cloud", "cloud", "구름", "pilvi");
        Rigidbody crb = cloud.GetComponent<Rigidbody>(); crb.useGravity = false; crb.linearDamping = 4f; crb.angularDamping = 4f;
        cloud.AddComponent<LunaFloatUp>();
        cloud.SetActive(false);

        Transform pieSpot = new GameObject("Pie Spot (next to water)").transform;
        pieSpot.SetParent(items, false);
        pieSpot.position = water.transform.position + Vector3.right * 0.25f + Vector3.up * 0.03f;

        GameObject pie = ResultItem(items, "Pie", Food + "pie.fbx", 0.24f, Fit.Max, "pie", "파이", "piirakka", fire.transform.position);
        GameObject friedEgg = ResultItem(items, "Fried Egg", Food + "egg-cooked.fbx", 0.16f, Fit.Max, "fried egg", "달걀프라이", "paistettu muna", fire.transform.position);

        Transform treeSpot = new GameObject("Tree Spot (next to water)").transform;
        treeSpot.SetParent(items, false);
        treeSpot.position = water.transform.position + Vector3.left * 0.25f + Vector3.up * 0.03f;
        GameObject tree = ResultItem(items, "Potted Tree", Furn + "pottedPlant.fbx", 0.38f, Fit.Height, "tree", "나무", "puu", fire.transform.position);
        GameObject chick = ResultItem(items, "Chick", "Assets/Kenney Models/kenney_cube-pets_1.0/Models/FBX format/animal-chick.fbx", 0.16f, Fit.Height, "chick", "병아리", "tipu", lampItem.transform.position);
        chick.AddComponent<LunaHop>();
        chick.GetComponent<GrabbableWord>().heldYawOffset = 180f; // face the player when picked up
        chick.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        // big rainbow outside the window (rises up from behind the hill)
        Transform rainbowSpot = new GameObject("Rainbow Spot (outside)").transform;
        rainbowSpot.SetParent(items, false);
        rainbowSpot.position = new Vector3(6.4f, 0.0f, 1.0f);
        GameObject rainbow = RainbowResult(items, rainbowSpot.position);
        chick.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // face the player when it appears

        // ---------- 10 more impossible combos (Kenney models)
        GameObject bunny = Pet(ResultItem(items, "Bunny", Pets + "animal-bunny.fbx", 0.17f, Fit.Height, "bunny", "토끼", "pupu", fire.transform.position));
        GameObject snowman = ResultItem(items, "Snowman", Holiday + "snowman.fbx", 0.32f, Fit.Height, "snowman", "눈사람", "lumiukko", fire.transform.position);
        snowman.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        GameObject fish = Pet(ResultItem(items, "Fish", Pets + "animal-fish.fbx", 0.13f, Fit.Height, "fish", "물고기", "kala", fire.transform.position));
        GameObject boat = ResultItem(items, "Boat", Nature + "canoe.fbx", 0.42f, Fit.Max, "boat", "배", "vene", fire.transform.position);
        GameObject monkey = Pet(ResultItem(items, "Monkey", Pets + "animal-monkey.fbx", 0.19f, Fit.Height, "monkey", "원숭이", "apina", fire.transform.position));
        GameObject bee = Floaty(Pet(ResultItem(items, "Bee", Pets + "animal-bee.fbx", 0.12f, Fit.Height, "bee", "벌", "mehiläinen", fire.transform.position)));
        GameObject iceCream = ResultItem(items, "Ice Cream", Food + "ice-cream.fbx", 0.2f, Fit.Height, "ice cream", "아이스크림", "jäätelö", fire.transform.position);
        GameObject cake = ResultItem(items, "Cake", Food + "cake-birthday.fbx", 0.22f, Fit.Max, "cake", "케이크", "kakku", fire.transform.position);
        GameObject littleMoon = Floaty(ResultItem(items, "Little Moon", MoonModel, 0.17f, Fit.Max, "little moon", "작은 달", "pieni kuu", fire.transform.position));
        foreach (var r in littleMoon.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = MoonMat();
        GameObject cow = Pet(ResultItem(items, "Cow", Pets + "animal-cow.fbx", 0.21f, Fit.Height, "cow", "소", "lehmä", fire.transform.position));

        // ---------- combiner + recipes
        GameObject sparkleGO = new GameObject("Mix Sparkle");
        sparkleGO.transform.SetParent(gm.transform, false);
        ParticleSystem sparkle = MakeSparkle(sparkleGO);
        Combiner combiner = gm.AddComponent<Combiner>();
        gm.AddComponent<LunaHoldActions>();
        var cso = new SerializedObject(combiner);
        cso.FindProperty("combineSparkle").objectReferenceValue = sparkle;
        SerializedProperty rec = cso.FindProperty("recipes");
        rec.arraySize = 16;
        SetRecipe(rec.GetArrayElementAtIndex(0), "water", "fire", cloud, "cloud", "fire,water", null);
        SetRecipe(rec.GetArrayElementAtIndex(1), "apple", "fire", pie, "pie", "fire", pieSpot);
        SetRecipe(rec.GetArrayElementAtIndex(2), "egg", "fire", friedEgg, "fried egg", "fire", null);
        // magic combos that can't happen in real life
        SetRecipe(rec.GetArrayElementAtIndex(3), "apple", "water", tree, "tree", "water", treeSpot);
        SetRecipe(rec.GetArrayElementAtIndex(4), "egg", "lamp", chick, "chick", "lamp", null);
        SetRecipe(rec.GetArrayElementAtIndex(5), "cloud", "lamp", rainbow, "rainbow", "lamp", rainbowSpot);
        SetRecipe(rec.GetArrayElementAtIndex(6), "carrot", "lamp", bunny, "bunny", "lamp", null);
        SetRecipe(rec.GetArrayElementAtIndex(7), "cloud", "carrot", snowman, "snowman", "", null);
        SetRecipe(rec.GetArrayElementAtIndex(8), "egg", "water", fish, "fish", "water", null);
        SetRecipe(rec.GetArrayElementAtIndex(9), "banana", "water", boat, "boat", "water", null);
        SetRecipe(rec.GetArrayElementAtIndex(10), "banana", "tree", monkey, "monkey", "", null);
        SetRecipe(rec.GetArrayElementAtIndex(11), "honey", "flower", bee, "bee", "flower", null);
        SetRecipe(rec.GetArrayElementAtIndex(12), "milk", "cloud", iceCream, "ice cream", "", null);
        SetRecipe(rec.GetArrayElementAtIndex(13), "milk", "strawberry", cake, "cake", "", null);
        SetRecipe(rec.GetArrayElementAtIndex(14), "cheese", "lamp", littleMoon, "little moon", "lamp", null);
        SetRecipe(rec.GetArrayElementAtIndex(15), "milk", "flower", cow, "cow", "flower", null);
        cso.ApplyModifiedPropertiesWithoutUndo();

        // ---------- recipe board on the back wall, above cabinet A
        float boardX = (BoundsOf(stove.gameObject).center.x + BoundsOf(cabA.gameObject).center.x) / 2f;
        BuildRecipeBoard(env, "Recipe Board", new Vector3(boardX, counterTop + 1.17f, MaxZ - 0.015f), Quaternion.identity,
            "Recipe board\n<size=60%>레시피 · Reseptit</size>", new[]
        {
            Row("cloud", "water", "fire", "물", "불", "구름", "vesi", "tuli", "pilvi"),
            Row("pie", "apple", "fire", "사과", "불", "파이", "omena", "tuli", "piirakka"),
            Row("fried egg", "egg", "fire", "달걀", "불", "달걀프라이", "muna", "tuli", "paistettu muna"),
            Row("tree", "apple", "water", "사과", "물", "나무", "omena", "vesi", "puu"),
            Row("chick", "egg", "lamp", "달걀", "램프", "병아리", "muna", "lamppu", "tipu"),
            Row("rainbow", "cloud", "lamp", "구름", "램프", "무지개", "pilvi", "lamppu", "sateenkaari"),
        });
        // second board on the left wall, behind the pantry table
        BuildRecipeBoard(env, "Recipe Board 2", new Vector3(MinX + 0.015f, 1.62f, ptB.center.z), Quaternion.Euler(0f, -90f, 0f),
            "More magic recipes\n<size=60%>더 많은 레시피 · Lisää reseptejä</size>", new[]
        {
            Row("bunny", "carrot", "lamp", "당근", "램프", "토끼", "porkkana", "lamppu", "pupu"),
            Row("snowman", "cloud", "carrot", "구름", "당근", "눈사람", "pilvi", "porkkana", "lumiukko"),
            Row("fish", "egg", "water", "달걀", "물", "물고기", "muna", "vesi", "kala"),
            Row("boat", "banana", "water", "바나나", "물", "배", "banaani", "vesi", "vene"),
            Row("monkey", "banana", "tree", "바나나", "나무", "원숭이", "banaani", "puu", "apina"),
            Row("bee", "honey", "flower", "꿀", "꽃", "벌", "hunaja", "kukka", "mehiläinen"),
            Row("ice cream", "milk", "cloud", "우유", "구름", "아이스크림", "maito", "pilvi", "jäätelö"),
            Row("cake", "milk", "strawberry", "우유", "딸기", "케이크", "maito", "mansikka", "kakku"),
            Row("little moon", "cheese", "lamp", "치즈", "램프", "작은 달", "juusto", "lamppu", "pieni kuu"),
            Row("cow", "milk", "flower", "우유", "꽃", "소", "maito", "kukka", "lehmä"),
        });

        // ---------- gaze label (LOOK)
        Transform labelRoot = new GameObject("Gaze Label").transform;
        labelRoot.SetParent(gm.transform, false);
        GameObject lp = Prim(PrimitiveType.Quad, "Panel", labelRoot, false);
        lp.GetComponent<Renderer>().sharedMaterial = SpriteMat("Label Panel", new Color(0.16f, 0.13f, 0.32f, 0.9f));
        TextMeshPro lt = Text("Text", labelRoot, Vector3.zero, "water", 0.42f, Color.white, TextAlignmentOptions.Center, new Vector2(1.2f, 0.4f));
        lt.sortingOrder = 6; lp.GetComponent<Renderer>().sortingOrder = 5;
        var hl = new GameObject("Gaze Glow").AddComponent<Light>();
        hl.transform.SetParent(gm.transform, false);
        hl.type = LightType.Point; hl.color = new Color(1f, 0.95f, 0.7f); hl.range = 0.6f; hl.intensity = 2f; hl.shadows = LightShadows.None;
        var gaze = gm.AddComponent<LunaGazeHighlighter>();
        gaze.labelRoot = labelRoot; gaze.labelText = lt; gaze.labelPanel = lp.transform; gaze.glowLight = hl;

        // ---------- Luna's speech bubble (SPEAK)
        Transform bubble = new GameObject("Luna Bubble").transform;
        bubble.SetParent(gm.transform, false);
        GameObject bp = Prim(PrimitiveType.Quad, "Panel", bubble, false);
        bp.GetComponent<Renderer>().sharedMaterial = SpriteMat("Bubble Panel", new Color(1f, 0.98f, 0.94f, 0.95f));
        bp.GetComponent<Renderer>().sortingOrder = 7;
        TextMeshPro bt = Text("Text", bubble, Vector3.zero, "Hi!", 0.4f, new Color(0.22f, 0.16f, 0.4f), TextAlignmentOptions.Center, new Vector2(0.9f, 0.5f));
        bt.sortingOrder = 8;
        GameObject mini = Prim(PrimitiveType.Sphere, "Mini Luna", bubble, false);
        mini.transform.localScale = Vector3.one * 0.07f;
        mini.GetComponent<Renderer>().sharedMaterial = MoonMat();
        GameObject voiceGO = new GameObject("Luna Voice");
        voiceGO.transform.SetParent(gm.transform, false);
        var vsrc = voiceGO.AddComponent<AudioSource>(); vsrc.playOnAwake = false; vsrc.spatialBlend = 0f;
        var voice = voiceGO.AddComponent<LunaVoice>();
        voice.source = vsrc;
        AudioClip musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/music_row_your_boat.ogg");
        if (musicClip)
        {
            GameObject musicGO = new GameObject("Background Music");
            musicGO.transform.SetParent(gm.transform, false);
            var ms = musicGO.AddComponent<AudioSource>();
            ms.clip = musicClip; ms.loop = true; ms.playOnAwake = true; ms.volume = voice.musicVolume; ms.spatialBlend = 0f; ms.priority = 200;
            voice.music = ms;
        }

        var speech = gm.AddComponent<LunaSpeech>();
        speech.bubble = bubble; speech.text = bt; speech.panel = bp.transform; speech.miniLuna = mini.transform;
        speech.introLines = new[]
        {
            Line("intro1", "intro1", "Hi! I'm Luna, the moon.\nWelcome to my magic kitchen!", "Hei! Minä olen Luna, kuu.\nTervetuloa taikakeittiööni!", "안녕! 나는 달님 루나야.\n내 마법 부엌에 온 걸 환영해!"),
            Line("intro2", "intro2", "Look at something\nto see its name.", "Katso jotain,\nniin näet sen nimen.", "무언가를 바라보면\n이름을 볼 수 있어."),
            Line("intro3", "intro3", "Press the button\nto pick it up.", "Paina nappia,\nniin otat sen mukaasi.", "버튼을 누르면\n집을 수 있어."),
            Line("intro4", "intro4", "Look at the fire and press again...\nwhat will happen?", "Katso tulta ja paina uudestaan...\nmitä tapahtuu?", "불을 보고 다시 눌러 봐...\n무슨 일이 생길까?"),
            Line("intro5", "intro5", "Look at the floor and\npress the button to move.", "Katso lattiaa ja\npaina nappia, niin liikut.", "바닥을 보고\n버튼을 누르면 이동해."),
        };
        speech.mixLines = new[]
        {
            Line("cloud", "mix_cloud", "Magic mix! Cloud!\nCan you say \"cloud\"?", "Taikasekoitus! Pilvi!\nOsaatko sanoa \"pilvi\"?", "마법 섞기! 구름!\n\"구름\" 말해 볼래?"),
            Line("pie", "mix_pie", "Magic mix! Pie!\nCan you say \"pie\"?", "Taikasekoitus! Piirakka!\nOsaatko sanoa \"piirakka\"?", "마법 섞기! 파이!\n\"파이\" 말해 볼래?"),
            Line("fried egg", "mix_fried_egg", "Magic mix! Fried egg!\nCan you say \"fried egg\"?", "Taikasekoitus! Paistettu muna!\nOsaatko sanoa \"paistettu muna\"?", "마법 섞기! 달걀프라이!\n\"달걀프라이\" 말해 볼래?"),
            Line("tree", "mix_tree", "Magic mix! A little tree!\nCan you say \"tree\"?", "Taikasekoitus! Pieni puu!\nOsaatko sanoa \"puu\"?", "마법 섞기! 작은 나무!\n\"나무\" 말해 볼래?"),
            Line("chick", "mix_chick", "Magic mix! A little chick!\nCan you say \"chick\"?", "Taikasekoitus! Pieni tipu!\nOsaatko sanoa \"tipu\"?", "마법 섞기! 귀여운 병아리!\n\"병아리\" 말해 볼래?"),
            Line("rainbow", "mix_rainbow", "Magic mix! Look out the window,\na rainbow! Can you say \"rainbow\"?", "Taikasekoitus! Katso ikkunasta,\nsateenkaari! Osaatko sanoa \"sateenkaari\"?", "마법 섞기! 창밖을 봐, 무지개야!\n\"무지개\" 말해 볼래?"),
            Line("bunny", "mix_bunny", "Magic mix! A fluffy bunny!\nCan you say \"bunny\"?", "Taikasekoitus! Pörröinen pupu!\nOsaatko sanoa \"pupu\"?", "마법 섞기! 폭신한 토끼!\n\"토끼\" 말해 볼래?"),
            Line("snowman", "mix_snowman", "Magic mix! A snowman!\nCan you say \"snowman\"?", "Taikasekoitus! Lumiukko!\nOsaatko sanoa \"lumiukko\"?", "마법 섞기! 눈사람!\n\"눈사람\" 말해 볼래?"),
            Line("fish", "mix_fish", "Magic mix! A little fish!\nCan you say \"fish\"?", "Taikasekoitus! Pieni kala!\nOsaatko sanoa \"kala\"?", "마법 섞기! 작은 물고기!\n\"물고기\" 말해 볼래?"),
            Line("boat", "mix_boat", "Magic mix! A boat!\nCan you say \"boat\"?", "Taikasekoitus! Vene!\nOsaatko sanoa \"vene\"?", "마법 섞기! 배!\n\"배\" 말해 볼래?"),
            Line("monkey", "mix_monkey", "Magic mix! A monkey!\nCan you say \"monkey\"?", "Taikasekoitus! Apina!\nOsaatko sanoa \"apina\"?", "마법 섞기! 원숭이!\n\"원숭이\" 말해 볼래?"),
            Line("bee", "mix_bee", "Magic mix! A buzzy bee!\nCan you say \"bee\"?", "Taikasekoitus! Mehiläinen!\nOsaatko sanoa \"mehiläinen\"?", "마법 섞기! 윙윙 꿀벌!\n\"벌\" 말해 볼래?"),
            Line("ice cream", "mix_ice_cream", "Magic mix! Ice cream!\nCan you say \"ice cream\"?", "Taikasekoitus! Jäätelö!\nOsaatko sanoa \"jäätelö\"?", "마법 섞기! 아이스크림!\n\"아이스크림\" 말해 볼래?"),
            Line("cake", "mix_cake", "Magic mix! A birthday cake!\nCan you say \"cake\"?", "Taikasekoitus! Synttärikakku!\nOsaatko sanoa \"kakku\"?", "마법 섞기! 생일 케이크!\n\"케이크\" 말해 볼래?"),
            Line("little moon", "mix_little_moon", "Magic mix! A little moon,\njust like me! Can you say \"moon\"?", "Taikasekoitus! Pieni kuu,\naivan kuin minä! Osaatko sanoa \"kuu\"?", "마법 섞기! 나처럼 작은 달이야!\n\"달\" 말해 볼래?"),
            Line("cow", "mix_cow", "Magic mix! A cow! Moo!\nCan you say \"cow\"?", "Taikasekoitus! Lehmä! Ammuu!\nOsaatko sanoa \"lehmä\"?", "마법 섞기! 소야! 음매!\n\"소\" 말해 볼래?"),
        };
        speech.hints = new[]
        {
            Line("hint1", "hint1", "Hello, friend! Mix two things\non the fire to make magic!", "Hei, ystävä! Sekoita kaksi asiaa\ntulella, niin syntyy taikaa!", "안녕, 친구! 불 위에서 두 가지를\n섞으면 마법이 일어나!"),
            Line("hint2", "hint2", "Can you make a pie?\nTry the apple!", "Osaatko tehdä piirakan?\nKokeile omenaa!", "파이를 만들 수 있을까?\n사과를 써 봐!"),
            Line("hint3", "hint3", "What happens to the egg\non the fire?", "Mitä munalle tapahtuu\ntulella?", "달걀을 불에 올리면\n어떻게 될까?"),
            Line("hint4", "hint4", "What happens if you give\nthe apple some water?", "Mitä tapahtuu, jos annat\nomenalle vettä?", "사과에 물을 주면\n어떻게 될까?"),
            Line("hint5", "hint5", "Can the lamp keep\nan egg warm?", "Voiko lamppu\nlämmittää munaa?", "램프가 달걀을\n따뜻하게 해 줄 수 있을까?"),
            Line("hint6", "hint6", "Have you tried the cloud\nand the lamp?", "Oletko kokeillut pilveä\nja lamppua?", "구름이랑 램프를\n같이 써 봤어?"),
            Line("hint7", "hint7", "Shine the lamp on a carrot.\nWho will hop out?", "Näytä lamppua porkkanalle.\nKuka hyppää esiin?", "당근에 램프를 비춰 봐.\n누가 깡충 나올까?"),
            Line("hint8", "hint8", "What can float on water?\nTry the banana!", "Mikä voi kellua vedessä?\nKokeile banaania!", "물 위에 뜨는 건 뭘까?\n바나나를 써 봐!"),
            Line("hint9", "hint9", "Bees love flowers.\nWhat else do bees love?", "Mehiläiset rakastavat kukkia.\nMitä muuta ne rakastavat?", "벌은 꽃을 좋아해.\n또 뭘 좋아할까?"),
            Line("hint10", "hint10", "Milk and a strawberry...\nis it someone's birthday?", "Maitoa ja mansikka...\nonko jollakulla synttärit?", "우유랑 딸기...\n누구 생일일까?"),
            Line("hint11", "hint11", "A cold cloud and some milk\ncan make something sweet!", "Kylmä pilvi ja maito\ntekevät jotain makeaa!", "차가운 구름이랑 우유로\n달콤한 걸 만들 수 있어!"),
            Line("hint12", "hint12", "Some say the moon is made of cheese...\ntry the cheese and the lamp!", "Jotkut sanovat, että kuu on juustoa...\nkokeile juustoa ja lamppua!", "달이 치즈로 만들어졌대...\n치즈랑 램프를 써 봐!"),
            Line("hint13", "hint13", "Put a carrot on a cloud.\nWho will appear?", "Laita porkkana pilveen.\nKuka ilmestyy?", "구름에 당근을 넣어 봐.\n누가 나타날까?"),
            Line("hint14", "hint14", "What happens if an egg\ngoes for a swim?", "Mitä tapahtuu, jos muna\nmenee uimaan?", "달걀이 수영하면\n어떻게 될까?"),
            Line("hint15", "hint15", "Who loves bananas\nand climbs trees?", "Kuka rakastaa banaaneja\nja kiipeilee puissa?", "바나나를 좋아하고\n나무를 타는 건 누구일까?"),
            Line("hint16", "hint16", "Milk and a flower...\nwho says moo?", "Maitoa ja kukka...\nkuka sanoo ammuu?", "우유랑 꽃...\n음매 하는 건 누구?"),
        };
        speech.languageLine = Line("lang", "lang", "Now I speak English!", "Nyt puhun suomea!", "이제 한국어로 말할게!");

        BuildLanguageButton(env);
        BuildCreditPlaque(env);

        // ---------- teleport floor (TELEPORT)
        GameObject ring = Prim(PrimitiveType.Cylinder, "Teleport Ring", gm.transform, false);
        ring.transform.localScale = new Vector3(0.45f, 0.004f, 0.45f);
        ring.GetComponent<Renderer>().sharedMaterial = SpriteMat("Teleport Ring", new Color(0.35f, 0.85f, 0.8f, 0.75f));
        GameObject dot = Prim(PrimitiveType.Cylinder, "Dot", ring.transform, false);
        dot.transform.localScale = new Vector3(0.3f, 1.5f, 0.3f);
        dot.GetComponent<Renderer>().sharedMaterial = SpriteMat("Teleport Dot", new Color(1f, 1f, 1f, 0.9f));
        var tp = floor.AddComponent<LunaTeleportFloor>();
        tp.interactModeOverride = InteractMode.Press;
        tp.playerRig = rig; tp.marker = ring.transform; tp.fadeQuad = fadeR;
        tp.minXZ = new Vector2(MinX + 0.4f, MinZ + 0.4f);
        tp.maxXZ = new Vector2(MaxX - 0.4f, counterFrontZ - 0.45f);

        // ---------- save + build settings
        Selection.activeGameObject = rig.gameObject;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        ApplyCalibrationPlayerSettings();
        // Emilia's auto-calibration: ruler scenes 0 (x-dpi) and 1 (y-dpi) must come before the VR scene.
        var scenes = new List<EditorBuildSettingsScene>();
        foreach (var r in RulerScenes)
            if (File.Exists(Path.GetFullPath(r))) scenes.Add(new EditorBuildSettingsScene(r, true));
            else Debug.LogWarning("[Luna] Calibration ruler scene not found (is the DPI Calibration plugin installed?): " + r);
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path != ScenePath && System.Array.IndexOf(RulerScenes, s.path) < 0) scenes.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("[Luna] Kitchen scene built: " + ScenePath + "  (Play: right-mouse = look, left click = Cardboard button)");
    }

    // Faucet = sink-mesh vertices more than 3 cm above the counter top. Spout tip = the front-most (towards the
    // player, -Z) faucet vertices; the water starts just under them.
    static void FindFaucet(GameObject sinkGo, float counterTop, out Bounds faucet, out Vector3 spout)
    {
        var pts = new List<Vector3>();
        foreach (var mf in sinkGo.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices)
            {
                Vector3 w = m.MultiplyPoint3x4(v);
                if (w.y > counterTop + 0.03f) pts.Add(w);
            }
        }
        if (pts.Count == 0)
        {
            Bounds sb = BoundsOf(sinkGo);
            Debug.LogWarning("[Luna] No faucet vertices found above the counter; using the sink's back centre.");
            faucet = new Bounds(new Vector3(sb.center.x, counterTop + 0.12f, sb.max.z - 0.1f), new Vector3(0.1f, 0.2f, 0.1f));
            spout = new Vector3(sb.center.x, counterTop + 0.2f, sb.max.z - 0.15f);
            return;
        }
        faucet = new Bounds(pts[0], Vector3.zero);
        foreach (var p in pts) faucet.Encapsulate(p);
        float frontZ = faucet.min.z;
        Vector3 sum = Vector3.zero; int n = 0; float lowY = float.MaxValue;
        foreach (var p in pts)
            if (p.z < frontZ + 0.02f) { sum += p; n++; lowY = Mathf.Min(lowY, p.y); }
        Vector3 c = sum / Mathf.Max(1, n);
        spout = new Vector3(c.x, lowY, frontZ + 0.012f);
        var sbx = BoundsOf(sinkGo); var sbld = new System.Text.StringBuilder();
        sbld.AppendLine("counterTop " + counterTop + " sinkBounds " + sbx.min.ToString("F3") + " - " + sbx.max.ToString("F3"));
        sbld.AppendLine("faucet " + faucet.min.ToString("F3") + " - " + faucet.max.ToString("F3") + " pts " + pts.Count + " spout " + spout.ToString("F3"));
        foreach (var mf in sinkGo.GetComponentsInChildren<MeshFilter>()) sbld.AppendLine("mesh " + mf.name + " " + (mf.sharedMesh ? mf.sharedMesh.name + " v" + mf.sharedMesh.vertexCount + " sub" + mf.sharedMesh.subMeshCount : "null") + " lossy " + mf.transform.lossyScale.ToString("F3"));
        var ys = new System.Collections.Generic.SortedDictionary<int,int>();
        foreach (var mf in sinkGo.GetComponentsInChildren<MeshFilter>()) { var m = mf.transform.localToWorldMatrix; foreach (var v in mf.sharedMesh.vertices) { var w = m.MultiplyPoint3x4(v); int k = Mathf.RoundToInt(w.y * 100); ys[k] = ys.ContainsKey(k) ? ys[k] + 1 : 1; } }
        foreach (var kv in ys) sbld.Append(kv.Key + ":" + kv.Value + " ");
        File.WriteAllText("LunaCaptures/faucet.txt", sbld.ToString());
    }

    // Settings required by the DPI Calibration plugin (Emilia's auto-calibration).
    static void ApplyCalibrationPlayerSettings()
    {
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeRight;
        // XR must NOT auto-start at launch: the ruler scenes are 2D, and LunaXRBoot starts Cardboard in the kitchen.
        var xrAndroid = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        if (xrAndroid != null && xrAndroid.InitManagerOnStart) { xrAndroid.InitManagerOnStart = false; EditorUtility.SetDirty(xrAndroid); }
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
    }

    [MenuItem("Luna/Build Android APK (Kitchen)", priority = 20)]
    public static void BuildApk()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { Debug.LogError("[Luna] Build the kitchen scene first."); return; }
        ApplyCalibrationPlayerSettings();
        var apkScenes = new List<string>();
        foreach (var r in RulerScenes) if (File.Exists(Path.GetFullPath(r))) apkScenes.Add(r);
        if (apkScenes.Count < 2) Debug.LogWarning("[Luna] Building WITHOUT the calibration ruler scenes.");
        apkScenes.Add(ScenePath);
        var opts = new BuildPlayerOptions { scenes = apkScenes.ToArray(), locationPathName = ApkName, target = BuildTarget.Android, options = BuildOptions.None };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[Luna] APK build " + report.summary.result + " -> " + Path.GetFullPath(ApkName) + "  (" + report.summary.totalErrors + " errors)");
    }

    [MenuItem("Luna/Debug/Run Self-Test", priority = 40)]
    public static void RunSelfTest()
    {
        if (EditorApplication.isPlaying) return;
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { Debug.LogError("[Luna] Build the kitchen scene first."); return; }
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        SessionState.SetBool(LunaSelfTest.Flag, true);
        EditorApplication.isPlaying = true;
    }

    // ---------------------------------------------------------------- pieces
    static void BuildRecipeBoard(Transform parent, string name, Vector3 center, Quaternion rot, string titleText, LunaRecipeBoard.Row[] rows)
    {
        Transform board = new GameObject(name).transform;
        board.SetParent(parent, false);
        board.position = center;
        board.rotation = rot;
        float w = 1.3f, h = 0.245f + rows.Length * 0.145f;
        GameObject frame = Prim(PrimitiveType.Cube, "Frame", board, false);
        frame.transform.localPosition = new Vector3(0f, 0f, 0.005f); frame.transform.localScale = new Vector3(w + 0.07f, h + 0.07f, 0.02f);
        frame.GetComponent<Renderer>().sharedMaterial = Mat("Shelf Wood", new Color(0.62f, 0.42f, 0.26f));
        GameObject face = Prim(PrimitiveType.Quad, "Chalkboard", board, false);
        face.transform.localPosition = new Vector3(0f, 0f, -0.007f); face.transform.localScale = new Vector3(w, h, 1f);
        face.GetComponent<Renderer>().sharedMaterial = Mat("Chalkboard", new Color(0.17f, 0.27f, 0.22f), unlit: true);
        TextMeshPro title = Text("Title", board, new Vector3(0f, h / 2f - 0.09f, -0.01f), titleText, 0.62f, new Color(1f, 0.95f, 0.8f), TextAlignmentOptions.Center, new Vector2(w, 0.2f));
        title.sortingOrder = 2;

        var comp = board.gameObject.AddComponent<LunaRecipeBoard>();
        comp.rows = new LunaRecipeBoard.Row[rows.Length];
        Material hi = SpriteMat("Board Found", new Color(0.45f, 0.85f, 0.55f, 0.35f));
        for (int i = 0; i < rows.Length; i++)
        {
            float y = h / 2f - 0.26f - i * 0.145f;
            GameObject band = Prim(PrimitiveType.Quad, "Found " + rows[i].result, board, false);
            band.transform.localPosition = new Vector3(0f, y, -0.009f); band.transform.localScale = new Vector3(w - 0.08f, 0.135f, 1f);
            var br = band.GetComponent<Renderer>(); br.sharedMaterial = hi; br.sortingOrder = 1;
            TextMeshPro t = Text("Row " + rows[i].result, board, new Vector3(0f, y, -0.012f), rows[i].hiddenText, 0.4f, Color.white, TextAlignmentOptions.Center, new Vector2(w - 0.08f, 0.14f));
            t.sortingOrder = 3;
            rows[i].text = t; rows[i].highlight = br;
            comp.rows[i] = rows[i];
        }
    }

    static LunaRecipeBoard.Row Row(string result, string a, string b, string ka, string kb, string kr, string fa, string fb, string fr)
    {
        return new LunaRecipeBoard.Row
        {
            result = result,
            hiddenText = $"{a} + {b} = ?\n<size=62%>{ka} + {kb} = ?  ·  {fa} + {fb} = ?</size>",
            revealedText = $"{a} + {b} = {result}!\n<size=62%>{ka} + {kb} = {kr}  ·  {fa} + {fb} = {fr}</size>",
        };
    }

    static void SetRecipe(SerializedProperty p, string a, string b, GameObject result, string word, string keep, Transform spawn)
    {
        p.FindPropertyRelative("resultSpawnPoint").objectReferenceValue = spawn;
        p.FindPropertyRelative("ingredientA").stringValue = a;
        p.FindPropertyRelative("ingredientB").stringValue = b;
        p.FindPropertyRelative("resultObject").objectReferenceValue = result;
        p.FindPropertyRelative("resultWordName").stringValue = word;
        p.FindPropertyRelative("keepIngredients").stringValue = keep;
    }

    // A grabbable ingredient that comes back after it is used in a combo.
    static GameObject Ingredient(Transform parent, string name, string modelPath, float size, Fit fit, Vector3 pos, string en, string ko, string fi)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Transform m = new GameObject("Model").transform; m.SetParent(go.transform, false);
        Model(modelPath, name, m, size, fit, 0f);
        BoxFromBounds(go);
        var bc = go.GetComponent<BoxCollider>();   // small foods get a slightly bigger look-at box
        bc.size = Vector3.Max(bc.size, new Vector3(0.09f, 0.09f, 0.09f) / Mathf.Max(0.0001f, go.transform.lossyScale.x));
        WordItem(go, en, en, ko, fi).respawnWhenUsed = true;
        return go;
    }

    // Cube-pet animals: hop around, stay upright, face the player when they appear and when picked up.
    static GameObject Pet(GameObject go)
    {
        go.AddComponent<LunaHop>();
        go.GetComponent<GrabbableWord>().heldYawOffset = 180f;
        go.GetComponent<Rigidbody>().constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        return go;
    }

    // Things that hover instead of falling (bee, little moon).
    static GameObject Floaty(GameObject go)
    {
        var hop = go.GetComponent<LunaHop>(); if (hop) Object.DestroyImmediate(hop);
        var rb = go.GetComponent<Rigidbody>(); rb.useGravity = false; rb.linearDamping = 4f; rb.angularDamping = 4f;
        go.AddComponent<LunaFloatUp>();
        return go;
    }

    static GameObject ResultItem(Transform parent, string name, string modelPath, float size, Fit fit, string en, string ko, string fi, Vector3 pos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos + Vector3.up * 0.25f;
        Transform m = new GameObject("Model").transform; m.SetParent(go.transform, false);
        Model(modelPath, name, m, size, fit, 0f);
        BoxFromBounds(go);
        WordItem(go, en, en, ko, fi);
        go.SetActive(false);
        return go;
    }

    // A big colourful rainbow outside the window (the SkyModels rainbow has no colours): six bands + a cloud at each end.
    static GameObject RainbowResult(Transform parent, Vector3 pos)
    {
        GameObject go = new GameObject("Rainbow");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Transform m = new GameObject("Model").transform; m.SetParent(go.transform, false);
        Color[] cols =
        {
            new Color(0.95f, 0.3f, 0.3f), new Color(1f, 0.62f, 0.25f), new Color(1f, 0.9f, 0.35f),
            new Color(0.45f, 0.82f, 0.45f), new Color(0.4f, 0.65f, 1f), new Color(0.65f, 0.45f, 0.9f),
        };
        float outer = 2.1f, band = 0.17f;
        for (int i = 0; i < cols.Length; i++)
        {
            float ro = outer - i * band, ri = ro - band;
            GameObject b = new GameObject("Band " + i);
            b.transform.SetParent(m, false);
            b.AddComponent<MeshFilter>().sharedMesh = ArcMesh("Rainbow Band " + i, ri, ro);
            b.AddComponent<MeshRenderer>().sharedMaterial = SpriteMat("Rainbow " + i, cols[i]);
        }
        foreach (float sx in new[] { -1f, 1f })
        {
            Transform c = new GameObject("Cloud End").transform;
            c.SetParent(m, false);
            c.position = go.transform.position + new Vector3(sx * (outer - band * 3f), -0.02f, 0f);
            GameObject cm = Model(CloudModel, "Cloud", c, 1.1f, Fit.Max, 0f);
            foreach (var rr in cm.GetComponentsInChildren<Renderer>()) rr.sharedMaterial = Mat("Cloud White", new Color(0.97f, 0.97f, 1f), unlit: true);
        }
        m.localRotation = Quaternion.Euler(0f, 90f, 0f); // arc faces the window
        BoxFromBounds(go);
        GrabbableWord w = WordItem(go, "rainbow", "rainbow", "무지개", "sateenkaari", physics: false);
        w.canGrab = false; // too big to carry: look at it through the window
        var up = go.AddComponent<LunaFloatUp>(); up.rise = 0.7f; up.riseTime = 2.5f;
        go.SetActive(false);
        return go;
    }

    static Mesh ArcMesh(string name, float ri, float ro)
    {
        EnsureFolder(GenDir + "/Meshes");
        string p = GenDir + "/Meshes/" + name + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(p);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();
        const int seg = 32;
        var v = new Vector3[(seg + 1) * 2];
        var tris = new int[seg * 6];
        for (int i = 0; i <= seg; i++)
        {
            float a = Mathf.PI * i / seg;
            Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            v[i * 2] = d * ri; v[i * 2 + 1] = d * ro;
        }
        for (int i = 0; i < seg; i++)
        {
            int b = i * 2;
            tris[i * 6] = b; tris[i * 6 + 1] = b + 1; tris[i * 6 + 2] = b + 2;
            tris[i * 6 + 3] = b + 1; tris[i * 6 + 4] = b + 3; tris[i * 6 + 5] = b + 2;
        }
        mesh.Clear(); mesh.vertices = v; mesh.triangles = tris; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, p); else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static GrabbableWord WordItem(GameObject go, string id, string en, string ko, string fi, bool physics = true)
    {
        if (physics)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.3f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }
        var w = go.AddComponent<GrabbableWord>();
        w.wordId = id;
        w.interactModeOverride = InteractMode.Press; // button to pick up / drop
        w.placeTargetTag = "";
        Word(go, en, ko, fi);
        return w;
    }

    static void Word(GameObject go, string en, string ko, string fi, string audioKey = null)
    {
        var lw = go.AddComponent<LunaWord>();
        lw.english = en; lw.korean = ko; lw.finnish = fi;
        string key = "word_" + (audioKey ?? en).ToLower().Replace(' ', '_');
        lw.voiceEn = Clip("en", key);
        lw.voiceFi = Clip("fi", key);
        lw.voiceKo = Clip("ko", key);
    }

    static AudioClip Clip(string lang, string name)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/" + lang + "/" + name + ".wav");
    }

    static LunaLine Line(string key, string audio, string en, string fi, string ko)
    {
        return new LunaLine { key = key, en = en, fi = fi, ko = ko, clipEn = Clip("en", "line_" + audio), clipFi = Clip("fi", "line_" + audio), clipKo = Clip("ko", "line_" + audio) };
    }

    // University of Oulu logo (blue) + credits, on the wall behind the start position.
    static void BuildCreditPlaque(Transform parent)
    {
        Transform root = new GameObject("Credit Plaque").transform;
        root.SetParent(parent, false);
        root.position = new Vector3(0f, 1.5f, MinZ + 0.012f);
        root.rotation = Quaternion.Euler(0f, 180f, 0f); // faces into the room (+Z)
        Color blue = new Color(0f, 92f / 255f, 188f / 255f);
        float w = 0.9f, h = 1.05f;

        GameObject frame = Prim(PrimitiveType.Cube, "Frame", root, false);
        frame.transform.localPosition = new Vector3(0f, 0f, 0.004f); frame.transform.localScale = new Vector3(w + 0.06f, h + 0.06f, 0.012f);
        frame.GetComponent<Renderer>().sharedMaterial = Mat("Shelf Wood", new Color(0.62f, 0.42f, 0.26f));
        GameObject panel = Prim(PrimitiveType.Quad, "Blue Panel", root, false);
        panel.transform.localPosition = new Vector3(0f, 0f, -0.004f); panel.transform.localScale = new Vector3(w, h, 1f);
        panel.GetComponent<Renderer>().sharedMaterial = Mat("Plaque Blue", blue, unlit: true);

        string texPath = Root + "/Textures/oulu_logo_blue.png";
        var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (imp != null && (imp.wrapMode != TextureWrapMode.Clamp || imp.alphaIsTransparency))
        {
            imp.wrapMode = TextureWrapMode.Clamp; imp.alphaIsTransparency = false; imp.SaveAndReimport();
        }
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        GameObject logo = Prim(PrimitiveType.Quad, "Logo", root, false);
        logo.transform.localPosition = new Vector3(0f, 0.18f, -0.006f);
        logo.transform.localScale = new Vector3(0.6f, tex ? 0.6f * tex.height / tex.width : 0.6f, 1f);
        string lp = MatDir + "/Plaque Logo.mat";
        var lm = AssetDatabase.LoadAssetAtPath<Material>(lp);
        if (lm == null) { lm = new Material(Shader.Find("Unlit/Texture")); AssetDatabase.CreateAsset(lm, lp); }
        lm.mainTexture = tex; EditorUtility.SetDirty(lm);
        logo.GetComponent<Renderer>().sharedMaterial = lm;

        TextMeshPro t = Text("Credits", root, new Vector3(0f, -0.33f, -0.008f),
            "Made for\n<b>VR Systems and Humans</b>\n2026 · Jack Jeon", 0.42f, Color.white, TextAlignmentOptions.Center, new Vector2(w - 0.06f, 0.32f));
        t.sortingOrder = 2;
    }

    static void BuildLanguageButton(Transform parent)
    {
        Transform root = new GameObject("Language Button").transform;
        root.SetParent(parent, false);
        root.position = new Vector3(MinX + 0.01f, 1.35f, 1.3f);
        root.rotation = Quaternion.Euler(0f, -90f, 0f); // faces into the room (+X)

        GameObject plate = Prim(PrimitiveType.Cube, "Plate", root, false);
        plate.transform.localPosition = new Vector3(0f, 0.03f, 0f); plate.transform.localScale = new Vector3(1.0f, 0.46f, 0.02f);
        plate.GetComponent<Renderer>().sharedMaterial = Mat("Button Plate", new Color(0.62f, 0.42f, 0.26f));
        TextMeshPro title = Text("Title", root, new Vector3(0f, 0.19f, -0.015f), "Language · Kieli · 언어", 0.32f, new Color(1f, 0.96f, 0.86f), TextAlignmentOptions.Center, new Vector2(0.95f, 0.1f));
        title.sortingOrder = 3;

        var panel = root.gameObject.AddComponent<LunaLanguageButton>();
        var langs = new[] { LunaVoice.Lang.English, LunaVoice.Lang.Finnish, LunaVoice.Lang.Korean };
        var names = new[] { "English", "Suomi", "한국어" };
        panel.options = new LunaLanguageOption[3];
        for (int i = 0; i < 3; i++)
        {
            Transform opt = new GameObject("Option " + names[i]).transform;
            opt.SetParent(root, false);
            opt.localPosition = new Vector3(-0.31f + 0.31f * i, -0.03f, -0.02f);
            var col = opt.gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(0.28f, 0.26f, 0.05f);
            GameObject cap = Prim(PrimitiveType.Cube, "Cap", opt, false);
            cap.transform.localScale = new Vector3(0.28f, 0.24f, 0.03f);
            cap.GetComponent<Renderer>().sharedMaterial = Mat("Button Cap", new Color(0.2f, 0.17f, 0.42f));
            TextMeshPro t = Text("Label", opt, new Vector3(0f, 0f, -0.02f), names[i], 0.4f, Color.white, TextAlignmentOptions.Center, new Vector2(0.27f, 0.12f));
            t.sortingOrder = 3;
            var o = opt.gameObject.AddComponent<LunaLanguageOption>();
            o.interactModeOverride = InteractMode.Press;
            o.lang = langs[i]; o.label = t; o.panel = panel;
            panel.options[i] = o;
        }
    }

    static Transform Furniture(string model, string name, Transform parent, float height, ref float cursor)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = Vector3.zero;
        Model(Furn + model + ".fbx", "Model", t, height, Fit.Height, BackWallYaw);
        Bounds b = BoundsOf(t.gameObject);
        t.position = new Vector3(cursor + b.extents.x - b.center.x, 0f, MaxZ - 0.02f - b.max.z);
        cursor += b.size.x;
        BoxFromBounds(t.gameObject);
        return t;
    }

    static GameObject Model(string path, string name, Transform parent, float size, Fit fit, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        GameObject go;
        if (prefab != null) go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        else
        {
            Debug.LogWarning("[Luna] Missing model " + path + " - using a box instead.");
            go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one;
        foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        Bounds b = BoundsOf(go);
        float cur = fit == Fit.Height ? b.size.y : fit == Fit.Width ? b.size.x : Mathf.Max(b.size.x, b.size.z);
        if (cur > 1e-4f) go.transform.localScale = Vector3.one * (size / cur);
        b = BoundsOf(go);
        go.transform.position += parent.position - new Vector3(b.center.x, b.min.y, b.center.z);
        return go;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void BoxFromBounds(GameObject go)
    {
        Bounds b = BoundsOf(go);
        var bc = go.AddComponent<BoxCollider>();
        bc.center = go.transform.InverseTransformPoint(b.center);
        Vector3 s = go.transform.lossyScale;
        bc.size = new Vector3(Mathf.Max(0.03f, b.size.x) / s.x, Mathf.Max(0.03f, b.size.y) / s.y, Mathf.Max(0.03f, b.size.z) / s.z);
    }

    static Material GlassMat()
    {
        Material m = Mat("Glass Clear", new Color(0.85f, 0.94f, 1f, 0.28f), unlit: false, gloss: 0.9f);
        m.SetFloat("_Mode", 2f);                                   // Standard shader "Fade"
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON"); m.EnableKeyword("_ALPHABLEND_ON"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    // A tapered water "slug" that follows the glass wall: radius at each height = outer radius of the glass mesh there * inset.
    static Mesh LiquidMeshFor(GameObject glass, float bottomFrac, float topFrac, float inset)
    {
        var pts = new List<Vector3>();
        foreach (var mf in glass.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) pts.Add(m.MultiplyPoint3x4(v));
        }
        Bounds b = BoundsOf(glass);
        Vector3 c = b.center;
        System.Func<float, float> radiusAt = y =>
        {
            float band = b.size.y * 0.06f, r = 0f;
            foreach (var p in pts) if (Mathf.Abs(p.y - y) < band) r = Mathf.Max(r, new Vector2(p.x - c.x, p.z - c.z).magnitude);
            return r > 0f ? r : Mathf.Min(b.extents.x, b.extents.z);
        };
        float yb = b.min.y + b.size.y * bottomFrac, yt = b.min.y + b.size.y * topFrac;
        const int seg = 28, rings = 4;
        var verts = new List<Vector3>(); var tris = new List<int>();
        Transform parent = glass.transform.parent;                  // mesh lives in the Model transform's space
        for (int k = 0; k <= rings; k++)
        {
            float y = Mathf.Lerp(yb, yt, k / (float)rings);
            float r = radiusAt(y) * inset;
            for (int i = 0; i <= seg; i++)
            {
                float a = 2f * Mathf.PI * i / seg;
                verts.Add(parent.InverseTransformPoint(new Vector3(c.x + Mathf.Cos(a) * r, y, c.z + Mathf.Sin(a) * r)));
            }
        }
        for (int k = 0; k < rings; k++)
            for (int i = 0; i < seg; i++)
            {
                int a0 = k * (seg + 1) + i, a1 = a0 + 1, b0 = a0 + seg + 1, b1 = b0 + 1;
                tris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
            }
        foreach (int k in new[] { 0, rings })                       // bottom and top caps
        {
            int centre = verts.Count;
            float y = k == 0 ? yb : yt;
            verts.Add(parent.InverseTransformPoint(new Vector3(c.x, y, c.z)));
            for (int i = 0; i < seg; i++)
            {
                int a0 = k * (seg + 1) + i, a1 = a0 + 1;
                if (k == 0) tris.AddRange(new[] { centre, a0, a1 }); else tris.AddRange(new[] { centre, a1, a0 });
            }
        }
        EnsureFolder(GenDir + "/Meshes");
        string mp = GenDir + "/Meshes/Water Liquid.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
        bool isNew = mesh == null; if (isNew) mesh = new Mesh();
        mesh.Clear(); mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, mp); else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Material MoonMat()
    {
        Material m = Mat("Luna Moon", new Color(1f, 0.87f, 0.33f), unlit: false, gloss: 0.05f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", new Color(0.88f, 0.74f, 0.24f));   // warm yellow glow, craters still shaded   // moonlight glow, craters still shaded
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
        return m;
    }

    // Eyes, cheeks and a smooth smile, projected onto the bumpy moon surface (Luna faces her local +Z).
    static void LunaFace(Transform luna, GameObject body, Material eyeMat, Material cheekMat)
    {
        var cols = new List<MeshCollider>();
        foreach (var mf in body.GetComponentsInChildren<MeshFilter>())
        { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc); }
        Physics.SyncTransforms();
        System.Func<Vector2, Vector3[]> hitAt = xy =>
        {
            Vector3 from = luna.TransformPoint(new Vector3(xy.x, xy.y, 1f));
            var ray = new Ray(from, -luna.forward);
            RaycastHit best = default; float bestD = float.MaxValue;
            foreach (var c in cols) if (c.Raycast(ray, out RaycastHit h, 2f) && h.distance < bestD) { best = h; bestD = h.distance; }
            if (bestD == float.MaxValue) return new[] { luna.TransformPoint(new Vector3(xy.x, xy.y, 0.3f)), luna.forward };
            return new[] { best.point, best.normal };
        };
        System.Action<string, Vector2, float, Material> dot = (name, xy, size, m) =>
        {
            var h = hitAt(xy);
            GameObject g = Prim(PrimitiveType.Sphere, name, luna, false);
            g.transform.position = h[0] + h[1] * (size * 0.12f);
            g.transform.rotation = Quaternion.LookRotation(h[1], luna.up);
            g.transform.localScale = new Vector3(size, size, size * 0.4f);
            g.GetComponent<Renderer>().sharedMaterial = m;
        };
        foreach (float sx in new[] { -1f, 1f })
        {
            dot("Eye", new Vector2(0.085f * sx, 0.07f), 0.06f, eyeMat);
            dot("Cheek", new Vector2(0.165f * sx, -0.025f), 0.08f, cheekMat);
        }
        // smile: a smooth curved band (U shape), double-sided, hugging the surface
        const int n = 24; float halfW = 0.0095f, lift = 0.006f;
        var verts = new List<Vector3>(); var tris = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float a = Mathf.Lerp(200f, 340f, i / (float)n) * Mathf.Deg2Rad;     // lower part of a circle
            Vector2 c = new Vector2(0f, -0.03f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.075f;
            Vector2 outward = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            foreach (float side in new[] { -1f, 1f })
            {
                var h = hitAt(c + outward * halfW * side);
                verts.Add(luna.InverseTransformPoint(h[0] + h[1] * lift));
            }
        }
        for (int i = 0; i < n; i++)
        {
            int b = i * 2;
            tris.AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });   // front
            tris.AddRange(new[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 });   // back
        }
        EnsureFolder(GenDir + "/Meshes");
        string mp = GenDir + "/Meshes/Luna Smile.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(mp);
        bool isNew = mesh == null; if (isNew) mesh = new Mesh();
        mesh.Clear(); mesh.SetVertices(verts); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(mesh, mp); else EditorUtility.SetDirty(mesh);
        var smile = new GameObject("Smile");
        smile.transform.SetParent(luna, false);
        smile.AddComponent<MeshFilter>().sharedMesh = mesh;
        smile.AddComponent<MeshRenderer>().sharedMaterial = eyeMat;
        foreach (var c in cols) Object.DestroyImmediate(c);
    }

    static void Face(Transform luna, string name, Vector3 local, float size, Material m)
    {
        GameObject g = Prim(PrimitiveType.Sphere, name, luna, false);
        g.transform.localPosition = local;
        g.transform.localScale = new Vector3(size, size, size * 0.5f);
        g.GetComponent<Renderer>().sharedMaterial = m;
    }

    static ParticleSystem MakeSparkle(GameObject go)
    {
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.startLifetime = 0.9f; main.startSpeed = 0.7f; main.startSize = 0.04f; main.gravityModifier = -0.05f;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.5f), new Color(0.75f, 0.9f, 1f));
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.12f;
        var pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Default-ParticleSystem.mat");
        return ps;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, bool collider)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        return g;
    }

    static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material m, bool collider = true)
    {
        GameObject g = Prim(PrimitiveType.Cube, name, parent, collider);
        g.transform.position = center;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    static TextMeshPro Text(string name, Transform parent, Vector3 localPos, string txt, float size, Color col, TextAlignmentOptions align, Vector2 rect)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var t = go.AddComponent<TextMeshPro>();
        if (font) t.font = font;
        t.richText = true;
        t.fontSize = size;
        t.color = col;
        t.alignment = align;
        t.rectTransform.sizeDelta = rect;
        t.text = txt;
        return t;
    }

    // ---------------------------------------------------------------- assets
    static Material Mat(string name, Color c, bool unlit = false, float gloss = 0.15f)
    {
        string p = MatDir + "/" + name + ".mat";
        Shader sh = Shader.Find(unlit ? "Unlit/Color" : "Standard");
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        else m.shader = sh;
        m.color = c;
        if (!unlit) m.SetFloat("_Glossiness", gloss);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material SpriteMat(string name, Color c)
    {
        string p = MatDir + "/" + name + ".mat";
        Shader sh = Shader.Find("Sprites/Default");
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
        else m.shader = sh;
        m.color = c;
        EditorUtility.SetDirty(m);
        return m;
    }

    static TMP_FontAsset GetOrCreateFont()
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (fa != null) return fa;
        var f = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (f == null) { Debug.LogWarning("[Luna] " + FontPath + " not found; Korean text will not show."); return TMP_Settings.defaultFontAsset; }
        fa = TMP_FontAsset.CreateFontAsset(f, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = "NotoSansKR SDF";
        AssetDatabase.CreateAsset(fa, FontAssetPath);
        if (fa.atlasTextures != null && fa.atlasTextures.Length > 0 && fa.atlasTextures[0] != null)
        {
            fa.atlasTextures[0].name = "NotoSansKR SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        }
        if (fa.material != null)
        {
            fa.material.name = "NotoSansKR SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
        }
        var chars = new System.Text.StringBuilder();
        for (char ch = (char)32; ch < (char)127; ch++) chars.Append(ch);
        chars.Append("·물불구름사과파이달걀프라이레시피");
        fa.TryAddCharacters(chars.ToString());
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
