using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

/// <summary>
/// What the camera's grade does to a colour, and the colour to type into a material so that
/// a given colour comes out on screen. For the Colour Grading window (ColourGradingWindow_NEW).
///
/// WHY. The shared grade (Main Camera Profile) cools everything: white balance -24.4. So a
/// material colour is not what the screen shows, and every warm-compensated value in the
/// colour guide was worked out by hand. This does the same sums from the profile as it is,
/// so it follows any change to the grade.
///
/// HOW (post-processing 3.x, HDR grading mode, tonemapper None, Gamma colour space, which is
/// this project). For an unlit or additive material the frame buffer holds the colour as
/// typed. The uber shader decodes it from sRGB, applies post-exposure, looks it up in the 3D
/// LUT, and encodes it back. The LUT is baked from (Lut3DBaker.compute, ColorGrade, no
/// tonemapper): contrast in LogC around ACEScc mid grey; back to linear; white balance in
/// LMS (Colors.hlsl LIN_2_LMS / LMS_2_LIN); colour filter; hue shift; saturation around
/// Rec.709 luminance; clamp at 0. The GPU bakes that into a 33 x 33 x 33 table over LogC and
/// looks colours up in it with trilinear filtering, which lifts the near-zero channel of a
/// saturated colour a little; ToScreen does the same, in doubles, so it says what the Game
/// view will show. The inverse starts from every stage undone exactly and refines on that.
///
/// NOT MODELLED. Channel mixer, lift / gamma / gain, the curves, a tonemapper, and the LDR
/// grading mode. If any of them is in use Grade.exact is false and the window says the
/// answer is approximate. Bloom, which is added on top, is not part of it either; nor is
/// anything lit, blended over other things, or drawn after the grade.
/// </summary>
public static class ColourGradeMath_NEW
{
    /// <summary>The parts of a profile's colour grading the sums use, as they apply on screen.</summary>
    public struct Grade
    {
        /// <summary>Colour grading is on at all. Off, the screen shows the material colour.</summary>
        public bool active;
        public float temperature, tint;
        /// <summary>LMS gains from the white balance (ColorUtilities.ComputeColorBalance).</summary>
        public Vector3 balance;
        /// <summary>Colour filter, linear.</summary>
        public Color filter;
        /// <summary>Post-exposure in EV.</summary>
        public float postExposure;
        /// <summary>Hue shift as a share of a turn, -0.5 to 0.5.</summary>
        public float hue;
        /// <summary>Saturation and contrast as multipliers, 0 to 2 (1 = unchanged).</summary>
        public float saturation, contrast;
        /// <summary>False if the grade uses something these sums leave out (see notModelled).</summary>
        public bool exact;
        public string notModelled;
    }

    /// <summary>The identity: no grade.</summary>
    public static Grade None
    {
        get
        {
            return new Grade
            {
                active = false, balance = Vector3.one, filter = Color.white,
                saturation = 1f, contrast = 1f, exact = true, notModelled = ""
            };
        }
    }

    /// <summary>
    /// The grade the profile puts on screen: each parameter's own value where its override box
    /// is ticked, the effect's default where it is not (as the volume system does).
    /// </summary>
    public static Grade FromProfile(PostProcessProfile profile)
    {
        ColorGrading cg;
        if (profile == null || !profile.TryGetSettings(out cg) || cg == null) return None;

        ColorGrading defaults = ScriptableObject.CreateInstance<ColorGrading>();
        try
        {
            bool on = cg.active && Effective(cg.enabled, defaults.enabled);
            if (!on) return None;

            var g = new Grade
            {
                active = true,
                temperature = Effective(cg.temperature, defaults.temperature),
                tint = Effective(cg.tint, defaults.tint),
                filter = Effective(cg.colorFilter, defaults.colorFilter),
                postExposure = Effective(cg.postExposure, defaults.postExposure),
                hue = Effective(cg.hueShift, defaults.hueShift) / 360f,
                saturation = Effective(cg.saturation, defaults.saturation) / 100f + 1f,
                contrast = Effective(cg.contrast, defaults.contrast) / 100f + 1f,
                exact = true,
                notModelled = ""
            };
            g.balance = ColorUtilities.ComputeColorBalance(g.temperature, g.tint);

            var missing = new System.Collections.Generic.List<string>();
            if (Effective(cg.gradingMode, defaults.gradingMode) != GradingMode.HighDefinitionRange) missing.Add("LDR 调色模式");
            if (Effective(cg.tonemapper, defaults.tonemapper) != Tonemapper.None) missing.Add("Tonemapping");
            if (cg.lift.overrideState || cg.gamma.overrideState || cg.gain.overrideState) missing.Add("Lift / Gamma / Gain");
            if (cg.mixerRedOutRedIn.overrideState || cg.mixerRedOutGreenIn.overrideState || cg.mixerRedOutBlueIn.overrideState ||
                cg.mixerGreenOutRedIn.overrideState || cg.mixerGreenOutGreenIn.overrideState || cg.mixerGreenOutBlueIn.overrideState ||
                cg.mixerBlueOutRedIn.overrideState || cg.mixerBlueOutGreenIn.overrideState || cg.mixerBlueOutBlueIn.overrideState)
                missing.Add("Channel Mixer");
            if (cg.hueVsHueCurve.overrideState || cg.hueVsSatCurve.overrideState || cg.satVsSatCurve.overrideState ||
                cg.lumVsSatCurve.overrideState)
                missing.Add("Grading Curves");
            if (cg.externalLut.overrideState && cg.externalLut.value != null) missing.Add("External LUT");
            g.exact = missing.Count == 0;
            g.notModelled = string.Join("、", missing.ToArray());
            return g;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(defaults);
        }
    }

