using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// 调色台 — one window for the colours of the journey, for the art team.
/// Tools > Journey NEW > Colour Grading.
///
/// WHY. The colours are spread over a post-processing profile, seven sky profiles, dozens of
/// materials and the colour fields of the VFX components and the dives, and the colour guide
/// (VFX 调色指南) mostly says where each one is and what goes wrong. This gathers them per
/// stage of the journey and edits the real thing — the asset or the component itself, with
/// undo — so nothing here is a copy that can drift.
///
/// TABS.
///   总体调色   The shared grade (Main Camera Profile): white balance, exposure, saturation,
///              contrast, hue, colour filter, tonemapping, bloom. Editing a value ticks its
///              override box (an unticked value does nothing); the box unticks it again. A and B
///              snapshots, and back to how it was when the window opened.
///   颜色换算   The colour a material needs for a colour on screen, and the other way round, from
///              the grade as it is now (ColourGradeMath_NEW). The eyedropper can pick straight
///              from the Game view. Fills a material or component colour directly.
///   各层颜色   Per stage: its sky profile (NP_*), the materials its renderers use, and the scene
///              components under it that carry colours. In Play: jump to the stage, re-apply
///              its sky, and material edits are pushed to the run-time copies the stage is
///              really drawing with (dark-matter toggle, fades), so they show at once.
///   转场与光   The dives' colours and peak effects (LayerDive_NEW rows), the photon and its trail.
///
/// SCENE COMPONENTS (ColourGradingEdits_NEW): a change made here in Play is written back
/// into the scene when Play stops, and changes can be copied to the twin scene (Vizlab_* and
/// PC_*) without Refresh PC Scenes. Assets (materials, NP_*, the profile) are shared by
/// both scenes already.
/// </summary>
public class ColourGradingWindow_NEW : EditorWindow
{
    const string ProfilePath = "Assets/Scenes/Test Level_Profiles/Main Camera Profile.asset";
    const string Pref = "JourneyNEW.ColourGrading.";

    [MenuItem("Tools/Journey NEW/Colour Grading (调色台)", false, 63)]
    static void Open()
    {
        var w = GetWindow<ColourGradingWindow_NEW>("调色台");
        w.minSize = new Vector2(440f, 380f);
    }

    enum Tab { Grade, Convert, Layers, Transitions }
    static readonly string[] TabNames = { "总体调色", "颜色换算", "各层颜色", "转场与光" };

    [SerializeField] Tab _tab = Tab.Grade;
    [SerializeField] PostProcessProfile _profile;
    [SerializeField] int _layer;
    [SerializeField] Color _want = new Color(0.57f, 0.35f, 0.64f, 1f);
    [SerializeField] Color _have = new Color(0.606f, 0.337f, 0.539f, 1f);
    Vector2 _scroll;

    // ── Lifetime ─────────────────────────────────────────────────────────────

