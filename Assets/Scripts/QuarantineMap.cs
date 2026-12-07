using System.Collections.Generic;
using UnityEngine;

namespace Zone04
{
    internal sealed class QuarantineMap
    {
        public const float Edge = 46;
        public readonly Transform Root;
        public readonly ArenaLayout Layout;
        private readonly ObstacleIndex obstacles = new();
        private readonly List<Rect> phoneWalls = new();
        private static readonly Vector2[] AttackOffsets={
            new(1,0),new(.924f,.383f),new(.707f,.707f),new(.383f,.924f),
            new(0,1),new(-.383f,.924f),new(-.707f,.707f),new(-.924f,.383f),
            new(-1,0),new(-.924f,-.383f),new(-.707f,-.707f),new(-.383f,-.924f),
            new(0,-1),new(.383f,-.924f),new(.707f,-.707f),new(.924f,-.383f)
        };
        private QuarantineNavigation regularRoutes, heavyRoutes;
        internal IReadOnlyList<Rect> CoverAreas => obstacles.Areas;

        public QuarantineMap(Transform parent,bool generated,int seed,int chapter=-1,ArenaPreset preset=ArenaPreset.Classic)
        {
            Root = Models.Node(parent, "Arena", Vector3.zero);
            Layout=new ArenaLayout(generated,seed,chapter,preset);
            var palette=ArenaLayout.Palettes[Layout.Palette];
            float width=Layout.RoadWidth;
            Models.DetailBlock(Root,"Terrain",new Vector3(0,-.18f,0),92,.35f,92,palette.Ground,shadows:false);
            foreach(float lane in Layout.Vertical)
            {
                Models.DetailBlock(Root,"Road",new Vector3(lane,-.018f,0),width,.04f,92,palette.Road,shadows:false);
                for(int i=-10;i<=10;i++)
                    if(i!=0) Models.DetailBlock(Root,"Lane mark",new Vector3(lane,.016f,i*4),
                        .105f,.025f,1.8f,palette.Stripe,shadows:false);
            }
            foreach(float lane in Layout.Horizontal)
            {
                Models.DetailBlock(Root,"Road",new Vector3(0,-.012f,lane),92,.04f,width,palette.Road,shadows:false);
                for(int i=-10;i<=10;i++)
                    if(i!=0) Models.DetailBlock(Root,"Lane mark",new Vector3(i*4,.016f,lane),
                        1.8f,.025f,.105f,palette.Stripe,shadows:false);
            }
            foreach(float x in Layout.Vertical)
            foreach(float z in Layout.Horizontal)
                Models.DetailBlock(Root,"Intersection",new Vector3(x,.026f,z),
                    width+.25f,.035f,width+.25f,palette.Plaza,shadows:false);
            Models.DetailBlock(Root,"Terminal courtyard",new Vector3(0,.015f,0),
                18,.035f,18,palette.Plaza,shadows:false);
            for (int i = 0; i < 4; i++)
            {
                var border = Models.Node(Root,"Perimeter",Vector3.zero);
                border.rotation = Quaternion.Euler(0,90*i,0);
                Models.DetailBlock(border,"Warning stripe",new Vector3(0,.035f,45.9f),92,.05f,.28f,"E6BD65");
                for (int x = -42; x <= 42; x += 7)
                    Models.DetailBlock(border,"Marker",new Vector3(x,.34f,45.8f),.22f,.68f,.22f,"B5AA82");
            }

            if(Layout.IsFreight) BuildFreightTracks();
            if(Layout.Preset==ArenaPreset.Dam) DistrictModels.BuildDam(Root);
            if(Layout.Preset==ArenaPreset.Substation) DistrictModels.BuildSubstation(Root);
            foreach(ArenaLayout.Cover cover in Layout.Covers)
                AddCover(cover);
            DistrictModels.BuildJunctions(Root,this);
        }

