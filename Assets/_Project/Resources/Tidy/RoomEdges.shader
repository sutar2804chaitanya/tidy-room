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
                // A tablet can expose more than a quarter of a room beyond the
                // painting. Stretching the last few texels distorts furniture.
                float2 p = (i.texcoord * 2 - 1) * _Extent.xy;
                float side = abs(p.x) - 1;
                if (side > 0)
                {
                    // Match the warm timber palette outside the playable area.
                    float light = .76 + .24 * saturate(side * 10);
                    fixed3 surround = lerp(fixed3(.39,.235,.17),fixed3(.69,.46,.30),i.texcoord.y);
                    fixed alpha = i.color.a;
                    return fixed4(surround * light * alpha, alpha);
                }
                // Only extend the spare ceiling and floor beyond the play field.
                const float edge = .68;
                float margin = saturate((abs(p.y) - edge) / (_Extent.y - edge));
                i.texcoord = .5 + .5 * float2(p.x,sign(p.y)*(min(abs(p.y),edge)+margin*(1-edge)));
                return SpriteFrag(i);
            }
            ENDCG
        }
    }
}
