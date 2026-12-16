Shader "HanbitMuseum/Daylight"
{
 Properties {
    _Atlas ("Signage", 2D) = "white" {}
    _Shade ("Static sun depth", 2D) = "black" {}
    _Shop ("Mural", 2D) = "white" {}
    _Field ("Plants and soil", 2D) = "white" {}
    _News ("Terrazzo and timber", 2D) = "white" {}
    _Cloud ("Cloud noise", 2D) = "gray" {}
 }
 SubShader {
  Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   Cull Off
   ZWrite On
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _Atlas,_Shade,_Cloud,_Shop,_Field,_News;
   struct app { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float4 color:COLOR; };
   struct v2f { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; float4 col:TEXCOORD3; };
   v2f vert(app v)
   {
      v2f o;
      o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
      o.pos=UnityObjectToClipPos(v.vertex);
      o.n=UnityObjectToWorldNormal(v.normal);
      o.uv=v.uv;
      o.col=v.color;
      return o;
   }
   #define sampleTile(T,U) tex2D(T, float2((U).x,1.0-(U).y))
float3 sky(float3 dir) {
    float alt=max(dir.y,0.0);
    float3 blue=lerp(float3(.98,.978,.947),float3(.427,.762,1.),pow(alt,.58));
    float2 co=(dir.xz/max(.055,dir.y+.055))*.13;
    float cloud=sampleTile(_Cloud,co).r*.72+sampleTile(_Cloud,co*3.6).r*.28;
    return lerp(blue,float3(1.,.99,.99),smoothstep(.45,.756,cloud)*smoothstep(.02,.16,alt)*.95);
}
float blocked(float2 q,float h){
    float2 v=sampleTile(_Shade,q).rg;
    return step(h,dot(v,float2(63.75,.24902344)));
}
float ellipseDistance(float2 p,float2 cen,float2 axis,float ang){
    float2 d=p-cen;
    float2 local=float2(cos(ang)*d.x-sin(ang)*d.y,sin(ang)*d.x+cos(ang)*d.y);
    return (length(local/axis)-1.)*axis.y;
}
float3 surface(float3 P,float3 norm,float2 st,float4 tint,float3 eye){
    float3 V=normalize(eye-P);float3 N=normalize(norm);
    float mode=floor(tint.a*255.+.5);
    if(mode==19.)return sky(-V);
    float3 sun=normalize(float3(-.42,1.,-.27));
    float2 sUV=(P.xz+P.y*float2(.42,.27)+float2(24.,19.))/64.;
    float L=dot(N,sun);float H=P.y+.041+max(0.,1.-abs(L))*.086;
    float2 dp=float2(.00027,.00027);
    float s=.25*(blocked(sUV+dp,H)+blocked(sUV-dp,H)+blocked(sUV+float2(dp.x,-dp.y),H)+blocked(sUV+float2(-dp.x,dp.y),H));
    float sunlight=(1.-s);
    float sunlit=sunlight*max(0.,L);
    float dist=length(eye-P);
    float side=abs(P.x);
    float bounce=.3+.69*smoothstep(0.,7.,P.y);
    float3 light=float3(.542,.56,.595)+.13*bounce+float3(.66,.619,.55)*sunlit+.172*N.y;
    float2 uv=float2(N.y>.6?P.z:P.y,(abs(N.x)>.5?P.z:P.x));
    float stone=sampleTile(_News,uv*.286).r;
    float timber=sampleTile(_News,float2(uv.x*.218,uv.y*.741)).g;
    float shade=sampleTile(_Cloud,float2(P.x+P.z,P.y)*.762).r;
    float3 res=tint.rgb*light;
    float fres=pow(max(0.,1.-abs(dot(N,V))),3.);
    if(mode==0.)res*=.794+stone*.339;
    if(mode==1.){
        float2 tiles=P.xz/1.57;
        float2 tileEdge=abs(frac(tiles)-.5);
        float seam=smoothstep(.493,.4999,max(tileEdge.x,tileEdge.y));
        float m=sampleTile(_News,tiles*.324).r;
        float stain=sampleTile(_News,tiles*.049).b;
        float tileTone=sampleTile(_Cloud,floor(tiles)*.037).r;
        float mos=.561+.285*m+.14*stain+.117*tileTone-.181*seam;
        float df=ellipseDistance(P.xz,float2(0.,0.),float2(8.16,3.51),.24);
        float dl=ellipseDistance(P.xz,float2(-8.26,21.76),float2(6.95,3.45),.99);
        float dr=ellipseDistance(P.xz,float2(7.85,21.),float2(5.36,3.53),-.78);
        float rim=min(df,min(dl,dr));
        float dcol=length(float2(side-16.23,(frac((P.z+17.78)/7.94+.5)-.5)*7.94));
        float edge=min(min(21.28-side,27.72-abs(P.z-10.)),min(dcol-.57,rim));
        float ao=.64+.36*smoothstep(-.22,1.66,edge);
        float3 amt=lerp(float3(.721,.78,.823),float3(1.145,1.111,1.085),sunlight);
        res=amt*tint.rgb*mos*ao;
        res+=float3(1.,.69,.229)*.38*exp(-abs(rim)*4.1);
        float2 refl=P.xz-V.xz/max(.08,V.y)*(15.+(m-.72)*4.);
        float rx=1.-smoothstep(11.,18.,abs(refl.x));
        float rz=1.-smoothstep(22.,31.,abs(refl.y-10.));
        float lineFactor=smoothstep(.0,.155,abs(frac((refl.y+17.78)/7.94+.5)-.5));
        float spec=rx*rz*lineFactor;
        float lane=1.-smoothstep(.0,.21,abs(frac(refl.x/2.474+.5)-.5));
        float pane=1.-smoothstep(.0,.26,abs(frac(refl.y/1.98+.5)-.5));
        res+=float3(.115,.158,.207)*spec*(.51+fres)*ao*(1.-.42*max(lane,pane));
        float sw=exp(-abs(side-15.6)*.9);
        res+=float3(.087,.062,.013)*sw;
        res*=.92+.08*smoothstep(.0,6.,edge);
        res*=1.-.31*(1.-smoothstep(.0,1.04,rim))*fres;
    }
    if(mode==2.)res*=.716+.4*stone;
    if(mode==3.)res*=float3(1.11,1.033,.961)*(.621+.54*timber);
    if(mode==4.)res*=.81+stone*.245;
    if(mode==5.)res=tint.rgb*(.62+max(0.,N.y)*.41+.52*fres+.31*sunlit);
    if(mode==6.)res=tint.rgb*1.136;
    if(mode==16.){
        if(P.y>=11.65)res=sky(-V)*.996;
        else{
            float cloud=sampleTile(_Cloud,P.zy*.060).r;
            res=lerp(float3(.31,.50,.49),float3(.995,.948,.798),smoothstep(5.,9.8,P.y+cloud*2.));
            res=lerp(res,float3(.365,.566,.675),smoothstep(8.5,11.6,P.y));
        }
    }
    if(mode==20.)res=sampleTile(_Shop,st).rgb*1.07;
    if(mode==22.){
        float3 rgb=sampleTile(_Field,float2(.5,.5)+st*.5).rgb;
        float cov=max(rgb.r,rgb.g);
        if(cov<.18)discard;
        res=rgb*float3(.97,1.033,.91)*(.47+.59*(1.-st.y)+.37*sunlight);
    }
    if(mode==24.)res=tex2Dbias(_Atlas,float4(st.x,1.0-st.y,0,-.88)).rgb*float3(1.065,1.044,1.);
    if(mode!=1. && mode!=6.)res*=.70+.30*smoothstep(.01,.51,P.y);
    if(tint.r>.41&&tint.r<.81&&tint.g>.32&&tint.g<.742&&mode==0.){
        res*=.706+shade*.42;
        res+=float3(.10,.072,.042)*fres;
    }
    if(mode==16. && P.y<4.9) {
        
        float k=sampleTile(_Cloud,P.xz*.07+V.xz*.4).r;
        res=lerp(float3(.077,.136,.172),float3(.327,.457,.489),.5*P.y/4.+fres*.43+k*.26);
        res+=float3(.39,.326,.222)*smoothstep(.71,.81,k)*.47;
    }
    if(mode==3.)res*=.934;
    if(mode==24.)res*=.956;
    float fog=1.-exp(-.000046*dist*dist);
    return lerp(max(float3(.0,.0,.0),(res-.42)*1.081+.413),float3(.90,.875,.818),fog);
}

   float4 frag(v2f a):SV_Target
   {
      float3 s=surface(a.world,a.n,a.uv,a.col,_WorldSpaceCameraPos.xyz);
      #ifndef UNITY_COLORSPACE_GAMMA
      s=GammaToLinearSpace(saturate(s));
      #endif
      return float4(s,1);
   }
   ENDCG
  }
 }
 Fallback Off
}
