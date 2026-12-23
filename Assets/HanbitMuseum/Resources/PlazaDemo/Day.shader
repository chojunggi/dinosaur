Shader "HanbitPlaza/Day" {
Properties{_MainTex("Sky",2D)="white"{} _Mode("Mode",Float)=4}
SubShader {Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
Pass { Cull Off ZWrite Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
struct V{float4 pos:SV_POSITION;float3 d:TEXCOORD0;};
V vert(appdata_base i){V o;o.pos=UnityObjectToClipPos(i.vertex);o.d=i.vertex.xyz;return o;}
half4 frag(V i):SV_Target{
 float3 d=normalize(i.d);
 float2 uv=float2(atan2(d.z,d.x)*.159155+.5,.44+.53*max(d.y,0));
 return half4(tex2D(_MainTex,uv).rgb,1);
}
ENDCG
} } }
