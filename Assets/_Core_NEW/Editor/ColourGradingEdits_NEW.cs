using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The scene-component colours changed through the Colour Grading window
/// (ColourGradingWindow_NEW), so that they can outlive Play mode and reach the twin scene.
///
/// KEPT FROM PLAY. A component changed in Play loses the change when Play stops; the colour
/// guide used to say Copy Component before stopping, Paste Component Values after. Here,
/// every property changed through the window during Play is remembered as it was set, and
/// written back into the scene once it is in edit mode again (undoable; the scene is left
/// unsaved). The value as set, not as Play left it: a light's intensity, say, is faded to
/// nothing by WorldSwitcher_NEW when its stage is hidden, and that is not the artist's value.
/// Only those properties: whatever scripts changed at run time stays behind.
///
/// TO THE TWIN. Vizlab_Journey and PC_Journey (and Vizlab_tut and PC_Tutorial) hold the same
/// objects and must stay the same. Refresh PC Scenes copies one over the other whole, which
/// wipes anything made in the PC copy, so it is not used for colours. Instead the properties
/// changed here are copied, one by one, onto the same objects in the twin scene, which is
/// opened alongside, saved and closed again.
///
/// Everything is kept in SessionState, so it survives the domain reload going into Play.
/// </summary>
[InitializeOnLoad]
public static class ColourGradingEdits_NEW
{
    /// <summary>One property of one component, found again by where it sits in its scene.</summary>
    [Serializable]
    public class Edit
    {
        public string scenePath;
        public string objectPath;     // "Root#0/Child#3": names and sibling indices from the root
        public string componentType;  // assembly-qualified
        public int componentIndex;    // among that object's components of that type
        public string propertyPath;
        public string label;
        public bool duringPlay;
        public bool synced;
        public Value captured;        // read as Play stopped
    }

    /// <summary>A property's value, for the kinds of property a colour row has.</summary>
    [Serializable]
    public class Value
    {
        // JsonUtility cannot store null: an empty Value comes back instead, so say so.
        public bool valid;
        public SerializedPropertyType type;
        public Color color;
        public float number;
        public int integer;
        public bool flag;
        public Vector4 vector;
        public GradientMode gradientMode;
        public Color[] gradientColors = new Color[0];
        public float[] gradientColorTimes = new float[0];
        public float[] gradientAlphas = new float[0];
        public float[] gradientAlphaTimes = new float[0];
    }

    [Serializable]
    class Store
    {
        public List<Edit> edits = new List<Edit>();
        public bool keepPlayChanges = true;
        public string lastReport = "";
    }

    const string Key = "JourneyNEW.ColourGrading.Edits";
    static Store _store;

    static ColourGradingEdits_NEW()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    static Store Data
    {
        get
        {
            if (_store != null) return _store;
            string json = SessionState.GetString(Key, "");
            _store = string.IsNullOrEmpty(json) ? new Store() : (JsonUtility.FromJson<Store>(json) ?? new Store());
            return _store;
        }
    }

    static void Save()
    {
        SessionState.SetString(Key, JsonUtility.ToJson(Data));
    }

    public static bool KeepPlayChanges
    {
        get { return Data.keepPlayChanges; }
        set { Data.keepPlayChanges = value; Save(); }
    }

    /// <summary>What happened last time Play stopped, or a twin was synced, for the window to show.</summary>
    public static string LastReport { get { return Data.lastReport; } }

    public static IList<Edit> Edits { get { return Data.edits; } }

    /// <summary>Edits made in edit mode (or kept from Play) not yet copied to the twin scene.</summary>
    public static int PendingTwin(string scenePath)
    {
        int n = 0;
        foreach (Edit e in Data.edits)
            if (!e.synced && !e.duringPlay && e.scenePath == scenePath) n++;
        return n;
    }

    // ── Recording ────────────────────────────────────────────────────────────

