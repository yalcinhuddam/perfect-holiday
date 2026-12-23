Shader "Holiday/Lagoon" {
 Properties {
    _MainTex ("R caustics   GB flow   A sand", 2D) = "white" {}
    [HideInInspector] _WestReserve ("West shore", Vector) = (0,0,0,0)
    [HideInInspector] _Lobby ("Lobby", Vector) = (0,0,0,0)
    [HideInInspector] _OuterLeft ("Left", Vector) = (0,0,0,0)
    [HideInInspector] _OuterRight ("Right", Vector) = (0,0,0,0)
    [HideInInspector] _Coral ("Coral", Vector) = (0,0,0,0)
    [HideInInspector] _Rows ("Room rows", Vector) = (0,0,0,0)
    [HideInInspector] _SupplyWing ("Supply wing", Vector) = (0,0,0,0)
 }
 SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma target 3.0
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 _Lobby, _Rows, _Coral, _SupplyWing;
  float4 _WestReserve,_OuterLeft,_OuterRight;
  struct v2f { float4 pos:SV_POSITION; float2 p:TEXCOORD0; };
  v2f vert(appdata_base v){
      v2f o;
      o.pos=UnityObjectToClipPos(v.vertex);
      o.p=mul(unity_ObjectToWorld,v.vertex).xz;
      return o;
  }

  float edge(float2 position,float2 extent){
      float2 q=abs(position)-extent;
      return length(max(q,0))+min(0,max(q.x,q.y))-1.76;
  }
  float2 turn(float2 p){return float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);}
  float3 terrain(float2 p){
      float time=_Time.y;
      float2 drift=tex2D(_MainTex,p*.066).gb-.5;
      float2 detail=tex2D(_MainTex,turn(p)*.215).gb-.5;
      float sd=min(edge(p-_Lobby.xy,_Lobby.zw),edge(p-_Rows.xy,_Rows.zw));
      sd=min(sd,edge(p-_OuterLeft.xy,_OuterLeft.zw));
      sd=min(sd,edge(p-_OuterRight.xy,_OuterRight.zw));
      sd=min(sd,edge(p-_Coral.xy,_Coral.zw));
      sd=min(sd,edge(p-_SupplyWing.xy,_SupplyWing.zw));
      sd=min(sd,edge(p-_WestReserve.xy,_WestReserve.zw));
      sd+=.92*drift.x+.24*detail.y+.17*sin(1.65*p.x+1.19*p.y)+.087*sin(2.39*p.x-2.27*p.y);

      // Warm powdery sand, darker where the waves have just receded.
      float fine=tex2D(_MainTex,p*.146).a-.5;
      float grit=tex2D(_MainTex,p*.056).a-.5;
      float dune=saturate(.5+drift.y*.46+detail.x*.21+.12*sin(p.x*1.17+p.y*.32));
      float3 sand=lerp(float3(1,.778,.506),float3(1,.912,.748),dune);
      sand+=.071*fine+.04*grit+.018*detail.y;
      sand+=.06*smoothstep(.265,.37,grit)-.057*smoothstep(.27,.4,-grit);
      sand*=1-float3(.02,.076,.102)*smoothstep(-.83,-.18,sd);
      UNITY_BRANCH if(sd<-1.14) return sand;

      // Distort two independent moving light patterns. Mip filtering softens
      // distant highlights as the camera tilts and pans.
      float2 w=p+.26*drift+.038*detail;
      float2 flow=tex2D(_MainTex,w*.063+time*float2(.013,.009)).gb-.5;
      float2 uv=w*float2(.084,.072)+flow*.045;
      float cell=tex2D(_MainTex,uv+time*float2(.004,.002)).r;
      float secondary=tex2D(_MainTex,turn(uv)*1.67-time*float2(.003,.008)).r;
      float caustic=cell*.78+secondary*.25;
      float3 sea=lerp(float3(.47,.957,.855),float3(.024,.826,.799),smoothstep(-.14,2.86,sd));
      sea=lerp(sea,float3(.005,.659,.787),smoothstep(2.6,11,sd));
      sea=lerp(sea,float3(.008,.56,.737),smoothstep(10,32,sd));
      float depth=smoothstep(3,34,sd);
      sea+=(float3(.125,.162,.133)*(flow.x+flow.y)+.046*drift.y)*(1-.65*depth);
      float visible=(1-.91*depth)*smoothstep(-.2,1.2,sd);
      sea+=float3(.54,.43,.39)*caustic*visible*saturate(.64+flow.y);
      // A broad band of sun glints across ripples to the left of the view.
      float2 ripple=tex2D(_MainTex,w*float2(.19,.62)+flow*.08+float2(-.018,.045)*time).gb-.5;
      float sunX=(p.x-_WorldSpaceCameraPos.x)/max(8,length(_WorldSpaceCameraPos.xz-p));
      float sunBand=1-smoothstep(.01,.175,abs(sunX+.24+.03*flow.y));
      float glitter=smoothstep(.168,.34,ripple.x+.38*ripple.y+.31*flow.y);
      float sparkle=smoothstep(.65,.93,caustic+.32*ripple.x);
      sea+=float3(1,.9,.64)*((sunBand*1.18+.036)*glitter+.61*sparkle)*visible;
      sea+=float3(.53,.34,.14)*sunBand*saturate(.33+flow.y+ripple.x*.5)*visible;

      // The swash advances over the wet sand, leaving small broken foam trails.
      float phase=.17*sin(time*1.47+drift.x*4.9)+.068*sin(time*2.36+p.y*2.5+p.x);
      float2 flecks=tex2D(_MainTex,p*.61+flow*.14-time*.005).gb-.5;
      float lineDist=sd+phase+.24*flecks.x+.082*detail.x;
      float3 col=lerp(sand,sea,smoothstep(-.31,.76,lineDist));
      float foam=(1-smoothstep(.014,.17+.19*flecks.y,abs(lineDist+.18)))*.94;
      foam+=smoothstep(.16,.74,caustic+flecks.x*.72+.32*ripple.y)*(1-smoothstep(.0,.84,abs(lineDist-.11)));
      foam+=.52*(1-smoothstep(.012,.105,abs(lineDist-.267+flow.x*.26+flecks.y*.22)));
      return lerp(col,float3(1,.998,.948),saturate(foam));
  }
  fixed4 frag(v2f v):SV_Target{
      float3 rgb=terrain(v.p);
      #ifndef UNITY_COLORSPACE_GAMMA
       rgb=GammaToLinearSpace(rgb);
      #endif
      return fixed4(rgb,1);
  }
  ENDCG
 }
 }
}
