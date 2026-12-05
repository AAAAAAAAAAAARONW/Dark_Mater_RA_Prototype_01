using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The ending's one science beat: the forest is a map of the dark matter along the light's path.
///
/// Once EarthEnding_NEW has grown the spectrum to the middle of the screen, this lifts it up and
/// draws the light's line of sight beneath it, on the same horizontal scale: the quasar under its
/// own Lyman-alpha peak, the way toward Earth off to the left. Then, one by one, starting with the
/// one nearest the quasar (the first the light met), each line drops a thread down to the path,
/// and a small dim cloud of gas appears where it lands. Last, a faint haze fades in around the
/// gas, densest where the lines crowd: the dark matter the gas gathers along.
///
/// THE LINES ARE THE BAKE'S. They are the deepest dips in the arrival frame's Lyman-alpha
/// transmission (BakedSpectrumData_NEW.SampleFinal), found on the bar as it is drawn now (the
/// arrival zoom included), so each thread starts on a dip the visitor can see. A line at
/// observed wavelength λ was cut by gas at z = λ / 1216 Å - 1, and on this log axis the path is
/// drawn so that that gas sits straight below its line. The haze is the same transmission,
/// smoothed: where more light was taken, more gas, more dark matter. Its strands are drawn, not
/// measured; only where it is dense comes from the data.
///
/// THE VOICE. Says its own line (J6_4) as it starts; EarthEnding_NEW says Closing once this is
/// Finished.
///
/// THE LOOK (1 Dec). The dark matter is drawn like the journey's hydrogen clouds: a violet core
/// falling off through deep purple into black, with soft noise-eroded edges, alpha blended so it
/// darkens and tints what is behind rather than glowing. The empty space right of the quasar
/// (under the spectrum's plain continuum) holds a column of short science notes that come in
/// step by step; the spectrum gets two labels of its own (the forest, the quasar's peak).
///
/// THE CALLOUTS (1 Dec). Arrows name the three things on the picture, following one line through:
/// "Absorption line" points at its dip on the spectrum as drawn, "Hydrogen cloud" at the gas that
/// dip came from (its thread drawn brighter, so the two read as one), "Dark matter" at the haze
/// where it is densest.
///
/// Drawn on the HUD's own canvas, between the ending's backdrop and the spectrum, so on the wall
/// it is the wall's own like the bar. Put it beside EarthEnding_NEW; the ending starts it.
/// </summary>
[DisallowMultipleComponent]
[HierarchyBadge_NEW("DM MAP", "#7A8CC8")]
public class DarkMatterMap_NEW : MonoBehaviour
{
    [Tooltip("Off: the ending goes straight from the spectrum to Closing, as before.")]
    [SerializeField] bool play = true;

    [Header("Voice")]
    [Tooltip("Said as the map starts (J6_4).")]
    [SerializeField] AudioClip line;

    [Header("Layout (fractions of the screen)")]
    [Tooltip("Where the spectrum moves to, to make room for the path: x min, y min, x max, y max.")]
    [SerializeField] Vector4 spectrumRect = new Vector4(0.06f, 0.5f, 0.94f, 0.86f);

    [Tooltip("Height of the path across the screen.")]
    [Range(0f, 1f)] [SerializeField] float pathY = 0.28f;

    [Tooltip("How far the dark matter reaches above and below the path.")]
    [Range(0.02f, 0.4f)] [SerializeField] float hazeHalfHeight = 0.15f;

    [Header("Lines")]
    [Tooltip("Most lines that drop to the path. The deepest are taken.")]
    [Range(4, 120)] [SerializeField] int maxLines = 36;

    [Tooltip("Least depth (1 - transmission) for a dip to count as a line.")]
    [Range(0f, 1f)] [SerializeField] float minDepth = 0.4f;

    [Tooltip("Closest two lines may be, as a fraction of the bar.")]
    [Range(0f, 0.05f)] [SerializeField] float minSeparation = 0.008f;

    [Header("Look")]
    [SerializeField] Color threadColour = new Color(1f, 1f, 1f, 0.35f);
    [SerializeField] Color pathColour = new Color(1f, 1f, 1f, 0.55f);
    [Tooltip("Dim, fuzzy gas: alpha blended, never glowing.")]
    [SerializeField] Color gasColour = new Color(0.76f, 0.38f, 0.64f, 0.8f);
    [Header("Dark matter (violet core, black edge)")]
    [Tooltip("The densest dark matter.")]
    [SerializeField] Color darkMatterCore = new Color(0.62f, 0.32f, 0.92f, 1f);
    [Tooltip("Between the core and the edge.")]
    [SerializeField] Color darkMatterMid = new Color(0.28f, 0.08f, 0.42f, 1f);
    [Tooltip("The thin outskirts: near black, so the haze fades into the dark instead of ending.")]
    [SerializeField] Color darkMatterEdge = new Color(0.02f, 0f, 0.04f, 1f);
    [Range(0f, 1f)] [SerializeField] float darkMatterOpacity = 0.95f;
    [Tooltip("How much the gas-like noise breaks up the haze (0 = smooth).")]
    [Range(0f, 1f)] [SerializeField] float darkMatterNoise = 0.55f;
    [Header("Voids on the path")]
    [Tooltip("Where the path runs through a void (a wide gap between lines), clear the dark matter along " +
             "the line there, so the voids above and below open into each other through the line.")]
    [SerializeField] bool carveVoids = true;
    [Tooltip("The path is in a void in every gap between neighbouring lines at least this wide, as a " +
             "fraction of the bar. Smaller = more voids on the line.")]
    [Range(0.005f, 0.2f)] [SerializeField] float minVoidGap = 0.045f;
    [Tooltip("Dark matter kept round each line's gas, as a fraction of the bar.")]
    [Range(0f, 0.02f)] [SerializeField] float voidMargin = 0.003f;
    [SerializeField] Color quasarColour = new Color(1f, 0.96f, 0.82f, 1f);
    [SerializeField] Color labelColour = new Color(1f, 1f, 1f, 0.7f);
    [Tooltip("Thread width, as a fraction of the screen's height.")]
    [SerializeField] float threadWidth = 0.0022f;
    [Tooltip("Gas cloud size for the shallowest and deepest line, fractions of the screen's height.")]
    [SerializeField] Vector2 gasSize = new Vector2(0.014f, 0.034f);
    [Tooltip("Label size, as a fraction of the screen's height.")]
    [SerializeField] float labelSize = 0.024f;
    [SerializeField] string quasarLabel = "Quasar";
    [SerializeField] string earthLabel = "Earth";
    [SerializeField] string darkMatterLabel = "Dark matter";

    [Header("Science notes")]
    [Tooltip("The column of notes right of the quasar, and the two labels on the spectrum.")]
    [SerializeField] bool scienceNotes = true;
    [SerializeField] string forestLabel = "Lyman-alpha forest: one dip per cloud of hydrogen";
    [SerializeField] string peakLabel = "The quasar's own Lyman-alpha light";
    [Tooltip("Shown one by one, top to bottom: after the path, as the threads drop, as the dark matter comes in, at the end.")]
    [SerializeField] string[] notes =
    {
        "Hydrogen absorbs at one wavelength: Lyman-alpha, 121.6 nm.",
        "The universe stretches light as it travels. Gas nearer the quasar left its line at a redder wavelength, so each dip's place on the graph is that cloud's place along the way.",
        "Gas gathers where gravity pulls it. Most of that gravity comes from dark matter, which we cannot see.",
        "Where the lines crowd, dark matter is densest. About 85% of all matter is dark.",
    };
    [Header("Callouts (arrows)")]
    [SerializeField] bool callouts = true;
    [SerializeField] string dipCallout = "Absorption line";
    [SerializeField] string cloudCallout = "Hydrogen cloud";
    [SerializeField] string darkMatterCallout = "Dark matter";
    [Tooltip("Points at the emptiest stretch of the path: few or no lines, little gas, little dark matter.")]
    [SerializeField] string voidCallout = "Void";

