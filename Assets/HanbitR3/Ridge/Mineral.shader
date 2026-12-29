Shader "Hanbit/Ridge" {
Properties {
 _MainTex("Albedo",2D)="white"{}
 _Grain("Grain",2D)="gray"{}
 _Mode("0 limestone 1 bone 2 enamel 3 bark",Float)=0
 _Tint("Tint",Color)=(1,1,1,1)
}
SubShader {
CGPROGRAM
#pragma surface surf Standard fullforwardshadows addshadow
#pragma target 3.0
sampler2D _MainTex,_Grain;
float4 _Tint;float _Mode;
struct Input {float3 worldPos;float3 worldNormal; INTERNAL_DATA};
void surf(Input i,inout SurfaceOutputStandard o){
 float3 p=i.worldPos;
 float3 N=normalize(WorldNormalVector(i,float3(0,0,1)));
 float3 w=pow(abs(N),5);w/=max(.001,dot(w,1));
 float3 t=p*.249;
 float grain=tex2D(_Grain,p.xy*.3+p.zy*.23).r-.5;
 t.y+=.024*sin(p.x*1.7+p.z)+.009*grain;
 if(_Mode>.5)t=p*float3(.56,.38,.59)+grain*.022;
 if(_Mode>2.5)t=p.yxz*float3(.36,1.6,1.4);
 float3 c=tex2D(_MainTex,t.zy).rgb*w.x+tex2D(_MainTex,t.xz).rgb*w.y+tex2D(_MainTex,t.xy).rgb*w.z;
 float ao=saturate(c.r*1.32);
 float h=c.g;
 if(_Mode>.5 && _Mode<1.5){
   float2 q=float2(p.x+.28*sin(p.y*.97)+p.z*.31,p.y+p.z*.19);
   float streak=tex2D(_Grain,q*float2(1.62,.29)+grain*.015).g;
   c=lerp(c,c*float3(1.14,1.04,.93),.68)*(.67+.54*streak);
   float seam=abs(p.x+.037*sin(p.y*18)+.019*sin(p.y*43)+.032*grain);
   float s=(1-smoothstep(.003,.025,seam))*smoothstep(5.05,5.4,p.y);
   c*=1-.57*s; h+=.42*streak-.3*s;
   ao*=.76+.24*saturate(N.y+.76);
 } else if(_Mode>1.5 && _Mode<2.5){
   c=lerp(c,float3(1,.92,.78),.48);
 } else if(_Mode<.5){
   c*=.87+.27*tex2D(_Grain,p.xy*.59+p.zy*.42).r;
 }
 float3 dx=ddx(p),dy=ddy(p);
 float3 a=cross(dy,N),b=cross(N,dx);
 float det=dot(dx,a);
 float3 grad=(a*ddx(h)+b*ddy(h))*sign(det)/max(.0000001,abs(det));
 float3 T=WorldNormalVector(i,float3(1,0,0));
 float3 B=WorldNormalVector(i,float3(0,1,0));
 float gain=_Mode<.5?.029:(_Mode>1.5?.004:.012);
 o.Normal=normalize(float3(clamp(-gain*float2(dot(T,grad),dot(B,grad)),-.68,.68),1));

 if(_Mode>3.5){
    float2 tile=p.xz/float2(.81,.61);
    float2 f=abs(frac(tile)-.5);
    float r=frac(sin(dot(floor(tile),float2(43.38,11.43)))*2513);
    c=lerp(float3(.89,.79,.71),float3(.62,.55,.51),r*.68);
    c*=.73+.34*tex2D(_MainTex,p.xz*.52+r).r;
    c*=1-.21*smoothstep(.485,.5,max(f.x,f.y));ao=1;
 }
 o.Albedo=c*_Tint.rgb;
 o.Smoothness=_Mode==2?.36:.18;o.Occlusion=ao;
 o.Emission=o.Albedo*lerp(.09,_Mode<.5?.36:.21,ao)*lerp(.62,1,saturate(p.y*.65));
}
ENDCG
}
Fallback "Diffuse"
}

