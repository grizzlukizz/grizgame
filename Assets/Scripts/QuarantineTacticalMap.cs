using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly Color MapBackground=Models.Tint("2C4251");
        private static readonly Color MapRoad=Models.Tint("506779");
        private static readonly Color MapCover=Models.Tint("68798C");
        private static readonly Color WaypointColor=Models.Tint("A4DDFF");
        private static readonly Color MedicalColor=Models.Tint("A4EDB6");
        private static readonly Color SupplyColor=Models.Tint("E8B7F8");
        private Vector2? waypoint;

        private static Vector2 ToMapScreen(Rect area,Vector2 point)
        {
            float diameter=2*QuarantineMap.Edge;
            return new Vector2(area.center.x+point.x*area.width/diameter,
                area.center.y-point.y*area.height/diameter);
        }

        private static Vector2 FromMapScreen(Rect area,Vector2 point)
        {
            float diameter=2*QuarantineMap.Edge;
            return new Vector2((point.x-area.center.x)*diameter/area.width,
                (area.center.y-point.y)*diameter/area.height);
        }

        private void MarkMap(Rect area,Vector2 point,float size,Color color)
        {
            Vector2 at=ToMapScreen(area,point);
            float x=Mathf.Clamp(at.x-size*.5f,area.xMin,area.xMax-size);
            float y=Mathf.Clamp(at.y-size*.5f,area.yMin,area.yMax-size);
            Fill(new Rect(x,y,size,size),color);
        }

        private void DrawArenaMap(Rect area,bool expanded)
        {
            Fill(area,MapBackground);
            float scale=expanded?1.6f:1;
            float diameter=2*QuarantineMap.Edge;
            float roadX=map.Layout.RoadWidth*area.width/diameter;
            float roadY=map.Layout.RoadWidth*area.height/diameter;
            foreach(float line in map.Layout.Vertical)
            {
                float x=ToMapScreen(area,new Vector2(line,0)).x;
                Fill(new Rect(x-roadX/2,area.y,roadX,area.height),MapRoad);
            }
            foreach(float line in map.Layout.Horizontal)
            {
                float y=ToMapScreen(area,new Vector2(0,line)).y;
                Fill(new Rect(area.x,y-roadY/2,area.width,roadY),MapRoad);
            }
            foreach(Rect cover in map.CoverAreas)
            {
                Vector2 topLeft=ToMapScreen(area,new Vector2(cover.xMin,cover.yMax));
                Fill(new Rect(topLeft.x,topLeft.y,cover.width*area.width/diameter,cover.height*area.height/diameter),MapCover);
            }

            foreach(Station station in stations)
            {
                Color color=station.Kind switch {
                    StationKind.Ammo=>WaypointColor,
                    StationKind.Medkit=>MedicalColor,
                    _=>station.RequiresPower && !economy.Powered?Pale:Gold
                };
                float size=station.Kind==StationKind.Ammo || station.Kind==StationKind.Medkit?5:3;
                MarkMap(area,station.Position,size*scale,color);
            }
            foreach(Supply supply in supplies)
                if(supply.Credits>0 || expanded && supply.CanCollect(MaxReserve-ammo,maxHp-hp))
                    MarkMap(area,supply.Position,4*scale,SupplyColor);

            bool hunt=fieldContract!=null && fieldContract.Kind==ContractKind.Hunt;
            foreach(Enemy enemy in enemies)
            {
                bool elite=HordeRules.IsElite(enemy.Kind);
                MarkMap(area,enemy.Position,(enemy.Kind==EnemyKind.Boss?5:3)*scale,
                    hunt && elite?ContractGreen:elite?BlastWarning:EnemyMarker);
            }

            if(extraction!=null && extraction.Open) MarkMap(area,evacuationPoint,7*scale,Mint);
            DrawPhoneOnMap(area,scale);
            DrawStoryMap(area,scale);
            DrawContractMap(area,scale);

            if(waypoint.HasValue)
            {
                MarkMap(area,waypoint.Value,9*scale,Pale);
                MarkMap(area,waypoint.Value,5*scale,MapBackground);
            }
            MarkMap(area,position,5*scale,Mint);
        }

        private void DrawTacticalMap(float w,float h,float scale)
        {
            Fill(new Rect(0,0,w,h),new Color(.03f,.08f,.14f,.77f));
            float x=w/2-368,y=h/2-309;
            Panel(new Rect(x,y,736,618),Mint);
            GUI.Label(new Rect(x+22,y+13,675,36),"Карта района",text);
            var area=new Rect(x+22,y+57,517,517);

            Event current=Event.current;
            if(current.type==EventType.MouseDown)
            {
                Vector2 pointer=new(Input.mousePosition.x/scale,(Screen.height-Input.mousePosition.y)/scale);
                if(area.Contains(pointer) && (current.button==0 || current.button==1))
                {
                    waypoint=current.button==0?FromMapScreen(area,pointer):(Vector2?)null;
                    current.Use();
                }
            }
            if(current.type==EventType.Repaint) DrawArenaMap(area,true);

            float legendX=x+554;
            MapLegend(legendX,y+67,Mint,"Боец");
            MapLegend(legendX,y+95,EnemyMarker,"Заражённые");
            MapLegend(legendX,y+123,Gold,"Терминалы");
            MapLegend(legendX,y+151,WaypointColor,"Боекомплект");
            MapLegend(legendX,y+179,MedicalColor,"Аптечка");
            MapLegend(legendX,y+207,SupplyColor,"Припасы");
            MapLegend(legendX,y+235,PhoneColor,"Таксофон");
            if(story!=null) MapLegend(legendX,y+263,StoryViolet,"Цель миссии");
            else if(extraction!=null && extraction.Open) MapLegend(legendX,y+263,Mint,"Эвакуация");
            else if(fieldContract!=null) MapLegend(legendX,y+263,ContractGreen,"Контракт");
            MapLegend(legendX,y+291,fieldContract?.Kind==ContractKind.Hunt?ContractGreen:BlastWarning,"Элитные враги");

            GUI.Label(new Rect(legendX,y+336,155,24),"ЛКМ · метка",small);
            GUI.Label(new Rect(legendX,y+363,155,24),"ПКМ · убрать",small);
            if(waypoint.HasValue)
                GUI.Label(new Rect(legendX,y+398,158,26),$"До метки {Vector2.Distance(position,waypoint.Value):0} м",small);
            if(GUI.Button(new Rect(legendX,y+524,161,44),"Назад · M",button))
                CloseTacticalMap();
        }

        private void MapLegend(float x,float y,Color color,string line)
        {
            Fill(new Rect(x,y+9,8,8),color);
            GUI.Label(new Rect(x+12,y,151,25),line,small);
        }

        private void CloseTacticalMap()
        {
            suppressShotUntilRelease=true;
            state=ScreenState.Playing;
        }
    }
}
