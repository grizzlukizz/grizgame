using UnityEngine;

namespace Zone04
{
    internal static class DistrictModels
    {
        public static void BuildJunctions(Transform root,QuarantineMap map)
        {
            float width=map.Layout.RoadWidth;
            foreach(float x in map.Layout.Vertical)
            foreach(float z in map.Layout.Horizontal)
            {
                if(x*x+z*z<110) continue;
                for(int stripe=-2;stripe<=2;stripe++)
                {
                    var at=new Vector3(x+stripe*width*.157f,.048f,z-width*.66f);
                    Models.DetailBlock(root,"Crosswalk stripe",at,width*.098f,.025f,.51f,"A9B6B7",shadows:false);
                }
                Vector2 basePoint=new(x+width*.61f,z+width*.61f);
                if(map.Blocked(basePoint,.55f)) continue;
                Transform pole=Models.Node(root,"Street lamp",new Vector3(basePoint.x,0,basePoint.y));
                Models.DetailBlock(pole,"Lamp post",new Vector3(0,1.08f,0),.105f,2.18f,.12f,"506779");
                Models.Detail(pole,"Lamp cowl","cowl",new Vector3(-.18f,2.16f,0),
                    new Vector3(.49f,.12f,.29f),"5D7180");
                Models.Glow(pole,"Lamp lens",new Vector3(-.23f,2.083f,0),new Vector3(.31f,.07f,.22f),"FFDFAB",.67f);
            }
        }

