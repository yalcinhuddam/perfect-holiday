Shader "Custom/TransparentZbufferOffRedZone" {
	Properties {
		_ZoneColor ("Zone Color", Vector) = (1,1,1,1)
		_InsideColor ("Inside Color", Vector) = (0,0,0,1)
		_ColorValue ("Color value", Float) = 0.2
		_VisibilityValue ("Visibility value", Float) = 1
	}
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex HotelVertex
            #pragma fragment HotelPixel
            #pragma multi_compile_instancing
            #define HOTEL_OVERLAY 1
            #include "Assets/HotelPlay/HotelSurface.cginc"
            ENDCG
        }
    }
}
