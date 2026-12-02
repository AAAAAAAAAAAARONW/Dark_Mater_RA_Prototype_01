Shader "Custom/SummitShaft_NEW"
{
    // (2 Dec) The moon's light falling in through the enclosure's slot (EarthSummit_NEW): a soft
    // slanted column of air lit by it. A closed prism, its front faces only, brighter where the
    // eye looks through more of it (face on) and fading at its silhouette, so it has no edge;
    // fading as it goes down (uv.y: 0 at the slot, 1 at the floor) and towards the camera when
    // close, so it never fills the view. Additive, under bloom. In Resources so a build has it.

    Properties
    {
        [HDR] _Color ("Colour", Color) = (0.05, 0.06, 0.08, 1)
        _Near ("Fades within this of the camera, world units", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Color;
            float _Near;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; float3 toCam : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.toCam = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(i.toCam);
                float through = pow(saturate(dot(n, v)), 2.0);
                float down = smoothstep(0.0, 0.08, i.uv.y) * pow(1.0 - i.uv.y, 0.8);
                float near = smoothstep(0.0, max(_Near, 1e-4), length(i.toCam));
                return half4(_Color.rgb * through * down * near, 1);
            }
            ENDCG
        }
    }
}
