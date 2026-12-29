Shader "Hanbit/Giants" {
Properties{
 _MainTex("Skin",2D)="white"{}
 _BumpMap("Wrinkles",2D)="bump"{}
 _MOS("Surface",2D)="white"{}
 _Hide("Scutes",2D)="gray"{}
 _Big("Titan",Float)=0
}
SubShader{
CGPROGRAM
#pragma target 3.0
#pragma surface surf Standard fullforwardshadows vertex:animate addshadow nolightmap nodynlightmap
sampler2D _MainTex,_BumpMap,_MOS,_Hide;
float _Big;
float4 _Chew,_Skull;
float3 skullSpace(float3 d){
 return d+2*cross(_Skull.xyz,cross(_Skull.xyz,d)+_Skull.w*d);
}
struct Input{float2 uv_MainTex;float3 rest;float3 n;float4 t;};
// Signed distance coordinates for the paired nares and labial crease.
float4 muzzle(float3 p){
 float x=p.x*(1-2*_Big);
 float dx=x-lerp(11.828,17.36,_Big);
 float dy=p.y-lerp(6.044,10.757,_Big);
 float dilation=1+.059*sin(_Time.y*lerp(1.07,.77,_Big)+3*_Big);
 float2 nose=float2(dx-.32*dy,dy+.32*dx)/float2(.073,.041*dilation);
 nose.y+=.24*exp(-4*(nose.x-.42)*(nose.x-.42));
 nose.y*=1+.24*clamp(nose.x,-1,1);
 float u=x-lerp(11.29,16.84,_Big);
 float lip=p.y-lerp(6.034-.36*u+.055*sin(8*u),10.51-.087*u+.045*sin(9*u),_Big);
 return float4(nose,lip,smoothstep(-.045,.088,u));
}
float ridge(float v){return exp(-v*v);}
void animate(inout appdata_full v,out Input i){
 UNITY_INITIALIZE_OUTPUT(Input,i);
 i.rest=v.texcoord2.xyz;i.n=v.texcoord3.xyz;i.t=v.tangent;
 float3 p=i.rest;
 float s=1-2*_Big;
 float x=p.x*s;
 if(x>lerp(11.2,16.72,_Big)){
    float4 m=muzzle(p);
    float r=length(m.xy);
    float relief=.014*ridge((r-1.18)*3)-.042*(1-smoothstep(.25,1.04,r));
    relief+=m.w*(.008*ridge((abs(m.z)-.033)*31)-.012*ridge(m.z*56));
    v.vertex.xyz+=normalize(v.normal)*relief;
 }
 // Rotate the lower jaw in skull space. Stretch the narrow closed lip seam between the two pads.
 float hingeX=lerp(11.12,16.66,_Big);
 float dist=x-hingeX;
 if(dist>-.99){
    float4 lab=muzzle(p);
    float jaw=smoothstep(-.09,.24,dist)*(1-smoothstep(-.030,.023,lab.z));
    float3 delta=0;
    float lipPad=lab.w*ridge((abs(lab.z)-.029)*34);
    float roll=.011*_Chew.y*lipPad;
    delta.y+=roll*clamp(lab.z*53,-1,1);
    delta.x+=s*roll*.57;
    delta.z+=.007*jaw*(_Chew.y-_Chew.z);
    v.vertex.xyz+=skullSpace(delta);
    // Paired adductors tighten on closing. Displace along the surface and tilt its normals.
    float2 d=float2((dist-.14)*4.8,(p.y-lerp(6.19,10.69,_Big))*6.9);
    float contraction=exp(-dot(d,d))*abs(i.n.z)*_Chew.z;
    float throat=ridge((dist+.09+.61*_Chew.w)*5.3)*sin(3.141593*_Chew.w)*saturate(-i.n.y);
    float pull=contraction*.006+throat*.043+lipPad*.009*_Chew.z;
    v.vertex.xyz+=normalize(v.normal)*pull;
    v.normal=normalize(v.normal+skullSpace(float3(s*d.x*.31,d.y*.44,0))*contraction);
 }
}
void surf(Input i,inout SurfaceOutputStandard o){
 float3 p=i.rest;
 float3 n=normalize(i.n);
 float3 w=pow(abs(n),4);w/=max(.001,w.x+w.y+w.z);
 float2 q=float2(p.x+.36*p.z,p.y+.18*p.z);
 float freckles=tex2D(_Hide,q*.42).a;
 float3 f=p*lerp(1.47,1.18,_Big)+.068*freckles+.041*sin(p.yzx*5.2+p.zxy*3.7);
 float4 a=tex2D(_Hide,f.zy),b=tex2D(_Hide,f.xz),c=tex2D(_Hide,f.xy);
 float4 scales=a*w.x+b*w.y+c*w.z;
 float3 slope=float3(0,a.g*2-1,a.r*2-1)*w.x+float3(b.r*2-1,0,b.g*2-1)*w.y+float3(c.r*2-1,c.g*2-1,0)*w.z;
 float3 N=UnpackNormal(tex2D(_BumpMap,i.uv_MainTex));
 N.xy*=.64;N.xy+=.72*float2(dot(slope,i.t.xyz),dot(slope,cross(n,i.t.xyz)*i.t.w));
 float3 pigment=tex2D(_MainTex,i.uv_MainTex).rgb;
 float4 mos=tex2D(_MOS,i.uv_MainTex);
 float3 tint=lerp(float3(.79,.92,.76),float3(1.09,.83,.64),_Big);
 float3 base=pow(max(.001,pigment),lerp(.89,.72,_Big))*tint;
 float flank=smoothstep(.23,.8,freckles+.11*sin(q.x*4+q.y*1.3));
 base*=lerp(float3(1.19,1.09,.92),float3(.66,.73,.71),flank);
 base*=.63+.53*scales.b+.14*scales.a;
 o.Albedo=base;
 o.Smoothness=.165+.14*scales.b+.095*mos.a;
 o.Occlusion=(.4+.6*mos.g)*(.71+.29*scales.b);
 // Anchor both eyelids in the undeformed skin, so they follow the neck pose.
 float2 centre=lerp(float2(11.39,6.405),float2(-17.06,11.035),_Big);
 float4 m=muzzle(p);
 float nr=length(m.xy);
 float cavity=1-smoothstep(.52,1.03,nr);
 float nostrilRim=ridge((nr-1.16)*3.7);
 float lip=m.w*ridge(m.z*lerp(83,78,_Chew.x));
 float seal=m.w*(1-smoothstep(.004,.011,abs(m.z+.002)))*_Chew.x;
 float pad=m.w*ridge(m.z*11);
 float face=smoothstep(-.55,.1,(p.x-centre.x)*(1-2*_Big));
 float eyeRing=length((p.xy-centre)*float2(.79,1.12))/lerp(.068,.092,_Big);
 float jawFold=abs(m.z)*(122+10*_Chew.z)+freckles*6.4+scales.a*1.2+sin(p.x*23)*.73;
 float neckMask=smoothstep(2,6,abs(p.x))*(1-face);
 float noise=tex2D(_Hide,q*float2(.94,.65)).a;
 float neckPhase=p.x*32+p.y*9+sin(p.y*4.1+p.x*2)*2.3+freckles*12+scales.a*1.7+noise*4;
 neckMask*=.19+.5*smoothstep(.31,.71,noise+.17*sin(p.x*6-p.y*3));
 float eyePhase=eyeRing*9+freckles*7+noise*2;
 float groove=neckMask*pow(saturate(.5+.5*sin(neckPhase)),5)*(1-smoothstep(.7,3,fwidth(neckPhase)));
 groove+=face*ridge(m.z*5)*pow(saturate(.5+.5*sin(jawFold)),6)*(1-smoothstep(.9,3,fwidth(jawFold)));
 groove+=ridge((eyeRing-1.89)*1.17)*pow(saturate(.5+.5*sin(eyePhase)),4)*(1-smoothstep(.9,3,fwidth(eyePhase)));
 // Screen derivatives of the relief give a tangent-space slope without new texture fetches.
 float relief=.0025*nostrilRim-.006*cavity-.003*lip-.0019*groove;
 float3 px=ddx(p),py=ddy(p);
 float3 gx=cross(py,n),gy=cross(n,px);
 float det=dot(px,gx);
 float3 grad=(ddx(relief)*gx+ddy(relief)*gy)*sign(det)/max(abs(det),1e-8);
 float2 bump=float2(dot(grad,i.t.xyz),dot(grad,cross(n,i.t.xyz)*i.t.w));
 N.xy-=clamp(bump,-.6,.6);
 o.Normal=normalize(N);
 o.Albedo*=1-.27*groove;
 o.Albedo=lerp(o.Albedo,o.Albedo*float3(.64,.49,.39),pad*.83);
 o.Albedo=lerp(o.Albedo,float3(.012,.006,.004),lip*.95);
 o.Albedo=lerp(o.Albedo,float3(.024,.006,.004),seal);
 float lowerPad=m.w*ridge((m.z+.041)*27);
 o.Albedo+=lowerPad*float3(.045,.023,.014);
 o.Smoothness+=.075*seal+.084*lowerPad;
 o.Albedo*=1+(.14-.26*clamp(m.y,-1,1))*nostrilRim;
 o.Albedo=lerp(o.Albedo,float3(.016,.008,.005)*(.68+.56*saturate(-m.y)),cavity);
 o.Occlusion*=1-.7*cavity-.15*lip;
 o.Smoothness+=.14*pad+.16*nostrilRim-.1*cavity;
 float2 eye=(p.xy-centre)/lerp(.068,.092,_Big);
 float r=length(eye);
 float aa=clamp(fwidth(r)*.6,.035,.42);
 float t=_Time.y;
 float clock=fmod(t+1.17*_Big+.24*sin(t*.69),4.6+1.33*_Big);
 float blink=smoothstep(0,.112,clock)*(1-smoothstep(.148,.352,clock));
 float arch=sqrt(saturate(1-eye.x*eye.x));
 float edge=eye.y+.12-.11*eye.x*eye.x;
 float hole=min((.91-blink)*arch-edge,(.69-.6*blink)*arch+edge);
 float aperture=(1-smoothstep(.97-aa,1+aa,abs(eye.x)))*smoothstep(-aa,aa,hole)*(1-blink);
 float2 iris=eye-float2(.108*sin(t*.84+_Big),-.074);
 float radius=length(iris);
 float rays=sin(atan2(iris.y,iris.x+.0001)*34+freckles*5);
 float3 gold=lerp(float3(.42,.18,.036),float3(.33,.117,.035),_Big);
 float3 lens=gold*(.86+.23*rays-.33*iris.y)*(1-.86*smoothstep(.5,.84,radius));
 lens=lerp(.004,lens,smoothstep(.32-aa,.35+aa,radius));
 float lid=exp(-4*abs(hole))*(1-smoothstep(.89,1.22,abs(eye.x)));
 float folds=sin(22*r+freckles*8)*(1-smoothstep(.07,.23,aa));
 float surround=1-smoothstep(.95,2.32,r);
 float3 rim=lerp(float3(.21,.156,.082),float3(.152,.087,.044),_Big);
 o.Albedo=lerp(o.Albedo,rim*(.73+.4*scales.b+.12*folds),surround)*(1-.71*lid);
 o.Albedo=lerp(o.Albedo,lens,aperture);
 o.Smoothness=lerp(o.Smoothness,.77,aperture);
 float2 glint=iris-float2(.23,.24);
 o.Emission=lerp(o.Albedo*(.44+.27*face*_Big+(.21+.58*_Big)*(1-smoothstep(2,5,p.y))*(.65+.35*abs(n.z)))*o.Occlusion,lens*.73+exp(-48*dot(glint,glint)),aperture);
}
ENDCG
}
Fallback "Standard"
}
