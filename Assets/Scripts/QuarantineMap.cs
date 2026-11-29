using System.Collections.Generic;
using UnityEngine;

namespace Zone04
{
    internal sealed class QuarantineMap
    {
        public const float Edge = 46;
        public readonly Transform Root;
        public readonly ArenaLayout Layout;
        private readonly List<Rect> obstacles = new();
        private readonly List<Rect> phoneWalls = new();
        private static readonly Vector2[] AttackOffsets={
            new(1,0),new(.924f,.383f),new(.707f,.707f),new(.383f,.924f),
            new(0,1),new(-.383f,.924f),new(-.707f,.707f),new(-.924f,.383f),
            new(-1,0),new(-.924f,-.383f),new(-.707f,-.707f),new(-.383f,-.924f),
            new(0,-1),new(.383f,-.924f),new(.707f,-.707f),new(.924f,-.383f)
        };
        private QuarantineNavigation regularRoutes, heavyRoutes;
        internal IReadOnlyList<Rect> CoverAreas => obstacles;

        public QuarantineMap(Transform parent, bool generated, int seed)
        {
            Root = Models.Node(parent, "Arena", Vector3.zero);
            Layout=new ArenaLayout(generated,seed);
            var palette=ArenaLayout.Palettes[Layout.Palette];
            float width=Layout.RoadWidth;
            Models.VisualOnly(Models.Block(Root,"Terrain",new Vector3(0,-.18f,0),92,.35f,92,palette.Ground));
            foreach(float lane in Layout.Vertical)
            {
                Models.VisualOnly(Models.Block(Root,"Road",new Vector3(lane,-.018f,0),width,.04f,92,palette.Road));
                for(int i=-10;i<=10;i++)
                    if(i!=0) Models.VisualOnly(Models.Block(Root,"Lane mark",new Vector3(lane,.016f,i*4),
                        .105f,.025f,1.8f,palette.Stripe));
            }
            foreach(float lane in Layout.Horizontal)
            {
                Models.VisualOnly(Models.Block(Root,"Road",new Vector3(0,-.012f,lane),92,.04f,width,palette.Road));
                for(int i=-10;i<=10;i++)
                    if(i!=0) Models.VisualOnly(Models.Block(Root,"Lane mark",new Vector3(i*4,.016f,lane),
                        1.8f,.025f,.105f,palette.Stripe));
            }
            foreach(float x in Layout.Vertical)
            foreach(float z in Layout.Horizontal)
                Models.VisualOnly(Models.Block(Root,"Intersection",new Vector3(x,.026f,z),
                    width+.25f,.035f,width+.25f,palette.Plaza));
            Models.VisualOnly(Models.Block(Root,"Terminal courtyard",new Vector3(0,.015f,0),
                18,.035f,18,palette.Plaza));
            for (int i = 0; i < 4; i++)
            {
                var border = Models.Node(Root,"Perimeter",Vector3.zero);
                border.rotation = Quaternion.Euler(0,90*i,0);
                Models.Block(border,"Warning stripe",new Vector3(0,.035f,45.9f),92,.05f,.28f,"E6BD65");
                for (int x = -42; x <= 42; x += 7)
                    Models.Block(border,"Marker",new Vector3(x,.34f,45.8f),.22f,.68f,.22f,"B5AA82");
            }

            foreach(ArenaLayout.Cover cover in Layout.Covers)
                AddCover(cover);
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
            if(height>=1.9f && kind<ArenaLayout.OriginalCoverCount) phoneWalls.Add(area);
            Models.Block(root,"Main body",new Vector3(0,height/2,0),width,height,depth,definition.Color);
            if(kind>=ArenaLayout.OriginalCoverCount) DetailLandmark(root,kind,width,depth,height);
            else if(kind>=6) DetailCover(root,kind,width,depth,height);
            if (kind==0 || kind==2)
            {
                for (float strip = -width/2+.4f; strip < width/2; strip += .48f)
                    Models.Block(root,"Rib",new Vector3(strip,height*.56f,0),.07f,height*.82f,depth+.018f,"B5C4A9");
            }
            if (kind == 1)
            {
                Models.Block(root,"Roof",new Vector3(0,height+.018f,0),width*.93f,.08f,depth*.95f,"E6C786");
                for (int side=-1; side<=1; side+=2)
                {
                    for (int i=-2; i<=2; i++)
                        Models.Block(root,"Window",new Vector3(i*.93f,1.46f,side*depth/2),.75f,.54f,.04f,"466879");
                    for (int i=-1; i<=1; i+=2)
                        Models.Block(root,"Tire",new Vector3(i*1.75f,.41f,side*(depth/2-.04f)),.63f,.62f,.15f,"333945");
                }
            }
            if (kind==4 || kind==5)
            {
                Models.Block(root,"Roof",new Vector3(0,height,0),width+.16f,.15f,depth+.18f,
                    kind==4?"8996B0":"E3A376");
                Models.Block(root,"Window band",new Vector3(0,height*.65f,depth/2),width*.71f,.38f,.055f,"36596E");
                for(int j=-1;j<=1;j+=2)
                    Models.Block(root,"Roof vent",new Vector3(j*.63f,height+.19f,-.21f),.43f,.27f,.57f,"546A78");
                if(kind==5)
                    for(int j=-3;j<=3;j++)
                        Models.Block(root,"Awning",new Vector3(j*.4f,height*.81f,depth/2+.26f),
                            .39f,.13f,.56f,j%2==0?"F1D2A1":"A95758");
            }
            if (kind == 3)
                for (int i=-2;i<=2;i++)
                    Models.Part(root,"Bush","bush",new Vector3(i*.79f,1.02f,0),
                        new Vector3(.98f,.95f,1.42f),i%2==0?"83A957":"68904C");
        }

