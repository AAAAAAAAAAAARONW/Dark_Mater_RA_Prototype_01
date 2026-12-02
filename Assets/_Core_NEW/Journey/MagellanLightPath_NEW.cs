using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Starlight going through the Magellan 6.5 m telescope the way it really does: down through
/// the open enclosure onto the primary, up to the secondary, down onto the tertiary at the
/// middle of the tube, and out along the elevation axis to the focus, where the instrument is.
///
/// THE OPTICS. The light comes in as a plane wave, a ring of rays spread over the primary
/// (between innerRadius and outerRadius of it). Each hits the primary's paraboloid
/// (focalLength, f/1.25) and heads for its focus; the secondary, short of that focus, sends it
/// on towards the f/11 focus; the tertiary at 45 degrees folds that out along the axis. So the
/// rays converge as they really do: a wide cone up to the secondary, a narrow one down to the
/// tertiary, and all to one point at the focus. Where the folded leg passes the tertiary the
/// rays are taken across its plane at the axis's height, which is near enough at this size.
///
/// ONE BUNDLE (22 Nov, look Beam, the default). The light comes in as one bundle the width of
/// the primary, not as rays: a soft column down onto the mirror, which turns it into a cone
/// narrowing up to the secondary; that sends a narrower cone down to the tertiary, and the
/// tertiary a last one out to the focus. Mirrors only reflect, they do not split the light: it
/// stays one bundle, only narrowing, all the way in. Drawn as those cones' surfaces
/// (Resources/MagellanBeam_NEW), lit over beamTail metres that run along them at speed, so the
/// light is seen to run through once and be gone into the focus. Look Rays draws the separate
/// rays instead, as before.
///
/// The numbers are in the tube's own space (its pivot on the elevation axis, +Y along the
/// optical axis), measured from LCO's model and set by Tools > Journey NEW > Magellan > Build
/// Telescope from STL. The rays are children of the tube, so they tilt with it.
///
/// THE COLOUR. Mirrors bend every colour alike, so through them the light is white. It is the
/// instrument - a spectrograph - that spreads it into its colours: once the light is at the
/// focus a fan of colours opens from it inside the instrument, violet to red, fanRays of them
/// over fanSpread degrees. That fan is where the spectrum on the screen comes from.
///
/// THE MIRRORS. Each lights up as the light reaches it (its mirror submesh's emission, by a
/// property block on that material slot alone), and the instrument when the light gets there;
/// then onReachedInstrument is called — the moment for the spectrum.
///
/// Play() starts it; Stop() clears it. playOnEnable and loop are for looking at it on its own.
/// </summary>
[DisallowMultipleComponent]
[HierarchyBadge_NEW("LIGHT PATH", "#F2C14E")]
public class MagellanLightPath_NEW : MonoBehaviour
{
    [Header("Telescope (set by the builder)")]
    [Tooltip("The tube: its pivot on the elevation axis, +Y the optical axis. The rays are made under it.")]
    [SerializeField] Transform tube;
    [SerializeField] Renderer primaryMirror;
    [SerializeField] Renderer secondaryMirror;
    [SerializeField] Renderer tertiaryMirror;
    [Tooltip("The material slot that is the mirror's face on each mirror's renderer.")]
    [SerializeField] int mirrorSlot = 1;
    [Tooltip("The colour property the mirrors and the instrument light up by: _EmissionColor for Standard, " +
             "_Emission for SummitSet_NEW (EarthSummit_NEW sets it).")]
    [SerializeField] string emissionProperty = "_EmissionColor";
    [Tooltip("Lit up when the light reaches the focus. Empty = none.")]
    [SerializeField] Renderer instrument;

    [Header("Optics, metres in the tube's space (set by the builder)")]
    [SerializeField] float primaryVertexY = -0.775f;
    [SerializeField] float focalLength = 8.125f;
    [SerializeField] float primaryRadius = 3.25f;
    [SerializeField] float secondaryVertexY = 6.1f;
    [Tooltip("From the secondary to the final focus, along the light: f/11 over f/1.25 times the secondary's distance short of the prime focus.")]
    [SerializeField] float secondaryToFocus = 11f;
    [SerializeField] Vector3 tertiaryCentre = Vector3.zero;
    [SerializeField] Vector3 focus = new Vector3(0f, 0f, 4.9f);

    public enum Look { Beam, Rays }

