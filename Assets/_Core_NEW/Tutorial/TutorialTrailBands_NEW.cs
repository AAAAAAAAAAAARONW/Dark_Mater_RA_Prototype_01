using UnityEngine;

/// <summary>
/// What the photon trail shows of its own spectrum, over Phase 3.
///
/// The trail's WIDTH is a spectrum: PhotonTrailRainbow draws UV along one edge, the
/// visible colours across the middle, IR along the other edge, and samples the
/// absorption buffer at the same wavelength coordinate. This component drives the
/// trail's material through a MaterialPropertyBlock to tell that story a step at a time:
///
///   D1  UnfoldUVIR   The ribbon starts cropped to the visible band and widens to show
///                    the UV and IR edges — the light carries more than the eye sees.
///   D2  FlashVisible The visible band alone brightens a few times: this is the part
///                    human eyes can see.
///   D3  (bar's)      UV, visible and IR light one after another, in step with the bar's
///                    bands — TutorialSpectrumBands_NEW.HighlightBands keeps the clock.
///   D5  FlashLines   The absorption line blinks as it appears.
///   D6  Redden       UV glow falls and IR glow rises as the spectrum redshifts.
///   D9  FoldUVIR     Back to the visible band only.
///
/// CROPPING RATHER THAN HIDING. The shader maps width to wavelength through
/// _SpectrumScale and _SpectrumOffset, so the ribbon can be made to span only the
/// visible range and then opened out to the full range. The UV and IR really do unfold
/// out of the edges rather than fading in on top. Absorption lines use the same
/// coordinate, so they stay on the right wavelengths throughout.
///
/// ONE WAVELENGTH, DRAWN TWICE, AT TWO SCALES. A hydrogen atom takes one wavelength out
/// of the light. On the spectrum bar that is a dip in the curve; on the ribbon it is a
/// dark stripe across the width, at the same place on the same axis, sliding red with
/// the same drift. Nothing joins them and nothing needs to — they are one fact shown in
/// two forms, and the job here is only to make sure they agree: mirrorAcross puts the
/// ribbon's UV and IR on the same sides as the bar's, and lineSpread makes the stripe
/// thick enough to see on a ribbon that is a fifth of the bar's width on screen.
///
/// THE COLOUR BANDS NEVER MOVE DURING REDSHIFT, deliberately. They are the wavelength
/// scale — 500 nm is green whatever the light has been through. What redshift moves is
/// the light's content, and the absorption lines already slide redward through
/// AbsorptionField_NEW. The "redder" read comes from the balance of UV and IR glow.
///
/// A property block, not the material. The trail's material is a copied asset and the
/// absorption field already instances it; writing through a block changes nothing on
/// disk and nothing another component set. Band edges are read from PhotonSpectrumTrail,
/// which paints them, so the highlight and the crop cannot drift away from the colours.
///
/// Ramps run on the world clock, so a pause holds them.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(TrailRenderer))]
[HierarchyBadge_NEW("TRAIL BANDS", "#7E3B86")]
public class TutorialTrailBands_NEW : MonoBehaviour
{
    [Header("Wiring")]
    [Tooltip("Leave empty to use the one on this object. Its uvBandWidth and irBandWidth " +
             "are the band edges everything here uses.")]
    [SerializeField] PhotonSpectrumTrail spectrumTrail;

    [Header("Which way round the spectrum runs")]
    [Tooltip("Mirror the ribbon's wavelength axis, so UV and IR swap sides on screen.\n\n" +
             "WHY THIS IS A CHECKBOX AND NOT A CONSTANT. The absorption line is drawn " +
             "twice — as a dip in the bar's curve and as a dark stripe across the " +
             "ribbon — and the two only read as one wavelength if they run the same way " +
             "left to right. The bar is fixed: UV on the left, IR on the right. The " +
             "ribbon is not: it is a TrailRenderer facing the camera, so which edge Unity " +
             "calls uv.y = 0 comes out of a cross product between the direction of travel " +
             "and the direction to the camera, and which of those lands on screen-left " +
             "cannot be worked out from the source — it has to be looked at.\n\n" +
             "So: run it, watch the stripe appear, and if it is on the opposite side of " +
             "the ribbon's centre from the dip in the bar, tick this. Same reasoning as " +
             "flipAcross on TutorialLineIndicator_NEW, and the two want the same answer.")]
    [SerializeField] bool mirrorAcross = false;

