#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 上方選單 HW8 > Build：自動建立 GameScene 與 ClearScene
// Assets 裡若有 cat_walk1~3、cloud、flag、background 圖片會直接使用，沒有就用程式畫一張
public static class HW8Builder
{
    const string Root = "Assets/HW8";

    [MenuItem("HW8/Build")]
    static void Build()
    {
        if (EditorApplication.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Root);
        AssetDatabase.Refresh();

        Sprite[] cat = {
            GetSprite("cat_walk1", 128, 128, (x, y) => CatPixel(x, y, 0)),
            GetSprite("cat_walk2", 128, 128, (x, y) => CatPixel(x, y, 1)),
            GetSprite("cat_walk3", 128, 128, (x, y) => CatPixel(x, y, 2)) };
        Sprite cloud = GetSprite("cloud", 220, 80, CloudPixel);
        Sprite flag = GetSprite("flag", 80, 128, FlagPixel);
        Sprite sky = GetSprite("background", 128, 128,
            (x, y) => new Color(0.55f, 0.8f, 0.98f));

        RuntimeAnimatorController animator = MakeAnimator(cat);

        BuildGame(cat[0], cloud, flag, sky, animator);
        BuildClear(sky);

        EditorBuildSettings.scenes = new[] {
            new EditorBuildSettingsScene(Root + "/GameScene.unity", true),
            new EditorBuildSettingsScene(Root + "/ClearScene.unity", true) };
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Root + "/GameScene.unity");
        Debug.Log("HW8 建置完成，按 Play 開始遊戲");
    }

    static void BuildGame(Sprite cat, Sprite cloud, Sprite flag, Sprite sky, RuntimeAnimatorController anim)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        MakeCamera();
        for (int i = 0; i < 3; i++) Background(sky, i * 12f);

        float[] xs = { 0f, 2f, -0.5f, -2.5f, 0f, 2.5f, 0.5f, -1.5f };
        for (int i = 0; i < xs.Length; i++)
        {
            GameObject c = Make("Cloud" + i, cloud, new Vector2(xs[i], -3.5f + i * 1.7f), 2.4f, 0);
            var box = c.AddComponent<BoxCollider2D>();
            Vector2 size = cloud.bounds.size;
            box.size = new Vector2(size.x * 0.9f, size.y * 0.5f);
            box.offset = cloud.bounds.center;
            box.usedByEffector = true;
            c.AddComponent<PlatformEffector2D>();
            c.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        }

        float topY = -3.5f + (xs.Length - 1) * 1.7f;
        GameObject f = Make("Flag", flag, new Vector2(xs[xs.Length - 1], topY + 0.9f), 0.8f, 5);
        f.tag = "Finish";
        f.AddComponent<BoxCollider2D>().isTrigger = true;

        GameObject p = Make("Player", cat, new Vector2(0f, -2.5f), 1f, 10);
        var body = p.AddComponent<Rigidbody2D>();
        body.gravityScale = 3f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var circle = p.AddComponent<CircleCollider2D>();
        circle.radius = Mathf.Min(cat.bounds.extents.x, cat.bounds.extents.y) * 0.85f;
        circle.offset = cat.bounds.center;
        p.AddComponent<Animator>().runtimeAnimatorController = anim;
        p.AddComponent<PlayerController>();

        EditorSceneManager.SaveScene(scene, Root + "/GameScene.unity");
    }

    static void BuildClear(Sprite sky)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        MakeCamera();
        Background(sky, 0f);

        var label = new GameObject("ClearText").AddComponent<TextMesh>();
        label.text = "CLEAR!\nClick to restart";
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 80;
        label.characterSize = 0.12f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.black;
        var mr = label.GetComponent<MeshRenderer>();
        mr.sharedMaterial = label.font.material;
        mr.sortingOrder = 10;

        new GameObject("ClearDirector").AddComponent<PlayerController>();
        EditorSceneManager.SaveScene(scene, Root + "/ClearScene.unity");
    }

    static void MakeCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0, 0, -10);
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.8f, 0.98f);
        go.AddComponent<AudioListener>();
    }

    // 依指定寬度縮放圖片
    static GameObject Make(string name, Sprite s, Vector2 pos, float width, int order)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        float k = width / s.bounds.size.x;
        go.transform.localScale = new Vector3(k, k, 1);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = s;
        r.sortingOrder = order;
        return go;
    }

    static void Background(Sprite s, float y)
    {
        GameObject go = Make("Background", s, new Vector2(0, y), 24f, -10);
        go.transform.localScale = new Vector3(24f / s.bounds.size.x, 12f / s.bounds.size.y, 1);
    }

    static RuntimeAnimatorController MakeAnimator(Sprite[] cat)
    {
        AnimationClip idle = MakeClip("Idle", new[] { cat[0] });
        AnimationClip walk = MakeClip("Walk", cat);
        var c = AnimatorController.CreateAnimatorControllerAtPath(Root + "/Player.controller");
        c.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
        var sm = c.layers[0].stateMachine;
        var a = sm.AddState("Idle");
        a.motion = idle;
        var b = sm.AddState("Walk");
        b.motion = walk;
        sm.defaultState = a;

        var go = a.AddTransition(b);
        go.hasExitTime = false;
        go.duration = 0;
        go.AddCondition(AnimatorConditionMode.If, 0, "isWalking");
        var back = b.AddTransition(a);
        back.hasExitTime = false;
        back.duration = 0;
        back.AddCondition(AnimatorConditionMode.IfNot, 0, "isWalking");
        return c;
    }

    static AnimationClip MakeClip(string name, Sprite[] frames)
    {
        var clip = new AnimationClip { frameRate = 10 };
        var keys = new ObjectReferenceKeyframe[frames.Length];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / 10f, value = frames[i] };
        AnimationUtility.SetObjectReferenceCurve(clip,
            EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, Root + "/" + name + ".anim");
        return clip;
    }

    static Sprite GetSprite(string name, int w, int h, System.Func<int, int, Color> draw)
    {
        string path = null;
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Texture2D"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p).ToLower() == name) { path = p; break; }
        }
        if (path == null)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    t.SetPixel(x, y, draw(x, y));
            path = Root + "/" + name + ".png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static bool In(int x, int y, float cx, float cy, float r)
    {
        return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
    }

    static Color CatPixel(int x, int y, int frame)
    {
        Color orange = new Color(1f, 0.62f, 0.2f);
        if (In(x, y, 68, 82, 5) || In(x, y, 96, 82, 5)) return Color.black;   // 眼睛
        if (In(x, y, 84, 68, 4)) return new Color(0.9f, 0.3f, 0.4f);          // 鼻子
        if (In(x, y, 80, 76, 34)) return orange;                              // 頭
        bool ears = y >= 90 && y <= 124 &&
            (Mathf.Abs(x - 60) <= (124 - y) * 0.45f || Mathf.Abs(x - 100) <= (124 - y) * 0.45f);
        if (ears || In(x, y, 52, 46, 30) || In(x, y, 20, 62, 9) || In(x, y, 24, 50, 9)) return orange;
        int swing = (frame - 1) * 10;                                         // 走路時腳的位置
        if (In(x, y, 40 + swing, 14, 12) || In(x, y, 72 - swing, 14, 12)) return orange;
        return Color.clear;
    }

    static Color CloudPixel(int x, int y)
    {
        bool inside = In(x, y, 50, 36, 34) || In(x, y, 110, 40, 40) || In(x, y, 170, 36, 34)
            || (x > 30 && x < 190 && y > 8 && y < 40);
        return inside ? Color.white : Color.clear;
    }

    static Color FlagPixel(int x, int y)
    {
        if (x >= 8 && x <= 15) return new Color(0.35f, 0.25f, 0.15f);
        if (x > 15 && y > 70 && Mathf.Abs(y - 98) <= (78 - x) * 0.45f) return Color.red;
        return Color.clear;
    }
}
#endif
