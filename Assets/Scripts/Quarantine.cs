using System.Collections.Generic;
using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine : MonoBehaviour
    {
        private enum ScreenState { Title, Gear, Briefing, Playing, Pause, Defeat, Victory, Settings, TacticalMap }
        private enum ShotVisual { Tracer, Acid, Pulse, Frost, Rivet, Flare, Arc }

        private sealed class Enemy
        {
            public EnemyKind Kind;
            public ActorModel Model;
            public Enemy NextInCell;
            public Vector2 Position, Direction, Aim, Reposition, LeapOrigin, LeapTarget;
            public int SpawnOrder;
            public int Side => (SpawnOrder & 1)==0?-1:1;
            public float RepositionUntil, LeapTime;
            public bool HasReposition;
            public float Hp, MaxHp, Armor, Speed, Radius, Windup, Cooldown, Swing, Charge, NextHitCredit, RecoverAt, SlowUntil;
            public bool Called, Healing, PreparingLeap;
        }

        private sealed class Projectile
        {
            public Transform Model;
            public Vector2 Position, Velocity, Origin;
            public float Life, Damage;
            public ShotVisual Visual;
            public bool Penetrates, HitRecorded;
            public Enemy DeflectedBy, Pierced;
        }

        private sealed class Supply
        {
            public Transform Model;
            public Vector2 Position;
            public int Ammo, Credits;
            public float Heal;

            public bool CanCollect(int missingAmmo,float missingHealth) =>
                Credits>0 || (Ammo>0 && missingAmmo>0) || (Heal>0 && missingHealth>0);
        }

        private readonly struct Weapon
        {
            public readonly string Name;
            public readonly int Capacity, Pellets, Burst;
            public readonly ShotVisual Visual;
            public readonly float Damage, Delay, Reload, Speed, Reach, Spread;
            public Weapon(string name,int capacity,int pellets,float damage,float delay,float reload,float speed,float reach,
                int burst=1,ShotVisual visual=ShotVisual.Tracer,float spread=.075f)
            {
                Name=name; Capacity=capacity; Pellets=pellets; Damage=damage; Delay=delay;
                Reload=reload; Speed=speed; Reach=reach; Burst=burst; Visual=visual; Spread=spread;
            }
        }

        private static readonly Weapon[] Weapons =
        {
            new("Карабин",18,1,26,.24f,1.1f,46,30),
            new("Дробовик",7,6,11,.62f,1.6f,37,14),
            new("Пистолет-пулемёт",30,1,15,.12f,1.3f,41,23),
            new("Винтовка",8,1,61,.64f,1.4f,57,37),
            new("Ручной пулемёт",48,1,20,.11f,2.35f,47,30),
            new("Марксманская винтовка",6,1,83,.75f,1.48f,66,44),
            new("Лёгкая винтовка",22,1,33,.29f,1.22f,52,35),
            new("Помповый дробовик",5,8,12,.79f,1.88f,38,15),
            new("Автомат с отсечкой",24,1,21,.34f,1.56f,50,29,burst:3),
            new("Импульсная винтовка",9,1,47,.53f,1.83f,60,36,visual:ShotVisual.Pulse),
            new("Револьвер",6,1,52,.36f,1.16f,49,25),
            new("Компактный ПП",36,1,12,.083f,1.10f,40,19),
            new("Двустволка",2,10,11,.24f,1.31f,42,13,spread:.085f),
            new("Тяжёлый карабин",12,1,57,.43f,1.68f,59,38),
            new("Автомат «Дозор»",39,1,20,.25f,1.78f,49,29,burst:4),
            new("Криокарабин",12,1,28,.31f,1.68f,51,29,visual:ShotVisual.Frost),
            new("Гвоздомёт «Клёпка»",14,1,39,.32f,1.42f,47,24,visual:ShotVisual.Rivet),
            new("Сигнальный пистолет",3,1,48,.67f,1.55f,26,18,visual:ShotVisual.Flare),
            new("Автодробовик",10,5,11,.32f,2.13f,39,13,spread:.074f),
            new("Электровинтовка «Дуга»",8,1,44,.53f,1.72f,54,24,visual:ShotVisual.Arc),
            new("Разведочный ПП",26,1,19,.25f,1.15f,48,25,burst:2),
            new("Длинный револьвер",5,1,69,.47f,1.32f,59,32),
            new("Импульсный дробовик",6,6,13,.70f,1.85f,46,16,visual:ShotVisual.Pulse,spread:.079f)
        };
        private Camera view;
        private AudioSource audioPlayer;
        private readonly Dictionary<string,AudioClip> audioClips=new();
        private float volume;
        private Transform arenaContents;
        private QuarantineMap map;
        private ActorModel player;
        private readonly List<Enemy> enemies=new();
        private readonly Stack<ActorModel>[] enemyModels=new Stack<ActorModel>[EnemyStats.Length];
        private int idleEnemyModels;
        private readonly List<Projectile> shots=new();
        private readonly Stack<Projectile>[] shotPools={new(),new(),new(),new(),new(),new(),new()};
        private readonly List<Vector2> reinforcements=new();
        private readonly List<Supply> supplies=new();
        private ScreenState state;
        private bool generated;
        private WavePattern wavePattern;
        private int burstRemaining;
        private int projectilesFired, projectilesHit, contractsWon;
        private float hitMarkerUntil, damageIndicatorUntil;
        private Vector2 damageDirection;
        private Color hitMarkerColor;
        private ExtractionMission extraction;
        private Vector2 evacuationPoint;
        private float raidTimer, hurtFlash, maxHp, fallTime;
        private bool suppressShotUntilRelease;
        private float displayGrace;
        private int difficulty=1, wave, remaining, kills, best, ammo;
        private float hp, spawnTimer, rest, shotTimer, reloadTimer, elapsed, dashReady, dashTime;
        private float speed, armor, dashCooldown, bodyYaw, aimYaw, recoil;
        private int ActiveEnemyLimit => story!=null ? 8+3*story.Current.Pressure+2*difficulty
            : watch!=null?18+wave+difficulty*3 : extraction!=null && extraction.Open ? 34 : HordeRules.ActiveLimit(wave,difficulty);
        private int MagazineCapacity => CapacityFor(ActiveWeapon);
        private float ReloadDuration => Weapons[ActiveWeapon].Reload * (quickHands ? .74f : 1) *
            (1-economy.Tier(ActiveWeapon)*.05f);
        private Vector2 position, dashStart, dashDirection, aim=Vector2.up;
        private float dashLength;
        private bool showMap=true, seedEditing;
        private string seedText="", seedError="";
        private string notice="";
        private float noticeUntil;
        private GUIStyle headline, text, small, button, seedField, storyRadio;
        private Texture2D white;
        private static readonly Color Ink=Models.Tint("182B43");
        private static readonly Color Mint=Models.Tint("83E8DD");
        private static readonly Color Gold=Models.Tint("F8D484");
        private static readonly Color Pale=Models.Tint("E8F1F3");
        private static readonly Color AcidWarning=Models.Tint("B8F779");
        private static readonly Color CallerWarning=Models.Tint("F7B3F7");
        private static readonly Color BlastWarning=Models.Tint("FFA866");
        private static readonly Color EnemyMarker=Models.Tint("F8988B");
        private const float SplitSpitAngle=.17f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindObjectOfType<Quarantine>() == null)
                new GameObject("Zone 04").AddComponent<Quarantine>();
        }

        private void Start()
        {
            LoadDisplayOptions();
            LoadGear();
            QualitySettings.shadowDistance=45;
            best=PlayerPrefs.GetInt("Zone04.Best");
            campaignCompleted=Mathf.Clamp(PlayerPrefs.GetInt("Zone04.CampaignCompleted"),0,SignalMission.ChapterCount);
            difficulty=Mathf.Clamp(PlayerPrefs.GetInt("Zone04.Difficulty",1),0,2);
            showMap=PlayerPrefs.GetInt("Zone04.Map",1)==1;
            selectedMode=(MatchMode)Mathf.Clamp(PlayerPrefs.GetInt("Zone04.MatchMode",PlayerPrefs.GetInt("Zone04.Extraction",0)),0,2);
            volume=Mathf.Clamp01(PlayerPrefs.GetFloat("Zone04.Volume",.6f));
            if (PlayerPrefs.HasKey("Zone04.Fullscreen"))
                Screen.fullScreenMode=PlayerPrefs.GetInt("Zone04.Fullscreen")==1
                    ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

            view=new GameObject("Tactical camera").AddComponent<Camera>();
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=Models.Tint("2A4050");
            view.orthographic=true;
            view.renderingPath=RenderingPath.Forward;
            view.gameObject.AddComponent<AudioListener>();
            audioPlayer=view.gameObject.AddComponent<AudioSource>();
            view.nearClipPlane=.15f;
            view.farClipPlane=125;
            view.gameObject.tag="MainCamera";
            view.transform.rotation=Quaternion.Euler(59,0,0);
            sun=new GameObject("Sun").AddComponent<Light>();
            sun.type=LightType.Directional;
            StartMatch(true,backdrop:true);
            Spawn(EnemyKind.Walker,new Vector2(3,-1));
            Spawn(EnemyKind.Armored,new Vector2(7,1));
            Spawn(EnemyKind.Runner,new Vector2(5,-4));
            state=ScreenState.Title;
            FocusCamera(position-Vector2.right*4,true);
        }

        private void Sound(string name,float gain=1)
        {
            if(volume<=0) return;
            AudioClip clip=GetSound(name);
            if(clip!=null) audioPlayer.PlayOneShot(clip,volume*gain);
        }

        private void StartGenerated()
        {
            string input=seedText.Trim();
            if(input.Length==0) { StartMatch(true); return; }
            if(!int.TryParse(input,out int seed) || seed<0)
            {
                seedError="Код карты — число от 0 до 2147483647";
                return;
            }
            StartMatch(true,seed);
        }

        private void StartStory(int chapter)
        {
            if(SignalMission.Available(chapter,campaignCompleted))
                StartMatch(false,SignalMission.GetChapter(chapter).Seed,chapter);
        }

        private void RetryMatch()
        {
            if(story!=null) StartStory(story.ChapterIndex);
            else StartMatch(generated,map.Layout.Seed,preset:map.Layout.Preset);
        }

        private void StartMatch(bool randomMap,int? fixedSeed=null,int chapter=-1,ArenaPreset preset=ArenaPreset.Classic,bool backdrop=false)
        {
            if (arenaContents!=null)
            {
                arenaContents.gameObject.SetActive(false);
                Destroy(arenaContents.gameObject);
            }
            arenaContents=Models.Node(null,"Match",Vector3.zero);
            int seed=fixedSeed ?? (randomMap?Random.Range(1,int.MaxValue):preset switch {
                ArenaPreset.Freight=>ArenaLayout.FreightSeed, ArenaPreset.Dam=>13829, ArenaPreset.Substation=>60241, _=>0
            });
            map=new QuarantineMap(arenaContents,randomMap,seed,chapter,preset);
            ClearMapBackground();
            ClearCombatEffects();
            ClearGear();
            player=new ActorModel(arenaContents,"Scout",0,true);
            loadout=new WeaponLoadout(0,Weapons[0].Capacity);
            player.Equip(ActiveWeapon);
            player.EquipFieldGear(selectedGear);
            generated=randomMap;
            story=chapter>=0 ? new SignalMission(chapter) : null;
            watch=null;
            extraction=story==null && !backdrop && selectedMode==MatchMode.Evacuation?new ExtractionMission():null;
            raidTimer=hurtFlash=fallTime=0;
            suppressShotUntilRelease=true;
            enemies.Clear(); shots.Clear(); supplies.Clear();
            idleEnemyModels=0;
            foreach(var pool in enemyModels) pool?.Clear();
            foreach(var pool in shotPools) pool.Clear();
            ClearFieldContract();
            wavePattern=WavePattern.Standard;
            burstRemaining=0;
            projectilesFired=projectilesHit=contractsWon=0;
            hitMarkerUntil=damageIndicatorUntil=0;
            waypoint=null;
            showJournal=false;
            wave=remaining=kills=0;
            maxHp=hp=100; ammo=104;
            ClearEnemyGrid();
            SetupStations();
            SetupPhone();
            foreach(var cache in map.Layout.Caches)
                Drop(new Vector2(cache.X,cache.Z),cache.Ammo,cache.Healing,cache.Points);
            seedEditing=false;
            seedError="";
            rest=3; spawnTimer=shotTimer=reloadTimer=elapsed=dashReady=dashTime=0;
            speed=armor=1;
            dashCooldown=2.4f;
            position=playerVelocity=Vector2.zero;
            enemySpawnCount=0;
            bodyYaw=aimYaw=0;
            aim=Vector2.up;
            recoil=0;
            notice=""; noticeUntil=0;
            state=ScreenState.Playing;
            if(story!=null) SetupStory();
            else if(!backdrop && selectedMode==MatchMode.NightWatch) SetupWatch();
            ApplyDistrictLight();
            FocusCamera(position,true);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F11) ||
                (Input.GetKeyDown(KeyCode.Return)&&(Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt))))
                SetDisplay(Screen.fullScreenMode==FullScreenMode.Windowed);
            else if (state==ScreenState.Title && !seedEditing)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) StartMatch(false);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) StartGenerated();
                else if (Input.GetKeyDown(KeyCode.Alpha3)) OpenCampaign();
                else if (Input.GetKeyDown(KeyCode.Alpha4)) StartMatch(false,preset:ArenaPreset.Freight);
                else if (Input.GetKeyDown(KeyCode.Alpha5)) StartMatch(false,preset:ArenaPreset.Dam);
                else if (Input.GetKeyDown(KeyCode.Alpha6)) StartMatch(false,preset:ArenaPreset.Substation);
            }
            else if(state==ScreenState.Gear && Input.GetKeyDown(KeyCode.Escape)) state=ScreenState.Title;
            else if (state==ScreenState.Briefing)
            {
                if(Input.GetKeyDown(KeyCode.Escape)) state=ScreenState.Title;
                else if(Input.GetKeyDown(KeyCode.Return)) StartStory(selectedChapter);
            }
            else if (state==ScreenState.Settings && Input.GetKeyDown(KeyCode.Escape))
                CloseSettings();
            else if (state==ScreenState.TacticalMap)
            {
                if(ActionPressed(GameAction.Map) || Input.GetKeyDown(KeyCode.Escape)) CloseTacticalMap();
            }
            else if (state==ScreenState.Pause && Input.GetKeyDown(KeyCode.Escape))
            {
                suppressShotUntilRelease=true;
                state=ScreenState.Playing;
            }
            else if ((state==ScreenState.Defeat || state==ScreenState.Victory) && Input.GetKeyDown(KeyCode.Return))
            {
                if(state==ScreenState.Victory && story!=null) ContinueCampaign();
                else RetryMatch();
            }
            else if (state==ScreenState.Playing)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    suppressShotUntilRelease=true;
                    state=ScreenState.Pause;
                }
                else if(ActionPressed(GameAction.Map)) state=ScreenState.TacticalMap;
                else UpdateGameplayFrame(Time.deltaTime);
            }

            if(state==ScreenState.Defeat)
            {
                fallTime+=Time.unscaledDeltaTime;
                player.Collapse(bodyYaw,fallTime/.33f);
            }
            if(state!=ScreenState.Playing) dashQueuedUntil=0;
            UpdateAmbience();
            UpdateRainSound();
            UpdateScore();
            Cursor.visible=state!=ScreenState.Playing;
            view.orthographicSize=state is ScreenState.Title or ScreenState.Briefing or ScreenState.Gear ||
                (state==ScreenState.Settings && settingsBack==ScreenState.Title) ? 11 : 14;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && state==ScreenState.Playing && Time.unscaledTime>=displayGrace)
            {
                suppressShotUntilRelease=true;
                state=ScreenState.Pause;
            }
        }

        private static float Yaw(Vector2 vector)
        {
            return Mathf.Atan2(vector.x,vector.y)*Mathf.Rad2Deg;
        }

        private static Vector3 World(Vector2 p,float height=0) => new(p.x,height,p.y);

        private void FocusCamera(Vector2 p,bool immediate=false,float dt=0)
        {
            Vector3 target=World(p)+new Vector3(0,24,-14.4f);
            if(!immediate && cameraLead)
            {
                Vector2 cursor=new(Input.mousePosition.x/Mathf.Max(1,Screen.width)-.5f,
                    Input.mousePosition.y/Mathf.Max(1,Screen.height)-.5f);
                cursor=Vector2.ClampMagnitude(cursor,.59f);
                target+=World(cursor*4.4f);
            }
            view.transform.position=immediate?target:
                Vector3.Lerp(view.transform.position,target,1-Mathf.Exp(-14*(dt>0?dt:Time.deltaTime)));
        }

        private void ReadAim()
        {
            Ray ray=view.ScreenPointToRay(Input.mousePosition);
            if (!new Plane(Vector3.up,Vector3.up*.82f).Raycast(ray,out float hit)) return;
            Vector3 cursor=ray.GetPoint(hit);
            Vector2 delta=new Vector2(cursor.x,cursor.z)-position;
            if (delta.sqrMagnitude>.02f) aim=delta.normalized;
            aimYaw=Yaw(aim);
        }

        private void UpdateGameplayFrame(float frameTime)
        {
            float remainingTime=Mathf.Min(.20f,frameTime);
            bool firstStep=true;
            while(remainingTime>.0001f && state==ScreenState.Playing)
            {
                float step=Mathf.Min(.05f,remainingTime);
                Tick(step,firstStep);
                firstStep=false;
                remainingTime-=step;
            }
        }

        private void Tick(float dt,bool firstStep)
        {
            elapsed+=dt;
            UpdateWeatherLighting();
            hurtFlash=Mathf.Max(0,hurtFlash-dt);
            UpdateCombatEffects(dt);
            if (!Input.GetMouseButton(0)) suppressShotUntilRelease=false;
            Vector2 key=new(
                (Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-
                (Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
                (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-
                (Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
            key=key.normalized;
            if(firstStep && ActionPressed(GameAction.Dash)) dashQueuedUntil=elapsed+.15f;
            if(dashQueuedUntil>elapsed && elapsed>=dashReady && dashTime<=0)
            {
                dashQueuedUntil=0;
                if(key.sqrMagnitude==0) ReadAim();
                Dash(key.sqrMagnitude>0?key:aim);
            }
            float dashPose=0;
            bool dashing=dashTime>0;
            Vector2 previous=position;
            if (dashing)
            {
                dashTime=Mathf.Max(0,dashTime-dt);
                float t=1-dashTime/.22f;
                position=dashStart+dashDirection*dashLength*(t*t*(3-2*t));
                dashPose=Mathf.Sin(Mathf.PI*t);
                if(elapsed>=trailReady && (position-previous).sqrMagnitude>.015f)
                {
                    ShowEffect(EffectKind.Dash,previous,dashDirection);
                    trailReady=elapsed+.038f;
                }
                bodyYaw=Yaw(dashDirection);
                aimYaw=bodyYaw;
            }
            else
            {
                float carryPace=fieldContract?.Carrying==true?.86f:1;
                position=map.Move(position,key*6.4f*speed*carryPace*dt,.37f);
                Footstep(true,position,(position-previous).sqrMagnitude);
            }
            if(dt>0) playerVelocity=Vector2.Lerp(playerVelocity,(position-previous)/dt,Mathf.Clamp01(dt*14));
            FocusCamera(position,dt:dt);
            if (!dashing)
            {
                ReadAim();
                float desired=key.sqrMagnitude>0 ? Yaw(key) : aimYaw;
                bodyYaw=Mathf.MoveTowardsAngle(bodyYaw,desired,720*dt);
            }
            player.Root.position=World(position);
            shotTimer=Mathf.Max(0,shotTimer-dt);
            recoil=Mathf.Max(0,recoil-dt*7);
            if(firstStep) ReadWeaponSwitch();
            UpdateReload(dt);
            if(firstStep && ActionPressed(GameAction.Reload)) Reload();
            if(firstStep && !dashing && ActionPressed(GameAction.Equipment)) UseGear();
            UpdateGear();
            if ((burstRemaining>0 || Input.GetMouseButton(0)) && !suppressShotUntilRelease && !dashing &&
                reloadTimer<=0 && shotTimer<=0)
                TryFire();
            if(firstStep && ActionPressed(GameAction.Use) && !InteractStory() && !InteractWatch() && !UseStoryLog() && !UseFieldCache())
            {
                Station station=NearbyStation();
                if(NearPhone()) AnswerPhone();
                else if(station!=null) Purchase(station);
                else Collect();
            }
            else if(firstStep && ActionPressed(GameAction.Collect)) Collect();
            if(state!=ScreenState.Playing) return;
            float reloadPose=reloadTimer>0 ? Mathf.Sin(Mathf.PI*reloadTimer/ReloadDuration) : 0;
            player.Animate(dt,Mathf.Clamp01((position-previous).magnitude/(dt*6.4f+.001f)),bodyYaw,aimYaw,dashPose,0,recoil,reloadPose);
            if(story!=null) UpdateStoryThreats(dt);
            else if(watch!=null) UpdateWatchThreats(dt);
            else UpdateWave(dt);
            UpdateShots(dt);
            if (state!=ScreenState.Playing) return;
            UpdateEnemies(dt);
            if(state!=ScreenState.Playing) return;
            if(story!=null) AdvanceStory(dt);
            else if(watch!=null) AdvanceWatch(dt);
            else UpdateFieldContract(dt);
            if(extraction!=null && extraction.Open)
            {
                extraction.Advance(dt,(position-evacuationPoint).sqrMagnitude<=3.6f*3.6f);
                if(extraction.Complete)
                {
                    state=ScreenState.Victory;
                    if(RunRecords.RecordArena(CurrentArenaKey(),true,Mathf.CeilToInt(elapsed))) PlayerPrefs.Save();
                    SaveBest();
                    Sound("success",.8f);
                    return;
                }
            }
        }

        private void Dash(Vector2 direction)
        {
            float length=3.7f;
            if (Mathf.Abs(direction.x)>.001f)
                length=Mathf.Min(length,((direction.x>0?45.63f:-45.63f)-position.x)/direction.x);
            if (Mathf.Abs(direction.y)>.001f)
                length=Mathf.Min(length,((direction.y>0?45.63f:-45.63f)-position.y)/direction.y);
            length*=map.FirstCover(position,position+direction*length,.37f);
            if (length<=.06f) return;
            dashStart=position; dashDirection=direction; dashLength=length-.025f;
            dashTime=.22f; dashReady=elapsed+dashCooldown;
            dashGuardUntil=elapsed+.12f;
            burstRemaining=0;
            Sound("dash");
        }

        private void UpdateReload(float dt)
        {
            if(reloadTimer<=0) return;
            reloadTimer=Mathf.Max(0,reloadTimer-dt);
            if(reloadTimer>0) return;
            int amount=Mathf.Min(ammo,MagazineCapacity-Magazine);
            Magazine+=amount;
            ammo-=amount;
        }

        private void Reload()
        {
            if (reloadTimer<=0 && ammo>0 && Magazine<MagazineCapacity)
            {
                reloadTimer=ReloadDuration;
                burstRemaining=0;
                Sound("reload");
            }
        }

        private void TryFire()
        {
            if (Magazine==0) { Reload(); return; }
            Weapon w=Weapons[ActiveWeapon];
            if (burstRemaining==0) burstRemaining=Mathf.Min(w.Burst,Magazine);
            burstRemaining--;
            Magazine--;
            string sound=w.Visual switch {
                ShotVisual.Frost=>"frost", ShotVisual.Pulse=>"pulse", ShotVisual.Flare=>"scatter", ShotVisual.Arc=>"arc",
                ShotVisual.Rivet=>"shot", _=>w.Pellets>1?"scatter":w.Burst>1?"burst":"shot"
            };
            Sound(sound,.8f);
            shotTimer=burstRemaining>0?.082f:w.Delay;
            int tier=economy.Tier(ActiveWeapon);
            recoil=1;
            ShowEffect(EffectKind.Muzzle,position+aim*.84f,aim);
            projectilesFired+=w.Pellets;
            for (int i=0;i<w.Pellets;i++)
            {
                float spread=(i-(w.Pellets-1)*.5f)*w.Spread;
                Vector2 direction=w.Pellets==1?aim:RotateDirection(aim,spread);
                AddProjectile(position,direction,w.Speed,w.Reach*(1+.12f*tier),
                    w.Damage*(1+.33f*tier)*phoneSignal.PlayerDamage,
                    w.Visual);
            }
        }

        private static Vector2 RotateDirection(Vector2 direction,float angle)
        {
            float sin=Mathf.Sin(angle), cos=Mathf.Cos(angle);
            return new Vector2(direction.x*cos+direction.y*sin,direction.y*cos-direction.x*sin);
        }

        private void AddProjectile(Vector2 start,Vector2 direction,float speedValue,float range,float power,ShotVisual visual)
        {
            Stack<Projectile> pool=shotPools[(int)visual];
            if(!pool.TryPop(out Projectile shot))
            {
                var (width,height,length,color)=visual switch {
                    ShotVisual.Acid=>(.22f,.18f,.24f,"BAFF72"),
                    ShotVisual.Pulse=>(.11f,.072f,.42f,"88EFF9"),
                    ShotVisual.Frost=>(.072f,.072f,.26f,"ADE5FF"),
                    ShotVisual.Rivet=>(.072f,.072f,.26f,"BEE3F5"),
                    ShotVisual.Flare=>(.20f,.18f,.34f,"FF8959"),
                    ShotVisual.Arc=>(.10f,.10f,.34f,"A4CAFF"),
                    _=>(.072f,.072f,.26f,"FFE6A1")
                };
                Transform model=Models.Block(arenaContents,visual.ToString(),Vector3.zero,width,height,length,color);
                Models.VisualOnly(model);
                shot=new Projectile { Model=model, Visual=visual };
            }
            shot.Origin=shot.Position=start;
            shot.Velocity=direction*speedValue;
            shot.Life=range/speedValue;
            shot.Damage=power;
            shot.Penetrates=visual==ShotVisual.Pulse;
            shot.HitRecorded=false;
            shot.Model.SetPositionAndRotation(World(start,.82f),Quaternion.Euler(0,Yaw(direction),0));
            shot.Model.gameObject.SetActive(true);
            shots.Add(shot);
        }

        private static float CircleHit(Vector2 a,Vector2 delta,Vector2 center,float radius)
        {
            Vector2 f=a-center;
            return CollisionMath.Circle(f.x,f.y,delta.x,delta.y,radius);
        }

        private void UpdateShots(float dt)
        {
            for(int i=shots.Count-1;i>=0;i--)
            {
                Projectile shot=shots[i];
                if(!AdvanceShot(shot,dt))
                {
                    shots.RemoveAt(i);
                    shot.Pierced=shot.DeflectedBy=null;
                    Stack<Projectile> pool=shotPools[(int)shot.Visual];
                    if(pool.Count<36)
                    {
                        shot.Model.gameObject.SetActive(false);
                        pool.Push(shot);
                    }
                    else Destroy(shot.Model.gameObject);
                }
                if(state==ScreenState.Defeat) return;
            }
        }

        private bool AdvanceShot(Projectile shot,float dt)
        {
            float left=dt;
            while(left>1e-6f && shot.Life>0)
            {
                float travel=Mathf.Min(left,shot.Life);
                Vector2 delta=shot.Velocity*travel;
                Vector2 end=shot.Position+delta;
                float stop=map.FirstImpact(shot.Position,end);
                if(shot.Visual==ShotVisual.Acid)
                {
                    if(CircleHit(shot.Position,delta,position,.46f)<stop)
                    {
                        Hurt(shot.Damage,shot.Origin);
                        return false;
                    }
                }
                else
                {
                    Enemy target=FindEnemyHit(shot,delta,end,ref stop);
                    if(target!=null)
                    {
                        RecordProjectileHit(shot);
                        bool hitsArmor=target.Armor>0 && (target.Kind!=EnemyKind.Warden ||
                            Vector2.Dot(-shot.Velocity.normalized,target.Direction)>.35f);
                        if(shot.Visual!=ShotVisual.Flare && shot.DeflectedBy==null && hitsArmor &&
                            CollisionMath.RicochetRoll(Random.value,phoneSignal.RicochetPercent))
                        {
                            Deflect(shot,target,shot.Position+delta*stop);
                            if(map.Blocked(shot.Position,0)) return false;
                            float used=travel*stop;
                            left-=used;
                            shot.Life-=used;
                            continue;
                        }
                        if(shot.Visual==ShotVisual.Frost) target.SlowUntil=elapsed+1.35f;
                        ApplyBulletHit(target,shot.Damage,hitsArmor);
                        if(shot.Visual==ShotVisual.Flare)
                            FlareImpact(shot,shot.Position+delta*stop,target);
                        else if(shot.Visual==ShotVisual.Arc)
                            ChainArc(target,shot.Damage);
                        else if(shot.Visual==ShotVisual.Rivet && hitsArmor)
                            target.Armor=Mathf.Max(0,target.Armor-shot.Damage*.45f);
                        if(!shot.Penetrates) return false;
                        shot.Penetrates=false;
                        shot.Pierced=target;
                        shot.Damage*=.65f;
                        shot.Position+=delta*stop;
                        left-=travel*stop;
                        shot.Life-=travel*stop;
                        continue;
                    }
                }
                if(stop<=1 || map.Blocked(end,0))
                {
                    if(stop<=1 && shot.Visual is not (ShotVisual.Flare or ShotVisual.Acid))
                        CoverImpact(shot.Position+delta*stop,shot.Velocity);
                    if(shot.Visual==ShotVisual.Flare)
                    {
                        float contact=stop<=1?Mathf.Max(0,stop-.02f/Mathf.Max(.02f,delta.magnitude)):0;
                        FlareImpact(shot,shot.Position+delta*contact);
                    }
                    return false;
                }
                shot.Life-=travel;
                left-=travel;
                shot.Position=end;
            }
            if(shot.Life<=0)
            {
                if(shot.Visual==ShotVisual.Flare) FlareImpact(shot,shot.Position);
                return false;
            }
            shot.Model.position=World(shot.Position,.82f);
            return true;
        }

        private void RecordProjectileHit(Projectile shot)
        {
            if(shot.HitRecorded) return;
            projectilesHit++;
            shot.HitRecorded=true;
        }

        private void Deflect(Projectile shot,Enemy enemy,Vector2 contact)
        {
            Vector2 radial=contact-enemy.Position;
            Vector2 normal=radial.sqrMagnitude>.000001f ? radial.normalized : -shot.Velocity.normalized;
            CollisionMath.Reflect(shot.Velocity.x,shot.Velocity.y,normal.x,normal.y,out float vx,out float vy);
            shot.Velocity=new Vector2(vx,vy)*.78f;
            // Armor still wears down if the ricochet chance reaches 100% in a long match.
            enemy.Armor=Mathf.Max(0,enemy.Armor-shot.Damage*(shot.Visual==ShotVisual.Rivet?.38f:.20f));
            MarkHit(Mint);
            shot.Damage*=.55f;
            shot.Position=enemy.Position+normal*(enemy.Radius+.018f);
            shot.Model.rotation=Quaternion.Euler(0,Yaw(shot.Velocity),0);
            shot.DeflectedBy=enemy;

            if(!reducedFlashes)
            {
                Transform spark=Models.Block(arenaContents,"Ricochet flash",World(contact,.83f),
                    .15f,.12f,.32f,"A7F9FF");
                spark.rotation=shot.Model.rotation;
                Models.VisualOnly(spark);
                Destroy(spark.gameObject,.10f);
            }
        }

        private void ApplyBulletHit(Enemy target,float damage,bool hitsArmor)
        {
            float blocked=hitsArmor?Mathf.Min(target.Armor,damage*.65f):0;
            target.Armor-=blocked;
            target.Hp-=damage-blocked;
            target.RecoverAt=elapsed+2.6f;
            MarkHit(target.Hp<=0?Gold:blocked>0?Mint:Pale);
            if(target.Hp<=0) Kill(target);
            else if(elapsed>=target.NextHitCredit)
            {
                economy.Credit(10);
                target.NextHitCredit=elapsed+.19f;
            }
        }

        private void MarkHit(Color color)
        {
            hitMarkerUntil=elapsed+.13f;
            hitMarkerColor=color;
        }

        private void UpdateWave(float dt)
        {
            if(extraction!=null)
            {
                if(extraction.OpenAfter(wave,remaining,enemies.Count)) OpenEvacuation();
                if(extraction.Open)
                {
                    raidTimer-=dt;
                    if(raidTimer<=0 && enemies.Count<ActiveEnemyLimit && FindSpawn(out Vector2 raidPoint))
                    {
                        Spawn(Random.value<.35f?EnemyKind.Charger:EnemyKind.Runner,raidPoint);
                        raidTimer=.85f;
                    }
                    return;
                }
            }
            if(remaining>0)
            {
                spawnTimer-=dt;
                if(spawnTimer>0 || enemies.Count>=ActiveEnemyLimit) return;
                EnemyKind kind=HordeRules.Select(wave,remaining,wavePattern,Random.value);
                if(!FindSpawn(out Vector2 point)) {spawnTimer=.12f;return;}
                Spawn(kind,point);
                if(kind==EnemyKind.Overseer) Sound("warden",.82f);
                remaining--;
                spawnTimer=HordeRules.SpawnInterval(wave,difficulty,wavePattern);
            }
            else if(enemies.Count==0)
            {
                if(extraction==null && rest==5-difficulty && RunRecords.RecordArena(CurrentArenaKey(),false,wave))
                    PlayerPrefs.Save();
                rest-=dt;
                if(rest>0) return;
                wave++;
                wavePattern=HordeRules.Pattern(map.Layout.Seed,wave);
                BeginFieldContract();
                Sound("wave");
                remaining=HordeRules.WaveSize(wave,difficulty);
                rest=5-difficulty;
                spawnTimer=0;
                if(wave>1 && FindSupply(out Vector2 point))
                {
                    economy.Credit(125);
                    Drop(point,wave%2==0?46:32,14);
                }
                RefreshPhone();
                bool ring=wave%PhoneSignal.WaveInterval==0;
                if(ring) Sound("phone",.70f);
                Announce(ring ? $"Волна {wave} · таксофон звонит" : "Волна "+wave);
            }
        }

        private bool FindSpawn(out Vector2 point)
        {
            for(int i=0;i<64;i++)
            {
                float angle=Random.Range(0f,Mathf.PI*2);
                float radius=Random.Range(20f,34f);
                Vector2 candidate=position+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*radius;
                if(InView(candidate) || !OpenSpawn(candidate)) continue;
                point=candidate;
                return true;
            }

            // Prefer open positions beyond the view on very wide displays and crowded maps.
            float best=float.NegativeInfinity;
            point=Vector2.zero;
            for(int edge=0;edge<4;edge++)
            for(int slot=0;slot<9;slot++)
            {
                float across=-44+slot*11;
                float edgeCoordinate=edge%2==0?44:-44;
                Vector2 candidate=edge<2?new Vector2(edgeCoordinate,across):new Vector2(across,edgeCoordinate);
                float distance=(candidate-position).sqrMagnitude;
                if(distance<64 || !OpenSpawn(candidate)) continue;
                float score=distance+(InView(candidate)?0:QuarantineMap.Edge*QuarantineMap.Edge*8);
                if(score<=best) continue;
                point=candidate;
                best=score;
            }
            return best>float.NegativeInfinity;
        }

        private bool OpenSpawn(Vector2 candidate)
        {
            if(map.Blocked(candidate,1.3f)) return false;
            return !EnemyNear(candidate,1.5f);
        }

        private bool InView(Vector2 at,float margin=.03f)
        {
            Vector3 point=view.WorldToViewportPoint(World(at));
            return point.x>-margin && point.x<1+margin && point.y>-margin && point.y<1+margin;
        }

        private void OpenEvacuation()
        {
            ClearFieldContract();
            evacuationPoint=WatchRoute.FindEvacuation(map,position);
            Transform evacuation=Models.Node(arenaContents,"Extraction zone",World(evacuationPoint,.045f));
            BuildGroundRing(evacuation,3.6f,24,"A4F0CA","E9F1CD");
            Drop(evacuationPoint,44,20);
            raidTimer=1;
            Sound("wave");
            Announce("Эвакуационная зона открыта");
        }

        private bool FindSupply(out Vector2 point)
        {
            for(int i=0;i<16;i++)
            {
                float angle=Random.value*Mathf.PI*2;
                point=position+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*3.5f;
                if(!map.Blocked(point,.4f) && map.FirstCover(position,point,.35f)>=1) return true;
            }
            point=position;
            return true;
        }

        private static readonly (float Health,float Speed,float Radius)[] EnemyStats={
            (1,2.6f,.40f),(.62f,4.9f,.35f),(1.55f,2.05f,.49f),(.84f,2.62f,.41f),(1.02f,2.54f,.42f),
            (6.7f,3.36f,.69f),(1.18f,3.7f,.51f),(1.20f,3f,.53f),(1.32f,2.8f,.43f),
            (.58f,4.4f,.34f),(1.76f,2.45f,.62f),(.99f,2.58f,.45f),(1.40f,3.0f,.50f),
            (1.13f,2.45f,.43f),(1.95f,2.45f,.59f),(5.5f,2.70f,.68f),(.92f,3.8f,.39f)
        };

        private void Spawn(EnemyKind kind,Vector2 point)
        {
            int variant=(int)kind;
            var stats=EnemyStats[variant];
            var e=new Enemy { Kind=kind, Position=point, Direction=Vector2.up,
                SpawnOrder=enemySpawnCount++,
                Hp=(31+wave*4.5f)*(.88f+difficulty*.24f)*stats.Health,
                Speed=stats.Speed*(.93f+.115f*difficulty),Radius=stats.Radius };
            e.MaxHp=e.Hp;
            e.Armor=e.Hp*(kind==EnemyKind.Armored?.45f:kind==EnemyKind.Warden?.95f:kind==EnemyKind.Overseer?.29f:0);
            Stack<ActorModel> pool=enemyModels[variant];
            if(pool!=null && pool.TryPop(out ActorModel model))
            {
                idleEnemyModels--;
                e.Model=model;
                model.ResetPose();
            }
            else e.Model=new ActorModel(arenaContents,kind.ToString(),variant,false);
            e.Model.Root.position=World(point);
            e.Model.Root.gameObject.SetActive(true);
            enemies.Add(e);
            AddToEnemyGrid(e,EnemyCell(point));
        }

        private void UpdateEnemies(float dt)
        {
            reinforcements.Clear();
            for(int i=0;i<enemies.Count;i++)
            {
                Enemy e=enemies[i];
                Vector2 toPlayer=position-e.Position;
                float gap=toPlayer.magnitude;
                bool enraged=e.Kind==EnemyKind.Berserker && e.Hp<=e.MaxHp*.5f;
                bool overseer=e.Kind==EnemyKind.Overseer;
                float pace=enraged?1.65f:overseer && e.Hp<=e.MaxHp*.5f?1.26f:1;
                float mobility=(elapsed<e.SlowUntil?.62f:1)*pace*phoneSignal.ZombieSpeed;
                float moveSpeed=e.Speed*mobility;
                float reach=e.Kind==EnemyKind.Boss?2.2f:e.Kind==EnemyKind.Warden?1.28f:1.08f;
                bool split=e.Kind==EnemyKind.SplitSpitter;
                bool ranged=e.Kind==EnemyKind.Spitter || split;
                bool charging=e.Kind==EnemyKind.Charger || e.Kind==EnemyKind.Boss;
                bool canCall=e.Kind==EnemyKind.Caller && !e.Called && enemies.Count<ActiveEnemyLimit-1;
                if(e.Kind==EnemyKind.Regenerator && elapsed>=e.RecoverAt)
                    e.Hp=Mathf.Min(e.MaxHp,e.Hp+e.MaxHp*.15f*dt);
                bool volatileEnemy=e.Kind==EnemyKind.Bloater;
                bool breaker=e.Kind==EnemyKind.Breaker || overseer;
                bool medic=e.Kind==EnemyKind.Medic;
                float attackRange=ranged?10:canCall?8:charging?6.3f:volatileEnemy?2.6f:breaker?ShockRadiusFor(e):reach;
                bool needsSight=gap<=attackRange || (ranged && gap<13) || CanFlank(e.Kind,gap);
                bool? clear=needsSight && e.Charge<=0 && e.Windup<=0
                    ? map.FirstCover(e.Position,position)>=1 : (bool?)null;
                e.Cooldown=Mathf.Max(0,e.Cooldown-dt);
                e.Swing=Mathf.Max(0,e.Swing-dt*5f);
                Vector2 previous=e.Position;
                bool movingInAir=e.LeapTime>0;
                if(movingInAir) AdvanceLeap(e,dt);
                else if(e.Charge>0)
                {
                    e.Charge-=dt;
                    float stride=(e.Kind==EnemyKind.Boss?13f:17f)*dt*mobility;
                    Vector2 next=e.Position+e.Direction*stride;
                    if(map.FirstCover(e.Position,next,e.Radius)<1 || map.Blocked(next,e.Radius))
                        e.Charge=0;
                    else
                        e.Position=next;
                    if(Vector2.Distance(position,e.Position)<=reach && map.FirstCover(e.Position,position)>=1)
                    {
                        e.Charge=0;
                        Hurt(e.Kind==EnemyKind.Boss?28:21,e.Position);
                    }
                }
                else if(e.Windup>0)
                {
                    e.Windup-=dt;
                    if(e.Windup<=0)
                    {
                        if(volatileEnemy)
                        {
                            e.Hp=0;
                            Detonate(e);
                            enemies.RemoveAt(i--);
                            if(state==ScreenState.Defeat) return;
                            continue;
                        }
                        e.Swing=1;
                        e.Model.HideAreaWarning();
                        e.Cooldown=ranged?2.4f:charging?2.45f:.82f;
                        if(e.PreparingLeap) BeginLeap(e);
                        else if(e.Healing)
                        {
                            e.Healing=false;
                            e.Cooldown=5.1f;
                            HealPack(e,true);
                        }
                        else if(breaker)
                        {
                            e.Cooldown=overseer?2.45f:3.15f;
                            Shockwave(e,gap);
                        }
                        else if(charging)
                            e.Charge=.39f;
                        else if(ranged)
                        {
                            if(split)
                            {
                                AddProjectile(e.Position,e.Aim,13,14,15,ShotVisual.Acid);
                                AddProjectile(e.Position,RotateDirection(e.Aim,SplitSpitAngle),13,14,15,ShotVisual.Acid);
                            }
                            else AddProjectile(e.Position,e.Aim,11.8f,13,14,ShotVisual.Acid);
                            SoundAt("spit",e.Position,.78f);
                        }
                        else if(canCall)
                        {
                            e.Called=true;
                            SoundAt("call",e.Position,.78f);
                            Vector2 side=new(e.Aim.y,-e.Aim.x);
                            for(int sign=-1;sign<=1;sign+=2)
                            {
                                Vector2 at=e.Position+side*1.35f*sign;
                                if(!map.Blocked(at,.4f) && Vector2.Distance(position,at)>1.1f)
                                    reinforcements.Add(at);
                            }
                        }
                        else if(gap<=reach && map.FirstCover(e.Position,position)>=1)
                            Hurt(e.Kind==EnemyKind.Boss?28:e.Kind==EnemyKind.Warden?19:e.Kind==EnemyKind.Armored || enraged?16:10,e.Position);
                    }
                }
                else if(e.Kind==EnemyKind.Leaper && e.Cooldown<=0 && PrepareLeap(e,gap)) { }
                else if(elapsed<decoyUntil && FollowDecoy(e,gap,dt,moveSpeed))
                {
                    // The decoy consumed this enemy's movement or attack.
                }
                else if(medic && e.Cooldown<=0 && gap<=11 && HealPack(e,false))
                {
                    e.Healing=true;
                    e.Windup=HealWindup;
                    e.Model.ShowAreaWarning(HealRadius,"9BEFD3");
                }
                else if(e.Cooldown<=0 && gap<=attackRange && clear==true
                    && (!charging || gap<=reach || OpenCharge(e,toPlayer/gap,gap,reach)))
                {
                    e.Windup=ranged?.58f:canCall?.72f:charging?.59f:volatileEnemy?.88f:breaker?ShockTimeFor(e):.29f;
                    if(breaker) e.Model.ShowAreaWarning(ShockRadiusFor(e),overseer?"A5D1FF":"FFA866");
                    e.Aim=AttackAim(e,toPlayer,gap,ranged,charging,reach);
                    e.HasReposition=false;
                    e.RepositionUntil=0;
                    e.Direction=e.Aim;
                }
                else if(clear!=true || gap>(ranged?6.6f:reach*.8f) || (ranged && gap<3.6f))
                {
                    Vector2 point=EnemyMoveTarget(e,toPlayer,gap,clear,ranged,reach);
                    Vector2 offset=point-e.Position;
                    float distance=offset.magnitude;
                    Vector2 direction=distance>.00001f?offset/distance:Vector2.zero;
                    if((point-position).sqrMagnitude<.01f || offset.sqrMagnitude>.8f)
                        direction+=Vector2.ClampMagnitude(SeparateEnemy(e),.56f);
                    float stride=Mathf.Min(moveSpeed*dt,distance);
                    e.Position=map.Move(e.Position,direction.normalized*stride,e.Radius);
                    if(e.HasReposition && (e.Position-e.Reposition).sqrMagnitude<.10f)
                        e.RepositionUntil=0;
                    if((e.Position-previous).sqrMagnitude>.00001f)
                        e.Direction=(e.Position-previous).normalized;
                }
                Vector2 displacement=e.Position-previous;
                if(displacement.sqrMagnitude>0)
                {
                    MoveInEnemyGrid(e,previous);
                    e.Model.Root.position=World(e.Position,LeapHeight(e));
                    if(!movingInAir) Footstep(false,e.Position,displacement.sqrMagnitude);
                }
                bool visible=InView(e.Position,.16f);
                e.Model.Animate(dt,Mathf.Clamp01(displacement.magnitude/(dt*moveSpeed+.001f)),
                    visible?Yaw(e.Direction):0,0,e.LeapTime>0?.65f:e.Charge>0?.77f:0,e.Windup>0?-.31f:e.Swing,0,0,visible);
                if(state==ScreenState.Defeat) return;
            }
            foreach(Vector2 p in reinforcements)
            {
                if(enemies.Count>=ActiveEnemyLimit) break;
                Spawn(EnemyKind.Runner,p);
            }
        }

        private void ReleaseEnemyModel(Enemy enemy)
        {
            Stack<ActorModel> pool=enemyModels[(int)enemy.Kind]??=new Stack<ActorModel>();
            enemy.Model.Root.gameObject.SetActive(false);
            if(idleEnemyModels>=32 || pool.Count>=5)
            {
                Destroy(enemy.Model.Root.gameObject);
                return;
            }
            pool.Push(enemy.Model);
            idleEnemyModels++;
        }

        private void Detonate(Enemy enemy)
        {
            RemoveFromEnemyGrid(enemy,EnemyCell(enemy.Position));
            ReleaseEnemyModel(enemy);
            if(!reducedFlashes)
            {
                var blast=Models.Part(arenaContents,"Volatile cloud","bush",World(enemy.Position,.43f),
                    new Vector3(6.4f,.96f,6.4f),"EFB465");
                Models.VisualOnly(blast);
                Destroy(blast.gameObject,.17f);
            }
            SoundAt("volatile",enemy.Position,.85f);
            if((enemy.Position-position).sqrMagnitude<=3.2f*3.2f && map.FirstCover(enemy.Position,position)>=1)
                Hurt(32,enemy.Position);
        }

        private void Kill(Enemy e)
        {
            enemies.Remove(e);
            RemoveFromEnemyGrid(e,EnemyCell(e.Position));
            ReleaseEnemyModel(e);
            kills++;
            if(fieldContract!=null)
                fieldContract.RecordKill(e.Kind,(e.Position-fieldPoint).sqrMagnitude<=
                    FieldContract.ContainmentRadius*FieldContract.ContainmentRadius);
            bool boss=HordeRules.IsBoss(e.Kind);
            if(e.Kind==EnemyKind.Boss && story!=null) storyBossDefeated=true;
            if(e.Kind==EnemyKind.Overseer && watch!=null) watchBossDefeated=true;
            economy.Credit(boss?450:e.Kind==EnemyKind.Armored || e.Kind==EnemyKind.Charger?85:65);
            if(boss || kills%5==0)
                Drop(e.Position,boss?64:14,boss?30:0);
        }

        private void Hurt(float amount,Vector2 source)
        {
            if(hurtFlash>.10f || elapsed<dashGuardUntil) return;
            hurtFlash=.24f;
            damageDirection=(source-position).normalized;
            damageIndicatorUntil=elapsed+.65f;
            Sound("hit");
            fieldContract?.InterruptHold();
            hp=Mathf.Max(0,hp-amount*(.78f+.28f*difficulty)*armor*phoneSignal.ZombieDamage);
            if(hp>0) return;
            state=ScreenState.Defeat;
            fallTime=0;
            SaveBest();
        }

        private void SaveBest()
        {
            bool changed=story==null && watch==null && extraction==null && remaining==0 && enemies.Count==0 &&
                RunRecords.RecordArena(CurrentArenaKey(),false,wave);
            if(kills>best)
            {
                best=kills;
                PlayerPrefs.SetInt("Zone04.Best",best);
                changed=true;
            }
            if(changed) PlayerPrefs.Save();
        }

        private void Drop(Vector2 p,int rounds,float heal,int credits=0)
        {
            Transform model=Models.Block(arenaContents,credits>0?"Credit cache":"Supplies",World(p,.25f),
                .78f,.49f,.63f,credits>0?"C093D8":heal>0?"82C681":"AF9263");
            Models.Detail(model,"Lid","cowl",new Vector3(0,.227f,0),new Vector3(.80f,.104f,.65f),"516D72",shadows:false);
            for(int side=-1;side<=1;side+=2)
                Models.DetailBlock(model,"Latch",new Vector3(side*.24f,.20f,.321f),.075f,.076f,.046f,"DCC08A",shadows:false);
            Models.DetailBlock(model,"Identification strip",new Vector3(0,.283f,0),.41f,.033f,.16f,
                credits>0?"DFC4F2":heal>0?"A3E5AB":"F2CC80",shadows:false);
            supplies.Add(new Supply { Model=model, Position=p, Ammo=rounds, Heal=heal, Credits=credits });
        }

        private Supply NearbySupply()
        {
            int missingAmmo=MaxReserve-ammo;
            float missingHealth=maxHp-hp;
            float nearestSquared=2f*2f;
            Supply result=null;
            foreach(Supply s in supplies)
            {
                float gapSquared=(position-s.Position).sqrMagnitude;
                if(gapSquared>=nearestSquared || !s.CanCollect(missingAmmo,missingHealth) || map.FirstCover(position,s.Position)<1)
                    continue;
                nearestSquared=gapSquared;
                result=s;
            }
            return result;
        }

        private void Collect()
        {
            Supply s=NearbySupply();
            if(s==null) return;
            int gained=Mathf.Min(MaxReserve-ammo,s.Ammo);
            ammo+=gained;
            s.Ammo-=gained;
            float healed=Mathf.Min(maxHp-hp,s.Heal);
            hp+=healed;
            s.Heal-=healed;
            int credits=s.Credits;
            s.Credits=0;
            economy.Credit(credits);

            string pickup=credits>0 ? $"Схрон · +{credits} очков" : "Припасы";
            if(gained>0) pickup+=$" · +{gained} патронов";
            if(healed>0) pickup+=$" · +{Mathf.CeilToInt(healed)} здоровья";
            Sound("pickup");
            Announce(pickup);
            if(s.Ammo==0 && s.Heal<=0)
            {
                Destroy(s.Model.gameObject);
                supplies.Remove(s);
            }
        }

        private void Announce(string line) { notice=line; noticeUntil=elapsed+2.6f; }

        private void SetDisplay(bool full)
        {
            displayGrace=Time.unscaledTime+.35f;
            suppressShotUntilRelease=true;
            Screen.fullScreenMode=full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            PlayerPrefs.SetInt("Zone04.Fullscreen",full?1:0);
            PlayerPrefs.Save();
        }

        private Texture2D UiSwatch(string hex)
        {
            var swatch=new Texture2D(2,2,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
            Color color=Models.Tint(hex);
            swatch.SetPixels(new[]{color,color,color,color});
            swatch.Apply(false,true);
            return swatch;
        }

        private void Skin()
        {
            if (white!=null) return;
            white=Texture2D.whiteTexture;
            headline=LabelStyle(54,FontStyle.Bold,Pale);
            text=LabelStyle(20,FontStyle.Bold,Pale);
            small=LabelStyle(15,FontStyle.Normal,Models.Tint("C1D4E8"));
            storyRadio=new GUIStyle(small){wordWrap=true};
            button=new GUIStyle(GUI.skin.button) { fontSize=17, fontStyle=FontStyle.Bold,
                alignment=TextAnchor.MiddleCenter };
            button.normal.background=UiSwatch("29445E");
            button.hover.background=UiSwatch("3A5773");
            button.active.background=UiSwatch("557687");
            button.normal.textColor=button.hover.textColor=button.active.textColor=Pale;
            seedField=new GUIStyle(GUI.skin.textField) { fontSize=17, fontStyle=FontStyle.Bold };
            seedField.normal.textColor=seedField.focused.textColor=Pale;
        }

        private static GUIStyle LabelStyle(int size,FontStyle weight,Color color)
        {
            var style=new GUIStyle(GUI.skin.label) { fontSize=size, fontStyle=weight };
            style.normal.textColor=color;
            return style;
        }

        private void Fill(Rect r,Color color)
        {
            Color old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(r,white);
            GUI.color=old;
        }

        private void Panel(Rect r,Color accent)
        {
            Fill(r,Ink);
            Fill(new Rect(r.x,r.y,r.width,3),accent);
        }

        private void Meter(Rect r,float ratio,Color color)
        {
            Fill(r,Models.Tint("405365"));
            r.width*=Mathf.Clamp01(ratio);
            Fill(r,color);
        }

        private void OnGUI()
        {
            if (view==null || Screen.width<1 || Screen.height<1) return;
            Skin();
            if(state==ScreenState.Playing && Event.current.type==EventType.Repaint) DrawRain();
            float scale=Mathf.Min(Screen.width/1080f,Screen.height/720f);
            float w=Screen.width/scale,h=Screen.height/scale;
            Matrix4x4 original=GUI.matrix;
            GUI.matrix=original*Matrix4x4.Scale(new Vector3(scale,scale,1));
            try { DrawScreen(w,h,scale); }
            finally { GUI.matrix=original; }
        }

        private void DrawScreen(float w,float h,float scale)
        {
            if(state==ScreenState.TacticalMap)
            {
                DrawTacticalMap(w,h,scale);
                return;
            }
            if(state==ScreenState.Settings)
            {
                Fill(new Rect(0,0,w,h),new Color(.03f,.08f,.14f,.74f));
                DrawSettings(w,h);
                return;
            }
            if (state is ScreenState.Title or ScreenState.Briefing or ScreenState.Gear)
            {
                Fill(new Rect(0,0,w,h),new Color(.06f,.13f,.19f,.40f));
                if(state==ScreenState.Title) DrawTitle(h);
                else if(state==ScreenState.Gear) DrawGearChoice(w,h);
                else DrawBriefing(w,h);
                return;
            }
            if (state==ScreenState.Playing && Event.current.type==EventType.Repaint)
            {
                DrawThreats(scale);
                DrawStationSigns(scale);
                DrawPhoneSign(scale);
                if(story!=null) DrawStoryMarker(scale);
                else if(watch!=null) DrawObjectiveMarker(WatchTarget,WatchColor,scale,147);
                else if(HasFieldPoint) DrawObjectiveMarker(fieldPoint,ContractGreen,scale,extraction==null?194:252);
                else if(extraction!=null && extraction.Open) DrawObjectiveMarker(evacuationPoint,Mint,scale);
                if(waypoint.HasValue && (waypoint.Value-position).sqrMagnitude>1)
                    DrawObjectiveMarker(waypoint.Value,Pale,scale,263);
                DrawDamageDirection(scale);
                if(hurtFlash>0 && !reducedFlashes)
                {
                    var flash=new Color(.67f,.11f,.08f,hurtFlash*1.7f);
                    Fill(new Rect(0,0,w,7),flash);
                    Fill(new Rect(0,h-7,w,7),flash);
                    Fill(new Rect(0,0,7,h),flash);
                    Fill(new Rect(w-7,0,7,h),flash);
                }
            }
            if(Event.current.type==EventType.Repaint) DrawHud(w,h);
            if (state==ScreenState.Playing)
            {
                if(Event.current.type==EventType.Repaint) DrawCrosshair(scale);
                return;
            }
            Fill(new Rect(0,0,w,h),new Color(.03f,.08f,.14f,.71f));
            if(state==ScreenState.Victory && story!=null) DrawCampaignResult(w,h);
            else DrawPause(w,h);
        }

        private Vector2 Project(Vector2 location,float height,float scale)
        {
            Vector3 p=view.WorldToScreenPoint(World(location,height));
            return new Vector2(p.x/scale,(Screen.height-p.y)/scale);
        }

        private void DrawThreats(float scale)
        {
            bool hunt=fieldContract?.Kind==ContractKind.Hunt;
            foreach(Enemy e in enemies)
            {
                bool boss=HordeRules.IsBoss(e.Kind);
                bool showHealth=boss || e.Hp<e.MaxHp;
                bool huntTarget=hunt && HordeRules.IsElite(e.Kind);
                bool leaping=e.PreparingLeap || e.LeapTime>0;
                if(!showHealth && !huntTarget && !leaping && e.Windup<=0) continue;
                Vector2 point=Project(e.Position,(boss?2.8f:2.1f)+LeapHeight(e),scale);
                if(point.x<-100 || point.x>Screen.width/scale+100 || point.y<-100 || point.y>Screen.height/scale+100)
                {
                    if(leaping) ShowLeapTarget(e,point,scale);
                    continue;
                }
                Color warning=e.Kind switch {
                    EnemyKind.Spitter or EnemyKind.SplitSpitter=>AcidWarning,
                    EnemyKind.Caller=>CallerWarning,
                    EnemyKind.Bloater=>BlastWarning,
                    _=>Gold
                };
                if(showHealth)
                    Meter(new Rect(point.x-(boss?38:18),point.y-7,
                        boss?76:36,4),e.Hp/e.MaxHp,
                        e.Kind==EnemyKind.Regenerator?StoryViolet:EnemyMarker);
                if(huntTarget)
                    Fill(new Rect(point.x+18,point.y-17,5,5),ContractGreen);
                if(leaping)
                {
                    ShowLeapTarget(e,point,scale);
                    continue;
                }
                if(e.Kind==EnemyKind.Overseer && e.Windup<=0)
                    GUI.Label(new Rect(point.x-53,point.y-31,110,24),"СМОТРИТЕЛЬ",small);
                if(e.Windup>0 && (e.Healing || e.Kind is EnemyKind.Breaker or EnemyKind.Overseer))
                {
                    DrawPackWarning(e,point);
                    continue;
                }
                if(e.Kind==EnemyKind.Bloater && e.Windup>0)
                {
                    GUI.Label(new Rect(point.x-30,point.y-44,75,23),"ВЗРЫВ",small);
                    Meter(new Rect(point.x-21,point.y-24,42,4),1-e.Windup/.88f,warning);
                    continue;
                }
                if(e.Windup<=0) continue;
                bool spit=e.Kind==EnemyKind.Spitter || e.Kind==EnemyKind.SplitSpitter;
                bool ranged=spit || e.Kind==EnemyKind.Charger || e.Kind==EnemyKind.Boss;
                Vector2 begin=Project(e.Position,.12f,scale);
                if(ranged)
                {
                    Vector2 end=Project(e.Position+e.Aim*(spit?5.5f:3.8f),.12f,scale);
                    DrawAimWarning(begin,end,warning);
                    if(e.Kind==EnemyKind.SplitSpitter)
                        DrawAimWarning(begin,Project(e.Position+RotateDirection(e.Aim,SplitSpitAngle)*5.5f,.12f,scale),warning);
                }
                Fill(new Rect(point.x-4,point.y-20,8,8),warning);
            }
        }

        private void DrawAimWarning(Vector2 begin,Vector2 end,Color warning)
        {
            Vector2 delta=end-begin;
            Matrix4x4 old=GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,begin);
            Fill(new Rect(begin.x,begin.y-1.5f,delta.magnitude,3),warning);
            GUI.matrix=old;
        }

        private void DrawTitle(float h)
        {
            float x=40,y=(h-686)/2;
            Panel(new Rect(x,y,504,686),Gold);
            GUI.Label(new Rect(x+28,y+29,445,82),"ЗОНА 04",headline);
            GUI.Label(new Rect(x+32,y+120,436,28),"ОДИН ПРОТИВ ОРДЫ",text);
            GUI.Label(new Rect(x+32,y+171,436,26),"Сложность",small);
            string[] levels={"Разведка","Выживание","Кошмар"};
            for(int i=0;i<3;i++)
            {
                var r=new Rect(x+32+i*145,y+200,135,41);
                Color old=GUI.color;
                if(difficulty==i) GUI.color=Gold;
                if(GUI.Button(r,levels[i],button))
                {
                    difficulty=i;
                    PlayerPrefs.SetInt("Zone04.Difficulty",i);
                    PlayerPrefs.Save();
                }
                GUI.color=old;
            }
            string mode=selectedMode switch {
                MatchMode.Evacuation=>"Эвакуация после 5 волн", MatchMode.NightWatch=>"Ночной дозор", _=>"Бесконечное выживание"
            };
            if(GUI.Button(new Rect(x+32,y+252,440,43),"Режим · "+mode,button))
            {
                selectedMode=(MatchMode)(((int)selectedMode+1)%3);
                PlayerPrefs.SetInt("Zone04.MatchMode",(int)selectedMode);
                PlayerPrefs.Save();
            }
            GUI.Label(new Rect(x+32,y+303,440,24),"Код карты · оставь пустым для новой",small);
            Event menuEvent=Event.current;
            if(GUI.GetNameOfFocusedControl()=="MapSeed" && menuEvent.type==EventType.KeyDown && !menuEvent.alt)
            {
                if(menuEvent.keyCode==KeyCode.Return || menuEvent.keyCode==KeyCode.KeypadEnter)
                {
                    menuEvent.Use();
                    StartGenerated();
                    if(state==ScreenState.Playing) GUIUtility.keyboardControl=0;
                }
                else if(menuEvent.keyCode==KeyCode.Escape)
                {
                    GUIUtility.keyboardControl=0;
                    menuEvent.Use();
                }
            }
            GUI.SetNextControlName("MapSeed");
            string nextSeed=GUI.TextField(new Rect(x+32,y+332,336,33),seedText,10,seedField);
            if(nextSeed!=seedText) { seedText=nextSeed; seedError=""; }
            seedEditing=GUI.GetNameOfFocusedControl()=="MapSeed";
            if(GUI.Button(new Rect(x+379,y+332,93,33),"Очистить",button))
            {
                seedText="";
                seedError="";
                GUIUtility.keyboardControl=0;
                seedEditing=false;
            }
            if(seedError.Length>0)
                GUI.Label(new Rect(x+32,y+368,440,24),seedError,small);
            if(GUI.Button(new Rect(x+32,y+403,214,47),"1   Классическая карта",button)) StartMatch(false);
            if(GUI.Button(new Rect(x+258,y+403,214,47),"2   Случайная карта",button)) StartGenerated();
            if(GUI.Button(new Rect(x+32,y+462,214,47),"4   Грузовой терминал",button)) StartMatch(false,preset:ArenaPreset.Freight);
            if(GUI.Button(new Rect(x+258,y+462,214,47),"5   Дамба Маяка",button)) StartMatch(false,preset:ArenaPreset.Dam);
            if(GUI.Button(new Rect(x+32,y+518,214,47),"3   Сюжетная кампания",button)) OpenCampaign();
            if(GUI.Button(new Rect(x+258,y+518,214,47),"6   Подстанция Север",button)) StartMatch(false,preset:ArenaPreset.Substation);
            if(GUI.Button(new Rect(x+32,y+574,440,40),"Снаряжение · "+FieldGear.Name(selectedGear),button))
                state=ScreenState.Gear;
            if(GUI.Button(new Rect(x+32,y+627,214,35),"Настройки",button)) OpenSettings();
            if(GUI.Button(new Rect(x+258,y+627,214,35),"Выйти",button)) Application.Quit();
            GUI.Label(new Rect(x+33,y+666,440,17),"WASD · движение   ЛКМ · огонь",small);
        }

        private void DrawBriefing(float w,float h)
        {
            float x=w/2-325,y=h/2-224;
            Panel(new Rect(x,y,650,448),StoryViolet);
            GUI.Label(new Rect(x+24,y+15,602,78),"Кампания",headline);
            for(int i=0;i<SignalMission.ChapterCount;i++)
            {
                Rect row=new(x+26,y+100+i*48,598,42);
                bool unlocked=SignalMission.Available(i,campaignCompleted);
                bool enabled=GUI.enabled;
                Color color=GUI.color;
                GUI.enabled=unlocked;
                if(i==selectedChapter) GUI.color=StoryViolet;
                string status=i<campaignCompleted?"Пройдено":unlocked?"Доступно":"Закрыто";
                if(GUI.Button(row,$"{i+1}   {SignalMission.GetChapter(i).Title}   ·   {status}",button))
                    selectedChapter=i;
                GUI.enabled=enabled;
                GUI.color=color;
            }
            SignalMission.Chapter chapter=SignalMission.GetChapter(selectedChapter);
            GUI.Label(new Rect(x+27,y+246,596,61),chapter.Brief,storyRadio);
            var record=RunRecords.ChapterBest(selectedChapter,difficulty);
            if(record.Time>0)
                GUI.Label(new Rect(x+27,y+309,596,28),
                    $"Лучшее время {RunRecords.FormatTime(record.Time)} · Радиозаписи {record.Logs}/{chapter.Logs.Length}",small);
            if(GUI.Button(new Rect(x+26,y+347,598,41),"Начать главу · Enter",button)) StartStory(selectedChapter);
            if(GUI.Button(new Rect(x+26,y+401,598,33),"Назад · Esc",button)) state=ScreenState.Title;
        }

        private void DrawHud(float w,float h)
        {
            Panel(new Rect(22,22,282,generated?116:94),Mint);
            GUI.Label(new Rect(36,33,254,28),story!=null?story.Info.Title:map.Layout.Name,text);
            string power=economy.Powered?"Питание подано":"Нет питания";
            power+=" · Рикошет "+phoneSignal.RicochetPercent+"%";
            GUI.Label(new Rect(36,61,254,25),power,small);
            GUI.Label(new Rect(36,85,254,22),$"{weather.Clock} · {weather.Label}",small);
            if(generated) GUI.Label(new Rect(36,106,254,21),"Код карты "+map.Layout.Seed,small);

            float x=w/2-143;
            if(story!=null) DrawStoryHud(w);
            else if(watch!=null) DrawWatchHud(w);
            else
            {
                Panel(new Rect(x,22,286,78),Gold);
                string waveLabel=extraction!=null && extraction.Open ? "Эвакуация"
                    : remaining+enemies.Count>0 ? $"Волна {wave:00}"
                    : $"До волны {wave+1:00} · {Mathf.CeilToInt(rest)} с";
                GUI.Label(new Rect(x+16,33,252,28),waveLabel,text);
                string count=$"Врагов {remaining+enemies.Count}  ·  Устранено {kills}";
                GUI.Label(new Rect(x+16,64,254,25),wavePattern==WavePattern.Standard || remaining+enemies.Count==0
                    ?count:WavePatternName()+" · "+(remaining+enemies.Count),small);
                if(extraction!=null)
                {
                    bool open=extraction.Open;
                    Panel(new Rect(x,110,286,63),Mint);
                    string goal=open ? $"Эвакуация · {extraction.Remaining:0.0} с" : $"Эвакуация после волны {ExtractionMission.RequiredWaves}";
                    GUI.Label(new Rect(x+12,117,264,26),goal,text);
                    if(open)
                    {
                        float distance=Vector2.Distance(position,evacuationPoint);
                        GUI.Label(new Rect(x+12,143,264,22),distance<=3.6f?"Удерживай зону":$"До зоны {distance:0} м",small);
                        Meter(new Rect(x+12,165,262,4),1-extraction.Remaining/ExtractionMission.RequiredSeconds,Mint);
                    }
                }
            }
            float noticeY=story!=null?190:watch!=null?123:extraction==null?107:181;
            if(MainRadioVisible && LogRadioVisible) noticeY+=48;
            if(fieldContract!=null)
            {
                DrawContractHud(w,noticeY);
                noticeY+=65;
            }
            if(elapsed<noticeUntil)
                GUI.Label(new Rect(x-90,noticeY,466,27),notice,small);

            Panel(new Rect(22,h-105,244,83),hp<32?Models.Tint("F29288"):Mint);
            GUI.Label(new Rect(36,h-94,210,28),$"Здоровье {Mathf.CeilToInt(hp)} / {Mathf.CeilToInt(maxHp)}",text);
            Meter(new Rect(36,h-53,214,6),hp/maxHp,Mint);

            Panel(new Rect(x,h-133,286,111),Mint);
            GUI.Label(new Rect(x+16,h-125,254,27),$"ОЧКИ  {economy.Points:N0}",text);
            Fill(new Rect(x+16,h-94,254,2),economy.Powered?Mint:Gold);
            string dash=elapsed>=dashReady?$"{ActionKey(GameAction.Dash)} · Рывок готов":$"Рывок через {dashReady-elapsed:0.0} с";
            GUI.Label(new Rect(x+16,h-90,248,23),dash,small);
            DrawGearMeter(x+16,h-61);

            DrawLoadout(w-326,h-151);

            if(showMap) DrawMap(w);
            Station station=NearbyStation();
            Supply supply=NearbySupply();
            int nearbyLog=NearbyStoryLog();
            bool fieldNearby=NearFieldCache();
            bool phoneNearby=NearPhone();
            bool missionNearby=StoryInteractable() || WatchNearby();
            if(missionNearby || nearbyLog>=0 || fieldNearby || phoneNearby || station!=null || supply!=null)
            {
                string use=ActionKey(GameAction.Use)+"   ";
                string extra=supply!=null?"     "+ActionKey(GameAction.Collect)+"  Припасы":"";
                string hint=use+(supply!=null && supply.Credits>0
                    ? $"Забрать схрон · +{supply.Credits} очков" : "Подобрать припасы");
                if(missionNearby) hint=use+(story!=null?story.Current.Task:WatchTask())+extra;
                else if(nearbyLog>=0 || fieldNearby)
                    hint=use+(fieldNearby?FieldInteractionHint():"Прослушать радиозапись")+extra;
                else if(phoneNearby) hint=PhoneHint()+extra;
                else if(station!=null)
                {
                    string unavailable=StationUnavailable(station);
                    int cost=StationPrice(station);
                    string detail=unavailable.Length>0?unavailable:
                        cost+(cost>economy.Points?" очков · не хватает":" очков");
                    string purchase=station.Kind==StationKind.Weapon || station.Kind==StationKind.Case
                        ? loadout.Count==WeaponLoadout.SlotCount?$" · Замена слота {loadout.ActiveSlot+1}":" · Второе оружие"
                        : "";
                    string trait=station.Kind==StationKind.Weapon?WeaponTrait(station.Weapon):"";
                    hint=use+StationTitle(station)+trait+"  ·  "+detail+(unavailable.Length==0?purchase:"")+extra;
                }
                var r=new Rect(w/2-335,h-194,670,34);
                Panel(r,Gold);
                GUI.Label(new Rect(r.x+12,r.y+5,r.width-24,25),hint,small);
            }

        }

        private void DrawMap(float w)
        {
            var r=new Rect(w-175,22,153,171);
            Panel(r,Mint);
            GUI.Label(new Rect(r.x+10,r.y+8,133,22),"КАРТА · "+ActionKey(GameAction.Map),small);
            DrawArenaMap(new Rect(r.x+10,r.y+36,133,125),false);
        }

        private void DrawDamageDirection(float scale)
        {
            if(elapsed>=damageIndicatorUntil || damageDirection.sqrMagnitude<.001f) return;
            Vector2 origin=Project(position,.82f,scale);
            Vector2 direction=(Project(position+damageDirection,.82f,scale)-origin).normalized;
            Vector2 mark=origin+direction*47;
            float angle=Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg;
            Matrix4x4 original=GUI.matrix;
            GUIUtility.RotateAroundPivot(angle,mark);
            Color color=LowAmmo;
            color.a=Mathf.Clamp01((damageIndicatorUntil-elapsed)/.25f);
            Fill(new Rect(mark.x-2,mark.y-14,4,28),color);
            GUI.matrix=original;
        }

        private string WavePatternName() => wavePattern switch {
            WavePattern.Swarm=>"Быстрая стая",
            WavePattern.Armor=>"Бронированные",
            WavePattern.Acid=>"Кислотная волна",
            WavePattern.Volatile=>"Взрывная волна",
            WavePattern.Regrowth=>"Регенерация",
            WavePattern.Guard=>"Щитоносцы",
            WavePattern.Frenzy=>"Берсерки",
            WavePattern.Support=>"Группа санитаров",
            WavePattern.Quake=>"Ударная волна",
            WavePattern.Leap=>"Стая прыгунов",
            _=>"Обычная волна"
        };

        private void DrawPause(float w,float h)
        {
            float x=w/2-245,y=h/2-185;
            Panel(new Rect(x,y,490,370),Gold);
            bool finished=state==ScreenState.Defeat || state==ScreenState.Victory;
            string title=state==ScreenState.Victory?"ТЫ ВЫЖИЛ":finished?"ТЫ ПОГИБ":"ПАУЗА";
            GUI.Label(new Rect(x+24,y+23,444,83),title,headline);
            int seconds=(int)elapsed;
            string summary=story!=null
                ? $"{seconds/60:00}:{seconds%60:00} · Устранено {kills} · Радиозаписи {storyLogsFound}/{StoryLogCount}"
                : watch!=null?$"Ночной дозор · {RunRecords.FormatTime(seconds)} · Устранено {kills}"
                : $"Волна {wave}  ·  Устранено {kills}  ·  Рекорд {best}";
            GUI.Label(new Rect(x+27,y+106,438,27),summary,small);
            string accuracy=projectilesFired==0?"—":((float)projectilesHit/projectilesFired).ToString("P0");
            string metrics=$"Точность {accuracy} · Модуль {gearUsed}";
            if(story==null)
            {
                if(watch==null) metrics+="   ·   Контракты · "+contractsWon;
                int record=RunRecords.ArenaBest(CurrentArenaKey());
                if(record>0) metrics+=watch==null && extraction==null?$"   ·   Рекорд волн {record}":
                    "   ·   Рекорд "+RunRecords.FormatTime(record);
            }
            GUI.Label(new Rect(x+27,y+134,438,26),metrics,small);
            GUI.Label(new Rect(x+27,y+169,290,29),generated?
                $"{map.Layout.Name} · {map.Layout.Seed}":map.Layout.Name,small);
            if(generated && GUI.Button(new Rect(x+327,y+169,137,29),"Копировать код",button))
                GUIUtility.systemCopyBuffer=map.Layout.Seed.ToString();
            if(GUI.Button(new Rect(x+26,y+214,438,47),finished?"Сыграть снова":"Продолжить",button))
            {
                if(finished) RetryMatch();
                else
                {
                    suppressShotUntilRelease=true;
                    state=ScreenState.Playing;
                }
            }
            if(GUI.Button(new Rect(x+26,y+292,212,46),"Настройки",button)) OpenSettings();
            if(GUI.Button(new Rect(x+252,y+292,212,46),"Главное меню",button))
                ReturnToTitle();
        }

        private string CurrentArenaKey() => RunRecords.ArenaKey(generated,map.Layout.Preset,
            watch!=null?MatchMode.NightWatch:extraction!=null?MatchMode.Evacuation:MatchMode.Survival,difficulty);

        private void ReturnToTitle()
        {
            SaveBest();
            StartMatch(generated,preset:map.Layout.Preset,backdrop:true);
            state=ScreenState.Title;
            FocusCamera(position-Vector2.right*4,true);
        }
    }
}
