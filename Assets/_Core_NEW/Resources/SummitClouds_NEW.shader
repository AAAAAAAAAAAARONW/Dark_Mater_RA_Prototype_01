Shader "Custom/SummitClouds_NEW"
{
    // (2 Dec) The camanchaca: the sea of cloud that lies over the coast and up its valleys at
    // night, well below Las Campanas, which stands above it. A flat deck at _Height km in the
    // summit's frame (EarthSummit_NEW), its top lit by the moon, broken into soft billows that
    // drift slowly inland on the wind (_Wind, km a second, by _SummitTime, the wall's shared
    // clock). Thick towards the coast (_ToCoast), thinning to nothing inland; the ridges stand
    // up through it. Alpha blended, so the moonlit cloud covers the dark valleys under it.
    // Object space is the frame's km. In Resources so a build has it.

    Properties
    {
        _MoonDir ("Towards the moon (world)", Vector) = (0, 1, 0, 0)
        _MoonColor ("Moonlight", Color) = (0.5, 0.52, 0.58, 1)
        _Ambient ("Sky light", Color) = (0.05, 0.055, 0.07, 1)
        _HazeColor ("Haze far off", Color) = (0.06, 0.06, 0.08, 1)
        _HazeKm ("Haze distance, km", Float) = 30
        _KmToWorld ("World units a km (set every frame)", Float) = 1
        _ToCoast ("Towards the coast, frame (x, z), and where it starts and is full, km", Vector) = (0, 1, 2, 12)
        _Centre ("Where the summit stands, frame km (x, z)", Vector) = (0, 0, 0, 0)
        _Wind ("Drift, km a second (x, z)", Vector) = (0.02, 0.01, 0, 0)
        _Scale ("Billows a km", Float) = 0.35
        _Cover ("How much of it is cloud", Range(0, 1)) = 0.6
        _Opacity ("Opacity", Range(0, 1)) = 0.9
    }

    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _MoonDir, _MoonColor, _Ambient, _HazeColor, _ToCoast, _Centre, _Wind;
            float _HazeKm, _KmToWorld, _Scale, _Cover, _Opacity;
            float _SummitTime;   // global

            struct v2f { float4 pos : SV_POSITION; float2 km : TEXCOORD0; float3 toCam : TEXCOORD1; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.km = v.vertex.xz;
                o.toCam = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }
            float Fbm(float2 p)
            {
                float s = 0, a = 0.5;
                for (int k = 0; k < 5; k++) { s += a * Noise(p); p = p * 2.03 + 17.1; a *= 0.5; }
                return s;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 drift = _Wind.xy * _SummitTime;
                float2 p = (i.km - drift) * _Scale;
                // Billows, slowly changing shape as well as drifting.
                float n = Fbm(p + float2(0.0, _SummitTime * 0.004));
                float detail = Fbm(p * 3.1 + 7.3 - drift * _Scale * 0.5);
                float along = dot(i.km - _Centre.xy, normalize(_ToCoast.xy));
                float coast = smoothstep(_ToCoast.z, _ToCoast.w, along);
                float density = smoothstep(1.0 - _Cover, 1.0 - _Cover + 0.25, n * 0.75 + detail * 0.25 + coast * 0.25) * coast;

                // The top lit by the moon, the billows' tops brighter, their hollows in shade.
                float moonUp = saturate(normalize(_MoonDir.xyz).y);
                float shapeLight = 0.55 + 0.6 * (detail - 0.5) + 0.35 * (n - 0.5);
                float3 col = _Ambient.rgb + _MoonColor.rgb * (0.35 + 0.65 * moonUp) * saturate(shapeLight);

                float km = length(i.toCam) / max(_KmToWorld, 1e-6);
                float haze = 1.0 - exp(-km / max(_HazeKm, 1e-3));
                col = lerp(col, _HazeColor.rgb, haze);
                float fade = smoothstep(0.0, 0.5, km);   // never right in front of the camera
                return fixed4(col, density * _Opacity * fade);
            }
            ENDCG
        }
    }
}