        private static void DetailCover(Transform root,int kind,float width,float depth,float height)
        {
            if(kind==6)
            {
                Models.Block(root,"Cab glass",new Vector3(width/2-.65f,1.55f,0),1.04f,.50f,depth+.025f,"567687");
                Models.Block(root,"Cargo panel",new Vector3(-.65f,1.31f,0),2.45f,1.28f,depth+.04f,"A69AA1");
                for(int side=-1;side<=1;side+=2)
                for(int x=-1;x<=1;x+=2)
                    Models.Block(root,"Wheel",new Vector3(x*1.65f,.45f,side*depth*.485f),.67f,.72f,.16f,"303840");
            }
            else if(kind==7)
            {
                for(int j=-3;j<=3;j++)
                    Models.Block(root,"Cooling fin",new Vector3(j*.31f,height*.60f,0),.12f,.65f,depth+.05f,"575C54");
                Models.Block(root,"Hazard stripe",new Vector3(0,height+.02f,0),width*.83f,.06f,.30f,"E7BB65");
            }
            else if(kind==8)
            {
                Models.Block(root,"Water",new Vector3(0,height,.0f),width*.77f,.045f,depth*.79f,"83CCCA");
                Models.Part(root,"Plinth","barrel",new Vector3(0,1.12f,0),
                    new Vector3(.7f,1,.7f),"819EA5");
                Models.Part(root,"Bowl","helmet",new Vector3(0,1.56f,0),
                    new Vector3(1.2f,.34f,1.2f),"ADC2C1");
            }
            else
            {
                Models.Block(root,"Canopy",new Vector3(0,height+.07f,0),width+.12f,.14f,depth+.12f,"8DB1A9");
                Models.Block(root,"Side window",new Vector3(0,1.45f,depth*.5f),width*.75f,.55f,.07f,"385B6C");
                Models.Block(root,"Front stripe",new Vector3(0,1.91f,depth*.5f+.015f),width*.90f,.20f,.06f,"D6BF83");
            }
        }

