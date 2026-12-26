Shader "UI/ShapeGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _GlowColor ("Glow Color", Color) = (0.2,1,0.7,1)
        _GlowRadius ("Glow Radius (texture pixels)", Range(0,64)) = 24
        _GlowIntensity ("Glow Intensity", Range(0,5)) = 2.5
        _GlowSoftness ("Glow Softness", Range(0.5,3)) = 1.4
        [Toggle] _Pulse ("Pulse Glow", Float) = 0
        _PulseSpeed ("Pulse Speed (cycles/sec)", Range(0.1,3)) = 0.6
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            Name "UIShapeGlow"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Color, _GlowColor, _TextureSampleAdd, _ClipRect;
            float _GlowRadius, _GlowIntensity, _GlowSoftness, _Pulse, _PulseSpeed;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 mask : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                float2 pixelSize = o.vertex.w / max(abs(mul((float2x2)UNITY_MATRIX_P, _ScreenParams.xy)), float2(0.0001,0.0001));
                float4 r = clamp(_ClipRect, -2e10, 2e10);
                o.mask = float4(v.vertex.xy * 2 - r.xy - r.zw,
                    0.25 / (0.25 * float2(_UIMaskSoftnessX, _UIMaskSoftnessY) + abs(pixelSize)));
                return o;
            }
            // Coordinates outside the original sprite are transparent, not repeated.
            float4 SpriteSample(float2 uv)
            {
                float2 inside = step(0.0, uv) * step(uv, 1.0);
                float2 halfTexel = _MainTex_TexelSize.xy * 0.5;
                float4 c = tex2D(_MainTex, clamp(uv, halfTexel, 1.0-halfTexel)) + _TextureSampleAdd;
                return c * inside.x * inside.y;
            }
            float A(float2 uv) { return SpriteSample(uv).a; }
            // Eight samples per ring. Three rings approximate a blurred silhouette.
            float Ring(float2 uv, float2 d)
            {
                float2 q = d * 0.70710678;
                return (A(uv+float2(d.x,0)) + A(uv-float2(d.x,0))
                    + A(uv+float2(0,d.y)) + A(uv-float2(0,d.y))
                    + A(uv+q) + A(uv-q)
                    + A(uv+float2(q.x,-q.y)) + A(uv+float2(-q.x,q.y))) * 0.125;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 src = SpriteSample(i.uv);
                float2 d = _MainTex_TexelSize.xy * _GlowRadius;
                float blur = Ring(i.uv,d*0.30)*0.45 + Ring(i.uv,d*0.65)*0.35 + Ring(i.uv,d)*0.20;
                float pulse = lerp(1.0, 0.70 + 0.30*sin(_Time.y*_PulseSpeed*6.2831853), saturate(_Pulse));
                float glow = saturate(pow(saturate(blur), _GlowSoftness) * _GlowIntensity * pulse * _GlowColor.a);
                glow *= step(0.001, _GlowRadius);

                // Premultiplied original over the halo; opaque source pixels retain their color.
                float a = saturate(src.a);
                float halo = glow * (1.0-a);
                float4 result = float4(src.rgb * i.color.rgb * a + _GlowColor.rgb * halo, a + halo);
                result *= i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                    float2 m = saturate((_ClipRect.zw-_ClipRect.xy-abs(i.mask.xy))*i.mask.zw);
                    result *= m.x*m.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                    clip(result.a-0.001);
                #endif
                return result;
            }
            ENDCG
        }
    }
}
