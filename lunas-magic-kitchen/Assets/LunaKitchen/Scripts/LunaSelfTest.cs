using UnityEngine;
#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
#endif

// Editor-only automated walkthrough (menu: Luna > Debug > Run Self-Test).
// Plays the demo flow from the concept video with a simulated head and saves what the player sees
// to <project>/LunaCaptures/*.png plus results.txt. Does nothing in builds.
public class LunaSelfTest : MonoBehaviour
{
#if UNITY_EDITOR
    public const string Flag = "Luna.SelfTest";
    Camera cam;
    readonly StringBuilder log = new StringBuilder();
    string dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        SessionState.SetBool(Flag, false);
        new GameObject("Luna Self Test").AddComponent<LunaSelfTest>();
    }

    IEnumerator Start()
    {
        dir = Path.GetFullPath("LunaCaptures");
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(dir)) File.Delete(f);

        yield return Frames(30);
        cam = Camera.main;
        if (!cam) { Note("FAIL no main camera"); Finish(); yield break; }
        var sim = cam.GetComponent<LunaEditorHeadSim>();
        if (sim) sim.enabled = false;

        GameObject water = GameObject.Find("Water"), fire = GameObject.Find("Fire"), board = GameObject.Find("Recipe Board");
        GameObject luna = GameObject.Find("Luna");
        GameObject apple = FindInactive("Apple") ? FindInactive("Apple").gameObject : null;
        Transform cloud = FindInactive("Cloud");
        GrabbableWord waterWord = water ? water.GetComponent<GrabbableWord>() : null;

        CaptureFrom("00_overview", new Vector3(-2.2f, 2.45f, -1.8f), new Vector3(0.3f, 0.7f, 1.6f));
        Look(cam.transform.position + Vector3.forward);
        yield return Frames(5);
        Capture("01_start");

        // LOOK
        Look(water.transform.position);
        yield return Frames(15);
        Note("look at water -> selected = " + Sel());
        Capture("02_look_water");

        // GRAB (button)
        Tap();
        yield return Seconds(0.6f);
        Note("after press -> held = " + (GrabbableWord.CurrentlyHeld ? GrabbableWord.CurrentlyHeld.name : "none"));
        Capture("03_grabbed");

        // TELEPORT while carrying (button press = GlobalTriggerPress)
        Vector3 floorPt = new Vector3(fire.transform.position.x, 0f, fire.transform.position.z - 1.15f);
        Look(floorPt);
        yield return Frames(10);
        Capture("04_aim_floor");
        Vector3 before = cam.transform.position;
        Tap();
        yield return Seconds(0.8f);
        Note($"teleport: {before} -> {cam.transform.position}");
        Capture("05_teleported");

        // LOOK AT THE FIRE while carrying -> fire is highlighted
        Look(fire.transform.position + Vector3.up * 0.1f);
        yield return Seconds(1.0f);
        Note("snap target while carrying = " + (LunaHoldActions.SnapTarget ? LunaHoldActions.SnapTarget.name : "none"));
        Capture("06_carry_over_fire");

        // PRESS -> snaps above the fire and mixes
        Tap();
        yield return Seconds(2.5f);
        Note("after drop -> held = " + (GrabbableWord.CurrentlyHeld ? GrabbableWord.CurrentlyHeld.name : "none")
             + ", cloud active = " + (cloud && cloud.gameObject.activeInHierarchy));
        Capture("07_mix_result");

        // RECIPE BOARD
        if (board)
        {
            var rb = board.GetComponent<LunaRecipeBoard>();
            if (rb) foreach (var r in rb.rows) Note($"board row '{r.result}' found = {r.found}");
            Look(board.transform.position);
            yield return Seconds(1.2f);
            Capture("08_board");
        }

        // LUNA
        if (luna) { Look(luna.transform.position); yield return Frames(10); Capture("09_luna"); }
        if (apple)
        {
            Look(apple.transform.position);
            yield return Frames(15);
            Note("look at apple -> selected = " + Sel());
            Capture("10_apple");
            Tap();
            yield return Seconds(0.6f);
            Note("apple held = " + (GrabbableWord.CurrentlyHeld == apple.GetComponent<GrabbableWord>()));
            Look(fire.transform.position + Vector3.up * 0.1f);   // from far away, no walking
            yield return Seconds(0.8f);
            Tap();
            yield return Seconds(2.5f);
            Transform pie = FindInactive("Pie");
            Note($"pie active = {(pie && pie.gameObject.activeInHierarchy)}, pie at {(pie ? pie.position.ToString() : "-")}, water at {water.transform.position}");
            Note($"apple respawned = {apple.activeInHierarchy} at {apple.transform.position}");
            if (pie) { Look(pie.position); yield return Seconds(1.0f); Capture("11_pie_next_to_water"); }
        }

        // MAGIC COMBOS: egg + lamp = chick, cloud + lamp = rainbow
        Transform egg = FindInactive("Egg"), lamp = FindInactive("Lamp");
        if (egg && lamp)
        {
            yield return Combo(egg, lamp, "Chick", "15_chick");
            Transform chickT = FindInactive("Chick");
            if (chickT && chickT.gameObject.activeInHierarchy)
            {
                Look(chickT.position);
                yield return Frames(10);
                Tap();
                yield return Seconds(1.0f);
                Look(cam.transform.position + cam.transform.forward); // keep looking the same way
                Capture("19_holding_chick");
                Look(cam.transform.position + Vector3.down + cam.transform.forward * 0.3f);
                yield return Frames(5);
                if (GrabbableWord.CurrentlyHeld) GrabbableWord.CurrentlyHeld.Drop();
                yield return Seconds(0.5f);
            }
            if (cloud && cloud.gameObject.activeInHierarchy) yield return Combo(cloud, lamp, "Rainbow", "16_rainbow");
            yield return Seconds(2.5f);
            CaptureFrom("17_rainbow_outside", new Vector3(0.6f, 1.35f, 0.8f), new Vector3(6.4f, 1.3f, 1.0f));
        }

        // TAP: look + tilt -> water on
        Transform tapT = FindInactive("Tap");
        if (tapT)
        {
            var tapC = tapT.GetComponent<Collider>(); Look(tapC ? tapC.bounds.center : tapT.position);
            yield return Frames(10);
            Note("look at tap -> selected = " + Sel());
            yield return Tilt(tapC ? tapC.bounds.center : tapT.position);
            yield return Seconds(0.5f);
            Note("tap on = " + tapT.GetComponent<LunaTap>().IsOn);
            Capture("18_tap_on");
        }

        // 10 NEW COMBOS (programmatic mixes, same Combiner the game uses)
        var comb = FindFirstObjectByType<Combiner>();
        string[,] mixes = {
            {"water","fire","Cloud"}, {"cloud","carrot","Snowman"}, {"water","fire","Cloud"}, {"milk","cloud","Ice Cream"},
            {"apple","water","Potted Tree"}, {"banana","tree","Monkey"}, {"carrot","lamp","Bunny"}, {"egg","water","Fish"},
            {"banana","water","Boat"}, {"honey","flower","Bee"}, {"milk","strawberry","Cake"}, {"cheese","lamp","Little Moon"},
            {"milk","flower","Cow"} };
        int okCount = 0, newTotal = 0;
        for (int i = 0; i < mixes.GetLength(0); i++)
        {
            yield return Seconds(1.8f);   // combine cooldown + ingredient respawn
            GrabbableWord A = WordById(mixes[i, 0]), B = WordById(mixes[i, 1]);
            bool matched = comb && A && B && comb.TryCombine(A, B);
            yield return Seconds(0.4f);
            Transform r = FindInactive(mixes[i, 2]);
            bool active = r && r.gameObject.activeInHierarchy;
            if (mixes[i, 2] != "Cloud" && mixes[i, 2] != "Potted Tree") { newTotal++; if (matched && active) okCount++; }
            Note($"mix {mixes[i, 0]} + {mixes[i, 1]} -> {mixes[i, 2]}: matched={matched} active={active}" + (r ? " at " + r.position.ToString("F2") : ""));
        }
        Note($"new combos working: {okCount}/{newTotal}");
        yield return Seconds(1.5f);
        var pantryGo = GameObject.Find("Pantry Table"); Transform pantry = pantryGo ? pantryGo.transform : null;
        if (pantry) CaptureFrom("20_pantry_and_results", pantry.position + new Vector3(1.3f, 1.35f, -0.6f), pantry.position + new Vector3(0f, 0.8f, 0f));
        var board2Go = GameObject.Find("Recipe Board 2"); Transform board2 = board2Go ? board2Go.transform : null;
        if (board2) CaptureFrom("21_board2", board2.position + new Vector3(1.6f, -0.1f, 0f), board2.position);
        Transform counterView = FindInactive("Lamp");
        if (counterView) CaptureFrom("22_counter_results", counterView.position + new Vector3(-0.2f, 0.6f, -1.3f), counterView.position + new Vector3(-0.4f, 0f, 0f));

        // VOICES connected?
        int words = 0, en = 0, fiN = 0;
        foreach (var w in FindObjectsByType<LunaWord>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { words++; if (w.voiceEn) en++; if (w.voiceFi) fiN++; }
        int koN = 0;
        foreach (var w in FindObjectsByType<LunaWord>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (w.voiceKo) koN++;
        Note($"word voices: {en}/{words} English, {fiN}/{words} Finnish, {koN}/{words} Korean");
        if (LunaSpeech.Instance)
        {
            int lines = 0, lEn = 0, lFi = 0;
            foreach (var arr in new[] { LunaSpeech.Instance.introLines, LunaSpeech.Instance.mixLines, LunaSpeech.Instance.hints })
                if (arr != null) foreach (var l in arr) { lines++; if (l.clipEn) lEn++; if (l.clipFi) lFi++; }
            Note($"Luna line voices: {lEn}/{lines} English, {lFi}/{lines} Finnish");
        }

        // LANGUAGE BUTTON -> Finnish
        foreach (string opt in new[] { "Option Suomi", "Option 한국어" })
        {
            GameObject langBtn = GameObject.Find(opt);
            if (!langBtn) { Note("missing " + opt); continue; }
            Look(langBtn.transform.position);
            yield return Frames(10);
            Note("look at " + opt + " -> selected = " + Sel());
            Tap();
            yield return Seconds(0.8f);
            Note("language = " + LunaVoice.Current);
            Capture("12_language_" + LunaVoice.Current);
            Look(water.transform.position);
            yield return Seconds(0.8f);
            Capture("13_water_" + LunaVoice.Current);
        }

        // PRESS ON LUNA -> hint
        if (luna)
        {
            Look(luna.transform.position);
            yield return Frames(10);
            Note("look at Luna -> selected = " + Sel());
            Tap();
            yield return Seconds(0.8f);
            Capture("14_luna_hint");
        }

        Finish();
    }

    string Sel() => CameraInteract.selected ? CameraInteract.selected.name : "none";

    void Look(Vector3 target, float roll = 0f)
    {
        cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position, Vector3.up) * Quaternion.Euler(0f, 0f, roll);
    }

    IEnumerator Combo(Transform item, Transform partner, string resultName, string shot)
    {
        Look(item.position);
        yield return Frames(10);
        Tap();
        yield return Seconds(0.6f);
        Look(partner.position + Vector3.up * 0.05f);
        yield return Seconds(0.8f);
        Tap();
        yield return Seconds(2.5f);
        Transform r = FindInactive(resultName);
        Note($"{item.name} + {partner.name} -> {resultName} active = {(r && r.gameObject.activeInHierarchy)}");
        if (r) { Look(r.position); yield return Seconds(0.8f); Capture(shot); }
    }

    // Same as the Cardboard button (TriggerInteract) / left click in the editor.
    static void Tap()
    {
        if (CameraInteract.selected && CameraInteract.selected.interactModeOverride == InteractMode.Press)
            CameraInteract.selected.SendMessage("Interact");
        else
            LunaTeleportFloor.TeleportFromGaze();
    }

    IEnumerator Tilt(Vector3 target)
    {
        for (int i = 0; i <= 10; i++) { Look(target, 2.5f * i); yield return null; }
        yield return Frames(5);
        for (int i = 10; i >= 0; i--) { Look(target, 2.5f * i); yield return null; }
        yield return Frames(5);
    }

    static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    static IEnumerator Seconds(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }

    static GrabbableWord WordById(string id)
    {
        foreach (var w in FindObjectsByType<GrabbableWord>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (string.Equals(w.wordId, id, System.StringComparison.OrdinalIgnoreCase)) return w;
        return null;
    }

    static Transform FindInactive(string name)
    {
        foreach (var t in Resources.FindObjectsOfTypeAll<Transform>())
            if (t.name == name && t.gameObject.scene.IsValid() && t.parent && t.parent.name == "Words") return t;
        return null;
    }

    void Note(string s) { log.AppendLine(s); Debug.Log("[Luna SelfTest] " + s); }

    void Capture(string name) => Render(cam, name);

    void CaptureFrom(string name, Vector3 pos, Vector3 lookAt)
    {
        var go = new GameObject("Overview Cam");
        var c = go.AddComponent<Camera>();
        c.CopyFrom(cam);
        c.stereoTargetEye = StereoTargetEyeMask.None;
        c.fieldOfView = 70f;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(lookAt - pos);
        Render(c, name);
        Destroy(go);
    }

    void Render(Camera c, string name)
    {
        const int w = 1280, h = 720;
        var rt = new RenderTexture(w, h, 24);
        var prev = c.targetTexture;
        c.targetTexture = rt;
        c.aspect = (float)w / h;
        c.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        c.targetTexture = prev;
        c.ResetAspect();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Destroy(rt);
        Destroy(tex);
    }

    void Finish()
    {
        File.WriteAllText(Path.Combine(dir, "results.txt"), log.ToString());
        Debug.Log("[Luna SelfTest] done -> " + dir);
        EditorApplication.isPlaying = false;
    }
#endif
}
