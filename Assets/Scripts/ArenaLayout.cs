using System;
using System.Collections.Generic;

namespace Zone04
{
    internal enum ArenaPreset { Classic, Freight, Dam, Substation }

    internal sealed class ArenaLayout
    {
        internal readonly struct Cover
        {
            public readonly float X,Z;
            public readonly int Kind;
            public readonly bool Turn;
            public Cover(float x,float z,int kind,bool turn)
            {
                X=x; Z=z; Kind=kind; Turn=turn;
            }

            public float HalfX => (Turn?CoverModels[Kind].Depth:CoverModels[Kind].Width)/2;
            public float HalfZ => (Turn?CoverModels[Kind].Width:CoverModels[Kind].Depth)/2;
            public float DistanceSquared(float x,float z)
            {
                float a=Math.Max(0,Math.Abs(x-X)-HalfX), b=Math.Max(0,Math.Abs(z-Z)-HalfZ);
                return a*a+b*b;
            }
        }

        internal const int FreightSeed=8146;
        internal const int OriginalCoverCount=10;
        private const int GeneratedCoverCount=20;
        internal static readonly (string Name,float Width,float Depth,float Height,string Color)[] CoverModels = {
            ("Container",4,2.2f,2.24f,"437C81"), ("Bus",5.8f,2.05f,1.93f,"D5AD60"),
            ("Crates",4,2.2f,.92f,"A98158"), ("Planter",4.6f,2.2f,.65f,"8DA17C"),
            ("Warehouse",4.6f,3.2f,2.6f,"68759B"), ("Kiosk",3.2f,2.6f,2.04f,"BB7268"),
            ("Service truck",5.2f,2.2f,2.15f,"8B828E"), ("Generator",3.4f,2.45f,1.87f,"988668"),
            ("Fountain",3.3f,3.1f,.67f,"779CA8"), ("Shelter",4.15f,2.5f,2.21f,"6A8994"),
            ("Derelict tram",6.1f,2.52f,2.37f,"9A5766"), ("Repair workshop",3.8f,3.3f,2.06f,"6A8B83"),
            ("Checkpoint",3.7f,2.35f,1.84f,"777E96"), ("Forklift",2.5f,2.10f,1.57f,"C69757"),
            ("Road barrier",4.30f,1.10f,1.00f,"A3A49C"), ("Pipe stack",4.35f,2.45f,1.20f,"637C81"),
            ("Transit shelter",3.80f,2.05f,2.10f,"587D89"), ("Water tank",3.30f,2.50f,1.69f,"698D98"),
            ("Site office",4.70f,2.80f,2.24f,"8F747E"), ("Radio trailer",3.80f,2.30f,2.08f,"748C60"),
            ("Freight wagon",7.0f,2.42f,2.45f,"8C6470"), ("Loading dock",5.20f,3.8f,1.14f,"657986"),
            ("Cable drums",4.40f,2.35f,1.56f,"826C59"), ("Weigh station",4.0f,2.78f,2.36f,"468685"),
            ("Pump housing",4.5f,3.0f,2.55f,"4F7884"), ("Flood controls",3.6f,2.7f,2.15f,"566F88"),
            ("Spillway divider",5.3f,1.35f,1.02f,"789AA8"), ("Service tower",3.4f,3.0f,2.80f,"7D8077"),
            ("Power transformer",4.4f,2.7f,2.25f,"685F4F"), ("Switchgear shed",4.35f,3.2f,2.4f,"656B79"),
            ("Cable cabinet",3.5f,1.65f,1.75f,"687E7C"), ("Service crane",4.25f,2.6f,1.57f,"87684D")
        };

        internal static readonly (string Ground,string Road,string Plaza,string Stripe)[] Palettes = {
            ("64865A","677C8B","8EA69F","F1D18C"),
            ("607F7A","556984","7E9EAD","B8E4E8"),
            ("9F8460","706779","C2A888","FFE1A2"),
            ("707C9B","5D6488","8696B6","DDE8FD"),
            ("829C65","566B6F","B9B692","F5DA9C"),
            ("4E656E","40566B","637E89","C1D3D7"),
            ("766F55","4D5560","959483","E3C684")
        };

