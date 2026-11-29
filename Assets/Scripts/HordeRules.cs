namespace Zone04
{
    internal enum EnemyKind { Walker, Runner, Armored, Spitter, Caller, Boss, Charger, Bloater, Regenerator }
    internal enum WavePattern { Standard, Swarm, Armor, Acid, Volatile, Regrowth }

    internal static class HordeRules
    {
        public static WavePattern Pattern(int seed,int wave)
        {
            if(wave<3 || wave%5==0) return WavePattern.Standard;
            int options=wave>=8?6:wave>=6?5:wave>=4?4:2;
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

        public static EnemyKind Select(int wave,int pending,WavePattern pattern,float roll)
        {
            if(wave%5==0 && pending==1) return EnemyKind.Boss;
            if(roll<.48f)
            {
                switch(pattern)
                {
                    case WavePattern.Swarm: return EnemyKind.Runner;
                    case WavePattern.Armor: return EnemyKind.Armored;
                    case WavePattern.Acid: return EnemyKind.Spitter;
                    case WavePattern.Volatile: return EnemyKind.Bloater;
                    case WavePattern.Regrowth: return EnemyKind.Regenerator;
                }
            }
            if(wave>=8 && roll<.07f) return EnemyKind.Regenerator;
            if(wave>=5 && roll<.15f) return EnemyKind.Bloater;
            if(wave>=6 && roll<.22f) return EnemyKind.Caller;
            if(wave>=4 && roll<.32f) return EnemyKind.Spitter;
            if(wave>=3 && roll<.43f) return EnemyKind.Charger;
            if(wave>=2 && roll<.56f) return EnemyKind.Armored;
            if(wave>=2 && roll<.73f) return EnemyKind.Runner;
            return EnemyKind.Walker;
        }
    }
}
