using System;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// The tutorial's spectrum bar, drawn from the journey's own baked data, so the tutorial
/// and the journey are one continuous piece of physics.
///
/// WHAT IT PLAYS. The first stretch of the real journey, time-compressed: from the moment
/// of emission (z = 3.62) the light's lookback runs down at gyrPerSecond (0.003 Gyr/s, so
/// the ~60 s of Phase 3 cover ~0.18 Gyr, about 1.5% of the trip). The journey then carries
/// on from exactly that point (SpectrumHandoff_NEW) — the bar before and after the black is
/// the same frame.
///
/// WHY IT SPEEDS UP. Real redshift over that stretch is small: lines move ~0.035 of the full
/// 1216–9000 Å bar in a minute, so atoms 2.4 s apart would land ~1 px apart. From the frame
/// that names redshift (D6) the clock runs redshiftSpeedUp times faster (~10×): the D5 line
/// is seen to pick up speed, the clouds after it cut stripes ~10 px apart on the full bar,
/// and by D9 the first line has reached ~1850 Å — still UV, which is the truth: hydrogen's
/// colour at departure is one the eye cannot see. NOT REAL, and the journey pays for it:
/// it opens ~1 Gyr further on and holds its bar there until the tracker catches up.
///
/// THE ZOOM (off). Before the speed-up the bar magnified 1202–1350 Å (~17×) from D4 to D9
/// so the lines could be told apart. Sped up, the full bar does that, and the bands keep
/// their places (LARC, 26 Oct). Tick magnify to bring it back.
///
/// WHAT AN ATOM DOES. On each absorption the line is cut at the birth tick, as before — but
/// it is a REAL line: the strongest absorber in the cells the light has just crossed, at its
/// real depth and width. Until D9 only those lines are shown; at D9 the rest of the forest
/// (all the gas the atoms stand for) fades in, so what the journey inherits is the complete,
/// unedited data.
///
/// THE TRAIL. The ribbon uses the same axis as the bar, and its colours are real
/// wavelengths on that axis: UV below 4000 Å, the visible rainbow 4000–7000 Å, IR above.
/// The band edges are pushed into PhotonSpectrumTrail's uvBandWidth / irBandWidth, which the
/// tutorial's band overlays already read, and the ribbon's colour texture is replaced via a
/// MaterialPropertyBlock (the shared material is untouched).
///
/// ISOLATION. Everything goes through hooks the tutorial already exposes
/// (TutorialSpectrum_NEW.SetExternalSource, SpectrumHUD_NEW.SetExternalCurve,
/// AbsorptionField_NEW.SetExternalAbsorption). Untick useBakedData — even while playing —
/// and every override is released; the tutorial runs exactly as it did before.
/// </summary>
[DefaultExecutionOrder(60)]
[DisallowMultipleComponent]
[HierarchyBadge_NEW("TUT DATA", "#E2506A")]
public class TutorialBakedSpectrum_NEW : MonoBehaviour, ITutorialSpectrumSource_NEW
{
    [Header("Switch")]
    [Tooltip("THE KILL SWITCH. Off = nothing is loaded or overridden; the tutorial's own " +
             "authored spectrum runs exactly as before. Can be flipped while playing.")]
    [SerializeField] bool useBakedData = true;

    [Header("Data")]
    [Tooltip("SpectrumData/Baked/SpectrumJourney.bytes — the SAME file the journey reads. " +
             "Needs format 4 or later (re-bake if the console says the file has no path record).")]
    [SerializeField] TextAsset bakedFile;

    [Header("Wiring (found in the scene if empty)")]
    [SerializeField] TutorialSpectrum_NEW spectrum;
    [SerializeField] SpectrumHUD_NEW hud;
    [SerializeField] AbsorptionField_NEW field;
    [SerializeField] TutorialDirector_NEW director;

    [Tooltip("The photon trail. Its band widths are set to the real UV / visible / IR edges, " +
             "and its colour texture is replaced with real wavelengths on the bar's axis.")]
    [SerializeField] PhotonSpectrumTrail spectrumTrail;

    public enum Curve
    {
        Flux = 0,
        Transmission = 1
    }

    [Header("Look")]
    [Tooltip("FLUX (default, same as the journey): the quasar's own spectrum with the lines " +
             "cut into it — the Ly-alpha peak slides red with the lines, because redshift moves " +
             "everything. TRANSMISSION: a flat line with only the dips, which holds still while " +
             "the lines move (what D7's description says), but does NOT match the journey's bar " +
             "at the cut.")]
    [SerializeField] Curve curve = Curve.Flux;

    [Tooltip("Samples across the bar.")]
    [Range(128, 2048)]
    [SerializeField] int columns = 1024;

    [Tooltip("How much of the gap between two HUD points each point averages (0.1–1). The points ride " +
             "with the lines, so a line is measured the same way every frame (no jumping, nothing " +
             "smoothed away) — same as the journey's hudBinWidth.")]
    [Range(0.1f, 1f)]
    [SerializeField] float hudBinWidth = 0.5f;

    [Tooltip("Not magnified: each atom's line on the BAR is drawn this many HUD points either side " +
             "of where it is, at its REAL depth. On the full bar a real line is a fraction of a point, " +
             "and averaged into a point it kept a third of its depth — only the first, on the tall " +
             "Ly-alpha peak and boxed, could be seen. The atoms' lines are measured on their own at 8× " +
             "the points, so the depth is the line's own. Fades out as the forest is revealed (D9), so " +
             "the journey's bar at the handoff is the data as it is. 0 = off.")]
    [Range(0, 4)]
    [SerializeField] int barLineHalfWidth = 1;

    [Header("Time compression")]
    [Tooltip("Gyr of the journey per second of tutorial (scaled time: D5's slow motion slows " +
             "it, the pause stops it). 0.003 ≈ 0.18 Gyr over Phase 3's ~60 s ≈ 1.5% of the " +
             "journey. Real light takes 0.18 Gyr; the journey's own pace is ~30× faster than " +
             "this, so the tutorial is the slowest part of the trip.")]
    [Range(0.0005f, 0.05f)]
    [SerializeField] float gyrPerSecond = 0.003f;

    [Tooltip("The clock stops here, in Gyr after emission, however long the visitor lingers. " +
             "0.24 = 2% of the journey.")]
    [Range(0.01f, 2f)]
    [SerializeField] float maxSpanGyr = 0.24f;

