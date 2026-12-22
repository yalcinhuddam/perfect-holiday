Shader "Custom/TransparentZbufferOffZtest" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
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
