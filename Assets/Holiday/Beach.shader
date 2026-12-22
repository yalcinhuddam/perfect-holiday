Shader "Holiday/Sun" {
 SubShader {
  Tags { "RenderType"="Opaque" }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
   struct Varyings {
    float4 pos:SV_POSITION;
    half3 normal:TEXCOORD0;
    half4 pigment:COLOR;
    float3 local:TEXCOORD1;
    half3 view:TEXCOORD2;
   };
   Varyings vert(Input v) {
    Varyings o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.local=v.vertex.xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.view=WorldSpaceViewDir(v.vertex);
    o.pigment=v.color;
    return o;
   }
   // Hand-coloured finishes, independent of the scene lights.
   fixed4 frag(Varyings i):SV_Target {
    half3 n=normalize(i.normal),v=normalize(i.view);
    half3 light=half3(-.555,.804,-.208);
    half diffuse=saturate(.30+.78*dot(n,light));
    half rim=pow(1-saturate(dot(n,v)),3);
    half spec=saturate(dot(normalize(light+v),n));
    half3 c=i.pigment.rgb;
    half finish=floor(i.pigment.a*255+.5);
    if(finish==1 || finish==3){
      float2 p=finish==1?i.local.xz:i.local.zx;
      float a=(p.y+i.local.y*.48)*100+sin(p.x*5+p.y*13)*1.4;
      half detail=saturate(1.5-fwidth(a)*.28);
      c*=1+detail*(.026*sin(a)+.018*sin(a*.52))+.022*sin(.18*a);
    }
    c*=lerp(half3(.66,.56,.59),half3(1.06,1.03,1),diffuse);
    c+=half3(.065,.037,.022)*(1-diffuse);
    c+=(.08+.14*diffuse)*rim*half3(1,.92,.71);
    c+=half3(1,.92,.78)*(finish==2?.56*pow(spec,36):.095*pow(spec,15));
    return fixed4(c,1);
   }
   ENDCG
  }
 }
}
