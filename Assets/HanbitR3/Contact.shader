Shader "Hidden/Hanbit/Contact" {
SubShader {
Cull Off ZWrite Off ZTest Always
Pass {
HLSLPROGRAM
#include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"
#pragma vertex VertDefault
#pragma fragment Frag
TEXTURE2D_SAMPLER2D(_MainTex,sampler_MainTex);
TEXTURE2D_SAMPLER2D(_CameraDepthTexture,sampler_CameraDepthTexture);
float4 _Ray;
float depthAt(float2 uv){
 return LinearEyeDepth(SAMPLE_TEXTURE2D(_CameraDepthTexture,sampler_CameraDepthTexture,uv).r);
}
float4 Frag(VaryingsDefault i):SV_Target {
 float2 uv=i.texcoord;
 float4 col=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
 float z=depthAt(uv);
 float shadow=0;
 [unroll] for(int j=1;j<=9;j++){
    float distance=.018*j;
    float2 offset=(_Ray.xy*float2(_ScreenParams.y/_ScreenParams.x,1)+(uv-.5)*_Ray.z)*distance/max(.12,z-_Ray.z*distance);
    float gap=z-_Ray.z*distance-depthAt(uv+offset);
    shadow=max(shadow,smoothstep(.009,.026,gap)*(1-smoothstep(.04,.105,gap))*(1-j*.075));
 }
 col.rgb*=1-_Ray.w*shadow*(1-smoothstep(8,18,z));
 return col;
}
ENDHLSL
}
}
}
