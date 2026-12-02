Shader "Custom/SummitSky_NEW"
{
    // The night sky over Mount Wilson at the end of the journey (EarthSummit_NEW's skybox).
    //
    // Black overhead; along the horizon the orange glow of Los Angeles, strongest towards the
    // city. Stars, and the Milky Way as a band across the sky — clumped, a dark dust lane down
    // its middle, its core brightest low over the horizon — all made here, no texture of the
    // sky. Not as it really is from Mount Wilson, where the city washes the Milky Way nearly
    // out: overhead it is clear, and only towards the horizon, and the city most, does the
    // glow swallow it. They come up with _Reveal as the camera lifts to the sky.
    //
    // The frame — up, the way to the city, the galaxy's pole and centre — is set in world
    // space by EarthSummit_NEW. The noise is QuasarNoise_NEW's, read triplanar. Stars are a
    // point per cell of a grid over directions, as wide as a pixel whatever the resolution.
    //
    // (2 Dec) Twinkle as the air makes it: next to none overhead, more towards the horizon
    // (through more air), and the brighter stars low down flickering in colour; one satellite
    // crossing slowly, steady, on a great circle (_Sat*). Driven by _SummitTime, the wall's
    // shared clock (EarthSummit_NEW sets it every frame), so every copy on the wall twinkles alike.

    Properties
    {
        [NoScaleOffset] _Noise ("Noise (QuasarNoise_NEW)", 2D) = "gray" {}
        _Up ("Up (world)", Vector) = (0, 1, 0, 0)
        _ToCity ("Towards the city, level (world)", Vector) = (0, 0, 1, 0)
        _GalPole ("Galactic pole (world)", Vector) = (1, 0, 0, 0)
        _GalA ("Towards the galactic centre (world)", Vector) = (0, 0, 1, 0)
        _GalB ("Galactic longitude 90 (world)", Vector) = (0, 1, 0, 0)
        _Reveal ("Stars and Milky Way", Range(0, 1)) = 1
        _Zenith ("Overhead", Color) = (0.003, 0.004, 0.009, 1)
        _Horizon ("At the horizon", Color) = (0.03, 0.025, 0.03, 1)
        _Ground ("Below the horizon", Color) = (0.015, 0.012, 0.012, 1)
        [HDR] _Glow ("City glow", Color) = (0.32, 0.14, 0.05, 1)
        _GlowHeight ("City glow height (sine of elevation)", Range(0.01, 0.4)) = 0.07
        [HDR] _MilkyWay ("Milky Way", Color) = (0.22, 0.21, 0.19, 1)
        _StarBrightness ("Stars", Range(0, 4)) = 1.2
        // The Magellanic Clouds, for a southern sky: direction (world) and radius (radians) in w.
        _LMC ("Large Magellanic Cloud", Vector) = (0, 1, 0, 0.075)
        _SMC ("Small Magellanic Cloud", Vector) = (0, 1, 0, 0.05)
        _Clouds ("Magellanic Clouds, times the Milky Way", Range(0, 2)) = 0
        _Twinkle ("Twinkle near the horizon", Range(0, 1)) = 0.7
        _PoleN ("North celestial pole (world)", Vector) = (0, 1, 0, 0)
        _Turn ("Sky's turn: radians a second, start time", Vector) = (0, 0, 0, 0)
        _SatP ("Satellite's circle: a point on it (world)", Vector) = (1, 0, 0, 0)
        _SatQ ("Satellite's circle: 90 degrees on (world)", Vector) = (0, 1, 0, 0)
        _Sat ("Satellite: radians a second, start, brightness, period seconds", Vector) = (0, 0, 0, 60)
        // Airglow: a faint band, green, low over the horizon, in streaks.
        [HDR] _Airglow ("Airglow", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Celestial_NEW.cginc"

            float4 _Up, _ToCity, _GalPole, _GalA, _GalB;
            float4 _Zenith, _Horizon, _Ground, _Glow, _MilkyWay;
            float _Reveal, _GlowHeight, _StarBrightness;
            float4 _LMC, _SMC, _Airglow;
            float _Clouds, _Twinkle;
            float4 _SatP, _SatQ, _Sat, _PoleN, _Turn;
            float _SummitTime;   // global: the wall's shared clock

            // A soft round cloud of stars about c.xyz, c.w radians across its middle.
            float Cloud(float3 d, float4 c)
            {
                float q = 1.0 - dot(d, c.xyz);
                return exp(-q / (c.w * c.w * 0.5));
            }

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // One star in this direction's cell of a grid scale cells to a unit, or none:
            // a disc a pixel and a bit across. Most are faint; a few are bright.
            float3 Star(float3 d, float scale, float threshold, float pixel, float e)
            {
                float3 cell = floor(d * scale);
                float3 h = Hash33(cell);
                if (h.x < threshold) return 0;
                float3 at = normalize((cell + 0.25 + 0.5 * Hash33(cell + 17.0)) / scale);
                float off = length(d - at);
                float disc = saturate(1.0 - off / (pixel * 1.3));
                float bright = 0.12 + 2.5 * pow(h.y, 8.0);
                // Twinkle: little overhead, more through the thicker air low down, faster there.
                // (the horizon itself is hidden by the haze, so it peaks some 10-25 degrees up)
                float low = 1.0 - smoothstep(0.15, 0.7, e);
                float amount = lerp(0.25, 0.9, low) * _Twinkle;
                float rate = lerp(1.5, 5.0, low) * (0.7 + 0.6 * h.z);
                float t = _SummitTime * rate + h.x * 60.0;
                float w = sin(t) * 0.6 + sin(t * 2.3 + 1.7) * 0.4;
                bright *= 1.0 + amount * w;
                // Blue-white to yellow-white; the bright ones low down flicker in colour.
                float3 tint = lerp(float3(0.75, 0.85, 1.0), float3(1.0, 0.88, 0.7), h.z);
                float flick = sin(_SummitTime * rate * 1.7 + h.y * 40.0) * low * saturate(bright - 0.6) * _Twinkle;
                tint *= float3(1.0 + 0.35 * flick, 1.0, 1.0 - 0.35 * flick);
                return tint * bright * disc * disc;
            }

            // (2 Dec) The sky turning about the celestial pole as the Earth turns, sped up as a
            // time-lapse is: the direction to look up in the still sky for this one now.
            float3 Turned(float3 d)
            {
                float a = _Turn.x * max(_SummitTime - _Turn.y, 0.0);
                if (a == 0.0) return d;
                float3 k = _PoleN.xyz;
                float c = cos(a), s = sin(a);
                return d * c + cross(k, d) * s + k * dot(k, d) * (1.0 - c);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 up = _Up.xyz;
                float e = dot(d, up);
                float3 level = normalize(d - up * e + 1e-5);
                float toCity = dot(level, _ToCity.xyz) * 0.5 + 0.5;

                // The sky's own colour, and the city's glow along the horizon.
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb, smoothstep(0.0, 0.5, e));
                sky += _Glow.rgb * exp(-max(e, 0.0) / _GlowHeight) * (0.25 + 0.75 * pow(toCity, 2.5));
                // Airglow: a band some ten degrees up, in faint streaks, over the whole horizon.
                float glowBand = exp(-pow((e - 0.16) / 0.1, 2.0)) * smoothstep(0.0, 0.04, e);
                sky += _Airglow.rgb * glowBand * (0.55 + 0.9 * Triplanar(float3(level.x * 2.0, e * 9.0, level.z * 2.0)).r) * _Reveal;
                sky = lerp(sky, _Ground.rgb, smoothstep(0.0, -0.06, e));

                // How much of the sky shows through: none at the horizon, the city's side least.
                float clear = smoothstep(0.0, 0.22, e) * (1.0 - 0.5 * pow(toCity, 3.0) * exp(-max(e, 0.0) / 0.25));
                clear *= _Reveal;

                // The Milky Way (22 Nov, redone: the first had blotches and dark veins). A smooth
                // band, wider towards the centre, with the bulge there; brighter star clouds in it,
                // from noise of several octaves, smooth, not the texture's cells; the Great Rift's
                // dark dust a little off its middle, ragged, strongest towards the centre, and
                // fainter dust in filaments; blue-white along the arms, gold at the core, the
                // dust reddening what it does not hide; a few pink knots of glowing gas.
                float3 sd = Turned(d);
                float b = dot(sd, _GalPole.xyz);
                float l = atan2(dot(sd, _GalB.xyz), dot(sd, _GalA.xyz));
                float nearCore = exp(-l * l / (0.9 * 0.9));
                float width = 0.085 + 0.075 * nearCore;
                float band = exp(-b * b / (2.0 * width * width));
                float bulge = exp(-(l * l) / (2.0 * 0.28 * 0.28) - (b * b) / (2.0 * 0.15 * 0.15));
                float f1 = Triplanar(sd * 2.3).r, f2 = Triplanar(sd * 5.1 + 3.7).g, f3 = Triplanar(sd * 11.3 + 7.1).b, f4 = Triplanar(sd * 23.0 + 1.3).a;
                float fbm = f1 * 0.5 + f2 * 0.27 + f3 * 0.15 + f4 * 0.08;
                float starClouds = smoothstep(0.3, 0.72, fbm);
                float glowMW = band * (0.3 + 0.95 * starClouds) + bulge * 1.7 * (0.7 + 0.5 * starClouds);
                float riftAt = 0.012 + 0.03 * (f2 - 0.5);
                float rift = exp(-pow((b - riftAt) / (0.026 + 0.02 * nearCore), 2.0)) * smoothstep(0.3, 0.65, f3 * 0.7 + f1 * 0.5) * smoothstep(2.0, 0.7, abs(l));
                float filaments = smoothstep(0.58, 0.82, Triplanar(sd * 8.0 + 11.0).r * 0.6 + f4 * 0.4) * band;
                float dust = saturate(rift * 0.85 + filaments * 0.4);
                float grain = 0.8 + 0.4 * f4 + 0.35 * (Triplanar(sd * 60.0).a - 0.5);
                float mw = glowMW * (1.0 - dust) * grain;
                float3 tint = lerp(float3(0.78, 0.86, 1.0), float3(1.1, 0.9, 0.64), saturate(nearCore * 0.55 + bulge));
                tint = lerp(tint, tint * float3(1.06, 0.84, 0.68), dust * 0.6);
                float light = dot(_MilkyWay.rgb, float3(0.3, 0.59, 0.11)) * 1.25;
                sky += tint * light * mw * clear;
                float knot = smoothstep(0.8, 0.93, Triplanar(sd * 17.0 + 4.4).g) * band * (1.0 - dust);
                sky += float3(0.9, 0.33, 0.45) * light * 0.55 * knot * clear;

                // The Magellanic Clouds: two fuzzy patches off the band, the Large one brighter.
                if (_Clouds > 0.0)
                {
                    float knots = 0.5 + 0.8 * saturate(Triplanar(sd * 23.0).g * 1.3 - 0.15);
                    float clouds = (Cloud(sd, _LMC) + 0.6 * Cloud(sd, _SMC)) * knots * grain;
                    sky += _MilkyWay.rgb * _Clouds * clouds * clear;
                }

                // Stars: a sparse bright layer, and a fine one thickest along the band.
                float pixel = max(length(fwidth(d)), 1e-5);
                float3 stars = Star(sd, 140.0, 0.9, pixel, e) + Star(sd, 330.0, lerp(0.985, 0.88, band), pixel, e) * 0.5;
                sky += stars * _StarBrightness * clear;

                // A satellite: a steady point gliding along its circle, in sight for part of each
                // period (sunlit), easing in and out as it leaves and enters the Earth's shadow.
                if (_Sat.z > 0.0)
                {
                    float st = fmod(max(_SummitTime - _Sat.y, 0.0), _Sat.w);
                    float a = st * _Sat.x;
                    float3 at = normalize(cos(a) * _SatP.xyz + sin(a) * _SatQ.xyz);
                    float lit = smoothstep(0.0, 3.0, st) * smoothstep(_Sat.w * 0.6, _Sat.w * 0.6 - 3.0, st);
                    float off = length(d - at);
                    sky += float3(0.95, 0.95, 1.0) * _Sat.z * lit * saturate(1.0 - off / (pixel * 1.6)) * clear;
                }

                return fixed4(sky, 1.0);
            }
            ENDCG
        }
    }

    FallBack Off
}
