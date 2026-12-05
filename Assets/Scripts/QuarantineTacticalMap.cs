using System;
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
        private const int MapPixels=512;
        private Vector2? waypoint;
        private Texture2D mapBackground;
        private bool showJournal;

        private void ClearMapBackground()
        {
            if(mapBackground==null) return;
            Destroy(mapBackground);
            mapBackground=null;
        }

        private Texture2D MapBackgroundTexture()
        {
            if(mapBackground!=null) return mapBackground;
            var pixels=new Color32[MapPixels*MapPixels];
            Array.Fill(pixels,(Color32)MapBackground);
            float edge=QuarantineMap.Edge,span=edge*2,road=map.Layout.RoadWidth;
            foreach(float lane in map.Layout.Vertical)
                PaintMapRect(pixels,new Rect(lane-road/2,-edge,road,span),MapRoad);
            foreach(float lane in map.Layout.Horizontal)
                PaintMapRect(pixels,new Rect(-edge,lane-road/2,span,road),MapRoad);
            foreach(Rect cover in map.CoverAreas)
                PaintMapRect(pixels,cover,MapCover);
            mapBackground=new Texture2D(MapPixels,MapPixels,TextureFormat.RGBA32,false) {
                name="Tactical map",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            mapBackground.SetPixels32(pixels);
            mapBackground.Apply(false,true);
            return mapBackground;
        }

        private static void PaintMapRect(Color32[] pixels,Rect rect,Color32 color)
        {
            const float edge=QuarantineMap.Edge, scale=MapPixels/(edge*2);
            int x=Mathf.Clamp(Mathf.FloorToInt((rect.xMin+edge)*scale),0,MapPixels);
            int y=Mathf.Clamp(Mathf.FloorToInt((rect.yMin+edge)*scale),0,MapPixels);
            int right=Mathf.Clamp(Mathf.CeilToInt((rect.xMax+edge)*scale),0,MapPixels);
            int top=Mathf.Clamp(Mathf.CeilToInt((rect.yMax+edge)*scale),0,MapPixels);
            for(int row=y;row<top;row++)
                Array.Fill(pixels,color,row*MapPixels+x,right-x);
        }

        private void OnDestroy()
        {
            ClearMapBackground();
            if(weatherMaterial!=null) Destroy(weatherMaterial);
            Shader.SetGlobalFloat(WetnessId,0);
            Shader.SetGlobalVector(FogRangeId,Vector4.zero);
        }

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
            GUI.DrawTexture(area,MapBackgroundTexture());
            float scale=expanded?1.6f:1;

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
                MarkMap(area,enemy.Position,(HordeRules.IsBoss(enemy.Kind)?5:3)*scale,
                    hunt && elite?ContractGreen:elite?BlastWarning:EnemyMarker);
            }

            if(extraction!=null && extraction.Open) MarkMap(area,evacuationPoint,7*scale,Mint);
            DrawPhoneOnMap(area,scale);
            DrawStoryMap(area,scale);
            DrawWatchMap(area,scale);
            DrawContractMap(area,scale);

            if(elapsed<decoyUntil) MarkMap(area,decoyPoint,6*scale,Gold);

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

            if(story!=null && showJournal)
            {
                DrawStoryJournal(area);
                if(GUI.Button(new Rect(x+554,y+478,161,39),"Карта района",button)) showJournal=false;
                if(GUI.Button(new Rect(x+554,y+524,161,44),"Назад · "+ActionKey(GameAction.Map),button)) CloseTacticalMap();
                return;
            }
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
            else if(watch!=null) MapLegend(legendX,y+263,WatchColor,"Цель дозора");
            else if(extraction!=null && extraction.Open) MapLegend(legendX,y+263,Mint,"Эвакуация");
            else if(fieldContract!=null) MapLegend(legendX,y+263,ContractGreen,"Контракт");
            MapLegend(legendX,y+291,fieldContract?.Kind==ContractKind.Hunt?ContractGreen:BlastWarning,"Элитные враги");

            GUI.Label(new Rect(legendX,y+336,155,24),"ЛКМ · метка",small);
            GUI.Label(new Rect(legendX,y+363,155,24),"ПКМ · убрать",small);
            if(waypoint.HasValue)
                GUI.Label(new Rect(legendX,y+398,158,26),$"До метки {Vector2.Distance(position,waypoint.Value):0} м",small);
            if(story!=null && GUI.Button(new Rect(legendX,y+478,161,39),"Радиожурнал",button)) showJournal=true;
            if(GUI.Button(new Rect(legendX,y+524,161,44),"Назад · "+ActionKey(GameAction.Map),button))
                CloseTacticalMap();
        }

        private void DrawStoryJournal(Rect area)
        {
            Fill(area,MapBackground);
            GUI.Label(new Rect(area.x+14,area.y+8,488,28),$"Радиожурнал · {storyLogsFound}/{StoryLogCount}",text);
            GUI.Label(new Rect(area.x+14,area.y+43,488,24),story.Current.Task,small);
            GUI.Label(new Rect(area.x+14,area.y+70,488,49),story.Current.Radio,storyRadio);
            if(storyLogsFound==0)
                GUI.Label(new Rect(area.x+14,area.y+124,488,32),"Найденные радиозаписи появятся здесь.",small);
            float y=area.y+125;
            for(int i=0;i<StoryLogCount;i++)
            {
                if(storyLogModels[i]!=null) continue;
                Fill(new Rect(area.x+12,y,492,1),StoryViolet);
                GUI.Label(new Rect(area.x+14,y+9,488,55),story.Info.Logs[i].Message,storyRadio);
                y+=69;
            }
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
