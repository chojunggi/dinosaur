Shader "DinoPark/Unlit"
{
    Properties
    {
        [HDR] _BaseColor("Color", Color) = (1,1,1,1)
        [Toggle(_)] _VertexColor("Use vertex colors", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float _VertexColor;
            CBUFFER_END
            float4 _ParkFogColor;
            struct A { float4 p : POSITION; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float z : TEXCOORD0; };
            V vert(A v)
            {
                V o; float3 ws = mul(unity_ObjectToWorld,v.p).xyz;
                o.p = UnityWorldToClipPos(ws);
                o.z = (-mul(UNITY_MATRIX_V,float4(ws,1)).z);
                o.c = _BaseColor * float4(lerp(1, v.c.rgb, _VertexColor), 1);
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float z = i.z * _ParkFogColor.a;
                return float4(LinearToGammaSpace(lerp(_ParkFogColor.rgb, i.c.rgb, exp(-z * z))), i.c.a);
            }
            ENDCG
        }
    }
}

