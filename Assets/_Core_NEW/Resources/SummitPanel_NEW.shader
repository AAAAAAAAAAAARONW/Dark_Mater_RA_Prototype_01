Shader "Custom/SummitPanel_NEW"
{
    // (3 Dec) The dark rounded panel behind each optics label inside the enclosure
    // (EarthSummit_NEW): alpha blended, drawn over everything just before the label's text
    // (queue 3999, the text 4000), its corners rounded by uv and _Size (width, height, corner
    // radius, in the quad's own units). In Resources so a build has it.

    Properties
    {
        _Color ("Colour", Color) = (0, 0, 0, 0.7)
        _Size ("Width, height, corner radius", Vector) = (4, 1, 0.3, 0)
    }

    SubShader
    {
        Tags { "Queue"="Overlay-1" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float4 _Size;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Size.xy;
                float2 q = abs(p) - (_Size.xy * 0.5 - _Size.z);
                float d = length(max(q, 0.0)) - _Size.z;
                float a = 1.0 - smoothstep(-fwidth(d), fwidth(d), d);
                return fixed4(_Color.rgb, _Color.a * a);
            }
            ENDCG
        }
    }
}