        private static readonly string[] Schemes = {
            "Промзона","Транспортный узел","Жилой сектор","Северный парк"
        };
        private static readonly int[][] DistrictPools = {
            new[]{0,2,4,6,7}, new[]{1,5,6,7,9}, new[]{2,3,4,5,9}, new[]{3,5,8,8,9}
        };
        private static readonly float[] Density = {.83f,.72f,.89f,.65f};

        public readonly string Name;
        public readonly int Seed, Palette;
        public readonly ArenaPreset Preset;
        public bool IsFreight => Preset==ArenaPreset.Freight;
        public readonly float[] Vertical, Horizontal;
        public readonly float RoadWidth;
        public readonly List<Cover> Covers = new();
        public readonly List<(float X,float Z,int Ammo,int Healing,int Points)> Caches = new();

        public ArenaLayout(bool generated,int seed,int chapter=-1,ArenaPreset preset=ArenaPreset.Classic)
        {
            Seed=seed;
            Preset=preset;
            if(preset==ArenaPreset.Substation)
            {
                Name="Подстанция «Север»";
                Palette=6;
                RoadWidth=5.45f;
                Vertical=new[]{-31f,-17f,17f,31f};
                Horizontal=new[]{-28f,0,28};
                Covers.AddRange(new[]{
                    new Cover(-24,17,28,true),new Cover(-24,-17,29,false),new Cover(24,16,29,false),new Cover(24,-17,28,true),
                    new Cover(-8,23,30,false),new Cover(8,23,30,true),new Cover(-7,-20,28,false),new Cover(8,-20,31,false),
                    new Cover(-38,14,31,true),new Cover(37,13,28,true),new Cover(-37,-16,30,false),new Cover(37,-16,31,false),
                    new Cover(-23,34,29,true),new Cover(23,-36,29,true),new Cover(10,38,27,false),new Cover(-10,-36,19,true),
                    new Cover(-10,36,14,false),new Cover(36,36,7,false),new Cover(-35,-37,6,false),new Cover(11,-38,17,false)
                });
                Caches.AddRange(new (float,float,int,int,int)[]{
                    (-23,-1,38,0,0),(23,1,18,24,0),(-39,34,16,0,230),(4,39,42,0,0),(3,-33,36,27,0),(40,32,14,17,160)
                });
                return;
            }
            if(preset==ArenaPreset.Dam)
            {
                Name="Дамба Маяка";
                Palette=5;
                RoadWidth=5.1f;
                Vertical=new[]{-31f,-17f,17f,31f};
                Horizontal=new[]{-27f,0,27};
                Covers.AddRange(new[]{
                    new Cover(-24,17,26,true),new Cover(24,18,26,true),new Cover(-24,-17,26,true),new Cover(24,-18,26,true),
                    new Cover(-11,18,24,false),new Cover(11,-18,24,false),new Cover(11,18,25,true),new Cover(-11,-18,25,true),
                    new Cover(-37,15,27,false),new Cover(37,-15,27,false),new Cover(-37,-19,7,false),new Cover(37,19,7,true),
                    new Cover(-23,33,24,true),new Cover(23,-34,24,true),new Cover(8,36,26,false),new Cover(-8,-36,26,false),
                    new Cover(32,34,17,false),new Cover(-32,-34,17,true)
                });
                Caches.AddRange(new (float,float,int,int,int)[]{
                    (-23,-1,42,0,0),(23,1,25,24,0),(-38,32,14,0,230),(4,39,50,0,0),(3,-33,17,28,0),(39,34,25,0,80)
                });
                return;
            }
            if(IsFreight)
            {
                Name="Грузовой терминал";
                Palette=2;
                RoadWidth=5.8f;
                Vertical=new[]{-31f,-17f,17f,31f};
                Horizontal=new[]{-28f,0,26};
                Covers.AddRange(new[]{
                    new Cover(-24,17,20,true),new Cover(-24,-13,20,true),new Cover(24,16,20,true),
                    new Cover(-37,-15,23,false),new Cover(37,13,23,false),new Cover(37,-16,20,true),
                    new Cover(6,23,21,false),new Cover(-7,23,21,false),new Cover(8,-18,21,false),
                    new Cover(-8,-20,22,true),new Cover(24,-12,22,false),new Cover(-37,18,22,true),
                    new Cover(11,35,6,false),new Cover(-8,37,11,false),new Cover(23,36,13,true),
                    new Cover(-24,-36,12,true),new Cover(-8,-36,2,false),new Cover(13,-34,14,false)
                });
                Caches.AddRange(new (float,float,int,int,int)[]{
                    (-23,-1,35,0,0),(34,-29,22,25,0),(-35,32,20,0,195),(3,39,44,0,0),(3,-33,17,24,0)
                });
                return;
            }
            var rng=new Random(seed);
            if(chapter==1 || chapter==2)
            {
                Name=chapter==1?"Госпитальный квартал":"Аэродром";
                Palette=chapter==1?1:3;
                RoadWidth=chapter==1?6.4f:7.2f;
                Vertical=chapter==1?new[]{-30f,0,30}:new[]{-24f,0,24};
                Horizontal=chapter==1?new[]{-26f,0,27}:new[]{-23f,0,34};
                Covers.AddRange(chapter==1 ? new[]{
                    new Cover(-24,17,4,false),new Cover(-14,15,4,true),new Cover(-7,17,16,false),
                    new Cover(12,13,6,false),new Cover(26,15,19,false),new Cover(35,12,10,true),
                    new Cover(-17,-17,11,true),new Cover(-33,-18,1,false),new Cover(12,-16,0,false),
                    new Cover(24,-18,18,true),new Cover(-15,36,8,false),new Cover(15,38,5,false),
                    new Cover(-10,-36,3,false),new Cover(25,-35,7,false)
                } : new[]{
                    new Cover(-34,13,4,true),new Cover(-15,12,18,true),new Cover(-11,21,0,false),
                    new Cover(9,12,7,false),new Cover(15,21,4,true),new Cover(33,15,12,true),
                    new Cover(-31,-13,19,false),new Cover(-12,-15,6,true),new Cover(13,-14,6,false),
                    new Cover(34,-17,17,false),new Cover(-32,-33,0,true),new Cover(13,-33,2,false),
                    new Cover(-11,36,10,false),new Cover(16,39,13,true)
                });
                return;
            }
            if(!generated)
            {
                Name="Классическая арена";
                Palette=0;
                RoadWidth=5.5f;
                Vertical=new[]{-26f,0,26};
                Horizontal=new[]{-26f,0,26};
                Covers.AddRange(new[]{
                    new Cover(-11,12,0,false),new Cover(13,10,2,true),
                    new Cover(-12,-13,1,true),new Cover(14,-12,3,false),
                    new Cover(30,14,4,true),new Cover(-29,-18,3,false),
                    new Cover(9,29,5,false),new Cover(-28,24,2,true)
                });
                return;
            }

            int scheme=rng.Next(Schemes.Length);
            Name=Schemes[scheme];
            Palette=rng.Next(5);
            RoadWidth=4.3f+rng.Next(6)*.36f;
            Vertical=Jitter(rng,scheme switch {
                0=>new[]{-29f,0,29},1=>new[]{-30f,-11,11,30},
                2=>new[]{-28f,0,28},_=>new[]{-23f,23}
            });
            Horizontal=Jitter(rng,scheme switch {
                0=>new[]{-23f,23},1=>new[]{-19f,19},
                2=>new[]{-31f,-10,11,31},_=>new[]{-27f,0,27}
            });

            var districts=new int[Vertical.Length+1,Horizontal.Length+1];
            for(int i=0;i<=Vertical.Length;i++)
            for(int j=0;j<=Horizontal.Length;j++)
                districts[i,j]=rng.Next(3)==0 ? rng.Next(DistrictPools.Length) : scheme;

            for(float x=-38.025f;x<=38.03f;x+=8.45f)
            for(float z=-38.025f;z<=38.03f;z+=8.45f)
            {
                float px=x+(float)(rng.NextDouble()-.5)*2.1f;
                float pz=z+(float)(rng.NextDouble()-.5)*2.1f;
                int district=districts[Sector(Vertical,px),Sector(Horizontal,pz)];
                if(rng.NextDouble()>Density[district]) continue;
                int[] pool=DistrictPools[district];
                var candidate=new Cover(px,pz,pool[rng.Next(pool.Length)],rng.Next(2)==0);
                if(candidate.DistanceSquared(0,0)<11.5f*11.5f || OnRoad(candidate)) continue;
                bool room=true;
                foreach(Cover placed in Covers)
                {
                    float dx=Math.Abs(px-placed.X)-placed.HalfX-candidate.HalfX;
                    float dz=Math.Abs(pz-placed.Z)-placed.HalfZ-candidate.HalfZ;
                    if(dx<2.15f && dz<2.15f) { room=false; break; }
                }
                if(room) Covers.Add(candidate);
            }

            AddCaches(rng,rng.Next(3,6),false);
            AddLandmarks();
            var extra=new Random(seed ^ 0x90AD2);
            AddCaches(extra,extra.Next(6,10),true);
        }

