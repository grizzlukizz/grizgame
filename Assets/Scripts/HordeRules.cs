using System;

namespace Zone04
{
    internal enum EnemyKind {
        Walker, Runner, Armored, Spitter, Caller, Boss, Charger, Bloater, Regenerator,
        Crawler, Warden, SplitSpitter, Berserker, Medic, Breaker, Overseer, Leaper
    }

    internal enum WavePattern { Standard, Swarm, Armor, Acid, Volatile, Regrowth, Guard, Frenzy, Support, Quake, Leap }

    internal static class HordeRules
    {
        public static int WaveSize(int wave,int difficulty) =>
            Math.Min(120,(int)Math.Round((11+Math.Min(wave,120)*7)*(.86+.21*difficulty)));

        public static int ActiveLimit(int wave,int difficulty) =>
            Math.Min(80,38+Math.Min(wave,10)*4+3*difficulty);

        public static float SpawnInterval(int wave,int difficulty,WavePattern pattern) =>
            Math.Max(.13f,.66f-wave*.033f)*(1.18f-.18f*difficulty)*(pattern==WavePattern.Swarm?.78f:1);

        public static WavePattern Pattern(int seed,int wave)
        {
            if(wave<3 || wave%5==0) return WavePattern.Standard;
            int options=wave>=12?11:wave==11?9:wave>=10?8:wave>=8?7:wave>=6?5:wave>=4?4:2;
            return (WavePattern)Variant(seed,wave,options);
        }

        public static int Variant(int seed,int wave,int options)
        {
            unchecked
            {
                uint value=(uint)seed ^ ((uint)wave*0x9E3779B9u);
                value=(value ^ (value>>16))*0x7FEB352Du;
                return (int)((value ^ (value>>15))%(uint)options);
            }
        }

        public static bool IsBoss(EnemyKind kind) => kind is EnemyKind.Boss or EnemyKind.Overseer;

        public static bool IsElite(EnemyKind kind) =>
            kind==EnemyKind.Armored || kind==EnemyKind.Warden || IsBoss(kind) ||
            kind==EnemyKind.Regenerator || kind==EnemyKind.Berserker || kind==EnemyKind.Charger ||
            kind==EnemyKind.Medic || kind==EnemyKind.Breaker;

        public static EnemyKind Select(int wave,int pending,WavePattern pattern,float roll)
        {
            if(wave%5==0 && pending==1) return wave%15==0?EnemyKind.Overseer:EnemyKind.Boss;
            if(roll<.46f)
            {
                switch(pattern)
                {
                    case WavePattern.Swarm: return roll<.20f?EnemyKind.Crawler:EnemyKind.Runner;
                    case WavePattern.Armor: return EnemyKind.Armored;
                    case WavePattern.Acid: return wave>=7 && roll<.21f?EnemyKind.SplitSpitter:EnemyKind.Spitter;
                    case WavePattern.Volatile: return EnemyKind.Bloater;
                    case WavePattern.Regrowth: return EnemyKind.Regenerator;
                    case WavePattern.Guard: return EnemyKind.Warden;
                    case WavePattern.Frenzy: return EnemyKind.Berserker;
                    case WavePattern.Support: return roll<.13f?EnemyKind.Medic:EnemyKind.Runner;
                    case WavePattern.Quake: return roll<.25f?EnemyKind.Breaker:EnemyKind.Armored;
                    case WavePattern.Leap: return roll<.29f?EnemyKind.Leaper:EnemyKind.Runner;
                }
            }
            if(wave>=4 && roll>=.97f) return EnemyKind.Leaper;
            if(wave>=5 && roll>=.84f && roll<.90f) return EnemyKind.Medic;
            if(wave>=4 && roll>=.90f && roll<.97f) return EnemyKind.Breaker;
            if(wave>=10 && roll<.05f) return EnemyKind.Berserker;
            if(wave>=8 && roll<.10f) return EnemyKind.Warden;
            if(wave>=8 && roll<.16f) return EnemyKind.Regenerator;
            if(wave>=7 && roll<.22f) return EnemyKind.SplitSpitter;
            if(wave>=6 && roll<.28f) return EnemyKind.Caller;
            if(wave>=5 && roll<.35f) return EnemyKind.Bloater;
            if(wave>=4 && roll<.43f) return EnemyKind.Spitter;
            if(wave>=3 && roll<.50f) return EnemyKind.Charger;
            if(wave>=2 && roll<.62f) return EnemyKind.Armored;
            if(wave>=2 && roll<.74f) return EnemyKind.Crawler;
            if(wave>=2 && roll<.84f) return EnemyKind.Runner;
            return EnemyKind.Walker;
        }
    }
}