    static T Effective<T>(ParameterOverride<T> p, ParameterOverride<T> fallback)
    {
        return p != null && p.overrideState ? p.value : fallback.value;
    }

    // ── Forward: material -> screen ─────────────────────────────────────────

    /// <summary>
    /// The colour on screen, 0 to 1 in each channel, for a material colour as typed (gamma,
    /// HDR allowed). Alpha is passed through.
    /// </summary>
    public static Color ToScreen(Color material, Grade g)
    {
        double[] lin = ScreenLinear(new double[] { SrgbToLinear(material.r), SrgbToLinear(material.g), SrgbToLinear(material.b) }, g);
        return new Color(Clamp01(LinearToSrgb(lin[0])), Clamp01(LinearToSrgb(lin[1])), Clamp01(LinearToSrgb(lin[2])), material.a);
    }

    /// <summary>
    /// What the GPU does to a linear material colour: post-exposure, into LogC (clamped to the
    /// table), and a trilinear look-up in the 33^3 table baked from the grade.
    /// </summary>
    public static double[] ScreenLinear(double[] c, Grade g)
    {
        if (!g.active) return new[] { c[0], c[1], c[2] };
        double exposure = Math.Pow(2.0, g.postExposure);
        double[] table = Lut(g);
        double[] uvw = new double[3];
        for (int i = 0; i < 3; i++) uvw[i] = Saturate(LinearToLogC(c[i] * exposure)) * (LutSize - 1);

        int x0 = Math.Min((int)uvw[0], LutSize - 2), y0 = Math.Min((int)uvw[1], LutSize - 2), z0 = Math.Min((int)uvw[2], LutSize - 2);
        double fx = uvw[0] - x0, fy = uvw[1] - y0, fz = uvw[2] - z0;
        var o = new double[3];
        for (int k = 0; k < 3; k++)
        {
            double c00 = Lerp(Node(table, x0, y0, z0, k), Node(table, x0 + 1, y0, z0, k), fx);
            double c10 = Lerp(Node(table, x0, y0 + 1, z0, k), Node(table, x0 + 1, y0 + 1, z0, k), fx);
            double c01 = Lerp(Node(table, x0, y0, z0 + 1, k), Node(table, x0 + 1, y0, z0 + 1, k), fx);
            double c11 = Lerp(Node(table, x0, y0 + 1, z0 + 1, k), Node(table, x0 + 1, y0 + 1, z0 + 1, k), fx);
            o[k] = Lerp(Lerp(c00, c10, fy), Lerp(c01, c11, fy), fz);
        }
        return o;
    }

    // ColorGrading.cs k_Lut3DSize. Nodes at i / 32 in LogC; each holds ColorGrade of that point.
    const int LutSize = 33;
    static double[] _lut;
    static Grade _lutGrade;

