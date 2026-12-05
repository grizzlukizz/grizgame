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
        #pragma surface surf Standard finalcolor:WeatherFog nofog addshadow noforwardadd nolightmap nodynlightmap novertexlights exclude_path:deferred
        #pragma target 3.0

        struct Input { float3 worldPos; float3 worldNormal; };
        UNITY_INSTANCING_BUFFER_START(PartColors)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
            UNITY_DEFINE_INSTANCED_PROP(half, _Glow)
        UNITY_INSTANCING_BUFFER_END(PartColors)
        half _Glossiness;
        half _Metallic;
        half _ZoneWetness;
        half4 _ZoneFogColor;
        float4 _ZoneFogRange;

        void surf(Input info, inout SurfaceOutputStandard o)
        {
            o.Albedo = UNITY_ACCESS_INSTANCED_PROP(PartColors, _Color).rgb;
            o.Emission = o.Albedo * UNITY_ACCESS_INSTANCED_PROP(PartColors, _Glow);
            half wet=_ZoneWetness*saturate(info.worldNormal.y);
            o.Albedo *= 1-wet*.17;
            o.Smoothness = saturate(_Glossiness+wet*.38);
            o.Metallic = _Metallic;
            o.Alpha = 1;
        }
        void WeatherFog(Input info, SurfaceOutputStandard o, inout fixed4 scene)
        {
            float depth=-mul(UNITY_MATRIX_V,float4(info.worldPos,1)).z;
            half fog=saturate((depth-_ZoneFogRange.x)*_ZoneFogRange.y);
            scene.rgb=lerp(scene.rgb,_ZoneFogColor.rgb,fog);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
