Shader "UI/MonsterDisplayIdle"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)

        _MaskTex("Animation Mask", 2D) = "black" {}
        _Strength("Animation Strength", Range(0,0.05)) = 0.015
        _Speed("Animation Speed", Float) = 1.5
        _WaveScale("Wave Scale", Vector) = (0.5,1,0,0)
        _LockHeight("Platform Lock Height", Range(0,1)) = 0.3
        _UseMask("Use Animation Mask", Range(0,1)) = 0

        _StencilComp("Stencil Comparison", Float) = 8
        _Stencil("Stencil ID", Float) = 0
        _StencilOp("Stencil Operation", Float) = 0
        _StencilWriteMask("Stencil Write Mask", Float) = 255
        _StencilReadMask("Stencil Read Mask", Float) = 255
        _ColorMask("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)]
        _UseUIAlphaClip("Use Alpha Clip", Float) = 0
    }

        SubShader
        {
            Tags
            {
                "Queue" = "Transparent"
                "IgnoreProjector" = "True"
                "RenderType" = "Transparent"
                "PreviewType" = "Plane"
                "CanUseSpriteAtlas" = "False"
            }

            Stencil
            {
                Ref[_Stencil]
                Comp[_StencilComp]
                Pass[_StencilOp]
                ReadMask[_StencilReadMask]
                WriteMask[_StencilWriteMask]
            }

            Cull Off
            Lighting Off
            ZWrite Off
            ZTest[unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask[_ColorMask]

            Pass
            {
                CGPROGRAM

                #pragma vertex vert
                #pragma fragment frag
                #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
                #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

                #include "UnityCG.cginc"
                #include "UnityUI.cginc"

                struct appdata
                {
                    float4 vertex : POSITION;
                    float4 color : COLOR;
                    float2 uv : TEXCOORD0;
                };

                struct v2f
                {
                    float4 vertex : SV_POSITION;
                    float4 color : COLOR;
                    float2 uv : TEXCOORD0;
                    float4 worldPosition : TEXCOORD1;
                };

                sampler2D _MainTex;
                sampler2D _MaskTex;

                float4 _Color;
                float4 _TextureSampleAdd;
                float4 _ClipRect;

                float _Strength;
                float _Speed;
                float4 _WaveScale;
                float _LockHeight;
                float _UseMask;

                v2f vert(appdata v)
                {
                    v2f o;

                    o.worldPosition = v.vertex;
                    o.vertex = UnityObjectToClipPos(v.vertex);
                    o.uv = v.uv;
                    o.color = v.color * _Color;

                    return o;
                }

                fixed4 frag(v2f i) : SV_Target
                {
                    float2 uv = i.uv;

                    float heightMask = smoothstep(
                        _LockHeight,
                        min(_LockHeight + 0.25, 1.0),
                        uv.y
                    );

                    float textureMask = tex2D(
                        _MaskTex, uv
                    ).r;

                    float mask = lerp(
                        heightMask,
                        textureMask,
                        _UseMask
                    );

                    float time = _Time.y * _Speed;

                    float sway = sin(time);
                    float breathe = sin(time * 1.2);

                    uv.x += sway
                        * _Strength
                        * _WaveScale.x
                        * mask;

                    uv.y += breathe
                        * _Strength
                        * _WaveScale.y
                        * mask;

                    fixed4 color =
                        (tex2D(_MainTex, uv)
                        + _TextureSampleAdd)
                        * i.color;

                    #ifdef UNITY_UI_CLIP_RECT
                    color.a *= UnityGet2DClipping(
                        i.worldPosition.xy,
                        _ClipRect
                    );
                    #endif

                    #ifdef UNITY_UI_ALPHACLIP
                    clip(color.a - 0.001);
                    #endif

                    return color;
                }

                ENDCG
            }
        }
}