using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private const float ShockRadius=3.4f;
        private const float HealRadius=4.4f;
        private const float ShockWindup=.78f;
        private const float HealWindup=.87f;
        private const float FlareRadius=2.25f;
        private static readonly Color HealWarning=Models.Tint("9BEFD3");

        private static bool IsWoundedAlly(Enemy ally) =>
            ally.Kind!=EnemyKind.Medic && !HordeRules.IsBoss(ally.Kind) && ally.Hp>0 && ally.Hp<ally.MaxHp*.88f;

        private bool HealPack(Enemy medic,bool apply)
        {
            int healed=0;
            foreach(Enemy ally in enemies)
            {
                if(!IsWoundedAlly(ally) || (ally.Position-medic.Position).sqrMagnitude>HealRadius*HealRadius
                    || map.FirstCover(medic.Position,ally.Position)<1) continue;
                if(!apply) return true;
                ally.Hp=Mathf.Min(ally.MaxHp,ally.Hp+ally.MaxHp*.24f);
                if(++healed==3) break;
            }
            if(healed>0)
            {
                ShowBurst(medic.Position,HealRadius,"8BCBB8");
                SoundAt("pickup",medic.Position,.50f);
            }
            return healed>0;
        }

        private static float ShockRadiusFor(Enemy enemy) => enemy.Kind==EnemyKind.Overseer?4.25f:ShockRadius;
        private static float ShockTimeFor(Enemy enemy) => enemy.Kind==EnemyKind.Overseer?.97f:ShockWindup;

        private void Shockwave(Enemy enemy,float distance)
        {
            bool overseer=enemy.Kind==EnemyKind.Overseer;
            float radius=ShockRadiusFor(enemy);
            ShowBurst(enemy.Position,radius,overseer?"A5D1FF":"D39566");
            SoundAt(overseer?"warden":"volatile",enemy.Position,.77f);
            if(distance<=radius && map.FirstCover(enemy.Position,position)>=1)
                Hurt(overseer?30:23,enemy.Position);
        }

        private void ChainArc(Enemy first,float damage)
        {
            Enemy second=null;
            float best=4.1f*4.1f;
            foreach(Enemy other in enemies)
            {
                if(other==first || other.Hp<=0) continue;
                float gap=(other.Position-first.Position).sqrMagnitude;
                if(gap>=best || map.FirstCover(first.Position,other.Position)<1) continue;
                best=gap;
                second=other;
            }
            if(second==null) return;
            Vector2 delta=second.Position-first.Position;
            if(!reducedFlashes && best>.01f)
            {
                Transform beam=Models.Glow(arenaContents,"Chain discharge",World(first.Position+delta*.5f,.84f),
                    new Vector3(.075f,.079f,Mathf.Sqrt(best)),"A9D7FF",.72f);
                beam.rotation=Quaternion.Euler(0,Yaw(delta),0);
                Destroy(beam.gameObject,.10f);
            }
            SoundAt("arc",second.Position,.44f);
            bool armorHit=second.Armor>0 && (second.Kind!=EnemyKind.Warden || Vector2.Dot(-delta.normalized,second.Direction)>.35f);
            ApplyBulletHit(second,damage*.56f,armorHit);
        }

        private void FlareImpact(Projectile shot,Vector2 point,Enemy directHit=null)
        {
            ShowBurst(point,FlareRadius,"F5A06D");
            SoundAt("volatile",point,.60f);
            for(int i=enemies.Count-1;i>=0;i--)
            {
                Enemy enemy=enemies[i];
                if(enemy==directHit || enemy.Hp<=0) continue;
                float distance=(enemy.Position-point).sqrMagnitude;
                if(distance>FlareRadius*FlareRadius || map.FirstCover(point,enemy.Position)<1) continue;
                float scale=Mathf.Lerp(.70f,.27f,Mathf.Sqrt(distance)/FlareRadius);
                bool armorHit=enemy.Armor>0 && (enemy.Kind!=EnemyKind.Warden ||
                    Vector2.Dot((point-enemy.Position).normalized,enemy.Direction)>.35f);
                RecordProjectileHit(shot);
                ApplyBulletHit(enemy,shot.Damage*scale,armorHit);
            }
        }

        private void ShowBurst(Vector2 point,float radius,string color)
        {
            if(reducedFlashes) return;
            Transform effect=Models.Part(arenaContents,"Area pulse","tire",World(point,.085f),
                new Vector3(radius*2,radius*2,.115f),color);
            effect.rotation=Quaternion.Euler(90,0,0);
            Models.VisualOnly(effect);
            Destroy(effect.gameObject,.16f);
        }

        private void DrawPackWarning(Enemy enemy,Vector2 point)
        {
            bool healing=enemy.Healing;
            Color color=healing?HealWarning:enemy.Kind==EnemyKind.Overseer?WatchColor:BlastWarning;
            GUI.Label(new Rect(point.x-36,point.y-46,105,24),healing?"САНИТАР":"УДАР",small);
            Meter(new Rect(point.x-21,point.y-24,42,4),1-enemy.Windup/(healing?HealWindup:ShockTimeFor(enemy)),color);
        }
    }
}
