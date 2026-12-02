using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private Vector2 playerVelocity;
        private int enemySpawnCount;

        private Vector2 AttackAim(Enemy enemy,Vector2 toPlayer,float gap,bool ranged,bool charging,float reach)
        {
            Vector2 direct=gap>.01f?toPlayer/gap:enemy.Direction;
            if(!ranged && !charging) return direct;
            if(charging && gap<=reach) return direct;
            float horizon=ranged?Mathf.Min(.49f,.31f+gap/48):.38f;
            Vector2 prediction=position+Vector2.ClampMagnitude(playerVelocity*horizon,ranged?2.45f:1.75f);
            Vector2 lead=(prediction-enemy.Position).normalized;
            if(lead.sqrMagnitude<.01f || map.FirstCover(enemy.Position,prediction)<1) return direct;
            if(charging && !OpenCharge(enemy,lead,gap,reach)) return direct;
            return lead;
        }

        private bool OpenCharge(Enemy enemy,Vector2 direction,float gap,float reach)
        {
            float distance=Mathf.Clamp(gap-reach*.75f,.6f,3.8f);
            Vector2 end=enemy.Position+direction*distance;
            return !map.Blocked(end,enemy.Radius) && map.FirstCover(enemy.Position,end,enemy.Radius)>=1;
        }

        private static bool CanFlank(EnemyKind kind,float gap) => gap>4.1f && gap<13 &&
            (kind is EnemyKind.Runner or EnemyKind.Crawler or EnemyKind.Berserker);

        private Vector2 EnemyMoveTarget(Enemy enemy,Vector2 toPlayer,float gap,bool? clear,bool ranged,float reach)
        {
            if(ranged && gap>.01f && (gap<3.6f || (clear==false && gap<13)))
            {
                bool retreat=gap<3.6f;
                if(elapsed>=enemy.RepositionUntil)
                {
                    enemy.RepositionUntil=elapsed+.28f;
                    enemy.HasReposition=FindFireLane(enemy,toPlayer/gap,retreat,out enemy.Reposition);
                }
                if(enemy.HasReposition) return enemy.Reposition;
            }
            else if(enemy.Kind==EnemyKind.Medic && gap>2.8f && gap<13)
            {
                if(elapsed>=enemy.RepositionUntil)
                {
                    enemy.RepositionUntil=elapsed+.36f;
                    enemy.HasReposition=FindPatientApproach(enemy,out enemy.Reposition);
                }
                if(enemy.HasReposition) return enemy.Reposition;
            }
            else enemy.HasReposition=false;

            if(clear==true && CanFlank(enemy.Kind,gap))
            {
                Vector2 forward=toPlayer/gap;
                Vector2 side=new Vector2(-forward.y,forward.x)*enemy.Side;
                Vector2 approach=enemy.Position+forward*2.7f+side*1.50f;
                if(CanStepTo(enemy,approach)) return approach;
            }
            return map.Guide(enemy.Position,position,enemy.Radius,reach*.92f,clear);
        }

        private bool FindPatientApproach(Enemy medic,out Vector2 point)
        {
            float best=81;
            point=default;
            foreach(Enemy ally in enemies)
            {
                if(!IsWoundedAlly(ally)) continue;
                float distance=(medic.Position-ally.Position).sqrMagnitude;
                if(distance<=HealRadius*HealRadius || distance>=best) continue;
                Vector2 behind=ally.Position+(ally.Position-position).normalized*1.6f;
                if((behind-position).sqrMagnitude<9 || !CanStepTo(medic,behind)) continue;
                best=distance;
                point=behind;
            }
            return best<81;
        }

        private bool FindFireLane(Enemy enemy,Vector2 forward,bool retreat,out Vector2 point)
        {
            Vector2 side=new Vector2(-forward.y,forward.x)*enemy.Side;
            float forwardOffset=retreat?-2.45f:1.15f;
            if(retreat)
            {
                point=enemy.Position+forward*forwardOffset;
                if(CanStepTo(enemy,point) && map.FirstCover(point,position)>=1) return true;
            }
            for(int i=1;i<=2;i++)
            for(int sign=1;sign>=-1;sign-=2)
            {
                point=enemy.Position+side*(sign*(.75f+1.40f*i))+forward*forwardOffset;
                if(CanStepTo(enemy,point) && map.FirstCover(point,position)>=1) return true;
            }
            point=default;
            return false;
        }

        private bool CanStepTo(Enemy enemy,Vector2 point) =>
            !map.Blocked(point,enemy.Radius) && map.FirstCover(enemy.Position,point,enemy.Radius)>=1;
    }
}
