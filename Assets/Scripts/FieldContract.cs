using System;

namespace Zone04
{
    internal enum ContractKind { Cache, Relay, Sweep }

    internal sealed class FieldContract
    {
        public const float Duration=42;
        public const float RelayRadius=3.7f;
        public const float RelaySeconds=8;
        public const int SweepKills=7;

        public ContractKind Kind { get; }
        public float Remaining { get; private set; }=Duration;
        public float Progress { get; private set; }
        public float Goal => Kind==ContractKind.Relay?RelaySeconds:Kind==ContractKind.Sweep?SweepKills:1;
        public bool Complete => Progress>=Goal;
        public bool Active => Remaining>0 && !Complete;

        public FieldContract(ContractKind kind) => Kind=kind;

        public bool Recover()
        {
            if(!Active || Kind!=ContractKind.Cache) return false;
            Progress=Goal;
            return true;
        }

        public void RecordKill()
        {
            if(Active && Kind==ContractKind.Sweep) Progress++;
        }

        public void Advance(float dt,bool inZone)
        {
            if(!Active || dt<=0) return;
            float step=Math.Min(dt,Remaining);
            if(Kind==ContractKind.Relay && inZone)
                Progress=Math.Min(Goal,Progress+step);
            Remaining=Math.Max(0,Remaining-step);
        }
    }
}