        private void BuildFreightTracks()
        {
            for(int track=-1;track<=1;track+=2)
            {
                float center=track*24;
                Models.DetailBlock(Root,"Track bed",new Vector3(center,.04f,0),2.70f,.04f,89,"6C6667",shadows:false);
                for(int rail=-1;rail<=1;rail+=2)
                    Models.DetailBlock(Root,"Rail",new Vector3(center+rail*.71f,.096f,0),.09f,.046f,89,"B4BCC0",shadows:false);
                for(int z=-42;z<=42;z+=3)
                    Models.DetailBlock(Root,"Sleeper",new Vector3(center,.071f,z),2.24f,.033f,.21f,"534945",shadows:false);
            }
        }

        private void AddCover(ArenaLayout.Cover cover)
        {
            float x=cover.X,z=cover.Z;
            int kind=cover.Kind;
            bool rotated=cover.Turn;
            var definition=ArenaLayout.CoverModels[kind];
            float width=definition.Width,depth=definition.Depth,height=definition.Height;
            var root=Models.Node(Root,definition.Name,new Vector3(x,0,z));
            root.localRotation=Quaternion.Euler(0,rotated?90:0,0);
            var area=new Rect(x-(rotated?depth:width)/2,z-(rotated?width:depth)/2,
                rotated?depth:width,rotated?width:depth);
            obstacles.Add(area);
            if(height>=1.9f && (kind<ArenaLayout.OriginalCoverCount || kind==23 || kind==25 || kind==27 || kind==28 || kind==29)) phoneWalls.Add(area);
            Models.DetailBlock(root,"Main body",new Vector3(0,height/2,0),width,height,depth,definition.Color);
            Models.DetailBlock(root,"Lower trim",new Vector3(0,.16f,0),width+.035f,.17f,depth+.045f,"526671",shadows:false);
            DistrictModels.AddCoverFinish(root,kind,width,depth,height);
            if(kind>=28) DistrictModels.DetailSubstationCover(root,kind,width,depth,height);
            else if(kind>=24) DistrictModels.DetailDamCover(root,kind,width,depth,height);
            else if(kind>=ArenaLayout.OriginalCoverCount) DetailLandmark(root,kind,width,depth,height);
            else if(kind>=6) DetailCover(root,kind,width,depth,height);
            if (kind==0 || kind==2)
            {
                for (float strip = -width/2+.4f; strip < width/2; strip += .48f)
                    Models.DetailBlock(root,"Rib",new Vector3(strip,height*.56f,0),.07f,height*.82f,depth+.018f,"B5C4A9");
            }
            if (kind == 1)
            {
                Models.DetailBlock(root,"Roof",new Vector3(0,height+.018f,0),width*.93f,.08f,depth*.95f,"E6C786");
                for (int side=-1; side<=1; side+=2)
                {
                    for (int i=-2; i<=2; i++)
                        Models.DetailBlock(root,"Window",new Vector3(i*.93f,1.46f,side*depth/2),.75f,.54f,.04f,"466879");
                    for (int i=-1; i<=1; i+=2)
                        Models.Wheel(root,new Vector3(i*1.75f,.41f,side*depth*.50f),.65f,.20f);
                }
            }
            if (kind==4 || kind==5)
            {
                Models.DetailBlock(root,"Roof",new Vector3(0,height,0),width+.16f,.15f,depth+.18f,
                    kind==4?"8996B0":"E3A376");
                Models.DetailBlock(root,"Window band",new Vector3(0,height*.65f,depth/2),width*.71f,.38f,.055f,"36596E");
                for(int j=-1;j<=1;j+=2)
                    Models.DetailBlock(root,"Roof vent",new Vector3(j*.63f,height+.19f,-.21f),.43f,.27f,.57f,"546A78");
                if(kind==5)
                    for(int j=-3;j<=3;j++)
                        Models.DetailBlock(root,"Awning",new Vector3(j*.4f,height*.81f,depth/2+.26f),
                            .39f,.13f,.56f,j%2==0?"F1D2A1":"A95758");
            }
            if (kind == 3)
                for (int i=-2;i<=2;i++)
                    Models.Detail(root,"Bush","bush",new Vector3(i*.79f,1.02f,0),
                        new Vector3(.98f,.95f,1.42f),i%2==0?"83A957":"68904C");
        }

