using System;

namespace Zone04
{
    internal enum ContractKind { Cache, Relay, Sweep, Hunt, Patrol }

    internal sealed class FieldContract
    {
        public const float Duration=42;
        public const float RelayRadius=3.7f;
        public const float RelaySeconds=8;
        public const int SweepKills=7;
        public const int EliteKills=3;
        public const int PatrolStops=2;

        public ContractKind Kind { get; }
        public float Remaining { get; private set; }
        public float Progress { get; private set; }
        public float Goal => Kind switch {
            ContractKind.Relay=>RelaySeconds,
            ContractKind.Sweep=>SweepKills,
            ContractKind.Hunt=>EliteKills,
            ContractKind.Patrol=>PatrolStops,
            _=>1
        };
        public bool Complete => Progress>=Goal;
        public bool Active => Remaining>0 && !Complete;
        public bool RequiresUse => Kind==ContractKind.Cache || Kind==ContractKind.Patrol;
        public static bool HasLocation(ContractKind kind) =>
            kind==ContractKind.Cache || kind==ContractKind.Relay || kind==ContractKind.Patrol;

        public FieldContract(ContractKind kind)
        {
            Kind=kind;
            Remaining=kind==ContractKind.Patrol || kind==ContractKind.Hunt?50:Duration;
        }

        public bool Recover()
        {
            if(!Active || !RequiresUse) return false;
            Progress++;
            return true;
        }

        public void RecordKill(EnemyKind kind)
        {
            if(Active && (Kind==ContractKind.Sweep || (Kind==ContractKind.Hunt && HordeRules.IsElite(kind))))
                Progress++;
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
