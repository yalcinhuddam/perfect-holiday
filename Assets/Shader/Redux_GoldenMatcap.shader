Shader "Redux/GoldenMatcap" {
	Properties {
		_Color ("Tint", Vector) = (1,1,1,1)
		_ColorHighlight ("Gold Highlight", Vector) = (0.99,0.98,0.73,1)
		_ColorLight ("Gold Light", Vector) = (0.98,0.92,0.35,1)
		_ColorBase ("Gold Base", Vector) = (0.98,0.78,0.01,1)
		_ColorShadow ("Gold Shadow", Vector) = (0.95,0.66,0.02,1)
		_ColorDeep ("Gold Deep Edge", Vector) = (0.87,0.41,0.16,1)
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

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
			};

			struct Vertex_Stage_Output
			{
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			float4 _Color;

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return _Color; // RGBA
			}

			ENDHLSL
		}
	}
	Fallback "VertexLit"
}