        private static void DetailCover(Transform root,int kind,float width,float depth,float height)
        {
            if(kind==6)
            {
                Models.DetailBlock(root,"Cab glass",new Vector3(width/2-.65f,1.55f,0),1.04f,.50f,depth+.025f,"567687");
                Models.DetailBlock(root,"Cargo panel",new Vector3(-.65f,1.31f,0),2.45f,1.28f,depth+.04f,"A69AA1");
                for(int side=-1;side<=1;side+=2)
                for(int x=-1;x<=1;x+=2)
                    Models.Wheel(root,new Vector3(x*1.65f,.45f,side*depth*.502f),.72f,.21f);
            }
            else if(kind==7)
            {
                for(int j=-3;j<=3;j++)
                    Models.DetailBlock(root,"Cooling fin",new Vector3(j*.31f,height*.60f,0),.12f,.65f,depth+.05f,"575C54");
                Models.DetailBlock(root,"Hazard stripe",new Vector3(0,height+.02f,0),width*.83f,.06f,.30f,"E7BB65");
            }
            else if(kind==8)
            {
                Models.DetailBlock(root,"Water",new Vector3(0,height,.0f),width*.77f,.045f,depth*.79f,"83CCCA");
                Models.Detail(root,"Plinth","barrel",new Vector3(0,1.12f,0),
                    new Vector3(.7f,1,.7f),"819EA5");
                Models.Detail(root,"Bowl","helmet",new Vector3(0,1.56f,0),
                    new Vector3(1.2f,.34f,1.2f),"ADC2C1");
            }
            else
            {
                Models.DetailBlock(root,"Canopy",new Vector3(0,height+.07f,0),width+.12f,.14f,depth+.12f,"8DB1A9");
                Models.DetailBlock(root,"Side window",new Vector3(0,1.45f,depth*.5f),width*.75f,.55f,.07f,"385B6C");
                Models.DetailBlock(root,"Front stripe",new Vector3(0,1.91f,depth*.5f+.015f),width*.90f,.20f,.06f,"D6BF83");
            }
        }

