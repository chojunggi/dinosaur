Shader "Hanbit/Strata" {
Properties { _MainTex("Rock",2D)="white"{} }
SubShader {
CGPROGRAM
#pragma surface surf Lambert
struct Input {float3 worldPos; float3 worldNormal;};
sampler2D _MainTex;
void surf(Input i,inout SurfaceOutput o){
 float3 p=i.worldPos*.34;
 float3 w=pow(abs(i.worldNormal),4);
 w/=max(.001,w.x+w.y+w.z);
 half3 c=tex2D(_MainTex,p.zy).rgb*w.x+tex2D(_MainTex,p.xz).rgb*w.y+tex2D(_MainTex,p.xy).rgb*w.z;
 o.Albedo=c*(.68+.38*tex2D(_MainTex,p.xz*.28+p.y*.13).r)*lerp(.56,1,saturate(i.worldPos.y*2));
 o.Emission=o.Albedo*.085;
}
ENDCG
}
Fallback "Diffuse"
}
