// 在透明平面上绘制接触阴影，使用透明度混合并关闭深度写入。
Shader "Plaza/SoftShadow" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
   // 将纹理中心移到原点，再用距离平方平滑衰减透明度，省去阴影纹理采样。
   v2f vert(appdata_base v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy*2-1;return o;}
   half4 frag(v2f i):SV_Target {return half4(.12,.17,.39,.33*(1-smoothstep(.20,1.,dot(i.uv,i.uv))));}
   ENDCG
  }
 }
}
