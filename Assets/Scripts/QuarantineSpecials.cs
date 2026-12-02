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
            ally.Kind is not (EnemyKind.Medic or EnemyKind.Boss) && ally.Hp>0 && ally.Hp<ally.MaxHp*.88f;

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

        private void Shockwave(Enemy enemy,float distance)
        {
            ShowBurst(enemy.Position,ShockRadius,"D39566");
            SoundAt("volatile",enemy.Position,.77f);
            if(distance<=ShockRadius && map.FirstCover(enemy.Position,position)>=1)
                Hurt(23,enemy.Position);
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
            Color color=healing?HealWarning:BlastWarning;
            GUI.Label(new Rect(point.x-36,point.y-46,105,24),healing?"САНИТАР":"УДАР",small);
            Meter(new Rect(point.x-21,point.y-24,42,4),1-enemy.Windup/(healing?HealWindup:ShockWindup),color);
        }
    }
}
