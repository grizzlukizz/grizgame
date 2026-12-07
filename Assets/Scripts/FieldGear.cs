using UnityEngine;

namespace Zone04
{
    internal enum GearKind { Pulse, Decoy, Medical }

    internal static class FieldGear
    {
        public static string Name(GearKind kind) => kind switch {
            GearKind.Decoy=>"Приманка", GearKind.Medical=>"Аптечный модуль", _=>"Импульс"
        };

        public static string Description(GearKind kind) => kind switch {
            GearKind.Decoy=>"Ставит маячок в направлении курсора. На 6 секунд отвлекает ходоков, бегунов и часть других заражённых.",
            GearKind.Medical=>"Восстанавливает до 35 здоровья. При полном здоровье заряд сохраняется.",
            _=>"Бьёт по заражённым в радиусе 4,8 м и замедляет их. Укрытия останавливают импульс."
        };

        public static float Cooldown(GearKind kind) => kind switch {
            GearKind.Decoy=>19, GearKind.Medical=>32, _=>24
        };

        public static bool CanLure(EnemyKind kind) => kind is EnemyKind.Walker or EnemyKind.Runner or
            EnemyKind.Crawler or EnemyKind.Armored or EnemyKind.Regenerator or EnemyKind.Berserker;
    }

    public sealed partial class Quarantine
    {
        private static readonly Color GearBlue=Models.Tint("9ADDF6");
        private const float PulseRadius=4.8f;
        private const float DecoyRadius=9.0f;
        private GearKind selectedGear;
        private float gearReady,decoyUntil,nextDecoyCall;
        private int gearUsed;
        private Vector2 decoyPoint;
        private Transform decoyModel,timeBar;

        private void LoadGear() => selectedGear=(GearKind)Mathf.Clamp(PlayerPrefs.GetInt("Zone04.FieldGear",0),0,2);

        private void ClearGear()
        {
            gearReady=decoyUntil=nextDecoyCall=0;
            gearUsed=0;
            decoyModel=timeBar=null;
        }

        private void UseGear()
        {
            if(elapsed<gearReady) return;
            switch(selectedGear)
            {
                case GearKind.Decoy:
                    if(!PlaceDecoy()) return;
                    break;
                case GearKind.Medical:
                    if(hp>=maxHp) { Announce("Здоровье уже полное"); return; }
                    int before=Mathf.CeilToInt(hp);
                    hp=Mathf.Min(maxHp,hp+35);
                    Announce($"Аптечный модуль · +{Mathf.CeilToInt(hp)-before} здоровья");
                    ShowBurst(position,1.35f,"9DE5BC");
                    Sound("gear_med",.69f);
                    break;
                default:
                    ActivatePulse();
                    break;
            }
            gearUsed++;
            gearReady=elapsed+FieldGear.Cooldown(selectedGear);
        }

        private void ActivatePulse()
        {
            for(int i=enemies.Count-1;i>=0;i--)
            {
                Enemy enemy=enemies[i];
                float d=(enemy.Position-position).sqrMagnitude;
                if(d>PulseRadius*PulseRadius || map.FirstCover(position,enemy.Position)<1) continue;
                float scale=Mathf.Lerp(1,.48f,Mathf.Sqrt(d)/PulseRadius);
                enemy.SlowUntil=Mathf.Max(enemy.SlowUntil,elapsed+(HordeRules.IsBoss(enemy.Kind)?.7f:2.7f));
                ApplyBulletHit(enemy,39*scale,enemy.Armor>0);
            }
            ShowBurst(position,PulseRadius,"9ADDF6");
            Sound("gear_pulse",.82f);
        }

