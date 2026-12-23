Shader "Hanbit/TankGlass"
{
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vary { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; };
            Vary vert(float4 v:POSITION)
            {
                Vary o;
                o.pos=UnityObjectToClipPos(v);
                o.xy=v.xy*float2(length(unity_ObjectToWorld._m00_m10_m20),length(unity_ObjectToWorld._m01_m11_m21));
                return o;
            }
            fixed4 frag(Vary i):SV_Target
            {
                float u=i.xy.x+i.xy.y*.27+.1*sin(_Time.y*.5+i.xy.x);
                float sheen=pow(saturate(.5+.5*cos(1.54*u)),14);
                float beam=pow(saturate(.5+.5*cos(.84*u)),5);
                return fixed4(.24,.85,1,.048+.055*sheen+.19*beam*saturate((i.xy.y+6)/12));
            }
            ENDCG
        }
    }
}