        private static void DetailLandmark(Transform root,int kind,float width,float depth,float height)
        {
            switch(kind)
            {
                case 10:
                    Models.DetailBlock(root,"Roof trim",new Vector3(0,height,0),width,.16f,depth*.98f,"BBA9AF");
                    for(int side=-1;side<=1;side+=2)
                    for(int window=-2;window<=2;window++)
                        Models.DetailBlock(root,"Tram window",new Vector3(window*1.02f,1.66f,side*depth*.5f),
                            .82f,.52f,.045f,"375868");
                    for(int side=-1;side<=1;side+=2)
                    for(int axle=-1;axle<=1;axle+=2)
                        Models.Wheel(root,new Vector3(axle*width*.32f,.40f,side*depth*.49f),.60f,.20f);
                    Models.DetailBlock(root,"Destination panel",new Vector3(width*.5f,1.96f,.03f),.07f,.22f,1.22f,"F2C897");
                    break;
                case 11:
                    Models.DetailBlock(root,"Workshop awning",new Vector3(0,height+.02f,.23f),width+.12f,.17f,depth+.47f,"798B9A");
                    Models.DetailBlock(root,"Rolled door",new Vector3(0,1.05f,depth*.5f),2.08f,1.64f,.085f,"374D5A");
                    for(int i=0;i<5;i++)
                        Models.DetailBlock(root,"Door rib",new Vector3(0,.41f+i*.29f,depth*.5f+.056f),
                            2.08f,.071f,.045f,"536D73");
                    break;
                case 12:
                    Models.DetailBlock(root,"Radio pole",new Vector3(-1.05f,height+.56f,-.59f),.075f,1.24f,.075f,"A0B3B7");
                    Models.DetailBlock(root,"Antenna",new Vector3(-1.05f,height+1.1f,-.59f),1.1f,.07f,.08f,"8BB5AF");
                    Models.DetailBlock(root,"Observation window",new Vector3(.27f,1.35f,depth*.5f),2.04f,.39f,.08f,"354B61");
                    for(int i=-2;i<=2;i++)
                        Models.DetailBlock(root,"Warning paint",new Vector3(.48f*i,.48f,depth*.5f),.23f,.23f,.08f,
                            i%2==0?"EDC788":"414A58");
                    break;
                case 13:
                    for(int side=-1;side<=1;side+=2)
                    {
                        Models.DetailBlock(root,"Lift rail",new Vector3(width*.44f,1.2f,side*.47f),.15f,2.19f,.12f,"454D53");
                        Models.DetailBlock(root,"Fork",new Vector3(width*.44f,.25f,side*.47f),.37f,.13f,.17f,"3B4856");
                        Models.Wheel(root,new Vector3(-.58f,.37f,side*depth*.505f),.66f,.22f);
                    }
                    Models.DetailBlock(root,"Cab visor",new Vector3(-.33f,height+.05f,0),1.19f,.14f,1.18f,"455866");
                    break;
                case 14:
                    Models.DetailBlock(root,"Barrier top",new Vector3(0,height,0),width,.14f,.56f,"C4C6BF");
                    for(int i=-3;i<=3;i++)
                        Models.DetailBlock(root,"Reflective strip",new Vector3(i*.56f,.72f,depth*.5f),
                            .33f,.14f,.036f,i%2==0?"E9C77B":"5F6871");
                    break;
                case 15:
                    for(int i=-1;i<=1;i++)
                    {
                        Transform pipe=Models.Part(root,"Stacked pipe","barrel",new Vector3(0,1.17f,i*.71f),
                            new Vector3(.68f,width*.92f,.68f),"748B92");
                        pipe.localRotation=Quaternion.Euler(0,0,90);
                        Models.DetailBlock(root,"Pipe cap",new Vector3(width*.50f,1.17f,i*.71f),.08f,.43f,.43f,"3A555E");
                    }
                    break;
                case 16:
                    Models.DetailBlock(root,"Shelter roof",new Vector3(0,height+.04f,0),width+.18f,.15f,depth+.18f,"88A7AF");
                    Models.DetailBlock(root,"Route board",new Vector3(.92f,1.45f,depth*.5f),.68f,.72f,.07f,"DAC88D");
                    Models.DetailBlock(root,"Glass panel",new Vector3(-.53f,1.42f,depth*.5f),1.58f,.83f,.055f,"45656E");
                    break;
                case 17:
                    Transform tank=Models.Part(root,"Water cylinder","barrel",new Vector3(0,1.12f,0),
                        new Vector3(1.36f,width*.96f,1.53f),"86A8B5");
                    tank.localRotation=Quaternion.Euler(0,0,90);
                    Models.DetailBlock(root,"Pipe elbow",new Vector3(width*.47f,1.3f,-.45f),.27f,.75f,.22f,"536975");
                    Models.DetailBlock(root,"Water sign",new Vector3(0,.73f,depth*.5f),.67f,.29f,.06f,"B9DFE7");
                    break;
                case 18:
                    Models.DetailBlock(root,"Office roof",new Vector3(0,height+.04f,0),width+.14f,.16f,depth+.13f,"AA9297");
                    Models.DetailBlock(root,"Office door",new Vector3(-1.21f,.95f,depth*.5f),.85f,1.72f,.05f,"594F61");
                    for(int i=0;i<2;i++)
                        Models.DetailBlock(root,"Office window",new Vector3(.23f+i*1.11f,1.54f,depth*.5f),.81f,.57f,.05f,"4D6475");
                    break;
                case 19:
                    Models.DetailBlock(root,"Roof equipment",new Vector3(.52f,height+.13f,0),1.24f,.34f,1.06f,"667275");
                    Models.DetailBlock(root,"Radio mast",new Vector3(-.90f,height+.73f,-.36f),.09f,1.55f,.09f,"BCC5B2");
                    Models.DetailBlock(root,"Radio crossbar",new Vector3(-.90f,height+1.33f,-.36f),1.12f,.07f,.09f,"9BB49F");
                    Models.DetailBlock(root,"Status panel",new Vector3(.71f,1.45f,depth*.5f),.69f,.18f,.05f,"C0DE99");
                    break;
                case 20:
                    Models.DetailBlock(root,"Wagon roof",new Vector3(0,height+.06f,0),width+.12f,.18f,depth+.13f,"AD9595");
                    Models.DetailBlock(root,"Sliding door",new Vector3(0,1.32f,depth*.50f),1.87f,1.88f,.11f,"725660");
                    Models.DetailBlock(root,"Door track",new Vector3(0,2.20f,depth*.53f),2.75f,.088f,.10f,"B7A7A4");
                    for(int i=-2;i<=2;i++)
                        Models.DetailBlock(root,"Frame rib",new Vector3(i*1.35f,1.34f,0),.088f,1.63f,depth+.12f,"AA7D80");
                    for(int side=-1;side<=1;side+=2)
                    for(int end=-1;end<=1;end+=2)
                        Models.Wheel(root,new Vector3(end*2.35f,.34f,side*depth*.49f),.67f,.23f);
                    break;
                case 21:
                    Models.DetailBlock(root,"Grated platform",new Vector3(0,height+.048f,0),width,.14f,depth,"81999A");
                    Models.DetailBlock(root,"Loading rail",new Vector3(0,height+.49f,-depth*.47f),width,.09f,.09f,"CAD2B6");
                    for(int i=-2;i<=2;i++)
                    {
                        Models.DetailBlock(root,"Upright",new Vector3(i*.99f,height+.28f,-depth*.47f),.086f,.49f,.11f,"C6AB73");
                        Models.DetailBlock(root,"Dock reflector",new Vector3(i*.88f,.90f,depth*.50f),.27f,.10f,.06f,"F9B665");
                    }
                    break;
                case 22:
                    for(int side=-1;side<=1;side+=2)
                    {
                        Transform drum=Models.Node(root,"Cable drum",new Vector3(side*1.07f,.88f,0));
                        Transform cable=Models.Part(drum,"Cable roll","barrel",Vector3.zero,new Vector3(1.33f,2.21f,1.33f),"414B58");
                        cable.localRotation=Quaternion.Euler(90,0,0);
                        for(int cap=-1;cap<=1;cap+=2)
                        {
                            Transform flange=Models.Part(drum,"Wooden flange","barrel",new Vector3(0,0,cap*1.07f),
                                new Vector3(1.70f,.19f,1.70f),"B7986E");
                            flange.localRotation=Quaternion.Euler(90,0,0);
                        }
                    }
                    break;
                case 23:
                    Models.Detail(root,"Control canopy","cowl",new Vector3(0,height+.13f,0),new Vector3(width+.25f,.31f,depth+.24f),"96BBAD");
                    Models.DetailBlock(root,"Glass fascia",new Vector3(.25f,1.70f,depth*.50f),2.47f,.56f,.09f,"324E67");
                    Models.DetailBlock(root,"Weigh display",new Vector3(1.19f,1.06f,depth*.50f),.67f,.28f,.083f,"87DFC2");
                    Models.DetailBlock(root,"Door",new Vector3(-1.25f,1.03f,depth*.50f),.87f,1.65f,.06f,"305267");
                    break;
            }
        }