        private bool PlaceDecoy()
        {
            Vector2 ahead=aim*7.5f;
            float limit=map.FirstCover(position,position+ahead,.33f);
            Vector2 point=position+ahead*Mathf.Max(0,limit-.025f);
            if((point-position).sqrMagnitude<1 || map.Blocked(point,.33f))
            {
                Announce("Для приманки нужен свободный участок");
                return false;
            }
            if(decoyModel==null)
            {
                decoyModel=Models.Node(arenaContents,"Decoy beacon",Vector3.zero);
                Models.Detail(decoyModel,"Battery case","cowl",new Vector3(0,.14f,0),new Vector3(.65f,.26f,.58f),"465C64");
                Models.DetailBlock(decoyModel,"Aerial",new Vector3(.23f,.39f,0),.048f,.55f,.054f,"829E9F");
                timeBar=Models.Glow(decoyModel,"Battery indicator",new Vector3(0,.36f,0),new Vector3(.48f,.10f,.13f),"FFD48A",.65f);
            }
            decoyPoint=point;
            decoyModel.position=World(point);
            decoyModel.gameObject.SetActive(true);
            decoyUntil=elapsed+6;
            nextDecoyCall=elapsed;
            ShowBurst(point,1.65f,"FFD48A");
            return true;
        }

        private void UpdateGear()
        {
            if(decoyModel==null || !decoyModel.gameObject.activeSelf) return;
            if(elapsed>=decoyUntil)
            {
                decoyModel.gameObject.SetActive(false);
                return;
            }
            timeBar.localScale=new Vector3(Mathf.Max(.08f,(decoyUntil-elapsed)/6),1,1);
            if(elapsed>=nextDecoyCall)
            {
                nextDecoyCall=elapsed+1.35f;
                SoundAt("gear_decoy",decoyPoint,.72f);
            }
        }

        private bool FollowDecoy(Enemy enemy,float playerDistance,float dt,float moveSpeed)
        {
            if(elapsed>=decoyUntil || playerDistance<1.30f || !FieldGear.CanLure(enemy.Kind)) return false;
            Vector2 toward=decoyPoint-enemy.Position;
            if(toward.sqrMagnitude>DecoyRadius*DecoyRadius || map.FirstCover(enemy.Position,decoyPoint,enemy.Radius)<1) return false;
            float gap=toward.magnitude;
            if(gap>.01f) enemy.Direction=toward/gap;
            if(gap>.88f)
                enemy.Position=map.Move(enemy.Position,enemy.Direction*Mathf.Min(dt*moveSpeed,gap-.88f),enemy.Radius);
            else if(enemy.Cooldown<=0)
            {
                enemy.Cooldown=.74f;
                enemy.Swing=.82f;
            }
            return true;
        }

        private void DrawGearChoice(float w,float h)
        {
            float x=w/2-316,y=h/2-231;
            Panel(new Rect(x,y,632,462),GearBlue);
            GUI.Label(new Rect(x+24,y+18,590,77),"Снаряжение",headline);
            for(int i=0;i<3;i++)
            {
                var item=(GearKind)i;
                float row=y+104+i*94;
                Color previous=GUI.color;
                if(item==selectedGear) GUI.color=GearBlue;
                if(GUI.Button(new Rect(x+24,row,584,38),$"{FieldGear.Name(item)} · {FieldGear.Cooldown(item):0} с",button))
                {
                    selectedGear=item;
                    PlayerPrefs.SetInt("Zone04.FieldGear",i);
                    PlayerPrefs.Save();
                }
                GUI.color=previous;
                GUI.Label(new Rect(x+30,row+42,574,44),FieldGear.Description(item),storyRadio);
            }
            if(GUI.Button(new Rect(x+24,y+412,584,35),"Главное меню · Esc",button)) state=ScreenState.Title;
        }

        private void DrawGearMeter(float x,float y)
        {
            float remaining=Mathf.Max(0,gearReady-elapsed);
            string availability=remaining>0?$"{remaining:0.0} с":ActionKey(GameAction.Equipment);
            GUI.Label(new Rect(x,y,242,22),$"{FieldGear.Name(selectedGear)} · {availability}",small);
            Meter(new Rect(x,y+21,244,3),1-remaining/FieldGear.Cooldown(selectedGear),GearBlue);
        }
    }
}
