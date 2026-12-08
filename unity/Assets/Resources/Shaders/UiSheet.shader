// Every menu and HUD graphic, drawn onto the UI sheet (UiSheet.cs) in display (sRGB) units, premultiplied by its
// alpha, so see-through layers mix as Godot's 2D canvas mixes them. It stands in for Unity's UI/Default: the same
// properties, the texture taken to display units, the vertex colour left as the canvas sends it (display units,
// Canvas.vertexColorAlwaysGammaSpace), RectMask2D's clip rect and Mask's stencil.
Shader "Hidden/Slice/UiSheet"
{
    Properties
    {
        [PerRendererData] _MainTex("", 2D) = "white" {}
        _Color("", Color) = (1, 1, 1, 1)
        _StencilComp("", Float) = 8
        _Stencil("", Float) = 0
        _StencilOp("", Float) = 0
        _StencilWriteMask("", Float) = 255
        _StencilReadMask("", Float) = 255
        _ColorMask("", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #include "UiSheetUnits.hlsl"

            sampler2D _MainTex;
            float4 _MainTex_ST, _Color, _TextureSampleAdd, _ClipRect;

            struct Attributes { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.at = v.vertex.xy;
                return o;
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                c.rgb = ToDisplay(saturate(c.rgb));
                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.at, _ClipRect);
                #endif
                return float4(c.rgb * c.a, c.a);
            }
            ENDHLSL
        }
    }
}
