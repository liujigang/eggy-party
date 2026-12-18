// 共用的不透明材质。不同物体的配色和高光强度来自 Shapes 写入的顶点色。
Shader "Plaza/Marshmallow" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct v2f { float4 pos:SV_POSITION; half4 col:COLOR; float3 normal:TEXCOORD0; float3 eye:TEXCOORD1; };
   v2f vert(appdata_full v) {
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.col=v.color;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.eye=_WorldSpaceCameraPos-mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
   }
   half4 frag(v2f i):SV_Target {
    // 把插值后的法线和视线重新归一化，在世界空间计算光照。
    half3 n=normalize(i.normal);
    half3 e=normalize(i.eye);
    half3 l=normalize(half3(-.55,.85,-.38));
    half d=dot(n,l);
    half3 tint=lerp(half3(.63,.65,.82),half3(.98,.97,.96),smoothstep(-.55,.83,d));
    half3 c=i.col.rgb*tint;
    // 边缘光强调轮廓。顶点色的 Alpha 只调节高光强度，不控制透明度。
    half rim=1-saturate(dot(e,n));
    c+=rim*rim*max(0,n.y+.24)*.18 + .075*pow(saturate(dot(normalize(e+l),n)),32)*i.col.a;
    // 按视点距离混入雾色，正交摄像机不应用这层远景雾。
    return half4(lerp(c,half3(.83,.93,1),smoothstep(24.,100.,length(i.eye))*.94*(1-unity_OrthoParams.w)),1);
   }
   ENDCG
  }
 }
}