    [Header("Light")]
    [Tooltip("Beam: one bundle of light, narrowing as the mirrors bring it in. Rays: separate rays.")]
    [SerializeField] Look look = Look.Beam;
    [Tooltip("Beam: how much of the light's way is lit at once, metres.")]
    [Min(1f)] [SerializeField] float beamTail = 14f;
    [Tooltip("Beam: how soft its front is, metres.")]
    [Min(0.05f)] [SerializeField] float beamSoft = 1.5f;
    [Tooltip("Beam: brighter where it is seen edge-on, so it reads as a volume.")]
    [Range(0f, 3f)] [SerializeField] float beamRim = 1.2f;
    [Tooltip("Beam: its brightness, times Colour.")]
    [Min(0f)] [SerializeField] float beamBrightness = 0.3f;
    [Tooltip("Beam: its width onto the primary, a fraction of the mirror's.")]
    [Range(0.3f, 1f)] [SerializeField] float beamRadius = 0.95f;
    [Tooltip("How many rays.")]
    [Range(3, 64)] [SerializeField] int rays = 12;
    [Tooltip("Where on the primary they land, as fractions of its radius: alternate rays on the inner and outer ring.")]
    [Range(0.15f, 1f)] [SerializeField] float innerRadius = 0.45f;
    [Range(0.15f, 1f)] [SerializeField] float outerRadius = 0.9f;
    [Tooltip("How far above the primary's rim the rays start, metres.")]
    [Min(1f)] [SerializeField] float startAbove = 20f;
    [Tooltip("Metres a second the light goes. The whole path is about 40 m.")]
    [Min(0.5f)] [SerializeField] float speed = 7f;
    [Tooltip("How long a ray's tail is, metres.")]
    [Min(0.1f)] [SerializeField] float tail = 4f;
    [Tooltip("Once at the focus: the colours in the instrument hold this many seconds, then fade.")]
    [Min(0f)] [SerializeField] float hold = 2.5f;
    [Tooltip("Once at the focus, draw every ray's whole path at once, a picture of the optics. Off (22 Nov): " +
             "the light runs in, its tail following it into the focus, and is gone.")]
    [SerializeField] bool holdWhole = false;
    [Tooltip("Metres, at the telescope's own size: it grows and shrinks with the tube.")]
    [Min(0.01f)] [SerializeField] float width = 0.03f;
    [Tooltip("White: mirrors bend every colour alike. A touch blue, starlight's.")]
    [ColorUsage(false, true)] [SerializeField] Color colour = new Color(1.05f, 1.1f, 1.25f, 1f);
    [Tooltip("Drawn behind the telescope's parts at this brightness, so the path through the tower reads.")]
    [Range(0f, 1f)] [SerializeField] float occluded = 0.3f;

    [Header("The spectrum, in the instrument")]
    [Tooltip("Spread the light into its colours at the focus.")]
    [SerializeField] bool disperse = true;
    [Range(3, 64)] [SerializeField] int fanRays = 28;
    [Tooltip("Degrees from violet to red.")]
    [Range(2f, 90f)] [SerializeField] float fanSpread = 26f;
    [Tooltip("How far the colours run on from the focus, metres.")]
    [Min(0.1f)] [SerializeField] float fanLength = 1.8f;
    [Tooltip("Seconds the fan takes to open.")]
    [Min(0.05f)] [SerializeField] float fanOpen = 0.7f;
    [Tooltip("How bright the colours are.")]
    [Min(0f)] [SerializeField] float fanBrightness = 2.2f;
    [Tooltip("Seen through the instrument's walls at this brightness: the fan is inside it.")]
    [Range(0f, 1f)] [SerializeField] float fanThroughWalls = 0.85f;

    [Header("Mirrors lighting up")]
    [ColorUsage(false, true)] [SerializeField] Color mirrorFlash = new Color(0.9f, 0.8f, 0.6f, 1f);
    [ColorUsage(false, true)] [SerializeField] Color instrumentGlow = new Color(0.35f, 0.36f, 0.42f, 1f);
    [Tooltip("Seconds a flash takes to die down to a third.")]
    [Min(0.05f)] [SerializeField] float flashDecay = 0.8f;

    [Header("Testing")]
    [SerializeField] bool playOnEnable = false;
    [SerializeField] bool loop = false;