        private void AddCaches(Random rng,int count,bool extra)
        {
            for(int attempt=0;attempt<220 && Caches.Count<count;attempt++)
            {
                float x=rng.Next(-39,40), z=rng.Next(-39,40);
                if(x*x+z*z<265) continue;
                if(Covers.Exists(c=>c.DistanceSquared(x,z)<1.55f*1.55f)) continue;
                if(Caches.Exists(c=>(c.X-x)*(c.X-x)+(c.Z-z)*(c.Z-z)<64)) continue;
                int stock=rng.Next(extra?5:3);
                Caches.Add(stock switch {
                    0=>(x,z,36,0,0), 1=>(x,z,12,30,0), 2=>(x,z,10,0,180),
                    3=>(x,z,62,0,0), _=>(x,z,24,21,220)
                });
            }
        }

        private void AddLandmarks()
        {
            var rng=new Random(Seed ^ 0x461939);
            int desired=Covers.Count+5+rng.Next(2);
            for(int attempt=0;attempt<240 && Covers.Count<desired;attempt++)
            {
                var candidate=new Cover(rng.Next(-38,39),rng.Next(-38,39),
                    rng.Next(OriginalCoverCount,GeneratedCoverCount),rng.Next(2)==0);
                TryAddLandmark(candidate,3.25f);
            }
            // Dense districts can use the outer verges without blocking intersections.
            int first=rng.Next(76);
            for(int step=0;step<76 && Covers.Count<desired;step++)
            {
                int spot=(first+step)%76;
                int kind=rng.Next(OriginalCoverCount,GeneratedCoverCount);
                float along=-36+4*(spot%19);
                float edge=spot/19%2==0?42:-42;
                bool sideways=spot<38;
                TryAddLandmark(sideways?new Cover(edge,along,kind,true):new Cover(along,edge,kind,false),2.55f);
            }
        }

