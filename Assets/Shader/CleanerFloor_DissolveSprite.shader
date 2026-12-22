Shader "CleanerFloor/DissolveSprite" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Vector) = (1,1,1,1)
		_Progress ("Progress", Range(0, 1)) = 0
		_EdgeWidth ("Edge Width", Range(0.005, 0.5)) = 0.06
		_EdgeTint ("Edge Tint", Vector) = (0.72,0.62,0.5,1)
		_NoiseScale ("Noise Scale (world)", Float) = 3.5
		_NoiseWeight ("Noise Weight", Range(0, 1)) = 0.45
		_DirectionWeight ("Approach Weight", Range(0, 1)) = 0.4
		_HeightWeight ("Height Weight", Range(0, 1)) = 0
		_RankTop ("Rank Top (stretched to 1)", Range(0.5, 1)) = 1
		_Center ("Cluster Centre (world xz)", Vector) = (0,0,0,0)
		_Approach ("Approach Direction (world xz)", Vector) = (0,0,1,0)
		_Radius ("Cluster Radius", Float) = 1.5
		_Seed ("Seed", Float) = 0
		_DepthBias ("Depth Bias (units toward camera)", Float) = 0
		[Toggle(_FILM_COVER)] _FilmCover ("Stepped Film Cover", Float) = 0
		_CoverThreshold ("Film Cover Threshold (per renderer)", Float) = -1
		_TopThreshold ("Film Top Layer Threshold (per renderer)", Float) = -1
		[Toggle(_DIRT_MASK)] _DirtMaskOn ("Area Dirt Mask", Float) = 0
		[PerRendererData] _DirtMask ("Dirt Mask (r: dirt, g: shade)", 2D) = "white" {}
		_DirtMaskRect ("Dirt Mask Rect (origin xz, 1 / size xz)", Vector) = (0,0,1,1)
		_DirtMaskWarp ("Dirt Mask Warp (world)", Float) = 0.6
		_DirtFade ("Dirt Fade (per renderer)", Float) = 1
		_DirtShade0 ("Dirt Shade Easy", Vector) = (1,1,1,1)
		_DirtShade1 ("Dirt Shade Medium", Vector) = (1,1,1,1)
		_DirtShade2 ("Dirt Shade Hard", Vector) = (1,1,1,1)
		[PerRendererData] _FilmNoiseA ("Film Noise (island, top, ragged, mask warp)", 2D) = "gray" {}
		[PerRendererData] _FilmNoiseB ("Film Noise (spots, mottle)", 2D) = "gray" {}
		_FilmNoiseRect ("Film Noise Rect (origin xz, 1 / size xz)", Vector) = (0,0,1,1)
		[PerRendererData] _FilmGrain ("Film Grain (grain, specks)", 2D) = "gray" {}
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
			float4 _Color;

			struct Fragment_Stage_Input
			{
				float2 uv : TEXCOORD0;
			};

			float4 frag(Fragment_Stage_Input input) : SV_TARGET
			{
				return _MainTex.Sample(sampler_MainTex, input.uv.xy) * _Color;
			}

			ENDHLSL
		}
	}
	Fallback "Sprites/Default"
}