        public static void BuildSubstation(Transform root)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Models.DetailBlock(root,"Electrical service lane",new Vector3(side*39,.048f,0),3.7f,.043f,89,"6C6C62",shadows:false);
                for(int z=-40;z<=40;z+=8)
                    Models.DetailBlock(root,"Service marking",new Vector3(side*40,.08f,z),.12f,.038f,3.7f,"DEBD72",shadows:false);
            }
        }

        public static void AddCoverFinish(Transform root,int kind,float width,float depth,float height)
        {
            string shade=kind==3 || kind==8?"B5C4A3":height<1.6f?"B7A58B":"A2A9A7";
            Models.DetailBlock(root,"Edge cap",new Vector3(0,height+.018f,-depth*.43f),
                width*.88f,.055f,.09f,shade,shadows:false);
            for(int side=-1;side<=1;side+=2)
                Models.DetailBlock(root,"Corner rail",new Vector3(side*width*.47f,height*.64f,depth*.506f),
                    .085f,height*.53f,.07f,shade,shadows:false);
        }

        public static void DetailSubstationCover(Transform root,int kind,float width,float depth,float height)
        {
            const string Steel="829497", Amber="F2C674", Slate="4A5E6F";
            switch(kind)
            {
                case 28:
                    for(int i=-2;i<=2;i++)
                        Models.DetailBlock(root,"Radiator fin",new Vector3(i*.53f,height*.53f,depth*.51f),
                            .15f,height*.72f,.23f,Steel);
                    for(int i=-1;i<=1;i++)
                        Models.Detail(root,"Insulator","insulator",new Vector3(i*.83f,height+.35f,0),
                            new Vector3(.38f,.79f,.38f),i==0?Amber:"D2D1AF");
                    Models.DetailBlock(root,"Hazard band",new Vector3(0,height*.78f,depth*.522f),width*.77f,.18f,.064f,Amber);
                    break;
                case 29:
                    Models.Detail(root,"Folded roof","cowl",new Vector3(0,height+.13f,0),new Vector3(width+.22f,.29f,depth+.21f),Steel);
                    Models.DetailBlock(root,"Access door",new Vector3(.66f,.97f,depth*.50f),1.26f,1.75f,.09f,Slate);
                    Models.DetailBlock(root,"Vent",new Vector3(-1.07f,1.50f,depth*.50f),.93f,.52f,.09f,"A5ADA2");
                    Models.Glow(root,"Switch cabinet lamp",new Vector3(.67f,1.99f,depth*.53f),new Vector3(.27f,.10f,.12f),"ACDFBA",.56f);
                    break;
                case 30:
                    Models.DetailBlock(root,"Cable panel",new Vector3(0,.97f,depth*.50f),width*.86f,1.13f,.073f,Slate);
                    for(int cell=-1;cell<=1;cell++)
                    {
                        Models.Detail(root,"Port collar","insulator",new Vector3(cell*.86f,.83f,depth*.55f),
                            new Vector3(.23f,.27f,.23f),Steel);
                        Models.Glow(root,"Status strip",new Vector3(cell*.86f,1.27f,depth*.55f),new Vector3(.28f,.085f,.053f),"A8DEC1",.56f);
                    }
                    break;
                case 31:
                    Models.DetailBlock(root,"Lift tower",new Vector3(-1.08f,1.64f,0),.44f,2.78f,.51f,Slate);
                    Models.DetailBlock(root,"Hoist arm",new Vector3(.03f,2.71f,0),width*.91f,.38f,.31f,Amber);
                    Models.DetailBlock(root,"Cable",new Vector3(1.44f,2.09f,0),.052f,.90f,.059f,Steel);
                    Models.Detail(root,"Hook casing","grip",new Vector3(1.44f,1.65f,0),new Vector3(.23f,.28f,.20f),Slate);
                    break;
            }
        }

        public static void BuildDam(Transform root)
        {
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*49.1f;
                Models.DetailBlock(root,"Spillway water",new Vector3(x,-.57f,0),6.2f,.17f,97,"35657C",shadows:false);
                Models.DetailBlock(root,"Retaining wall",new Vector3(side*46.2f,-.21f,0),.55f,.80f,92,"8799A0");
                Models.DetailBlock(root,"Outer rail",new Vector3(side*46.24f,.56f,0),.10f,.12f,92,"59696D");
                for(int z=-40;z<=40;z+=8)
                {
                    Models.DetailBlock(root,"Water wake",new Vector3(x+side*.75f,-.477f,z),
                        .11f,.016f,5.75f,"588BA3",shadows:false);
                    Models.Glow(root,"Spillway marker",new Vector3(side*45.4f,.12f,z),
                        new Vector3(.28f,.18f,.34f),"9AE2F0",.75f);
                }
            }
        }

        public static void DetailDamCover(Transform root,int kind,float width,float depth,float height)
        {
            switch(kind)
            {
                case 24:
                    Models.DetailBlock(root,"Pump door frame",new Vector3(-1.28f,1.10f,depth*.50f),1.02f,1.92f,.12f,"40556A");
                    for(int i=0;i<2;i++)
                    {
                        Transform cap=Models.Part(root,"Pump rotor","turbine",new Vector3(-.12f+i*1.14f,1.54f,depth*.52f),
                            new Vector3(1,.18f,1),"B0C7CA");
                        cap.localRotation=Quaternion.Euler(90,0,0);
                    }
                    Models.DetailBlock(root,"Pump enclosure",new Vector3(0,height+.075f,0),width+.24f,.21f,depth+.2f,"8DA8AF");
                    break;
                case 25:
                    Models.Detail(root,"Control roof","cowl",new Vector3(0,height+.155f,0),
                        new Vector3(width+.19f,.32f,depth+.21f),"748D9E");
                    Models.DetailBlock(root,"Control door",new Vector3(-.97f,1.04f,depth*.50f),.91f,1.76f,.09f,"354E64");
                    Models.DetailBlock(root,"Touch panel recess",new Vector3(.76f,1.37f,depth*.5f),1.36f,.61f,.09f,"243C4E");
                    Models.Glow(root,"Water level display",new Vector3(.76f,1.42f,depth*.531f),
                        new Vector3(.99f,.29f,.07f),"92DCCC",.60f);
                    break;
                case 26:
                    Models.DetailBlock(root,"Divider cap",new Vector3(0,height,0),width,.18f,depth*.85f,"A5ACAA");
                    for(int i=-2;i<=2;i++)
                        Models.DetailBlock(root,"High water stripe",new Vector3(i*.88f,.72f,depth*.51f),
                            .42f,.13f,.043f,i%2==0?"EEC379":"566974");
                    break;
                case 27:
                    Models.DetailBlock(root,"Tower roof",new Vector3(0,height+.12f,0),width+.24f,.23f,depth+.19f,"B4A78B");
                    Models.DetailBlock(root,"Observation recess",new Vector3(0,2.0f,depth*.50f),width*.77f,.60f,.10f,"374F61");
                    Models.DetailBlock(root,"Roof mast",new Vector3(.74f,height+.66f,-.62f),.10f,1.23f,.10f,"637D86");
                    Models.Glow(root,"Inspections signal",new Vector3(.74f,height+1.23f,-.62f),
                        new Vector3(.20f,.22f,.20f),"FFC392",.78f);
                    break;
            }
        }
    }
}
