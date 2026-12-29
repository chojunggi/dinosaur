Shader "DigLab/FieldWear" {
 Properties {
   _Color ("Tint",Color)=(1,1,1,1)
   _Glossiness ("Smoothness",Range(0,1))=.22
   _Fabric ("Canvas",Float)=0
   _Flex ("Flex",Float)=0
 }
 SubShader {
 Tags {"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows vertex:deform addshadow
 #pragma target 3.0
 fixed4 _Color;
 half _Fabric,_Flex,_Glossiness;
 struct Input {float3 rest;};
 float hash(float3 p){
    p=frac(p*.1031);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);
 }
 void deform(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    float3 p=v.vertex.xyz;o.rest=p;
    if(_Fabric>.5){
        float fold=sin(31*p.z+8*p.x+3*p.y+_Flex*1.4)*.009
                   +sin(56*p.z+9*p.y-13*p.x)*.004;
        v.vertex.xy+=v.normal.xy*fold*smoothstep(.16,.28,p.z);
    }
 }
 void surf(Input i,inout SurfaceOutputStandard o){
    float3 p=i.rest;
    float grain=hash(floor(p*287))-.5;
    float speck=hash(floor(p*103))-.5;
    float shade=1+.25*grain+.12*speck;
    if(_Fabric>.5){
        float s=atan2(p.y,p.x);
        float seam=abs(sin(s+.37));
        float folds=31*p.z+8*p.x+3*p.y+_Flex*1.4;
        float crease=sin(folds)+.47*sin(56*p.z+9*p.y-13*p.x);
        shade*=.96+.14*crease+.065*sin(120*s+72*p.z)*sin(p.z*413);
        shade*=1-.45*(1-smoothstep(.006,.036,seam));
        shade+=.47*(1-smoothstep(.006,.023,abs(seam-.063)))*smoothstep(-.3,.4,sin(268*p.z));
        shade*=.76+.24*smoothstep(.15,.27,p.z);
    }else{
        shade*=.92+.054*sin(p.x*73+p.y*116+sin(p.z*121))+.09*speck;
    }
    o.Albedo=_Color.rgb*shade;
    o.Smoothness=saturate(_Glossiness+.085*grain);
 }
 ENDCG
 }
 Fallback "Standard"
}