        private static void DetailLandmark(Transform root,int kind,float width,float depth,float height)
        {
            switch(kind)
            {
                case 10:
                    Models.Block(root,"Roof trim",new Vector3(0,height,0),width,.16f,depth*.98f,"BBA9AF");
                    for(int side=-1;side<=1;side+=2)
                    for(int window=-2;window<=2;window++)
                        Models.Block(root,"Tram window",new Vector3(window*1.02f,1.66f,side*depth*.5f),
                            .82f,.52f,.045f,"375868");
                    Models.Block(root,"Destination panel",new Vector3(width*.5f,1.96f,.03f),.07f,.22f,1.22f,"F2C897");
                    break;
                case 11:
                    Models.Block(root,"Workshop awning",new Vector3(0,height+.02f,.23f),width+.12f,.17f,depth+.47f,"798B9A");
                    Models.Block(root,"Rolled door",new Vector3(0,1.05f,depth*.5f),2.08f,1.64f,.085f,"374D5A");
                    for(int i=0;i<5;i++)
                        Models.Block(root,"Door rib",new Vector3(0,.41f+i*.29f,depth*.5f+.056f),
                            2.08f,.071f,.045f,"536D73");
                    break;
                case 12:
                    Models.Block(root,"Radio pole",new Vector3(-1.05f,height+.56f,-.59f),.075f,1.24f,.075f,"A0B3B7");
                    Models.Block(root,"Antenna",new Vector3(-1.05f,height+1.1f,-.59f),1.1f,.07f,.08f,"8BB5AF");
                    Models.Block(root,"Observation window",new Vector3(.27f,1.35f,depth*.5f),2.04f,.39f,.08f,"354B61");
                    for(int i=-2;i<=2;i++)
                        Models.Block(root,"Warning paint",new Vector3(.48f*i,.48f,depth*.5f),.23f,.23f,.08f,
                            i%2==0?"EDC788":"414A58");
                    break;
                case 13:
                    for(int side=-1;side<=1;side+=2)
                    {
                        Models.Block(root,"Lift rail",new Vector3(width*.44f,1.2f,side*.47f),.15f,2.19f,.12f,"454D53");
                        Models.Block(root,"Fork",new Vector3(width*.44f,.25f,side*.47f),.37f,.13f,.17f,"3B4856");
                        Models.Block(root,"Tire",new Vector3(-.58f,.37f,side*depth*.5f),.60f,.66f,.18f,"323C48");
                    }
                    Models.Block(root,"Cab visor",new Vector3(-.33f,height+.05f,0),1.19f,.14f,1.18f,"455866");
                    break;
                case 14:
                    Models.Block(root,"Barrier top",new Vector3(0,height,0),width,.14f,.56f,"C4C6BF");
                    for(int i=-3;i<=3;i++)
                        Models.Block(root,"Reflective strip",new Vector3(i*.56f,.72f,depth*.5f),
                            .33f,.14f,.036f,i%2==0?"E9C77B":"5F6871");
                    break;
                case 15:
                    for(int i=-1;i<=1;i++)
                    {
                        Transform pipe=Models.Part(root,"Stacked pipe","barrel",new Vector3(0,1.17f,i*.71f),
                            new Vector3(.68f,width*.92f,.68f),"748B92");
                        pipe.localRotation=Quaternion.Euler(0,0,90);
                        Models.Block(root,"Pipe cap",new Vector3(width*.50f,1.17f,i*.71f),.08f,.43f,.43f,"3A555E");
                    }
                    break;
                case 16:
                    Models.Block(root,"Shelter roof",new Vector3(0,height+.04f,0),width+.18f,.15f,depth+.18f,"88A7AF");
                    Models.Block(root,"Route board",new Vector3(.92f,1.45f,depth*.5f),.68f,.72f,.07f,"DAC88D");
                    Models.Block(root,"Glass panel",new Vector3(-.53f,1.42f,depth*.5f),1.58f,.83f,.055f,"45656E");
                    break;
                case 17:
                    Transform tank=Models.Part(root,"Water cylinder","barrel",new Vector3(0,1.12f,0),
                        new Vector3(1.36f,width*.96f,1.53f),"86A8B5");
                    tank.localRotation=Quaternion.Euler(0,0,90);
                    Models.Block(root,"Pipe elbow",new Vector3(width*.47f,1.3f,-.45f),.27f,.75f,.22f,"536975");
                    Models.Block(root,"Water sign",new Vector3(0,.73f,depth*.5f),.67f,.29f,.06f,"B9DFE7");
                    break;
                case 18:
                    Models.Block(root,"Office roof",new Vector3(0,height+.04f,0),width+.14f,.16f,depth+.13f,"AA9297");
                    Models.Block(root,"Office door",new Vector3(-1.21f,.95f,depth*.5f),.85f,1.72f,.05f,"594F61");
                    for(int i=0;i<2;i++)
                        Models.Block(root,"Office window",new Vector3(.23f+i*1.11f,1.54f,depth*.5f),.81f,.57f,.05f,"4D6475");
                    break;
                case 19:
                    Models.Block(root,"Roof equipment",new Vector3(.52f,height+.13f,0),1.24f,.34f,1.06f,"667275");
                    Models.Block(root,"Radio mast",new Vector3(-.90f,height+.73f,-.36f),.09f,1.55f,.09f,"BCC5B2");
                    Models.Block(root,"Radio crossbar",new Vector3(-.90f,height+1.33f,-.36f),1.12f,.07f,.09f,"9BB49F");
                    Models.Block(root,"Status panel",new Vector3(.71f,1.45f,depth*.5f),.69f,.18f,.05f,"C0DE99");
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
                Models.Block(Root,"Phone mounting wall",new Vector3(wall.center.x,1.08f,0),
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
            foreach (Rect r in obstacles)
                if (Expand(r,margin).Contains(point)) return true;
            return false;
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

        public Vector2 Guide(Vector2 start, Vector2 target, float radius, float attackDistance)
        {
            float first=FirstCover(start,target,radius);
            if (first>=1) return target;

            Vector2 delta=target-start;
            float gap=delta.magnitude;
            if (gap>0 && FirstCover(start,target)>=1)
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
            foreach (Rect r in obstacles)
            {
                float hit=Entry(Expand(r,radius),start,target);
                if(hit<first) { first=hit; nearest=r; }
            }
            if (!nearest.HasValue) return target;
            Rect expanded=Expand(nearest.Value,radius+.18f);
            Vector2[] corners = {
                new(expanded.xMin,expanded.yMin),new(expanded.xMin,expanded.yMax),
                new(expanded.xMax,expanded.yMin),new(expanded.xMax,expanded.yMax)
            };
            float best=float.PositiveInfinity;
            Vector2 next=target;
            Rect rect=Expand(nearest.Value,radius);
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

        public float FirstImpact(Vector2 a,Vector2 b,float radius=0)
        {
            float best=float.PositiveInfinity;
            foreach(Rect r in obstacles) best=Mathf.Min(best,Entry(Expand(r,radius),a,b));
            return best;
        }

        private static Rect Expand(Rect r,float m)
        {
            return Rect.MinMaxRect(r.xMin-m,r.yMin-m,r.xMax+m,r.yMax+m);
        }

        private static float Entry(Rect r,Vector2 a,Vector2 b)
        {
            Vector2 d=b-a;
            return CollisionMath.Box(a.x,a.y,d.x,d.y,r.xMin,r.yMin,r.xMax,r.yMax);
        }
    }
}
