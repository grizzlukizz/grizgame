using UnityEngine;
using UnityEngine.Rendering;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly int WetnessId=Shader.PropertyToID("_ZoneWetness");
        private static readonly int FogColorId=Shader.PropertyToID("_ZoneFogColor");
        private static readonly int FogRangeId=Shader.PropertyToID("_ZoneFogRange");
        private static readonly int WeatherAgeId=Shader.PropertyToID("_WeatherAge");
        private static readonly int RainLevelId=Shader.PropertyToID("_RainLevel");
        private static readonly Color NightSky=Models.Tint("1D293F");
        private static readonly Color NightTint=Models.Tint("B4D3FF");
        private static readonly Color NightAmbient=Models.Tint("667F9E");
        private static readonly Color RainShade=Models.Tint("394B65");
        private static readonly Color FogShade=Models.Tint("8393A9");
        private static readonly int[] StartingTimes={510,560,985,1070,590,440,1010};
        private WeatherFrame weather;
        private Material weatherMaterial;
        private AudioSource rainfall;
        private float nextWeatherSample;
        private int startingMinute;
        private bool showWeather,rainShaderTried;

        private void BeginWeather()
        {
            startingMinute=watch!=null?1320:StartingTimes[map.Layout.Palette];
            nextWeatherSample=0;
            RenderSettings.ambientMode=AmbientMode.Flat;
            UpdateWeatherLighting();
        }

        private void UpdateWeatherLighting()
        {
            if(elapsed<nextWeatherSample) return;
            nextWeatherSample=elapsed+.10f;
            weather=WorldWeather.Sample(map.Layout.Seed,startingMinute,elapsed);
            var district=DistrictLight[map.Layout.Palette];
            float day=Mathf.Lerp(.04f,1,weather.Daylight);
            float overcast=weather.Rain*.66f+weather.Mist*.42f;
            Color sky=Color.Lerp(Color.Lerp(NightSky,Models.Tint(district.Sky),day),RainShade,overcast);
            view.backgroundColor=sky;
            sun.color=Color.Lerp(NightTint,Models.Tint(district.Sun),day*(1-overcast));
            sun.intensity=district.Intensity*Mathf.Lerp(.31f,1,day)*(1-overcast*.48f);
            float bearing=district.Bearing+Mathf.Sin(weather.Minute*Mathf.PI/720)*38;
            sun.transform.rotation=Quaternion.Euler(Mathf.Lerp(23,54,day),bearing,0);
            RenderSettings.ambientLight=Color.Lerp(NightAmbient,Models.Tint(district.Ambient),day);
            float haze=Mathf.Clamp01(weather.Mist*.90f+weather.Rain*.43f+.17f);
            float fogStart=Mathf.Lerp(33,16,haze), fogEnd=Mathf.Lerp(104,48,haze);
            Shader.SetGlobalColor(FogColorId,Color.Lerp(sky,FogShade,weather.Mist*.77f));
            // Apply the distance fog in the arena shader so runtime weather has no stripped fog variants.
            Shader.SetGlobalVector(FogRangeId,new Vector4(fogStart,1/(fogEnd-fogStart),0,0));
            Shader.SetGlobalFloat(WetnessId,weather.Rain);
        }

        private void DrawRain()
        {
            if(!showWeather || weather.Rain<=.025f) return;
            if(!rainShaderTried)
            {
                rainShaderTried=true;
                Shader shader=Resources.Load<Shader>("RainOverlay");
                if(shader!=null && shader.isSupported)
                    weatherMaterial=new Material(shader) {hideFlags=HideFlags.HideAndDontSave};
            }
            if(weatherMaterial==null) return;
            weatherMaterial.SetFloat(WeatherAgeId,elapsed);
            weatherMaterial.SetFloat(RainLevelId,weather.Rain*(reducedFlashes?.59f:1));
            Graphics.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture,weatherMaterial);
        }

        private void UpdateRainSound()
        {
            if(rainfall==null && weather.Rain>.02f && ambienceVolume>0)
            {
                AudioClip clip=GetSound("rainfall");
                if(clip==null) return;
                rainfall=view.gameObject.AddComponent<AudioSource>();
                rainfall.playOnAwake=false;
                rainfall.loop=true;
                rainfall.clip=clip;
                rainfall.volume=0;
                rainfall.Play();
            }
            if(rainfall==null) return;
            float level=ambienceVolume*weather.Rain*(state==ScreenState.Playing?.63f:.25f);
            rainfall.volume=Mathf.MoveTowards(rainfall.volume,level,Time.unscaledDeltaTime*.75f);
        }
    }
}
