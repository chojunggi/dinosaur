Shader "HanbitPlans/Visitors" {
 Properties{_Grain("Microdetail",2D)="gray"{}}
 SubShader{
 Tags{"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard addshadow fullforwardshadows
 #pragma target 3.0
 sampler2D _Grain;
 struct Input {float4 color:COLOR;float2 uv_Grain;};
 void surf(Input IN,inout SurfaceOutputStandard o){
  float2 uv=IN.uv_Grain;
  half k=IN.color.a;
  float noise=tex2D(_Grain,uv*2.7).a;
  float weave=tex2D(_Grain,uv*float2(6,1.5)).b;
  half3 col=IN.color.rgb*(1+(noise-.5)*.185+(weave-.72)*.13);
  o.Albedo=col;o.Emission=col*.09;o.Smoothness=k;o.Metallic=0;
 }
 ENDCG
 }
 Fallback "Diffuse"
}
