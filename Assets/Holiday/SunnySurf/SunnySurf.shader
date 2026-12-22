Shader "Holiday/SunnySurf" {
 Properties { _MainTex("Aloha print",2D)="white"{} }
 SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 col:COLOR; float2 uv:TEXCOORD0; };
 struct Vary { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float2 uv:TEXCOORD1; float4 col:COLOR; };
 sampler2D _MainTex;
 Vary vert(Input v){
   Vary o;o.pos=UnityObjectToClipPos(v.vertex);
   o.n=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal));
   o.col=v.col;o.uv=v.uv;return o;
 }
 fixed4 frag(Vary p):SV_Target{
   float3 n=normalize(p.n);
   float3 base=p.col.rgb;
   float kind=floor(p.col.a*255+.5);
   float printMask=tex2D(_MainTex,p.uv).r;
   if(kind>3.5)base=lerp(base,float3(1,.964,.90),printMask);
   float key=saturate(dot(n,float3(-.46,.78,.43))*.72+.44);
   float rim=pow(1-saturate(n.z),3);
   float3 rgb=base*lerp(float3(.65,.57,.62),float3(1.1,1.08,1.05),key);
   rgb+=float3(.085,.062,.041)*rim;
   float shine=pow(saturate(dot(n,normalize(float3(-.28,.49,.86)))),20);
   rgb+=.068*shine;
   if(kind==1){
     float2 uv=p.uv*float2(126.,3.);
     float fade=1-saturate(.5*length(fwidth(uv)));
     rgb+=fade*(.021*cos(uv.x*3.14+uv.y)+.016*sin(uv.x*5+uv.y*1.57))+.048*shine;
   }
   if(kind==2)rgb=base*lerp(.53,1.24,saturate(n.y+.32))+.108*shine;
   if(kind==3)rgb=base;
   #ifndef UNITY_COLORSPACE_GAMMA
   rgb=GammaToLinearSpace(rgb);
   #endif
   return fixed4(rgb,1);
 }
 ENDCG
 }
 }
}