    [Tooltip("From the frame that names redshift (StartDrift, D6) the clock runs this many times " +
             "faster. NOT REAL: at the real rate two clouds a few seconds apart cut lines a pixel " +
             "apart and the barcode never shows. At 10 every cloud after the first leaves its own " +
             "stripe ~10 px from the last on the full bar. 1 = off. The cap above grows by the same " +
             "factor, and the journey carries on from wherever the clock stopped.\n\n" +
             "With magnify on, ~2.5 is enough (and more runs the lines off the window).")]
    [Range(1f, 30f)]
    [SerializeField] float redshiftSpeedUp = 10f;

    [Tooltip("Seconds over which the boost comes in, so the line is seen to pick up speed as " +
             "redshift is named rather than jump.")]
    [Range(0f, 5f)]
    [SerializeField] float boostRampSeconds = 1.5f;

    [Header("Magnified view")]
    [Tooltip("Off (default): the bar stays the full 1216–9000 Å throughout and the speed-up " +
             "spreads the lines. On: the old magnified window from zoomInBeat to zoomOutBeat.")]
    [SerializeField] bool magnify = false;

    [Tooltip("Width of the magnified window, in ln(wavelength). 0.117 ≈ 1202–1350 Å, ~17× the " +
             "full bar. Lines a beat apart land a finger-width apart.")]
    [Range(0.02f, 0.5f)]
    [SerializeField] float zoomWidthLn = 0.117f;

    [Tooltip("How much of the window sits LEFT of the birth tick (light not yet absorbed).")]
    [Range(0f, 0.5f)]
    [SerializeField] float zoomLeftShare = 0.1f;

    [Tooltip("Entering this beat zooms in.")]
    [SerializeField] string zoomInBeat = "D4";

    [Tooltip("Entering this beat zooms back out to the full bar — what the journey opens on.")]
    [SerializeField] string zoomOutBeat = "D9";

    [Min(0.1f)]
    [SerializeField] float zoomSeconds = 2f;

    [Header("Lines")]
    [Tooltip("Cells (37 km/s each) back from the birth tick searched for the atom's line: the " +
             "strongest absorber the light has just crossed. Small, so the line is born at the tick.")]
    [Range(1, 64)]
    [SerializeField] int searchCells = 12;

    [Tooltip("If nothing that deep is in searchCells, look this far back instead.")]
    [Range(1, 200)]
    [SerializeField] int searchCellsFallback = 40;

    [Tooltip("A line shallower than this is not good enough for an atom; widen the search.")]
    [Range(0f, 1f)]
    [SerializeField] float minLineDepth = 0.6f;

    [Tooltip("The revealed line extends from its deepest cell while absorption stays above " +
             "this fraction of the peak — i.e. the line's real width.")]
    [Range(0.05f, 0.95f)]
    [SerializeField] float lineEdgeFraction = 0.25f;

    [Range(1, 40)]
    [SerializeField] int maxLineHalfCells = 5;

    [Header("Forest reveal")]
    [Tooltip("Entering this beat fades in the rest of the forest — every cell of gas, not just " +
             "the atoms' lines — so the journey inherits the complete data.")]
    [SerializeField] string revealBeat = "D9";

    [Tooltip("Off (default): the tutorial keeps its own look to the end — the atoms' lines only — " +
             "and the full real forest is the journey's (LARC, 26 Oct). The journey's bar opens on it " +
             "after the black. On: the forest fades in at revealBeat, as before.")]
    [SerializeField] bool revealForest = false;

    [Min(0.1f)]
    [SerializeField] float revealSeconds = 3f;

    public enum TrailAxis
    {
        AllBands = 0,
        FollowBar = 1
    }

    [Header("Trail colours")]
    [Tooltip("ALL BANDS (default): the ribbon always shows UV, visible and IR, on a fixed " +
             "piecewise axis — the bar zooms on its own. The region where the tutorial's lines " +
             "live (birth tick to lineRegionEndA) gets lineRegionShare of the ribbon so they are " +
             "readable; the rest of the UV, the visible and the IR each get their own share. " +
             "Every colour is still its real wavelength; only the spacing is stretched, like a " +
             "broken axis.\n\nFOLLOW BAR: the ribbon uses exactly the bar's axis, zoom included " +
             "(all UV while zoomed).")]
    [SerializeField] TrailAxis trailAxis = TrailAxis.AllBands;

    [Tooltip("Light BLUER than the birth tick, 1000 Å to the line region: real light, never absorbed by Ly-alpha. It is there to push the line region away from the ribbon's outer edge, where the trail shader fades everything — black lines included — to nothing.")]
    [Range(0f, 0.4f)]
    [SerializeField] float farUvFraction = 0.12f;

    [Tooltip("Right end of the line region on the ribbon, Å. The tutorial's lines reach ~1310 Å.")]
    [Range(1250f, 3000f)]
    [SerializeField] float lineRegionEndA = 1400f;

    [Tooltip("The same, while the bar is not magnified: sped up, the lines reach ~1850 Å, and " +
             "past the line region they would bunch into the squeezed rest of the UV.")]
    [Range(1250f, 3990f)]
    [SerializeField] float lineRegionEndFullBarA = 2200f;

    [Range(0.05f, 0.6f)]
    [SerializeField] float lineRegionFraction = 0.25f;

    [Tooltip("The rest of the UV, lineRegionEndA to 4000 Å.")]
    [Range(0.02f, 0.5f)]
    [SerializeField] float uvRestFraction = 0.05f;

    [Tooltip("Visible, 4000–7000 Å. IR gets whatever is left.")]
    [Range(0.1f, 0.8f)]
    [SerializeField] float visibleFraction = 0.40f;

    // LARC review, 25 November: D2 says "Human eyes can only see this narrow band in the middle",
    // and the band was 40% of the ribbon, off to one side: a scientist would object. So the ribbon
    // starts with the visible band squeezed to a narrow strip in its middle (UV and IR wide on
    // either side of it), and opens to visibleFraction once the bar is on screen (D3), while the
    // bar lights its own visible band. Only the visible share changes, so the birth tick and every
    // line on the trail stay where they are; IR takes what is left.
    [Header("Visible band: narrow at first, opening at D3 (LARC 25 Nov)")]
    [Tooltip("Start each run with the visible band squeezed (squeezedVisibleFraction), opening once the bar is on screen.")]
    [SerializeField] bool squeezeVisibleAtStart = true;

