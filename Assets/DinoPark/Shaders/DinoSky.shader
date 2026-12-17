Shader "DinoPark/Sky"
{
    Properties { [NoScaleOffset] _Tex("Panorama", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Tex;
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.p = UnityObjectToClipPos(p); o.d = float3(-p.x, p.yz); return o; }
            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float2 uv = float2(atan2(d.z, d.x) / 6.2831853 + .5, asin(clamp(d.y, -1, 1)) / 3.14159265 + .5);
                return float4(tex2Dlod(_Tex,float4(uv,0,0)).rgb, 1);
            }
            ENDCG
        }
    }
}

