using System;

namespace Zone04
{
    internal enum MatchMode { Survival, Evacuation, NightWatch }
    internal enum WatchStage { Connect, Hold, Supplies, Uplink, Evacuate, Complete }

    internal sealed class WatchMission
    {
        public const int SiteCount=5;
        public const float HoldRadius=4.2f;
        public const float UseRadius=2.2f;
        private int batteries;

        public WatchStage Stage { get; private set; }
        public float Remaining { get; private set; }
        public int Collected => (batteries & 1)+((batteries>>1) & 1);
        public bool IsHolding => Duration(Stage)>0;
        public bool IsAvailable(int battery) => Stage==WatchStage.Supplies && battery>=0 && battery<2 &&
            (batteries & (1<<battery))==0;
        public float Progress => IsHolding?1-Remaining/Duration(Stage):0;

        public bool Connect()
        {
            if(Stage!=WatchStage.Connect) return false;
            Enter(WatchStage.Hold);
            return true;
        }

        public bool Collect(int battery)
        {
            if(!IsAvailable(battery)) return false;
            batteries|=1<<battery;
            if(Collected==2) Enter(WatchStage.Uplink);
            return true;
        }

        public bool Advance(float dt,bool inZone,bool bossDefeated)
        {
            if(!IsHolding || !inZone || dt<=0) return false;
            Remaining=Math.Max(0,Remaining-dt);
            if(Remaining>0 || Stage==WatchStage.Uplink && !bossDefeated) return false;
            Enter(Stage+1);
            return true;
        }

        private void Enter(WatchStage stage)
        {
            Stage=stage;
            Remaining=Duration(stage);
        }

        private static float Duration(WatchStage stage) => stage switch {
            WatchStage.Hold=>27, WatchStage.Uplink=>46, WatchStage.Evacuate=>18, _=>0
        };
    }
}
