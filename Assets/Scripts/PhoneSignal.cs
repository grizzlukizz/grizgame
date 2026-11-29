namespace Zone04
{
    internal sealed class PhoneSignal
    {
        public const int WaveInterval=5;
        public const int RicochetStep=5;

        private int usedWindow;
        public int Calls { get; private set; }
        public int RicochetPercent => (System.Math.Min(Calls,19)+1)*RicochetStep;
        public float PlayerDamage => 1+.14f*Calls;
        public float ZombieSpeed => 1+.10f*Calls;
        public float ZombieDamage => 1+.08f*Calls;

        public bool Ready(int wave) => wave/WaveInterval>usedWindow;

        public bool TryAnswer(int wave)
        {
            if(!Ready(wave)) return false;
            usedWindow=wave/WaveInterval;
            Calls++;
            return true;
        }

        public int NextWave(int wave) => (wave/WaveInterval+1)*WaveInterval;
    }
}
