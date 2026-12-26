Shader "KarmicCycle/Prototype"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert addshadow noforwardadd
        fixed4 _Color;
        struct Input { float3 worldPos; };
        void surf(Input input, inout SurfaceOutput output)
        {
            output.Albedo = _Color.rgb;
            output.Emission = _Color.rgb * 0.1;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
