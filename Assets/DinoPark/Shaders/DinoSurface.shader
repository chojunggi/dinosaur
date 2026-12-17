Shader "DinoPark/Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor][HDR] _BaseColor("Color", Color) = (1,1,1,1)
        _Roughness("Roughness", Range(0,1)) = .83
        _Bump("Bump", Float) = 0
        [Toggle(_)] _VertexColor("Use vertex colors", Float) = 0
        [KeywordEnum(Lit, Skin, Whale, Upload)] _Kind("Kind", Float) = 0
        [Toggle(_VIEWMODEL)] _ViewModel("First-person hands lighting", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [HideInInspector] _Skin("Skin", Vector) = (1.13,.016,1.53,0)
        [HideInInspector] _SkinShade("Skin shade", Vector) = (1,0,1,0)
        [HideInInspector] _WhaleOffset("Whale offset", Vector) = (0,0,0,0)
        [HideInInspector] _Bend("Bend", Vector) = (0,1,0,0)
        [HideInInspector] _Tail("Tail", Vector) = (0,0,0,0)
        [HideInInspector] _Rig("Rig", Vector) = (0,0,0,0)
        [HideInInspector] _RigRange("Rig range", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="ForwardBase" }
            
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex BaseVertex
            #pragma fragment ForwardFragment
            #pragma shader_feature_local _KIND_LIT _KIND_SKIN _KIND_WHALE _KIND_UPLOAD
            #pragma shader_feature_local_fragment _VIEWMODEL
            #pragma multi_compile_fwdbase
            #include "DinoForward.hlsl"
            ENDCG
        }
        Pass {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex cast
            #pragma fragment shadow
            #pragma target 3.5
            #pragma multi_compile_shadowcaster
            #pragma shader_feature_local _KIND_LIT _KIND_SKIN _KIND_WHALE _KIND_UPLOAD
            #include "DinoCommon.hlsl"
            float4 cast(Attributes v):SV_POSITION { return UnityApplyLinearShadowBias(BaseVertex(v).positionCS); }
            float4 shadow():SV_Target{return 0;}
            ENDCG
        }
    }
}