    void OnEnable()
    {
        if (_profile == null) _profile = FindProfile();
        TakeStartSnapshot();
        EditorApplication.hierarchyChanged += MarkStale;
        EditorSceneManager.activeSceneChangedInEditMode += OnSceneChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    // Not called on a domain reload, only when the window really closes: the next opening
    // takes a fresh 'as it was when the window opened'.
    void OnDestroy()
    {
        if (_profile != null) SessionState.EraseString(SnapshotKey("Start"));
    }

    void OnDisable()
    {
        EditorApplication.hierarchyChanged -= MarkStale;
        EditorSceneManager.activeSceneChangedInEditMode -= OnSceneChanged;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
    }

    void OnSceneChanged(Scene a, Scene b) { ClearCaches(); }

    void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode || change == PlayModeStateChange.EnteredEditMode) ClearCaches();
    }

    void MarkStale() { _stale = true; }

    // Anything that decides whether a control is drawn is settled at Layout and kept for the
    // rest of the pass: a colour picker's change arrives as an ExecuteCommand event in the
    // middle of a pass, and a control appearing then would not match the layout.
    bool _layoutPass;

    void OnGUI()
    {
        _layoutPass = Event.current.type == EventType.Layout;
        _tab = (Tab)GUILayout.Toolbar((int)_tab, TabNames, GUILayout.Height(24f));
        EditorGUILayout.Space();

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        switch (_tab)
        {
            case Tab.Grade: DrawGrade(); break;
            case Tab.Convert: DrawConvert(); break;
            case Tab.Layers: DrawLayers(); break;
            case Tab.Transitions: DrawTransitions(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // 总体调色 — the shared grade
    // ═════════════════════════════════════════════════════════════════════════

    static PostProcessProfile FindProfile()
    {
        var p = AssetDatabase.LoadAssetAtPath<PostProcessProfile>(ProfilePath);
        if (p != null) return p;
        foreach (PostProcessVolume v in Resources.FindObjectsOfTypeAll<PostProcessVolume>())
            if (v != null && !EditorUtility.IsPersistent(v) && v.isGlobal && v.sharedProfile != null)
                return v.sharedProfile;
        return null;
    }

    void DrawGrade()
    {
        _profile = (PostProcessProfile)EditorGUILayout.ObjectField("Profile", _profile, typeof(PostProcessProfile), false);
        if (_profile == null)
        {
            EditorGUILayout.HelpBox("没找到后处理 Profile。旅程、教程和片尾用的是 " + ProfilePath + "。", MessageType.Warning);
            return;
        }

        EditorGUILayout.HelpBox("这个 Profile 是旅程（Vizlab / PC）、教程（Vizlab / PC）和片尾共用的：改了所有场景一起变（封面不用后处理）。" +
                                "它是资源文件，Play 里改的停止后也会保留。左边的勾 = 这一项生效；不勾就用默认值，数字写多少都没用。",
                                MessageType.Info);

        ColorGrading cg;
        Bloom bloom;
        _profile.TryGetSettings(out cg);
        _profile.TryGetSettings(out bloom);

        if (cg != null)
        {
            Header("白平衡");
            FloatRow(cg, cg.temperature, "色温 Temperature", "负数偏冷、正数偏暖。现在是 -24.4：整个画面偏蓝，所以材质要填更暖的颜色（见「颜色换算」）。", -100f, 100f);
            FloatRow(cg, cg.tint, "色调 Tint", "负数偏绿、正数偏品红。", -100f, 100f);

            Header("整体");
            FloatRow(cg, cg.postExposure, "曝光 Post-exposure (EV)", "整体亮度，1 = 亮一倍。", -3f, 3f);
            FloatRow(cg, cg.saturation, "饱和度 Saturation", "-100 黑白，0 不变，100 很艳。", -100f, 100f);
            FloatRow(cg, cg.contrast, "对比度 Contrast", "以中灰为中心拉开或压平。", -100f, 100f);
            FloatRow(cg, cg.hueShift, "色相 Hue Shift", "所有颜色在色环上整体转多少度。", -180f, 180f);
            ColorRow(cg, cg.colorFilter, "滤色 Color Filter", "整个画面乘上这个颜色（HDR）。");
            TonemapperRow(cg);
        }
        else
        {
            EditorGUILayout.HelpBox("这个 Profile 里没有 Color Grading。", MessageType.Warning);
        }

        if (bloom != null)
        {
            Header("泛光 Bloom");
            FloatRow(bloom, bloom.intensity, "强度 Intensity", "泛光强弱（现在 0.8）。转场时会临时提高，见「转场与光」。", 0f, 10f);
            FloatRow(bloom, bloom.threshold, "阈值 Threshold", "多亮才泛光。没勾时用默认 1；Soft Knee 让它从更暗一点就开始。", 0f, 3f);
            FloatRow(bloom, bloom.softKnee, "柔和 Soft Knee", "阈值附近的过渡。现在 0.286：亮度约 0.71 起就有一点泛光。", 0f, 1f);
            ColorRow(bloom, bloom.color, "颜色 Color", "泛光的颜色（HDR）。");
        }

        Header("对比");
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("记为 A")) Snapshot("A", cg, bloom);
        if (GUILayout.Button("记为 B")) Snapshot("B", cg, bloom);
        using (new EditorGUI.DisabledScope(!HasSnapshot("A")))
            if (GUILayout.Button("看 A")) Recall("A", cg, bloom);
        using (new EditorGUI.DisabledScope(!HasSnapshot("B")))
            if (GUILayout.Button("看 B")) Recall("B", cg, bloom);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        using (new EditorGUI.DisabledScope(!HasSnapshot("Start")))
            if (GUILayout.Button("回到打开调色台时的样子")) Recall("Start", cg, bloom);
        if (GUILayout.Button("保存到磁盘")) AssetDatabase.SaveAssets();
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.LabelField("A / B 只存在这台电脑上，用来来回比较；改动本身在 Profile 里，Ctrl+Z 可以撤销。", EditorStyles.wordWrappedMiniLabel);
    }

    void FloatRow(PostProcessEffectSettings owner, FloatParameter p, string label, string tip, float min, float max)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        bool on = EditorGUILayout.Toggle(p.overrideState, GUILayout.Width(16f));
        float v = EditorGUILayout.Slider(new GUIContent(label + (p.overrideState ? "" : "（未生效）"), tip), p.value, min, max);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(owner, "调色台 " + label);
            bool moved = !Mathf.Approximately(v, p.value);
            p.value = v;
            p.overrideState = moved || on;
            GradeChanged(owner);
        }
        EditorGUILayout.EndHorizontal();
    }

    void ColorRow(PostProcessEffectSettings owner, ColorParameter p, string label, string tip)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        bool on = EditorGUILayout.Toggle(p.overrideState, GUILayout.Width(16f));
        Color c = EditorGUILayout.ColorField(new GUIContent(label + (p.overrideState ? "" : "（未生效）"), tip), p.value, true, false, true);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(owner, "调色台 " + label);
            bool moved = c != p.value;
            p.value = c;
            p.overrideState = moved || on;
            GradeChanged(owner);
        }
        EditorGUILayout.EndHorizontal();
    }

    void TonemapperRow(ColorGrading cg)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        bool on = EditorGUILayout.Toggle(cg.tonemapper.overrideState, GUILayout.Width(16f));
        var t = (Tonemapper)EditorGUILayout.EnumPopup(
            new GUIContent("色调映射 Tonemapping" + (cg.tonemapper.overrideState ? "" : "（未生效）"),
                           "现在是 None：亮的地方直接截断。改成 ACES / Neutral 会让所有颜色都变，按白平衡反算过的材质值要重算。"),
            cg.tonemapper.value);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(cg, "调色台 Tonemapping");
            bool moved = t != cg.tonemapper.value;
            cg.tonemapper.value = t;
            cg.tonemapper.overrideState = moved || on;
            GradeChanged(cg);
        }
        EditorGUILayout.EndHorizontal();

        if (_layoutPass) _tonemapWarning = cg.tonemapper.overrideState && cg.tonemapper.value != Tonemapper.None;
        if (_tonemapWarning)
            EditorGUILayout.HelpBox("用了 Tonemapping：「颜色换算」只能给近似值，指南里的换算表也不再准。", MessageType.Warning);
    }

    bool _tonemapWarning;

    void GradeChanged(Object owner)
    {
        EditorUtility.SetDirty(owner);
        if (_profile != null)
        {
            _profile.isDirty = true;
            EditorUtility.SetDirty(_profile);
        }
        InternalEditorUtility.RepaintAllViews();
    }

    // Snapshots of the grade: JSON of the two effects, kept in EditorPrefs (A, B) or for this
    // session (Start: as it was when the window first opened).

    string SnapshotKey(string slot)
    {
        string id = _profile != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(_profile)) : "none";
        return Pref + "Snapshot." + id + "." + slot;
    }

    bool HasSnapshot(string slot)
    {
        return slot == "Start"
            ? !string.IsNullOrEmpty(SessionState.GetString(SnapshotKey(slot), ""))
            : EditorPrefs.HasKey(SnapshotKey(slot));
    }

    void TakeStartSnapshot()
    {
        if (_profile == null || HasSnapshot("Start")) return;
        ColorGrading cg;
        Bloom bloom;
        _profile.TryGetSettings(out cg);
        _profile.TryGetSettings(out bloom);
        Snapshot("Start", cg, bloom);
    }

    void Snapshot(string slot, ColorGrading cg, Bloom bloom)
    {
        string json = (cg != null ? EditorJsonUtility.ToJson(cg) : "") + "\n@@\n" + (bloom != null ? EditorJsonUtility.ToJson(bloom) : "");
        if (slot == "Start") SessionState.SetString(SnapshotKey(slot), json);
        else EditorPrefs.SetString(SnapshotKey(slot), json);
    }

    void Recall(string slot, ColorGrading cg, Bloom bloom)
    {
        string json = slot == "Start" ? SessionState.GetString(SnapshotKey(slot), "") : EditorPrefs.GetString(SnapshotKey(slot), "");
        if (string.IsNullOrEmpty(json)) return;
        string[] parts = json.Split(new[] { "\n@@\n" }, StringSplitOptions.None);

        var targets = new List<Object>();
        if (cg != null) targets.Add(cg);
        if (bloom != null) targets.Add(bloom);
        Undo.RecordObjects(targets.ToArray(), "调色台 看 " + slot);

        if (cg != null && parts.Length > 0 && parts[0].Length > 0) EditorJsonUtility.FromJsonOverwrite(parts[0], cg);
        if (bloom != null && parts.Length > 1 && parts[1].Length > 0) EditorJsonUtility.FromJsonOverwrite(parts[1], bloom);
        if (cg != null) GradeChanged(cg);
        if (bloom != null) GradeChanged(bloom);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // 颜色换算 — screen colour <-> material colour
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Where a converted colour goes: a material property, or a component's colour property.</summary>
    class FillTarget
    {
        public Material material;
        public string materialProperty;
        public Component component;
        public string propertyPath;
        public string label;
        public bool hdr;
    }

    FillTarget _fill;
    bool _unreachable;
    [SerializeField] Material _fillMaterial;
    [SerializeField] int _fillPropertyIndex;

    void DrawConvert()
    {
        ColourGradeMath_NEW.Grade g = ColourGradeMath_NEW.FromProfile(_profile);
        if (_profile == null) EditorGUILayout.HelpBox("没有后处理 Profile：按「不调色」算。", MessageType.Warning);
        else if (!g.active) EditorGUILayout.HelpBox("这个 Profile 的 Color Grading 是关的：屏幕上就是材质里的颜色。", MessageType.Info);
        else
        {
            EditorGUILayout.LabelField("按现在的调色算：色温 " + g.temperature.ToString("0.#") + "，色调 " + g.tint.ToString("0.#") +
                                       "，曝光 " + g.postExposure.ToString("0.##") + " EV，饱和度 ×" + g.saturation.ToString("0.##") +
                                       "，对比度 ×" + g.contrast.ToString("0.##"), EditorStyles.wordWrappedMiniLabel);
            if (!g.exact) EditorGUILayout.HelpBox("调色里还用了：" + g.notModelled + "。下面的结果是近似值。", MessageType.Warning);
        }
        EditorGUILayout.HelpBox("只对不受光照、相加发光的材质准确（气体、星云、发光点、天空、光晕）。叠在一起的多层和泛光不在内。" +
                                "HUD / UI 不经过调色，不用换算。取色器（吸管）可以直接吸 Game 视图里的颜色：那就是屏幕上真正显示的颜色。", MessageType.None);
        if (g.active && Mathf.Abs(g.hue) > 1e-6f)
            EditorGUILayout.LabelField("色相偏移打开时，极少数颜色（约 1%）会算不准或误报「够不到」。", EditorStyles.wordWrappedMiniLabel);

        Header("想要屏幕上显示 → 材质里填");
        _want = EditorGUILayout.ColorField(new GUIContent("想要的屏幕颜色"), _want, true, false, false);
        bool reachable;
        Color fill = ColourGradeMath_NEW.ToMaterial(_want, g, out reachable);
        fill.a = 1f;
        if (_layoutPass) _unreachable = !reachable;
        if (_layoutPass && _fill != null && _fill.material == null && _fill.component == null) _fill = null;
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.ColorField(new GUIContent("材质里填"), fill, false, false, true);
        NumbersLine(fill);
        if (_unreachable) EditorGUILayout.HelpBox("这个颜色在现在的调色下够不到（太蓝或太绿）。上面是最接近的。", MessageType.Warning);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("复制数值")) EditorGUIUtility.systemCopyBuffer = Numbers01(fill);
        using (new EditorGUI.DisabledScope(_fill == null))
            if (GUILayout.Button(_fill != null ? "填进 " + _fill.label : "填进…（先在「各层颜色」点「屏」）")) Fill(fill);
        EditorGUILayout.EndHorizontal();

        Header("材质里的颜色 → 屏幕上显示");
        _have = EditorGUILayout.ColorField(new GUIContent("材质里的颜色"), _have, true, false, true);
        Color shows = ColourGradeMath_NEW.ToScreen(_have, g);
        shows.a = 1f;
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.ColorField(new GUIContent("屏幕上显示"), shows, false, false, false);
        NumbersLine(shows);
        if (GUILayout.Button("把它设成上面的「想要的屏幕颜色」")) _want = shows;

        Header("材质");
        EditorGUI.BeginChangeCheck();
        _fillMaterial = (Material)EditorGUILayout.ObjectField("材质", _fillMaterial, typeof(Material), false);
        if (EditorGUI.EndChangeCheck()) _fillPropertyIndex = 0;
        if (_fillMaterial == null && Selection.activeObject is Material && GUILayout.Button("用 Project 里选中的材质"))
            _fillMaterial = (Material)Selection.activeObject;

        if (_fillMaterial != null)
        {
            List<MatRow> rows = MaterialRows(_fillMaterial, false);
            var colours = rows.FindAll(r => r.kind == MatKind.Color);
            if (colours.Count == 0) EditorGUILayout.HelpBox("这个材质没有颜色参数。", MessageType.Info);
            else
            {
                var names = new string[colours.Count];
                for (int i = 0; i < names.Length; i++) names[i] = colours[i].display + " (" + colours[i].name + ")";
                _fillPropertyIndex = Mathf.Clamp(EditorGUILayout.Popup("颜色参数", _fillPropertyIndex, names), 0, names.Length - 1);
                MatRow chosen = colours[_fillPropertyIndex];

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("读进「材质里的颜色」")) _have = _fillMaterial.GetColor(chosen.name);
                if (GUILayout.Button("选它作为填入目标"))
                    _fill = new FillTarget { material = _fillMaterial, materialProperty = chosen.name, label = _fillMaterial.name + " › " + chosen.display, hdr = chosen.hdr };
                EditorGUILayout.EndHorizontal();
            }
        }
    }

    static void NumbersLine(Color c)
    {
        EditorGUILayout.LabelField("0–1：" + Numbers01(c) + "　　0–255：" + Mathf.RoundToInt(c.r * 255f) + ", " +
                                   Mathf.RoundToInt(c.g * 255f) + ", " + Mathf.RoundToInt(c.b * 255f) +
                                   (c.maxColorComponent > 1f ? "　（超过 1：用 HDR 颜色填）" : ""), EditorStyles.miniLabel);
    }

    static string Numbers01(Color c)
    {
        return c.r.ToString("0.###") + ", " + c.g.ToString("0.###") + ", " + c.b.ToString("0.###");
    }

    /// <summary>Set the chosen target's colour. Over 1 needs an HDR field: refused on a plain one.</summary>
    void Fill(Color c)
    {
        if (_fill == null) return;
        if (_fill.material == null && _fill.component == null)
        {
            ShowNotification(new GUIContent("目标已经不在了（Play 停止或换了场景）：请重新点「屏」。"));
            _fill = null;
            return;
        }
        if (!_fill.hdr && c.maxColorComponent > 1f)
        {
            if (!EditorUtility.DisplayDialog("调色台", _fill.label + " 不是 HDR 颜色，填不了超过 1 的值，会被截到 1。还要填吗？", "填", "不填"))
                return;
            c = new Color(Mathf.Min(c.r, 1f), Mathf.Min(c.g, 1f), Mathf.Min(c.b, 1f), c.a);
        }

        if (_fill.material != null)
        {
            Undo.RecordObject(_fill.material, "调色台 填颜色");
            Color old = _fill.material.GetColor(_fill.materialProperty);
            c.a = old.a;
            _fill.material.SetColor(_fill.materialProperty, c);
            EditorUtility.SetDirty(_fill.material);
            if (EditorApplication.isPlaying) PushToCopies(_fill.material, _fill.materialProperty, MatKind.Color);
        }
        else if (_fill.component != null)
        {
            var so = new SerializedObject(_fill.component);
            SerializedProperty p = so.FindProperty(_fill.propertyPath);
            if (p == null || p.propertyType != SerializedPropertyType.Color) return;
            c.a = p.colorValue.a;
            p.colorValue = c;
            so.ApplyModifiedProperties();
            ColourGradingEdits_NEW.Record(_fill.component, _fill.propertyPath, _fill.label);
        }
        InternalEditorUtility.RepaintAllViews();
    }

    /// <summary>Send a colour row to the converter, as the target to fill.</summary>
    void SendToConvert(FillTarget target, Color current)
    {
        _fill = target;
        _have = current;
        _want = ColourGradeMath_NEW.ToScreen(current, ColourGradeMath_NEW.FromProfile(_profile));
        _want.a = 1f;
        _tab = Tab.Convert;
        GUI.FocusControl(null);
        // The rest of this pass would still draw the old tab: start over on the new one.
        GUIUtility.ExitGUI();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // 各层颜色 — per stage of the journey
    // ═════════════════════════════════════════════════════════════════════════

    class Stage
    {
        public string id, name, group;
        public int jump;          // LayerDebugJump_NEW index, -1 = none (the start layer)
        public int earth;         // 0 = everything in the group, 1 = only the Earth part, -1 = all but the Earth part
        public string note;
    }

    static readonly Stage[] Stages =
    {
        new Stage { id = "Quasar", name = "类星体", group = "Quasar", jump = -1, note = "开场就是这一层（没有跳转键）。" },
        new Stage { id = "Macro", name = "早期宇宙网", group = "Macro", jump = 0 },
        new Stage { id = "Micro", name = "第一个星系", group = "Micro", jump = 1 },
        new Stage { id = "CosmicWeb", name = "宇宙网", group = "CosmicWeb", jump = 2 },
        new Stage { id = "MilkyWay", name = "银河", group = "MilkyWay", jump = 3 },
        new Stage { id = "SolarSystem", name = "太阳系", group = "SolarSystem", jump = 4, earth = -1 },
        new Stage { id = "Earth", name = "地球", group = "SolarSystem", jump = 5, earth = 1,
                    note = "Las Campanas 山顶是 EarthSummit_NEW 在运行时搭出来的，颜色在它上面；望远镜里的光在 Magellan_NEW prefab 上（下面一起列出）。" },
    };

    static readonly string[] StageNames = Array.ConvertAll(Stages, s => s.name);

    enum MatKind { Color, Float, Range, Vector }

    class MatRow
    {
        public string name, display;
        public MatKind kind;
        public bool hdr;
        public Vector2 range;
    }

    class MatEntry
    {
        public Material material;
        public int users, activeUsers;
        public bool copiesInPlay;
        public bool open, all;
    }

    class CompRow
    {
        public string path, label;
        public int depth;
    }

    class CompEntry
    {
        public Component component;
        public string title;
        public List<CompRow> rows = new List<CompRow>();
        public bool open;
    }

    class StageData
    {
        public Object sky;
        public List<MatEntry> materials = new List<MatEntry>();
        public List<CompEntry> components = new List<CompEntry>();
        public List<Renderer> renderers = new List<Renderer>();
        public string problem;
    }

    readonly Dictionary<string, StageData> _cache = new Dictionary<string, StageData>();
    bool _stale;

    // Which materials each stage draws with, as found in edit mode, kept for Play: there the
    // dark-matter toggle switches the webs' objects off and on, so what is active then says
    // little. Serialized, so it survives the domain reload going into Play.
    [Serializable]
    class StageMaterials
    {
        public string stage;
        public List<Material> materials = new List<Material>();
        public List<int> users = new List<int>();
    }

    [SerializeField] List<StageMaterials> _editModeMaterials = new List<StageMaterials>();

    const string MagellanPrefab = "Assets/_Core_NEW/Models/Magellan_LCO/Magellan_NEW.prefab";

    void ClearCaches()
    {
        _cache.Clear();
        _stale = false;
        if (_fill != null && _fill.material == null && _fill.component == null) _fill = null;
        _assetByName.Clear();
        _transitions = null;
        _photon = null;
        Repaint();
    }

    void DrawLayers()
    {
        _layer = Mathf.Clamp(_layer, 0, Stages.Length - 1);
        _layer = GUILayout.SelectionGrid(_layer, StageNames, 4);
        Stage stage = Stages[_layer];
        EditorGUILayout.Space();

        StageData data;
        if (!_cache.TryGetValue(stage.id, out data))
        {
            data = Gather(stage);
            _cache[stage.id] = data;
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(_stale ? "刷新（场景有变化）" : "刷新", GUILayout.Width(130f))) { ClearCaches(); GUIUtility.ExitGUI(); }
        using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || stage.jump < 0))
            if (GUILayout.Button("Play 里跳到这一层")) JumpTo(stage);
        EditorGUILayout.EndHorizontal();
        if (!string.IsNullOrEmpty(stage.note)) EditorGUILayout.LabelField(stage.note, EditorStyles.wordWrappedMiniLabel);

        if (!string.IsNullOrEmpty(data.problem))
        {
            EditorGUILayout.HelpBox(data.problem, MessageType.Info);
            return;
        }

        // The sky.
        Header("天空");
        if (data.sky == null) EditorGUILayout.LabelField("这一层没有天空 Profile。", EditorStyles.miniLabel);
        else
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.ObjectField(data.sky, typeof(Object), false);
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
                if (GUILayout.Button(new GUIContent("重新套用天空", "天空在进入这一层时才写入。Play 里改了 NP，点这里马上看到（要先在这一层）。"), GUILayout.Width(110f)))
                    ReapplySky(stage);
            EditorGUILayout.EndHorizontal();
            if (!EditorApplication.isPlaying)
                EditorGUILayout.LabelField("天空只在 Play 里、进入这一层之后才看得到；编辑模式下画面里是天空材质的旧值。", EditorStyles.wordWrappedMiniLabel);
            DrawAssetFields(data.sky);
        }

        // Materials.
        Header("材质（" + data.materials.Count + "）");
        EditorGUILayout.LabelField("这一层的物体用到的材质。材质是共用资源：改一次所有用它的场景一起变，Play 里改的也会保留。", EditorStyles.wordWrappedMiniLabel);
        foreach (MatEntry m in data.materials) DrawMaterial(m, data);

        // Components.
        Header("组件上的颜色（" + data.components.Count + "）");
        EditorGUILayout.LabelField("星系、类星体、太阳、行星等 VFX 的颜色在场景里的组件上（运行时自己生成材质）。大多数改了实时生效；标着「不实时」的要重新 Play 才看得到。", EditorStyles.wordWrappedMiniLabel);
        foreach (CompEntry c in data.components) DrawComponent(c);

        DrawSceneFooter();
    }

    StageData Gather(Stage stage)
    {
        var data = new StageData();
        Scene scene = SceneManager.GetActiveScene();

        Component worlds = FindInScene("WorldSwitcher_NEW");
        if (worlds == null)
        {
            data.problem = "这个场景里没有 WorldSwitcher_NEW。「各层颜色」用于旅程场景（Vizlab_Journey / PC_Journey）；教程的颜色见指南。";
            return data;
        }

        Transform root = GroupRoot(worlds, stage.group);
        if (root == null)
        {
            data.problem = "WorldSwitcher_NEW 里没有 " + stage.group + " 这一组。";
            return data;
        }

        var roots = new List<Transform> { root };
        if (stage.earth == 1)
        {
            // EarthApproach sits next to the groups, under the same parent.
            Transform approach = root.parent != null ? root.parent.Find("EarthApproach") : null;
            if (approach != null) roots.Add(approach);
        }

        data.sky = SkyFor(stage.id);

        StageMaterials saved = _editModeMaterials.Find(x => x.stage == stage.id);
        bool fromEditMode = EditorApplication.isPlaying && saved != null;

        var seen = new Dictionary<Material, MatEntry>();
        foreach (Transform r in roots)
        {
            foreach (Renderer renderer in r.GetComponentsInChildren<Renderer>(true))
            {
                if (!InStage(stage, renderer.transform, null)) continue;
                data.renderers.Add(renderer);

                // Only what is drawn: objects switched off, renderers disabled or hidden by
                // their look component (forceRenderingOff) draw nothing. In Play the list from
                // edit mode is used instead (below), so here a copy only marks its asset.
                bool drawn = renderer.enabled && !renderer.forceRenderingOff && renderer.gameObject.activeInHierarchy;
                foreach (Material shared in renderer.sharedMaterials)
                {
                    if (shared == null) continue;
                    bool copy;
                    Material asset = AssetFor(shared, out copy);
                    if (asset == null || !AssetDatabase.GetAssetPath(asset).StartsWith("Assets/", StringComparison.Ordinal)) continue;
                    // The dark-matter scaffold is on in edit mode, but DarkMatterToggleTest_NEW
                    // switches it off as Play starts and it is never drawn.
                    if (asset.name.StartsWith("DM_Scaffold", StringComparison.Ordinal)) continue;
                    if (fromEditMode)
                    {
                        if (copy) { MatEntry known; if (seen.TryGetValue(asset, out known)) known.copiesInPlay = true; else seen[asset] = new MatEntry { material = asset, copiesInPlay = true }; }
                        continue;
                    }
                    if (!drawn && !EditorApplication.isPlaying) continue;

                    MatEntry entry;
                    if (!seen.TryGetValue(asset, out entry))
                    {
                        entry = new MatEntry { material = asset };
                        seen[asset] = entry;
                        data.materials.Add(entry);
                    }
                    entry.users++;
                    if (drawn) entry.activeUsers++;
                    entry.copiesInPlay |= copy;
                }
            }

            foreach (MonoBehaviour mb in r.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || !IsProjectScript(mb) || !InStage(stage, mb.transform, mb)) continue;
                CompEntry entry = ComponentEntry(mb, r);
                if (entry != null) data.components.Add(entry);
            }
        }

        if (fromEditMode)
        {
            for (int i = 0; i < saved.materials.Count; i++)
            {
                Material m = saved.materials[i];
                if (m == null) continue;
                MatEntry copyInfo;
                seen.TryGetValue(m, out copyInfo);
                data.materials.Add(new MatEntry
                {
                    material = m, users = saved.users[i], activeUsers = saved.users[i],
                    copiesInPlay = copyInfo != null && copyInfo.copiesInPlay
                });
            }
        }
        else if (!EditorApplication.isPlaying)
        {
            _editModeMaterials.RemoveAll(x => x.stage == stage.id);
            var keep = new StageMaterials { stage = stage.id };
            foreach (MatEntry m in data.materials) { keep.materials.Add(m.material); keep.users.Add(m.users); }
            _editModeMaterials.Add(keep);
        }

        // The telescope's light is on a prefab the summit puts in at run time.
        if (stage.earth == 1)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MagellanPrefab);
            if (prefab != null)
                foreach (MonoBehaviour mb in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (mb == null || mb.GetType().Name != "MagellanLightPath_NEW") continue;
                    CompEntry entry = ComponentEntry(mb, prefab.transform);
                    if (entry != null)
                    {
                        entry.title = "Magellan 望远镜 prefab › " + mb.GetType().Name;
                        data.components.Add(entry);
                    }
                }
        }

        // Materials only switched-off objects use go last: editing them shows nothing.
        data.materials.Sort((a, b) =>
        {
            bool offA = a.activeUsers == 0, offB = b.activeUsers == 0;
            if (offA != offB) return offA ? 1 : -1;
            return string.Compare(a.material.name, b.material.name, StringComparison.OrdinalIgnoreCase);
        });
        return data;
    }

    static readonly string[] EarthWords = { "earth", "campanas", "summit", "magellan", "telescope", "darkmattermap" };

    /// <summary>The Earth stage shares the Solar System's group: split it by name.</summary>
    static bool InStage(Stage stage, Transform t, Component c)
    {
        if (stage.earth == 0) return true;
        bool earth = false;
        string typeName = c != null ? c.GetType().Name.ToLowerInvariant() : "";
        foreach (string w in EarthWords) if (typeName.Contains(w)) earth = true;
        for (Transform x = t; x != null && !earth; x = x.parent)
        {
            string n = x.name.ToLowerInvariant();
            foreach (string w in EarthWords) if (n.Contains(w)) { earth = true; break; }
        }
        return stage.earth == 1 ? earth : !earth;
    }

    static bool IsProjectScript(MonoBehaviour mb)
    {
        string assembly = mb.GetType().Assembly.GetName().Name;
        return assembly == "Assembly-CSharp" || assembly == "Assembly-CSharp-firstpass";
    }

    Transform GroupRoot(Component worlds, string layerId)
    {
        var so = new SerializedObject(worlds);
        SerializedProperty groups = so.FindProperty("groups");
        if (groups == null || !groups.isArray) return null;
        for (int i = 0; i < groups.arraySize; i++)
        {
            SerializedProperty g = groups.GetArrayElementAtIndex(i);
            SerializedProperty id = g.FindPropertyRelative("layerId");
            SerializedProperty root = g.FindPropertyRelative("root");
            if (id != null && root != null && id.stringValue == layerId) return root.objectReferenceValue as Transform;
        }
        return null;
    }

    /// <summary>The sky profile (NP_*) for a layer, through LayerState_NEW's catalog.</summary>
    Object SkyFor(string layerId)
    {
        Component state = FindInScene("LayerState_NEW");
        if (state == null) return null;
        var catalog = new SerializedObject(state).FindProperty("catalog");
        Object cat = catalog != null ? catalog.objectReferenceValue : null;
        if (cat == null) return null;

        SerializedProperty entries = new SerializedObject(cat).FindProperty("entries");
        if (entries == null || !entries.isArray) return null;
        for (int i = 0; i < entries.arraySize; i++)
        {
            SerializedProperty e = entries.GetArrayElementAtIndex(i);
            SerializedProperty over = e.FindPropertyRelative("layerIdOverride");
            SerializedProperty prof = e.FindPropertyRelative("profile");
            Object profile = prof != null ? prof.objectReferenceValue : null;
            if (profile == null) continue;

            var ps = new SerializedObject(profile);
            string id = over != null && !string.IsNullOrEmpty(over.stringValue) ? over.stringValue : StringOf(ps, "layerId");
            if (id != layerId) continue;
            SerializedProperty neb = ps.FindProperty("nebula");
            return neb != null ? neb.objectReferenceValue : null;
        }
        return null;
    }

    static string StringOf(SerializedObject so, string name)
    {
        SerializedProperty p = so.FindProperty(name);
        return p != null && p.propertyType == SerializedPropertyType.String ? p.stringValue : null;
    }

    // Run-time material copies (the dark-matter toggle's, the switcher's fade stand-ins) are
    // named after the asset with a suffix in brackets. Find the asset for a copy by name.
    readonly Dictionary<string, Material> _assetByName = new Dictionary<string, Material>();

    Material AssetFor(Material m, out bool copy)
    {
        copy = false;
        if (EditorUtility.IsPersistent(m)) return m;
        copy = true;
        string name = m.name;
        while (true)
        {
            Material asset = AssetNamed(name, m.shader);
            if (asset != null) return asset;
            int cut = name.LastIndexOf(" (", StringComparison.Ordinal);
            if (cut <= 0 || !name.EndsWith(")", StringComparison.Ordinal)) return null;
            name = name.Substring(0, cut);
        }
    }

    /// <summary>
    /// The material asset a run-time copy was made from: same file name and same shader (a copy
    /// keeps its shader). Two candidates left (Core_mat exists twice) is a guess: none then.
    /// </summary>
    Material AssetNamed(string name, Shader shader)
    {
        string key = name + "|" + (shader != null ? shader.name : "");
        Material found;
        if (_assetByName.TryGetValue(key, out found)) return found;
        found = null;
        int matches = 0;
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Material"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) != name) continue;
            var candidate = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (candidate == null || (shader != null && candidate.shader != shader)) continue;
            found = candidate;
            matches++;
        }
        if (matches != 1) found = null;
        _assetByName[key] = found;
        return found;
    }

    // ── Materials ────────────────────────────────────────────────────────────

    static readonly string[] MatKeywords = { "bright", "glow", "intens", "exposure", "heat", "pink", "cover", "occlude", "saturat", "thick" };
    static readonly string[] MatRuntime = { "_opacity", "_emission", "_density", "_fade", "_visibility" };

    // WorldSwitcher_NEW fades the groups through property blocks on these, from base values it
    // reads once as Play starts: in Play an edit to them shows only after Play restarts.
    // (Refreshing its caches mid-run would also re-read faded lights as their full brightness.)
    static readonly string[] SwitcherPinned = { "_Color", "_TintColor", "_BaseColor", "_EmissionColor", "_Opacity", "_Emission" };

    static bool Pinned(string property)
    {
        return Array.IndexOf(SwitcherPinned, property) >= 0;
    }

    static List<MatRow> MaterialRows(Material m, bool all)
    {
        var rows = new List<MatRow>();
        MaterialProperty[] props = MaterialEditor.GetMaterialProperties(new Object[] { m });
        foreach (MaterialProperty p in props)
        {
            if ((p.flags & (MaterialProperty.PropFlags.HideInInspector | MaterialProperty.PropFlags.PerRendererData)) != 0) continue;
            string lower = p.name.ToLowerInvariant();
            bool runtime = false;
            foreach (string r in MatRuntime) if (lower == r || lower.StartsWith(r)) runtime = true;

            var row = new MatRow { name = p.name, display = p.displayName, hdr = (p.flags & MaterialProperty.PropFlags.HDR) != 0 };
            switch (p.type)
            {
                case MaterialProperty.PropType.Color: row.kind = MatKind.Color; break;
                case MaterialProperty.PropType.Float: row.kind = MatKind.Float; break;
                case MaterialProperty.PropType.Range: row.kind = MatKind.Range; row.range = p.rangeLimits; break;
                case MaterialProperty.PropType.Vector: row.kind = MatKind.Vector; break;
                default: continue;
            }

            if (row.kind != MatKind.Color && !all)
            {
                if (runtime || row.kind == MatKind.Vector) continue;
                bool keyword = false;
                foreach (string k in MatKeywords) if (lower.Contains(k)) keyword = true;
                if (!keyword) continue;
            }
            rows.Add(row);
        }
        return rows;
    }

    void DrawMaterial(MatEntry m, StageData data)
    {
        if (m.material == null) return;
        EditorGUILayout.BeginHorizontal();
        string note = m.activeUsers == 0 ? "，物体都关着：改了看不到" : m.copiesInPlay ? "，Play 里画的是副本" : "";
        m.open = EditorGUILayout.Foldout(m.open, m.material.name + "　(" + m.users + " 个物体" + note + ")", true);
        if (GUILayout.Button("定位", EditorStyles.miniButton, GUILayout.Width(40f))) EditorGUIUtility.PingObject(m.material);
        EditorGUILayout.EndHorizontal();
        if (!m.open) return;

        EditorGUI.indentLevel++;
        EditorGUILayout.LabelField(m.material.shader != null ? m.material.shader.name : "(no shader)", EditorStyles.miniLabel);
        List<MatRow> rows = MaterialRows(m.material, m.all);
        foreach (MatRow row in rows)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            string label = row.display + "  (" + row.name + ")";
            string tip = null;
            if (EditorApplication.isPlaying && Pinned(row.name))
            {
                label += "　Play 里不实时";
                tip = "世界切换器（WorldSwitcher_NEW）在 Play 开始时读一次这个值，之后自己控制它。改动会保存，但要停止 Play 再开才看得到。";
            }
            switch (row.kind)
            {
                case MatKind.Color:
                {
                    Color c = EditorGUILayout.ColorField(new GUIContent(label, tip), m.material.GetColor(row.name), true, true, row.hdr);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(m.material, "调色台 " + row.display);
                        m.material.SetColor(row.name, c);
                        MaterialChanged(m.material, row.name, MatKind.Color);
                    }
                    if (GUILayout.Button(new GUIContent("屏", "按想要的屏幕颜色来填（颜色换算）"), EditorStyles.miniButton, GUILayout.Width(26f)))
                        SendToConvert(new FillTarget { material = m.material, materialProperty = row.name, label = m.material.name + " › " + row.display, hdr = row.hdr },
                                      m.material.GetColor(row.name));
                    break;
                }
                case MatKind.Range:
                {
                    float f = EditorGUILayout.Slider(new GUIContent(label, tip), m.material.GetFloat(row.name), row.range.x, row.range.y);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(m.material, "调色台 " + row.display);
                        m.material.SetFloat(row.name, f);
                        MaterialChanged(m.material, row.name, MatKind.Float);
                    }
                    break;
                }
                case MatKind.Float:
                {
                    float f = EditorGUILayout.FloatField(new GUIContent(label, tip), m.material.GetFloat(row.name));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(m.material, "调色台 " + row.display);
                        m.material.SetFloat(row.name, f);
                        MaterialChanged(m.material, row.name, MatKind.Float);
                    }
                    break;
                }
                default:
                {
                    Vector4 v = EditorGUILayout.Vector4Field(new GUIContent(label, tip), m.material.GetVector(row.name));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(m.material, "调色台 " + row.display);
                        m.material.SetVector(row.name, v);
                        MaterialChanged(m.material, row.name, MatKind.Vector);
                    }
                    break;
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        m.all = EditorGUILayout.ToggleLeft("显示全部参数（不只是颜色和亮度）", m.all, EditorStyles.miniLabel);
        EditorGUI.indentLevel--;
    }

    void MaterialChanged(Material asset, string property, MatKind kind)
    {
        EditorUtility.SetDirty(asset);
        if (EditorApplication.isPlaying) PushToCopies(asset, property, kind);
        InternalEditorUtility.RepaintAllViews();
    }

    /// <summary>
    /// In Play a stage often draws with run-time copies of a material (the dark-matter toggle's,
    /// the switcher's fade stand-ins): an edit to the asset would not show until the next run.
    /// Copy the one property just edited onto every copy of the asset in the scene.
    /// </summary>
    void PushToCopies(Material asset, string property, MatKind kind)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return;
        var done = new HashSet<Material>();
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null || m == asset || done.Contains(m) || EditorUtility.IsPersistent(m) || !m.HasProperty(property)) continue;
                    bool copy;
                    if (AssetFor(m, out copy) != asset) continue;
                    done.Add(m);
                    switch (kind)
                    {
                        case MatKind.Color: m.SetColor(property, asset.GetColor(property)); break;
                        case MatKind.Vector: m.SetVector(property, asset.GetVector(property)); break;
                        default: m.SetFloat(property, asset.GetFloat(property)); break;
                    }
                }
            }
        }
    }

    // ── Assets drawn whole (the sky profiles) ───────────────────────────────

    readonly Dictionary<Object, SerializedObject> _assetSO = new Dictionary<Object, SerializedObject>();

    void DrawAssetFields(Object asset)
    {
        SerializedObject so;
        if (!_assetSO.TryGetValue(asset, out so) || so.targetObject == null)
        {
            so = new SerializedObject(asset);
            _assetSO[asset] = so;
        }
        so.Update();
        EditorGUI.indentLevel++;
        SerializedProperty it = so.GetIterator();
        bool enter = true;
        while (it.NextVisible(enter))
        {
            enter = false;
            if (it.propertyPath == "m_Script") continue;
            EditorGUILayout.PropertyField(it, true);
        }
        EditorGUI.indentLevel--;
        if (so.ApplyModifiedProperties()) InternalEditorUtility.RepaintAllViews();
    }

    // ── Components ───────────────────────────────────────────────────────────

    // Components that read their colours once rather than every frame, and what that means.
    static readonly Dictionary<string, string> NotLive = new Dictionary<string, string>
    {
        { "AsteroidBelt_NEW", "Play 开始时读一次：改完要重新 Play。编辑模式下不画。" },
        { "EarthSummit_NEW", "接近山顶时读一次（Beacon 除外）：改完要重新 Play 再飞到山顶。编辑模式下不画。" },
        { "DarkMatterMap_NEW", "结尾画地图时读。它画在 HUD 上，不经过调色。" },
        { "MagellanLightPath_NEW", "光束建好时读一次。这是 prefab 资源，两个场景共用。" },
    };

    // Drawn on the HUD, which the grade does not touch: no screen-colour conversion for these.
    static readonly string[] HudTypes = { "DarkMatterMap_NEW", "AbsorberHighlight_NEW", "LineGraphRenderer_NEW" };

    static bool OnHud(Component c)
    {
        return Array.IndexOf(HudTypes, c.GetType().Name) >= 0 || c.GetComponentInParent<Canvas>() != null;
    }

    static readonly string[] CompKeywords = { "bright", "intens", "glow", "bloom", "vignette", "chromatic", "lensdistortion", "exposure", "saturat" };

    /// <summary>A component's colour rows: its Color and Gradient fields, and the floats that set brightness.</summary>
    static CompEntry ComponentEntry(Component c, Transform root)
    {
        var entry = new CompEntry { component = c };
        string where = c.transform == root ? c.gameObject.name : RelativePath(root, c.transform);
        entry.title = where + " › " + c.GetType().Name;

        var so = new SerializedObject(c);
        SerializedProperty it = so.GetIterator();
        bool enter = true;
        int guard = 0;
        while (it.NextVisible(enter) && guard++ < 4000)
        {
            enter = true;
            if (it.propertyPath == "m_Script") { enter = false; continue; }
            if (it.propertyType == SerializedPropertyType.String || it.propertyType == SerializedPropertyType.ObjectReference) { enter = false; continue; }
            // Long arrays (points, keys) hold no colours worth a row each.
            if (it.isArray && it.arraySize > 64) { enter = false; continue; }

            bool take = it.propertyType == SerializedPropertyType.Color || it.propertyType == SerializedPropertyType.Gradient;
            if (!take && it.propertyType == SerializedPropertyType.Float)
            {
                string lower = it.name.ToLowerInvariant();
                foreach (string k in CompKeywords) if (lower.Contains(k)) { take = true; break; }
            }
            if (c is Light && (it.name == "m_Color" || it.name == "m_Intensity")) take = true;

            if (take)
            {
                entry.rows.Add(new CompRow { path = it.propertyPath, label = it.displayName, depth = it.depth });
                if (it.propertyType == SerializedPropertyType.Gradient) enter = false;
            }
        }
        return entry.rows.Count > 0 ? entry : null;
    }

    static string RelativePath(Transform root, Transform t)
    {
        var parts = new List<string>();
        for (Transform x = t; x != null && x != root; x = x.parent) parts.Add(x.name);
        parts.Reverse();
        return string.Join("/", parts.ToArray());
    }

    readonly Dictionary<Component, SerializedObject> _compSO = new Dictionary<Component, SerializedObject>();

    void DrawComponent(CompEntry c)
    {
        if (c.component == null) return;
        string notLive;
        NotLive.TryGetValue(c.component.GetType().Name, out notLive);
        EditorGUILayout.BeginHorizontal();
        c.open = EditorGUILayout.Foldout(c.open, c.title + "　(" + c.rows.Count + ")" + (notLive != null ? "　不实时" : ""), true);
        if (GUILayout.Button("定位", EditorStyles.miniButton, GUILayout.Width(40f)))
        {
            Selection.activeObject = c.component.gameObject;
            EditorGUIUtility.PingObject(c.component.gameObject);
        }
        EditorGUILayout.EndHorizontal();
        if (!c.open) return;

        EditorGUI.indentLevel++;
        if (notLive != null) EditorGUILayout.LabelField(notLive, EditorStyles.wordWrappedMiniLabel);
        DrawRows(c.component, c.rows, null);
        EditorGUI.indentLevel--;
    }

    /// <summary>The rows of one component; with a prefix, only the rows under it (one dive row).</summary>
    void DrawRows(Component component, List<CompRow> rows, string prefix)
    {
        SerializedObject so;
        if (!_compSO.TryGetValue(component, out so) || so.targetObject == null)
        {
            so = new SerializedObject(component);
            _compSO[component] = so;
        }
        so.Update();
        HashSet<string> unused = prefix != null ? UnusedDiveFields(so, prefix) : null;
        bool hud = OnHud(component);

        foreach (CompRow row in rows)
        {
            if (prefix != null && !row.path.StartsWith(prefix, StringComparison.Ordinal)) continue;
            SerializedProperty p = so.FindProperty(row.path);
            if (p == null) continue;
            bool off = unused != null && unused.Contains(p.name);

            string label = row.label;
            string tip = null;
            if (EditorApplication.isPlaying && component is Light && row.path == "m_Intensity")
            {
                label += "　Play 里会被覆盖";
                tip = "世界切换器（WorldSwitcher_NEW）切换时按 Play 开始时的亮度重设灯光。这里改的值停止后会写回场景，但 Play 里切一下层就会被覆盖。";
            }

            if (off)
            {
                label += "　本转场没用";
                tip = "这个转场没打开用到它的功能（例如光晕半径为 0、没有星点），改了看不到。";
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            using (new EditorGUI.DisabledScope(off))
                EditorGUILayout.PropertyField(p, new GUIContent(label, tip), true);
            bool changed = EditorGUI.EndChangeCheck();

            if (p.propertyType == SerializedPropertyType.Color && !hud && !off &&
                GUILayout.Button(new GUIContent("屏", "按想要的屏幕颜色来填（颜色换算）"), EditorStyles.miniButton, GUILayout.Width(26f)))
            {
                SendToConvert(new FillTarget
                {
                    component = component, propertyPath = row.path, hdr = IsHdr(component, row.path),
                    label = component.gameObject.name + " › " + row.label
                }, p.colorValue);
            }
            EditorGUILayout.EndHorizontal();

            if (changed)
            {
                so.ApplyModifiedProperties();
                ColourGradingEdits_NEW.Record(component, row.path, component.gameObject.name + " › " + row.label);
                InternalEditorUtility.RepaintAllViews();
            }
        }
    }

    /// <summary>
    /// The fields of one dive row (LayerDive_NEW.gates[i]) that the row does not use, so they
    /// change nothing: the halo needs a halo radius, the crowd's colours a crowd, the remnant a
    /// collapse, the light a light.
    /// </summary>
    static HashSet<string> UnusedDiveFields(SerializedObject so, string prefix)
    {
        var off = new HashSet<string>();
        SerializedProperty p;
        float haloRadius = (p = so.FindProperty(prefix + "haloRadius")) != null ? p.floatValue : 1f;
        int members = (p = so.FindProperty(prefix + "memberCount")) != null ? p.intValue : 1;
        bool resolve = (p = so.FindProperty(prefix + "resolve")) == null || p.boolValue;
        bool life = (p = so.FindProperty(prefix + "memberLife")) != null && p.boolValue;
        float shapes = (p = so.FindProperty(prefix + "memberShapes")) != null ? p.floatValue : 0f;
        float collapse = (p = so.FindProperty(prefix + "collapse")) != null ? p.floatValue : 0f;
        float light = (p = so.FindProperty(prefix + "lightIntensity")) != null ? p.floatValue : 1f;
        float turnTo = (p = so.FindProperty(prefix + "particleLightTo")) != null ? p.colorValue.a : 0f;

        if (haloRadius <= 0f) { off.Add("haloColor"); off.Add("haloIntensity"); }
        if (members <= 0 || !resolve) { off.Add("memberWarm"); off.Add("memberAccent"); off.Add("lifeFrom"); off.Add("lifeFromAccent"); off.Add("shapeCore"); }
        if (!life) { off.Add("lifeFrom"); off.Add("lifeFromAccent"); }
        if (shapes <= 0f) off.Add("shapeCore");
        if (collapse <= 1f) off.Add("remnantColor");
        if (light <= 0f) { off.Add("lightColor"); off.Add("particleLightTo"); }
        if (turnTo <= 0f) off.Add("particleLightTo");
        return off;
    }

    /// <summary>Whether the field behind a colour property is marked [ColorUsage(_, true)] (HDR).</summary>
    static bool IsHdr(Component component, string propertyPath)
    {
        if (component is Light) return false;
        Type type = component.GetType();
        FieldInfo field = null;
        foreach (string part in propertyPath.Split('.'))
        {
            if (part == "Array" || part.StartsWith("data[", StringComparison.Ordinal)) continue;
            field = FieldIn(type, part);
            if (field == null) return true;   // can't tell: allow HDR, the field clamps if it must
            type = field.FieldType.IsArray ? field.FieldType.GetElementType()
                 : field.FieldType.IsGenericType ? field.FieldType.GetGenericArguments()[0]
                 : field.FieldType;
        }
        if (field == null) return true;
        var usage = (ColorUsageAttribute)Attribute.GetCustomAttribute(field, typeof(ColorUsageAttribute));
        return usage != null && usage.hdr;
    }

    static FieldInfo FieldIn(Type type, string name)
    {
        for (Type t = type; t != null; t = t.BaseType)
        {
            FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (f != null) return f;
        }
        return null;
    }

    // ── Play mode helpers ────────────────────────────────────────────────────

    void JumpTo(Stage stage)
    {
        Component jump = FindInScene("LayerDebugJump_NEW");
        if (jump == null)
        {
            ShowNotification(new GUIContent("场景里没有 LayerDebugJump_NEW"));
            return;
        }
        MethodInfo m = jump.GetType().GetMethod("JumpTo", BindingFlags.Instance | BindingFlags.Public, null, new[] { typeof(int) }, null);
        if (m == null) return;
        m.Invoke(jump, new object[] { stage.jump });
    }

    /// <summary>Re-apply the current layer's sky (NebulaResponder_NEW.Apply, which is protected).</summary>
    void ReapplySky(Stage stage)
    {
        Component state = FindInScene("LayerState_NEW");
        Component nebula = FindInScene("NebulaResponder_NEW");
        if (state == null || nebula == null) return;

        PropertyInfo currentProp = state.GetType().GetProperty("Current", BindingFlags.Instance | BindingFlags.Public);
        object current = currentProp != null ? currentProp.GetValue(state, null) : null;
        if (current == null) return;

        FieldInfo idField = current.GetType().GetField("layerId");
        string currentId = idField != null ? idField.GetValue(current) as string : null;
        if (currentId != stage.id)
        {
            ShowNotification(new GUIContent("现在在 " + currentId + "，先跳到 " + stage.name));
            return;
        }

        foreach (MethodInfo m in nebula.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            ParameterInfo[] ps = m.GetParameters();
            if (m.Name == "Apply" && ps.Length == 1 && ps[0].ParameterType.IsInstanceOfType(current))
            {
                m.Invoke(nebula, new[] { current });
                return;
            }
        }
    }

    /// <summary>The first component of the named type in the active scene, active or not.</summary>
    static Component FindInScene(string typeName)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) return null;
        foreach (GameObject go in scene.GetRootGameObjects())
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null && mb.GetType().Name == typeName) return mb;
        return null;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // 转场与光 — the dives, the photon and its trail
    // ═════════════════════════════════════════════════════════════════════════

    CompEntry _transitions;
    List<CompEntry> _photon;
    GameObject _player;
    readonly Dictionary<int, bool> _diveOpen = new Dictionary<int, bool>();

    static readonly Dictionary<string, string> DiveNames = new Dictionary<string, string>
    {
        { "Macro", "离开类星体 → 早期宇宙网" },
        { "Micro", "进入第一个星系" },
        { "CosmicWeb", "离开第一个星系 → 宇宙网" },
        { "MilkyWay", "进入银河" },
        { "SolarSystem", "进入太阳系" },
    };

    void DrawTransitions()
    {
        if (_transitions == null)
        {
            Component dive = FindInScene("LayerDive_NEW");
            _transitions = dive != null ? ComponentEntry(dive, dive.transform) : null;

            _photon = new List<CompEntry>();
            GameObject player = null;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.IsValid())
                foreach (GameObject go in scene.GetRootGameObjects())
                    if (go.name == "Player") { player = go; break; }
            // Only the trail's look: the other colour fields under the Player are debug gizmos,
            // the HUD, or trail colours the soft beam ignores.
            _player = player;
            if (player != null)
                foreach (MonoBehaviour mb in player.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb != null && mb.GetType().Name == "TrailLook_NEW")
                    {
                        CompEntry e = ComponentEntry(mb, player.transform);
                        if (e != null) _photon.Add(e);
                    }
        }

        if (GUILayout.Button("刷新", GUILayout.Width(130f))) { ClearCaches(); GUIUtility.ExitGUI(); }

        Header("转场（LayerDive_NEW）");
        if (_transitions == null || _transitions.component == null)
        {
            EditorGUILayout.HelpBox("这个场景里没有 LayerDive_NEW（只有旅程场景有）。", MessageType.Info);
        }
        else
        {
            EditorGUILayout.LabelField("颜色在转场进行时每一帧都读，Play 里改了在转场里马上看到。Peak 开头的三个（转场最强时临时加的泛光、暗角、色差；总体的泛光是 0.8）" +
                                       "在转场开始时读一次，改了要等下一次经过这个转场。墙上（Vizlab）暗角和色差会被关掉。", EditorStyles.wordWrappedMiniLabel);
            var so = new SerializedObject(_transitions.component);
            SerializedProperty gates = so.FindProperty("gates");
            int count = gates != null && gates.isArray ? gates.arraySize : 0;
            for (int i = 0; i < count; i++)
            {
                SerializedProperty row = gates.GetArrayElementAtIndex(i);
                SerializedProperty to = row.FindPropertyRelative("toLayerId");
                string id = to != null ? to.stringValue : "?";
                string name;
                if (!DiveNames.TryGetValue(id, out name)) name = "进入 " + id;

                bool open;
                _diveOpen.TryGetValue(i, out open);
                open = EditorGUILayout.Foldout(open, name + "　(" + id + ")", true);
                _diveOpen[i] = open;
                if (!open) continue;

                EditorGUI.indentLevel++;
                DrawRows(_transitions.component, _transitions.rows, row.propertyPath + ".");
                EditorGUI.indentLevel--;
            }
        }

        Header("光和轨迹（Player）");
        EditorGUILayout.LabelField("轨迹上光谱的颜色是程序按波长算的。光束的亮度、饱和度在轨迹材质 Custom_PhotonTrail 上：它嵌在场景里（两个场景各一份，要分别改），" +
                                   "在 Player/Trail 的 Trail Renderer 里，Play 里画的是它的副本。", EditorStyles.wordWrappedMiniLabel);
        if (_player != null)
        {
            Transform trail = _player.transform.Find("Trail");
            if (trail != null && GUILayout.Button("定位 Player/Trail", GUILayout.Width(160f)))
            {
                Selection.activeObject = trail.gameObject;
                EditorGUIUtility.PingObject(trail.gameObject);
            }
        }
        if (_photon == null || _photon.Count == 0) EditorGUILayout.HelpBox("场景里没有 Player，或者它上面没有 TrailLook_NEW。", MessageType.Info);
        else foreach (CompEntry e in _photon) DrawComponent(e);

        DrawSceneFooter();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Shared footer: Play-mode changes and the twin scene
    // ═════════════════════════════════════════════════════════════════════════

    void DrawSceneFooter()
    {
        Header("场景组件的修改");
        bool keep = EditorGUILayout.ToggleLeft("Play 里在这里改的组件颜色，停止后自动写回场景", ColourGradingEdits_NEW.KeepPlayChanges);
        if (keep != ColourGradingEdits_NEW.KeepPlayChanges) ColourGradingEdits_NEW.KeepPlayChanges = keep;

        if (!string.IsNullOrEmpty(ColourGradingEdits_NEW.LastReport))
            EditorGUILayout.HelpBox(ColourGradingEdits_NEW.LastReport, MessageType.None);

        Scene scene = SceneManager.GetActiveScene();
        string twin = ColourGradingEdits_NEW.TwinOf(scene.path);
        if (twin == null) return;

        // The list as it stood at Layout: an edit made further up this pass (a colour picker's
        // ExecuteCommand) shows on the next one.
        if (_layoutPass || _footer == null)
        {
            _footer = new List<ColourGradingEdits_NEW.Edit>();
            foreach (ColourGradingEdits_NEW.Edit e in ColourGradingEdits_NEW.Edits)
                if (!e.synced && !e.duringPlay && e.scenePath == scene.path) _footer.Add(e);
        }
        int pending = _footer.Count;
        string twinName = System.IO.Path.GetFileNameWithoutExtension(twin);
        EditorGUILayout.LabelField("Vizlab 和 PC 两个场景要保持一样。材质、天空、Profile 是共用资源，不用同步；组件上的颜色要同步。" +
                                   "不要用 Refresh PC Scenes（会清掉 PC 场景里单独做的东西）。", EditorStyles.wordWrappedMiniLabel);

        if (pending == 0)
        {
            EditorGUILayout.LabelField("没有要同步到 " + twinName + " 的修改。", EditorStyles.miniLabel);
            return;
        }

        foreach (ColourGradingEdits_NEW.Edit e in _footer)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("· " + e.label, EditorStyles.miniLabel);
            if (GUILayout.Button("不同步", EditorStyles.miniButton, GUILayout.Width(50f)))
            {
                ColourGradingEdits_NEW.Forget(e);
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndHorizontal();
        }

        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("把这 " + pending + " 处同步到 " + twinName + " 并保存它") &&
                EditorUtility.DisplayDialog("调色台", "会把这些颜色写到 " + twinName + " 里同样的物体上并保存它（没打开的话在后台打开，保存后关掉；" +
                                            "已经打开且有没保存的修改就不做）。当前场景不受影响。", "同步", "取消"))
            {
                string report = ColourGradingEdits_NEW.SyncToTwin(scene.path);
                ShowNotification(new GUIContent(report));
                GUIUtility.ExitGUI();
            }
        }
    }

    List<ColourGradingEdits_NEW.Edit> _footer;

    static void Header(string text)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }
}