    [Space]
    public UnityEvent onReachedInstrument = new UnityEvent();

    /// <summary>True from Play() until the light has faded out.</summary>
    public bool Playing => _playing;

    /// <summary>The light has reached the instrument (since the last Play).</summary>
    public bool Reached => _reached[3];

    /// <summary>0 primary, 1 secondary, 2 tertiary, 3 instrument: has the light got there yet (since the last Play).</summary>
    public bool HasReached(int k) => k >= 0 && k < 4 && _reached[k];

    /// <summary>
    /// The middle of each part on the light's way, world space: 0 the primary's vertex, 1 the
    /// secondary's, 2 the tertiary's centre, 3 the focus (the instrument).
    /// </summary>
    public Vector3 OpticsPoint(int k)
    {
        Transform t = tube != null ? tube : transform;
        switch (k)
        {
            case 0: return t.TransformPoint(new Vector3(0f, primaryVertexY, 0f));
            case 1: return t.TransformPoint(new Vector3(0f, secondaryVertexY, 0f));
            case 2: return t.TransformPoint(tertiaryCentre);
            default: return t.TransformPoint(focus);
        }
    }

    /// <summary>
    /// (2 Dec) Where the head of the light is now, world, how wide the bundle is there (world), and
    /// how strong (1 while it runs, fading once held): for lighting the telescope by it. False when
    /// it is not running, or not drawn as one bundle (look Beam).
    /// </summary>
    public bool HeadLight(out Vector3 world, out float radius, out float strength)
    {
        world = Vector3.zero; radius = 0f; strength = 0f;
        if (!_playing || _beam == null || _beamAt == null || _beamPts == null) return false;
        float head = Mathf.Clamp(_clock * speed, _beamAt[0], _beamAt[4]);
        int k = 0;
        while (k < 3 && head > _beamAt[k + 1]) k++;
        float u = Mathf.InverseLerp(_beamAt[k], _beamAt[k + 1], head);
        Transform t = tube != null ? tube : transform;
        world = t.TransformPoint(Vector3.Lerp(_beamPts[k], _beamPts[k + 1], u));
        radius = Mathf.Lerp(_beamR[k], _beamR[k + 1], u) * t.lossyScale.x;
        strength = _fade;
        return true;
    }

    /// <summary>The primary's radius, metres.</summary>
    public float PrimaryRadius => primaryRadius;

    /// <summary>The mirrors' renderers: 0 primary, 1 secondary, 2 tertiary.</summary>
    public Renderer Mirror(int k) => k == 0 ? primaryMirror : k == 1 ? secondaryMirror : k == 2 ? tertiaryMirror : null;

    /// <summary>The tube: the rays are drawn in its space.</summary>
    public Transform Tube => tube;

    /// <summary>The primary's rim, metres up the tube's axis from its pivot.</summary>
    public float RimY => primaryVertexY + primaryRadius * primaryRadius / (4f * focalLength);

    /// <summary>How far above the primary's rim the rays start, metres. Set before Play.</summary>
    public float StartAbove { get => startAbove; set => startAbove = Mathf.Max(1f, value); }

    /// <summary>Lights the mirrors and the instrument by this colour property instead (see emissionProperty).</summary>
    public void UseEmissionProperty(string property)
    {
        emissionProperty = property;
        _emissionId = Shader.PropertyToID(property);
    }

    /// <summary>Seconds from Play to the light reaching the instrument.</summary>
    public float SecondsToInstrument
    {
        get
        {
            float rimY = primaryVertexY + primaryRadius * primaryRadius / (4f * focalLength);
            float path = startAbove + (rimY - primaryVertexY) + (secondaryVertexY - primaryVertexY) +
                         (secondaryVertexY - tertiaryCentre.y) + focus.magnitude;
            return path / speed;
        }
    }

    class Ray
    {
        public Vector3[] points;   // tube space: start, primary, secondary, tertiary, focus
        public float[] at;         // distance along the path at each point
        public LineRenderer line;
    }