    // ONE AXIS (1 Dec, final). The ribbon and the bar are one ruler from start to end: an unstretched
    // ln λ axis, 1000 Å to the data's end, the bar's own kind of axis with a little more UV so the
    // birth tick (1216 Å) is not on the ribbon's faded edge. Visible is its true share, about a
    // quarter, towards the IR side, on both. The narrowing and opening below are left for A/B only:
    // the story's "narrow" moment is now the light starting WHITE and splitting into its colours as
    // D1's line starts (TutorialTrailBands_NEW.startWhite), and D2's flash dimming UV and IR.
    [Tooltip("One real axis for the ribbon, the same as the bar's (ln λ, 1000 Å to the data's end), from " +
             "start to finish: no squeeze, no opening, no stretched line region. Off: the piecewise teaching axis.")]
    [SerializeField] bool oneRealAxis = true;

    // 1 Dec review: "compress the rainbow at the start so the visible band looks narrow, then expand
    // it later". The opening picture is the light as it really is across everything it carries —
    // X-ray to far-IR, where 400–700 nm is a sliver of a few per cent — so the visible band starts as
    // a thin strip in the middle, UV wide on one side and IR on the other. From D3 it opens, slowly,
    // to the teaching shares (visibleFraction): openly a magnification, like the bar's zoom.
    // (On the ribbon's own 1000–9000 Å, the visible band's true share would be ~25% on ln λ.)
    [Tooltip("OPTION: narrow, then open. On: the visible band starts as a thin strip (narrowStartFraction, at " +
             "narrowStartCentre: its real place between X-ray and far-IR) and opens over expandVisible once D2's " +
             "line is done (D3) - to the real axis with oneRealAxis on, to visibleFraction with it off. Off: the " +
             "ribbon is on its axis from the start. Can be toggled while playing, before D3.")]
    [SerializeField] bool startNarrow = false;

    // Where 400–700 nm really sits in the quasar's light, X-ray (1 nm) to far-IR (1 mm), on a log
    // axis (10⁻⁹ to 10⁻³ m, six decades): log10(400 nm) = −6.40 → 0.434, log10(700 nm) = −6.15 →
    // 0.474. So 4% wide, a little to the UV side of the middle — not dead centre.
    [Tooltip("The visible band's share of the ribbon at the start (startNarrow). 0.04: 400–700 nm out of " +
             "X-ray (1 nm) to far-IR (1 mm) on a log axis.")]
    [Range(0.01f, 0.3f)]
    [SerializeField] float narrowStartFraction = 0.04f;

    [Tooltip("Where the middle of the visible band sits at the start, 0 the UV edge, 1 the IR edge. 0.454: " +
             "its real place between X-ray and far-IR on a log axis, a little to the UV side of the middle.")]
    [Range(0.1f, 0.9f)]
    [SerializeField] float narrowStartCentre = 0.454f;

    [Tooltip("The visible band's share of the ribbon while squeezed (startNarrow off). 0.16 puts it at 0.42 to 0.58: the middle.")]
    [Range(0.05f, 0.4f)]
    [SerializeField] float squeezedVisibleFraction = 0.16f;

    [Tooltip("Seconds after the bar appears (D3) before the band starts to open, and seconds it takes. D3 " +
             "starts as D2's line (\"Human eyes can only see this narrow band in the middle. The rest is " +
             "invisible.\") ends, so 0 opens it straight after that line.")]
    [SerializeField] Vector2 expandVisible = new Vector2(0f, 6f);

    [SerializeField] bool driveBands = true;
    [SerializeField] bool driveTrailColours = true;

    [Header("Invisible light (UV and IR)")]
    [Tooltip("Brightness of UV and IR right next to the visible band (0–1, of full). From there each " +
             "fades outwards to nothing at the ribbon's edge, so the eye reads it as light that is " +
             "leaving what can be seen.")]
    [Range(0f, 1f)]
    [SerializeField] float invisibleBrightness = 0.55f;

    [Tooltip("Brightness held through the UV region where the tutorial's lines are, so their black " +
             "stripes still read against it.")]
    [Range(0f, 1f)]
    [SerializeField] float lineRegionBrightness = 0.42f;

    [Tooltip("How much of its colour UV and IR keep (0 = grey, 1 = full violet / red). Low: only the " +
             "visible band is a rainbow, so colour itself says 'this you can see'.")]
    [Range(0f, 1f)]
    [SerializeField] float invisibleSaturation = 0.3f;

    [Range(32, 1024)]
    [SerializeField] int trailTextureWidth = 256;

    [Header("Trail lines")]
    [Tooltip("Narrows the absorption lines ON THE TRAIL ONLY, so neighbouring lines stop running " +
             "into each other. Each column is scaled by (its depth / the deepest nearby) to this " +
             "power minus one: a line's deepest point keeps its full depth, its fading wings are " +
             "cut back. 1 = off, the data as it is. The bar is never touched.")]
    [Range(1f, 6f)]
    [SerializeField] float trailLineSharpness = 2.5f;

    [Tooltip("How far either side, in trail columns, counts as 'nearby' when finding a line's " +
             "deepest point. About a line's half-width on the ribbon.")]
    [Range(1, 64)]
    [SerializeField] int trailSharpenWindow = 12;

    [Tooltip("Not magnified: each line on the ribbon is drawn this many columns either side of " +
             "where it is, at its real depth. A real line is narrower than a column there, and " +
             "averaged into columns it blinked as it slid from one to the next. 0 = off.")]
    [Range(0, 6)]
    [SerializeField] int trailLineHalfColumns = 1;

    [Header("Debug")]
    [SerializeField] bool logLoad = true;

    // ── State ────────────────────────────────────────────────────────────────

    BakedSpectrumData_NEW _data;
    bool _active;
    bool _failed;

    float[] _flux;
    float[] _transmission;
    float[] _curve;
    float[] _absorption;
    float[] _weight;            // per record cell: how much of it is shown (atoms' lines)
    Func<int, float> _weightFn;
    Func<int, float> _atomFn;   // the atoms' lines only, whatever the forest reveal

    float _lookback;
    bool _running;
    float _zNow;
    float _boost = 1f;          // current clock multiplier
    float _boostTime = -1f;     // seconds since StartDrift, -1 before it

    float _zoom;                // 0 full bar, 1 magnified
    float _zoomFrom;
    float _zoomTo;
    float _zoomTime = -1f;

    float _revealAll;
    float _revealTime = -1f;

    bool _hasLine;
    float _lineZ;
    int _lines;

    double _lnMin;
    double _lnMax;

    float _origUv = -1f;
    float _origIr = -1f;
    TrailRenderer _trail;
    MaterialPropertyBlock _block;
    Texture2D _trailTex;
    Color32[] _trailPixels;
    double _texLnMin = double.NaN;
    float _texExpand = -1f;