        public (Vector2 Position,Vector2 Outward) MountPhone()
        {
            var candidates=new List<(Vector2,Vector2)>();
            foreach(Rect wall in phoneWalls)
            {
                Vector2 middle=wall.center;
                foreach(float howFar in new[]{-.22f,0f,.22f})
                {
                    CheckSide(new Vector2(wall.xMin,middle.y+wall.height*howFar),Vector2.left);
                    CheckSide(new Vector2(wall.xMax,middle.y+wall.height*howFar),Vector2.right);
                    CheckSide(new Vector2(middle.x+wall.width*howFar,wall.yMin),Vector2.down);
                    CheckSide(new Vector2(middle.x+wall.width*howFar,wall.yMax),Vector2.up);
                }
            }

            (Vector2 Position,Vector2 Outward) chosen;
            if(candidates.Count>0)
                chosen=candidates[new System.Random(Layout.Seed ^ 0x327F1).Next(candidates.Count)];
            else
            {
                // There is always free ground along the east perimeter outside the cover grid.
                var wall=new Rect(44.55f,-1.5f,.55f,3);
                obstacles.Add(wall);
                Models.DetailBlock(Root,"Phone mounting wall",new Vector3(wall.center.x,1.08f,0),
                    wall.width,2.16f,wall.height,"79838F");
                chosen=(new Vector2(wall.xMin-.22f,0),Vector2.left);
            }

            Vector2 p=chosen.Position;
            bool sideways=Mathf.Abs(chosen.Outward.x)>.5f;
            float w=sideways?.29f:.72f, d=sideways?.72f:.29f;
            obstacles.Add(new Rect(p.x-w/2,p.y-d/2,w,d));
            regularRoutes=heavyRoutes=null;
            return chosen;

            void CheckSide(Vector2 onWall,Vector2 outward)
            {
                Vector2 p=onWall+outward*.22f;
                Vector2 front=p+outward*.72f, approach=p+outward*1.35f;
                if(Blocked(p,.18f) || Blocked(front,.68f) || Blocked(approach,.60f)
                    || FirstCover(front,approach,.60f)<1) return;
                candidates.Add((p,outward));
            }
        }

