Shader "Hanbit/City" {
SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
        Tags { "LightMode"="ForwardBase" }
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
        #include "UnityCG.cginc"
        #include "AutoLight.cginc"
        #include "CityLighting.cginc"
        struct InputCity {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct OutputCity {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 norm:TEXCOORD1;float4 col:COLOR;SHADOW_COORDS(2)};
        OutputCity vert(InputCity v){
            UNITY_SETUP_INSTANCE_ID(v);
            OutputCity o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.norm=UnityObjectToWorldNormal(v.normal);
            o.col=v.color;
            TRANSFER_SHADOW(o)
            return o;
        }
        half4 frag(OutputCity i):SV_Target {
            float3 c=surface(i.world,normalize(i.norm),i.col.rgb,i.col.a*255.,_WorldSpaceCameraPos,SHADOW_ATTENUATION(i));
            #ifndef UNITY_COLORSPACE_GAMMA
            c=GammaToLinearSpace(c);
            #endif
            return half4(c,1);
        }
        ENDCG
    }
    UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
}
