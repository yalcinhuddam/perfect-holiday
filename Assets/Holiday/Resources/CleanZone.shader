Shader "Holiday/CleanZone" {
    Properties { _Progress("Progress", Range(0,1)) = 0 }
    SubShader {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vary { float4 pos:SV_POSITION; float3 local:TEXCOORD0; };
            float _Progress;
            float4 _Center;
            Vary vert(float4 v:POSITION) {
                Vary o;
                o.pos=UnityObjectToClipPos(v);
                // Project both points before measuring distance. The center remains
                // fixed on the ground and the ring stays round at oblique angles.
                float4 center=UnityWorldToClipPos(_Center.xyz);
                float2 delta=o.pos.xy*center.w-center.xy*o.pos.w;
                float2 scale=float2(UNITY_MATRIX_P._m00,UNITY_MATRIX_P._m11);
                o.local=float3(delta/(scale*_Center.w),o.pos.w);
                return o;
            }
            float glint(float2 p) {
                float2 a=sqrt(abs(p));
                return 1-smoothstep(.48,.60,a.x+a.y);
            }
            fixed4 frag(Vary i):SV_Target {
                float2 p=i.local.xy/i.local.z;
                float r=length(p);
                float aa=max(.009,fwidth(r)*.55);
                float edge=smoothstep(.68-aa,.68+aa,r);
                float rim=smoothstep(.89-aa,.89+aa,r);
                float sweep=frac(atan2(p.x,p.y+.0001)/6.2831853+1);
                float3 white=float3(1,.993,.944);
                float3 ring=lerp(white,float3(1,.78,.08),step(sweep+.0001,_Progress));
                float3 ink=float3(.015,.43,.49);
                float3 color=lerp(float3(.025,.76,.74),ring,edge);
                color=lerp(color,ink,rim);
                float star=max(glint(p+float2(.07,.025)),glint((p-float2(.225,.225))*2.15));
                color=lerp(color,white,star);
                float alpha=lerp(.69,1,max(edge,star))*(1-smoothstep(.98-aa,.98+aa,r));
                #ifndef UNITY_COLORSPACE_GAMMA
                color=GammaToLinearSpace(color);
                #endif
                return fixed4(color,alpha);
            }
            ENDCG
        }
    }
}
