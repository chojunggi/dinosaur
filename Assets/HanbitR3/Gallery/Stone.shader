Shader "Hanbit/Gallery stone"{
Properties{_MainTex("Veins",2D)="white"{} _Mirror("Reflection",2D)="black"{} _Wood("Oak",Float)=0}
SubShader{
CGPROGRAM
#pragma surface surf Standard fullforwardshadows
#pragma target 3.0
sampler2D _MainTex,_Mirror;
float _Wood;
struct Input{float3 worldPos;float4 screenPos;float3 viewDir;};
void surf(Input i,inout SurfaceOutputStandard o){
 float3 p=i.worldPos;
 if(_Wood>.5){
    float2 v=float2((p.x+p.z)*1.1,p.y*.096);
    float grain=tex2D(_MainTex,v.yx).g;
    float band=frac(sin(floor(v.x*7.4)*21.21)*723.6);
    float3 wood=float3(.58,.307,.147)*(.62+.58*grain+.18*band);
    o.Albedo=wood;
    float roof=smoothstep(8.05,8.48,p.y);
    float3 honey=lerp(float3(.51,.32,.18),float3(.91,.74,.51),grain);
    o.Albedo=lerp(wood,honey,roof);
    o.Emission=lerp(wood*.31,honey*.69,roof);o.Smoothness=.21;return;
 }
 float2 uv=p.xz/1.68;
 float2 f=abs(frac(uv)-.5);
 float seam=smoothstep(.494,.499,max(f.x,f.y));
 float noise=tex2D(_MainTex,p.xz*.32).g;
 float r=frac(sin(dot(floor(uv),float2(78.1,12.2)))*417.7);
 float3 tile=float3(.68,.622,.55)*(.86+.1*r+.14*noise);
 float2 screen=i.screenPos.xy/i.screenPos.w;
 // Fresnel from world-space height above the floor. Broaden reflections in the distance.
 float grazing=1-saturate(abs(normalize(_WorldSpaceCameraPos.xyz-p).y));
 float polish=tex2D(_MainTex,p.xz*.84).r;
 float lod=1.22+1.58*grazing+.57*(1-polish);
 float3 reflected=tex2Dlod(_Mirror,float4(screen,0,lod)).rgb;
 float3 halo=tex2Dlod(_Mirror,float4(screen,0,lod+1.85)).rgb;
 float fade=.104+.32*grazing*grazing;
 float3 bounce=lerp(float3(.145,.111,.087),float3(.18,.18,.19),1-smoothstep(2,11,abs(p.x)));
 o.Albedo=tile*(1-.34*seam)*(1-fade*.88);
 o.Emission=(tile*bounce+min(reflected,2.2)*fade+min(halo,1.6)*.058)*(1-.69*seam);
 o.Smoothness=.47+.085*polish-.38*seam;
}
ENDCG
}
Fallback "Diffuse"
}

