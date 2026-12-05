Shader "Zone04/Surface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.22
        _Metallic ("Metallic", Range(0,1)) = 0
        _Glow ("Emission", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard addshadow noforwardadd nolightmap nodynlightmap novertexlights exclude_path:deferred
        #pragma target 3.0

        struct Input { float3 worldPos; };
        UNITY_INSTANCING_BUFFER_START(PartColors)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
            UNITY_DEFINE_INSTANCED_PROP(half, _Glow)
        UNITY_INSTANCING_BUFFER_END(PartColors)
        half _Glossiness;
        half _Metallic;

        void surf(Input info, inout SurfaceOutputStandard o)
        {
            o.Albedo = UNITY_ACCESS_INSTANCED_PROP(PartColors, _Color).rgb;
            o.Emission = o.Albedo * UNITY_ACCESS_INSTANCED_PROP(PartColors, _Glow);
            o.Smoothness = _Glossiness;
            o.Metallic = _Metallic;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
