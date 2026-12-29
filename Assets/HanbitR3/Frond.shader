Shader "Hanbit/Frond" {
Properties {
 _MainTex("Blade",2D)="white"{}
 _Relief("Normal",2D)="gray"{}
 _ORM("ORM",2D)="white"{}
 _Cutoff("Cutoff",Range(0,1))=.46
}
SubShader {
Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
Cull Off
CGPROGRAM
#pragma surface surf Standard alphatest:_Cutoff addshadow
#pragma target 3.0
sampler2D _MainTex,_Relief,_ORM;
struct Input {float2 uv_MainTex;float facing:VFACE;float4 color:COLOR;};
void surf(Input i,inout SurfaceOutputStandard o){
 float4 leaf=tex2D(_MainTex,i.uv_MainTex);
 float3 orm=tex2D(_ORM,i.uv_MainTex).rgb;
 o.Alpha=leaf.a;o.Albedo=leaf.rgb*i.color.rgb;
 o.Normal=normalize(float3(tex2D(_Relief,i.uv_MainTex).rg-.5,i.facing>0?1:-1));
 o.Smoothness=1-orm.g;o.Occlusion=orm.r;o.Emission=o.Albedo*.24;
}
ENDCG
}
}