    readonly List<Ray> _rays = new List<Ray>();
    readonly List<LineRenderer> _fan = new List<LineRenderer>();
    readonly List<Vector3> _scratch = new List<Vector3>();
    Material _material, _fanMaterial, _beamMaterial;
    MeshRenderer _beam;
    float[] _beamAt;   // the beam's way, metres: start, primary, secondary, tertiary, focus
    Vector3[] _beamPts;   // the same points, tube space
    float[] _beamR;       // the bundle's radius at each, metres
    float _fade = 1f;
    float _fanClock;
    MaterialPropertyBlock _block;
    bool _playing;
    float _clock;
    float[] _flash = new float[4];   // primary, secondary, tertiary, instrument
    bool[] _reached = new bool[4];
    int _emissionId = -1;

    void OnEnable()
    {
        if (playOnEnable) Play();
    }

    void OnDisable()
    {
        Stop();
    }

    void OnDestroy()
    {
        if (_material != null) Destroy(_material);
        if (_fanMaterial != null) Destroy(_fanMaterial);
        if (_beamMaterial != null) Destroy(_beamMaterial);
        if (_beam != null) Destroy(_beam.GetComponent<MeshFilter>().sharedMesh);
    }

    [ContextMenu("Play")]
    public void Play()
    {
        if (tube == null) tube = transform;
        Build();
        _clock = _fanClock = 0f;
        for (int i = 0; i < 4; i++) { _flash[i] = 0f; _reached[i] = false; }
        if (_beam != null) _beam.enabled = true;
        _playing = true;
    }

    [ContextMenu("Stop")]
    public void Stop()
    {
        _playing = false;
        foreach (Ray r in _rays) if (r.line != null) r.line.positionCount = 0;
        foreach (LineRenderer l in _fan) if (l != null) l.positionCount = 0;
        if (_beam != null) _beam.enabled = false;
        for (int i = 0; i < 4; i++) _flash[i] = 0f;
        ApplyFlashes();
    }

    void Update()
    {
        if (!_playing) return;
        _clock += Time.deltaTime;

        float lightEnd = 0f, head = _clock * speed;
        foreach (Ray r in _rays) lightEnd = Mathf.Max(lightEnd, r.at[r.at.Length - 1]);
        if (_beam != null) lightEnd = Mathf.Max(lightEnd, _beamAt[4]);
        float arrive = lightEnd / speed;

        if (_beam != null)
        {
            _beamMaterial.SetFloat("_Head", head);
            for (int k = 0; k < 4; k++)
                if (!_reached[k] && head >= _beamAt[k + 1])
                {
                    _reached[k] = true;
                    _flash[k] = 1f;
                    if (k == 3) onReachedInstrument.Invoke();
                }
        }
        float fade = 1f - Mathf.Clamp01((_clock - arrive - hold) / 1f);
        _fade = fade;

        foreach (Ray r in _rays)
        {
            float end = r.at[r.at.Length - 1];
            // Until the focus, a tail of light running down the path; once there, the whole
            // path lit, so the converging cones stand as a picture of the optics, then fading.
            float to = Mathf.Min(head, end);
            float from = holdWhole && head >= end ? 0f : Mathf.Max(0f, head - tail);
            Draw(r, from, to, holdWhole && head >= end ? fade : 1f);

            for (int k = 0; k < 4; k++)
                if (!_reached[k] && head >= r.at[k + 1])
                {
                    _reached[k] = true;
                    _flash[k] = 1f;
                    if (k == 3) onReachedInstrument.Invoke();
                }
        }

        float decay = Mathf.Exp(-Time.deltaTime / flashDecay * 1.1f);
        for (int k = 0; k < 3; k++) _flash[k] *= decay;
        // The instrument stays lit while the path is held, then fades with it; the colours open in it.
        if (_reached[3])
        {
            _flash[3] = fade;
            _fanClock += Time.deltaTime;
            DrawFan(Mathf.SmoothStep(0f, 1f, _fanClock / fanOpen), fade);
        }
        ApplyFlashes();

        if (fade <= 0f)
        {
            Stop();
            if (loop) Play();
        }
    }

