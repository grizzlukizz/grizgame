using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly Vector2[] StorySites={
            new(-14,2),new(-24,-12),new(23,-16),new(18,27),new(34,32)
        };
        private static readonly (Vector2 Point,string Message)[] StoryLogs={
            (new(-30,12),"Патруль: Часть жителей укрылась в старом госпитале. На крыше оставили сигнальные огни."),
            (new(36,-24),"Техник: Ретранслятор отключился после скачка напряжения. Запасную батарею спрятали у западной дороги."),
            (new(-6,31),"Пилот: Маршрут к госпиталю свободен. Успеем забрать людей, если получим координаты."),
            (new(-4,-26),"Дозор: К южной дороге стягиваются заражённые. Выводим людей через северный квартал."),
            (new(36,1),"Госпиталь: Включили лампы на крыше. Если нас слышно, передайте пилоту, что площадка свободна.")
        };
        private static readonly Color StoryViolet=Models.Tint("DBB6FF");
        private SignalMission story;
        private Transform storyMarker;
        private GameObject storyDefenseRing;
        private readonly Transform[] storyLogModels=new Transform[StoryLogs.Length];
        private int storyLogsFound, lastStoryLog;
        private float storyLogUntil;
        private float storySpawnTimer, bossArrival, radioUntil;
        private bool storyBossSpawned, storyBossDefeated;

        private Vector2 StoryTarget => StorySites[story.Current.Site];
        private bool MainRadioVisible => story!=null && !story.Complete && elapsed<radioUntil;
        private bool LogRadioVisible => story!=null && !story.Complete && elapsed<storyLogUntil;

        private void SetupStory()
        {
            storySpawnTimer=6;
            storyLogsFound=0;
            storyLogUntil=0;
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
            BuildGroundRing(storyDefenseRing.transform,SignalMission.DefenseRadius,36,"D7BAFF","A68BD5");
            for(int i=0;i<StoryLogs.Length;i++)
            {
                Transform tape=Models.Node(arenaContents,"Radio log "+(i+1),World(StoryLogs[i].Point));
                Models.Block(tape,"Locker",new Vector3(0,.35f,0),.66f,.60f,.50f,"6B7C89");
                Models.VisualOnly(Models.Block(tape,"Recorder",new Vector3(0,.68f,.05f),.48f,.14f,.27f,"F3C886"));
                storyLogModels[i]=tape;
            }
            RefreshStory();
        }

        private int NearbyStoryLog()
        {
            if(story==null || story.Complete) return -1;
            for(int i=0;i<StoryLogs.Length;i++)
            {
                Vector2 point=StoryLogs[i].Point;
                if(storyLogModels[i]!=null && (position-point).sqrMagnitude<=4 && map.FirstCover(position,point)>=1)
                    return i;
            }
            return -1;
        }

        private bool UseStoryLog()
        {
            int log=NearbyStoryLog();
            if(log<0) return false;
            Destroy(storyLogModels[log].gameObject);
            storyLogModels[log]=null;
            storyLogsFound++;
            lastStoryLog=log;
            storyLogUntil=elapsed+9;
            economy.Credit(180);
            Drop(position,18,12);
            Sound("contract",.65f);
            Announce($"Радиозапись {storyLogsFound}/{StoryLogs.Length} · +180 очков");
            return true;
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
                Drop(target+new Vector2(1.18f,.9f),story.FinalDefense?96:71,story.FinalDefense?40:27);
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
            if(storySpawnTimer>0 || enemies.Count>=ActiveEnemyLimit || !FindSpawn(out Vector2 point)) return;
            float roll=Random.value;
            EnemyKind kind=stage>=5 && roll<.06f ? EnemyKind.Berserker
                : stage>=4 && roll<.12f ? EnemyKind.Warden
                : stage>=4 && roll<.18f ? EnemyKind.Regenerator
                : stage>=4 && roll<.22f ? EnemyKind.SplitSpitter
                : stage>=4 && roll<.26f ? EnemyKind.Caller
                : stage>=3 && roll<.32f ? EnemyKind.Bloater
                : stage>=3 && roll<.35f ? EnemyKind.Spitter
                : stage>=2 && roll<.42f ? EnemyKind.Charger
                : stage>=2 && roll<.50f ? EnemyKind.Armored
                : stage>=2 && roll<.62f ? EnemyKind.Crawler
                : roll<.78f ? EnemyKind.Runner : EnemyKind.Walker;
            Spawn(kind,point);
            storySpawnTimer=(6.6f-stage*.60f)*(1.18f-.18f*difficulty);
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
            if(MainRadioVisible) DrawRadio(w,141,story.Current.Radio,StoryViolet);
            if(LogRadioVisible) DrawRadio(w,MainRadioVisible?189:141,StoryLogs[lastStoryLog].Message,Gold);
        }

        private void DrawRadio(float w,float y,string line,Color color)
        {
            var message=new Rect(w/2-310,y,620,44);
            Panel(message,color);
            GUI.Label(new Rect(message.x+10,message.y+6,message.width-20,35),line,storyRadio);
        }

        private void DrawStoryMarker(float scale)
        {
            if(story.Complete) return;
            DrawObjectiveMarker(StoryTarget,StoryViolet,scale,MainRadioVisible && LogRadioVisible?245:199);
        }

        private void DrawStoryMap(Rect r)
        {
            if(story==null || story.Complete) return;
            Vector2 t=StoryTarget;
            Fill(new Rect(r.x+72+t.x*1.42f,r.y+94-t.y*1.31f,8,8),StoryViolet);
            for(int i=0;i<StoryLogs.Length;i++)
            {
                if(storyLogModels[i]==null) continue;
                Vector2 point=StoryLogs[i].Point;
                Fill(new Rect(r.x+74+point.x*1.42f,r.y+96-point.y*1.31f,5,5),Gold);
            }
        }
    }
}
