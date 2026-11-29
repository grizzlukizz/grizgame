using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly Vector2[] StorySites={
            new(-14,2),new(-24,-12),new(23,-16),new(18,27),new(34,32)
        };
        private static readonly Color StoryViolet=Models.Tint("DBB6FF");
        private SignalMission story;
        private Transform storyMarker;
        private GameObject storyDefenseRing;
        private float storySpawnTimer, bossArrival, radioUntil;
        private bool storyBossSpawned, storyBossDefeated;

        private Vector2 StoryTarget => StorySites[story.Current.Site];

        private void SetupStory()
        {
            storySpawnTimer=6;
            bossArrival=0;
            storyBossSpawned=storyBossDefeated=false;
            economy.Credit(180);
            for(int i=0;i<StorySites.Length;i++)
            {
                Transform site=Models.Node(arenaContents,"Story site "+i,World(StorySites[i]));
                Models.VisualOnly(Models.Block(site,"Foundation",new Vector3(0,.05f,0),
                    2.6f,.11f,2.25f,i==4?"649D86":"536D91"));
                Models.Block(site,"Beacon",new Vector3(0,.59f,0),.57f,1.06f,.55f,
                    i==0?"C1915E":i==4?"87CBA3":"818BC8");
                Models.Block(site,"Status light",new Vector3(0,1.145f,0),.45f,.095f,.40f,"F6D7AF");
                if(i==1 || i==3)
                {
                    Models.Block(site,"Antenna",new Vector3(0,1.48f,-.13f),.055f,.84f,.055f,"CCD5DC");
                    Models.Block(site,"Antenna crossbar",new Vector3(0,1.71f,-.13f),.57f,.065f,.05f,"CCD5DC");
                }
            }
            storyMarker=Models.Node(arenaContents,"Current objective",Vector3.zero);
            storyDefenseRing=Models.Node(storyMarker,"Defense area",Vector3.zero).gameObject;
            for(int i=0;i<36;i++)
            {
                float angle=i*Mathf.PI/18;
                Transform mark=Models.Block(storyDefenseRing.transform,"Boundary light",
                    new Vector3(Mathf.Sin(angle)*SignalMission.DefenseRadius,.065f,Mathf.Cos(angle)*SignalMission.DefenseRadius),
                    .67f,.048f,.13f,i%2==0?"D7BAFF":"A68BD5");
                mark.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
                Models.VisualOnly(mark);
            }
            RefreshStory();
        }

        private bool StoryInteractable()
        {
            if(story==null || story.Complete || story.Current.Seconds>0) return false;
            Vector2 target=StoryTarget;
            return (target-position).sqrMagnitude<=SignalMission.InteractionRadius*SignalMission.InteractionRadius
                && map.FirstCover(position,target)>=1;
        }

        private bool InteractStory()
        {
            if(!StoryInteractable() || !story.TryInteract(true)) return false;
            RefreshStory();
            return true;
        }

        private void RefreshStory()
        {
            if(story.Complete)
            {
                storyMarker.gameObject.SetActive(false);
                state=ScreenState.Victory;
                SaveBest();
                Sound("wave");
                return;
            }
            int previousWave=wave;
            wave=story.Current.Pressure;
            RefreshPhone();
            if(previousWave!=wave && wave%PhoneSignal.WaveInterval==0)
                Sound("phone",.55f);
            Vector2 target=StoryTarget;
            storyMarker.position=World(target);
            bool defend=story.Current.Seconds>0;
            storyDefenseRing.SetActive(defend);
            radioUntil=elapsed+7;
            Sound("call",.68f);
            if(defend)
            {
                economy.Credit(120);
                Drop(target+new Vector2(1.18f,.9f),story.FinalDefense?73:56,story.FinalDefense?34:22);
                if(story.FinalDefense) bossArrival=19;
            }
        }

        private void UpdateStoryThreats(float dt)
        {
            if(story.FinalDefense && !storyBossSpawned)
            {
                bossArrival-=dt;
                if(bossArrival<=0 && FindSpawn(out Vector2 bossPoint))
                {
                    Spawn(EnemyKind.Boss,bossPoint);
                    storyBossSpawned=true;
                    Announce("Громила идёт к площадке");
                }
            }

            storySpawnTimer-=dt;
            int stage=story.Current.Pressure;
            int limit=5+2*stage+2*difficulty;
            if(storySpawnTimer>0 || enemies.Count>=limit || !FindSpawn(out Vector2 point)) return;
            float roll=Random.value;
            EnemyKind kind=stage>=4 && roll<.12f ? EnemyKind.Caller
                : stage>=3 && roll<.25f ? EnemyKind.Spitter
                : stage>=2 && roll<.37f ? EnemyKind.Charger
                : stage>=2 && roll<.55f ? EnemyKind.Armored
                : roll<.74f ? EnemyKind.Runner : EnemyKind.Walker;
            Spawn(kind,point);
            storySpawnTimer=(7.1f-stage*.59f)*(1.18f-.18f*difficulty);
        }

        private void AdvanceStory(float dt)
        {
            if(story.Advance(dt,InsideStoryDefense(),storyBossDefeated))
                RefreshStory();
        }

        private bool InsideStoryDefense() =>
            (position-StoryTarget).sqrMagnitude<=SignalMission.DefenseRadius*SignalMission.DefenseRadius;

        private void DrawStoryHud(float w)
        {
            float x=w/2-207;
            Panel(new Rect(x,22,414,108),StoryViolet);
            string status=story.Complete?"Эвакуация завершена":story.Current.Task;
            GUI.Label(new Rect(x+13,30,387,28),status,text);
            float distance=Vector2.Distance(position,StoryTarget);
            int seconds=Mathf.CeilToInt(story.Remaining);
            string hint=story.Complete?"Журнал доставлен"
                : story.Current.Seconds<=0?$"{distance:0} м до цели · E у терминала"
                : story.FinalDefense && seconds==0?"Уничтожь громилу и вернись в зону"
                : $"Удержание {seconds/60:00}:{seconds%60:00}  ·  "+
                    (InsideStoryDefense()?"ты в зоне":"вернись в зону");
            GUI.Label(new Rect(x+13,62,386,25),hint,small);
            if(story.Current.Seconds>0)
                Meter(new Rect(x+13,95,388,5),1-story.Remaining/story.Current.Seconds,StoryViolet);
            if(!story.Complete && elapsed<radioUntil)
            {
                var message=new Rect(w/2-310,141,620,44);
                Panel(message,StoryViolet);
                GUI.Label(new Rect(message.x+10,message.y+6,message.width-20,35),story.Current.Radio,storyRadio);
            }
        }

        private void DrawStoryMarker(float scale)
        {
            if(story.Complete) return;
            Vector2 point=Project(StoryTarget,1.91f,scale);
            float w=Screen.width/scale,h=Screen.height/scale;
            float x=Mathf.Clamp(point.x,36,w-36), y=Mathf.Clamp(point.y,135,h-133);
            Fill(new Rect(x-6,y-6,12,12),StoryViolet);
            if(point.x!=x || point.y!=y)
                GUI.Label(new Rect(x-27,y+4,70,24),$"{Vector2.Distance(position,StoryTarget):0} м",small);
        }

        private void DrawStoryMap(Rect r)
        {
            if(story==null || story.Complete) return;
            Vector2 t=StoryTarget;
            Fill(new Rect(r.x+72+t.x*1.42f,r.y+94-t.y*1.31f,8,8),StoryViolet);
        }
    }
}
