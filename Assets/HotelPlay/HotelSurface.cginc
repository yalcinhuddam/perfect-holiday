// Built-in pipeline. Keep the atlas UVs on props and project lobby materials in world units.
#include "UnityCG.cginc"
sampler2D _MainTex;
float4 _MainTex_ST;
float4 _HotelSeat;
float _HotelRoomShade;
float4 _Color, _ColorDim, _EmissionColor, _FaceColor, _OutlineColor;
float _VertexColorsEnabled, _OutlineWidth, _FaceDilate, _OutlineSoftness, _Sharpness, _TextureImpact;
struct MeshData {
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
    float4 color : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings {
    float4 pos : SV_POSITION;
    float2 uv : TEXCOORD0;
    float3 normal : TEXCOORD1;
    float3 world : TEXCOORD2;
    half4 color : COLOR;
};
Varyings HotelVertex(MeshData v) {
    UNITY_SETUP_INSTANCE_ID(v);
    Varyings o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.world = mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal = UnityObjectToWorldNormal(v.normal);
    o.uv = TRANSFORM_TEX(v.uv,_MainTex);
    o.color = v.color;
    return o;
}
half4 HotelPixel(Varyings i) : SV_Target {
    half4 tex = tex2D(_MainTex,i.uv);
    #if defined(HOTEL_SDF)
        float edge = tex.a - .5 + _FaceDilate * .5;
        float aa = max(.002, fwidth(edge)*.55 + _OutlineSoftness*.2);
        half4 ink = lerp(_OutlineColor,_FaceColor,smoothstep(-aa,aa,edge));
        ink.a *= smoothstep(-aa,aa,edge+_OutlineWidth*.5);
        return ink*i.color;
    #elif defined(HOTEL_OVERLAY)
        return half4(tex.rgb,tex.a*lerp(.34,1,_HotelRoomShade));
    #elif defined(HOTEL_ALPHA)
        return tex*i.color;
    #else
        float3 n = normalize(i.normal);
        float light = dot(n,normalize(float3(.43,.84,.32)));
        #if defined(HOTEL_WORLD)
            float3 blend = pow(abs(n),max(3.,_Sharpness));
            blend /= max(.001,blend.x+blend.y+blend.z);
            float3 w = i.world;
            tex = tex2D(_MainTex, w.zy*_MainTex_ST.xy+_MainTex_ST.zw)*blend.x
                + tex2D(_MainTex, w.xz*_MainTex_ST.xy+_MainTex_ST.zw)*blend.y
                + tex2D(_MainTex, w.xy*_MainTex_ST.xy+_MainTex_ST.zw)*blend.z;
            return half4(tex.rgb*_Color.rgb*(.80+.22*saturate(light)),1);
        #else
            half3 shade = lerp(max(.62,_ColorDim.rgb)*half3(.96,.98,1.04),1,smoothstep(-.32,.50,light));
            if (_HotelSeat.a > .5 && abs(i.uv.x-.07)<.019 && abs(i.uv.y-.72)<.055)
                tex.rgb = _HotelSeat.rgb * (i.uv.y < .72 ? .8 : 1.0);
            half3 albedo = lerp(1,tex.rgb,_TextureImpact)*_Color.rgb*lerp(1,i.color.rgb,_VertexColorsEnabled);
            return half4(albedo*shade + _EmissionColor.rgb,1);
        #endif
    #endif
}
