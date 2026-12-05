using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly Color StoryViolet=Models.Tint("DBB6FF");
        private SignalMission story;
        private Transform storyMarker, runwayLights, storyGateArm;
        private GameObject storyDefenseRing;
        private Transform[] storySiteModels, storyLogModels;
        private int storyLogsFound, lastStoryLog, campaignCompleted, selectedChapter;
        private float storyLogUntil, gateOpenedAt;
        private float storySpawnTimer, bossArrival, radioUntil;
        private bool storyBossSpawned, storyBossDefeated;

        private int StoryLogCount => story.Info.Logs.Length;
        private Vector2 SitePoint(int index)
        {
            SignalMission.Site site=story.Info.Sites[index];
            return new Vector2(site.X,site.Z);
        }

        private Vector2 StoryTarget
        {
            get
            {
                var stage=story.Current;
                Vector2 start=SitePoint(stage.Site);
                return stage.Destination<0?start:Vector2.Lerp(start,SitePoint(stage.Destination),story.Progress);
            }
        }

        private Vector2 LogPoint(int index) => new(story.Info.Logs[index].X,story.Info.Logs[index].Z);

        private bool MainRadioVisible => story!=null && !story.Complete && elapsed<radioUntil;
        private bool LogRadioVisible => story!=null && !story.Complete && elapsed<storyLogUntil;

        private void SetupStory()
        {
            storySpawnTimer=6;
            storyLogsFound=0;
            storyLogUntil=0;
            bossArrival=gateOpenedAt=0;
            runwayLights=storyGateArm=null;
            storyBossSpawned=storyBossDefeated=false;
            economy.Credit(180);
            storySiteModels=new Transform[story.Info.Sites.Length];
            for(int i=0;i<storySiteModels.Length;i++)
            {
                SignalMission.SiteModel type=story.Info.Sites[i].Model;
                Transform model=StoryModels.BuildSite(arenaContents,World(SitePoint(i)),type);
                storySiteModels[i]=model;
                if(type==SignalMission.SiteModel.Beacon) runwayLights=StoryModels.BuildRunwayLights(arenaContents);
                if(type==SignalMission.SiteModel.Gate) storyGateArm=model.Find("Barrier arm");
            }
            storyMarker=Models.Node(arenaContents,"Current objective",Vector3.zero);
            storyDefenseRing=Models.Node(storyMarker,"Defense area",Vector3.zero).gameObject;
            BuildGroundRing(storyDefenseRing.transform,SignalMission.DefenseRadius,36,"D7BAFF","A68BD5");
            storyLogModels=new Transform[StoryLogCount];
            for(int i=0;i<StoryLogCount;i++)
                storyLogModels[i]=StoryModels.BuildRecorder(arenaContents,World(LogPoint(i)));
            RefreshStory();
        }

        private int NearbyStoryLog()
        {
            if(story==null || story.Complete) return -1;
            for(int i=0;i<StoryLogCount;i++)
            {
                Vector2 point=LogPoint(i);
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
            Announce($"Радиозапись {storyLogsFound}/{StoryLogCount} · +180 очков");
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
            if(!StoryInteractable()) return false;
            SignalMission.SiteModel type=story.Info.Sites[story.Current.Site].Model;
            if(!story.TryInteract(true)) return false;
            if(type==SignalMission.SiteModel.Beacon) runwayLights.gameObject.SetActive(true);
            if(type==SignalMission.SiteModel.Gate) gateOpenedAt=elapsed;
            RefreshStory();
            return true;
        }

        private void RefreshStory()
        {
            if(story.Complete)
            {
                storyMarker.gameObject.SetActive(false);
                int progress=SignalMission.RecordCompletion(campaignCompleted,story.ChapterIndex);
                if(progress!=campaignCompleted)
                {
                    campaignCompleted=progress;
                    PlayerPrefs.SetInt("Zone04.CampaignCompleted",campaignCompleted);
                    PlayerPrefs.Save();
                }
                state=ScreenState.Victory;
                if(RunRecords.RecordChapter(story.ChapterIndex,difficulty,Mathf.CeilToInt(elapsed),storyLogsFound))
                    PlayerPrefs.Save();
                SaveBest();
                Sound("success",.8f);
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
            if(story.Current.Destination>=0)
            {
                Transform vehicle=storySiteModels[story.Current.Site];
                vehicle.rotation=Quaternion.Euler(0,Yaw(SitePoint(story.Current.Destination)-target)-90,0);
            }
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
                    Announce("Громила приближается к позиции");
                }
            }

            storySpawnTimer-=dt;
            int stage=story.Current.Pressure;
            if(storySpawnTimer>0 || enemies.Count>=ActiveEnemyLimit || !FindSpawn(out Vector2 point)) return;
            float roll=Random.value;
            EnemyKind kind=story.ChapterIndex>=1 && stage>=3 && roll>=.86f && roll<.93f ? EnemyKind.Medic
                : story.ChapterIndex==2 && stage>=4 && roll>=.93f && roll<.99f ? EnemyKind.Breaker
                : stage>=5 && roll<.06f ? EnemyKind.Berserker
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
            if(gateOpenedAt>0)
            {
                float progress=Mathf.Clamp01((elapsed-gateOpenedAt)/.9f);
                storyGateArm.localRotation=Quaternion.Euler(Mathf.SmoothStep(0,-82,progress),0,0);
                if(progress>=1) gateOpenedAt=0;
            }
            SignalMission.Objective stage=story.Current;
            bool advanced=story.Advance(dt,InsideStoryDefense(),storyBossDefeated);
            if(stage.Destination>=0)
            {
                Vector2 vehiclePoint=advanced?SitePoint(stage.Destination):StoryTarget;
                storySiteModels[stage.Site].position=World(vehiclePoint);
                storyMarker.position=World(vehiclePoint);
            }
            if(advanced) RefreshStory();
        }

        private bool InsideStoryDefense() =>
            (position-StoryTarget).sqrMagnitude<=SignalMission.DefenseRadius*SignalMission.DefenseRadius;

        private void OpenCampaign()
        {
            selectedChapter=Mathf.Min(campaignCompleted,SignalMission.ChapterCount-1);
            seedEditing=false;
            state=ScreenState.Briefing;
        }

        private void ContinueCampaign()
        {
            int next=story.ChapterIndex+1;
            if(next<SignalMission.ChapterCount) StartStory(next);
            else ReturnToTitle();
        }

        private void DrawCampaignResult(float w,float h)
        {
            float x=w/2-332,y=h/2-195;
            bool ending=story.ChapterIndex==SignalMission.ChapterCount-1;
            Panel(new Rect(x,y,664,390),StoryViolet);
            GUI.Label(new Rect(x+24,y+18,615,36),ending?"ЭПИЛОГ":$"ГЛАВА {story.ChapterIndex+1} ПРОЙДЕНА",text);
            GUI.Label(new Rect(x+24,y+53,617,85),ending?"Все на борту":story.Info.Title,headline);
            GUI.Label(new Rect(x+28,y+149,606,73),story.Info.Debrief,storyRadio);
            int seconds=Mathf.CeilToInt(elapsed);
            var record=RunRecords.ChapterBest(story.ChapterIndex,difficulty);
            GUI.Label(new Rect(x+28,y+225,606,28),
                $"Время {RunRecords.FormatTime(seconds)} · Лучшее {RunRecords.FormatTime(record.Time)} · Радиозаписи {storyLogsFound}/{StoryLogCount}",small);
            if(GUI.Button(new Rect(x+26,y+265,612,48),ending?"Главное меню · Enter":"Следующая глава · Enter",button))
                ContinueCampaign();
            if(GUI.Button(new Rect(x+26,y+337,ending?612:298,33),"Повторить главу",button))
                RetryMatch();
            if(!ending && GUI.Button(new Rect(x+340,y+337,298,33),"Главное меню",button))
                ReturnToTitle();
        }

        private void DrawStoryHud(float w)
        {
            float x=w/2-207;
            Panel(new Rect(x,22,414,108),StoryViolet);
            string status=story.Complete?"Эвакуация завершена":story.Current.Task;
            GUI.Label(new Rect(x+13,30,320,28),status,text);
            GUI.Label(new Rect(x+353,31,53,28),$"{Mathf.Min(story.Step+1,story.Count)}/{story.Count}",small);
            float distance=Vector2.Distance(position,StoryTarget);
            int seconds=Mathf.CeilToInt(story.Remaining);
            string hint=story.Complete?"Глава пройдена"
                : story.Current.Seconds<=0?$"{distance:0} м до цели · {ActionKey(GameAction.Use)} для действия"
                : story.FinalDefense && seconds==0?"Уничтожь громилу и вернись в зону"
                : (story.Current.Destination>=0?"Колонна ":"Удержание ")+$"{seconds/60:00}:{seconds%60:00}  ·  "+
                    (InsideStoryDefense()?"ты в зоне":"вернись в зону");
            GUI.Label(new Rect(x+13,62,386,25),hint,small);
            if(story.Current.Seconds>0)
                Meter(new Rect(x+13,95,388,5),1-story.Remaining/story.Current.Seconds,StoryViolet);
            if(MainRadioVisible) DrawRadio(w,141,story.Current.Radio,StoryViolet);
            if(LogRadioVisible) DrawRadio(w,MainRadioVisible?189:141,story.Info.Logs[lastStoryLog].Message,Gold);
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

        private void DrawStoryMap(Rect area,float scale)
        {
            if(story==null || story.Complete) return;
            MarkMap(area,StoryTarget,8*scale,StoryViolet);
            for(int i=0;i<StoryLogCount;i++)
            {
                if(storyLogModels[i]==null) continue;
                MarkMap(area,LogPoint(i),5*scale,Gold);
            }
        }
    }
}
