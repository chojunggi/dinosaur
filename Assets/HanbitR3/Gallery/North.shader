Shader "Hanbit/North Gallery" {
Properties {
 _MainTex("Mineral grain",2D)="white"{}
 _Finish("Finish",Float)=0
}
SubShader{
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
sampler2D _MainTex;
float _Finish;
struct Input {float3 worldPos;float3 worldNormal;};
void surf(Input i,inout SurfaceOutputStandard o){
 float3 p=i.worldPos;
 float side=abs(i.worldNormal.x);
 float u=p.x+p.z;
 float2 wall=float2(u,p.y);
 float2 uv=abs(i.worldNormal.y)>.6?p.xz:wall;
 float grain=tex2D(_MainTex,uv*.31).g;
 float vein=tex2D(_MainTex,uv*1.38).r;
 float noise=(grain-.5)*.27+(vein-.5)*.11;
 float up=saturate(i.worldNormal.y);
 float sky=smoothstep(4,17,p.y);
 float hot=exp(-abs(p.y-4)*.73)+.68*exp(-abs(p.y-13)*.84);
 float3 stone=float3(.60,.49,.36)*(.92+noise);
 float3 bounce=lerp(float3(.29,.208,.142),float3(.54,.52,.49),sky)+float3(.24,.136,.062)*hot;
 o.Smoothness=.29;
 if(_Finish<.5){
   float2 tile=abs(frac(uv/float2(2.2,1.18))-.5);
   o.Albedo=stone*(1-.28*smoothstep(.492,.5,max(tile.x,tile.y)));
   o.Emission=o.Albedo*bounce;
 }else if(_Finish<1.5){
   float band=frac(u*6.25);
   float gap=(1-smoothstep(.04,.093,min(band,1-band)))*(1-smoothstep(.32,1,fwidth(u*6.25)));
   float rings=tex2D(_MainTex,wall*float2(1.63,.078)).r;
   float variation=frac(sin(floor(u*6.25)*42.38)*233.71);
   float3 oak=float3(.43,.178,.069)*(.51+.62*rings+.23*variation+noise);
   o.Albedo=oak*(1-.61*gap);
   o.Emission=o.Albedo*(bounce*1.23+.11);
   o.Smoothness=.23+.12*rings;
 }else if(_Finish<2.5){
   float2 plank=abs(frac(float2(uv.x*4.1,uv.y*.29+floor(uv.x*4.1)*.33))-.5);
   float rings=tex2D(_MainTex,uv*float2(2.27,.133)).g;
   o.Albedo=float3(.46,.244,.103)*(.59+.78*rings+noise)*(1-.57*smoothstep(.477,.499,max(plank.x,plank.y)));
   o.Emission=o.Albedo*(.29+.16*up);
   o.Smoothness=.38;
 }else{
   float edge=abs(p.y-.22);
   float inlay=1-smoothstep(.009,.018,edge);
   float led=1-smoothstep(.014,.023,abs(p.y-.086));
   float3 bed=float3(.38,.28,.172)*(.89+noise+.14*grain);
   o.Albedo=lerp(float3(.094,.069,.041),bed,up);
   o.Albedo=lerp(o.Albedo,float3(.81,.458,.15),inlay);
   o.Metallic=.72*inlay;
   o.Emission=o.Albedo*(.34+.14*up)+float3(1,.55,.22)*led*1.68;
 }
}
ENDCG
}
Fallback "Standard"
}

