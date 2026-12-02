Shader "Custom/SummitDust_NEW"
{
    // (2 Dec) Dust drifting in the moon's light inside the enclosure (EarthSummit_NEW): each mote
    // four corners of one quad at the same centre (the vertex), its corner in uv (-1 to 1) and a
    // seed in uv2.x; turned to the camera and drifted slowly here, so nothing runs on the CPU.
    // Additive, faint, twinkling as it turns; fading close to the camera. In Resources.

    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.5, 0.55, 0.65, 1)
        _Size ("Mote size, object units", Float) = 0.025
        _Drift ("Drift, object units", Float) = 0.4
        _Near ("Fades within this of the camera, world units", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            float _Size, _Drift, _Near;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float bright : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                float s = v.uv2.x * 97.13;
                float t = _Time.y * 0.07;
                float3 drift = float3(sin(t + s), sin(t * 0.7 + s * 1.7) * 0.6 - frac(t * 0.05 + s) * 0.5, cos(t * 0.8 + s * 2.3)) * _Drift;
                float3 centre = mul(unity_ObjectToWorld, float4(v.vertex.xyz + drift, 1)).xyz;
                float scale = length(unity_ObjectToWorld[0].xyz);
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float3 world = centre + (right * v.uv.x + up * v.uv.y) * _Size * scale;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.uv = v.uv;
                float d = length(_WorldSpaceCameraPos - centre);
                o.bright = (0.55 + 0.45 * sin(_Time.y * 1.3 + s * 5.0)) * smoothstep(0.0, max(_Near, 1e-4), d);
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float r = dot(i.uv, i.uv);
                float a = exp(-r * 4.0) * saturate(1.0 - r);
                return half4(_Color.rgb * a * i.bright, 1);
            }
            ENDCG
        }
    }
}
