Shader "Hanbit/Excavation" {
Properties {
 _MainTex("Surface",2D)="white"{}
 _Relief("Normal",2D)="gray"{}
 _ORM("AO Rough Metal",2D)="white"{}
 _Bones("Specimen",2D)="white"{}
 _Detail("Specimen normal",2D)="gray"{}
 _Mask("Specimen ORM",2D)="white"{}
 _Scale("Scale",Float)=0.34
 _Tint("Tint",Color)=(1,1,1,1)
 _Expose("Expose",Float)=0
}
SubShader {
CGPROGRAM
#pragma target 3.0
#pragma surface surf Standard fullforwardshadows addshadow
sampler2D _MainTex,_Relief,_ORM;sampler2D _Bones,_Detail,_Mask;float _Scale,_Expose;float4 _Tint;
struct Input {float3 worldPos;float3 worldNormal; INTERNAL_DATA};
#define SAMPLE3(tex) (tex2D(tex,p.zy)*w.x+tex2D(tex,p.xz)*w.y+tex2D(tex,p.xy)*w.z)
void surf(Input i,inout SurfaceOutputStandard o){
 float3 p=i.worldPos*_Scale;
 float3 w=pow(abs(WorldNormalVector(i,float3(0,0,1))),5);
 w/=max(.001,w.x+w.y+w.z);
 float3 c=SAMPLE3(_MainTex).rgb*_Tint.rgb;
 float3 orm=SAMPLE3(_ORM).rgb;
 float2 n=SAMPLE3(_Relief).rg*2-1;
 if(_Expose>.5){
   float3 d=i.worldPos-float3(5.05,1.32,-18.22);
   float2 uv=float2(dot(d.xz,float2(.43,-.903))/2.48,d.y/1.65)+.5;
   float3 fossil=tex2D(_Bones,uv).rgb;
   float2 border=abs(uv-.5)*2;
   float blend=1-smoothstep(.55,1,max(border.x,border.y)+.29*(c.r-.45));
   float bone=1-smoothstep(.19,.46,fossil.r);
   blend=max(blend*.88,bone*(1-smoothstep(.86,1,max(border.x,border.y))))*step(2.9,i.worldPos.x);
   c=lerp(c,fossil*(.86+.35*c),blend);
   n=lerp(n,tex2D(_Detail,uv).rg*2-1,blend);
   orm=lerp(orm,tex2D(_Mask,uv).rgb,blend);
 }
 o.Albedo=c*lerp(.61,1,saturate(i.worldPos.y*2));
 o.Normal=normalize(float3(n*.75,1));
 o.Occlusion=orm.r;o.Smoothness=1-orm.g;o.Metallic=orm.b;
 o.Emission=c*.105;
}
ENDCG
}
Fallback "Diffuse"
}


