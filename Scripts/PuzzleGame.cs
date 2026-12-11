using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// ===============================================================
//  Cube Puzzle Game - Multi-level edition (Level 1 to Level 3)
//  [ExecuteAlways] থাকায় Play না চাপলেও Scene/Game view-তে পুরো লেভেল দেখা যায়।
// ===============================================================
[ExecuteAlways]
public class PuzzleGame : MonoBehaviour
{
    public enum State { Playing, Won, Lost }
    public static PuzzleGame Instance;

    [Header("Game Settings")]
    [Min(1)] public int levelNumber = 1;
    public float cubeSpeed = 6f;          // কিউবের গতি
    public float timeLimit = 90f;         // এই সময়ের মধ্যে না পৌঁছালে Lost (0 দিলে টাইমার বন্ধ)
    public float obstacleSpeed = 90f;     // অবস্ট্যাকল ঘোরার গতি (ডিগ্রি/সেকেন্ড)

    [Header("Camera")]
    [Range(55f, 90f)] public float cameraPitch = 68f;
    [Range(20f, 60f)] public float cameraFov = 35f;

    [Header("Colors")]
    public Color groundColor = new Color(0.42f, 0.62f, 0.38f);     // বোর্ডের বাইরের ঘাস
    public Color floorColorA = new Color(0.94f, 0.92f, 0.87f);
    public Color floorColorB = new Color(0.87f, 0.85f, 0.79f);
    public Color wallColor = new Color(0.3f, 0.24f, 0.2f);         // কাঠের মতো বাদামি দেওয়াল
    public Color cubeColor = new Color(1f, 0.75f, 0.1f);           // সোনালি-হলুদ কিউব
    public Color ballColor = new Color(0.1f, 0.75f, 0.85f);        // ফিরোজা (টিল) বল
    public Color boxColor = new Color(0.55f, 0.32f, 0.95f);        // বেগুনি বক্স
    public Color areaColor = new Color(0.97f, 0.82f, 0.72f);       // অবস্ট্যাকলের এলাকা (মেঝের দাগ)
    public Color padColor = new Color(0.3f, 0.85f, 0.5f);          // ডেস্টিনেশন জায়গা
    public Color flagColor = new Color(0.9f, 0.15f, 0.2f);         // পতাকা

    [HideInInspector] public State state;
    float timeLeft;
    Transform levelRoot;
    Renderer cubeRenderer;
    bool building;
    bool previewDirty;
    readonly List<Object> generated = new List<Object>();

    const float HalfW = 15f, HalfH = 8f;      // মাঠ: 30 x 16 (আগের চেয়ে লম্বা ও চওড়া)
    const float WallThickness = 0.4f;
    const float WallHeight = 1.2f;
    const string PreviewName = "Level (Editor Preview)";

    // ---------------- Unity callbacks ----------------
    void OnEnable()
    {
        Instance = this;
        if (!Application.isPlaying) BuildLevel(true);
        FitCamera();
    }

    void OnDisable() { ClearLevel(); }

    void OnValidate() { previewDirty = true; }

    void Start()
    {
        if (!Application.isPlaying) return;
        EnsureRuntimeUI();
        var leftover = GameObject.Find(PreviewName);
        while (leftover != null) { DestroyImmediate(leftover); leftover = GameObject.Find(PreviewName); }
        BuildLevel(false);
    }