    static double[] Lut(Grade g)
    {
        if (_lut != null && SameTable(g, _lutGrade)) return _lut;
        var table = new double[LutSize * LutSize * LutSize * 3];
        var noExposure = g;
        noExposure.postExposure = 0f;
        var p = new double[3];
        for (int b = 0; b < LutSize; b++)
            for (int gr = 0; gr < LutSize; gr++)
                for (int r = 0; r < LutSize; r++)
                {
                    p[0] = LogCToLinear(r / (double)(LutSize - 1));
                    p[1] = LogCToLinear(gr / (double)(LutSize - 1));
                    p[2] = LogCToLinear(b / (double)(LutSize - 1));
                    double[] v = GradeCore(p, noExposure, true);
                    int at = ((b * LutSize + gr) * LutSize + r) * 3;
                    table[at] = v[0]; table[at + 1] = v[1]; table[at + 2] = v[2];
                }
        _lut = table;
        _lutGrade = g;
        return table;
    }

    static bool SameTable(Grade a, Grade b)
    {
        return a.balance == b.balance && a.filter == b.filter && a.hue == b.hue && a.saturation == b.saturation && a.contrast == b.contrast;
    }

    static double Node(double[] table, int r, int g, int b, int channel)
    {
        return table[((b * LutSize + g) * LutSize + r) * 3 + channel];
    }

    static double Lerp(double a, double b, double t) { return a + (b - a) * t; }

    /// <summary>The grade in linear terms: material colour (linear) to screen colour (linear, unclamped above).</summary>
    public static double[] GradeLinear(double[] c, Grade g)
    {
        return GradeCore(c, g, true);
    }

    /// <summary>
    /// The grade, with or without its clamps at 0. Without them it is smooth everywhere, which
    /// the inverse needs: a channel clamped to 0 has no slope to follow.
    /// </summary>
    static double[] GradeCore(double[] c, Grade g, bool clamp)
    {
        if (!g.active) return new[] { c[0], c[1], c[2] };

        double exposure = Math.Pow(2.0, g.postExposure);
        double[] x = { c[0] * exposure, c[1] * exposure, c[2] * exposure };

        // Into LUT space (LogC), contrast about mid grey there, and back. Unclamped (for the
        // inverse) LogC carries on in a straight line below where its log runs out, so the
        // function keeps a slope everywhere.
        for (int i = 0; i < 3; i++)
        {
            double log = clamp ? Saturate(LinearToLogC(x[i])) : LinearToLogCSmooth(x[i]);
            log = (log - AcesccMidGray) * g.contrast + AcesccMidGray;
            x[i] = clamp ? LogCToLinear(log) : LogCToLinearSmooth(log);
        }

        // White balance in LMS.
        double[] lms = Mul(Lin2Lms, x);
        lms[0] *= g.balance.x; lms[1] *= g.balance.y; lms[2] *= g.balance.z;
        x = Mul(Lms2Lin, lms);

        x[0] *= g.filter.r; x[1] *= g.filter.g; x[2] *= g.filter.b;
        if (clamp) for (int i = 0; i < 3; i++) x[i] = Math.Max(0.0, x[i]);

        // Hue shift (the curves left at their defaults add nothing), then saturation.
        if (Math.Abs(g.hue) > 1e-6)
        {
            double[] hsv = RgbToHsv(x);
            double h = hsv[0] + g.hue;
            hsv[0] = h < 0.0 ? h + 1.0 : h > 1.0 ? h - 1.0 : h;
            x = HsvToRgb(hsv);
        }
        double luma = x[0] * 0.2126729 + x[1] * 0.7151522 + x[2] * 0.0721750;
        for (int i = 0; i < 3; i++)
        {
            x[i] = luma + g.saturation * (x[i] - luma);
            if (clamp) x[i] = Math.Max(0.0, x[i]);
        }
        return x;
    }

    // ── Inverse: wanted screen colour -> material ───────────────────────────

