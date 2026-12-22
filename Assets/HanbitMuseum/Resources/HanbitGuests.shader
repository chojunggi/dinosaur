Shader "Hanbit/Guest Fabric"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd addshadow
        struct Input { float4 color : COLOR; };
        void surf(Input IN, inout SurfaceOutput o)
        {
            o.Albedo=IN.color.rgb;
            o.Emission=IN.color.rgb*.21;
            o.Alpha=1;
        }
        ENDCG
    }
}
