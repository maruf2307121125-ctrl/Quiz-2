#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// প্রজেক্ট খোলার সাথে সাথে গেমের সিন খোলে, আর সিনে Canvas না থাকলে একবার বানিয়ে সেভ করে দেয়।
[InitializeOnLoad]
public static class AutoOpenScene
{
    const string ScenePath = "Assets/CubePuzzle/CubePuzzle.unity";

    static AutoOpenScene()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var active = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && !active.isDirty)
                EditorSceneManager.OpenScene(ScenePath);
            EnsureCanvas();
        };
    }

    [MenuItem("Tools/Cube Puzzle/Create Game Canvas")]
    static void EnsureCanvas()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath &&
            scene.path != "Assets/CubePuzzle/Level2.unity" &&
            scene.path != "Assets/CubePuzzle/Level3.unity") return;
        if (Object.FindAnyObjectByType<GameUI>() != null) return;

        var go = new GameObject("GameUI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(GameUI));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var ui = go.GetComponent<GameUI>();
        Color dark = new Color(0.1f, 0.12f, 0.18f);

        ui.timeText = MakeText(go.transform, "TimeText", "Time  01:30", 56, dark,
                               new Vector2(0.5f, 1f), new Vector2(0, -55), new Vector2(700, 90));

        var group = new GameObject("ResultGroup", typeof(RectTransform));
        var grt = group.GetComponent<RectTransform>();
        grt.SetParent(go.transform, false);
        grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
        grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
        ui.resultGroup = group;

        Vector2 c = new Vector2(0.5f, 0.5f);
        ui.winText = MakeText(grt, "WinText", "YOU WIN!", 120, new Color(0.05f, 0.55f, 0.25f),
                              c, new Vector2(0, 90), new Vector2(1400, 150)).gameObject;
        ui.loseText = MakeText(grt, "LoseText", "GAME OVER", 120, new Color(0.85f, 0.1f, 0.1f),
                               c, new Vector2(0, 90), new Vector2(1400, 150)).gameObject;
        ui.reasonText = MakeText(grt, "ReasonText", "You hit an obstacle!", 46, dark,
                                 c, new Vector2(0, -15), new Vector2(1400, 70));
        MakeText(grt, "RestartText", "Press R to play again", 40, dark,
                 c, new Vector2(0, -85), new Vector2(1400, 60));
        ui.nextLevelText = MakeText(grt, "NextLevelText", "Press N for the next level", 42,
                                    new Color(0.05f, 0.35f, 0.75f),
                                    c, new Vector2(0, -155), new Vector2(1400, 65)).gameObject;
        group.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static Text MakeText(Transform parent, string name, string content, int size, Color color,
                         Vector2 anchor, Vector2 pos, Vector2 boxSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;

        var t = go.GetComponent<Text>();
        t.text = content;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Font f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
        if (f != null) t.font = f;
        return t;
    }
}
#endif
