Shader "Unlit/WorldAlign" {
	Properties {
		_Color ("Tint", Vector) = (0,0,0,1)
		_MainTex ("Texture", 2D) = "white" {}
		_LightAtt ("Light Att", Range(0, 1)) = 0.5
		_LightPower ("Light Power", Range(0, 10)) = 0.5
		_Sharpness ("Blend sharpness", Range(1, 64)) = 1
	}
    SubShader {
        Tags { "RenderType"="Opaque" }
        Pass {
            CGPROGRAM
            #pragma vertex HotelVertex
            #pragma fragment HotelPixel
            #pragma multi_compile_instancing
            #define HOTEL_WORLD 1
            #include "Assets/HotelPlay/HotelSurface.cginc"
            ENDCG
        }
    }
}
