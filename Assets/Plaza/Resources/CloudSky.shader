// 天空盒只绘制背景，不写入深度缓冲。
Shader "Plaza/CloudSky" {
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f {float4 pos:SV_POSITION; float3 dir:TEXCOORD0;};
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
   half4 frag(v2f i):SV_Target {
    // 用归一化视线的竖直分量混合地平线、天空和下方的颜色。
    float h=normalize(i.dir).y;
    half3 c=lerp(half3(.82,.96,1),half3(.17,.65,1),smoothstep(-.18,.38,h));
    return half4(lerp(c,half3(.38,.80,1),smoothstep(.18,.9,-h)),1);
   }
   ENDCG
  }
 }
}