    [Tooltip("Set mirrorAcross by itself, from the ribbon Unity actually draws (the journey's " +
             "AbsorberHighlight_NEW does the same): UV on screen-left like the bar, so a line " +
             "drifts left to right on both. Which way that is, is read as seen from a CHASE view — a " +
             "hidden camera behind and above the light, along its travel — never from the player's " +
             "view: just after emission the player watches the light cross the screen side-on, where " +
             "the ribbon's colours run top to bottom and left or right flipped with every small move " +
             "of the mouse (Editor.log, 26 Oct). The ribbon is mirrored only when the view has " +
             "clearly turned round to face back along the light (orientBackEnter), and back once it " +
             "is clearly not (orientBackExit). Off: mirrorAcross is left exactly as ticked.")]
    [SerializeField] bool autoOrient = true;

    [Tooltip("Also mirror the spectrum while the view faces back along the light (orientBackEnter / " +
             "orientBackExit), to keep UV on screen-left even then. Off (1 Dec): that mirror snapped in " +
             "one frame mid-turn and read as the trail flipping. Off, the side is decided from the chase " +
             "view only, as the journey's AbsorberHighlight_NEW does, and looking back simply shows the " +
             "ribbon from the other side.")]
    [SerializeField] bool flipWhenFacingBack = false;

    [Tooltip("The camera the ribbon is judged against. Leave empty for the main camera.")]
    [SerializeField] Camera viewCamera;

    [Tooltip("Seconds between reads of the ribbon from the chase view.")]
    [Min(0.1f)]
    [SerializeField] float orientReadSeconds = 0.5f;

    [Tooltip("Facing back: the view's dot with the light's travel below minus this (0.5 = more " +
             "than 120° from it). Side-on views (about 0) never count.")]
    [Range(0.1f, 1f)]
    [SerializeField] float orientBackEnter = 0.5f;

    [Tooltip("No longer facing back once the dot rises above minus this (0.25 = less than ~105°).")]
    [Range(0f, 0.9f)]
    [SerializeField] float orientBackExit = 0.25f;

    [Tooltip("Where the chase view sits: this far behind the light and this high above it.")]
    [SerializeField] Vector2 chaseOffset = new Vector2(6f, 2f);


    [Tooltip("Metres behind the light where the ribbon is read: a little way back, where it " +
             "is already full width.")]
    [SerializeField] float orientBehindLight = 1.5f;

    [Header("Unfold / fold UV and IR")]
    [Tooltip("Show UV and IR the whole way through, tutorial and journey alike: the ribbon starts " +
             "open and D1's unfold and D9's fold do nothing. The light always carries them; the " +
             "spectrum bar always plots them. Off: the old crop-to-visible story.")]
    [SerializeField] bool alwaysUnfolded = true;

    [Tooltip("Seconds for the ribbon to widen from the visible band to the full spectrum, " +
             "or back.")]
    [SerializeField] float unfoldSeconds = 2.5f;

