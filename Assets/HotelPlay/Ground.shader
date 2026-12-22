Shader "HotelPlay/Ground Mark" {
    Properties {
        _MainTex("Shadow", 2D)="white" {}
        _Color("Tint",Color)=(1,1,1,1)
        _Shape("Marker", Float)=0
        _Ring("Inner radius",Range(0,1))=0
    }
    SubShader {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #include "UnityCG.cginc"
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _MainTex;
            float4 _Color;
            float _Ring, _Shape;
            struct v2f {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            v2f vert(appdata_base v) {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy*2-1;return o;
            }
            half4 frag(v2f i):SV_Target {
                if(_Shape==4) return tex2D(_MainTex,i.uv*.5+.5)*_Color;
                float d=length(i.uv);
                float a = _Ring>0 ? smoothstep(_Ring-.028,_Ring,d)*(1-smoothstep(.96,1,d)) : 1-smoothstep(.15,1,d);
                if(_Shape>0) {
                    float2 q=abs(i.uv)-.61;
                    float sdf=length(max(q,0))+min(max(q.x,q.y),0)-.31;
                    float aa=max(.006,fwidth(sdf));
                    a=1-smoothstep(.042-aa,.042+aa,abs(sdf));
                    if(_Shape==1) a*=smoothstep(.28,.34,min(abs(i.uv.x),abs(i.uv.y)));
                    if(_Shape==3) a=1-smoothstep(-aa,aa,sdf);
                }
                return half4(_Color.rgb,_Color.a*a);
            }
            ENDCG
        }
    }
}
