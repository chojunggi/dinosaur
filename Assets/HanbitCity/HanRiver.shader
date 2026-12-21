Shader "Hanbit/River" {
Properties { _Mirror ("Reflection",2D)="white" {} }
SubShader {
    Tags { "Queue"="Geometry+15" "RenderType"="Opaque" }
    Pass {
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "CityLighting.cginc"
        sampler2D _Mirror;
        float _Reflect;
        struct Vary {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float4 screen:TEXCOORD1;};
        Vary vert(float4 vertex:POSITION) {
            Vary o;
            o.pos=UnityObjectToClipPos(vertex);
            o.screen=ComputeScreenPos(o.pos);
            o.world=mul(unity_ObjectToWorld,vertex).xyz;
            return o;
        }
        half4 frag(Vary i):SV_Target {
            float2 r=ripples(i.world,_WorldSpaceCameraPos,_Time.y);
            float2 uv=i.screen.xy/i.screen.w;
            float3 reflected=tex2D(_Mirror,saturate(uv+r)).rgb;
            #ifndef UNITY_COLORSPACE_GAMMA
            reflected=LinearToGammaSpace(reflected);
            #endif
            reflected=lerp(float3(.58,.76,.855),reflected,_Reflect);
            float3 c=river(i.world,_WorldSpaceCameraPos,r,reflected);
            #ifndef UNITY_COLORSPACE_GAMMA
            c=GammaToLinearSpace(c);
            #endif
            return half4(c,1);
        }
        ENDCG
    }
}
}
