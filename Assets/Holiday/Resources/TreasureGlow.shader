Shader "Holiday/TreasureGlow" {
 Properties { _Star("Star phase, negative for ring",Float)=-1 }
 SubShader {
  Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
  Pass {
   ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Star;
   struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
   Varyings vert(appdata_base v){
     Varyings o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.uv=v.texcoord.xy*2-1;
     return o;
   }
   fixed4 frag(Varyings i):SV_Target {
     float2 p=i.uv;
     float r=length(p);
     float edge,glow;
     if(_Star<0){
       float gap=abs(frac(atan2(p.y,p.x)*(18.0/6.283185)+.5)-.5);
       edge=max(abs(r-.80)-.024,(gap-.316)*.28);
       glow=.66*exp2(-abs(r-.80)*19);
     }else{
       float pulse=1+.14*sin(_Time.y*4+_Star);
       float2 q=sqrt(abs(p*float2(1.23,1)));
       edge=q.x+q.y-.89*pulse;
       glow=.88*saturate(1-r)*pulse;
     }
     float aa=max(.001,fwidth(edge)*.6);
     float ink=1-smoothstep(-aa,aa,edge);
     return fixed4(1,lerp(.76,1,ink),lerp(.035,.89,ink),saturate(ink+glow));
   }
   ENDCG
  }
 }
}