    [SerializeField] AnimationCurve unfoldShape = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("White, then split into colours (D1)")]
    [Tooltip("Start each run with the light one white beam, as the eye sees it, and split it into its " +
             "spectrum as D1's line starts (\"Your light is made of many colors...\") - UnfoldUVIR, which D1 " +
             "calls on entering. Off: the spectrum shows from the start, as before.")]
    [SerializeField] bool startWhite = true;

    [Tooltip("Seconds for the colours to open out of the middle of the white beam to its edges.")]
    [Min(0.1f)]
    [SerializeField] float splitSeconds = 3f;

    [SerializeField] AnimationCurve splitShape = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Visible band flash")]
    [Tooltip("How many times the visible band brightens.")]
    [Min(1)]
    [SerializeField] int flashCount = 3;

    [Tooltip("Seconds for all of the flashes together.")]
    [SerializeField] float flashSeconds = 2.4f;

    [Tooltip("Extra brightness at the top of each flash. 1 doubles the band's colour.")]
    [SerializeField] float flashPeak = 1.4f;

    [Header("Band highlight (with the bar, D3)")]
    [Tooltip("The bar's bands, whose HighlightBands run the ribbon follows. Found if empty.")]
    [SerializeField] TutorialSpectrumBands_NEW spectrumBands;

    [Tooltip("Extra glow at the top of a band's highlight. 1 doubles UV's or IR's glow; the " +
             "visible band uses the same value as its D2 flash.")]
    [Range(0f, 4f)]
    [SerializeField] float highlightPeak = 1.5f;

    [Header("Absorption line")]
    [Tooltip("How wide the dark line is painted across the RIBBON, as a fraction of the " +
             "spectrum. 0 leaves it exactly as wide as it is in the shared buffer.\n\n" +
             "The line is cut once, at one wavelength, and drawn in two places at very " +
             "different scales. The spectrum bar is 720 pixels wide, so the authored " +
             "0.009 of the spectrum comes out about six pixels: a clear notch. The " +
             "ribbon is around 150 pixels wide on screen at the light, so the same 0.009 " +
             "is a single pixel — present, correct, and invisible, which is the one thing " +
             "D5 cannot afford.\n\n" +
             "This widens it on the ribbon only. It does not move it, does not touch the " +
             "buffer and does not touch the bar, so the two marks stay at the same " +
             "wavelength and drift together — one of them is simply drawn thick enough " +
             "to be seen at the size it is drawn.\n\n" +
             "The line is drawn about 0.009 plus twice this wide — the buffer's own width " +
             "is in there, so halving this does not halve the line. At 0.013 it comes out " +
             "about 0.035 of the spectrum, or roughly five pixels on the ribbon at the " +
             "size it is drawn at the light.\n\n" +
             "Raise it until the stripe reads from standing distance; drop it if the " +
             "ribbon starts looking banded rather than marked, or if D8's second line " +
             "runs into the first.")]
    [Range(0f, 0.06f)]
    [SerializeField] float lineSpread = 0.002f;

    [Tooltip("0 draws the line with the buffer's soft falloff; 1 cuts it as one solid black " +
             "band with a clean edge.\n\n" +
             "1, because an absorption on the light has to read as ONE thick black line. The " +
             "soft falloff that makes the bar's dip a curve made the ribbon's line a smudge " +
             "that faded into the colours either side of it.")]
    [Range(0f, 1f)]
    [SerializeField] float lineHardness = 1f;

    [Header("Absorption line outline")]
    [Tooltip("A bright rim round the line an atom has JUST cut, for the length of its blink " +
             "(BlinkLines) and on that line only — the moment of absorption, not a style for " +
             "every line. Width is in spectrum units, like lineSpread, and scaled by the crop " +
             "the same way. 0 = no outline.")]
    [Range(0f, 0.03f)]
    [SerializeField] float outlineWidth = 0.006f;

    [Tooltip("Brightness at the peak of the blink. It rises and falls with the blink and is " +
             "off the rest of the time.")]
    [Range(0f, 6f)]
    [SerializeField] float outlineStrength = 3f;

    [Tooltip("Cream, the colour of the arrows that follow a line on the bar and the trail.")]
    [SerializeField] Color outlineColor = new Color(1f, 0.91f, 0.63f, 1f);

    [Tooltip("How far either side of the new line, in spectrum units, the outline may show. " +
             "Small, so neighbouring lines stay plain.")]
    [Range(0.001f, 0.1f)]
    [SerializeField] float outlineRange = 0.015f;

    [Tooltip("Where the newest line is. Leave empty to find it.")]
    [SerializeField] TutorialSpectrum_NEW spectrum;

    [Tooltip("How BLACK the absorbed line is, 0 to 1.\n\n" +
             "The ribbon is additive, so on its own an absorbed wavelength just stops " +
             "adding light and the line shows whatever is behind the trail — the quasar, " +
             "the stars — reading as a hole rather than as black. At 1 the shader paints " +
             "the line black over the background first, so the colour that was taken out " +
             "of the light reads as a black line.")]
    [Range(0f, 1f)]
    [SerializeField] float lineBlack = 1f;

    [Header("Absorption line blink")]
    [Min(1)]
    [SerializeField] int lineBlinkCount = 3;

    [SerializeField] float lineBlinkSeconds = 1.8f;

    [Tooltip("Line strength at the bottom of each blink, as a fraction of normal.")]
    [Range(0f, 1f)]
    [SerializeField] float lineBlinkLow = 0f;

    [Header("Redden during redshift")]
    [Tooltip("Seconds to reach the reddened balance once Redden is called.")]
    [SerializeField] float reddenSeconds = 8f;

    [Tooltip("UV glow at full redshift, as a fraction of the material's value.")]
    [SerializeField] float uvGlowWhenRed = 0.25f;

    [Tooltip("IR glow at full redshift, as a multiple of the material's value.")]
    [SerializeField] float irGlowWhenRed = 1.8f;

    TrailRenderer _trail;
    MaterialPropertyBlock _block;

    float _baseUVGlow = 1.8f;
    float _baseIRGlow = 1.2f;
    float _baseLineStrength = 1f;

    float _split = 1f;      // 0 white, 1 split into the spectrum
    float _splitTarget = 1f;
    float _unfold;          // 0 visible only, 1 full spectrum
    float _unfoldTarget;
    float _redden;          // 0 none, 1 fully reddened
    float _reddenTarget;
    float _flashElapsed = -1f;
    float _blinkElapsed = -1f;

    static readonly int SpectrumOpenId = Shader.PropertyToID("_SpectrumOpen");
    static readonly int SpectrumOffsetId = Shader.PropertyToID("_SpectrumOffset");
    static readonly int SpectrumScaleId = Shader.PropertyToID("_SpectrumScale");
    static readonly int UVGlowId = Shader.PropertyToID("_UVGlowStrength");
    static readonly int IRGlowId = Shader.PropertyToID("_IRGlowStrength");
    static readonly int VisibleStartId = Shader.PropertyToID("_VisibleBandStart");
    static readonly int VisibleEndId = Shader.PropertyToID("_VisibleBandEnd");
    static readonly int VisibleHighlightId = Shader.PropertyToID("_VisibleHighlight");
    static readonly int LineStrengthId = Shader.PropertyToID("_AbsorptionLineStrength");
    static readonly int LineSpreadId = Shader.PropertyToID("_AbsorptionLineSpread");
    static readonly int LineHardnessId = Shader.PropertyToID("_AbsorptionLineHardness");
    static readonly int LineBlackId = Shader.PropertyToID("_AbsorptionBlack");
    static readonly int OutlineWidthId = Shader.PropertyToID("_AbsorptionOutlineWidth");
    static readonly int OutlineStrengthId = Shader.PropertyToID("_AbsorptionOutlineStrength");
    static readonly int OutlineColorId = Shader.PropertyToID("_AbsorptionOutlineColor");
    static readonly int OutlineCenterId = Shader.PropertyToID("_AbsorptionOutlineCenter");
    static readonly int OutlineRangeId = Shader.PropertyToID("_AbsorptionOutlineRange");

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>Where the visible band starts on the 0 (UV) to 1 (IR) axis.</summary>
    public float VisibleStart
    {
        get { return spectrumTrail != null ? Mathf.Clamp01(spectrumTrail.uvBandWidth) : 0.15f; }
    }

    /// <summary>Where the visible band ends on the same axis.</summary>
    public float VisibleEnd
    {
        get { return spectrumTrail != null ? Mathf.Clamp01(1f - spectrumTrail.irBandWidth) : 0.85f; }
    }

    /// <summary>
    /// Where a wavelength sits across the ribbon's width right now: the trail's uv.y,
    /// 0 on one edge and 1 on the other.
    ///
    /// Inverts the shader's specT = ((1 − uv.y) + offset) · scale using the crop this
    /// component applied last, so it stays right while the UV and IR edges unfold.
    /// </summary>
    public float WidthFraction(float wavelength)
    {
        float u = (wavelength - _shownLow) / Mathf.Max(0.001f, _shownSpan);

        // Unmirrored the shader reads specT off (1 - uv.y), so the inverse flips; mirrored
        // it reads it off uv.y directly and the inverse does not. Kept here rather than at
        // the caller so the arrow and the stripe cannot end up on different edges.
        return mirrorAcross ? u : 1f - u;
    }

    float _shownLow;
    float _shownSpan = 1f;

    public void UnfoldUVIR() { _unfoldTarget = 1f; _splitTarget = 1f; }

    public void FoldUVIR() { if (!alwaysUnfolded) _unfoldTarget = 0f; }

    public void FlashVisible() { _flashElapsed = 0f; }

    public void BlinkLines() { _blinkElapsed = 0f; }

    public void Redden() { _reddenTarget = 1f; }

    /// <summary>Visible band only, no redshift, nothing flashing. Before D1, and after attract.</summary>
    public void ResetForAttract()
    {
        _unfold = _unfoldTarget = alwaysUnfolded ? 1f : 0f;
        _redden = _reddenTarget = 0f;
        _split = _splitTarget = startWhite ? 0f : 1f;
        _flashElapsed = -1f;
        _blinkElapsed = -1f;
        _facingBack = false;
        _hasLastHead = _hasTravel = false;

        Apply();
    }

    // ── Lifecycle ────────────────────────────────────────────────────────────

    void Awake()
    {
        _trail = GetComponent<TrailRenderer>();
        _block = new MaterialPropertyBlock();

        if (spectrumTrail == null) spectrumTrail = GetComponent<PhotonSpectrumTrail>();
        if (spectrum == null) spectrum = FindObjectOfType<TutorialSpectrum_NEW>();
        if (spectrumBands == null)
        {
            // The bar starts hidden, which FindObjectOfType would skip.
            foreach (TutorialSpectrumBands_NEW b in Resources.FindObjectsOfTypeAll<TutorialSpectrumBands_NEW>())
                if (b.gameObject.scene == gameObject.scene) { spectrumBands = b; break; }
        }

        // The material's own values are what "full" means. Read from the shared asset,
        // before anything has instanced it.
        Material m = _trail.sharedMaterial;
        if (m != null)
        {
            if (m.HasProperty(UVGlowId)) _baseUVGlow = m.GetFloat(UVGlowId);
            if (m.HasProperty(IRGlowId)) _baseIRGlow = m.GetFloat(IRGlowId);
            if (m.HasProperty(LineStrengthId)) _baseLineStrength = m.GetFloat(LineStrengthId);
        }

        ResetForAttract();
    }

    void Update()
    {
        float dt = TutorialClock_NEW.DeltaTime;

        _unfold = Mathf.MoveTowards(_unfold, _unfoldTarget, unfoldSeconds > 0f ? dt / unfoldSeconds : 1f);
        _redden = Mathf.MoveTowards(_redden, _reddenTarget, reddenSeconds > 0f ? dt / reddenSeconds : 1f);
        // A debug jump past D1 skips its UnfoldUVIR: once the bar is up the light is split anyway.
        if (spectrum != null && spectrum.IsVisible) _splitTarget = 1f;
        _split = Mathf.MoveTowards(_split, _splitTarget, dt / splitSeconds);

        if (_flashElapsed >= 0f)
        {
            _flashElapsed += dt;
            if (_flashElapsed > flashSeconds) _flashElapsed = -1f;
        }

        if (_blinkElapsed >= 0f)
        {
            _blinkElapsed += dt;
            if (_blinkElapsed > lineBlinkSeconds) _blinkElapsed = -1f;
        }

        if (autoOrient) Orient();

        Apply();
    }

    float _nextOrient;
    Mesh _ribbonMesh;
    bool _forwardMirror;     // as read facing forward
    Vector3 _lastHead, _travel;
    bool _hasLastHead, _hasTravel;
    bool _facingBack;
    bool _hasForwardRead;

    /// <summary>Whether the ribbon is currently drawn mirrored (UV on the uv.y = 0 edge).</summary>
    public bool MirrorAcross { get { return mirrorAcross; } }

    /// <summary>
    /// Keep UV on screen-left. Facing forward, the ribbon is read from the mesh (ReadForward);
    /// facing back it is that read, mirrored — which way it faces is the only thing looked at
    /// every frame, with a dead band round side-on.
    /// </summary>
    void Orient()
    {
        if (_trail == null || _trail.positionCount < 8) return;

        Camera cam = viewCamera != null ? viewCamera : Camera.main;
        if (cam == null) return;

        // Which way the light is going: from how it actually moved, not from the trail's points.
        // GetPosition(positionCount - 4) was the trail's OLD end — still off to the side, by the
        // black hole it left — so "travel" came out sideways, and turning the view a little left
        // or right counted as turning round: the ribbon mirrored back and forth (Editor.log,
        // 26 Oct: travel (0.98, 0.21, 0) with the view on +z).
        Vector3 head = _trail.transform.position;
        if (_hasLastHead)
        {
            Vector3 step = head - _lastHead;
            if (step.sqrMagnitude > 1e-8f)
                _travel = _hasTravel ? Vector3.Slerp(_travel, step.normalized, 0.2f).normalized : step.normalized;
            _hasTravel |= step.sqrMagnitude > 1e-8f;
        }
        _lastHead = head;
        _hasLastHead = true;
        if (!_hasTravel) return;

        Vector3 back = -_travel;
        float facing = Vector3.Dot(cam.transform.forward, -back.normalized);

        if (!_facingBack && facing < -orientBackEnter) _facingBack = true;
        else if (_facingBack && facing > -orientBackExit) _facingBack = false;

        if (Time.unscaledTime >= _nextOrient)
        {
            _nextOrient = Time.unscaledTime + orientReadSeconds;
            ReadForward(head, back);
        }

        if (!_hasForwardRead) return;   // nothing read yet: leave it as it is
        mirrorAcross = flipWhenFacingBack && _facingBack ? !_forwardMirror : _forwardMirror;
    }

    Camera _chase;

    /// <summary>
    /// Read from the mesh which way the ribbon lies, as the chase view sees it. Unmirrored,
    /// specT = 1 − uv.y, so UV is the uv.y = 1 edge (e1) and IR the uv.y = 0 edge (e0); e0 left of
    /// e1 means UV is on the right, and the ribbon has to be mirrored. The ribbon faces whichever
    /// camera it is baked for; behind-and-above and in-front-and-above put the same edge on the
    /// same side of the line, which is why facing back is that read, mirrored.
    /// </summary>
    void ReadForward(Vector3 head, Vector3 back)
    {
        if (_chase == null)
        {
            GameObject go = new GameObject("TutorialTrailBands_ChaseView") { hideFlags = HideFlags.HideAndDontSave };
            _chase = go.AddComponent<Camera>();
            _chase.enabled = false;   // never renders; only its pose and projection are used
        }
        Camera main = viewCamera != null ? viewCamera : Camera.main;
        if (main != null) _chase.fieldOfView = main.fieldOfView;

        Vector3 up = Mathf.Abs(Vector3.Dot(back.normalized, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
        _chase.transform.position = head + back.normalized * chaseOffset.x + up * chaseOffset.y;
        _chase.transform.rotation = Quaternion.LookRotation(head - _chase.transform.position, up);
        Camera cam = _chase;

        Vector3 target = head + back.normalized * orientBehindLight;

        if (_ribbonMesh == null) _ribbonMesh = new Mesh { name = "TutorialTrailBands_Bake" };

        Vector3 e0, e1;
        if (!TrailRibbon_NEW.Edges(_trail, cam, _ribbonMesh, target, out e0, out e1)) return;

        Vector3 s0 = cam.WorldToScreenPoint(e0), s1 = cam.WorldToScreenPoint(e1);
        if (s0.z <= 0f || s1.z <= 0f) return;

        float dx = s0.x - s1.x;
        if (Mathf.Abs(dx) < 3f) return;   // edge-on to the screen: no clear left or right

        _forwardMirror = dx < 0f;
        _hasForwardRead = true;
    }

    void OnDestroy()
    {
        if (_chase != null) Destroy(_chase.gameObject);
        if (_ribbonMesh != null) Destroy(_ribbonMesh);
    }

    void Apply()
    {
        if (_trail == null) return;

        float visStart = VisibleStart;
        float visEnd = VisibleEnd;

        // Crop: at 0 the width spans only [visStart, visEnd]; at 1 the whole [0, 1].
        // specT = frac(((1 - uv.y) + offset) * scale), so the lowest wavelength shown is
        // offset * scale and the span is scale.
        float open = unfoldShape != null ? unfoldShape.Evaluate(_unfold) : _unfold;
        float lo = Mathf.Lerp(visStart, 0f, open);
        float hi = Mathf.Lerp(visEnd, 1f, open);
        float scale = Mathf.Max(0.001f, hi - lo);

        _shownLow = lo;
        _shownSpan = scale;

        float hUV = spectrumBands != null ? spectrumBands.HighlightOf(0) : 0f;
        float hVis = spectrumBands != null ? spectrumBands.HighlightOf(1) : 0f;
        float hIR = spectrumBands != null ? spectrumBands.HighlightOf(2) : 0f;

        float uvGlow = _baseUVGlow * open * Mathf.Lerp(1f, uvGlowWhenRed, _redden) * (1f + highlightPeak * hUV);
        float irGlow = _baseIRGlow * open * Mathf.Lerp(1f, irGlowWhenRed, _redden) * (1f + highlightPeak * hIR);

        _trail.GetPropertyBlock(_block);

        // The shader computes specT = frac(((1 - uv.y) + offset) * scale), so the lowest
        // wavelength shown is offset * scale and the span is scale.
        //
        // Mirroring is a negative scale: at uv.y = 1 that gives (0 + offset) * -span = hi
        // and at uv.y = 0 it gives (1 + offset) * -span = hi - span = lo, which is the
        // same window traversed the other way. frac of a negative is still its positive
        // fractional part, and both ends already sit inside 0 to 1, so nothing wraps.
        float signedScale = mirrorAcross ? -scale : scale;
        float offset = mirrorAcross ? -hi / scale : lo / scale;

        _block.SetFloat(SpectrumOpenId, splitShape != null ? splitShape.Evaluate(_split) : _split);
        _block.SetFloat(SpectrumScaleId, signedScale);
        _block.SetFloat(SpectrumOffsetId, offset);
        _block.SetFloat(UVGlowId, uvGlow);
        _block.SetFloat(IRGlowId, irGlow);
        _block.SetFloat(VisibleStartId, visStart);
        _block.SetFloat(VisibleEndId, visEnd);
        _block.SetFloat(VisibleHighlightId, Mathf.Max(Pulse(_flashElapsed, flashSeconds, flashCount), hVis) * flashPeak);
        _block.SetFloat(LineStrengthId,
                        _baseLineStrength * Mathf.Lerp(1f, lineBlinkLow,
                                                       Pulse(_blinkElapsed, lineBlinkSeconds, lineBlinkCount)));

        // Scaled by the crop, so the stripe keeps its width on screen. Cropping to the
        // visible band puts a fifth of the spectrum across the same ribbon, which magnifies
        // everything on it — a spread left at its full value would fold away five times
        // too wide at D9.
        _block.SetFloat(LineSpreadId, lineSpread * scale);
        _block.SetFloat(LineHardnessId, lineHardness);
        _block.SetFloat(LineBlackId, lineBlack);
        _block.SetFloat(OutlineWidthId, outlineWidth * scale);
        // Only while the new line blinks, and only on it.
        bool onLine = spectrum != null && spectrum.HasTrackedLine;
        _block.SetFloat(OutlineStrengthId,
                        onLine ? outlineStrength * Pulse(_blinkElapsed, lineBlinkSeconds, lineBlinkCount) : 0f);
        _block.SetFloat(OutlineCenterId, onLine ? spectrum.TrackedLineTrailPosition : 0.5f);
        _block.SetFloat(OutlineRangeId, outlineRange);
        _block.SetColor(OutlineColorId, outlineColor);

        _trail.SetPropertyBlock(_block);
    }

    /// <summary>
    /// 0 to 1 and back, count times over seconds. Starts and ends at 0, so a flash never
    /// snaps on or off.
    /// </summary>
    static float Pulse(float elapsed, float seconds, int count)
    {
        if (elapsed < 0f || seconds <= 0f) return 0f;

        float t = Mathf.Clamp01(elapsed / seconds);
        return 0.5f - 0.5f * Mathf.Cos(t * count * Mathf.PI * 2f);
    }
}