    // The visible band's opening: 0 squeezed, 1 visibleFraction. -1 while waiting for the bar.
    float _expand = 1f, _expandTime = -1f;
    double _texLnMax = double.NaN;

    static readonly int SpectrumTexId = Shader.PropertyToID("_SpectrumTex");
    static readonly double LnBirth = Math.Log(BakedSpectrumData_NEW.LymanAlphaA);

    // ── Public ───────────────────────────────────────────────────────────────

    public bool IsActive { get { return _active; } }
    public float CurrentZ { get { return _zNow; } }
    public float CurrentLookbackGyr { get { return _lookback; } }

    public void SetUseBakedData(bool on) { useBakedData = on; }

    /// <summary>Zoom into the birth tick. Hung on zoomInBeat; callable from anywhere.</summary>
    public void ZoomIn() { StartZoom(1f); }

    /// <summary>Back out to the full bar — the journey's framing.</summary>
    public void ZoomOut() { StartZoom(0f); }

    /// <summary>Fade the whole forest in.</summary>
    public void RevealForest() { if (_revealAll < 1f) _revealTime = 0f; }

    // ── ITutorialSpectrumSource_NEW ──────────────────────────────────────────

    public float RestFramePosition { get { return AxisT(LnBirth); } }

    public bool HasTrackedLine { get { return _active && _hasLine && TrackedLinePosition <= 1f; } }

    public float TrackedLinePosition
    {
        get { return _hasLine ? AxisT(LnBirth + Math.Log((1.0 + _lineZ) / (1.0 + _zNow))) : 0f; }
    }

    public float TrackedLineTrailPosition
    {
        get { return _hasLine ? TrailT(LnBirth + Math.Log((1.0 + _lineZ) / (1.0 + _zNow))) : 0f; }
    }

    public float BarVisibleStart { get { return Mathf.Clamp01(AxisT(Math.Log(4000.0))); } }
    public float BarVisibleEnd { get { return Mathf.Clamp01(AxisT(Math.Log(7000.0))); } }

    public void OnClear()
    {
        ResetState();
        _running = true;   // the bar drifts from the moment it is on screen (D3), as before
    }

    public void OnStartDrift()
    {
        // Redshift does not switch on, it was always happening; the frame that names it only
        // speeds the clock up (redshiftSpeedUp) so the lines that follow spread into a barcode.
        if (_boostTime < 0f) _boostTime = 0f;
    }

    public void OnReset()
    {
        ResetState();
        Squeeze();
        _running = false;
    }

    /// <summary>
    /// The visible band back to its narrow start, to open again when the bar next appears. At
    /// activation and the attract reset only: not in ResetState, which D3's own Clear runs.
    /// </summary>
    void Squeeze()
    {
        _expand = squeezeVisibleAtStart ? 0f : 1f;
        _expandTime = -1f;
    }

    public bool Absorb()
    {
        if (!_active) return false;

        int now = (int)Math.Floor(_data.RecordCellFromZ(_zNow));
        if (now < 0) now = 0;

        int best = Deepest(now, searchCells);
        if (1f - _data.RecordAt(best) < minLineDepth) best = Deepest(now, searchCellsFallback);

        float peak = 1f - _data.RecordAt(best);
        float edge = peak * lineEdgeFraction;
        int lo = best, hi = best;
        while (best - lo < maxLineHalfCells && lo - 1 >= 0 && 1f - _data.RecordAt(lo - 1) > edge) lo--;
        while (hi - best < maxLineHalfCells && hi + 1 <= now && 1f - _data.RecordAt(hi + 1) > edge) hi++;

        for (int q = Mathf.Max(0, lo - 1); q <= Mathf.Min(_weight.Length - 1, hi + 1); q++)
            _weight[q] = Mathf.Max(_weight[q], q < lo || q > hi ? 0.5f : 1f);

        _lineZ = (float)_data.ZFromRecordCell(best);
        _hasLine = true;
        _lines++;

        if (_lines == 1) SpectrumHandoff_NEW.FirstLineZ = _lineZ;

        if (logLoad)
            Debug.Log("[TutorialBakedSpectrum_NEW] Atom " + _lines + ": real line at z " + _lineZ.ToString("0.0000") +
                      " (depth " + peak.ToString("0.00") + ", " + (hi - lo + 1) + " cells), light at z " +
                      _zNow.ToString("0.0000") + ".", this);
        return true;
    }

    // ── Lifecycle ────────────────────────────────────────────────────────────

    void Awake()
    {
        // Inactive objects too: TutorialSpectrum_NEW hides the bar in its own Awake, and
        // FindObjectOfType (2019.4) skips anything inactive — the HUD would come back null.
        if (spectrum == null) spectrum = FindInScene<TutorialSpectrum_NEW>();
        if (director == null) director = FindInScene<TutorialDirector_NEW>();
        _weightFn = CellWeight;
        _atomFn = AtomWeight;
    }

    /// <summary>
    /// The rest of the wiring, resolved in Start (after every Awake): the HUD and field are
    /// taken from TutorialSpectrum_NEW itself, so they are the bar it actually shows.
    /// </summary>
    void ResolveWiring()
    {
        if (hud == null && spectrum != null) hud = spectrum.Hud;
        if (field == null && spectrum != null) field = spectrum.Field;
        if (hud == null) hud = FindInScene<SpectrumHUD_NEW>();
        if (field == null) field = FindInScene<AbsorptionField_NEW>();
        if (spectrumTrail == null) spectrumTrail = FindInScene<PhotonSpectrumTrail>();
        if (spectrumTrail != null && _trail == null) _trail = spectrumTrail.GetComponent<TrailRenderer>();
    }

    T FindInScene<T>() where T : Component
    {
        T[] all = Resources.FindObjectsOfTypeAll<T>();
        for (int i = 0; i < all.Length; i++)
            if (all[i] != null && all[i].gameObject.scene == gameObject.scene) return all[i];
        return null;
    }

    void OnEnable()
    {
        if (director != null) director.OnBeatEntered += HandleBeat;
    }

    void Start()
    {
        if (useBakedData) Activate();
    }

    void OnDisable()
    {
        if (director != null) director.OnBeatEntered -= HandleBeat;
        // NOT clearing the handoff: this runs when the tutorial scene unloads, which is
        // exactly when the journey needs it.
        Release(false);
    }

    void OnDestroy()
    {
        if (_trailTex != null) Destroy(_trailTex);
    }

