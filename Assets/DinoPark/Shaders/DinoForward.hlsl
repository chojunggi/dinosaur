#ifndef DINOPARK_FORWARD
#define DINOPARK_FORWARD
#include "DinoCommon.hlsl"

#define TEX(uv) tex2D(_BaseMap, uv)

#if defined(_KIND_SKIN)
float SkinAt(float3 p, float3 n)
{
    float3 f = pow(abs(normalize(n)), 5); f /= dot(f, 1);
    p += .036 * sin(p.yzx * 4 + sin(p.zxy * 3)) + .007 * sin(p.zxy * 28);
    float3 q = p * _Skin.x + .028 * sin(p.yzx * 13 + sin(p.zxy * 8)) + .06 * sin(p.zxy * 4);
    return dot(f, float3(TEX(q.zy).r, TEX(q.xz).r, TEX(q.xy).r)) * (.78 + .43 * TEX(p.xy * .17 + p.z * .09).r);
}
#endif

float3 BumpNormal(float3 pos, float3 N, float2 dH, float face)
{
    float3 sx = normalize(ddx(pos)), sy = normalize(ddy(pos));
    float3 r1 = cross(sy, N), r2 = cross(N, sx);
    float det = dot(sx, r1) * face;
    float3 g = sign(det) * (dH.x * r1 + dH.y * r2);
    return normalize(abs(det) * N - g);
}

// Single GGX lobe for a dielectric (F0 = 0.04); light colours are already divided by PI.
float3 Shade(float3 albedo, float a, float3 N, float3 V, float3 L, float3 light)
{
    float nl = saturate(dot(N, L));
    float3 H = SafeNormalize(L + V);
    float nh = saturate(dot(N, H)), nv = saturate(dot(N, V)), vh = saturate(dot(V, H));
    float a2 = a * a, d = nh * nh * (a2 - 1) + 1;
    float D = a2 / max(1e-6, d * d);
    float G = .5 / max(1e-4, nl * sqrt(a2 + (1 - a2) * nv * nv) + nv * sqrt(a2 + (1 - a2) * nl * nl));
    float F = .04 + .96 * exp2((-5.55473 * vh - 6.98316) * vh);
    return light * nl * (albedo + D * G * F);
}

float3 SkyLod(float3 dirWS, float lod)
{
    float3 d = normalize(Mirror(dirWS));
    float2 uv = float2(atan2(d.z, d.x) / (2 * DP_PI) + .5, asin(clamp(d.y, -1, 1)) / DP_PI + .5);
    return GammaToLinearSpace(tex2Dlod(_SkyTex,float4(uv,0,lod)).rgb);
}

float4 ForwardFragment(Varyings i, bool front : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float face = front ? 1 : -1;
    float3 albedo = _BaseColor.rgb * i.color;
    float3 N = normalize(i.normalWS) * face;
    float rough = _Roughness;

#if defined(_KIND_SKIN)
    float h = SkinAt(i.detail, i.detailN);
    albedo *= pow(max(h * _Skin.z, 0), 1.92) * (.84 + .31 * TEX(i.detail.xy * .067 + i.detail.z * .044).r)
            * lerp(_SkinShade.x, 1, smoothstep(_SkinShade.y, _SkinShade.z, i.detail.y));
    float2 dH = _Skin.y * float2(SkinAt(i.detail + ddx(i.detail), i.detailN) - h, SkinAt(i.detail + ddy(i.detail), i.detailN) - h);
    N = BumpNormal(i.positionWS, N, dH, face);
#elif defined(_KIND_WHALE)
    float3 wh = i.detail;
    float2 wp = float2(wh.x, wh.y + .33 * wh.z);
    albedo *= .62 + .57 * TEX(wp * .09 + .012 * sin(wp.yx * 4)).r + .39 * TEX(wp * .31).r;
    float grooves = abs(sin(atan2(wh.z, -wh.y) * 39 + wh.x * .07));
    albedo *= 1 - .24 * (1 - smoothstep(.02, .55, grooves)) * smoothstep(.2, 2, wh.x) * smoothstep(0, .7, -wh.y);
#else
    albedo *= GammaToLinearSpace(TEX(i.uv).rgb);
    if (_Bump > 0)
    {
        float hb = TEX(i.uv).r;
        float2 dH = _Bump * float2(TEX(i.uv + ddx(i.uv)).r - hb, TEX(i.uv + ddy(i.uv)).r - hb);
        N = BumpNormal(i.positionWS, N, dH, face);
    }
#endif

    float a = max(rough * rough, .003);
    float3 V = normalize((_WorldSpaceCameraPos-i.positionWS));
    float3 color;

#if defined(_VIEWMODEL)
    // First-person hands have their own small light rig.
    color = albedo * lerp(float3(.515, .231, .145), float3(1, .923, .855), N.y * .5 + .5) * (1.8 / DP_PI);
    color += Shade(albedo, a, N, V, normalize(float3(2, 4, 2)), _ParkFillColor.rgb);
    return float4(LinearToGammaSpace(color), 1);
#else
    float3 ambient = lerp(_ParkHemiGround.rgb, _ParkHemiSky.rgb, N.y * .5 + .5);
    ambient += lerp(_ParkEnvSide.rgb, N.y > 0 ? _ParkEnvUp.rgb : _ParkEnvDown.rgb, N.y * N.y);
    color = albedo * ambient;

    float nv = saturate(dot(N, V));
    float4 r = rough * float4(-1, -.0275, -.572, .022) + float4(1, .0425, 1.04, -.04);
    float a004 = min(r.x * r.x, exp2(-9.28 * nv)) * r.x + r.y;
    float2 ab = float2(-1.04, 1.04) * a004 + r.zw;
    color += SkyLod(reflect(-V, N), rough * 8) * _ParkEnvIntensity * (.04 * ab.x + ab.y);

    color += Shade(albedo, a, N, V, normalize(_WorldSpaceLightPos0.xyz), _LightColor0.rgb * SHADOW_ATTENUATION(i));
    color += Shade(albedo, a, N, V, normalize(_ParkRimDir.xyz), _ParkRimColor.rgb);

    float z = (-mul(UNITY_MATRIX_V,float4(i.positionWS,1)).z) * _ParkFogColor.a;
    color = lerp(_ParkFogColor.rgb, color, exp(-z * z));
    return float4(LinearToGammaSpace(color), 1);
#endif
}
#endif

