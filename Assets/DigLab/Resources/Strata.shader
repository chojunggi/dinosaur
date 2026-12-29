Shader "DigLab/Strata" {
SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 struct Input { float4 color : COLOR; float3 worldPos; };
 float hash(float3 p){
    p=frac(p*.1031); p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);
 }
 void surf(Input i,inout SurfaceOutputStandard o){
    float3 p=i.worldPos;
    float sand=hash(floor(p*135))-.5;
    float grain=hash(floor(p*42))-.5;
    float bed=sin(52*p.y+sin(p.x*3)+2*sin(p.x+p.y*2)+p.z*4+grain*.4);
    o.Albedo=i.color.rgb*(1+sand*.31+grain*.14+bed*.064);
    o.Smoothness=.08;
 }
 ENDCG
}
Fallback "Diffuse"
}