    void Update()
    {
        if (useBakedData && !_active && !_failed) Activate();
        if (!useBakedData && _active) Release(true);
        if (!_active) return;

        // Scaled time, like the field's own drift — D5's slow motion slows the light — and
        // nothing while the tutorial is paused.
        float dt = TutorialClock_NEW.DeltaTime > 0f ? Time.deltaTime : 0f;

        if (_boostTime >= 0f)
        {
            _boostTime += dt;
            float k = boostRampSeconds > 0f ? Smooth(_boostTime / boostRampSeconds) : 1f;
            _boost = 1f + (Mathf.Max(1f, redshiftSpeedUp) - 1f) * k;
        }

        if (_running)
            _lookback = Mathf.Max(_data.LookbackStartGyr - maxSpanGyr * Mathf.Max(1f, redshiftSpeedUp),
                                  _lookback - gyrPerSecond * _boost * dt);
        _zNow = _data.ZFromLookback(_lookback);

        if (_zoomTime >= 0f)
        {
            _zoomTime += dt;
            float k = Smooth(_zoomTime / zoomSeconds);
            _zoom = _zoomFrom + (_zoomTo - _zoomFrom) * k;
            if (_zoomTime >= zoomSeconds) _zoomTime = -1f;
        }

        if (_revealTime >= 0f)
        {
            _revealTime += dt;
            _revealAll = Smooth(_revealTime / revealSeconds);
            if (_revealTime >= revealSeconds) { _revealAll = 1f; _revealTime = -1f; }
        }

        // The visible band opens once the bar is on screen (D3 shows it; a debug jump past D3
        // replays that). Unscaled by the slow motion like the rest: the tutorial clock's.
        if (_expand < 1f)
        {
            if (_expandTime < 0f && spectrum != null && spectrum.IsVisible) _expandTime = 0f;
            if (_expandTime >= 0f)
            {
                _expandTime += TutorialClock_NEW.DeltaTime;
                _expand = Smooth((_expandTime - expandVisible.x) / Mathf.Max(0.1f, expandVisible.y));
                if (_expandTime >= expandVisible.x + expandVisible.y) _expand = 1f;
            }
        }

        Draw();

        // Every frame, so whenever the scene changes the journey gets the latest moment.
        SpectrumHandoff_NEW.EndLookbackGyr = _lookback;
    }

    // ── Activation ───────────────────────────────────────────────────────────

    void Activate()
    {
        if (_active) return;

        if (bakedFile == null) { Fail("no baked file assigned (SpectrumData/Baked/SpectrumJourney.bytes)."); return; }

        string error;
        _data = BakedSpectrumData_NEW.Load(bakedFile.bytes, out error);
        if (_data == null) { Fail("could not read '" + bakedFile.name + "': " + error); return; }
        if (!_data.HasRecord)
        {
            Fail("'" + bakedFile.name + "' has no path record (format 3). Re-bake with Tools > Journey NEW > " +
                 "Spectrum Data > Bake Journey Spectrum.");
            _data = null;
            return;
        }
        if (spectrum == null) { Fail("no TutorialSpectrum_NEW in the scene."); _data = null; return; }

        ResolveWiring();
        if (hud == null) { Fail("no SpectrumHUD_NEW found for the tutorial bar — assign Hud by hand."); _data = null; return; }

        _flux = new float[columns];
        _transmission = new float[columns];
        _curve = new float[hud != null ? Mathf.Max(2, hud.SampleCount) : columns];
        _absorption = new float[columns];
        _weight = new float[_data.RecordCells];

        _active = true;
        ResetState();
        Squeeze();

        spectrum.SetExternalSource(this);
        if (hud != null) hud.SetExternalCurve(_curve, _curve.Length);
        if (field != null) field.SetExternalAbsorption(_absorption, _absorption.Length);

        if (spectrumTrail != null)
        {
            _origUv = spectrumTrail.uvBandWidth;
            _origIr = spectrumTrail.irBandWidth;
        }

        Draw();

        if (logLoad)
            Debug.Log("[TutorialBakedSpectrum_NEW] Tutorial bar drawn from '" + bakedFile.name + "': light leaves z " +
                      _data.ZQuasar.ToString("0.00") + " at " + gyrPerSecond.ToString("0.000") + " Gyr/s, " +
                      (magnify ? "magnified " + ((Math.Log(_data.LambdaMax) - LnBirth) / zoomWidthLn).ToString("0") + "× from " +
                                 zoomInBeat + " to " + zoomOutBeat : "full bar, ×" + redshiftSpeedUp.ToString("0.#") + " from redshift") +
                      (revealForest ? ", forest revealed at " + revealBeat : ", atoms' lines only (no forest reveal)") + ". Drawing on HUD '" + hud.name +
                      "', field '" + (field != null ? field.name : "NONE") + "', trail '" + (spectrumTrail != null ? spectrumTrail.name : "NONE") +
                      "', beats from " + (director != null ? director.name : "NONE (no zoom or reveal!)") + ".", this);
    }

    void Release(bool clearHandoff)
    {
        if (!_active) return;

        if (spectrum != null) spectrum.ClearExternalSource(this);
        if (hud != null && hud.HasExternalCurve) hud.ClearExternalCurve();
        if (field != null && field.HasExternalAbsorption) field.ClearExternalAbsorption();

        if (spectrumTrail != null && _origUv >= 0f)
        {
            spectrumTrail.uvBandWidth = _origUv;
            spectrumTrail.irBandWidth = _origIr;
        }

        if (_trail != null && _block != null)
        {
            // A block cannot drop one property; clear it and let TutorialTrailBands_NEW
            // re-apply its own values next frame.
            _block.Clear();
            _trail.SetPropertyBlock(_block);
        }
        _texLnMin = _texLnMax = double.NaN;
        _texExpand = -1f;

        // Switched off by hand: the journey must not continue from a tutorial that is no
        // longer drawing the data.
        if (clearHandoff) SpectrumHandoff_NEW.Clear();

        _active = false;
        _data = null;
        if (logLoad) Debug.Log("[TutorialBakedSpectrum_NEW] Released — the tutorial's own spectrum is back.", this);
    }

    void Fail(string reason)
    {
        _failed = true;
        _active = false;
        Debug.LogError("[TutorialBakedSpectrum_NEW] Switched off: " + reason, this);
    }

    void ResetState()
    {
        if (_data == null) return;

        _lookback = _data.LookbackStartGyr;
        _zNow = _data.ZQuasar;
        _boost = 1f;
        _boostTime = -1f;
        _zoom = _zoomFrom = _zoomTo = 0f;
        _zoomTime = -1f;
        _revealAll = 0f;
        _revealTime = -1f;
        _hasLine = false;
        _lines = 0;
        if (_weight != null) Array.Clear(_weight, 0, _weight.Length);

        SpectrumHandoff_NEW.EndLookbackGyr = _lookback;
        SpectrumHandoff_NEW.FirstLineZ = float.NaN;
    }

