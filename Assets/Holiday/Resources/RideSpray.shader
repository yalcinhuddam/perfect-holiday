Shader "Holiday/RideSpray" {
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent"}
        Pass {
            ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vert { float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Out vert(Vert v){
                Out o;
                o.pos=UnityObjectToClipPos(v.pos);
                o.color=v.color;
                o.uv=v.uv*2-1;
                return o;
            }
            fixed4 frag(Out i):SV_Target{
                float r=length(i.uv);
                float glow=saturate(1-r);
                float core=1-smoothstep(.21,.48,r);
                return fixed4(lerp(i.color.rgb,1,core*.67),i.color.a*(.51*glow+.49*core));
            }
            ENDCG
        }
    }
}
