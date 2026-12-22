Shader "Tidy/LockedPhoto"
{
    Properties
    {
        [PerRendererData] _MainTex ("Photo", 2D) = "white" {}
        [HideInInspector] _Stencil ("Ref", Float) = 0
        [HideInInspector] _StencilComp ("Comparison", Float) = 8
        [HideInInspector] _StencilOp ("Op", Float) = 0
        [HideInInspector] _StencilWriteMask ("Write mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Read mask", Float) = 255
        [HideInInspector] _ColorMask ("Colour mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp]
            ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask]
        }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float4 _ClipRect;
            struct Photo
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                fixed4 color : COLOR;
            };
            Photo vert(appdata_full v)
            {
                Photo o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.local=v.vertex.xy;
                o.color=v.color;
                o.uv=v.texcoord.xy;
                return o;
            }
            fixed4 frag(Photo i) : SV_Target
            {
                fixed4 c=tex2D(_MainTex,i.uv);
                fixed grey=.14+.76*dot(c.rgb,fixed3(.299,.587,.114));
                #ifdef UNITY_UI_CLIP_RECT
                    c.a*=UnityGet2DClipping(i.local,_ClipRect);
                #endif
                return fixed4(grey,grey,grey,c.a)*i.color;
            }
            ENDCG
        }
    }
}