    void HandleBeat(TutorialBeat_NEW beat)
    {
        if (!_active || beat == null) return;
        string id = beat.BeatId;
        if (magnify && Is(id, zoomInBeat)) ZoomIn();
        if (Is(id, zoomOutBeat)) ZoomOut();
        if (revealForest && Is(id, revealBeat)) RevealForest();
    }

    static bool Is(string id, string want)
    {
        return !string.IsNullOrEmpty(want) && string.Equals(id, want, StringComparison.OrdinalIgnoreCase);
    }

    void StartZoom(float to)
    {
        if (!_active) return;
        // Already there (D9's zoom-out with the bar never magnified): no run. A run holds the
        // HUD points still for zoomSeconds (phase 0), and the lines shook across them at D9.
        if (_zoomTime < 0f && Mathf.Approximately(_zoom, to)) return;
        _zoomFrom = _zoom;
        _zoomTo = to;
        _zoomTime = 0f;
    }

    // ── Drawing ──────────────────────────────────────────────────────────────

    void Draw()
    {
        double fullMin = Math.Log(_data.LambdaMin), fullMax = Math.Log(_data.LambdaMax);
        double zMin = LnBirth - zoomLeftShare * zoomWidthLn, zMax = LnBirth + (1.0 - zoomLeftShare) * zoomWidthLn;
        _lnMin = fullMin + (zMin - fullMin) * _zoom;
        _lnMax = fullMax + (zMax - fullMax) * _zoom;
        if (hud != null) hud.SetWavelengthAxis(Math.Exp(_lnMin), Math.Exp(_lnMax));

        bool flux = curve == Curve.Flux;
        _data.SampleView(_zNow, Math.Exp(_lnMin), Math.Exp(_lnMax), null, _transmission,
                         _revealAll >= 1f ? null : _weightFn);

        // The bar curve on points that ride with the lines (see BakedSpectrumSource_NEW.DrawHudRiding).
        // While the bar is zooming the step itself changes, so the points stay put for those seconds.
        {
            int n = _curve.Length;
            double step = (_lnMax - _lnMin) / (n - 1);
            double moved = (Math.Log(1.0 + _data.ZQuasar) - Math.Log(1.0 + _zNow)) / step;
            float phase = _zoomTime >= 0f ? 0f : (float)(moved - Math.Floor(moved));
            _data.SampleView(_zNow, Math.Exp(_lnMin + phase * step), Math.Exp(_lnMax + phase * step),
                             flux ? _curve : null, flux ? null : _curve,
                             _revealAll >= 1f ? null : _weightFn, 1f, hudBinWidth);
            if (!magnify && barLineHalfWidth > 0 && _revealAll < 1f) WidenBarLines(_lnMin + phase * step, step, flux);
            if (hud != null) hud.SetExternalCurveShift(phase);
        }

        if (hud != null) hud.MarkExternalCurveDirty();

        // The field feeds the trail. Following the bar it is the bar's own transmission;
        // on the all-bands axis it is sampled segment by segment on the ribbon's axis.
        if (trailAxis == TrailAxis.FollowBar)
        {
            for (int c = 0; c < columns; c++) _absorption[c] = 1f - _transmission[c];
        }
        else
        {
            DrawTrailSegments();
        }
        SharpenTrailLines();
        if (field != null) field.MarkExternalAbsorptionDirty();

        if (driveBands && spectrumTrail != null)
        {
            spectrumTrail.uvBandWidth = Mathf.Clamp01(TrailT(Math.Log(4000.0)));
            spectrumTrail.irBandWidth = Mathf.Clamp01(1f - TrailT(Math.Log(7000.0)));
        }

        if (driveTrailColours) UpdateTrailTexture();
    }

    // ── The ribbon's axis ────────────────────────────────────────────────────

    readonly double[] _segLn = new double[6];
    readonly float[] _segT = new float[6];
    float[] _segBuffer;
    const int Segments = 5;

    /// <summary>Fill the piecewise axis: ln λ break points and where they sit on the ribbon.</summary>
    void BuildTrailAxis()
    {
        _segLn[0] = Math.Log(1000.0);
        _segLn[1] = LnBirth - zoomLeftShare * zoomWidthLn;
        _segLn[2] = Math.Log(Mathf.Clamp(magnify ? lineRegionEndA : Mathf.Max(lineRegionEndA, lineRegionEndFullBarA), 1250f, 3990f));
        _segLn[3] = Math.Log(4000.0);
        _segLn[4] = Math.Log(7000.0);
        _segLn[5] = Math.Log(_data.LambdaMax);

        if (oneRealAxis)
        {
            double span = _segLn[5] - _segLn[0];
            for (int i = 0; i < 6; i++) _segT[i] = (float)((_segLn[i] - _segLn[0]) / span);
            if (startNarrow && squeezeVisibleAtStart && _expand < 1f) NarrowFrom();
            return;
        }

        bool narrow = startNarrow && squeezeVisibleAtStart;
        float s0 = farUvFraction, s1 = lineRegionFraction, s2 = uvRestFraction;
        float s3 = narrow ? visibleFraction : Mathf.Lerp(Mathf.Min(squeezedVisibleFraction, visibleFraction), visibleFraction, _expand);
        float sum = s0 + s1 + s2 + s3;
        if (sum > 0.95f) { float k = 0.95f / sum; s0 *= k; s1 *= k; s2 *= k; s3 *= k; }
        _segT[0] = 0f; _segT[1] = s0; _segT[2] = s0 + s1; _segT[3] = s0 + s1 + s2; _segT[4] = s0 + s1 + s2 + s3; _segT[5] = 1f;

        if (narrow && _expand < 1f) NarrowFrom();
    }

    /// <summary>
    /// The narrow start, blended into the break points already in _segT as the band opens:
    /// the visible band a thin strip at narrowStartCentre, the UV segments keeping their
    /// proportions to its left, IR to its right.
    /// </summary>
    void NarrowFrom()
    {
        float s0 = _segT[1], s1 = _segT[2] - _segT[1], s2 = _segT[3] - _segT[2];
        {
            // Before the opening: the visible band a thin strip in the middle; the UV segments
            // keep their teaching proportions in the half to its left, IR fills the right. Each
            // break point then slides to its teaching place as the band opens.
            float f = Mathf.Min(narrowStartFraction, visibleFraction);
            float uvEnd = Mathf.Clamp(narrowStartCentre - 0.5f * f, 0.05f, 0.95f - f), uvSum = Mathf.Max(1e-4f, s0 + s1 + s2);
            float k = Mathf.Max(0f, _expand);
            _segT[1] = Mathf.Lerp(uvEnd * s0 / uvSum, _segT[1], k);
            _segT[2] = Mathf.Lerp(uvEnd * (s0 + s1) / uvSum, _segT[2], k);
            _segT[3] = Mathf.Lerp(uvEnd, _segT[3], k);
            _segT[4] = Mathf.Lerp(uvEnd + f, _segT[4], k);
        }
    }

