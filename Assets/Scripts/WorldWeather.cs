using System;

namespace Zone04
{
    internal enum WeatherKind { Clear, Rain, Mist }

    internal readonly struct WeatherFrame
    {
        public readonly int Minute;
        public readonly WeatherKind Kind;
        public readonly float Rain, Mist, Daylight;

        public WeatherFrame(int minute,WeatherKind kind,float rain,float mist,float daylight)
        {
            Minute=minute; Kind=kind; Rain=rain; Mist=mist; Daylight=daylight;
        }

        public string Clock => $"{Minute/60:00}:{Minute%60:00}";
        public string Label => Kind switch {WeatherKind.Rain=>"Дождь",WeatherKind.Mist=>"Туман",_=>"Ясно"};
    }

    internal static class WorldWeather
    {
        public const float DaySeconds=288;
        public const float TransitionSeconds=9;

        public static WeatherFrame Sample(int seed,int startMinute,float elapsed)
        {
            elapsed=Math.Max(0,elapsed);
            uint code=unchecked((uint)seed*1664525u+1013904223u);
            int initial=(int)((code>>12)%3);
            int rotation=(code & 256)==0?1:2;
            float period=60+(code>>16)%16;
            int cycle=(int)(elapsed/period);
            var kind=(WeatherKind)((initial+cycle%3*rotation)%3);
            float rain=kind==WeatherKind.Rain?1:0;
            float mist=kind==WeatherKind.Mist?1:0;
            if(cycle>0)
            {
                var previous=(WeatherKind)((initial+(cycle-1)%3*rotation)%3);
                float t=Math.Clamp((elapsed-cycle*period)/TransitionSeconds,0,1);
                t=t*t*(3-2*t);
                rain=(previous==WeatherKind.Rain?1-t:0)+rain*t;
                mist=(previous==WeatherKind.Mist?1-t:0)+mist*t;
            }
            double solar=(startMinute+(double)elapsed*1440/DaySeconds)%1440;
            float daylight=(float)Math.Max(0,Math.Sin((solar-360)*Math.PI/720));
            return new WeatherFrame((int)solar,kind,rain,mist,daylight);
        }
    }
}
