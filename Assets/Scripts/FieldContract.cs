using System;

namespace Zone04
{
    internal enum ContractKind { Cache, Relay, Sweep, Hunt, Patrol, Containment }

    internal sealed class FieldContract
    {
        public const float Duration=42;
        public const float RelayRadius=3.7f;
        public const float RelaySeconds=8;
        public const int SweepKills=7;
        public const int EliteKills=3;
        public const int PatrolStops=2;
        public const float ContainmentRadius=4.2f;
        public const int ContainmentKills=5;

        public ContractKind Kind { get; }
        public float Remaining { get; private set; }
        public float Progress { get; private set; }
        public float Goal => Kind switch {
            ContractKind.Relay=>RelaySeconds,
            ContractKind.Sweep=>SweepKills,
            ContractKind.Hunt=>EliteKills,
            ContractKind.Patrol=>PatrolStops,
            ContractKind.Containment=>ContainmentKills,
            _=>1
        };
        public bool Complete => Progress>=Goal;
        public bool Active => Remaining>0 && !Complete;
        public bool RequiresUse => Kind==ContractKind.Cache || Kind==ContractKind.Patrol;
        public static bool HasLocation(ContractKind kind) =>
            kind is ContractKind.Cache or ContractKind.Relay or ContractKind.Patrol or ContractKind.Containment;

        public FieldContract(ContractKind kind)
        {
            Kind=kind;
            Remaining=kind is ContractKind.Patrol or ContractKind.Hunt or ContractKind.Containment?50:Duration;
        }

        public bool Recover()
        {
            if(!Active || !RequiresUse) return false;
            Progress++;
            return true;
        }

        public void RecordKill(EnemyKind kind,bool inTargetZone=false)
        {
            if(Active && (Kind==ContractKind.Sweep || (Kind==ContractKind.Hunt && HordeRules.IsElite(kind)) ||
                (Kind==ContractKind.Containment && inTargetZone)))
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
