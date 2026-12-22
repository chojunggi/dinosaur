Shader "Hidden/Hanbit/ExplorerLens"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Focus;
            float4 _MainTex_TexelSize;
            half4 frag(v2f_img i) : SV_Target
            {
                float2 center=_Focus.xy;
                #if UNITY_UV_STARTS_AT_TOP
                if(_MainTex_TexelSize.y<0) center.y=1-center.y;
                #endif
                float2 v=i.uv-center;
                float dist=length(v*float2(_Focus.z,1))/min(1.,_Focus.z);
                half4 c=tex2D(_MainTex,i.uv);
                if(_Focus.w<.5)
                {
                    float a=1-smoothstep(.095,.285,dist);
                    c.rgb=c.rgb*lerp(.23,1.32,a)+a*half3(.059,.048,.023);
                }
                else
                {
                    half3 enlarged=tex2D(_MainTex,center+v/_Focus.w).rgb;
                    c.rgb=lerp(enlarged,c.rgb,smoothstep(.178,.181,dist));
                    c.rgb=lerp(c.rgb,half3(1,.72,.28),1-smoothstep(.002,.005,abs(dist-.18)));
                }
                return c;
            }
            ENDCG
        }
    }
}
