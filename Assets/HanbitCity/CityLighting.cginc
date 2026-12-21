// All surface functions return display RGB, converted once at the end of each pass.
float hash21(float2 p) {
    float3 a=frac(float3(p.x,p.y,p.x)*float3(.1031,.1030,.0973));
    a+=dot(a,a.yzx+33.33);
    return frac((a.x+a.y)*a.z);
}
float noise2(float2 p) {
    float2 f=frac(p); p=floor(p); f=f*f*(3.-2.*f);
    return lerp(lerp(hash21(p),hash21(p+float2(1.,0.)),f.x),
                lerp(hash21(p+float2(0.,1.)),hash21(p+1.),f.x),f.y);
}
float3 horizon(){return float3(.84,.9,.915);}
float3 daylight(float3 ray) {
    float h=max(ray.y,0.);
    float3 sky=lerp(horizon(),float3(.21,.53,.83),1.-exp(-3.95*h));
    float2 p=ray.xz/(h+.115)*1.2;
    float clouds=noise2(p)+.52*noise2(p*2.7)+.23*noise2(p*6.);
    sky=lerp(sky,float3(1.,.996,.965),smoothstep(.95,1.37,clouds)*smoothstep(.02,.24,h)*.81);
    return sky+float3(.12,.075,.02)*pow(max(0.,dot(ray,normalize(float3(-.65,.62,.44)))),6.);
}
float3 surface(float3 p,float3 n,float3 base,float kind,float3 eye,float shade) {
    float dist=length(p-eye);
    float3 ray=normalize(p-eye);
    float3 sun=normalize(float3(-.57,.76,-.32));
    float3 c=base;
    if (kind>.5 && abs(n.y)<.15) {
        float2 uv=float2((abs(n.x)>.5?p.z:p.x)*.34,p.y*.30303);
        float2 f=abs(frac(uv)-.5);
        float2 aa=clamp(fwidth(uv)*.48,float2(.008,.008),float2(.49,.49));
        float2 size=kind>1.5?float2(.464,.425):float2(.33,.30);
        float2 mask=1.-smoothstep(size-aa,size+aa,f);
        float light=hash21(floor(uv))-.5;
        float3 reflected=reflect(ray,n);
        float3 glass=lerp(float3(.13,.28,.395),float3(.56,.76,.87),smoothstep(-.2,.32,reflected.y));
        glass+=.09*sin(floor(uv.x)*.48+2.)+.12*light;
        if (kind>1.5) {
            c=lerp(base*.73,glass*.62+base*.4,mask.x*mask.y);
            c+=.09*pow(1.-abs(dot(n,ray)),3.);
        } else {
            c=lerp(base,glass*.81+light*.16,mask.x*mask.y);
        }
        c*=.84+.16*smoothstep(0.,22.,p.y);
    } else if (n.y>.95 && dist<450.) {
        c+=(noise2(p.xz*.64)-.5)*.047+(hash21(floor(p.xz*24.))-.5)*.035;
    }
    float lambert=max(0.,dot(n,sun))*shade;
    float3 lit=c*(float3(.59,.668,.758)+float3(.52,.415,.302)*lambert+.06*max(0.,n.y));
    float fog=1.-exp(-dist*.00037);
    fog=lerp(fog,1.,smoothstep(1620.,2210.,dist));
    return lerp(lit,horizon(),fog);
}
float2 ripples(float3 p,float3 eye,float clockSec){
    float2 uv=p.xz*float2(.47,2.1);
    float a=noise2(uv+clockSec*.37);
    float b=noise2(uv*.39-clockSec*.24);
    return (float2(a,b)-.5)*float2(.009,.038)*(.55+.45*smoothstep(0.,80.,length(p-eye)));
}
float3 river(float3 p,float3 eye,float2 ripple,float3 reflection) {
    float3 ray=normalize(p-eye);
    float f=pow(1.-abs(ray.y),5.);
    float3 deep=lerp(float3(.065,.32,.38),float3(.21,.51,.605),f);
    float3 c=lerp(deep,reflection,.19+.46*f);
    c+=ripple.y*2.9+ripple.x*2.1;
    return lerp(c,horizon(),smoothstep(700.,2060.,length(p-eye)));
}
