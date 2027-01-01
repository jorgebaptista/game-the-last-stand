Shader "Last Stand/Jottun King"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment King
            #include "UnitySprites.cginc"

            fixed4 King(v2f input) : SV_Target
            {
                half4 c = SampleSpriteTexture(input.texcoord);
                // Remap the navy skin and silver horns across the original hand-drawn frames.
                half skin = smoothstep(.015, .07, c.b - c.r);
                half horns = smoothstep(.18, .32, min(c.r, min(c.g, c.b)));
                half eyes = smoothstep(.12, .32, c.g - c.r);
                c.rgb = lerp(c.rgb, c.b * half3(2.85, .62, .60), skin);
                c.rgb = lerp(c.rgb, c.r * half3(1.50, 1.12, .36), horns);
                c.rgb = lerp(c.rgb, half3(1, .9, .40), eyes);
                c *= input.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