    void Update()
    {
        FitCamera();

        if (!Application.isPlaying)
        {
            if (previewDirty) { previewDirty = false; BuildLevel(true); }
            return;
        }

        if (RestartPressed()) BuildLevel(false);   // R চাপলে রিস্টার্ট
        if (state == State.Won && NextLevelPressed()) LoadNextLevel();

        if (state == State.Playing && timeLimit > 0f)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) { timeLeft = 0f; Lose(true); }
        }
        RefreshTimeUI();
    }


    void EnsureRuntimeUI()
    {
        if (FindAnyObjectByType<GameUI>() != null) return;

        var canvasObject = new GameObject("GameUI Canvas", typeof(Canvas), typeof(CanvasScaler),
                                         typeof(GraphicRaycaster), typeof(GameUI));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        var ui = canvasObject.GetComponent<GameUI>();
        Color dark = new Color(0.1f, 0.12f, 0.18f);
        ui.timeText = RuntimeText(canvasObject.transform, "TimeText", "Time  01:30", 56,
                                  dark, new Vector2(0.5f, 1f), new Vector2(0, -55),
                                  new Vector2(700, 90));

        var group = new GameObject("ResultGroup", typeof(RectTransform));
        var rt = group.GetComponent<RectTransform>();
        rt.SetParent(canvasObject.transform, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        ui.resultGroup = group;

        ui.winText = RuntimeText(rt, "WinText", "YOU WIN!", 120,
                                 new Color(0.05f, 0.55f, 0.25f), new Vector2(0.5f, 0.5f),
                                 new Vector2(0, 90), new Vector2(1400, 150)).gameObject;
        ui.loseText = RuntimeText(rt, "LoseText", "GAME OVER", 120,
                                  new Color(0.85f, 0.1f, 0.1f), new Vector2(0.5f, 0.5f),
                                  new Vector2(0, 90), new Vector2(1400, 150)).gameObject;
        ui.reasonText = RuntimeText(rt, "ReasonText", "You hit an obstacle!", 46, dark,
                                    new Vector2(0.5f, 0.5f), new Vector2(0, -15),
                                    new Vector2(1400, 70));
        RuntimeText(rt, "RestartText", "Press R to play again", 40, dark,
                    new Vector2(0.5f, 0.5f), new Vector2(0, -85),
                    new Vector2(1400, 60));
        ui.nextLevelText = RuntimeText(rt, "NextLevelText", "Press N for the next level", 42,
                                       new Color(0.05f, 0.35f, 0.75f),
                                       new Vector2(0.5f, 0.5f), new Vector2(0, -155),
                                       new Vector2(1400, 65)).gameObject;
        group.SetActive(false);
    }

    static Text RuntimeText(Transform parent, string objectName, string value, int size,
                            Color color, Vector2 anchor, Vector2 position, Vector2 boxSize)
    {
        var go = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor; rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = boxSize;
        var text = go.GetComponent<Text>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        Font font = null;
        try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
        if (font != null) text.font = font;
        return text;
    }

    // ---------------- Level ----------------
    // মাঠ ৩টা সারিতে ভাগ:
    //   সারি ১ (নিচে) : বাম -> ডান
    //   সারি ২ (মাঝে) : ডান -> বাম
    //   সারি ৩ (উপরে) : বাম -> ডান -> পতাকা (উপরে ডানে)
    void BuildLevel(bool preview)
    {
        ClearLevel();
        building = preview;
        levelRoot = new GameObject(preview ? PreviewName : "Level").transform;
        state = State.Playing;
        timeLeft = timeLimit;
        if (!preview && UI != null) UI.HideResult();

        // ---- বাইরের ঘাসের মাঠ (যাতে চারপাশে কোনো ফাঁকা রং না দেখা যায়) ----
        var ground = Make(PrimitiveType.Cube, "Ground", groundColor);
        RemoveCollider(ground);
        ground.transform.position = new Vector3(0f, -0.32f, 0f);
        ground.transform.localScale = new Vector3(300f, 0.5f, 300f);

        // ---- বোর্ডের মেঝে (চেকার) ----
        var floor = Make(PrimitiveType.Cube, "Floor", Color.white);
        floor.transform.position = new Vector3(0f, -0.25f, 0f);
        floor.transform.localScale = new Vector3(HalfW * 2f, 0.5f, HalfH * 2f);
        var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
        tex.SetPixels(new[] { floorColorA, floorColorB, floorColorB, floorColorA });
        tex.Apply();
        if (building) tex.hideFlags = HideFlags.DontSave;
        generated.Add(tex);
        var fm = floor.GetComponent<Renderer>().sharedMaterial;
        fm.mainTexture = tex;
        fm.mainTextureScale = new Vector2(HalfW, HalfH);

        // ---- চারপাশের দেওয়াল ----
        Wall(-15, 8, 15, 8);
        Wall(-15, -8, 15, -8);
        Wall(-15, -8, -15, 8);
        Wall(15, -8, 15, 8);

        // ---- সারি ভাগ করার দেওয়াল ----
        Wall(-15, -2.5f, 9, -2.5f);   Wall(12, -2.5f, 15, -2.5f);
        Wall(-15, 2.5f, -13.5f, 2.5f); Wall(-11, 2.5f, 15, 2.5f);

        // ---- মূল zig-zag corridor ----
        Wall(-6, -8, -6, -4.7f);    Wall(2, -2.5f, 2, -5.8f);
        Wall(4, 2.5f, 4, -0.3f);    Wall(-4, -2.5f, -4, 0.3f);
        Wall(-5, 8, -5, 4.7f);      Wall(3, 2.5f, 3, 5.8f);

        // প্রতিটি পরের Scene-এ অতিরিক্ত wall এবং moving obstacle যোগ হয়।
        if (levelNumber == 1)
        {
            SphereObstacle(new Vector3(-2f, 0, -5.25f), 0f);
            BoxObstacle(new Vector3(8f, 0, -5.25f), 90f);
            SphereObstacle(new Vector3(0f, 0, 0f), 180f);
            BoxObstacle(new Vector3(-9.5f, 0, 0f), 270f);
            SphereObstacle(new Vector3(-1f, 0, 5.25f), 45f);
        }
        else if (levelNumber == 2)
        {
            // Level 2: সরু passage এবং অতিরিক্ত turning point।
            Wall(-10f, -8f, -10f, -6.3f);
            Wall(-1f, -2.5f, -1f, -4.0f);
            Wall(9.5f, 2.5f, 9.5f, 0.8f);
            Wall(-8f, 8f, -8f, 6.0f);
            Wall(7f, 8f, 7f, 6.2f);

            SphereObstacle(new Vector3(-2f, 0, -5.25f), 0f);
            BoxObstacle(new Vector3(8f, 0, -5.25f), 90f);
            SphereObstacle(new Vector3(0f, 0, 0f), 180f);
            BoxObstacle(new Vector3(-9.5f, 0, 0f), 270f);
            SphereObstacle(new Vector3(-1f, 0, 5.25f), 45f);
            BoxObstacle(new Vector3(5.5f, 0, -5.25f), 210f);
            SphereObstacle(new Vector3(7f, 0, 5.25f), 120f);
            BoxObstacle(new Vector3(-7.5f, 0, 5.25f), 300f);
        }
        else
        {
            // Level 3: আরও ঘন maze, বেশি moving hazard এবং একাধিক zig-zag।
            Wall(-10f, -8f, -10f, -6.0f);
            Wall(-1f, -2.5f, -1f, -4.2f);
            Wall(9.5f, 2.5f, 9.5f, 0.5f);
            Wall(-8f, 8f, -8f, 5.8f);
            Wall(7f, 8f, 7f, 5.9f);
            Wall(-13f, -2.5f, -13f, -0.3f);
            Wall(6f, -2.5f, 6f, -4.5f);
            Wall(-2f, 2.5f, -2f, 0.2f);
            Wall(11f, 8f, 11f, 6.5f);

            SphereObstacle(new Vector3(-2f, 0, -5.25f), 0f);
            BoxObstacle(new Vector3(8f, 0, -5.25f), 90f);
            SphereObstacle(new Vector3(0f, 0, 0f), 180f);
            BoxObstacle(new Vector3(-9.5f, 0, 0f), 270f);
            SphereObstacle(new Vector3(-1f, 0, 5.25f), 45f);
            BoxObstacle(new Vector3(5.5f, 0, -5.25f), 210f);
            SphereObstacle(new Vector3(7f, 0, 5.25f), 120f);
            BoxObstacle(new Vector3(-7.5f, 0, 5.25f), 300f);
            SphereObstacle(new Vector3(-12f, 0, 0f), 75f);
            BoxObstacle(new Vector3(11f, 0, 0f), 240f);
            SphereObstacle(new Vector3(1f, 0, 5.25f), 165f);
        }

        // ---- ডেস্টিনেশন + পতাকা (উপরে ডানে) ----
        BuildFlag(new Vector3(12f, 0f, 5.25f), preview);

        // ---- Player Cube (নিচে বামে) ----
        var cube = Make(PrimitiveType.Cube, "PlayerCube", cubeColor);
        cube.transform.position = new Vector3(-12.5f, 0.4f, -5.25f);
        cube.transform.localScale = Vector3.one * 0.8f;
        cubeRenderer = cube.GetComponent<Renderer>();
        if (!preview)
        {
            cube.AddComponent<Rigidbody>();
            cube.AddComponent<CubePlayer>().speed = cubeSpeed;
        }

        if (preview)
            foreach (var t in levelRoot.GetComponentsInChildren<Transform>(true))
                t.gameObject.hideFlags = HideFlags.DontSave;
    }

    void BuildFlag(Vector3 pos, bool preview)
    {
        // জয়ের জায়গা (এখানে ঢুকলেই Win)
        var pad = Make(PrimitiveType.Cylinder, "Destination", padColor);
        pad.transform.position = pos + Vector3.up * 0.02f;
        pad.transform.localScale = new Vector3(3.6f, 0.02f, 3.6f);
        RemoveCollider(pad);
        var trigger = pad.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(0.8f, 200f, 0.8f);   // ব্যাসের ৮০% জায়গা, উচ্চতায় বড়

        // খুঁটি
        var pole = Make(PrimitiveType.Cylinder, "FlagPole", new Color(0.95f, 0.95f, 0.95f));
        RemoveCollider(pole);
        pole.transform.position = pos + Vector3.up * 1.5f;
        pole.transform.localScale = new Vector3(0.12f, 1.5f, 0.12f);

        var knob = Make(PrimitiveType.Sphere, "FlagKnob", cubeColor);
        RemoveCollider(knob);
        knob.transform.position = pos + Vector3.up * 3.05f;
        knob.transform.localScale = Vector3.one * 0.25f;

        // পতাকার কাপড় (pivot খুঁটির গায়ে, যাতে বাতাসে দোলে)
        var pivot = new GameObject("FlagPivot").transform;
        pivot.SetParent(levelRoot);
        pivot.position = pos + new Vector3(0.06f, 2.5f, 0f);
        var cloth = Make(PrimitiveType.Cube, "FlagCloth", flagColor);
        RemoveCollider(cloth);
        cloth.transform.SetParent(pivot, false);
        cloth.transform.localPosition = new Vector3(0.7f, 0f, 0f);
        cloth.transform.localScale = new Vector3(1.4f, 0.85f, 0.05f);

        if (!preview) pad.AddComponent<Goal>().flagPivot = pivot;
    }

    void ClearLevel()
    {
        if (levelRoot != null)
        {
            if (Application.isPlaying) Destroy(levelRoot.gameObject);
            else DestroyImmediate(levelRoot.gameObject);
        }
        levelRoot = null;
        foreach (var o in generated)
        {
            if (o == null) continue;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
        generated.Clear();
    }

    GameObject Make(PrimitiveType type, string name, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(levelRoot);
        var r = go.GetComponent<Renderer>();
        var m = new Material(r.sharedMaterial) { color = color };
        if (building) m.hideFlags = HideFlags.DontSave;
        generated.Add(m);
        r.sharedMaterial = m;
        return go;
    }

    static void RemoveCollider(GameObject go)
    {
        var c = go.GetComponent<Collider>();
        if (c != null) DestroyImmediate(c);
    }

    void Wall(float x1, float z1, float x2, float z2)
    {
        var w = Make(PrimitiveType.Cube, "Wall", wallColor);
        w.transform.position = new Vector3((x1 + x2) / 2f, WallHeight / 2f, (z1 + z2) / 2f);
        w.transform.localScale = new Vector3(Mathf.Abs(x2 - x1) + WallThickness, WallHeight,
                                             Mathf.Abs(z2 - z1) + WallThickness);
    }

    // অবস্ট্যাকলের এলাকা: মেঝেতে একটা গোল দাগ, অবস্ট্যাকল এর বাইরে যায় না
    const float OrbitRadius = 1.0f;
    void Area(Vector3 center)
    {
        var a = Make(PrimitiveType.Cylinder, "ObstacleArea", areaColor);
        RemoveCollider(a);
        a.transform.position = new Vector3(center.x, 0.01f, center.z);
        float d = (OrbitRadius + 0.7f) * 2f;
        a.transform.localScale = new Vector3(d, 0.01f, d);
    }

    void SphereObstacle(Vector3 center, float startAngle)
    {
        Area(center);
        var s = Make(PrimitiveType.Sphere, "Obstacle_Sphere", ballColor);
        s.transform.localScale = Vector3.one * 0.9f;
        Place(s, center + Vector3.up * 0.45f, startAngle, new Vector3(0f, 200f, 0f));
    }

    void BoxObstacle(Vector3 center, float startAngle)
    {
        Area(center);
        var b = Make(PrimitiveType.Cube, "Obstacle_Box", boxColor);
        b.transform.localScale = Vector3.one * 0.7f;
        b.transform.rotation = Quaternion.Euler(30f, 45f, 20f);
        Place(b, center + Vector3.up * 0.55f, startAngle, new Vector3(120f, 180f, 90f));
    }

    void Place(GameObject go, Vector3 center, float startAngle, Vector3 spin)
    {
        float a = startAngle * Mathf.Deg2Rad;
        go.transform.position = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * OrbitRadius;
        if (building) return;

        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        var o = go.AddComponent<Obstacle>();
        o.center = center;
        o.radius = OrbitRadius;
        o.orbitSpeed = obstacleSpeed;
        o.angle = startAngle;
        o.spin = spin;
    }

    // ক্যামেরা নিজে থেকে বোর্ডটা পুরো স্ক্রিনে ধরে রাখে
    void FitCamera()
    {
        var cam = Camera.main;
        if (cam == null) return;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = groundColor;   // কোনো ছাই রং থাকবে না
        cam.orthographic = false;
        cam.fieldOfView = cameraFov;

        Quaternion rot = Quaternion.Euler(cameraPitch, 0f, 0f);
        Vector3 f = rot * Vector3.forward, r = rot * Vector3.right, u = rot * Vector3.up;
        float tanV = Mathf.Tan(cameraFov * 0.5f * Mathf.Deg2Rad);
        float tanH = tanV * cam.aspect;
        float ex = HalfW + WallThickness * 0.5f, ez = HalfH + WallThickness * 0.5f;

        Vector3 target = Vector3.zero;
        float d = 0f;
        for (int pass = 0; pass < 3; pass++)
        {
            d = 0f;
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Corner(i, ex, ez) - target;
                float px = Vector3.Dot(p, r), py = Vector3.Dot(p, u), pz = Vector3.Dot(p, f);
                d = Mathf.Max(d, Mathf.Abs(px) / tanH - pz, Mathf.Abs(py) / tanV - pz);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Corner(i, ex, ez) - target;
                float sy = Vector3.Dot(p, u) / (Vector3.Dot(p, f) + d);
                yMin = Mathf.Min(yMin, sy); yMax = Mathf.Max(yMax, sy);
            }
            target += u * ((yMin + yMax) * 0.5f * d);
        }
        cam.transform.SetPositionAndRotation(target - f * d * 1.02f, rot);
    }

    static Vector3 Corner(int i, float ex, float ez)
    {
        return new Vector3((i & 1) == 0 ? -ex : ex, (i & 2) == 0 ? 0f : WallHeight, (i & 4) == 0 ? -ez : ez);
    }

    // ---------------- Win / Lose ----------------
    public void Win()
    {
        if (state != State.Playing) return;
        state = State.Won;
        if (UI != null) UI.ShowResult(true, false);
        if (cubeRenderer) cubeRenderer.sharedMaterial.color = padColor;
    }

    public void Lose(bool timeUp)
    {
        if (state != State.Playing) return;
        state = State.Lost;
        if (UI != null) UI.ShowResult(false, timeUp);
        if (cubeRenderer) cubeRenderer.sharedMaterial.color = Color.black;
    }

    // ---------------- Input ----------------
    public static Vector2 ReadMove()
    {
        Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
        }
#else
        v.x = Input.GetAxisRaw("Horizontal");
        v.y = Input.GetAxisRaw("Vertical");
#endif
        return Vector2.ClampMagnitude(v, 1f);
    }

    static bool RestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    static bool NextLevelPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.N);
#endif
    }

    public void LoadNextLevel()
    {
        if (state != State.Won || levelNumber >= 3) return;
        string nextScene = levelNumber == 1 ? "Level2" : "Level3";
        SceneManager.LoadScene(nextScene);
    }

    // ---------------- UI (Canvas) ----------------
    GameUI ui;
    GameUI UI { get { if (ui == null) ui = FindAnyObjectByType<GameUI>(); return ui; } }

    void RefreshTimeUI()
    {
        if (UI == null) return;
        UI.SetTime(timeLeft, timeLimit > 0f, timeLeft <= 10f && state == State.Playing);
    }
}
