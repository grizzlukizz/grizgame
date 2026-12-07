using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly Color WatchColor=Models.Tint("9FDDFF");
        private readonly Vector2[] watchPoints=new Vector2[WatchMission.SiteCount];
        private readonly Transform[] watchSites=new Transform[WatchMission.SiteCount];
        private WatchMission watch;
        private Transform watchRing;
        private MatchMode selectedMode;
        private float watchSpawnTimer,watchBossArrival;
        private bool watchBossSpawned,watchBossDefeated;

        private void SetupWatch()
        {
            if(!WatchRoute.TryBuild(map,watchPoints))
            {
                Announce("Маршрут дозора недоступен. Начато выживание.");
                return;
            }
            watch=new WatchMission();
            watchBossSpawned=watchBossDefeated=false;
            watchSpawnTimer=4.5f;
            economy.Credit(250);
            for(int i=0;i<watchPoints.Length;i++)
            {
                Vector3 site=World(watchPoints[i]);
                SignalMission.SiteModel model=i==0 || i==3?SignalMission.SiteModel.Relay:
                    i==4?SignalMission.SiteModel.Landing:SignalMission.SiteModel.Cache;
                watchSites[i]=StoryModels.BuildSite(arenaContents,site,model);
                watchSites[i].gameObject.SetActive(i==0);
            }
            watchRing=Models.Node(arenaContents,"Watch objective area",Vector3.zero);
            BuildGroundRing(watchRing,WatchMission.HoldRadius,24,"99DDFF","559AAA");
            RefreshWatch();
        }

        private void RefreshWatch()
        {
            wave=watch.Stage switch {
                WatchStage.Connect=>1, WatchStage.Hold=>2, WatchStage.Supplies=>3,
                WatchStage.Uplink=>5, _=>6
            };
            for(int i=0;i<watchSites.Length;i++)
            {
                bool visible=i switch {
                    0=>watch.Stage is WatchStage.Connect or WatchStage.Hold,
                    1 or 2=>watch.IsAvailable(i-1),
                    3=>watch.Stage==WatchStage.Uplink,
                    _=>watch.Stage==WatchStage.Evacuate
                };
                watchSites[i].gameObject.SetActive(visible);
            }
            watchRing.gameObject.SetActive(watch.IsHolding);
            Vector2 point=WatchTarget;
            watchRing.position=World(point);
            RefreshPhone();
            if(watch.Stage==WatchStage.Uplink)
            {
                watchBossArrival=elapsed+7;
                Announce("Смотритель идёт к антенне. Таксофон звонит.");
            }
            if(watch.IsHolding)
            {
                Drop(point+new Vector2(1.05f,.85f),watch.Stage==WatchStage.Uplink?89:57,26);
                economy.Credit(160);
            }
            if(watch.Stage!=WatchStage.Complete) Sound("relay",.70f);
        }

        private int WatchBattery
        {
            get
            {
                if(!watch.IsAvailable(0)) return 1;
                if(!watch.IsAvailable(1)) return 0;
                return (position-watchPoints[1]).sqrMagnitude<=(position-watchPoints[2]).sqrMagnitude?0:1;
            }
        }

        private Vector2 WatchTarget => watchPoints[watch.Stage switch {
            WatchStage.Supplies=>WatchBattery+1, WatchStage.Uplink=>3, WatchStage.Evacuate or WatchStage.Complete=>4, _=>0
        }];

        private bool WatchNearby()
        {
            if(watch==null || watch.Stage is not (WatchStage.Connect or WatchStage.Supplies)) return false;
            Vector2 target=WatchTarget;
            return (position-target).sqrMagnitude<=WatchMission.UseRadius*WatchMission.UseRadius && map.FirstCover(position,target)>=1;
        }

        private bool InteractWatch()
        {
            if(!WatchNearby()) return false;
            if(watch.Stage==WatchStage.Connect) watch.Connect();
            else if(watch.Collect(WatchBattery)) economy.Credit(160);
            RefreshWatch();
            return true;
        }

        private bool InsideWatch()
        {
            Vector2 target=WatchTarget;
            return (position-target).sqrMagnitude<=WatchMission.HoldRadius*WatchMission.HoldRadius && map.FirstCover(position,target)>=1;
        }

        private void AdvanceWatch(float dt)
        {
            if(!watch.Advance(dt,InsideWatch(),watchBossDefeated)) return;
            RefreshWatch();
            if(watch.Stage!=WatchStage.Complete) return;
            state=ScreenState.Victory;
            if(RunRecords.RecordArena(CurrentArenaKey(),true,Mathf.CeilToInt(elapsed))) PlayerPrefs.Save();
            SaveBest();
            Sound("success",.8f);
        }

        private void UpdateWatchThreats(float dt)
        {
            if(watch.Stage==WatchStage.Uplink && !watchBossSpawned && elapsed>=watchBossArrival &&
                FindSpawn(out Vector2 bossPoint))
            {
                Spawn(EnemyKind.Overseer,bossPoint);
                watchBossSpawned=true;
                Sound("warden",.82f);
            }
            watchSpawnTimer-=dt;
            if(watchSpawnTimer>0 || enemies.Count>=ActiveEnemyLimit || !FindSpawn(out Vector2 point)) return;
            float roll=Random.value;
            EnemyKind kind=wave>=5 && roll<.12f?EnemyKind.Breaker
                : wave>=5 && roll<.22f?EnemyKind.Medic
                : wave>=3 && roll<.29f?EnemyKind.Spitter
                : wave>=3 && roll<.37f?EnemyKind.Charger
                : wave>=3 && roll<.43f?EnemyKind.Leaper
                : wave>=2 && roll<.49f?EnemyKind.Armored
                : roll<.72f?EnemyKind.Runner:EnemyKind.Walker;
            Spawn(kind,point);
            watchSpawnTimer=(watch.IsHolding?2.45f:4.15f)*(1.22f-.22f*difficulty);
        }

        private string WatchTask() => watch.Stage switch {
            WatchStage.Connect=>"Подключи ретранслятор", WatchStage.Hold=>"Удержи ретранслятор",
            WatchStage.Supplies=>"Собери аккумуляторы", WatchStage.Uplink=>"Передай данные и останови Смотрителя",
            WatchStage.Evacuate=>"Дождись эвакуации", _=>"Дозор завершён"
        };

        private void DrawWatchHud(float w)
        {
            float x=w/2-221;
            Panel(new Rect(x,22,442,97),WatchColor);
            GUI.Label(new Rect(x+13,29,414,24),"НОЧНОЙ ДОЗОР",small);
            GUI.Label(new Rect(x+13,52,414,28),WatchTask(),text);
            float distance=Vector2.Distance(position,WatchTarget);
            string hint=watch.Stage switch {
                WatchStage.Complete=>"Данные доставлены",
                WatchStage.Supplies=>$"Аккумуляторы {watch.Collected}/2 · {distance:0} м · {ActionKey(GameAction.Use)}",
                WatchStage.Connect=>$"До антенны {distance:0} м · {ActionKey(GameAction.Use)}",
                WatchStage.Uplink when watch.Remaining<=0 && !watchBossDefeated=>"Уничтожь Смотрителя и вернись в зону",
                _=>$"{Mathf.CeilToInt(watch.Remaining)} с · "+(InsideWatch()?"ты в зоне":$"до зоны {distance:0} м")
            };
            GUI.Label(new Rect(x+13,81,414,24),hint,small);
            if(watch.IsHolding) Meter(new Rect(x+13,108,414,4),watch.Progress,WatchColor);
        }

        private void DrawWatchMap(Rect area,float scale)
        {
            if(watch==null || watch.Stage==WatchStage.Complete) return;
            if(watch.Stage!=WatchStage.Supplies) MarkMap(area,WatchTarget,8*scale,WatchColor);
            else for(int i=0;i<2;i++)
                if(watch.IsAvailable(i)) MarkMap(area,watchPoints[i+1],7*scale,WatchColor);
        }
    }
}