        public void RegisterTerminal(Vector2 center,float halfExtent=.62f)
        {
            obstacles.Add(new Rect(center.x-halfExtent,center.y-halfExtent,2*halfExtent,2*halfExtent));
            regularRoutes=null;
            heavyRoutes=null;
        }

        public bool TryFindExpansionRack(int slot,int count,float phase,out Vector2 at)
        {
            double heading=phase+System.Math.PI*2*(slot+.35)/count;
            for(int ring=0;ring<5;ring++)
            for(int step=0;step<13;step++)
            {
                int offset=(step+1)/2*(step%2==0?1:-1);
                double angle=heading+offset*.14;
                float distance=14+ring*3.2f;
                at=new Vector2((float)System.Math.Sin(angle)*distance,(float)System.Math.Cos(angle)*distance);
                if(ExpansionRackClear(at,2.55f)) return true;
            }

            // Use an open perimeter site if the blocks near the courtyard are full.
            for(int edge=0;edge<4;edge++)
            for(int step=-6;step<=6;step++)
            {
                float along=step*6;
                float limit=edge%2==0?42:-42;
                at=edge<2?new Vector2(limit,along):new Vector2(along,limit);
                if(ExpansionRackClear(at,1.65f)) return true;
            }
            at=Vector2.zero;
            return false;
        }

        private bool ExpansionRackClear(Vector2 at,float clearance)
        {
            if(Blocked(at,clearance)) return false;
            foreach(var cache in Layout.Caches)
            {
                Vector2 p=new(cache.X,cache.Z);
                if((at-p).sqrMagnitude<4) return false;
            }
            return true;
        }

        public bool Blocked(Vector2 point, float margin)
        {
            if (Mathf.Abs(point.x)>Edge-margin || Mathf.Abs(point.y)>Edge-margin) return true;
            return obstacles.Contains(point,margin);
        }

