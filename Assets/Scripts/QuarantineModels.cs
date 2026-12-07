using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Zone04
{
    internal static class Models
    {
        private static readonly Dictionary<string, Mesh> Meshes = new();
        private static readonly Dictionary<string,Color> Tints = new();
        private static readonly List<MeshRenderer> DetailRenderers = new();
        private static Material surface;
        private static MaterialPropertyBlock paint;
        private static int tintProperty,glowProperty;

        public static Color Tint(string hex)
        {
            if(!Tints.TryGetValue(hex,out Color color))
            {
                ColorUtility.TryParseHtmlString("#" + hex,out color);
                Tints.Add(hex,color);
            }
            return color;
        }

        public static Transform Node(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        public static Transform Part(Transform parent,string name,string meshName,
            Vector3 position,Vector3 size,string hex,float glow=0)
        {
            Transform pivot=Node(parent,name,position);
            AddGeometry(pivot,"Mesh",meshName,Vector3.zero,size,hex,glow,true);
            return pivot;
        }

        // Fixed details have no separate pivot. They keep the same mesh and appearance.
        public static void Detail(Transform parent,string name,string meshName,
            Vector3 position,Vector3 size,string color,bool shadows=true)
        {
            AddGeometry(parent,name,meshName,position,size,color,0,shadows);
        }

        public static void DetailBlock(Transform parent,string name,Vector3 position,
            float w,float h,float d,string color,bool shadows=true) =>
            Detail(parent,name,"panel",position,new Vector3(w,h,d),color,shadows);

        private static void AddGeometry(Transform parent,string name,string meshName,
            Vector3 position,Vector3 size,string shade,float glow,bool shadows)
        {
            if(!Meshes.TryGetValue(meshName,out Mesh mesh))
            {
                GameObject asset=Resources.Load<GameObject>("Models/"+meshName);
                if(asset==null) throw new System.InvalidOperationException("Missing model: "+meshName);
                mesh=asset.GetComponentInChildren<MeshFilter>().sharedMesh;
                Meshes.Add(meshName,mesh);
            }
            Bounds bounds=mesh.bounds;
            var scale=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z);
            Transform geometry=Node(parent,name,position-Vector3.Scale(bounds.center,scale));
            geometry.localScale=scale;
            geometry.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=geometry.gameObject.AddComponent<MeshRenderer>();
            if(surface==null)
            {
                surface=Resources.Load<Material>("Surface");
                if(surface==null)
                {
                    Shader shader=Shader.Find("Zone04/Surface");
                    if(shader==null) shader=Shader.Find("Standard");
                    surface=new Material(shader) {enableInstancing=true};
                }
                paint=new MaterialPropertyBlock();
                tintProperty=Shader.PropertyToID("_Color");
                glowProperty=Shader.PropertyToID("_Glow");
            }
            renderer.sharedMaterial=surface;
            paint.SetColor(tintProperty,Tint(shade));
            paint.SetFloat(glowProperty,glow);
            renderer.SetPropertyBlock(paint);
            if(!shadows)
            {
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
            }
        }

        public static Transform Block(Transform parent, string name, Vector3 position,
            float w, float h, float d, string color)
        {
            return Part(parent, name, "panel", position, new Vector3(w,h,d), color);
        }

        public static Transform Glow(Transform parent,string name,Vector3 position,Vector3 size,string color,float emission)
        {
            Transform lamp=Part(parent,name,"panel",position,size,color,emission);
            VisualOnly(lamp);
            return lamp;
        }

        public static void Wheel(Transform parent,Vector3 position,float diameter,float depth)
        {
            Part(parent,"Tire","tire",position,new Vector3(diameter,diameter,depth),"303941");
            Transform hub=Part(parent,"Wheel hub","barrel",position,new Vector3(diameter*.59f,depth*.76f,diameter*.59f),"85929A");
            hub.localRotation=Quaternion.Euler(90,0,0);
        }

        public static void VisualOnly(Transform root)
        {
            root.GetComponentsInChildren(false,DetailRenderers);
            foreach(MeshRenderer r in DetailRenderers)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            DetailRenderers.Clear();
        }
    }

    internal sealed class ActorModel
    {
        public readonly Transform Root;
        private readonly Transform hips, torso, head, leftArm, rightArm, leftLeg, rightLeg, leftKnee, rightKnee;
        private Transform weapon, areaWarning;
        private Dictionary<int,Transform> weaponModels;
        private float cycle;
        private readonly bool human;
        private readonly float baseScale;
        private readonly int variant;
        private readonly Transform mutation;
        private static readonly string[] Coats={
            "466845","AB584B","596A79","848C44","855C99","7F3F48","C48544","875545","58468A",
            "4B665B","465866","577440","984B4F","639887","8A574B","485C75","A16F56"
        };
        private static readonly float[] WeaponLengths={.85f,1.04f,.66f,1.14f,1.08f,1.32f,.93f,1.20f,.98f,1.25f,.52f,.59f,.89f,1.23f,.99f,1.12f,.78f,.53f,1.10f,1.12f,.72f,.68f,1.18f};
        private static readonly string[] WeaponFinishes={
            "5C8890","BD7B4B","7D9B9D","7F9C5D","9A8A55","6675AA","749B83","B06C5D","8573A3","4B9EB5",
            "8F909C","597A72","A17650","AF8B62","798BAA","82BEC8","D29D57","D07552","8497AA","657CB4","878B66","698C91","6E75A3"
        };

        public ActorModel(Transform parent, string name, int variant, bool player)
        {
            human = player;
            this.variant=variant;
            baseScale=variant switch {
                5=>1.45f, 15=>1.49f, 16=>1.04f, 10=>1.30f, 12=>1.14f, 14=>1.27f, 2 or 6 or 7=>1.17f, 1=>.89f, 9=>.86f, _=>1
            };
            string coat = player ? "327583" : Coats[variant];
            string accent = player ? "76E2DF" : variant switch {
                3=>"BDEA6B",4=>"FF9ADD",6=>"FFD783",7=>"FFA866",8=>"C9A8FE",
                9=>"AACBB4",10=>"86B6D9",11=>"D1F079",12=>"F68576",13=>"A2EBC9",14=>"F6B46F",15=>"BEEBFF",16=>"FFC997",_=>"A7C486"
            };
            string dark = player ? "253D48" : variant == 2 ? "404E5C" : "43413B";
            string skin = player ? "B78D68" : variant == 4 ? "C896BB" : "A4B67A";

            Root = Models.Node(parent, name, Vector3.zero);
            Root.localScale=variant==9?new Vector3(1.08f,.59f,1.20f)*baseScale:Vector3.one*baseScale;
            hips = Models.Node(Root, "Pelvis", new Vector3(0,.86f,0));
            Models.Detail(hips,"Belt","torso",Vector3.zero,new Vector3(.53f,.27f,.35f),dark);
            torso = Models.Node(hips,"Spine",new Vector3(0,.07f,0));
            Models.Detail(torso,"Jacket","torso",new Vector3(0,.35f,0),new Vector3(.66f,.66f,.38f),coat);
            Models.Detail(torso,player?"Carrier vest":"Torn vest","cowl",new Vector3(0,.395f,.154f),
                new Vector3(.545f,.39f,.16f),dark);
            Models.DetailBlock(torso,"Chest patch",new Vector3(-.15f,.45f,.24f),.12f,.085f,.025f,accent);
            string gear=player?"A4B8AC":variant switch {
                2 or 5 or 6 or 10=>"687F88",3 or 4 or 7 or 8 or 11=>accent,_=>"5D654D"
            };
            Models.Detail(torso,player?"Harness plate":"Jacket panel","plate",
                new Vector3(.105f,.322f,.239f),new Vector3(.185f,.31f,.059f),gear,shadows:false);
            Models.DetailBlock(hips,"Belt buckle",new Vector3(0,.026f,.178f),.106f,.082f,.047f,gear,shadows:false);
            if (player || variant == 2 || variant == 5)
            {
                Models.DetailBlock(torso,"Pack",new Vector3(0,.35f,-.25f),.45f,.51f,.235f,dark);
                Models.DetailBlock(torso,"Pack marking",new Vector3(0,.44f,-.375f),.25f,.08f,.025f,accent);
                if(player)
                {
                    Models.Detail(torso,"Backpack shell","cowl",new Vector3(0,.342f,-.362f),
                        new Vector3(.413f,.44f,.14f),"396377");
                    Models.DetailBlock(torso,"Utility radio",new Vector3(-.25f,.42f,-.21f),.17f,.27f,.16f,"6D8690");
                    Models.DetailBlock(torso,"Radio aerial",new Vector3(-.26f,.64f,-.24f),.038f,.28f,.038f,dark);
                }
                for (int i = -1; i <= 1; i++)
                    Models.DetailBlock(torso,"Pouch",new Vector3(i*.13f,.22f,.235f),.09f,.14f,.065f,coat);
            }
            head = Models.Node(torso,"Neck",new Vector3(0,.70f,0));
            Models.Detail(head,"Face","head",new Vector3(0,.14f,.005f),new Vector3(.32f,.37f,.31f),skin);
            if (player || variant == 2)
            {
                Models.Detail(head,"Helmet","helmet",new Vector3(0,.235f,-.025f),new Vector3(.39f,.26f,.37f),dark);
                Models.DetailBlock(head,"Visor",new Vector3(0,.205f,.163f),.30f,.085f,.039f,accent);
                Models.DetailBlock(head,"Visor bridge",new Vector3(0,.174f,.181f),.113f,.048f,.037f,"536F79",shadows:false);
                Models.DetailBlock(head,"Radio",new Vector3(-.226f,.29f,-.09f),.032f,.24f,.032f,dark);
            }
            else
            {
                Models.Detail(head,"Brow","head",new Vector3(0,.205f,.134f),
                    new Vector3(.275f,.103f,.116f),variant==4?"885F85":"677753",shadows:false);
                Models.DetailBlock(head,"Jaw",new Vector3(0,.066f,.149f),.18f,.075f,.075f,"694E4E");
                for (int side = -1; side <= 1; side += 2)
                    Models.DetailBlock(head,"Eye",new Vector3(side*.068f,.17f,.158f),.05f,.036f,.044f,accent);
                if (variant == 6)
                    for(int side=-1; side<=1; side+=2)
                        Models.DetailBlock(head,"Head plate",new Vector3(side*.15f,.22f,.09f),.12f,.19f,.27f,accent);
                if (variant == 3 || variant == 4)
                    Models.Detail(torso, "Growth", "bush", new Vector3(.07f,.43f,-.20f),
                        new Vector3(.36f,.52f,.29f),accent);
            }

            if(variant==10)
            {
                Models.Detail(torso,"Shield","plate",new Vector3(-.09f,.37f,.37f),new Vector3(.86f,1.04f,.16f),"526C85");
                Models.Detail(torso,"Reinforcement","plate",new Vector3(-.09f,.32f,.46f),new Vector3(.53f,.62f,.063f),"66839A");
                Models.DetailBlock(torso,"Shield inset",new Vector3(-.09f,.53f,.44f),.57f,.14f,.035f,accent);
            }
            if(variant is 0 or 1 or 5 or 6 or 9)
            {
                Models.Detail(torso,"Back panel","plate",new Vector3(.10f,.36f,-.211f),
                    new Vector3(.25f,.38f,.085f),gear,shadows:false);
            }
            if(variant==11 || variant==12)
            {
                for(int side=-1;side<=1;side+=2)
                    Models.Detail(torso,"Growth","bush",new Vector3(side*.28f,.44f,variant==11?.22f:-.21f),
                        new Vector3(.38f,.48f,.30f),accent);
            }
            if(variant==7 || variant==8)
            {
                mutation=Models.Part(torso,variant==7?"Swollen core":"Regrowth tissue","bush",
                    new Vector3(0,.28f,variant==7?.27f:-.23f),
                    variant==7?new Vector3(.66f,.68f,.48f):new Vector3(.42f,.70f,.34f),accent);
                for(int side=-1;side<=1;side+=2)
                    Models.Detail(torso,"Mutation","helmet",new Vector3(side*.32f,.52f,-.085f),
                        new Vector3(.28f,.33f,.34f),accent);
            }
            if(variant==13) BuildMedicGear(torso,head,accent);
            if(variant==14) BuildBreakerGear(torso,head,accent);
            if(variant==15) BuildOverseerGear(torso,head,accent);
            if(variant==16)
            {
                Models.Detail(torso,"Leaper shoulder cage","cowl",new Vector3(0,.61f,-.135f),
                    new Vector3(.69f,.197f,.32f),"725953");
                Models.Detail(head,"Leaper face plating","plate",new Vector3(0,.201f,-.08f),
                    new Vector3(.29f,.30f,.22f),"8A6A5D");
            }
            leftArm = Arm(-1, coat, dark, skin, accent);
            rightArm = Arm(1, coat, dark, skin, accent);
            leftLeg = Leg(-1, dark, coat,out leftKnee);
            rightLeg = Leg(1, dark, coat,out rightKnee);
        }

        private static void BuildMedicGear(Transform torso,Transform head,string accent)
        {
            Models.Detail(torso,"Medical pack","cowl",new Vector3(0,.41f,-.31f),
                new Vector3(.52f,.59f,.27f),"4D716C");
            for(int side=-1;side<=1;side+=2)
            {
                Models.Detail(torso,"Culture vial","barrel",new Vector3(side*.184f,.63f,-.405f),
                    new Vector3(.165f,.37f,.16f),accent);
                Models.Detail(torso,"Vial clip","barrel",new Vector3(side*.184f,.73f,-.405f),
                    new Vector3(.177f,.075f,.171f),"344B50");
            }
            Models.Detail(head,"Respirator","cowl",new Vector3(0,.08f,.167f),
                new Vector3(.23f,.15f,.14f),"5D827A");
            Models.DetailBlock(torso,"Medical stripe",new Vector3(0,.414f,-.456f),.31f,.10f,.025f,accent,shadows:false);
        }

        private static void BuildBreakerGear(Transform torso,Transform head,string accent)
        {
            Models.Detail(torso,"Reinforced collar","cowl",new Vector3(0,.55f,-.02f),
                new Vector3(.63f,.17f,.51f),"565662");
            for(int side=-1;side<=1;side+=2)
            {
                Transform brace=Models.Part(torso,"Impact brace","plate",new Vector3(side*.26f,.49f,-.225f),
                    new Vector3(.25f,.40f,.13f),"8A6F63");
                brace.localRotation=Quaternion.Euler(0,side*16,-side*17);
                Models.DetailBlock(torso,"Brace marking",new Vector3(side*.265f,.59f,-.296f),
                    .16f,.08f,.05f,accent,shadows:false);
            }
            Models.Detail(head,"Caged helmet","helmet",new Vector3(0,.26f,-.025f),
                new Vector3(.44f,.26f,.41f),"514A51");
        }

        private static void BuildOverseerGear(Transform torso,Transform head,string accent)
        {
            Models.Detail(head,"Flood crew helmet","helmet",new Vector3(0,.27f,-.03f),
                new Vector3(.46f,.28f,.43f),"52677D");
            Models.Detail(head,"Face guard","cowl",new Vector3(0,.126f,.166f),
                new Vector3(.32f,.21f,.17f),"394A65");
            Models.Glow(head,"Helmet window",new Vector3(0,.20f,.248f),new Vector3(.229f,.055f,.036f),accent,.55f);
            Models.Detail(torso,"Breaker vest","plate",new Vector3(0,.372f,.263f),
                new Vector3(.61f,.72f,.13f),"768BA3");
            Models.Detail(torso,"Control pack","cowl",new Vector3(0,.38f,-.274f),
                new Vector3(.57f,.62f,.34f),"465775");
            for(int side=-1;side<=1;side+=2)
            {
                Models.Detail(torso,"Compression tank","barrel",new Vector3(side*.265f,.43f,-.25f),
                    new Vector3(.183f,.60f,.24f),"8590A2");
                Models.Glow(torso,"Tank strip",new Vector3(side*.265f,.50f,-.379f),
                    new Vector3(.108f,.29f,.054f),accent,.39f);
            }
        }

        private Transform Arm(int side, string coat, string dark, string skin, string accent)
        {
            Transform arm = Models.Node(torso,"Shoulder",new Vector3(side*.34f,.54f,0));
            Models.Detail(arm,"Upper arm","limb",new Vector3(0,-.17f,0),new Vector3(.23f,.43f,.25f),coat);
            Transform shoulder=Models.Part(arm,"Shoulder plate","plate",new Vector3(side*.043f,-.06f,0),
                new Vector3(.23f,.27f,.18f),human?accent:coat);
            shoulder.localRotation=Quaternion.Euler(90,0,-side*18);
            Transform elbow = Models.Node(arm,"Elbow",new Vector3(0,-.36f,0));
            elbow.localRotation = Quaternion.Euler(human ? -32 : -12,0,0);
            bool guarded=human || variant is 14 or 15;
            Models.Detail(elbow,"Forearm",guarded?"cowl":"limb",new Vector3(0,-.14f,0),
                guarded?new Vector3(.201f,.31f,.236f):new Vector3(.16f,.29f,.19f),dark);
            if(guarded)
                Models.DetailBlock(elbow,"Wrist marking",new Vector3(0,-.19f,.104f),.115f,.047f,.035f,accent,shadows:false);
            Models.Detail(elbow,"Hand","head",new Vector3(0,-.305f,.02f),new Vector3(.15f,.18f,.16f),skin);
            return arm;
        }

        private Transform Leg(int side, string dark, string coat,out Transform knee)
        {
            Transform leg = Models.Node(hips,"Hip",new Vector3(side*.15f,-.067f,0));
            Models.Detail(leg,"Trousers","limb",new Vector3(0,-.21f,0),new Vector3(.244f,.45f,.26f),dark);
            knee = Models.Node(leg,"Knee",new Vector3(0,-.38f,0));
            Models.Detail(knee,"Greave","limb",new Vector3(0,-.14f,0),new Vector3(.18f,.36f,.18f),coat);
            Models.Detail(knee,"Boot","cowl",new Vector3(0,-.32f,.071f),new Vector3(.23f,.18f,.36f),"263842");
            Models.DetailBlock(knee,"Heel guard",new Vector3(0,-.316f,-.088f),.175f,.13f,.073f,
                human?"6C9FA2":variant==16?"C38259":"596B64",shadows:false);
            return leg;
        }

        public void EquipFieldGear(GearKind item)
        {
            string signal=item switch {GearKind.Decoy=>"FFD48A",GearKind.Medical=>"A0EDB6",_=>"8DDCFF"};
            Transform module=Models.Node(torso,"Field gear",new Vector3(.26f,.39f,-.265f));
            Models.Detail(module,"Module shell","cowl",Vector3.zero,new Vector3(.20f,.30f,.185f),"536A7F");
            Models.Glow(module,"Charge strip",new Vector3(0,.085f,-.093f),new Vector3(.134f,.046f,.024f),signal,.47f);
            if(item==GearKind.Decoy)
                Models.DetailBlock(module,"Antenna",new Vector3(.046f,.197f,-.04f),.027f,.18f,.026f,"97ACB6");
        }

        public void Equip(int index)
        {
            if(weapon!=null) weapon.gameObject.SetActive(false);
            weaponModels??=new Dictionary<int,Transform>();
            if(!weaponModels.TryGetValue(index,out weapon))
            {
                weapon=Models.Node(torso,"Weapon",new Vector3(.22f,.29f,.49f));
                BuildWeapon(weapon,index);
                weaponModels.Add(index,weapon);
            }
            weapon.gameObject.SetActive(true);
        }

        public static void BuildWeapon(Transform weapon,int index)
        {
            float length=WeaponLengths[index];
            Models.DetailBlock(weapon,"Fastener rail",new Vector3(.078f,.044f,-length*.104f),
                .057f,.049f,length*.18f,"9BA6AD",shadows:false);
            if(index>=16)
            {
                BuildSpecialWeapon(weapon,index,length);
                return;
            }
            Models.Detail(weapon,"Receiver","cowl",Vector3.zero,new Vector3(.16f,.18f,length*.61f),WeaponFinishes[index]);
            Models.DetailBlock(weapon,"Action inset",new Vector3(.076f,.025f,-length*.07f),
                .033f,.058f,length*.21f,"243A45",shadows:false);
            Models.DetailBlock(weapon,"Front sight",new Vector3(0,.082f,length*.49f),
                .041f,.068f,.063f,WeaponFinishes[index],shadows:false);
            if(index!=10)
                Models.DetailBlock(weapon,"Receiver rail",new Vector3(0,.090f,-length*.025f),
                    .089f,.032f,length*.38f,"435461",shadows:false);
            if(index==10)
            {
                Models.DetailBlock(weapon,"Grip",new Vector3(0,-.13f,-.14f),.11f,.24f,.15f,"54484A");
                Models.DetailBlock(weapon,"Cylinder",new Vector3(0,.02f,.028f),.21f,.18f,.19f,"ABB3BD");
            }
            else
            {
                Models.Detail(weapon,"Stock","grip",new Vector3(0,-.026f,-length*.41f),
                    new Vector3(.15f,.20f,length*.25f),"273A44");
                Models.DetailBlock(weapon,"Magazine",new Vector3(0,-.14f,.01f),.10f,index==11?.27f:.18f,.17f,"353942");
            }
            Transform muzzle = Models.Part(weapon,"Barrel","barrel", new Vector3(0,.023f,length*.41f),
                new Vector3(.077f,length*.38f,.077f),"374B56");
            muzzle.localRotation = Quaternion.Euler(90,0,0);
            if (index == 4)
                Models.DetailBlock(weapon,"Belt box",new Vector3(.085f,-.105f,.02f),.22f,.23f,.25f,"886747");
            if (index == 6)
                Models.DetailBlock(weapon,"Handguard",new Vector3(0,.035f,.26f),.18f,.14f,.29f,"4D756C");
            if (index == 7)
            {
                Models.DetailBlock(weapon,"Pump",new Vector3(0,-.028f,.29f),.18f,.15f,.25f,"634744");
                Models.DetailBlock(weapon,"Tube",new Vector3(0,-.05f,.47f),.06f,.07f,.29f,"536273");
            }
            if (index == 8)
            {
                Models.DetailBlock(weapon,"Burst foregrip",new Vector3(0,-.10f,.28f),.12f,.23f,.14f,"4D4968");
                Models.DetailBlock(weapon,"Reinforced stock",new Vector3(0,.037f,-.39f),.155f,.16f,.23f,"73669B");
            }
            if (index == 9)
            {
                Models.DetailBlock(weapon,"Energy housing",new Vector3(0,.019f,.32f),.20f,.19f,.43f,"466783");
                for(int side=-1;side<=1;side+=2)
                    Models.DetailBlock(weapon,"Pulse rail",new Vector3(side*.10f,.037f,.35f),.037f,.074f,.38f,"83EAEB",shadows:false);
            }
            if(index==12)
            {
                for(int side=-1;side<=1;side+=2)
                    Models.DetailBlock(weapon,"Double barrel",new Vector3(side*.055f,.033f,.34f),
                        .065f,.072f,.57f,"526674");
            }
            if(index==14)
                Models.DetailBlock(weapon,"Long magazine",new Vector3(0,-.18f,.03f),.11f,.28f,.20f,"627494");
            if(index==15)
            {
                Models.DetailBlock(weapon,"Cooling sleeve",new Vector3(0,.025f,.34f),.21f,.18f,.42f,"4B6C89");
                for(int side=-1;side<=1;side+=2)
                    Models.DetailBlock(weapon,"Cold chamber",new Vector3(side*.11f,.04f,.33f),
                        .031f,.071f,.30f,"C4F7FF",shadows:false);
            }
            if (index is 3 or 5 or 13)
            {
                Transform optic=Models.Part(weapon,"Scope","barrel",new Vector3(0,.153f,.01f),
                    new Vector3(.087f,index==5?.28f:.19f,.087f),"718692");
                optic.localRotation=Quaternion.Euler(90,0,0);
                Models.DetailBlock(weapon,"Optical glass",new Vector3(0,.153f,index==5?.150f:.106f),
                    .050f,.050f,.018f,"9ED2C5",shadows:false);
            }
        }

        private static void BuildSpecialWeapon(Transform weapon,int index,float length)
        {
            string finish=WeaponFinishes[index];
            Models.Detail(weapon,"Action housing","cowl",new Vector3(0,0,.03f),
                new Vector3(index==17?.20f:.26f,.22f,length*.71f),finish);
            Transform barrel=Models.Part(weapon,"Muzzle","barrel",new Vector3(0,.024f,length*.40f),
                new Vector3(index==17?.164f:.106f,length*.38f,index==17?.164f:.106f),"405267");
            barrel.localRotation=Quaternion.Euler(90,0,0);
            Transform grip=Models.Part(weapon,"Grip","grip",new Vector3(0,-.16f,-length*.17f),
                new Vector3(.128f,.25f,.163f),"303E50");
            grip.localRotation=Quaternion.Euler(18,0,0);
            if(index==16)
            {
                Models.DetailBlock(weapon,"Rivet feed",new Vector3(.11f,-.046f,.06f),.13f,.19f,.35f,"68584B");
                Models.DetailBlock(weapon,"Battery",new Vector3(0,-.25f,-.13f),.18f,.12f,.21f,"D6AA54");
                Models.DetailBlock(weapon,"Feed marking",new Vector3(.16f,-.032f,.13f),.045f,.095f,.143f,"F8DD8F",shadows:false);
            }
            else if(index==17)
            {
                Models.Detail(weapon,"Break action hinge","grip",new Vector3(0,-.017f,.082f),
                    new Vector3(.25f,.14f,.145f),"BC9A90");
                Models.DetailBlock(weapon,"Rear sight",new Vector3(0,.113f,-.067f),.15f,.068f,.085f,"523F47");
            }
            else if(index==18)
            {
                Models.Detail(weapon,"Stock","grip",new Vector3(0,-.028f,-.444f),new Vector3(.18f,.225f,.30f),"3F485B");
                Transform drum=Models.Part(weapon,"Feed drum","barrel",new Vector3(0,-.20f,.061f),
                    new Vector3(.275f,.195f,.275f),"606C7E");
                drum.localRotation=Quaternion.Euler(0,0,90);
                Models.DetailBlock(weapon,"Heat shield",new Vector3(0,.095f,.34f),.194f,.112f,.34f,"9CB0B9");
            }
            else if(index==19)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    Models.DetailBlock(weapon,"Arc prong",new Vector3(side*.137f,.022f,.37f),.095f,.126f,.44f,"525F79");
                    Models.Glow(weapon,"Arc cell",new Vector3(side*.156f,.029f,.385f),new Vector3(.073f,.070f,.28f),"A8DAFF",.54f);
                }
                Models.Detail(weapon,"Capacitor","cowl",new Vector3(0,-.12f,-.04f),new Vector3(.217f,.20f,.27f),"485B91");
            }
            else if(index==20)
            {
                Models.Detail(weapon,"Folding stock","grip",new Vector3(0,-.038f,-.31f),new Vector3(.11f,.12f,.24f),"4C5A59");
                Models.DetailBlock(weapon,"Curved magazine",new Vector3(.006f,-.16f,.072f),.118f,.19f,.127f,"344655");
                Models.DetailBlock(weapon,"Front sight",new Vector3(0,.115f,.245f),.083f,.06f,.074f,"A4AD88");
            }
            else if(index==21)
            {
                Transform cylinder=Models.Part(weapon,"Indexing drum","barrel",new Vector3(0,.028f,.068f),
                    new Vector3(.235f,.219f,.226f),"A8B5BA");
                cylinder.localRotation=Quaternion.Euler(90,0,0);
                Models.DetailBlock(weapon,"Front ramp",new Vector3(0,.109f,.299f),.066f,.078f,.115f,"425B6D");
                Models.Detail(weapon,"Lower grip cap","grip",new Vector3(0,-.255f,-.121f),
                    new Vector3(.137f,.072f,.165f),"658E93");
            }
            else
            {
                Models.DetailBlock(weapon,"Shoulder stock",new Vector3(0,-.035f,-.458f),.162f,.185f,.29f,"465163");
                Models.Detail(weapon,"Pulse pack","cowl",new Vector3(0,-.141f,.162f),
                    new Vector3(.208f,.189f,.28f),"525A7E");
                for(int side=-1;side<=1;side+=2)
                    Models.Glow(weapon,"Pulse choke rail",new Vector3(side*.105f,.026f,.405f),
                        new Vector3(.067f,.058f,.286f),"A6CFFF",.57f);
            }
        }

        public void Collapse(float yaw,float fraction)
        {
            float t=Mathf.Clamp01(fraction);
            Root.rotation=Quaternion.Euler(0,yaw,Mathf.SmoothStep(0,79,t));
            hips.localPosition=new Vector3(0,Mathf.SmoothStep(.86f,.31f,t),0);
        }

        public void ShowAreaWarning(float radius,string color)
        {
            if(areaWarning==null)
            {
                float diameter=radius*2/baseScale;
                areaWarning=Models.Part(Root,"Area warning","tire",new Vector3(0,.053f/baseScale,0),
                    new Vector3(diameter,diameter,.045f),color);
                areaWarning.localRotation=Quaternion.Euler(90,0,0);
                Models.VisualOnly(areaWarning);
            }
            areaWarning.gameObject.SetActive(true);
        }

        public void HideAreaWarning()
        {
            if(areaWarning!=null) areaWarning.gameObject.SetActive(false);
        }

        public void ResetPose()
        {
            HideAreaWarning();
            cycle=0;
            Animate(0,0,0,0,0,0,0,0);
        }

        public void Animate(float dt, float move, float bodyYaw, float aimYaw,
            float dash, float attack, float recoil, float reload,bool visible=true)
        {
            cycle += dt * (human ? 10.5f : 8f) * Mathf.Lerp(.4f,1.45f,move);
            if(!visible) return;
            float swing = Mathf.Sin(cycle)*move;
            bool crawling=variant==9;
            Root.rotation = Quaternion.Euler(0,bodyYaw,0);
            hips.localPosition = new Vector3(0,(crawling?.71f:.86f) + Mathf.Abs(swing)*.066f - dash*.23f,0);
            torso.localRotation = Quaternion.Euler((crawling?46:0)+dash*36 + attack*26 - recoil*7,
                human ? Mathf.DeltaAngle(bodyYaw,aimYaw) : 0, swing*4);
            head.localRotation = Quaternion.Euler((crawling?-30:0)-dash*20-attack*12,0,0);
            leftLeg.localRotation = Quaternion.Euler(swing*35 + dash*33,0,-3);
            rightLeg.localRotation = Quaternion.Euler(-swing*35-dash*38,0,3);
            leftKnee.localRotation = Quaternion.Euler(Mathf.Max(0,-swing)*29+dash*18,0,0);
            rightKnee.localRotation = Quaternion.Euler(Mathf.Max(0,swing)*29+dash*26,0,0);
            float guard = human ? -61 : crawling ? -70 : -29;
            leftArm.localRotation = Quaternion.Euler(guard-swing*13-attack*49+reload*50,0,-13);
            rightArm.localRotation = Quaternion.Euler(guard+swing*13-attack*59+reload*29,0,13);
            if(mutation!=null)
                mutation.localScale=Vector3.one*(variant==7 && attack<0?1.24f:1+Mathf.Sin(cycle*1.6f)*.07f);
            if (weapon != null)
                weapon.localRotation = Quaternion.Euler(-recoil*11+reload*51,0,-reload*32);
        }
    }
}
