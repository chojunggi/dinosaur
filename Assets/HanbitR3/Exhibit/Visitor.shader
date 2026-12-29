Shader "Hanbit/Visitor" {
Properties{
 _MainTex("Scan",2D)="white"{}
 _BumpMap("Normal",2D)="bump"{}
 _MOS("Surface",2D)="white"{}
 _Tint("Garment",Color)=(1,1,1,1)
 _Weave("Weave",2D)="gray"{}
}
SubShader{
CGPROGRAM
#pragma target 3.0
#pragma surface surf Standard fullforwardshadows addshadow vertex:local
sampler2D _MainTex,_BumpMap,_MOS,_Weave;
float4 _Tint;
struct Input{float2 uv_MainTex;float3 model;};
float4 _Eyes,_React,_Lips;
float _Smile;
float2 portrait(float3 p){return float2(200,2020)-2000*p.xy;}
void local(inout appdata_full v,out Input i){
 UNITY_INITIALIZE_OUTPUT(Input,i);
 i.model=v.texcoord2.xyz;
 float2 xy=portrait(i.model);
 float front=step(1,_Eyes.w)*smoothstep(.002,.025,i.model.z);
 float2 m=(xy-float2(200,_Lips.x))/max(1,_Lips.y);
 float corners=smoothstep(.22,.81,abs(m.x))*(1-smoothstep(.9,1.65,abs(m.x)));
 float brow=1-smoothstep(9,33,abs(xy.y-_Eyes.z+32));
 float jaw=smoothstep(-.1,.38,m.y)*(1-smoothstep(.9,2,m.y))*(1-smoothstep(.7,1.65,abs(m.x)));
 v.vertex.y+=front*(.0037*_Smile*corners*(1-smoothstep(.1,.85,abs(m.y)))+
   _React.w*(.003*brow*(1-smoothstep(50,90,abs(xy.x-200)))-.004*jaw));
}
void surf(Input i,inout SurfaceOutputStandard o){
 float2 uv=i.uv_MainTex;
 float3 c=tex2D(_MainTex,uv).rgb;
 float4 mos=tex2D(_MOS,uv);
 float3 N=UnpackNormal(tex2D(_BumpMap,uv));
 float3 p=i.model;
 float face=smoothstep(.745,.82,p.y);
 float skin=saturate((c.r-c.b)*6)*smoothstep(.17,.48,c.g)*saturate(face+smoothstep(.08,.15,abs(p.x)));
 float cloth=(1-face)*(1-skin)*smoothstep(.08,.23,p.y);
 float hair=face*(1-smoothstep(.09,.27,c.g));
 float2 st=float2(p.x+p.z*.83,p.y)*5;
 float noise=tex2D(_Weave,st).r;
 float grain=tex2D(_Weave,st*6).g;
 float3 dye=lerp(1,_Tint.rgb,cloth);
 c*=dye*(1+cloth*(.23*(noise-.5)+.12*(grain-.5)));
 c=lerp(c,c*float3(1.04,.97,.92),skin);
 float wrap=saturate(.64+N.y*.29+N.x*.08);
 // Project into the undeformed face so eye sockets stay anchored through head turns.
 float2 xy=portrait(p);
 float front=step(1,_Eyes.w)*smoothstep(.002,.025,p.z);
 float2 q=xy-float2(xy.x<200?_Eyes.x:_Eyes.y,_Eyes.z);
 float w=max(_Eyes.w,1);
 float x=q.x/w;
 float aa=clamp(fwidth(q.y)*.58,.6,6);
 float arch=saturate(1-x*x);
 float h=_Lips.z*pow(arch,.72)*(1+.19*_React.w);
 float y=q.y-.09*q.x*sign(xy.x-200);
 float top=lerp(-h,h*.41,_React.z);
 float bottom=h*lerp(.86,.41,_React.z);
 float aperture=front*(1-smoothstep(-aa,aa,max(max(top-y,y-bottom),abs(q.x)-w)))*(1-_React.z);
 float cover=front*(1-smoothstep(-aa,aa,max(abs(y)-h-2,abs(q.x)-w)))*smoothstep(0,.56,_React.z);
 float3 lid=(_Lips.w==1||_Lips.w==3)?float3(.65,.37,.23):float3(.45,.226,.136);
 c=lerp(c,lid*.76,cover);
 float2 iris=(q-_React.xy*w)/(.445*w);
 float radius=length(iris);
 float edge=aa/(.445*w);
 float fiber=sin(atan2(iris.y,iris.x+.0001)*31+noise*5);
 float3 brown=float3(.125,.055,.021)*(.76+.22*fiber+.31*iris.y);
 brown*=1-.67*smoothstep(.73,.98,radius);
 brown=lerp(.006,brown,smoothstep(.39-edge,.42+edge,radius));
 float3 eye=lerp(brown,float3(.72,.66,.58),smoothstep(.92-edge,1+edge,radius));
 eye*=.51+.49*smoothstep(0,6,y-top);
 c=lerp(c,eye,aperture);
 float lash=front*arch*(1-smoothstep(.4,1.3+aa,abs(y-top)));
 c*=1-.74*lash;
 float glint=aperture*exp(-42*dot(iris+.28,iris+.28));
 float2 m=(xy-float2(200,_Lips.x))/max(1,_Lips.y);
 float opening=front*_React.w*(1-smoothstep(.68,1,length(float2(m.x*1.48,(m.y-.04)*6))));
 c=lerp(c,float3(.038,.009,.008),opening);
 // Flow from crown to temples, fading subpixel strands at distance.
 float flow=p.x+.53*p.z+.18*sin(p.y*21+p.z*9)*.05+noise*.003;
 float strand=flow*2850;
 float strands=sin(strand+sin(strand*.39)*2)*(1-smoothstep(.8,3,fwidth(strand)));
 float crown=(_Lips.w==1||_Lips.w==3)?.925:.954;
 float locks=smoothstep(.795,.89,p.y)*saturate(hair+smoothstep(crown-.014,crown+.014,p.y));
 float ribbon=sin(flow*730+sin(flow*430)*1.8+grain*2)*(1-smoothstep(1,4,fwidth(flow*730)));
 locks*=1-front*smoothstep(_Eyes.z-68,_Eyes.z-25,xy.y)*(1-smoothstep(59,94,abs(xy.x-200)));
 c*=1+locks*(.34*strands+.17*ribbon+.48*(grain-.5));
 N.x+=locks*(.18*strands+.08*ribbon);
 o.Albedo=c*(.85+.15*mos.g);
 o.Normal=normalize(float3(N.xy*lerp(.86,.61,skin),N.z));
 o.Smoothness=lerp(.18+.18*hair+.13*skin+.13*mos.a+locks*(.069+.05*strands+.044*ribbon),.74,aperture);
 o.Occlusion=.38+.62*mos.g;
 o.Emission=glint*1.15+c*(.093+.105*skin+.075*face)*(.62+.38*wrap);
}
ENDCG
}
Fallback "Standard"
}

