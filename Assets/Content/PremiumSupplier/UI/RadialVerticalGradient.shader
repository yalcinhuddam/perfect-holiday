Shader "UI/RadialVerticalGradient" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_TopColor ("Top Color", Vector) = (0.95,0.42,0.15,1)
		_MidColor ("Mid Color", Vector) = (0.78,0.25,0.58,1)
		_BottomColor ("Bottom Color", Vector) = (0.49,0.25,0.66,1)
		_MidPos ("Mid Position", Range(0.05, 0.95)) = 0.45
		_GlowColor ("Glow Color", Vector) = (1,0.7,0.3,1)
		_GlowCenter ("Glow Center (x,y)", Vector) = (0.5,0.8,0,0)
		_GlowRadius ("Glow Radius", Range(0.05, 2)) = 0.7
		_GlowPower ("Glow Power", Range(0.1, 8)) = 1.5
		_GlowStrength ("Glow Strength", Range(0, 1)) = 0.85
		_RectSize ("Rect Size (px w,h)", Vector) = (900,1483,0,0)
		_CornerRadius ("Corner Radius (px)", Float) = 58
		_RoundCorners ("Round Corners (TL,TR,BR,BL)", Vector) = (1,1,0,0)
		[HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
		[HideInInspector] _Stencil ("Stencil ID", Float) = 0
		[HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
		[HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
		[HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
		[HideInInspector] _ColorMask ("Color Mask", Float) = 15
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType"="Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;
			float4 _MainTex_ST;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct Vertex_Stage_Output
			{
				float2 uv : TEXCOORD0;
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.uv = (input.uv.xy * _MainTex_ST.xy) + _MainTex_ST.zw;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			Texture2D<float4> _MainTex;
			SamplerState sampler_MainTex;

			struct Fragment_Stage_Input
			{
				float2 uv : TEXCOORD0;
			};

			float4 frag(Fragment_Stage_Input input) : SV_TARGET
			{
				return _MainTex.Sample(sampler_MainTex, input.uv.xy);
			}

			ENDHLSL
		}
	}
}