Shader "Hanbit/Pine" {
Properties { _MainTex("Needles",2D)="white"{} _Cutoff("Clip",Float)=.47 }
SubShader {
Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"}
Cull Off
CGPROGRAM
#pragma surface surf Lambert alphatest:_Cutoff addshadow
sampler2D _MainTex;
struct Input {float2 uv_MainTex;float4 color:COLOR;};
void surf(Input i,inout SurfaceOutput o){
 float4 c=tex2D(_MainTex,i.uv_MainTex);
 o.Albedo=c.rgb*i.color.rgb*.66;o.Alpha=c.a;
 o.Emission=c.rgb*i.color.rgb*.54;
}
ENDCG
}
}
