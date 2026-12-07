using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly Color ContractGreen=Models.Tint("94EBAA");
        private FieldContract fieldContract;
        private Transform fieldMarker;
        private Vector2 fieldPoint, secondFieldPoint;

        private bool HasFieldPoint => fieldContract!=null && FieldContract.HasLocation(fieldContract.Kind);

        private void BeginFieldContract()
        {
            if(wave<2 || wave%2!=0 || fieldContract!=null) return;

            int options=wave>=10?8:wave>=8?7:wave>=6?5:3;
            ContractKind kind=(ContractKind)HordeRules.Variant(map.Layout.Seed,wave,options);
            if(FieldContract.HasLocation(kind))
            {
                float clearance=kind switch {
                    ContractKind.Relay or ContractKind.QuietPost=>FieldContract.RelayRadius+.1f,
                    ContractKind.Containment=>FieldContract.ContainmentRadius+.1f,
                    _=>1.35f
                };
                if(!FindContractPoint(position,clearance,out fieldPoint))
                    kind=ContractKind.Sweep;
                else if(kind is ContractKind.Patrol or ContractKind.Courier && !FindContractPoint(fieldPoint,clearance,out secondFieldPoint))
                    kind=ContractKind.Cache;
            }
            fieldContract=new FieldContract(kind);
            if(HasFieldPoint)
            {
                fieldMarker=Models.Node(arenaContents,"Field contract",World(fieldPoint));
                Models.DetailBlock(fieldMarker,"Landing marker",new Vector3(0,.045f,0),
                    1.35f,.10f,1.20f,"53AD84",shadows:false);
                Models.DetailBlock(fieldMarker,"Field equipment",new Vector3(0,.36f,0),.58f,.58f,.52f,"687E7C");
                Models.DetailBlock(fieldMarker,"Signal",new Vector3(0,.69f,0),.49f,.10f,.44f,"94EBAA",shadows:false);
                if(kind is ContractKind.Relay or ContractKind.QuietPost)
                    BuildGroundRing(fieldMarker,FieldContract.RelayRadius,20,"94EBAA","477D69");
                else if(kind==ContractKind.Containment)
                    BuildGroundRing(fieldMarker,FieldContract.ContainmentRadius,24,"BEE488","6C9F61");
            }
            Sound("phone",.3f);
        }

        private bool FindContractPoint(Vector2 origin,float clearance,out Vector2 point)
        {
            int start=HordeRules.Variant(map.Layout.Seed,wave,32);
            for(int i=0;i<64;i++)
            {
                float angle=(start+i*11)*Mathf.PI/16;
                float distance=i<32?17:12;
                point=origin+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*distance;
                if(!map.Blocked(point,clearance) &&
                    (point-phonePosition).sqrMagnitude>36 && point.sqrMagnitude>100)
                    return true;
            }
            point=Vector2.zero;
            return false;
        }

        private void BuildGroundRing(Transform root,float radius,int count,string primary,string secondary)
        {
            for(int i=0;i<count;i++)
            {
                float angle=i*Mathf.PI*2/count;
                Transform mark=Models.Glow(root,"Boundary light",
                    new Vector3(Mathf.Sin(angle)*radius,.065f,Mathf.Cos(angle)*radius),
                    new Vector3(.67f,.048f,.13f),i%2==0?primary:secondary,.32f);
                mark.localRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
            }
        }

        private bool NearFieldCache() =>
            fieldContract!=null && fieldContract.Active && fieldContract.RequiresUse &&
            (position-fieldPoint).sqrMagnitude<=4 && map.FirstCover(position,fieldPoint)>=1;

        private string FieldInteractionHint() => fieldContract.Kind switch {
            ContractKind.Patrol=>"Отметить точку", ContractKind.Courier when fieldContract.Carrying=>"Доставить аккумулятор",
            ContractKind.Courier=>"Поднять аккумулятор", _=>"Забрать полевой груз"
        };

        private bool UseFieldCache()
        {
            if(!NearFieldCache() || !fieldContract.Recover()) return false;
            if(!fieldContract.Complete)
            {
                fieldPoint=secondFieldPoint;
                fieldMarker.position=World(fieldPoint);
                Sound("phone",.3f);
                Announce(fieldContract.Carrying?"Аккумулятор у тебя · донеси его до поста":"Точка отмечена · проверь вторую");
            }
            return true;
        }

        private void UpdateFieldContract(float dt)
        {
            if(fieldContract==null) return;
            fieldContract.Advance(dt,(position-fieldPoint).sqrMagnitude<=FieldContract.RelayRadius*FieldContract.RelayRadius);
            if(fieldContract.Active) return;
            if(fieldContract.Complete)
            {
                int points=fieldContract.Kind switch {
                    ContractKind.Hunt=>560, ContractKind.Patrol=>500, ContractKind.Sweep=>420,
                    ContractKind.Courier=>645, ContractKind.QuietPost=>625,
                    ContractKind.Containment=>590, _=>360
                };
                economy.Credit(points);
                contractsWon++;
                Drop(position,34,18);
                Announce($"Контракт выполнен · +{points} очков");
                Sound("contract",.75f);
            }
            else Announce("Время контракта истекло");
            ClearFieldContract();
        }

        private void ClearFieldContract()
        {
            fieldContract=null;
            if(fieldMarker!=null)
            {
                fieldMarker.gameObject.SetActive(false);
                Destroy(fieldMarker.gameObject);
                fieldMarker=null;
            }
        }

        private string ContractTitle() => fieldContract.Kind switch {
            ContractKind.Cache=>"Полевой контракт · Вернуть груз",
            ContractKind.Relay=>"Полевой контракт · Удержать связь",
            ContractKind.Hunt=>"Полевой контракт · Охота на элиту",
            ContractKind.Patrol=>"Полевой контракт · Обход сектора",
            ContractKind.Containment=>"Полевой контракт · Карантинный круг",
            ContractKind.Courier=>"Полевой контракт · Курьер",
            ContractKind.QuietPost=>"Полевой контракт · Тихий пост",
            _=>"Полевой контракт · Зачистка"
        };

        private void DrawContractHud(float w,float y)
        {
            if(fieldContract==null) return;
            var bounds=new Rect(w/2-177,y,354,60);
            Panel(bounds,ContractGreen);
            GUI.Label(new Rect(bounds.x+11,y+7,332,22),ContractTitle(),small);
            string task=fieldContract.Kind switch {
                ContractKind.Cache=>$"{Vector2.Distance(position,fieldPoint):0} м до груза · {ActionKey(GameAction.Use)}",
                ContractKind.Relay=>$"Зона связи · {fieldContract.Progress:0.0} / {FieldContract.RelaySeconds:0} с",
                ContractKind.Hunt=>$"Элита · {fieldContract.Progress:0} / {FieldContract.EliteKills}",
                ContractKind.Patrol=>$"Точка {fieldContract.Progress+1:0}/{FieldContract.PatrolStops} · {Vector2.Distance(position,fieldPoint):0} м · {ActionKey(GameAction.Use)}",
                ContractKind.Containment=>$"Устранено в круге · {fieldContract.Progress:0} / {FieldContract.ContainmentKills}",
                ContractKind.Courier=>$"{(fieldContract.Carrying?"Доставка":"Груз")} · {Vector2.Distance(position,fieldPoint):0} м · {ActionKey(GameAction.Use)}",
                ContractKind.QuietPost=>$"Без урона · {fieldContract.Progress:0.0} / {FieldContract.QuietSeconds:0} с",
                _=>$"Устранено · {fieldContract.Progress:0} / {FieldContract.SweepKills}"
            };
            GUI.Label(new Rect(bounds.x+11,y+28,332,22),$"{task}   ·   {Mathf.CeilToInt(fieldContract.Remaining)} с",small);
            Meter(new Rect(bounds.x+11,y+51,332,4),fieldContract.Progress/fieldContract.Goal,ContractGreen);
        }

        private void DrawObjectiveMarker(Vector2 target,Color color,float scale,float top=194)
        {
            Vector2 point=Project(target,1.91f,scale);
            float w=Screen.width/scale,h=Screen.height/scale;
            float x=Mathf.Clamp(point.x,36,w-36), y=Mathf.Clamp(point.y,top,h-197);
            Fill(new Rect(x-6,y-6,12,12),color);
            if(point.x!=x || point.y!=y)
                GUI.Label(new Rect(x-27,y+4,70,24),$"{Vector2.Distance(position,target):0} м",small);
        }

        private void DrawContractMap(Rect area,float scale)
        {
            if(HasFieldPoint)
                MarkMap(area,fieldPoint,6*scale,ContractGreen);
        }
    }
}