        private void TryAddLandmark(Cover candidate,float clearance)
        {
            if(candidate.DistanceSquared(0,0)<12.5f*12.5f || OnRoad(candidate)) return;
            if(Caches.Exists(c=>candidate.DistanceSquared(c.X,c.Z)<2.8f*2.8f)) return;

            // Leave space for the existing payphone approach and routes around old cover.
            if(Covers.Exists(c=>
                Math.Abs(c.X-candidate.X)<c.HalfX+candidate.HalfX+clearance &&
                Math.Abs(c.Z-candidate.Z)<c.HalfZ+candidate.HalfZ+clearance)) return;
            Covers.Add(candidate);
        }

        private bool OnRoad(Cover c)
        {
            foreach(float lane in Vertical)
                if(Math.Abs(c.X-lane)<RoadWidth/2+c.HalfX+.88f) return true;
            foreach(float lane in Horizontal)
                if(Math.Abs(c.Z-lane)<RoadWidth/2+c.HalfZ+.88f) return true;
            return false;
        }

        private static float[] Jitter(Random rng,float[] lanes)
        {
            for(int i=0;i<lanes.Length;i++) lanes[i]+=rng.Next(-3,4);
            return lanes;
        }

        private static int Sector(float[] lanes,float p)
        {
            int i=0;
            while(i<lanes.Length && p>lanes[i]) i++;
            return i;
        }

        public static int[] StockOrder(int count,int seed)
        {
            int[] ids=new int[count];
            for(int i=0;i<count;i++) ids[i]=i+1;
            var rng=new Random(seed ^ 0x13C52D);
            for(int i=count-1;i>0;i--)
            {
                int next=rng.Next(i+1);
                (ids[i],ids[next])=(ids[next],ids[i]);
            }
            return ids;
        }
    }
}