    /// <summary>
    /// The material colour (gamma, may go above 1: type it as an HDR colour) that shows as
    /// <paramref name="screen"/>. <paramref name="reachable"/> is false when no colour does,
    /// to within half a step of 255 in every channel — a target bluer or greener than the grade
    /// can reach from a material that cannot go below 0 — and then this is the closest.
    /// </summary>
    public static Color ToMaterial(Color screen, Grade g, out bool reachable)
    {
        double[] target =
        {
            SrgbToLinear(Clamp01(screen.r)), SrgbToLinear(Clamp01(screen.g)), SrgbToLinear(Clamp01(screen.b))
        };

        if (!g.active)
        {
            reachable = true;
            return new Color(Clamp01(screen.r), Clamp01(screen.g), Clamp01(screen.b), screen.a);
        }

        // 1. Every stage undone exactly: the answer itself for the smooth grade, wherever no
        //    channel has to go below 0.
        // 2. Damped Newton on the smooth grade, to tidy that up.
        // 3. Damped Newton on what the GPU really does (the table), with the material held at
        //    0 or above: the closest a real material gets, for targets out of reach too.
        //    A hue shift folds the colour wheel at its sectors, where a search can stall: a
        //    few starts (with the hue undone, without, and the target itself), best one kept.
        Func<double[], double[]> smooth = v => GradeCore(v, g, false);
        Func<double[], double[]> gpu = v => ScreenLinear(v, g);
        var starts = new List<double[]> { StartGuess(target, g) };
        if (Math.Abs(g.hue) > 1e-6)
        {
            Grade noHue = g;
            noHue.hue = 0f;
            starts.Add(StartGuess(target, noHue));
            starts.Add(new[] { target[0], target[1], target[2] });
        }

        double[] x = null;
        double best = double.MaxValue;
        foreach (double[] start in starts)
        {
            double[] c = Solve(start, target, smooth, false, 30);
            for (int i = 0; i < 3; i++) c[i] = Math.Max(0.0, c[i]);
            c = Solve(c, target, gpu, true, 60);
            double cost = Cost(gpu(c), target);
            if (cost < best) { best = cost; x = c; }
            if (best < 1e-12) break;
        }

        // Still off by more than a step of 255: try again from nearby points round the best so
        // far (the table blends across a fold of the wheel, which can hide the answer close by).
        if (best > 1e-6 && Math.Abs(g.hue) > 1e-6)
        {
            double[] seed = { x[0], x[1], x[2] };
            for (int k = 0; k < 3 && best > 1e-12; k++)
                for (int sign = -1; sign <= 1 && best > 1e-12; sign += 2)
                    for (int size = 1; size <= 3 && best > 1e-12; size++)
                    {
                        double[] c = { seed[0], seed[1], seed[2] };
                        c[k] = Math.Max(0.0, c[k] + sign * 0.06 * size);
                        c = Solve(c, target, gpu, true, 60);
                        double cost = Cost(gpu(c), target);
                        if (cost < best) { best = cost; x = c; }
                    }
        }

        var material = new Color((float)LinearToSrgb(x[0]), (float)LinearToSrgb(x[1]), (float)LinearToSrgb(x[2]), screen.a);
        Color back = ToScreen(material, g);
        float worst = Mathf.Max(Mathf.Abs(back.r - Clamp01(screen.r)),
                                Mathf.Max(Mathf.Abs(back.g - Clamp01(screen.g)), Mathf.Abs(back.b - Clamp01(screen.b))));
        // Within a step of 255: the frame is stored at half precision and dithered by about that.
        reachable = worst <= 1.01f / 255f;
        return material;
    }

    /// <summary>
    /// Levenberg-Marquardt on f(x) = target, numerical Jacobian. With <paramref name="bounded"/>,
    /// x is held at 0 or above after every step (a material cannot be negative).
    /// </summary>
    static double[] Solve(double[] start, double[] target, Func<double[], double[]> f, bool bounded, int steps)
    {
        double[] x = { start[0], start[1], start[2] };
        double[] fx = f(x);
        double cost = Cost(fx, target);
        double lambda = 1e-3;

        for (int step = 0; step < steps && cost > 1e-14; step++)
        {
            var j = new double[3, 3];
            for (int k = 0; k < 3; k++)
            {
                double h = Math.Max(1e-5, Math.Abs(x[k]) * 1e-4);
                double[] xp = { x[0], x[1], x[2] };
                xp[k] += h;
                double[] fp = f(xp);
                for (int i = 0; i < 3; i++) j[i, k] = (fp[i] - fx[i]) / h;
            }

            // (JᵀJ + λ diag(JᵀJ)) dx = Jᵀ r
            var a = new double[3, 3];
            var rhs = new double[3];
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    double sum = 0.0;
                    for (int i = 0; i < 3; i++) sum += j[i, r] * j[i, c];
                    a[r, c] = sum;
                }
                double g = 0.0;
                for (int i = 0; i < 3; i++) g += j[i, r] * (fx[i] - target[i]);
                rhs[r] = g;
            }

