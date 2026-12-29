Shader "Hanbit/DecemberSky" {
SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
Cull Off ZWrite Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v2f{ float4 pos:SV_POSITION;float3 d:TEXCOORD0; };
v2f vert(float4 v:POSITION){v2f o;o.pos=UnityObjectToClipPos(v);o.d=v.xyz;return o;}

float hash(float2 p){return frac(sin(dot(p,float2(41.23,69.37)))*5317.29);}
float noise(float2 p){
 float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);
 return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
}
float4 frag(v2f i):SV_Target{
 float h=saturate(normalize(i.d).y);
 float2 q=normalize(i.d).xz/max(.08,h)*3.6;
 float f=0;float amp=.5;
 for(int j=0;j<6;j++){f+=noise(q)*amp;q=q*2.04+2.7;amp*=.52;}
 float cloud=smoothstep(.52,.88,f)*.7;
 return float4(lerp(lerp(float3(.77,.89,1.05),float3(.13,.47,.96),smoothstep(0,.75,h)),float3(1,1,1),cloud),1);
}
ENDCG
}
}}

