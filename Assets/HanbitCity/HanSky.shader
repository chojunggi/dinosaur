Shader "Hanbit/Sky" {
Properties { _Clouds("Sky",2D)="white"{} }
SubShader {
    Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
    Cull Off ZWrite Off
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "CityLighting.cginc"
        struct Vary {float4 pos:SV_POSITION; float3 dir:TEXCOORD0;};
        Vary vert(float4 vertex:POSITION){
            Vary o;
            o.pos=UnityObjectToClipPos(vertex);
            o.dir=vertex.xyz;
            return o;
        }
        half4 frag(Vary i):SV_Target {
            float3 c=daylight(normalize(i.dir));
            #ifndef UNITY_COLORSPACE_GAMMA
            c=GammaToLinearSpace(c);
            #endif
            return half4(c,1);
        }
        ENDCG
    }
}
}