    void Draw(Ray r, float from, float to, float alpha)
    {
        _scratch.Clear();
        if (to > from)
        {
            _scratch.Add(PointAt(r, from));
            for (int i = 0; i < r.at.Length; i++)
                if (r.at[i] > from && r.at[i] < to) _scratch.Add(r.points[i]);
            _scratch.Add(PointAt(r, to));
        }
        r.line.widthMultiplier = width * (tube != null ? tube.lossyScale.x : 1f);
        r.line.positionCount = _scratch.Count;
        for (int i = 0; i < _scratch.Count; i++) r.line.SetPosition(i, _scratch[i]);

        // Faint at the tail, full at the head while it runs; even once it is whole.
        bool whole = from <= 0f && to >= r.at[r.at.Length - 1];
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(whole ? alpha * 0.55f : 0f, 0f), new GradientAlphaKey(alpha * (whole ? 0.55f : 1f), 1f) });
        r.line.colorGradient = g;
    }

    /// <summary>
    /// The colours spreading from the focus, on along the light's way and fanned across the
    /// tube's axis, violet at one edge and red at the other; open 0 to 1.
    /// </summary>
    void DrawFan(float open, float alpha)
    {
        if (!disperse || _fan.Count == 0) return;
        Vector3 on = (focus - tertiaryCentre).normalized;
        Vector3 across = Vector3.Cross(on, Vector3.up);
        if (across.sqrMagnitude < 1e-6f) across = Vector3.right;
        across.Normalize();
        float w = width * 0.8f * (tube != null ? tube.lossyScale.x : 1f);
        for (int i = 0; i < _fan.Count; i++)
        {
            float f = _fan.Count > 1 ? i / (_fan.Count - 1f) : 0.5f;
            Vector3 d = Quaternion.AngleAxis((f - 0.5f) * fanSpread, across) * on;
            LineRenderer l = _fan[i];
            l.positionCount = 2;
            l.SetPosition(0, focus);
            l.SetPosition(1, focus + d * fanLength * open);
            l.widthMultiplier = w;
            Color c = Wavelength(Mathf.Lerp(400f, 690f, f)) * fanBrightness;
            c.a = 1f;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(alpha * 0.35f, 0f), new GradientAlphaKey(alpha, 1f) });
            l.colorGradient = g;
        }
    }

    /// <summary>
    /// The bundle of light, in the tube's space (see ONE BUNDLE): its surfaces - a column onto
    /// the primary, cones to the secondary, the tertiary and the focus - each vertex with how far
    /// along the light's way it is. Made once; its material set each Play.
    /// </summary>
    void BuildBeam()
    {
        if (look != Look.Beam)
        {
            if (_beam != null) { Destroy(_beam.gameObject); _beam = null; }
            return;
        }
        if (_beamMaterial == null)
        {
            Shader shader = Shader.Find("Custom/MagellanBeam_NEW");
            _beamMaterial = new Material(shader != null ? shader : _material.shader) { name = "Magellan beam (runtime)" };
        }
        _beamMaterial.SetColor("_Color", colour * beamBrightness);
        _beamMaterial.SetFloat("_Tail", beamTail);
        _beamMaterial.SetFloat("_Soft", beamSoft);
        _beamMaterial.SetFloat("_Rim", beamRim);
        _beamMaterial.SetFloat("_Occluded", occluded);
        _beamMaterial.SetFloat("_Head", 0f);

        // The bundle's edge: onto the primary as wide as it, then each mirror's cone, as the
        // optics give them (the secondary short of the prime focus, the tertiary short of the
        // f/11 focus, unfolded).
        float rimY = RimY, r0 = primaryRadius * beamRadius;
        float primeY = primaryVertexY + focalLength, unfoldedY = secondaryVertexY - secondaryToFocus;
        float rS = r0 * (primeY - secondaryVertexY) / (primeY - rimY);
        float rT = rS * (tertiaryCentre.y - unfoldedY) / (secondaryVertexY - unfoldedY);
        Vector3 top = new Vector3(0f, rimY + startAbove, 0f), onPrimary = new Vector3(0f, rimY, 0f);
        Vector3 onSecondary = new Vector3(0f, secondaryVertexY, 0f);
        Vector3 out_ = (focus - tertiaryCentre).normalized;

        _beamAt = new float[5];
        _beamPts = new[] { top, onPrimary, onSecondary, tertiaryCentre, focus };
        _beamR = new[] { r0, r0, rS, rT, rT * 0.4f };
        _beamAt[1] = startAbove;
        _beamAt[2] = _beamAt[1] + (secondaryVertexY - rimY);
        _beamAt[3] = _beamAt[2] + (secondaryVertexY - tertiaryCentre.y);
        _beamAt[4] = _beamAt[3] + Vector3.Distance(tertiaryCentre, focus);

        var v = new List<Vector3>();
        var n = new List<Vector3>();
        var uv = new List<Vector2>();
        var tri = new List<int>();
        Cone(v, n, uv, tri, top, onPrimary, Vector3.up, r0, r0, _beamAt[0], _beamAt[1]);
        Cone(v, n, uv, tri, onPrimary, onSecondary, Vector3.up, r0, rS, _beamAt[1], _beamAt[2]);
        Cone(v, n, uv, tri, onSecondary, tertiaryCentre, Vector3.up, rS, rT, _beamAt[2], _beamAt[3]);
        Cone(v, n, uv, tri, tertiaryCentre, focus, out_, rT, 0.02f, _beamAt[3], _beamAt[4]);

        if (_beam == null)
        {
            var go = new GameObject("Beam");
            go.layer = tube.gameObject.layer;
            go.transform.SetParent(tube, false);
            go.AddComponent<MeshFilter>();
            _beam = go.AddComponent<MeshRenderer>();
            _beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beam.receiveShadows = false;
            _beam.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _beam.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
        var filter = _beam.GetComponent<MeshFilter>();
        Mesh mesh = filter.sharedMesh;
        if (mesh == null) { mesh = new Mesh { name = "Magellan beam" }; filter.sharedMesh = mesh; }
        mesh.Clear();
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateBounds();
        _beam.sharedMaterial = _beamMaterial;
        _beam.enabled = false;
    }

    /// <summary>A cone's side from a (radius ra) to b (radius rb), round the given axis; uv.x from da to db.</summary>
    static void Cone(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tri,
                     Vector3 a, Vector3 b, Vector3 axis, float ra, float rb, float da, float db)
    {
        const int sides = 48;
        Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 w = Vector3.Cross(axis, u);
        int start = v.Count;
        for (int i = 0; i <= sides; i++)
        {
            float t = i * Mathf.PI * 2f / sides;
            Vector3 d = u * Mathf.Cos(t) + w * Mathf.Sin(t);
            v.Add(a + d * ra); n.Add(d); uv.Add(new Vector2(da, 0f));
            v.Add(b + d * rb); n.Add(d); uv.Add(new Vector2(db, 0f));
        }
        for (int i = 0; i < sides; i++)
        {
            int k = start + i * 2;
            tri.Add(k); tri.Add(k + 2); tri.Add(k + 1);
            tri.Add(k + 1); tri.Add(k + 2); tri.Add(k + 3);
        }
    }

    /// <summary>A visible wavelength's colour, nanometres, roughly as the eye sees it.</summary>
    static Color Wavelength(float nm)
    {
        float r, g, b;
        if (nm < 440f) { r = (440f - nm) / 60f; g = 0f; b = 1f; }
        else if (nm < 490f) { r = 0f; g = (nm - 440f) / 50f; b = 1f; }
        else if (nm < 510f) { r = 0f; g = 1f; b = (510f - nm) / 20f; }
        else if (nm < 580f) { r = (nm - 510f) / 70f; g = 1f; b = 0f; }
        else if (nm < 645f) { r = 1f; g = (645f - nm) / 65f; b = 0f; }
        else { r = 1f; g = 0f; b = 0f; }
        // Dimmer at the ends of the eye's range.
        float edge = nm < 420f ? 0.3f + 0.7f * (nm - 380f) / 40f : nm > 660f ? 0.3f + 0.7f * (700f - nm) / 40f : 1f;
        return new Color(r * edge, g * edge, b * edge, 1f);
    }

    static Vector3 PointAt(Ray r, float s)
    {
        for (int i = 1; i < r.at.Length; i++)
            if (s <= r.at[i])
            {
                float span = r.at[i] - r.at[i - 1];
                return Vector3.Lerp(r.points[i - 1], r.points[i], span > 0f ? (s - r.at[i - 1]) / span : 1f);
            }
        return r.points[r.points.Length - 1];
    }

    void ApplyFlashes()
    {
        if (_block == null) _block = new MaterialPropertyBlock();
        Flash(primaryMirror, mirrorSlot, mirrorFlash * _flash[0]);
        Flash(secondaryMirror, mirrorSlot, mirrorFlash * _flash[1]);
        Flash(tertiaryMirror, mirrorSlot, mirrorFlash * _flash[2]);
        Flash(instrument, 0, instrumentGlow * _flash[3]);
    }

    void Flash(Renderer target, int slot, Color emission)
    {
        if (target == null) return;
        slot = Mathf.Clamp(slot, 0, target.sharedMaterials.Length - 1);
        if (_emissionId < 0) _emissionId = Shader.PropertyToID(emissionProperty);
        _block.Clear();
        _block.SetColor(_emissionId, emission);
        target.SetPropertyBlock(_block, slot);
    }

    /// <summary>Lays out every ray's path through the optics, in the tube's space.</summary>
    void Build()
    {
        if (_material == null)
        {
            Shader shader = Shader.Find("Custom/MagellanLight_NEW");
            _material = new Material(shader != null ? shader : Shader.Find("Sprites/Default")) { name = "Magellan light (runtime)" };
        }
        _material.SetColor("_Color", colour);
        _material.SetFloat("_Occluded", occluded);
        int count = look == Look.Rays ? rays : 0;
        BuildBeam();

        while (_rays.Count > count)
        {
            Ray last = _rays[_rays.Count - 1];
            if (last.line != null) Destroy(last.line.gameObject);
            _rays.RemoveAt(_rays.Count - 1);
        }
        while (_rays.Count < count) _rays.Add(new Ray());

        Vector3 primeFocus = new Vector3(0f, primaryVertexY + focalLength, 0f);
        // The f/11 focus as if the tertiary were not there: straight on down the axis.
        Vector3 unfolded = new Vector3(0f, secondaryVertexY - secondaryToFocus, 0f);
        float rimY = primaryVertexY + primaryRadius * primaryRadius / (4f * focalLength);

        for (int i = 0; i < count; i++)
        {
            Ray r = _rays[i];
            float angle = (i + 0.5f) / count * Mathf.PI * 2f;
            float radius = primaryRadius * (i % 2 == 0 ? outerRadius : innerRadius);
            var across = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;

            Vector3 onPrimary = across + Vector3.up * (primaryVertexY + radius * radius / (4f * focalLength));
            Vector3 start = across + Vector3.up * (rimY + startAbove);
            Vector3 onSecondary = Vector3.Lerp(onPrimary, primeFocus,
                                               (secondaryVertexY - onPrimary.y) / (primeFocus.y - onPrimary.y));
            Vector3 onTertiary = Vector3.Lerp(onSecondary, unfolded,
                                              (onSecondary.y - tertiaryCentre.y) / (onSecondary.y - unfolded.y));
            onTertiary.y = tertiaryCentre.y;

            r.points = new[] { start, onPrimary, onSecondary, onTertiary, focus };
            r.at = new float[r.points.Length];
            for (int k = 1; k < r.points.Length; k++)
                r.at[k] = r.at[k - 1] + Vector3.Distance(r.points[k - 1], r.points[k]);

            if (r.line == null)
            {
                var go = new GameObject("Ray " + i);
                go.layer = tube.gameObject.layer;
                go.transform.SetParent(tube, false);
                r.line = go.AddComponent<LineRenderer>();
                r.line.useWorldSpace = false;
                r.line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.line.receiveShadows = false;
                r.line.numCapVertices = 2;
                r.line.numCornerVertices = 2;
            }
            r.line.sharedMaterial = _material;
            r.line.widthMultiplier = width * tube.lossyScale.x;
            r.line.positionCount = 0;
        }

        // The fan of colours at the focus: its own material, seen through the instrument's walls.
        if (_fanMaterial == null)
        {
            _fanMaterial = new Material(_material.shader) { name = "Magellan spectrum (runtime)" };
        }
        _fanMaterial.SetColor("_Color", Color.white);
        _fanMaterial.SetFloat("_Occluded", fanThroughWalls);
        int wanted = disperse ? fanRays : 0;
        while (_fan.Count > wanted)
        {
            if (_fan[_fan.Count - 1] != null) Destroy(_fan[_fan.Count - 1].gameObject);
            _fan.RemoveAt(_fan.Count - 1);
        }
        while (_fan.Count < wanted)
        {
            var go = new GameObject("Spectrum " + _fan.Count);
            go.layer = tube.gameObject.layer;
            go.transform.SetParent(tube, false);
            var l = go.AddComponent<LineRenderer>();
            l.useWorldSpace = false;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.numCapVertices = 2;
            _fan.Add(l);
        }
        foreach (LineRenderer l in _fan)
        {
            l.sharedMaterial = _fanMaterial;
            l.positionCount = 0;
        }
    }
}