    [Header("Legend (right of the quasar)")]
    [Tooltip("A key to the picture in the space right of the quasar. Off by default (2 Dec): too much to " +
             "read; the voice carries it instead.")]
    [SerializeField] bool showLegend = false;
    [SerializeField] string legendTitle = "Key";
    [SerializeField] string legendLine = "Absorption line: light taken out by one cloud";
    [SerializeField] string legendGas = "Hydrogen cloud";
    [Tooltip("Dark matter gives no light: the purple is drawn in, its strength standing for how much more than usual there is.")]
    [SerializeField] string legendDarkMatterShort = "Dark matter (invisible, drawn in)";
    [SerializeField] string legendVoid = "Void: almost empty space";
    [SerializeField] string legendQuasar = "Quasar: where the light set out";
    [Tooltip("Legend text size, as a fraction of the screen's height.")]
    [SerializeField] float legendSize = 0.019f;
    [Tooltip("The science notes as text, in place of the legend.")]
    [SerializeField] bool showNotes = false;
    [SerializeField] Color calloutColour = new Color(1f, 1f, 1f, 0.92f);
    [Tooltip("Callout text size, as a fraction of the screen's height.")]
    [SerializeField] float calloutSize = 0.021f;
    [Tooltip("Arrow line width, as a fraction of the screen's height.")]
    [SerializeField] float arrowWidth = 0.0025f;
    [Tooltip("The one line the callouts follow, its thread drawn this much brighter.")]
    [SerializeField] Color featuredThread = new Color(1f, 1f, 1f, 0.95f);

    [Tooltip("Note text size, as a fraction of the screen's height.")]
    [SerializeField] float noteSize = 0.018f;
    [SerializeField] Color noteColour = new Color(1f, 1f, 1f, 0.78f);
    [SerializeField] Color noteAccent = new Color(0.62f, 0.32f, 0.92f, 0.9f);
    [Tooltip("Seconds each note takes to come in.")]
    [SerializeField] float noteSeconds = 0.8f;
    [Tooltip("Seconds the last note stays before the map counts as done.")]
    [SerializeField] float readSeconds = 5f;

    [Header("Timing (seconds from the start)")]
    [SerializeField] float moveSeconds = 1.5f;
    [SerializeField] float pathAt = 0.6f;
    [SerializeField] float lineAt = 1f;
    [SerializeField] float dropAt = 1.8f;
    [Tooltip("Seconds from the first thread starting to the last.")]
    [SerializeField] float dropSpread = 3.5f;
    [SerializeField] float dropSeconds = 0.5f;
    [Tooltip("Time it to \"Gas gathers where dark matter is\".")]
    [SerializeField] float hazeAt = 6.5f;
    [SerializeField] float hazeSeconds = 3f;
    [Tooltip("Longest wait for the line to finish before the map counts as done anyway.")]
    [SerializeField] float maxVoiceWaitSeconds = 30f;

    [Header("Wiring (found if empty)")]
    [SerializeField] BakedSpectrumSource_NEW source;
    [SerializeField] JourneyVoiceOver_NEW voiceOver;

    [SerializeField] bool debugLog = false;

    // ── State ───────────────────────────────────────────────────────────────

    struct Line { public float t, depth, startAt; public Image thread, gas; }

    readonly List<Line> _lines = new List<Line>();
    RectTransform _panel, _root, _graph, _overlay, _front;
    bool _frontMode;   // Place() puts new parts on _front, over the spectrum's panel
    Vector2 _panelMinFrom, _panelMaxFrom;
    Image _path, _quasar;
    RawImage _haze;
    Texture2D _hazeTex;
    TextMeshProUGUI _quasarText, _earthText, _dmText, _forestText, _peakText;
    readonly List<TextMeshProUGUI> _notes = new List<TextMeshProUGUI>();
    readonly List<Image> _noteBars = new List<Image>();
    readonly List<float> _noteAt = new List<float>();

    class Callout
    {
        public TextMeshProUGUI text;
        public Image back, line, head;
        public float at;
    }
    Callout _dipCall, _cloudCall, _dmCall, _voidCall;
    readonly List<TextMeshProUGUI> _legendText = new List<TextMeshProUGUI>();
    readonly List<Image> _legendSwatch = new List<Image>();
    TextMeshProUGUI _legendHead;
    float _voidT = -1f;
    int _featured = -1;
    LineGraphRenderer_NEW _curve;
    static Sprite _arrowHead, _plain;
    float _clock = -1f, _quasarT;
    bool _said, _finished;

    static Sprite _soft;
    readonly Vector3[] _corners = new Vector3[4];

    /// <summary>True when the ending should hand over to this: switched on and there is baked data to draw.</summary>
    public bool WillPlay
    {
        get
        {
            if (!play || !isActiveAndEnabled) return false;
            if (source == null) source = FindObjectOfType<BakedSpectrumSource_NEW>();
            return source != null && source.IsActive && source.Data != null;
        }
    }

    /// <summary>True once everything is drawn and the line has been said. Stays true.</summary>
    public bool Finished { get { return _finished; } }

    // ── Start ───────────────────────────────────────────────────────────────

    /// <summary>Called by EarthEnding_NEW once the spectrum has grown. panel is the spectrum's panel on root.</summary>
    public void Play(RectTransform panel, RectTransform root, RectTransform graph)
    {
        if (_clock >= 0f) return;
        if (voiceOver == null) voiceOver = FindObjectOfType<JourneyVoiceOver_NEW>();
        _panel = panel; _root = root; _graph = graph;
        _panelMinFrom = panel.anchorMin; _panelMaxFrom = panel.anchorMax;

        if (!WillPlay || root == null || graph == null) { _finished = true; return; }

        Build();
        _clock = 0f;
        if (debugLog) Debug.Log("[DarkMatterMap_NEW] " + _lines.Count + " lines drop to the path.", this);
    }

