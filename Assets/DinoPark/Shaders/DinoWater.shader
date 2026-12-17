Shader "DinoPark/Water"
{
    // Inside of a large sphere around the diver: depth gradient, sun shaft and rippling surface.
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Geometry-10" }
        Cull Off ZWrite Off
        Pass
        {
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _ParkWaterTime;
            struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.p = UnityObjectToClipPos(p); o.d = float3(-p.x, p.yz); return o; }
            float4 frag(V i) : SV_Target
            {
                float t = _ParkWaterTime;
                float3 v = normalize(i.d); float h = max(0, v.y);
                float3 c = lerp(float3(.002, .054, .105), float3(.032, .49, .58), pow(h, .73));
                float l = pow(max(dot(v, normalize(float3(-.35, .89, -.36))), 0), 18);
                float2 u = v.xz / (h + .13);
                u += .052 * sin(u.yx * 13 + sin(u * 5 + t)) + .013 * cos(u * 38 + sin(u.yx * 27 + t));
                float r = sin(u.x * 34 + sin(u.y * 27 + t) + sin(u.x * 19 - t)) * sin(u.y * 41 + sin(u.x * 23 + t));
                r += .45 * sin(u.y * 88 + sin(u.x * 53 + t)) * cos(u.x * 62);
                c += float3(.52, .83, .91) * l * (.86 + .24 * r) + .066 * r * h * h;
                c += float3(.06, .12, .14) * pow(max(0, sin(u.x * 17 + u.y * 5 + sin(u.x * 40) + t * .21)), 6) * h * h;
                return float4(LinearToGammaSpace(max(c, 0)), 1);
            }
            ENDCG
        }
    }
}

