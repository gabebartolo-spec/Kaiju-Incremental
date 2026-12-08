// Lays the UI sheet over the frame (UiSheet.cs): the frame is taken to display (sRGB) units, the sheet
// (premultiplied, display units) goes over it there, as Godot's 2D canvas mixes over its 3D picture, and the
// result goes back to linear for the screen. _UiFlip: the sheet is stored bottom row first.
Shader "Hidden/Slice/UiSheetOver"
{
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #include "UiSheetUnits.hlsl"

            Texture2D _UiFrame, _UiSheet;
            float _UiFlip;

            float4 Vert(uint id : SV_VertexID) : SV_POSITION
            {
                float2 uv = float2((id << 1) & 2, id & 2);
                return float4(uv * 2.0 - 1.0, 0.0, 1.0);
            }

            float4 Frag(float4 pos : SV_POSITION) : SV_Target
            {
                int2 p = int2(pos.xy);
                uint w, h;
                _UiSheet.GetDimensions(w, h);
                int2 q = _UiFlip > 0.5 ? int2(p.x, (int)h - 1 - p.y) : p;
                float4 ui = _UiSheet.Load(int3(q, 0));
                float3 frame = ToDisplay(saturate(_UiFrame.Load(int3(p, 0)).rgb));
                return float4(ToLinear(ui.rgb + frame * (1.0 - ui.a)), 1.0);
            }
            ENDHLSL
        }
    }
}
