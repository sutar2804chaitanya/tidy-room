Shader "Tidy/RoomEdges"
{
    Properties
    {
        [PerRendererData] _MainTex ("Room", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Extent ("Extent", Vector) = (1,1,0,0)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment RoomFrag
            #include "UnitySprites.cginc"
            float4 _Extent;
            fixed4 RoomFrag(v2f i) : SV_Target
            {
                // Extend only the edges of this full-texture sprite. Furniture
                // and drop points in the central 70% x 54% keep their scale.
                float2 p = (i.texcoord * 2 - 1) * _Extent.xy;
                const float2 edge = float2(.70, .54);
                float2 margin = saturate((abs(p) - edge) / (_Extent.xy - edge));
                i.texcoord = .5 + .5 * sign(p) * (min(abs(p), edge) + margin * (1 - edge));
                return SpriteFrag(i);
            }
            ENDCG
        }
    }
}
