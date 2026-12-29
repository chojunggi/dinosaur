Shader "Hanbit/R3 Exhibit Stone" {
Properties { _MainTex("Veining",2D)="gray"{} }
SubShader {
CGPROGRAM
#pragma target 3.0
#pragma surface surf Standard fullforwardshadows
sampler2D _MainTex;
float4 _ExhibitFeet;
struct Input {float3 worldPos;};
void surf(Input i,inout SurfaceOutputStandard o){
 float3 p=i.worldPos;
 float2 xy=p.xz-float2(0,1);
 float2 uv=float2(p.x+p.y,p.z+p.y*.57);
 float2 joint=abs(frac(uv/1.24+.5)-.5)*1.24;
 float seam=min(joint.x,joint.y);
 float gap=1-smoothstep(.002,.006+fwidth(seam),seam);
 float grain=tex2D(_MainTex,uv*.39).r;
 float fleck=tex2D(_MainTex,uv*3.7).g;
 float edge=length(xy/float2(8.5,4.2));
 float band=abs(edge-.948);
 float brass=max(1-smoothstep(.002,.004,band),1-smoothstep(.009,.014,abs(p.y-.27)));
 float glow=1-smoothstep(.011,.018,abs(p.y-.071));
 float2 a=p.xz-float2(-.08+_ExhibitFeet.x,1.7),b=p.xz-float2(-1.52+_ExhibitFeet.y,-.7);
 float d=min(dot(a,a)+_ExhibitFeet.z,dot(b,b)+_ExhibitFeet.w);
 float shade=(1-.82*exp(-3*d))*(1-.26*exp(-dot(xy*float2(.24,.49),xy*float2(.24,.49))));
 float3 stone=float3(.46,.36,.244)*(.61+.63*grain+.18*fleck)*(1-.56*gap);
 o.Albedo=lerp(stone,float3(.56,.29,.067),brass)*shade;
 o.Metallic=brass*.85;
 o.Smoothness=.29+.14*grain+.21*brass-.18*gap;
 o.Occlusion=shade;
 o.Emission=float3(1,.51,.17)*glow*1.68+.08*o.Albedo;
}
ENDCG
}
Fallback "Standard"
}