    /// <summary>Note that <paramref name="propertyPath"/> of <paramref name="component"/> was changed through the window.</summary>
    public static void Record(Component component, string propertyPath, string label)
    {
        if (component == null || string.IsNullOrEmpty(propertyPath)) return;
        Scene scene = component.gameObject.scene;
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.path)) return;

        Type type = component.GetType();
        Component[] same = component.GetComponents(type);
        var edit = new Edit
        {
            scenePath = scene.path,
            objectPath = PathOf(component.transform),
            componentType = type.AssemblyQualifiedName,
            componentIndex = Array.IndexOf(same, component),
            propertyPath = propertyPath,
            label = label,
            duringPlay = EditorApplication.isPlaying
        };

        // In Play, the value as the artist set it, now: by the time Play stops a script may
        // have moved it (WorldSwitcher_NEW fades the lights of a hidden stage to nothing).
        if (edit.duringPlay)
        {
            SerializedProperty p = new SerializedObject(component).FindProperty(propertyPath);
            edit.captured = p != null ? Read(p) : null;
        }

        // One entry per property; a later change replaces an earlier one.
        Data.edits.RemoveAll(e => SameProperty(e, edit) && e.duringPlay == edit.duringPlay);
        Data.edits.Add(edit);
        Save();
    }

    static bool SameProperty(Edit a, Edit b)
    {
        return a.scenePath == b.scenePath && a.objectPath == b.objectPath && a.componentType == b.componentType &&
               a.componentIndex == b.componentIndex && a.propertyPath == b.propertyPath;
    }

    public static void Forget(Edit edit)
    {
        Data.edits.Remove(edit);
        Save();
    }

    public static void ForgetSynced()
    {
        Data.edits.RemoveAll(e => e.synced);
        Save();
    }

    // ── Play mode ────────────────────────────────────────────────────────────

    static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingPlayMode) CaptureFromPlay();
        else if (change == PlayModeStateChange.EnteredEditMode) RestoreAfterPlay();
    }

    /// <summary>
    /// As Play stops: only for a property whose value could not be read when it was set (it is
    /// normally kept then, see Record), read it now, while the component still exists.
    /// </summary>
    static void CaptureFromPlay()
    {
        foreach (Edit e in Data.edits)
        {
            if (!e.duringPlay || (e.captured != null && e.captured.valid)) continue;
            Component c = Find(e, SceneManager.GetSceneByPath(e.scenePath));
            if (c == null) continue;
            var so = new SerializedObject(c);
            SerializedProperty p = so.FindProperty(e.propertyPath);
            if (p != null) e.captured = Read(p);
        }
        Save();
    }

    /// <summary>Back in edit mode: write what Play left into the scene, if asked to.</summary>
    static void RestoreAfterPlay()
    {
        var played = Data.edits.FindAll(e => e.duringPlay);
        if (played.Count == 0) return;

        int kept = 0, lost = 0;
        if (Data.keepPlayChanges)
        {
            Undo.SetCurrentGroupName("Keep colour changes from Play");
            int group = Undo.GetCurrentGroup();
            foreach (Edit e in played)
            {
                Component c = e.captured != null && e.captured.valid ? Find(e, SceneManager.GetSceneByPath(e.scenePath)) : null;
                if (c == null) { lost++; continue; }

                var so = new SerializedObject(c);
                SerializedProperty p = so.FindProperty(e.propertyPath);
                if (p == null || !Write(p, e.captured)) { lost++; continue; }
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
                kept++;

                // Now an edit-mode change like any other, still to go to the twin scene; it
                // replaces any earlier one of the same property.
                Edit kept_ = e;
                Data.edits.RemoveAll(x => x != kept_ && !x.duringPlay && SameProperty(x, kept_));
                e.duringPlay = false;
                e.synced = false;
                e.captured = null;
            }
            Undo.CollapseUndoOperations(group);
        }

        Data.edits.RemoveAll(e => e.duringPlay);
        Data.lastReport = Data.keepPlayChanges
            ? "Play 里改的 " + kept + " 处颜色已写回场景" + (lost > 0 ? "（" + lost + " 处没找到）" : "") + "。记得保存场景。"
            : "Play 里改的颜色没有保留（“保留 Play 里的修改”是关的）。";
        Save();
        if (kept > 0 || lost > 0) Debug.Log("[ColourGrading_NEW] " + Data.lastReport);
    }

    // ── The twin scene ──────────────────────────────────────────────────────

    /// <summary>The scene kept identical to <paramref name="scenePath"/>, or null.</summary>
    public static string TwinOf(string scenePath)
    {
        if (string.IsNullOrEmpty(scenePath)) return null;
        string dir = System.IO.Path.GetDirectoryName(scenePath).Replace('\\', '/');
        string name = System.IO.Path.GetFileNameWithoutExtension(scenePath);
        string twin = null;
        if (name == "Vizlab_Journey") twin = "PC_Journey";
        else if (name == "PC_Journey") twin = "Vizlab_Journey";
        else if (name == "Vizlab_tut") twin = "PC_Tutorial";
        else if (name == "PC_Tutorial") twin = "Vizlab_tut";
        if (twin == null) return null;
        string path = dir + "/" + twin + ".unity";
        return System.IO.File.Exists(path) ? path : null;
    }

    /// <summary>
    /// Copy every pending edit of <paramref name="scenePath"/> onto the same objects in its twin
    /// scene, and save the twin. Edit mode only. Returns a line saying what happened.
    /// </summary>
    public static string SyncToTwin(string scenePath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "Play 模式下不能同步。";
        string twinPath = TwinOf(scenePath);
        if (twinPath == null) return "这个场景没有对应的 Vizlab / PC 场景。";

        Scene source = SceneManager.GetSceneByPath(scenePath);
        if (!source.IsValid() || !source.isLoaded) return "先打开 " + scenePath + "。";

        Scene twin = SceneManager.GetSceneByPath(twinPath);
        bool opened = false;
        if (twin.IsValid() && twin.isLoaded)
        {
            // Open already: saving it would save whatever else was changed in it too.
            if (twin.isDirty)
                return System.IO.Path.GetFileNameWithoutExtension(twinPath) + " 已经打开，而且有没保存的修改：先保存或关掉它，再同步。";
        }
        else
        {
            twin = EditorSceneManager.OpenScene(twinPath, OpenSceneMode.Additive);
            opened = true;
        }

        int copied = 0;
        var missing = new List<string>();
        var done = new List<Edit>();
        foreach (Edit e in Data.edits)
        {
            if (e.synced || e.duringPlay || e.scenePath != scenePath) continue;

            Component from = Find(e, source);
            Component to = Find(e, twin);
            if (from == null || to == null)
            {
                missing.Add(e.label);
                continue;
            }

            var src = new SerializedObject(from);
            SerializedProperty p = src.FindProperty(e.propertyPath);
            var dst = new SerializedObject(to);
            if (p == null || dst.FindProperty(e.propertyPath) == null)
            {
                missing.Add(e.label);
                continue;
            }

            // Opened here, it is saved and closed straight after: no undo to keep. Open already
            // (and saved), the change can be undone there like any other.
            if (!opened) Undo.RecordObject(to, "Copy colours from " + source.name);
            dst.CopyFromSerializedProperty(p);
            dst.ApplyModifiedPropertiesWithoutUndo();
            done.Add(e);
            copied++;
        }

        string twinName = System.IO.Path.GetFileNameWithoutExtension(twinPath);
        bool saved = true;
        if (copied > 0)
        {
            EditorSceneManager.MarkSceneDirty(twin);
            saved = EditorSceneManager.SaveScene(twin);
        }

        if (!saved)
        {
            // Keep the scene open with the colours in it, and the edits pending, so nothing is lost.
            Data.lastReport = "没能保存 " + twinName + "（文件是不是只读或被占用？）。颜色已经写进打开着的 " + twinName +
                              "，修好后在那里手动保存；这些修改还留在待同步的列表里。";
            Save();
            return Data.lastReport;
        }

        if (opened) EditorSceneManager.CloseScene(twin, true);
        foreach (Edit e in done) e.synced = true;

        Data.lastReport = "已把 " + copied + " 处颜色同步到 " + twinName + " 并保存" +
                          (missing.Count > 0 ? "；没找到：" + string.Join("、", missing.ToArray()) : "") + "。";
        Data.edits.RemoveAll(x => x.synced);
        Save();
        return Data.lastReport;
    }

    // ── Finding things again ────────────────────────────────────────────────

    /// <summary>"Name#siblingIndex" from the root down, so two children of the same name are told apart.</summary>
    public static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (Transform x = t; x != null; x = x.parent)
            parts.Add(x.name + "#" + x.GetSiblingIndex());
        parts.Reverse();
        return string.Join("/", parts.ToArray());
    }

    /// <summary>The transform at <paramref name="path"/> in <paramref name="scene"/>: by index, checked by name; by name if the index has moved.</summary>
    public static Transform FindPath(Scene scene, string path)
    {
        if (!scene.IsValid() || !scene.isLoaded || string.IsNullOrEmpty(path)) return null;
        string[] parts = path.Split('/');

        Transform current = null;
        for (int i = 0; i < parts.Length; i++)
        {
            string name;
            int index;
            Split(parts[i], out name, out index);

            Transform next = null;
            if (i == 0)
            {
                GameObject[] roots = scene.GetRootGameObjects();
                foreach (GameObject r in roots)
                    if (r.transform.GetSiblingIndex() == index && r.name == name) { next = r.transform; break; }
                if (next == null)
                    foreach (GameObject r in roots)
                        if (r.name == name) { next = r.transform; break; }
            }
            else
            {
                if (index >= 0 && index < current.childCount && current.GetChild(index).name == name) next = current.GetChild(index);
                else
                    for (int k = 0; k < current.childCount; k++)
                        if (current.GetChild(k).name == name) { next = current.GetChild(k); break; }
            }

            if (next == null) return null;
            current = next;
        }
        return current;
    }

    static void Split(string part, out string name, out int index)
    {
        int hash = part.LastIndexOf('#');
        index = -1;
        name = part;
        if (hash < 0) return;
        int parsed;
        if (int.TryParse(part.Substring(hash + 1), out parsed))
        {
            index = parsed;
            name = part.Substring(0, hash);
        }
    }

    static Component Find(Edit e, Scene scene)
    {
        Transform t = FindPath(scene, e.objectPath);
        if (t == null) return null;
        Type type = Type.GetType(e.componentType);
        if (type == null) return null;
        Component[] same = t.GetComponents(type);
        return e.componentIndex >= 0 && e.componentIndex < same.Length ? same[e.componentIndex] : null;
    }

    // ── Values ──────────────────────────────────────────────────────────────

    // SerializedProperty.gradientValue is internal before Unity 2022.1.
    static readonly PropertyInfo GradientValue =
        typeof(SerializedProperty).GetProperty("gradientValue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    public static Value Read(SerializedProperty p)
    {
        var v = new Value { valid = true, type = p.propertyType };
        switch (p.propertyType)
        {
            case SerializedPropertyType.Color: v.color = p.colorValue; break;
            case SerializedPropertyType.Float: v.number = p.floatValue; break;
            case SerializedPropertyType.Integer: v.integer = p.intValue; break;
            case SerializedPropertyType.Enum: v.integer = p.enumValueIndex; break;
            case SerializedPropertyType.Boolean: v.flag = p.boolValue; break;
            case SerializedPropertyType.Vector2: v.vector = p.vector2Value; break;
            case SerializedPropertyType.Vector3: v.vector = p.vector3Value; break;
            case SerializedPropertyType.Vector4: v.vector = p.vector4Value; break;
            case SerializedPropertyType.Gradient:
                Gradient g = GradientValue != null ? GradientValue.GetValue(p, null) as Gradient : null;
                if (g == null) return null;
                v.gradientMode = g.mode;
                GradientColorKey[] ck = g.colorKeys;
                GradientAlphaKey[] ak = g.alphaKeys;
                v.gradientColors = new Color[ck.Length];
                v.gradientColorTimes = new float[ck.Length];
                for (int i = 0; i < ck.Length; i++) { v.gradientColors[i] = ck[i].color; v.gradientColorTimes[i] = ck[i].time; }
                v.gradientAlphas = new float[ak.Length];
                v.gradientAlphaTimes = new float[ak.Length];
                for (int i = 0; i < ak.Length; i++) { v.gradientAlphas[i] = ak[i].alpha; v.gradientAlphaTimes[i] = ak[i].time; }
                break;
            default:
                return null;
        }
        return v;
    }

    public static bool Write(SerializedProperty p, Value v)
    {
        if (v == null || !v.valid || p.propertyType != v.type) return false;
        switch (v.type)
        {
            case SerializedPropertyType.Color: p.colorValue = v.color; return true;
            case SerializedPropertyType.Float: p.floatValue = v.number; return true;
            case SerializedPropertyType.Integer: p.intValue = v.integer; return true;
            case SerializedPropertyType.Enum: p.enumValueIndex = v.integer; return true;
            case SerializedPropertyType.Boolean: p.boolValue = v.flag; return true;
            case SerializedPropertyType.Vector2: p.vector2Value = v.vector; return true;
            case SerializedPropertyType.Vector3: p.vector3Value = v.vector; return true;
            case SerializedPropertyType.Vector4: p.vector4Value = v.vector; return true;
            case SerializedPropertyType.Gradient:
                if (GradientValue == null || !GradientValue.CanWrite) return false;
                var ck = new GradientColorKey[v.gradientColors.Length];
                for (int i = 0; i < ck.Length; i++) ck[i] = new GradientColorKey(v.gradientColors[i], v.gradientColorTimes[i]);
                var ak = new GradientAlphaKey[v.gradientAlphas.Length];
                for (int i = 0; i < ak.Length; i++) ak[i] = new GradientAlphaKey(v.gradientAlphas[i], v.gradientAlphaTimes[i]);
                var g = new Gradient { mode = v.gradientMode };
                g.SetKeys(ck, ak);
                GradientValue.SetValue(p, g, null);
                return true;
        }
        return false;
    }
}
