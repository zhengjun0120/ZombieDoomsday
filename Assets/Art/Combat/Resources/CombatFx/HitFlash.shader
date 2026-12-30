Shader "ZombieDoomsday/HitFlash"
{
    Properties { [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(v.vertex);
                output.uv = v.texcoord;
                return output;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                return fixed4(0.94, 0.96, 1.0, tex2D(_MainTex, input.uv).a);
            }
            ENDCG
        }
    }
}
