using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private const float LeapWindup=.64f;
        private const float LeapDuration=.31f;
        private static readonly Color LeapWarning=Models.Tint("FFD2A0");

        private bool PrepareLeap(Enemy enemy,float playerDistance)
        {
            if(playerDistance<2.8f || playerDistance>8) return false;
            Vector2 predicted=position+Vector2.ClampMagnitude(playerVelocity*.24f,1.31f);
            Vector2 path=predicted-enemy.Position;
            if(path.sqrMagnitude>8.5f*8.5f || map.Blocked(predicted,enemy.Radius+.12f) ||
                map.FirstCover(enemy.Position,predicted,enemy.Radius)<1) return false;
            enemy.LeapTarget=predicted;
            enemy.Windup=LeapWindup;
            enemy.Direction=path.normalized;
            enemy.PreparingLeap=true;
            SoundAt("leap_warning",enemy.Position,.68f);
            return true;
        }

        private void BeginLeap(Enemy enemy)
        {
            enemy.PreparingLeap=false;
            enemy.LeapTime=LeapDuration;
            enemy.LeapOrigin=enemy.Position;
            enemy.Cooldown=3.0f;
            SoundAt("dash",enemy.Position,.62f,.73f);
        }

        private void AdvanceLeap(Enemy enemy,float dt)
        {
            enemy.LeapTime=Mathf.Max(0,enemy.LeapTime-dt);
            float t=1-enemy.LeapTime/LeapDuration;
            enemy.Position=Vector2.Lerp(enemy.LeapOrigin,enemy.LeapTarget,t);
            if(enemy.LeapTime>0) return;
            SoundAt("impact",enemy.Position,.73f,.81f);
            ShowBurst(enemy.Position,1.32f,"E0AB79");
            if((position-enemy.Position).sqrMagnitude<1.32f*1.32f && map.FirstCover(enemy.Position,position)>=1)
                Hurt(23,enemy.Position);
        }

        private static float LeapHeight(Enemy enemy) =>
            enemy.LeapTime>0?Mathf.Sin((1-enemy.LeapTime/LeapDuration)*Mathf.PI)*1.24f:0;

        private void ShowLeapTarget(Enemy enemy,Vector2 point,float scale)
        {
            Vector2 landing=Project(enemy.LeapTarget,.085f,scale);
            Fill(new Rect(landing.x-13,landing.y-1,26,2),LeapWarning);
            Fill(new Rect(landing.x-1,landing.y-9,2,18),LeapWarning);
            GUI.Label(new Rect(point.x-41,point.y-40,94,25),"ПРЫЖОК",small);
            if(enemy.PreparingLeap) Meter(new Rect(point.x-21,point.y-20,42,3),1-enemy.Windup/LeapWindup,LeapWarning);
        }
    }
}
