Shader "Hanbit/Exhibit hide" {
Properties {
 _MainTex("Pigment",2D)="white"{}
 _BumpMap("Folds",2D)="bump"{}
 _Hide("Scutes",2D)="gray"{}
 _AO("Cavities",2D)="white"{}
 _Spec("Reflectance",2D)="gray"{}
}
SubShader{
CGPROGRAM
#pragma target 3.0
#pragma surface surf Standard fullforwardshadows addshadow vertex:anchor nolightmap nodynlightmap
sampler2D _MainTex,_BumpMap,_Hide,_AO,_Spec;
float4 _Action,_Turn;
struct Input{float2 uv_MainTex;float4 rest;float4 restN;float4 restT;};
void anchor(inout appdata_full v,out Input i){
 UNITY_INITIALIZE_OUTPUT(Input,i);
 i.rest=v.texcoord2;i.restN=v.texcoord3;i.restT=v.tangent;
 i.rest.w=v.color.r-v.color.b;i.restN.w=v.color.g;
}
void surf(Input i,inout SurfaceOutputStandard o){
 float3 n=normalize(i.restN.xyz),t=normalize(i.restT.xyz),b=cross(n,t)*i.restT.w;
 float3 w=pow(abs(n),5);w/=max(.001,w.x+w.y+w.z);
 float3 p=i.rest.xyz;
 float2 uv=i.uv_MainTex;
 float3 c=tex2D(_MainTex,uv).rgb;
 float3 spec=tex2D(_Spec,uv).rgb;
 float ao=tex2D(_AO,uv).g;
 float2 q=p.xy+float2(.34,.57)*p.z;
 float pigment=tex2D(_Hide,q*.25).a;
 float3 st=p*1.55+.021*pigment;
 float4 X=tex2D(_Hide,st.zy),Y=tex2D(_Hide,st.xz),Z=tex2D(_Hide,st.xy);
 float4 pat=X*w.x+Y*w.y+Z*w.z;
 float3 slope=float3(0,X.g*2-1,X.r*2-1)*w.x+float3(Y.r*2-1,0,Y.g*2-1)*w.y+float3(Z.r*2-1,Z.g*2-1,0)*w.z;
 float3 base=UnpackNormal(tex2D(_BumpMap,uv));
 float fine=tex2D(_Hide,q*5.7).b;
 float dermis=saturate(1-2.9*max(0,c.r-c.g-.085));
 float scale=saturate(.25+pat.b*.68+.13*fine);
 base.xy+=float2(dot(slope,t),dot(slope,b))*.71*dermis;
 o.Normal=normalize(base);
 float3 olive=lerp(float3(.71,.64,.52),float3(.49,.61,.56),smoothstep(.24,.86,pigment));
 float3 color=pow(max(c,.001),1.12)*lerp(float3(.8,.67,.63),olive,dermis);
 // Rest-space pigment and wet cornea follow the deformed head.
 float mottling=tex2D(_Hide,q*.79).a;
 float head=1-smoothstep(-4.15,-3.15,p.x);
 float3 delta=p-float3(-4.833,2.805,.009);
 float3 symmetry=normalize(float3(-.0345,-.2152,.5585));
 delta-=2*symmetry*max(0,dot(delta,symmetry)-.2998);
 float2 eye=float2(dot(delta,float3(.69,-.22,-.69)),delta.y)/.052;
 float r=length(eye);
 float aa=max(.025,fwidth(r)*.55);
 float socket=1-smoothstep(.08,.14,length(delta));
 float iris=socket*(1-smoothstep(.85-aa,.92+aa,r));
 float lidLine=-.14+.16*eye.x*eye.x;
 float aperture=1-_Action.z;
 float edge=eye.y-lidLine;
 float lid=socket*(1-smoothstep(.88,1.18,r))*smoothstep(.0,.26,_Action.z);
 float exposed=smoothstep(-aa,aa,min(1.32*aperture-edge,.98*aperture+edge))*saturate(4*aperture);
 lid*=1-exposed;
 iris*=1-lid;
 float pupil=1-smoothstep(.42-aa,.46+aa,r);
 float rays=sin(atan2(eye.y,eye.x+.0001)*34+fine*3);
 float3 amber=float3(.51,.217,.041)*(.78+.21*rays+.18*scale)*(1-.78*smoothstep(.62,.87,r));
 float3 cornea=lerp(amber,float3(.004,.003,.002),pupil);
 float glint=exp(-62*dot(eye-float2(.19,.24),eye-float2(.19,.24)));
 float3 tone=lerp(float3(.52,.43,.34),float3(.92,1,.94),smoothstep(.16,.84,mottling));
 float3 hide=color*lerp(1,.44+.66*scale,dermis)*(.68+.32*ao);
 hide*=lerp(1,tone,dermis*(.47+.5*head));
 hide*=1-.34*head*dermis;
 hide*=1-.56*socket;
 float crease=1-smoothstep(.025,.09+aa,abs(edge));
 hide=lerp(hide,float3(.233,.163,.087)*(.48+.56*scale)*(1-.76*crease),lid);
 o.Albedo=lerp(hide,cornea,iris);
 o.Smoothness=lerp(clamp(.135+spec.r*.41+.14*scale+.22*(1-dermis)+.08*mottling,.16,.62),.79,iris);
 o.Occlusion=ao*(.58+.42*scale);
 o.Emission=o.Albedo*.12*ao+iris*(glint*.86+cornea*.14);
 float tooth=saturate(i.rest.w),tip=i.restN.w;
 float lining=saturate(-i.rest.w);
 float membrane=head*(1-smoothstep(2.39,2.57,p.y))*smoothstep(-5.26,-4.98,p.x)*smoothstep(.1,.24,c.r-c.g)*smoothstep(.45,.82,c.b/max(.001,c.g))*(1-tooth);
 float tissue=max(lining,membrane);
 float streak=tex2D(_Hide,float2(p.x+p.z*.36,p.y*.13)*2.6).b;
 float3 enamel=lerp(float3(.32,.188,.087),float3(.86,.759,.554),smoothstep(.03,.85,tip));
 enamel*=(.78+.16*streak+.12*fine)*(.75+.25*ao);
 float3 gum=lerp(float3(.105,.019,.022),float3(.41,.123,.098),saturate(c.r*1.34+.2*scale));
 gum*=.55+.45*ao;
 o.Albedo=lerp(lerp(o.Albedo,gum,tissue),enamel,tooth);
 o.Normal=normalize(lerp(o.Normal,float3(base.xy*.34,1),max(tissue,tooth)));
 o.Smoothness=lerp(lerp(o.Smoothness,.53+.15*scale,tissue),.37+.19*tip+.06*streak,tooth);
 o.Emission=lerp(o.Emission,o.Albedo*(.12+.08*tip),max(tissue,tooth));
}
ENDCG
}
Fallback "Standard"
}


