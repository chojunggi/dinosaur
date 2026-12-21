Shader "Hanbit/City" {
Properties {
    _Surfaces("Paving",2D)="white"{}
    _Market("Market",2D)="white"{}
    _Zelkova("Tree",2D)="white"{}
    _Signs("Signs",2D)="white"{}
}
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
        struct InputCity {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct OutputCity {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 norm:TEXCOORD1;float4 col:COLOR;float2 uv:TEXCOORD3;SHADOW_COORDS(2)};
        OutputCity vert(InputCity v){
            UNITY_SETUP_INSTANCE_ID(v);
            OutputCity o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.norm=UnityObjectToWorldNormal(v.normal);
            o.col=v.color;o.uv=v.uv;
            TRANSFER_SHADOW(o)
            return o;
        }
        half4 frag(OutputCity i):SV_Target {
            float3 c=surface(i.world,normalize(i.norm),i.col.rgb,i.col.a*255.,_WorldSpaceCameraPos,SHADOW_ATTENUATION(i),i.uv);
            #ifndef UNITY_COLORSPACE_GAMMA
            c=GammaToLinearSpace(c);
            #endif
            return half4(c,1);
        }
        ENDCG
    }
    Pass {
        Tags {"LightMode"="ShadowCaster"}
        ZWrite On ZTest LEqual
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex CastVert
        #pragma fragment CastFrag
        #pragma multi_compile_shadowcaster
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        sampler2D _Zelkova;
        struct ShadowInput {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct ShadowOutput {V2F_SHADOW_CASTER; float3 leaf:TEXCOORD2;};
        ShadowOutput CastVert(ShadowInput v) {
            UNITY_SETUP_INSTANCE_ID(v);
            ShadowOutput o;
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
            o.leaf=float3(v.uv,v.color.a*255.);
            return o;
        }
        float4 CastFrag(ShadowOutput i):SV_Target {
            if(abs(i.leaf.z-7.)<.5)clip(tex2D(_Zelkova,i.leaf.xy).a-.39);
            SHADOW_CASTER_FRAGMENT(i)
        }
        ENDCG
    }
}
}