    void Build()
    {
        BakedSpectrumData_NEW data = source.Data;
        double lyA = BakedSpectrumData_NEW.LymanAlphaA;
        float zNow = source.DisplayZ;

        // Where the quasar is: under its own Ly-alpha peak, as observed now.
        _quasarT = Mathf.Clamp01(source.BarT(lyA * (1.0 + data.ZQuasar) / (1.0 + zNow)));

        // The bar's transmission, one sample per column, from its left edge to the quasar.
        const int N = 1024;
        var trans = new float[N];
        for (int i = 0; i < N; i++)
        {
            float t = i / (float)(N - 1);
            double lambda = source.BarLambda(t) * (1.0 + zNow);   // as observed at Earth
            double z = lambda / lyA - 1.0;
            trans[i] = (t > _quasarT || z <= 0.0) ? 1f : Mathf.Clamp01(data.SampleFinal(lambda, BakedSpectrumData_NEW.FinalChannel.Transmission));
        }

        // The lines: local minima deep enough, deepest first, kept apart.
        var found = new List<KeyValuePair<float, int>>();
        for (int i = 2; i < N - 2; i++)
        {
            float v = trans[i];
            if (1f - v < minDepth) continue;
            if (v <= trans[i - 1] && v <= trans[i + 1] && v <= trans[i - 2] && v < trans[i + 2])
                found.Add(new KeyValuePair<float, int>(1f - v, i));
        }
        found.Sort((a, b) => b.Key.CompareTo(a.Key));
        var picked = new List<KeyValuePair<float, int>>();
        foreach (var f in found)
        {
            if (picked.Count >= maxLines) break;
            float t = f.Value / (float)(N - 1);
            bool near = false;
            foreach (var p in picked) if (Mathf.Abs(p.Value / (float)(N - 1) - t) < minSeparation) { near = true; break; }
            if (!near) picked.Add(f);
        }
        // Nearest the quasar first: the order the light met them.
        picked.Sort((a, b) => b.Value.CompareTo(a.Value));

        _overlay = new GameObject("Dark matter map", typeof(RectTransform)).GetComponent<RectTransform>();
        _overlay.gameObject.layer = _panel.gameObject.layer;
        _overlay.SetParent(_root, false);
        _overlay.anchorMin = Vector2.zero; _overlay.anchorMax = Vector2.one;
        _overlay.offsetMin = _overlay.offsetMax = Vector2.zero;
        _overlay.SetSiblingIndex(_panel.GetSiblingIndex());   // behind the bar, above the backdrop

        // In front of the spectrum's panel: what is written or drawn over the bar itself (its two
        // labels, the arrow to a dip). Behind it, the panel's own backing dimmed them (2 Dec).
        _front = new GameObject("Dark matter map (over the spectrum)", typeof(RectTransform)).GetComponent<RectTransform>();
        _front.gameObject.layer = _panel.gameObject.layer;
        _front.SetParent(_root, false);
        _front.anchorMin = Vector2.zero; _front.anchorMax = Vector2.one;
        _front.offsetMin = _front.offsetMax = Vector2.zero;
        _front.SetSiblingIndex(_panel.GetSiblingIndex() + 1);

        float h = _root.rect.height;

        // Dark matter haze, first so it is behind everything. It needs the lines, for the voids between them.
        _lineTs.Clear();
        foreach (var p in picked) _lineTs.Add(p.Value / (float)(N - 1));
        _lineTs.Sort();
        _hazeTex = BuildHaze(trans, N);
        _haze = new GameObject("Dark matter", typeof(RectTransform)).AddComponent<RawImage>();
        Place(_haze.rectTransform);
        _haze.texture = _hazeTex;
        _haze.color = new Color(1f, 1f, 1f, 0f);
        _haze.raycastTarget = false;

        _path = MakeImage("Path", null, pathColour);
        _quasar = MakeImage("Quasar", Soft, quasarColour);
        _quasar.rectTransform.sizeDelta = Vector2.one * gasSize.y * 1.3f * h;

        for (int k = 0; k < picked.Count; k++)
        {
            float depth = Mathf.InverseLerp(minDepth, 1f, picked[k].Key);
            var l = new Line
            {
                t = picked[k].Value / (float)(N - 1),
                depth = depth,
                startAt = dropAt + (picked.Count > 1 ? dropSpread * k / (picked.Count - 1) : 0f),
                thread = MakeImage("Thread", null, threadColour),
                gas = MakeImage("Gas", Soft, gasColour),
            };
            l.gas.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(gasSize.x, gasSize.y, depth) * h;
            _lines.Add(l);
        }

        // (2 Dec) The void: the middle of the widest stretch with no line in it, away from the
        // two ends, so the arrow never lands beside a line.
        var ts = new List<float>();
        foreach (Line ln in _lines) ts.Add(ln.t);
        ts.Sort();
        float gap = 0f;
        _voidT = -1f;
        for (int k = 1; k < ts.Count; k++)
            if (ts[k] - ts[k - 1] > gap) { gap = ts[k] - ts[k - 1]; _voidT = (ts[k] + ts[k - 1]) * 0.5f; }
        if (gap < minSeparation * 3f) _voidT = -1f;
        if (_hazeVoidT >= 0f) _voidT = _hazeVoidT;   // (4 Dec) the widest void the line runs through

        _quasarText = MakeText("Quasar label", quasarLabel, TextAlignmentOptions.Top, h);
        _earthText = MakeText("Earth label", earthLabel, TextAlignmentOptions.TopLeft, h);
        _dmText = MakeText("Dark matter label", darkMatterLabel, TextAlignmentOptions.Top, h);

        if (callouts && _lines.Count > 0)
        {
            _curve = _graph.GetComponentInChildren<LineGraphRenderer_NEW>();
            // The deepest line in the middle of the forest, clear of the densest dark matter, so
            // the three arrows do not crowd one place.
            float best = -1f;
            for (int k = 0; k < _lines.Count; k++)
            {
                float u = _lines[k].t / Mathf.Max(0.01f, _quasarT);
                if (u < 0.2f || u > 0.6f || Mathf.Abs(_lines[k].t - _densestT) < 0.12f) continue;
                if (_lines[k].depth > best) { best = _lines[k].depth; _featured = k; }
            }
            if (_featured < 0) _featured = _lines.Count / 2;
            Line f = _lines[_featured];
            f.gas.rectTransform.sizeDelta *= 1.4f;
            _lines[_featured] = f;
            float landed = f.startAt + dropSeconds;
            _frontMode = true;
            _dipCall = MakeCallout(dipCallout, f.startAt, h);
            _frontMode = false;
            _cloudCall = MakeCallout(cloudCallout, landed + 0.3f, h);
            _dmCall = MakeCallout(darkMatterCallout, hazeAt + hazeSeconds * 0.5f, h);
            if (_voidT >= 0f) _voidCall = MakeCallout(voidCallout, hazeAt + hazeSeconds * 0.8f, h);
            _dmText.text = "";   // the callout names it now
        }

        if (scienceNotes)
        {
            _frontMode = true;
            _forestText = MakeText("Forest label", forestLabel, TextAlignmentOptions.Bottom, h);
            _forestText.fontSize = noteSize * h;
            _peakText = MakeText("Peak label", peakLabel, TextAlignmentOptions.BottomLeft, h);
            _peakText.fontSize = noteSize * h;
            _frontMode = false;
            float last = dropAt + dropSpread;
            float[] at = { pathAt + 0.4f, dropAt + dropSpread * 0.5f, hazeAt, hazeAt + hazeSeconds };
            for (int i = 0; showNotes && i < notes.Length; i++)
            {
                if (string.IsNullOrEmpty(notes[i])) continue;
                TextMeshProUGUI n = MakeText("Note " + (i + 1), notes[i], TextAlignmentOptions.TopLeft, h);
                n.fontSize = noteSize * h;
                n.enableWordWrapping = true;
                _notes.Add(n);
                _noteBars.Add(MakeImage("Note bar " + (i + 1), null, noteAccent));
                _noteAt.Add(i < at.Length ? at[i] : last + i);
            }
        }
        if (showLegend && !showNotes) BuildLegend(h);
        LayOut();
    }

    // ── Each frame ──────────────────────────────────────────────────────────

