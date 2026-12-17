#ifndef DINOPARK_COMMON
#define DINOPARK_COMMON
// Shared by every pass of DinoPark/Surface.
// The content was authored in a right-handed, X-mirrored space (glTF / three.js).
// "three-space" below always means float3(-x, y, z) of the Unity value.
#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "AutoLight.cginc"
#define SafeNormalize normalize

sampler2D _BaseMap;
sampler2D _SkyTex;

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float4 _BaseColor;
    float  _Roughness;
    float  _Bump;
    float  _VertexColor;
    float  _Cull;
    float4 _Skin;       // x texture scale, y bump, z gain, w 1 = sample in rig space instead of object space
    float4 _SkinShade;  // x darkest, y from height, z to height
    float4 _WhaleOffset;
    float4 _Bend;       // x start, y end, z how far the neck drops (metres, object space)
    float4 _Tail;       // x power, y phase
    float4 _Rig;        // x swing, y beat, z pulse, w head rise minus bow
    float4 _RigRange;   // x neck start, y neck end, z 1 = procedural legs
    float4x4 _RigW2L;
    float4x4 _RigL2W;
CBUFFER_END

// Set by ParkEnvironment
float4 _ParkHemiSky, _ParkHemiGround;
float4 _ParkEnvUp, _ParkEnvSide, _ParkEnvDown;   // irradiance of the sky picture / PI, already times intensity
float  _ParkEnvIntensity;
float4 _ParkFogColor;                            // a = density
float4 _ParkRimColor, _ParkRimDir;
float4 _ParkFillColor;

#define DP_PI 3.14159265

float3 Mirror(float3 v) { return float3(-v.x, v.y, v.z); }

void DeformObject(inout float3 p, inout float3 n)
{
    // Neck bend: y' = y - g(x). Normals follow the inverse transpose of that shear.
    float x = -p.x;
    float span = max(1e-4, _Bend.y - _Bend.x);
    float t = saturate((x - _Bend.x) / span);
    p.y -= _Bend.z * t * t * (3 - 2 * t);
    n.x -= _Bend.z * 6 * t * (1 - t) / span * n.y;

    // Whale fluke
    float w = smoothstep(3, 16, -x);
    p.y += _Tail.x * w * sin(_Tail.y + x * .22) * 1.24;
}

void DeformRig(inout float3 positionWS)
{
#if defined(_KIND_UPLOAD)
    float3 h = Mirror(mul(_RigW2L, float4(positionWS, 1)).xyz);
    if (_RigRange.z > .5)
    {
        // The photoreal rex has no skeleton: step and sway are done here.
        float leg = (1 - smoothstep(1.75, 3.2, h.y)) * (1 - smoothstep(1.56, 2.17, abs(h.x)));
        float u = frac(_Rig.y / (2 * DP_PI) + step(0, h.z) * .5);
        float a = smoothstep(.58, 1, u);
        h.x += leg * _Rig.x * 2.19 * (.29 - min(.58, u) + .58 * a);
        h.y += leg * _Rig.x * .205 * sin(DP_PI * a);
        h.z += _Rig.x * .23 * sin(_Rig.y + h.x * .44) * (1 - smoothstep(-5, -1, h.x));
        h.y += _Rig.z * .035 * smoothstep(1, 3, h.y);
    }
    h.y += smoothstep(_RigRange.x, _RigRange.y, h.x) * _Rig.w;
    positionWS = mul(_RigL2W, float4(Mirror(h), 1)).xyz;
#endif
}

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 color      : COLOR;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS   : TEXCOORD2;
    float3 detail     : TEXCOORD3;   // three-space position used by the skin patterns
    float3 detailN    : TEXCOORD4;
    float3 color      : TEXCOORD5;
    float4 _ShadowCoord:TEXCOORD6;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings BaseVertex(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p = v.positionOS.xyz, n = v.normalOS;
    o.detail = Mirror(p);
    o.detailN = n;
    DeformObject(p, n);
    float3 ws = mul(unity_ObjectToWorld,float4(p,1)).xyz;
    DeformRig(ws);
    o.positionWS = ws;
    o.normalWS = UnityObjectToWorldNormal(n);
#if defined(_KIND_SKIN)
    if (_Skin.w > .5)
    {
        o.detail = Mirror(mul(_RigW2L, float4(ws, 1)).xyz);
        o.detailN = mul((float3x3)_RigW2L, o.normalWS);
    }
#elif defined(_KIND_WHALE)
    o.detail += _WhaleOffset.xyz;
#endif
    o.uv = v.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
    o.color = lerp(1, v.color.rgb, _VertexColor);
    o.positionCS = UnityWorldToClipPos(ws);
    #ifdef SHADOWS_SCREEN
    o._ShadowCoord=ComputeScreenPos(o.positionCS);
    #endif
    return o;
}
#endif


