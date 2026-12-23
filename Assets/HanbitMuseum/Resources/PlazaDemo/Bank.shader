Shader "HanbitPlaza/Riverbank" {
Properties { _MainTex("Image",2D)="white"{} _Clouds("Sky",2D)="white"{} _Surface("Ground",2D)="white"{} _Mode("Mode",Float)=0 _Animal("Animal",Vector)=(0,0,1,0) }
SubShader { Pass {
Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma target 3.0
#include "UnityCG.cginc"
sampler2D _MainTex,_Surface,_Clouds; float _Mode;float4 _Animal;
struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float4 col:COLOR;};
V vert(appdata_full a){V o;o.pos=UnityObjectToClipPos(a.vertex);o.p=mul(unity_ObjectToWorld,a.vertex).xyz;o.n=UnityObjectToWorldNormal(a.normal);o.uv=a.texcoord;o.col=a.color;return o;}
half4 frag(V i):SV_Target{
 float3 p=i.p,n=normalize(i.n);float k=floor(i.col.a*255+.5);
 float3 c=i.col.rgb;
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 if(_Mode==2) c=tex2D(_MainTex,i.uv).rgb;
 if(_Mode==0){
   if(k==5){
     float3 eyeDir=normalize(_WorldSpaceCameraPos-p);
     if(dot(eyeDir,n)<0)n=-n;
     float3 halfDir=normalize(eyeDir+normalize(float3(.65,.83,-.35)));
     float glint=pow(saturate(dot(n,halfDir)),24);
     float edgeGlow=pow(1-saturate(dot(n,eyeDir)),3);
     c+=glint*(.14+.42*c)+edgeGlow*float3(.085,.103,.12);
   }
   if(k==7){
     float4 leaf=tex2D(_MainTex,i.uv);
     clip(leaf.a-.39);
     c=leaf.rgb*lerp(.68,1.12,i.uv.y);
     n=float3(0,1,0);
   }
   if(k==2){
     float3 dir=reflect(normalize(p-_WorldSpaceCameraPos),n);
     float2 uv=float2(atan2(dir.z,dir.x)*.159155+.5,clamp(.43+.45*dir.y,.24,.94));
     float3 sky=tex2D(_Clouds,uv).rgb;
     c=lerp(c,sky,.14+.23*saturate(p.y/42));
   }
   if(p.y<.19 && abs(n.y)>.85 && k!=7){
     float2 atlas=frac(p.xz*.255)*.485+.007;
     float road=step(p.z,-12);
     float lawn=step(.12,p.y)*step(42,p.x*-1)*step(-p.x,77);
     atlas+=float2(.5*(1-road)*(1-lawn),.5*(1-lawn));
     float3 detail=tex2D(_Surface,atlas).rgb;
     #ifndef UNITY_COLORSPACE_GAMMA
     detail=LinearToGammaSpace(detail);
     #endif
     c*=clamp(.59+detail*.86,.62,1.32);
     if(p.z>7){
        float2 shade=float2(frac((p.x-4)/7)-.5,(p.z-13)*.12);
        c*=1-.36*exp(-dot(shade,shade)*5);
     }
   }
   float2 d=p.xz-_Animal.xy;
   float2 q=float2(dot(d,_Animal.zw)/4.4,dot(d,float2(-_Animal.w,_Animal.z))*.68);
   if(p.y<.25)c*=1-.52*exp(-dot(q,q));
 }
 c*=.57+.58*saturate(dot(n,normalize(float3(-.4,.85,-.34))))+.09*n.y;
 float haze=saturate((distance(p,_WorldSpaceCameraPos)-45)/454);
 return half4(lerp(c,float3(.63,.78,.91),haze),1);
}
ENDCG
} } }