    void Update()
    {
        if (_clock < 0f || _finished) return;
        _clock += Time.deltaTime;

        float m = Mathf.SmoothStep(0f, 1f, _clock / moveSeconds);
        _panel.anchorMin = Vector2.Lerp(_panelMinFrom, new Vector2(spectrumRect.x, spectrumRect.y), m);
        _panel.anchorMax = Vector2.Lerp(_panelMaxFrom, new Vector2(spectrumRect.z, spectrumRect.w), m);
        LayOut();

        if (!_said && _clock >= lineAt)
        {
            _said = true;
            if (voiceOver != null && line != null) voiceOver.Say(line);
            else if (line == null) Debug.LogWarning("[DarkMatterMap_NEW] No line (J6_4) assigned; nothing is said.", this);
        }

        float done = hazeAt + hazeSeconds;
        if (_noteAt.Count > 0) done = Mathf.Max(done, _noteAt[_noteAt.Count - 1] + noteSeconds + readSeconds);
        if (_clock < done) return;
        if (voiceOver != null && line != null && voiceOver.IsSaying(line) && _clock < done + maxVoiceWaitSeconds) return;

        _finished = true;
        if (debugLog) Debug.Log("[DarkMatterMap_NEW] Drawn and said.", this);
    }

    void LayOut()
    {
        // The bar's rect on the screen, as fractions.
        _graph.GetWorldCorners(_corners);
        Rect r = _root.rect;
        Vector2 a = _root.InverseTransformPoint(_corners[0]), b = _root.InverseTransformPoint(_corners[2]);
        float x0 = (a.x - r.xMin) / r.width, x1 = (b.x - r.xMin) / r.width;
        float barBottom = (a.y - r.yMin) / r.height;
        float barTop = (b.y - r.yMin) / r.height;
        float h = r.height;

        float pathK = Fade(pathAt, 1f);
        float xq = Mathf.Lerp(x0, x1, _quasarT);

        SetSpan(_path.rectTransform, new Vector2(x0, pathY), new Vector2(xq, pathY), 0f, threadWidth * h);
        _path.color = WithAlpha(pathColour, pathK);
        SetPoint(_quasar.rectTransform, new Vector2(xq, pathY));
        _quasar.color = WithAlpha(quasarColour, pathK);

        SetPoint(_quasarText.rectTransform, new Vector2(xq, pathY - 0.03f));
        _quasarText.color = WithAlpha(labelColour, pathK);
        SetPoint(_earthText.rectTransform, new Vector2(x0, pathY - 0.03f));
        _earthText.color = WithAlpha(labelColour, pathK);

        float hazeK = Fade(hazeAt, hazeSeconds);
        _haze.rectTransform.anchorMin = new Vector2(x0, pathY - hazeHalfHeight);
        _haze.rectTransform.anchorMax = new Vector2(Mathf.Lerp(x0, x1, _hazeWidthT), pathY + hazeHalfHeight);
        _haze.rectTransform.offsetMin = _haze.rectTransform.offsetMax = Vector2.zero;
        _haze.color = new Color(1f, 1f, 1f, darkMatterOpacity * hazeK);
        // Under the path, where no thread runs.
        SetPoint(_dmText.rectTransform, new Vector2(Mathf.Lerp(x0, x1, _densestT), pathY - hazeHalfHeight * 0.55f));
        _dmText.color = WithAlpha(labelColour, hazeK);

        if (scienceNotes) LayOutNotes(x0, x1, xq, barTop, h, r.width);
        LayOutLegend(x1, xq, h, r.width);
        if (_dipCall != null) LayOutCallouts(x0, x1, barBottom, barTop, r);

        for (int li = 0; li < _lines.Count; li++)
        {
            Line l = _lines[li];
            bool featured = li == _featured;
            float x = Mathf.Lerp(x0, x1, l.t);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_clock - l.startAt) / dropSeconds));
            float yEnd = Mathf.Lerp(barBottom, pathY, k);
            SetSpan(l.thread.rectTransform, new Vector2(x, yEnd), new Vector2(x, barBottom), threadWidth * h * (featured ? 1.6f : 1f), 0f);
            l.thread.color = WithAlpha(featured ? featuredThread : threadColour, k > 0f ? 1f : 0f);
            SetPoint(l.gas.rectTransform, new Vector2(x, pathY));
            float g = Mathf.Clamp01((_clock - l.startAt - dropSeconds * 0.8f) / 0.4f);
            l.gas.color = WithAlpha(gasColour, g);
            l.gas.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, g);
        }
    }

    /// <summary>
    /// The two labels on the spectrum, and the notes in a column right of the quasar, under the
    /// spectrum's plain continuum: the space the map otherwise leaves empty. If the quasar sits
    /// too far right for a column, the notes go in a row under the path instead.
    /// </summary>
    void LayOutNotes(float x0, float x1, float xq, float barTop, float h, float w)
    {
        float labelK = Fade(pathAt, 1f);
        SetPoint(_forestText.rectTransform, new Vector2(Mathf.Lerp(x0, xq, 0.5f), barTop + 0.008f));
        _forestText.color = WithAlpha(noteColour, labelK);
        SetPoint(_peakText.rectTransform, new Vector2(xq + 0.012f, barTop + 0.008f));
        _peakText.color = WithAlpha(noteColour, labelK);

        const float gap = 0.035f, bar = 0.004f;
        float colX = xq + gap, colW = Mathf.Max(x1, 0.94f) - colX;
        bool column = colW >= 0.18f;
        float y = pathY + hazeHalfHeight;
        if (!column) { colX = x0; colW = (x1 - x0) / Mathf.Max(1, _notes.Count); y = pathY - hazeHalfHeight - 0.02f; }

        for (int i = 0; i < _notes.Count; i++)
        {
            TextMeshProUGUI n = _notes[i];
            float k = Fade(_noteAt[i], noteSeconds);
            float x = column ? colX : colX + colW * i;
            float wide = (colW - (column ? 0f : 0.015f)) * w - bar * w * 3f;
            Vector2 size = n.GetPreferredValues(n.text, wide, 0f);
            float tall = size.y / h;

            var rt = n.rectTransform;
            rt.pivot = new Vector2(0f, 1f);
            rt.anchorMin = rt.anchorMax = new Vector2(x + bar * 3f, y);
            rt.anchoredPosition = new Vector2(0f, (1f - k) * -0.01f * h);   // rises a little as it comes in
            rt.sizeDelta = new Vector2(wide, size.y);
            n.color = WithAlpha(noteColour, k);

            Image accent = _noteBars[i];
            SetSpan(accent.rectTransform, new Vector2(x + bar * 0.5f, y - tall), new Vector2(x + bar * 0.5f, y), bar * w, 0f);
            accent.color = WithAlpha(noteAccent, k);

            if (column) y -= tall + 0.03f;
        }
    }

    /// <summary>
    /// The three arrows. Labels sit in clear space: the dip's below the bar to the left of its
    /// thread, the cloud's under the path, the dark matter's under the haze; each arrow runs from
    /// the label's edge to its target, stopping just short of it.
    /// </summary>
    void LayOutCallouts(float x0, float x1, float barBottom, float barTop, Rect r)
    {
        Line f = _lines[_featured];
        float x = Mathf.Lerp(x0, x1, f.t);

        // The dip as drawn, else the foot of the bar under the line.
        Vector2 dip = new Vector2(x, barBottom + 0.02f);
        if (_curve != null && _curve.LowestNear(f.t, 0.004f, out Vector3 world))
        {
            Vector2 local = _root.InverseTransformPoint(world);
            dip = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
        }
        float side = f.t < 0.5f ? 1f : -1f;   // labels lean towards the middle of the screen
        float mid = (barBottom + pathY) * 0.5f;
        PlaceCallout(_dipCall, new Vector2(x + side * 0.07f, mid + 0.04f), dip, r);

        // Under the haze, one row: each label below its target, then pushed apart so none overlap,
        // and kept between Earth and the quasar.
        float y = pathY - hazeHalfHeight - 0.035f;
        float xd = Mathf.Lerp(x0, x1, _densestT);
        float xq = Mathf.Lerp(x0, x1, _quasarT);
        var row = new List<KeyValuePair<Callout, Vector2>>   // callout, (target x, target y)
        {
            new KeyValuePair<Callout, Vector2>(_cloudCall, new Vector2(x, pathY)),
            new KeyValuePair<Callout, Vector2>(_dmCall, new Vector2(xd, pathY - hazeHalfHeight * 0.3f)),
        };
        if (_voidCall != null) row.Add(new KeyValuePair<Callout, Vector2>(_voidCall, new Vector2(Mathf.Lerp(x0, x1, _voidT), pathY - hazeHalfHeight * 0.2f)));
        row.Sort((p, q) => p.Value.x.CompareTo(q.Value.x));
        var xs = new float[row.Count];
        var ws = new float[row.Count];
        for (int i = 0; i < row.Count; i++)
        {
            ws[i] = (row[i].Key.text.GetPreferredValues(row[i].Key.text.text).x + calloutSize * r.height * 1.6f) / r.width;
            xs[i] = row[i].Value.x;
            if (i > 0) xs[i] = Mathf.Max(xs[i], xs[i - 1] + (ws[i - 1] + ws[i]) * 0.5f);
        }
        float over = xs[row.Count - 1] + ws[row.Count - 1] * 0.5f - xq;
        if (over > 0f) for (int i = 0; i < row.Count; i++) xs[i] -= over;
        for (int i = 1; i < row.Count; i++) xs[i] = Mathf.Max(xs[i], xs[i - 1] + (ws[i - 1] + ws[i]) * 0.5f);
        for (int i = 0; i < row.Count; i++) PlaceCallout(row[i].Key, new Vector2(xs[i], y), row[i].Value, r);
    }

    void PlaceCallout(Callout c, Vector2 labelAt, Vector2 target, Rect r)
    {
        float k = Fade(c.at, 0.6f);
        float w = r.width, h = r.height;

        Vector2 size = c.text.GetPreferredValues(c.text.text);
        var rt = c.text.rectTransform;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchorMin = rt.anchorMax = labelAt;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        c.text.color = WithAlpha(calloutColour, k);

        var bk = c.back.rectTransform;
        bk.anchorMin = bk.anchorMax = labelAt;
        bk.pivot = new Vector2(0.5f, 0.5f);
        bk.anchoredPosition = Vector2.zero;
        bk.sizeDelta = size + new Vector2(0.6f, 0.35f) * calloutSize * h;
        c.back.color = new Color(0f, 0f, 0f, 0.6f * k);

        // From the label's edge facing the target, to just short of the target, in canvas units.
        Vector2 labelPx = new Vector2(labelAt.x * w, labelAt.y * h), targetPx = new Vector2(target.x * w, target.y * h);
        Vector2 half = bk.sizeDelta * 0.5f;
        Vector2 d = targetPx - labelPx;
        float sx = Mathf.Abs(d.x) > 1e-3f ? half.x / Mathf.Abs(d.x) : float.MaxValue;
        float sy = Mathf.Abs(d.y) > 1e-3f ? half.y / Mathf.Abs(d.y) : float.MaxValue;
        Vector2 startPx = labelPx + d * Mathf.Min(1f, Mathf.Min(sx, sy));
        Vector2 dir = (targetPx - startPx).normalized;
        float len = Mathf.Max(0f, (targetPx - startPx).magnitude - 0.008f * h);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_clock - c.at) / 0.5f));   // the arrow draws out

        var lr = c.line.rectTransform;
        lr.anchorMin = lr.anchorMax = new Vector2(startPx.x / w, startPx.y / h);
        lr.pivot = new Vector2(0f, 0.5f);
        lr.anchoredPosition = Vector2.zero;
        lr.sizeDelta = new Vector2(len * grow, arrowWidth * h);
        lr.localRotation = Quaternion.Euler(0f, 0f, angle);
        c.line.color = WithAlpha(calloutColour, k);

        Vector2 tipPx = startPx + dir * len * grow;
        var hr = c.head.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(tipPx.x / w, tipPx.y / h);
        hr.pivot = new Vector2(1f, 0.5f);
        hr.anchoredPosition = Vector2.zero;
        hr.sizeDelta = Vector2.one * arrowWidth * h * 5f;
        hr.localRotation = Quaternion.Euler(0f, 0f, angle);
        c.head.color = WithAlpha(calloutColour, k);
    }

    class LegendRow { public TextMeshProUGUI text; public Image[] marks; public Vector2[] sizes; public float at, seconds; }
    readonly List<LegendRow> _legend = new List<LegendRow>();

    /// <summary>
    /// The key, right of the quasar: a mark drawn as it is in the picture beside each name. Rows
    /// come in as their things appear (the line and the gas with the threads, the dark matter
    /// and the voids with the haze).
    /// </summary>
    void BuildLegend(float h)
    {
        _legendHead = MakeText("Legend title", legendTitle, TextAlignmentOptions.Left, h);
        _legendHead.fontSize = legendSize * h * 1.15f;
        float line = Mathf.Max(dropAt, 0f), haze = hazeAt;
        AddRow(legendLine, line, 0.6f, h,
               new KeyValuePair<Image, Vector2>(Key("Key line", null, Color.white), new Vector2(threadWidth * 1.6f, 0.034f)));
        AddRow(legendGas, line + 0.4f, 0.6f, h,
               new KeyValuePair<Image, Vector2>(Key("Key gas", Soft, gasColour), Vector2.one * gasSize.y));
        AddRow(legendDarkMatterShort, haze, hazeSeconds, h,
               new KeyValuePair<Image, Vector2>(Key("Key dark matter glow", Soft, darkMatterMid), Vector2.one * 0.05f),
               new KeyValuePair<Image, Vector2>(Key("Key dark matter", Soft, darkMatterCore), Vector2.one * 0.03f));
        AddRow(legendVoid, haze + hazeSeconds * 0.5f, hazeSeconds, h,
               new KeyValuePair<Image, Vector2>(Key("Key void edge", Plain, new Color(1f, 1f, 1f, 0.35f)), Vector2.one * 0.03f),
               new KeyValuePair<Image, Vector2>(Key("Key void", Plain, Color.black), Vector2.one * 0.026f));
        AddRow(legendQuasar, pathAt, 1f, h,
               new KeyValuePair<Image, Vector2>(Key("Key quasar", Soft, quasarColour), Vector2.one * gasSize.y * 1.3f));
    }

    void AddRow(string text, float at, float seconds, float h, params KeyValuePair<Image, Vector2>[] marks)
    {
        if (string.IsNullOrEmpty(text)) { foreach (var m in marks) Destroy(m.Key.gameObject); return; }
        var row = new LegendRow { at = at, seconds = seconds, marks = new Image[marks.Length], sizes = new Vector2[marks.Length] };
        for (int i = 0; i < marks.Length; i++) { row.marks[i] = marks[i].Key; row.sizes[i] = marks[i].Value; }
        row.text = MakeText("Key: " + text, text, TextAlignmentOptions.Left, h);
        row.text.fontSize = legendSize * h;
        _legend.Add(row);
    }

    void LayOutLegend(float x1, float xq, float h, float w)
    {
        if (_legendHead == null) return;
        float colX = xq + 0.045f, y = pathY + hazeHalfHeight;
        float step = legendSize * 2.6f;
        float markX = colX + 0.018f, textX = colX + 0.042f;

        var hr = _legendHead.rectTransform;
        hr.pivot = new Vector2(0f, 0.5f);
        hr.anchorMin = hr.anchorMax = new Vector2(colX, y);
        hr.anchoredPosition = Vector2.zero;
        _legendHead.color = WithAlpha(labelColour, Fade(pathAt, 1f));
        y -= step * 1.2f;

        foreach (LegendRow row in _legend)
        {
            float k = Fade(row.at, row.seconds);
            for (int i = 0; i < row.marks.Length; i++)
            {
                var rt = row.marks[i].rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(markX, y);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = row.sizes[i] * h;
            }
            for (int i = 0; i < row.marks.Length; i++)
                row.marks[i].color = WithAlpha(_legendColour.TryGetValue(row.marks[i], out Color bc) ? bc : Color.white, k);
            // Wrapped inside the screen's edge (2 Dec: a long line ran off it).
            var tr = row.text.rectTransform;
            float wide = Mathf.Max(0.05f, 0.97f - textX) * w;
            row.text.enableWordWrapping = true;
            Vector2 size = row.text.GetPreferredValues(row.text.text, wide, 0f);
            tr.pivot = new Vector2(0f, 0.5f);
            tr.anchorMin = tr.anchorMax = new Vector2(textX, y);
            tr.anchoredPosition = Vector2.zero;
            tr.sizeDelta = new Vector2(wide, size.y);
            row.text.color = WithAlpha(labelColour, k);
            y -= Mathf.Max(step, size.y / h + legendSize * 1.2f);
        }
    }

    readonly Dictionary<Image, Color> _legendColour = new Dictionary<Image, Color>();

    /// <summary>A legend mark, its colour kept for the fade-in (MakeImage starts it clear).</summary>
    Image Key(string name, Sprite sprite, Color colour)
    {
        Image img = MakeImage(name, sprite, colour);
        _legendColour[img] = colour;
        return img;
    }

    Callout MakeCallout(string text, float at, float h)
    {
        var c = new Callout { at = at };
        c.back = MakeImage(text + " backing", Plain, Color.clear);
        c.line = MakeImage(text + " arrow", Plain, calloutColour);
        c.head = MakeImage(text + " arrow head", ArrowHead, calloutColour);
        c.text = MakeText(text + " callout", text, TextAlignmentOptions.Center, h);
        c.text.fontSize = calloutSize * h;
        return c;
    }

    /// <summary>A rounded dark backing for callout text.</summary>
    static Sprite Plain
    {
        get
        {
            if (_plain != null) return _plain;
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Callout backing" };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - (S - 1) * 0.5f) - S * 0.25f), dy = Mathf.Max(0f, Mathf.Abs(y - (S - 1) * 0.5f) - S * 0.25f);
                    float v = Mathf.Clamp01((S * 0.25f - Mathf.Sqrt(dx * dx + dy * dy)) / 1.5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(v * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _plain = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
            return _plain;
        }
    }

    /// <summary>A triangle pointing along +x, its tip at the right edge.</summary>
    static Sprite ArrowHead
    {
        get
        {
            if (_arrowHead != null) return _arrowHead;
            const int S = 32;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Arrow head" };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S, v = Mathf.Abs((y + 0.5f) / S - 0.5f) * 2f;   // v 0 on the axis
                    float inside = (1f - u) * 0.9f - v;                                   // edge where v = 0.9 (1 - u)
                    float a = Mathf.Clamp01(inside * S * 0.5f + 0.5f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _arrowHead = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(1f, 0.5f));
            return _arrowHead;
        }
    }

    float _densestT = 0.5f, _hazeWidthT = 1f;   // bar fractions: the haze's densest point, and its right edge
    float _hazeVoidT = -1f;                     // bar fraction: the middle of the widest void on the line
    readonly List<float> _lineTs = new List<float>();   // bar fractions of the lines, ascending

    // ── The haze ────────────────────────────────────────────────────────────

    /// <summary>
    /// The dark matter: the transmission's absorption, smoothed, as a band along the path, with a
    /// tilted strand through each dense knot and faint arcs between neighbours. Fixed seed, so
    /// every run and every wall copy draws the same web.
    /// </summary>
    Texture2D BuildHaze(float[] trans, int n)
    {
        float wFrac = Mathf.Min(1f, Mathf.Max(0.05f, _quasarT + 0.03f));
        _hazeWidthT = wFrac;
        Rect r = _root.rect;
        _graph.GetWorldCorners(_corners);
        float barW = (_root.InverseTransformPoint(_corners[2]).x - _root.InverseTransformPoint(_corners[0]).x);
        float wc = barW * wFrac, hc = 2f * hazeHalfHeight * r.height;
        int W = 512, H = Mathf.Clamp(Mathf.RoundToInt(W * hc / Mathf.Max(1f, wc)), 32, 256);

        // Smoothed absorption, over the haze's width.
        var dens = new float[W];
        float sigma = W * 0.02f, max = 1e-4f;
        var raw = new float[W];
        for (int x = 0; x < W; x++)
        {
            float t = x / (float)(W - 1) * wFrac;
            int i = Mathf.Clamp(Mathf.RoundToInt(t * (n - 1)), 0, n - 1);
            raw[x] = 1f - trans[i];
        }
        int rad = Mathf.CeilToInt(sigma * 3f);
        for (int x = 0; x < W; x++)
        {
            float s = 0f, ws = 0f;
            for (int d = -rad; d <= rad; d++)
            {
                int j = x + d; if (j < 0 || j >= W) continue;
                float wgt = Mathf.Exp(-0.5f * d * d / (sigma * sigma));
                s += raw[j] * wgt; ws += wgt;
            }
            dens[x] = s / ws;
        }

        // (2 Dec) Relative to the mean at each distance, not absolute. The forest thickens
        // towards the quasar for every sightline: the universe was denser all over then, and its
        // gas less ionised. Drawn as it was, the haze swelled near the quasar and the map said
        // the dark matter was there; what the map can honestly show is where there is more than
        // usual for that distance, and less (the voids).
        float tSigma = W * 0.15f;
        int tRad = Mathf.CeilToInt(tSigma * 2.5f);
        var trend = new float[W];
        for (int x = 0; x < W; x++)
        {
            float s = 0f, ws = 0f;
            for (int d = -tRad; d <= tRad; d++)
            {
                int j = x + d; if (j < 0 || j >= W) continue;
                float wgt = Mathf.Exp(-0.5f * d * d / (tSigma * tSigma));
                s += dens[j] * wgt; ws += wgt;
            }
            trend[x] = s / ws;
        }
        int margin = Mathf.RoundToInt(W * 0.05f);
        for (int x = 0; x < W; x++)
        {
            dens[x] = Mathf.Max(0f, dens[x] / Mathf.Max(trend[x], 1e-4f) - 0.55f);   // above about half the mean
            if (x > margin && x < W - margin && dens[x] > max) { max = dens[x]; _densestT = x / (float)(W - 1) * wFrac; }
        }
        for (int x = 0; x < W; x++) dens[x] = Mathf.Clamp01(dens[x] / max);

        // Knots: local peaks of the density, kept apart.
        var knots = new List<Vector2>();   // x, strength
        for (int x = 2; x < W - 2; x++)
            if (dens[x] > 0.35f && dens[x] >= dens[x - 1] && dens[x] >= dens[x + 1] && dens[x] >= dens[x - 2] && dens[x] > dens[x + 2])
            {
                if (knots.Count > 0 && x - knots[knots.Count - 1].x < W * 0.05f)
                {
                    if (dens[x] > knots[knots.Count - 1].y) knots[knots.Count - 1] = new Vector2(x, dens[x]);
                    continue;
                }
                knots.Add(new Vector2(x, dens[x]));
            }

        // (2 Dec) A cosmic web: knots joined by filaments, voids between, the light's path straight
        // through it. Where the path crosses the web is where its lines are: a knot sits on the
        // path at each dense stretch (from the data), and the rest of the web (off the path, above
        // and below) is drawn, not measured. No filament is let cross the path where the data says
        // there is little: there the path runs through a void.
        var rng = new System.Random(1216);
        var img = new float[W * H];
        float cy = (H - 1) * 0.5f;

        // (4 Dec) Where the line runs through a void: every gap between neighbouring lines wider than
        // minVoidGap (the light crossed no gas there). The web is drawn exactly as before; only what
        // would lie along the line over those gaps is left out, so the voids above and below open
        // into each other through the line.
        var mask = new float[W];
        var gaps = new List<Vector4>();   // x from, x to, open on the left (0/1), open on the right (0/1)
        _hazeVoidT = -1f;
        if (carveVoids && _lineTs.Count > 0)
        {
            float toX = (W - 1) / wFrac, prev = 0f, bestLen = 0f;
            for (int k = 0; k <= _lineTs.Count; k++)
            {
                float t = k < _lineTs.Count ? _lineTs[k] : wFrac;
                if (t - prev >= minVoidGap)
                {
                    float a = (k == 0 ? 0f : prev + voidMargin) * toX, b = (k == _lineTs.Count ? wFrac : t - voidMargin) * toX;
                    for (int x = Mathf.Max(0, Mathf.CeilToInt(a)); x <= Mathf.Min(W - 1, Mathf.FloorToInt(b)); x++) mask[x] = 1f;
                    gaps.Add(new Vector4(a, b, k == 0 ? 1f : 0f, k == _lineTs.Count ? 1f : 0f));
                    float m = (a + b) * 0.5f;
                    if (b - a > bestLen && k > 0 && k < _lineTs.Count) { bestLen = b - a; _hazeVoidT = m / toX; }
                }
                prev = t;
            }
            var soft = new float[W];   // soften the ends by a couple of pixels
            for (int x = 0; x < W; x++)
            {
                float sum = 0f; int c = 0;
                for (int d = -2; d <= 2; d++) { int j = x + d; if (j < 0 || j >= W) continue; sum += mask[j]; c++; }
                soft[x] = sum / c;
            }
            mask = soft;
        }

        var nodes = new List<Vector3>();   // x, y, strength
        foreach (Vector2 kn in knots)
            nodes.Add(new Vector3(kn.x, cy + ((float)rng.NextDouble() * 2f - 1f) * H * 0.06f, kn.y));
        int extra = Mathf.Max(8, Mathf.RoundToInt(W / (float)H * 5f));
        for (int i = 0; i < extra * 4 && nodes.Count < knots.Count + extra; i++)
        {
            float x = (float)rng.NextDouble() * W;
            float above = rng.NextDouble() < 0.5 ? -1f : 1f;
            float y = cy + above * H * (0.25f + 0.22f * (float)rng.NextDouble());
            bool clear = true;
            foreach (Vector3 nd in nodes) if ((new Vector2(nd.x, nd.y) - new Vector2(x, y)).magnitude < H * 0.28f) { clear = false; break; }
            if (clear) nodes.Add(new Vector3(x, y, 0.35f + 0.45f * (float)rng.NextDouble()));
        }

        float strandW = H * 0.035f;
        var joined = new HashSet<long>();
        for (int i = 0; i < nodes.Count; i++)
        {
            // Each node to its nearest three.
            var near = new List<KeyValuePair<float, int>>();
            for (int j = 0; j < nodes.Count; j++)
                if (j != i) near.Add(new KeyValuePair<float, int>((new Vector2(nodes[i].x - nodes[j].x, (nodes[i].y - nodes[j].y) * 1.5f)).sqrMagnitude, j));
            near.Sort((p, q) => p.Key.CompareTo(q.Key));
            for (int m = 0; m < Mathf.Min(3, near.Count); m++)
            {
                int j = near[m].Value;
                long key = (long)Mathf.Min(i, j) * 100000 + Mathf.Max(i, j);
                if (!joined.Add(key)) continue;
                Vector3 a = nodes[i], b = nodes[j];
                // Does it cross the path, and where? Not through a void.
                if ((a.y - cy) * (b.y - cy) < 0f)
                {
                    float u = (cy - a.y) / (b.y - a.y);
                    int xc = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, u)), 0, W - 1);
                    if (dens[xc] < 0.3f) continue;
                }
                if (CrossesVoid(a, b, mask, W, cy, H * 0.1f)) continue;   // not along or across the line in a void
                float st = Mathf.Min(a.z, b.z);
                Stroke(img, W, H, new Vector2(a.x, a.y), new Vector2(b.x, b.y), strandW * (0.5f + 0.7f * st), 0.35f + 0.45f * st);
            }
        }
        // The knots: round and bright, the densest the brightest.
        foreach (Vector3 nd in nodes)
            Blob(img, W, H, new Vector2(nd.x, nd.y), strandW * (1.2f + 1.6f * nd.z), 0.4f + 0.7f * nd.z);
        // A faint sheet along the path where the data is dense, so the lines' crowding still shows.
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dy = (y - cy) / (H * 0.08f);
                img[y * W + x] += 0.3f * dens[x] * Mathf.Exp(-0.5f * dy * dy);
            }

        // Whatever still lies on the line over a void (the sheet, a knot's edge) is cleared, in a
        // rounded shape: a capsule along the gap whose ends curve in toward the lines, so the dark
        // matter beside it ends in an arc like every other void's edge, not a straight cut (4 Dec).
        if (gaps.Count > 0)
        {
            var clear = new float[W * H];
            float reach = H * 0.16f;
            foreach (Vector4 g in gaps)
            {
                float R = Mathf.Min((g.y - g.x) * 0.5f, reach);
                if (R < 1f) continue;
                float a2 = g.z > 0f ? g.x : g.x + R, b2 = g.w > 0f ? g.y : g.y - R;
                if (b2 < a2) a2 = b2 = (g.x + g.y) * 0.5f;
                int xs = Mathf.Max(0, Mathf.FloorToInt(g.x - 1f)), xe = Mathf.Min(W - 1, Mathf.CeilToInt(g.y + 1f));
                for (int y = 0; y < H; y++)
                {
                    float dy = (y - cy) * R / reach;
                    for (int x = xs; x <= xe; x++)
                    {
                        float dx = x < a2 ? a2 - x : (x > b2 ? x - b2 : 0f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float c = 1f - Mathf.Clamp01((d - R * 0.35f) / (R * 0.65f));
                        c = c * c * (3f - 2f * c);
                        int i = y * W + x;
                        if (c > clear[i]) clear[i] = c;
                    }
                }
            }
            for (int i = 0; i < img.Length; i++) img[i] *= 1f - clear[i];
        }

        // Like the hydrogen clouds: violet at the core, through deep purple, to black at the edge,
        // the whole of it broken up by soft noise so it reads as gas, not a smudge. Alpha blended:
        // the black outskirts darken whatever is behind; nothing here is brighter than its colour.
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Dark matter haze" };
        var px = new Color32[W * H];
        float aspect = W / (float)H;
        for (int y = 0; y < H; y++)
        {
            float edge = Mathf.Clamp01(Mathf.Min(y, H - 1 - y) / (H * 0.12f));   // no hard top or bottom
            for (int x = 0; x < W; x++)
            {
                float xe = Mathf.Clamp01(Mathf.Min(x, W - 1 - x) / (W * 0.03f));
                float u = x / (float)W * aspect * 3f, v0 = y / (float)H * 3f;
                float noise = Fbm(u, v0);                                    // 0..1, about 0.5
                float fine = Fbm(u * 3.1f + 7.3f, v0 * 3.1f + 2.1f);
                float d = img[y * W + x];
                d = float.IsNaN(d) ? 0f : Mathf.Clamp01(d);
                d *= Mathf.Lerp(1f, 0.35f + 1.3f * noise, darkMatterNoise);       // eroded, clumpy
                d *= Mathf.Lerp(1f, 0.75f + 0.5f * fine, darkMatterNoise);
                d = Mathf.Clamp01(d) * edge * xe;

                // Colour by density: edge (black) -> mid (deep purple) -> core (violet).
                Color c = d < 0.45f
                    ? Color.Lerp(darkMatterEdge, darkMatterMid, Mathf.SmoothStep(0f, 1f, d / 0.45f))
                    : Color.Lerp(darkMatterMid, darkMatterCore, Mathf.SmoothStep(0f, 1f, (d - 0.45f) / 0.55f));
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d / 0.3f));   // the black reaches out further than the colour
                px[y * W + x] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(alpha * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    static float Hash(int x, int y)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + 1216;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }

    static float ValueNoise(float x, float y)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
        float a = Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx);
        float b = Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx);
        return Mathf.Lerp(a, b, fy);
    }

    /// <summary>Four octaves of value noise, 0..1. Fixed, so every run and wall copy is the same.</summary>
    static float Fbm(float x, float y)
    {
        float s = 0f, amp = 0.5f, norm = 0f;
        for (int o = 0; o < 4; o++)
        {
            s += amp * ValueNoise(x, y); norm += amp;
            x = x * 2.03f + 17.1f; y = y * 2.03f + 9.7f; amp *= 0.5f;
        }
        return s / norm;
    }

    /// <summary>True if the segment a-b passes near the line (within band) where the line is in a void.</summary>
    static bool CrossesVoid(Vector3 a, Vector3 b, float[] mask, int W, float cy, float band)
    {
        for (int k = 0; k <= 24; k++)
        {
            float u = k / 24f;
            float x = Mathf.Lerp(a.x, b.x, u), y = Mathf.Lerp(a.y, b.y, u);
            if (Mathf.Abs(y - cy) > band) continue;
            if (mask[Mathf.Clamp(Mathf.RoundToInt(x), 0, W - 1)] > 0.5f) return true;
        }
        return false;
    }

    /// <summary>A soft round spot at c, added into img: gaussian, radius r.</summary>
    static void Blob(float[] img, int W, int H, Vector2 c, float r, float amount)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r * 3f)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(c.x + r * 3f));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r * 3f)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(c.y + r * 3f));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d = (new Vector2(x, y) - c).magnitude / Mathf.Max(r, 1e-3f);
                img[y * W + x] += amount * Mathf.Exp(-0.5f * d * d);
            }
    }

    /// <summary>A soft line from a to b, added into img: gaussian across it, fading at its ends.</summary>
    static void Stroke(float[] img, int W, int H, Vector2 a, Vector2 b, float width, float amount)
    {
        Vector2 ab = b - a; float len2 = Mathf.Max(ab.sqrMagnitude, 1e-3f);
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - width * 3f)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + width * 3f));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - width * 3f)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + width * 3f));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 p = new Vector2(x, y) - a;
                float u = Mathf.Clamp01(Vector2.Dot(p, ab) / len2);
                float d = (p - ab * u).magnitude / width;
                float ends = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * Mathf.PI)), 0.35f);   // sin(pi) is a hair below 0 in floats: pow of it was NaN, drawn as black shapes   // full along its length, soft only at the very ends
                img[y * W + x] += amount * Mathf.Exp(-0.5f * d * d) * ends;
            }
    }

    // ── Helpers ─────────────────────────────────────────────────────────────

    float Fade(float at, float seconds) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_clock - at) / Mathf.Max(0.01f, seconds))); }

    static Color WithAlpha(Color c, float k) { c.a *= k; return c; }

    void Place(RectTransform rt)
    {
        rt.gameObject.layer = _overlay.gameObject.layer;
        rt.SetParent(_frontMode && _front != null ? _front : _overlay, false);
    }

    Image MakeImage(string name, Sprite sprite, Color colour)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        Place(img.rectTransform);
        img.sprite = sprite;
        img.color = WithAlpha(colour, 0f);
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI MakeText(string name, string text, TextAlignmentOptions align, float h)
    {
        var tmp = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        Place(tmp.rectTransform);
        tmp.text = text;
        tmp.fontSize = labelSize * h;
        tmp.alignment = align;
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
        tmp.color = WithAlpha(labelColour, 0f);
        tmp.rectTransform.sizeDelta = new Vector2(labelSize * h * 12f, labelSize * h * 1.5f);
        tmp.rectTransform.sizeDelta = new Vector2(labelSize * h * 24f, labelSize * h * 1.5f);
        tmp.rectTransform.pivot = align == TextAlignmentOptions.TopLeft ? new Vector2(0f, 1f)
                                : align == TextAlignmentOptions.BottomLeft ? new Vector2(0f, 0f)
                                : align == TextAlignmentOptions.Bottom ? new Vector2(0.5f, 0f)
                                : new Vector2(0.5f, 1f);
        return tmp;
    }

    static void SetPoint(RectTransform rt, Vector2 at)
    {
        rt.anchorMin = rt.anchorMax = at;
        rt.anchoredPosition = Vector2.zero;
    }

    /// <summary>Stretch between two screen fractions, padded by wide and tall canvas units.</summary>
    static void SetSpan(RectTransform rt, Vector2 from, Vector2 to, float wide, float tall)
    {
        rt.anchorMin = Vector2.Min(from, to);
        rt.anchorMax = Vector2.Max(from, to);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(wide, tall);
    }

    /// <summary>A soft round blob for the gas and the quasar.</summary>
    static Sprite Soft
    {
        get
        {
            if (_soft != null) return _soft;
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Soft dot" };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = (x - (S - 1) * 0.5f) / (S * 0.5f), dy = (y - (S - 1) * 0.5f) / (S * 0.5f);
                    float v = Mathf.Exp(-0.5f * (dx * dx + dy * dy) / 0.12f) * Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(v) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _soft = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
            return _soft;
        }
    }

    void OnDisable()
    {
        if (_overlay != null) Destroy(_overlay.gameObject);
        if (_front != null) Destroy(_front.gameObject);
        if (_hazeTex != null) Destroy(_hazeTex);
        _lines.Clear();
        _notes.Clear(); _noteBars.Clear(); _noteAt.Clear();
        _legend.Clear(); _legendColour.Clear(); _legendHead = null;
        _dipCall = _cloudCall = _dmCall = _voidCall = null;
    }
}