            bool better = false;
            for (int attempt = 0; attempt < 8 && !better; attempt++)
            {
                var damped = (double[,])a.Clone();
                for (int d = 0; d < 3; d++) damped[d, d] += lambda * Math.Max(a[d, d], 1e-12) + 1e-15;
                double[] dx;
                if (!Solve3(damped, rhs, out dx)) { lambda *= 10.0; continue; }

                double[] trial = { x[0] - dx[0], x[1] - dx[1], x[2] - dx[2] };
                if (bounded) for (int i = 0; i < 3; i++) trial[i] = Math.Max(0.0, trial[i]);
                double[] ft = f(trial);
                double c2 = Cost(ft, target);
                if (c2 < cost)
                {
                    x = trial; fx = ft; cost = c2;
                    lambda = Math.Max(lambda * 0.3, 1e-9);
                    better = true;
                }
                else lambda *= 10.0;
            }
            if (!better) break;
        }
        return x;
    }

    static double Cost(double[] f, double[] t)
    {
        double a = f[0] - t[0], b = f[1] - t[1], c = f[2] - t[2];
        return a * a + b * b + c * c;
    }

    /// <summary>
    /// The linear material colour the smooth grade needs, every stage undone in turn:
    /// saturation (about luminance, which it leaves alone), hue, colour filter, white balance,
    /// contrast in LogC, post-exposure.
    /// </summary>
    static double[] StartGuess(double[] target, Grade g)
    {
        double[] y = { target[0], target[1], target[2] };

        double luma = y[0] * 0.2126729 + y[1] * 0.7151522 + y[2] * 0.0721750;
        double sat = Math.Max(1e-4, g.saturation);
        for (int i = 0; i < 3; i++) y[i] = luma + (y[i] - luma) / sat;

        if (Math.Abs(g.hue) > 1e-6)
        {
            var clamped = new[] { Math.Max(0.0, y[0]), Math.Max(0.0, y[1]), Math.Max(0.0, y[2]) };
            double[] hsv = RgbToHsv(clamped);
            double h = hsv[0] - g.hue;
            hsv[0] = h < 0.0 ? h + 1.0 : h > 1.0 ? h - 1.0 : h;
            y = HsvToRgb(hsv);
        }

        double[] wb = UndoWhiteBalance(y, g);
        double con = Math.Max(1e-4, g.contrast);
        double exposure = Math.Pow(2.0, g.postExposure);
        for (int i = 0; i < 3; i++)
        {
            double log = (LinearToLogCSmooth(wb[i]) - AcesccMidGray) / con + AcesccMidGray;
            wb[i] = LogCToLinearSmooth(log) / exposure;
        }
        return wb;
    }

    /// <summary>The colour filter and white balance undone (their matrix inverted).</summary>
    static double[] UndoWhiteBalance(double[] target, Grade g)
    {
        var m = new double[3, 3];
        for (int k = 0; k < 3; k++)
        {
            double[] e = new double[3];
            e[k] = 1.0;
            double[] lms = Mul(Lin2Lms, e);
            lms[0] *= g.balance.x; lms[1] *= g.balance.y; lms[2] *= g.balance.z;
            double[] col = Mul(Lms2Lin, lms);
            for (int i = 0; i < 3; i++) m[i, k] = col[i];
        }

        double[] want =
        {
            target[0] / Math.Max(1e-6, g.filter.r),
            target[1] / Math.Max(1e-6, g.filter.g),
            target[2] / Math.Max(1e-6, g.filter.b)
        };

        double[] x;
        return Solve3(m, want, out x) ? x : new[] { target[0], target[1], target[2] };
    }

    // ── Pieces, as in post-processing's Colors.hlsl / ACES.hlsl ─────────────

    const double AcesccMidGray = 0.4135884;

    // Alexa LogC (El 1000), the LUT's space. The non-precise forms, as the LUT baker uses.
    const double LogCa = 5.555556, LogCb = 0.047996, LogCc = 0.244161, LogCd = 0.386036;

    static double LinearToLogC(double x) { return LogCc * Math.Log10(Math.Max(LogCa * x + LogCb, 1e-12)) + LogCd; }
    static double LogCToLinear(double x) { return (Math.Pow(10.0, (x - LogCd) / LogCc) - LogCb) / LogCa; }

    // The same curve, carried on as its tangent below a small argument, so it has a slope
    // (and an inverse) for negative colours too. Only the inverse's search uses these.
    const double SmoothFloor = 0.01;   // value of LogCa * x + LogCb where the line takes over
    static readonly double SmoothX = (SmoothFloor - LogCb) / LogCa;
    static readonly double SmoothY = LogCc * Math.Log10(SmoothFloor) + LogCd;
    static readonly double SmoothSlope = LogCc * LogCa / (SmoothFloor * Math.Log(10.0));

    static double LinearToLogCSmooth(double x)
    {
        return LogCa * x + LogCb > SmoothFloor ? LinearToLogC(x) : SmoothY + (x - SmoothX) * SmoothSlope;
    }

    static double LogCToLinearSmooth(double y)
    {
        return y > SmoothY ? LogCToLinear(y) : SmoothX + (y - SmoothY) / SmoothSlope;
    }

    static readonly double[,] Lin2Lms =
    {
        { 3.90405e-1, 5.49941e-1, 8.92632e-3 },
        { 7.08416e-2, 9.63172e-1, 1.35775e-3 },
        { 2.31082e-2, 1.28021e-1, 9.36245e-1 }
    };

    static readonly double[,] Lms2Lin =
    {
        { 2.85847e+0, -1.62879e+0, -2.48910e-2 },
        { -2.10182e-1, 1.15820e+0, 3.24281e-4 },
        { -4.18120e-2, -1.18169e-1, 1.06867e+0 }
    };

    /// <summary>sRGB to linear, extended above 1 with the same curve (HDR colours).</summary>
    public static double SrgbToLinear(double c)
    {
        if (c <= 0.04045) return c / 12.92;
        return Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    /// <summary>Linear to sRGB, extended above 1 with the same curve.</summary>
    public static double LinearToSrgb(double c)
    {
        if (c <= 0.0031308) return Math.Max(0.0, c) * 12.92;
        return Math.Pow(c, 1.0 / 2.4) * 1.055 - 0.055;
    }

    static double[] Mul(double[,] m, double[] v)
    {
        return new[]
        {
            m[0, 0] * v[0] + m[0, 1] * v[1] + m[0, 2] * v[2],
            m[1, 0] * v[0] + m[1, 1] * v[1] + m[1, 2] * v[2],
            m[2, 0] * v[0] + m[2, 1] * v[1] + m[2, 2] * v[2]
        };
    }

    static double[] RgbToHsv(double[] c)
    {
        double max = Math.Max(c[0], Math.Max(c[1], c[2]));
        double min = Math.Min(c[0], Math.Min(c[1], c[2]));
        double d = max - min;
        double h = 0.0;
        if (d > 1e-12)
        {
            if (max == c[0]) h = (c[1] - c[2]) / d;
            else if (max == c[1]) h = 2.0 + (c[2] - c[0]) / d;
            else h = 4.0 + (c[0] - c[1]) / d;
            h /= 6.0;
            if (h < 0.0) h += 1.0;
        }
        return new[] { h, max > 1e-12 ? d / max : 0.0, max };
    }

    static double[] HsvToRgb(double[] hsv)
    {
        double h = hsv[0] * 6.0, s = hsv[1], v = hsv[2];
        double[] rgb = new double[3];
        for (int i = 0; i < 3; i++)
        {
            double k = (new[] { 5.0, 3.0, 1.0 })[i];
            double t = (k + h) % 6.0;
            rgb[i] = v - v * s * Math.Max(0.0, Math.Min(Math.Min(t, 4.0 - t), 1.0));
        }
        return rgb;
    }

    static bool Solve3(double[,] a, double[] b, out double[] x)
    {
        double det = a[0, 0] * (a[1, 1] * a[2, 2] - a[1, 2] * a[2, 1])
                   - a[0, 1] * (a[1, 0] * a[2, 2] - a[1, 2] * a[2, 0])
                   + a[0, 2] * (a[1, 0] * a[2, 1] - a[1, 1] * a[2, 0]);
        x = null;
        if (Math.Abs(det) < 1e-14) return false;

        x = new double[3];
        for (int k = 0; k < 3; k++)
        {
            var m = (double[,])a.Clone();
            for (int i = 0; i < 3; i++) m[i, k] = b[i];
            x[k] = (m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1])
                  - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0])
                  + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0])) / det;
        }
        return true;
    }

    static double Saturate(double x) { return x < 0.0 ? 0.0 : x > 1.0 ? 1.0 : x; }
    static float Clamp01(double x) { return (float)(x < 0.0 ? 0.0 : x > 1.0 ? 1.0 : x); }
}