    /// <summary>Ribbon position (0 UV edge, 1 IR edge) of a wavelength.</summary>
    float TrailT(double lnLambda)
    {
        if (trailAxis == TrailAxis.FollowBar) return AxisT(lnLambda);
        BuildTrailAxis();
        if (lnLambda <= _segLn[0]) return 0f;
        for (int i = 0; i < Segments; i++)
            if (lnLambda <= _segLn[i + 1])
                return _segT[i] + (_segT[i + 1] - _segT[i]) * (float)((lnLambda - _segLn[i]) / (_segLn[i + 1] - _segLn[i]));
        return 1f;
    }

    /// <summary>Wavelength (ln) at a ribbon position — the inverse of TrailT.</summary>
    double TrailLn(float t)
    {
        if (trailAxis == TrailAxis.FollowBar) return _lnMin + (_lnMax - _lnMin) * t;
        BuildTrailAxis();
        for (int i = 0; i < Segments; i++)
            if (t <= _segT[i + 1] || i == Segments - 1)
                return _segLn[i] + (_segLn[i + 1] - _segLn[i]) * Mathf.Clamp01((t - _segT[i]) / Mathf.Max(1e-6f, _segT[i + 1] - _segT[i]));
        return _segLn[Segments];
    }

    void DrawTrailSegments()
    {
        BuildTrailAxis();
        // Not magnified, the ribbon keeps to the atoms' lines: the line region is four times
        // wider there, and the whole forest revealed into it at D9 ran together into wide bands.
        // The bar still reveals it, so the journey's bar at the handoff is the data as it is.
        Func<int, float> w = !magnify ? _atomFn : _revealAll >= 1f ? null : _weightFn;
        int start = 0;
        for (int i = 0; i < Segments; i++)
        {
            int end = i == Segments - 1 ? columns : Mathf.RoundToInt(_segT[i + 1] * columns);
            int n = end - start;
            if (n < 2) { for (int c = start; c < end; c++) _absorption[c] = 0f; start = end; continue; }

            // Column centres at the segment's own edges, matching SampleView's layout.
            double a = _segLn[i] + (_segLn[i + 1] - _segLn[i]) * 0.5 / n;
            double b = _segLn[i + 1] - (_segLn[i + 1] - _segLn[i]) * 0.5 / n;
            if (!magnify && trailLineHalfColumns > 0)
            {
                SampleTrailSegmentFine(i, n, start, w);
                start = end;
                continue;
            }

            if (_segBuffer == null || _segBuffer.Length != n) _segBuffer = new float[n];
            _data.SampleView(_zNow, Math.Exp(a), Math.Exp(b), null, _segBuffer, w);
            for (int c = 0; c < n; c++) _absorption[start + c] = 1f - _segBuffer[c];
            start = end;
        }
    }

    float[] _segFine;

    /// <summary>
    /// One ribbon segment with its lines at their real depth, trailLineHalfColumns columns either
    /// side. Not magnified a line is narrower than a column, so box-averaged it was whole in one
    /// column on one frame and halved across two the next — and the trail shader cuts a hard black
    /// edge by depth, so it blinked. Sampled at FinePerPoint× and each column taking the deepest
    /// within its window, a line keeps one depth and one width as it slides.
    /// </summary>
    void SampleTrailSegmentFine(int seg, int n, int start, Func<int, float> w)
    {
        int f = FinePerPoint;
        int fineN = n * f;
        if (_segFine == null || _segFine.Length != fineN) _segFine = new float[fineN];

        double lo = _segLn[seg], hi = _segLn[seg + 1];
        double a = lo + (hi - lo) * 0.5 / fineN;
        double b = hi - (hi - lo) * 0.5 / fineN;
        _data.SampleView(_zNow, Math.Exp(a), Math.Exp(b), null, _segFine, w);

        int half = trailLineHalfColumns * f;
        for (int c = 0; c < n; c++)
        {
            float tMin = 1f;
            int j0 = Mathf.Max(0, c * f - half), j1 = Mathf.Min(fineN - 1, c * f + f - 1 + half);
            for (int j = j0; j <= j1; j++) if (_segFine[j] < tMin) tMin = _segFine[j];
            _absorption[start + c] = 1f - tMin;
        }
    }

    float[] _sharpenPeak;

    /// <summary>
    /// The trail's lines, narrowed (trailLineSharpness). The line region is stretched to a
    /// quarter of the ribbon so the tutorial's lines can be told apart, which stretches each
    /// line's wings with it, and close lines ran together. Scaling every column by
    /// (depth / nearby peak)^(k − 1) leaves each line's deepest point exactly as deep and
    /// cuts back only what fades away from it. Absorption only: the bar is drawn from its
    /// own curve and never sees this.
    /// </summary>
    void SharpenTrailLines()
    {
        // Only for the magnified line region, which stretched the wings. On the full bar a line is
        // narrower than a column, and this (non-linear) step flipped it between one column and
        // two as it slid across them — the lines jumped. The journey's trail has no such step.
        if (!magnify || trailLineSharpness <= 1.001f || _absorption == null) return;

        int n = _absorption.Length;
        if (_sharpenPeak == null || _sharpenPeak.Length != n) _sharpenPeak = new float[n];

        int w = Mathf.Max(1, trailSharpenWindow);
        for (int c = 0; c < n; c++)
        {
            float peak = 0f;
            int lo = Mathf.Max(0, c - w), hi = Mathf.Min(n - 1, c + w);
            for (int q = lo; q <= hi; q++) if (_absorption[q] > peak) peak = _absorption[q];
            _sharpenPeak[c] = peak;
        }

        float k = trailLineSharpness - 1f;
        for (int c = 0; c < n; c++)
        {
            float a = _absorption[c];
            float peak = _sharpenPeak[c];
            if (a <= 0f || peak <= 0f) continue;
            _absorption[c] = a * Mathf.Pow(a / peak, k);
        }
    }