        public Vector2 Move(Vector2 start, Vector2 delta, float radius)
        {
            Vector2 target = new(Mathf.Clamp(start.x+delta.x,-Edge+radius,Edge-radius),
                                 Mathf.Clamp(start.y+delta.y,-Edge+radius,Edge-radius));
            if((target-start).sqrMagnitude==0 || FirstCover(start,target,radius)>=1) return target;
            Vector2 cursor = start;
            Vector2 xOnly = new(target.x,start.y);
            float hit = FirstCover(cursor,xOnly,radius);
            cursor.x = Mathf.Lerp(cursor.x,xOnly.x,hit<1 ? Mathf.Max(0,hit-.001f) : 1);
            Vector2 yOnly = new(cursor.x,target.y);
            hit = FirstCover(cursor,yOnly,radius);
            cursor.y = Mathf.Lerp(cursor.y,yOnly.y,hit<1 ? Mathf.Max(0,hit-.001f) : 1);
            return cursor;
        }

        public Vector2 Guide(Vector2 start,Vector2 target,float radius,float attackDistance,bool? clear=null)
        {
            float first=FirstCover(start,target,radius);
            if (first>=1) return target;

            Vector2 delta=target-start;
            float gap=delta.magnitude;
            if(gap>0 && (clear ?? FirstCover(start,target)>=1))
            {
                float approach=Mathf.Max(0,1-attackDistance/gap);
                if (approach<first) return start+delta*approach;
            }
            if(gap<5 && TryAttackPosition(start,target,radius,attackDistance,out Vector2 approachPoint))
                return approachPoint;

            QuarantineNavigation routes = radius>.55f
                ? heavyRoutes ??= new QuarantineNavigation(this,.72f)
                : regularRoutes ??= new QuarantineNavigation(this,.53f);
            if (routes.TryGuide(start,target,radius,out Vector2 waypoint))
                return waypoint;
            return Pursuit(start,target,radius);
        }

        private bool TryAttackPosition(Vector2 start,Vector2 target,float radius,float reach,out Vector2 approach)
        {
            approach=target;
            float best=float.PositiveInfinity;
            foreach(Vector2 offset in AttackOffsets)
            {
                Vector2 point=target+offset*reach;
                float distance=(start-point).sqrMagnitude;
                if(distance>=best || Blocked(point,radius) || FirstCover(point,target)<1 ||
                    FirstCover(start,point,radius)<1) continue;
                approach=point;
                best=distance;
            }
            return best<float.PositiveInfinity;
        }

        public Vector2 Pursuit(Vector2 start,Vector2 target,float radius)
        {
            Rect? nearest=null;
            float first=1;
            foreach (Rect r in obstacles.Areas)
            {
                float hit=Entry(ObstacleIndex.Expand(r,radius),start,target);
                if(hit<first) { first=hit; nearest=r; }
            }
            if (!nearest.HasValue) return target;
            Rect expanded=ObstacleIndex.Expand(nearest.Value,radius+.18f);
            Vector2[] corners = {
                new(expanded.xMin,expanded.yMin),new(expanded.xMin,expanded.yMax),
                new(expanded.xMax,expanded.yMin),new(expanded.xMax,expanded.yMax)
            };
            float best=float.PositiveInfinity;
            Vector2 next=target;
            Rect rect=ObstacleIndex.Expand(nearest.Value,radius);
            foreach (Vector2 a in corners)
            {
                if ((start-a).sqrMagnitude<.008f || Entry(rect,start,a)<1) continue;
                foreach (Vector2 b in corners)
                {
                    if (Entry(rect,a,b)<1 || Entry(rect,b,target)<1) continue;
                    float cost=Vector2.Distance(start,a)+Vector2.Distance(a,b)+Vector2.Distance(b,target);
                    if(cost<best){next=a; best=cost;}
                }
            }
            return next;
        }

        public float FirstCover(Vector2 a,Vector2 b,float radius=0) =>
            Mathf.Min(1,FirstImpact(a,b,radius));

        public float FirstImpact(Vector2 a,Vector2 b,float radius=0) =>
            obstacles.FirstImpact(a,b,radius);

        private static float Entry(Rect r,Vector2 a,Vector2 b) =>
            ObstacleIndex.Trace(r,a,b-a);
    }
}
