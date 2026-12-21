// Evaluate albedo and photographic textures in display space, convert once on output.
sampler2D _Clouds, _Surfaces, _Zelkova, _Market, _Signs;
float3 photo(float3 c){
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return LinearToGammaSpace(c);
#endif
}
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
float3 horizon(){return float3(.79,.836,.865);}
float3 daylight(float3 ray) {
    float h=max(ray.y,0.);
    float angle=atan2(ray.x,ray.z+.00001);
    // Wrap the rear hemisphere at the same texel so turning around has no seam.
    angle-=sign(angle)*.156518*smoothstep(2.45,3.14159,abs(angle));
    float2 uv=float2(.38+angle*.335,h*1.26);
    uv=1.-abs(frac(uv*.5)*2.-1.);
    float3 sky=photo(tex2D(_Clouds,uv).rgb);
    sky=lerp(sky,float3(.164,.339,.596),smoothstep(.69,1.,h));
    return lerp(horizon(),sky,smoothstep(.0,.103,h));
}
// A pixel inset and mirrored addressing keep the four surface scans separate.
float3 scanTile(float2 p,float2 offset){
    float2 m=abs(frac(p*.5)*2.-1.);
    return photo(tex2D(_Surfaces,offset+.013+.474*m).rgb);
}
float3 facade(float3 p,float3 n,float3 ray,float3 tint,float kind) {
    float2 uv=float2((abs(n.x)>.5?p.z:p.x)*.362,p.y*.30303);
    float2 f=abs(frac(uv)-.5);
    float2 aa=clamp(fwidth(uv)*.51,float2(.009,.009),float2(.49,.49));
    float2 frame=kind>1.5?float2(.474,.431):float2(.375,.334);
    float2 mask=1.-smoothstep(frame-aa,frame+aa,f);
    float2 bars=1.-smoothstep(float2(.008,.012),float2(.008,.012)+aa,f);
    float light=hash21(floor(uv))-.5;
    float3 reflected=reflect(ray,n);
    float3 glass=lerp(float3(.085,.141,.177),float3(.43,.56,.68),smoothstep(-.14,.42,reflected.y));
    glass+=.071*sin(floor(uv.x)*.48+2.)+.105*light;
    glass+=.05*smoothstep(.35,.47,light);
    glass*=1.-.44*bars.x-.17*bars.y;
    if(kind>1.5){
        glass+=.13*pow(1.-abs(dot(n,ray)),3.);
        tint=lerp(tint*.54,glass*.86+tint*.19,mask.x*mask.y);
    }else{
        float3 curtains=lerp(glass,float3(.64,.63,.56),smoothstep(.25,.42,light)*.62);
        tint=lerp(tint*.95,curtains,mask.x*mask.y);
        tint*=.85+.15*smoothstep(0.,.095,frac(uv.y));
    }
    return tint*(.69+.31*smoothstep(0.,24.,p.y));
}
float3 surface(float3 p,float3 n,float3 tint,float kind,float3 eye,float shade,float2 st){
    float dist=length(p-eye);
    float3 ray=normalize(p-eye);
    float3 sun=normalize(float3(-.57,.76,-.32));
    float3 c=tint;
    float2 planar=abs(n.y)>.6?p.xz:float2(abs(n.x)>.7?p.z:p.x,p.y);
    float lambert=max(0.,dot(n,sun));
    if(kind>6.5 && kind<7.5){
        float4 plant=tex2D(_Zelkova,st);
        if(plant.a<.39) discard;
        c=photo(plant.rgb)*tint;
        // Pre-lit crowns use a wrap term independent of the orientation of the card.
        lambert=.72;
        shade=.7+.3*shade;
    }else if(kind>7.5 && kind<8.5){
        c=photo(tex2D(_Market,st).rgb);
        lambert=.77;
    }else if(kind>9.5){
        c=photo(tex2D(_Signs,st).rgb);
        lambert=.78;
    }else if(kind>2.5 && dist<345.){
        if(kind<3.5){
            c=scanTile(planar*.236,float2(0.,.5))*1.17;
            c*=.86+.27*noise2(planar*.28);
            c+=float3(.005,.013,.021);
        }else if(kind<4.5){
            c=scanTile(planar*.302,float2(.5,.5))*1.21;
            float2 grid=planar*float2(.84,1.68);
            grid.x+=floor(grid.y)*.5;
            float2 seams=abs(frac(grid)-.5);
            float2 blur=clamp(fwidth(grid),float2(.003,.003),float2(.08,.08));
            float2 crack=smoothstep(.491-blur,.491+blur,seams);
            c*=1.-.31*max(crack.x,crack.y);
            c*=.91+.12*hash21(floor(grid));
        }else if(kind<5.5){
            c=scanTile(planar*.204,float2(0.,0.));
            c*=float3(.83,.99,.79)*(.78+.44*noise2(planar*.39));
        }else if(kind<6.5){
            c=scanTile(planar*.26,float2(.5,0.));
            c*=float3(1.13,1.04,.95);
        }else c*=.58+scanTile(planar*.37,float2(0.,.5))*1.3;
        c=lerp(c,tint,smoothstep(225.,345.,dist));
    }else if(kind>.5 && kind<2.5 && abs(n.y)<.15){
        c=facade(p,n,ray,tint,kind);
    }else if(kind<.5 && dist<115.){
        c*=.9+.16*noise2(planar*1.1)+.08*(hash21(floor(planar*54.))-.5);
    }
    float3 lit=c*(float3(.49,.571,.677)+float3(.775,.643,.468)*lambert*shade+.037*max(0.,n.y));
    float fog=1.-exp(-dist*.000345);
    fog=lerp(fog,1.,smoothstep(1520.,2190.,dist));
    return lerp(lit,horizon(),fog);
}
float2 ripples(float3 p,float3 eye,float clockSec){
    float2 uv=p.xz*float2(.58,2.7);
    float a=noise2(uv+clockSec*.63);
    float b=noise2(uv*.41-clockSec*.37);
    float chop=noise2(uv*2.8+clockSec*.83);
    return (float2(a,b)*.72+.28*chop-.5)*float2(.013,.053)*(.58+.42*smoothstep(0.,100.,length(p-eye)));
}
float3 river(float3 p,float3 eye,float2 ripple,float3 reflection) {
    float3 ray=normalize(p-eye);
    float f=pow(1.-abs(ray.y),4.);
    float3 deep=lerp(float3(.06,.201,.223),float3(.106,.284,.318),f);
    float3 c=lerp(deep,reflection,.265+.46*f);
    c+=ripple.y*2.8+ripple.x*3.1;
    c+=float3(.72,.67,.58)*smoothstep(.014,.022,ripple.y);
    return lerp(c,horizon(),smoothstep(700.,2060.,length(p-eye)));
}