    float[] _widenBuf;
    float[] _fineT;
    const int FinePerPoint = 8;
    static readonly Func<int, float> NoLines = q => 0f;

    /// <summary>
    /// The atoms' lines on the bar at their real depth, barLineHalfWidth points either side.
    /// Their transmission alone is sampled at FinePerPoint× the HUD points (each fine column
    /// box-averaged, so a line keeps its depth), and each point takes the lowest within its
    /// window, laid on the line-free continuum. The fine grid rides with the points, so the
    /// shape is the same every frame. The data's own curve is kept wherever it is deeper, and
    /// everything is blended back to it as the forest is revealed.
    /// </summary>
    void WidenBarLines(double lnStart, double step, bool flux)
    {
        int n = _curve.Length;
        int fineN = (n - 1) * FinePerPoint + 1;
        if (_fineT == null || _fineT.Length != fineN) _fineT = new float[fineN];
        if (_widenBuf == null || _widenBuf.Length != n) _widenBuf = new float[n];

        double lnEnd = lnStart + step * (n - 1);
        _data.SampleView(_zNow, Math.Exp(lnStart), Math.Exp(lnEnd), null, _fineT, _atomFn);
        if (flux) _data.SampleView(_zNow, Math.Exp(lnStart), Math.Exp(lnEnd), _widenBuf, null, NoLines, 1f, hudBinWidth);

        int half = barLineHalfWidth * FinePerPoint + FinePerPoint / 2;
        for (int i = 0; i < n; i++)
        {
            int c = i * FinePerPoint;
            float tMin = 1f;
            for (int j = Mathf.Max(0, c - half); j <= Mathf.Min(fineN - 1, c + half); j++)
                if (_fineT[j] < tMin) tMin = _fineT[j];

            float drawn = flux ? _widenBuf[i] * tMin : tMin;
            float shown = Mathf.Min(drawn, _curve[i]);
            _curve[i] = Mathf.Lerp(shown, _curve[i], _revealAll);
        }
    }

    float AtomWeight(int q)
    {
        return q >= 0 && q < _weight.Length ? _weight[q] : 0f;
    }

    float CellWeight(int q)
    {
        float w = q >= 0 && q < _weight.Length ? _weight[q] : 0f;
        return w > _revealAll ? w : _revealAll;
    }

    int Deepest(int now, int back)
    {
        int best = now;
        float bestT = 2f;
        for (int q = now; q >= 0 && q >= now - back; q--)
        {
            // A line an earlier atom already cut is not this atom's: every atom gets its own.
            if (_weight[q] > 0f) continue;
            float t = _data.RecordAt(q);
            if (t < bestT) { bestT = t; best = q; }
        }
        return best;
    }

    float AxisT(double lnLambda)
    {
        return (float)((lnLambda - _lnMin) / (_lnMax - _lnMin));
    }

    static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    // ── Trail colours: real wavelengths on the bar's axis ────────────────────

    void UpdateTrailTexture()
    {
        if (_trail == null) return;
        double k0 = TrailLn(0f), k1 = TrailLn(0.5f);
        if (Math.Abs(k0 - _texLnMin) < 1e-5 && Math.Abs(k1 - _texLnMax) < 1e-5 && Mathf.Approximately(_expand, _texExpand)) return;
        _texExpand = _expand;
        _texLnMin = k0;
        _texLnMax = k1;

        TrailSpectrumColours_NEW.Ensure(ref _trailTex, ref _trailPixels, trailTextureWidth, "TutorialBakedSpectrum_Trail");

        // UV and IR: desaturated (only the visible band is a rainbow) and dimmer than the visible,
        // fading outwards from the visible band's edge to nothing at the ribbon's edge.
        Color grey = new Color(0.62f, 0.62f, 0.66f, 1f);
        Color uv = Color.Lerp(grey, spectrumTrail.uvColor, invisibleSaturation) * invisibleBrightness;
        Color ir = Color.Lerp(grey, spectrumTrail.irColor, invisibleSaturation) * invisibleBrightness;
        uv.a = ir.a = 1f;

        TrailSpectrumColours_NEW.Fill(_trailPixels, t => Math.Exp(TrailLn(t)), uv, ir);

        BuildTrailAxis();
        int w = _trailPixels.Length;
        float lineStart = _segT[1], visStart = _segT[3], visEnd = _segT[4];
        float keepAtLines = invisibleBrightness > 0f ? lineRegionBrightness / invisibleBrightness : 1f;
        for (int x = 0; x < w; x++)
        {
            float t = (x + 0.5f) / w;
            double lambda = Math.Exp(TrailLn(t));
            if (lambda >= 3850.0 && lambda <= 7150.0) continue;   // the visible band and its blends

            float k;
            if (lambda < 3850.0)
            {
                // UV: from the visible edge down to the line region, then out to the edge.
                if (t >= lineStart) k = Mathf.Lerp(keepAtLines, 1f, Mathf.InverseLerp(lineStart, visStart, t));
                else k = keepAtLines * Mathf.SmoothStep(0f, 1f, lineStart > 0f ? t / lineStart : 1f);
            }
            else
            {
                // IR: from the visible edge out to the edge.
                k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(visEnd, 1f, t));
            }

            Color32 p = _trailPixels[x];
            _trailPixels[x] = new Color32((byte)(p.r * k), (byte)(p.g * k), (byte)(p.b * k), (byte)(255f * Mathf.Clamp01(k * 1.5f)));
        }
        _trailTex.SetPixels32(_trailPixels);
        _trailTex.Apply(false);

        if (_block == null) _block = new MaterialPropertyBlock();
        _trail.GetPropertyBlock(_block);
        _block.SetTexture(SpectrumTexId, _trailTex);
        _trail.SetPropertyBlock(_block);
    }

    // ── Debug overlay ────────────────────────────────────────────────────────

    void OnGUI()
    {
        if (!_active || !DebugView_NEW.Overlay) return;

        GUI.Label(DebugOverlayRows_NEW.Row(DebugOverlayRows_NEW.Pad + 1),
                  string.Format("TUT DATA  lookback {0:0.000} Gyr ({1:0.0}% of journey)   z {2:0.0000}   zoom {3:0.00}   " +
                                "atoms {4}   forest {5:0.00}   bar {6:0}–{7:0} Å   boost ×{8:0.0}",
                                _lookback, 100f * (_data.LookbackStartGyr - _lookback) / _data.LookbackStartGyr,
                                _zNow, _zoom, _lines, _revealAll, Math.Exp(_lnMin), Math.Exp(_lnMax), _boost));
    }
}
