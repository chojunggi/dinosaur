Shader "HanbitPlans/Layered Hide" {
Properties {
 _MainTex("Skin",2D)="white"{}
 _BumpMap("Original normal",2D)="bump"{}
 _Hide("Scale relief",2D)="gray"{}
 _Tint("Pigment",Color)=(1,1,1,1)
 _Rex("UV skin",Float)=0
 _Freq("Repeat",Float)=1
}
SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows vertex:vert addshadow
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex,_BumpMap,_Hide;
 half4 _Tint;
 float _Rex,_Freq;
 struct Input{float2 uv_MainTex;float3 worldPos;float3 worldNormal;INTERNAL_DATA};
 void vert(inout appdata_full v){
  if(dot(v.tangent.xyz,v.tangent.xyz)<0.1){
   v.tangent=float4(normalize(cross(abs(v.normal.y)<.93?float3(0,1,0):float3(1,0,0),v.normal)),1);
  }
 }
 void surf(Input IN,inout SurfaceOutputStandard o){
  float3 n=normalize(WorldNormalVector(IN,float3(0,0,1)));
  float3 w=pow(abs(n),4); w/=max(.001,w.x+w.y+w.z);
  float3 p=IN.worldPos*_Freq;
  half4 a=tex2D(_Hide,p.zy),b=tex2D(_Hide,p.xz),c=tex2D(_Hide,p.xy);
  half4 sc=a*w.x+b*w.y+c*w.z;
  float3 g=float3(0,a.rg*2-1).xzy*w.x+float3(b.r*2-1,0,b.g*2-1)*w.y+float3(c.rg*2-1,0)*w.z;
  float3 T=WorldNormalVector(IN,float3(1,0,0)), B=WorldNormalVector(IN,float3(0,1,0));
  float3 baseN=lerp(float3(0,0,1),UnpackNormal(tex2D(_BumpMap,IN.uv_MainTex)),_Rex);
  baseN.xy+=float2(dot(g,T),dot(g,B))*.79;
  o.Normal=normalize(baseN);
  float2 q=float2(p.x+p.z*.41,p.y+.28*p.z);
  float mottling=tex2D(_Hide,q*.17).a;
  float wrinkle=tex2D(_Hide,q*float2(.44,1.87)+mottling*.16).a;
  float ridge=smoothstep(.50,.79,mottling+.13*cos(p.x*6+wrinkle*5+p.y*2));
  half3 pigment=_Tint.rgb*tex2D(_MainTex,IN.uv_MainTex).rgb;
  pigment*=lerp(half3(1.07,1.04,.98),half3(.70,.74,.73),ridge*(1-.53*_Rex));
  pigment=lerp(pigment,pigment*half3(1.34,1.24,1.08),saturate(-n.y)*.74*(1-_Rex));
  o.Albedo=saturate(pigment*(.68+.34*sc.b+.22*(sc.a-.5)+.16*wrinkle));
  o.Occlusion=.75+.25*sc.b;o.Smoothness=.18+.14*sc.b;o.Metallic=0;
 }
 ENDCG
}
Fallback "Standard"
}
