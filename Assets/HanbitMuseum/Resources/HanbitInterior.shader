Shader "Hanbit/Interior" {
 Properties { _MainTex("Lagoon",2D)="white"{} _Tint("Surface",Vector)=(1,1,1,1) _Marine("Marine",Float)=0 _Kind("Material",Float)=0 }
 SubShader { Tags {"RenderType"="Opaque"} Pass {
 Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Tint; float _Kind, _Marine;
 struct V { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
 V vert(appdata_base a){
 V o; o.pos=UnityObjectToClipPos(a.vertex);o.w=mul(unity_ObjectToWorld,a.vertex).xyz;
 o.n=UnityObjectToWorldNormal(a.normal);o.uv=a.vertex.xy*float2(.00625,.01388889)+float2(.5,.25);return o;
 }
 float hash(float2 p){return frac(52.982*frac(dot(p,float2(.06711,.00583))));}
 float surfaceNoise(float2 p){
 float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);}
 float4 frag(V i):SV_Target{
 float3 p=i.w,n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-p);
 float t=_Time.y;
 float3 c=_Tint.rgb;
 float aqua=_Marine;
 if(_Kind==12){
 float2 uv=i.uv;
 uv.x+=.0013*sin(uv.y*37+t*.84+sin(uv.x*27+t));
 uv.y+=.002*cos(uv.x*50+t*.63);
 float3 sea=tex2D(_MainTex,clamp(uv,.002,.998)).rgb;
 #ifndef UNITY_COLORSPACE_GAMMA
 sea=LinearToGammaSpace(sea);
 #endif
 c=sea*(1+.14*sin(uv.x*59+t+uv.y*4)*uv.y)+float3(.02,.065,.1)*pow(1-saturate(abs(dot(v,n))),3);
 }else if(_Kind==5){c=lerp(float3(.54,.78,.96),1.0,surfaceNoise(p.xz*.38));}
 else if(_Kind!=4 && _Kind!=11){
 float2 q=abs(n.y)>.55?p.xz:float2(abs(n.x)>.6?p.z:p.x,p.y);
 float grain=surfaceNoise(q*float2(33,1.8)+surfaceNoise(q*3)*.65);
 float shade=.72+.21*dot(n,normalize(float3(.35,.82,-.42)))+.07*surfaceNoise(q*4);
 if(_Kind==1||_Kind==10||_Kind==8)shade*=.83+.26*grain;
 if(_Kind==0||_Kind==9)shade*=.95+.085*surfaceNoise(q*3)+.04*surfaceNoise(q*65);
 if((_Kind==0||_Kind==8)&&p.y<.03){
 float2 tile=q*(_Kind==8?float2(4,.41):float2(.8,.8));
 tile.y+=_Kind==8?hash(floor(tile.xx)):0;
 float2 edge=abs(frac(tile)-.5);shade*=1-.21*smoothstep(.484,.499,max(edge.x,edge.y));
 float2 grid=(q+float2(2,1))*.5;
 float2 bars=abs(frac(grid)-.5);
 float sun=(1-smoothstep(5.5,6.1,abs(q.x+2)))*(1-smoothstep(.415,.5,max(bars.x,bars.y)));
 shade+=sun*.32*(1-aqua);
 float r=length((p.xz-float2(0,1))/float2(8.5,4.2));
 shade*=lerp(.56+.44*smoothstep(1,1.16,r),1,aqua);
 shade*=lerp(.65+.35*smoothstep(0,1.3,12.8-abs(p.z)),1,aqua);
 }
 c*=shade*lerp(1,.62,aqua);
 float glow=exp(-abs(p.y-.51)*2.6)*smoothstep(10,11.8,abs(p.z));
 glow+=exp(-length(float2((frac(p.x*.25+.5)-.5)*4,(p.y-3.7)*.62))*1.65)*smoothstep(10.5,11.5,abs(p.z));
 c+=glow*float3(.55,.27,.065)*(1-aqua);
 if(_Kind==3||_Kind==2)c+=.29*pow(1-saturate(abs(dot(v,n))),3);
 float wave=sin(q.x*3+t*.6+sin(q.y*2))+cos(q.y*2.6+t*.72+sin(q.x*2));
 c+=aqua*float3(.01,.39,.62)*exp(-abs(i.w.z-unity_ObjectToWorld._m23)*.13)*(.54+.45*exp(-5*abs(wave)));
 }
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 return float4(c,1);
 }
 ENDCG
 } }
}
