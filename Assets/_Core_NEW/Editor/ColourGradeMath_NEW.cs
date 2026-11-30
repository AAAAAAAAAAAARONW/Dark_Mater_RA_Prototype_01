using System;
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
/// Rec.709 luminance; clamp at 0. This file does exactly that, per colour, in doubles.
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
        double[] lin = GradeLinear(new double[] { SrgbToLinear(material.r), SrgbToLinear(material.g), SrgbToLinear(material.b) }, g);
        return new Color(Clamp01(LinearToSrgb(lin[0])), Clamp01(LinearToSrgb(lin[1])), Clamp01(LinearToSrgb(lin[2])), material.a);
    }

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

        // Into LUT space (LogC), contrast about mid grey there, and back.
        for (int i = 0; i < 3; i++)
        {
            double log = Saturate(LinearToLogC(x[i]));
            log = (log - AcesccMidGray) * g.contrast + AcesccMidGray;
            x[i] = LogCToLinear(log);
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

        // Start from the white balance, filter and exposure undone exactly (the whole answer when
        // contrast, saturation and hue are left alone), then Newton's method on the grade
        // without its clamps, with a numerical Jacobian, for the rest.
        double[] x = StartGuess(target, g);
        for (int step = 0; step < 40; step++)
        {
            double[] f = GradeCore(x, g, false);
            double[] r = { f[0] - target[0], f[1] - target[1], f[2] - target[2] };
            if (Math.Abs(r[0]) + Math.Abs(r[1]) + Math.Abs(r[2]) < 1e-9) break;

            var j = new double[3, 3];
            for (int k = 0; k < 3; k++)
            {
                double h = Math.Max(1e-5, x[k] * 1e-4);
                double[] xp = { x[0], x[1], x[2] };
                xp[k] += h;
                double[] fp = GradeCore(xp, g, false);
                for (int i = 0; i < 3; i++) j[i, k] = (fp[i] - f[i]) / h;
            }

            double[] dx;
            if (!Solve3(j, r, out dx)) break;
            for (int i = 0; i < 3; i++) x[i] -= dx[i];
        }

        // A material cannot go below 0: what needed less than nothing is out of reach.
        for (int i = 0; i < 3; i++) x[i] = Math.Max(0.0, x[i]);

        var material = new Color((float)LinearToSrgb(x[0]), (float)LinearToSrgb(x[1]), (float)LinearToSrgb(x[2]), screen.a);
        Color back = ToScreen(material, g);
        float worst = Mathf.Max(Mathf.Abs(back.r - Clamp01(screen.r)),
                                Mathf.Max(Mathf.Abs(back.g - Clamp01(screen.g)), Mathf.Abs(back.b - Clamp01(screen.b))));
        reachable = worst <= 0.5f / 255f;
        return material;
    }

    /// <summary>
    /// The linear material colour the white balance, colour filter and post-exposure alone
    /// would need: their matrix inverted. Contrast, saturation and hue are left to Newton.
    /// </summary>
    static double[] StartGuess(double[] target, Grade g)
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

        double exposure = Math.Pow(2.0, g.postExposure);
        double[] want =
        {
            target[0] / Math.Max(1e-6, g.filter.r * exposure),
            target[1] / Math.Max(1e-6, g.filter.g * exposure),
            target[2] / Math.Max(1e-6, g.filter.b * exposure)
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
