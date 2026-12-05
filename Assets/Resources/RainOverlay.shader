Shader "Zone04/RainOverlay"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _WeatherAge ("Weather age", Float) = 0
        _RainLevel ("Rain amount", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            float _WeatherAge, _RainLevel;

            Varyings vert(Input input)
            {
                Varyings output;
                output.vertex=UnityObjectToClipPos(input.vertex);
                output.uv=input.uv;
                return output;
            }

            float streak(float2 uv,float density,float speed)
            {
                float column=(uv.x+uv.y*.27)*density;
                float id=floor(column);
                float seed=frac(sin(id*121.55+density)*4375.52);
                float width=1-smoothstep(.04,.13,abs(frac(column)-.5));
                float time=frac(uv.y*(5+seed*3)+_WeatherAge*(speed+seed)+seed*93);
                float length=smoothstep(.80,.97,time)*(1-smoothstep(.985,1,time));
                return width*length*step(.40,seed);
            }

            fixed4 frag(Varyings input):SV_Target
            {
                float2 uv=input.uv;
                uv.x*=(_ScreenParams.x/_ScreenParams.y);
                float droplets=streak(uv,71,2.4)*.26+streak(uv,112,3.8)*.16;
                return fixed4(.69,.80,.95,saturate(droplets*_RainLevel));
            }
            ENDCG
        }
    }
}
