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
                    Models.VisualOnly(Models.Block(root,"Crosswalk stripe",at,width*.098f,.025f,.51f,"A9B6B7"));
                }
                Vector2 basePoint=new(x+width*.61f,z+width*.61f);
                if(map.Blocked(basePoint,.55f)) continue;
                Transform pole=Models.Node(root,"Street lamp",new Vector3(basePoint.x,0,basePoint.y));
                Models.Block(pole,"Lamp post",new Vector3(0,1.08f,0),.105f,2.18f,.12f,"506779");
                Models.Part(pole,"Lamp cowl","cowl",new Vector3(-.18f,2.16f,0),
                    new Vector3(.49f,.12f,.29f),"5D7180");
                Models.Glow(pole,"Lamp lens",new Vector3(-.23f,2.083f,0),new Vector3(.31f,.07f,.22f),"FFDFAB",.67f);
            }
        }

        public static void BuildDam(Transform root)
        {
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*49.1f;
                Models.VisualOnly(Models.Block(root,"Spillway water",new Vector3(x,-.57f,0),6.2f,.17f,97,"35657C"));
                Models.Block(root,"Retaining wall",new Vector3(side*46.2f,-.21f,0),.55f,.80f,92,"8799A0");
                Models.Block(root,"Outer rail",new Vector3(side*46.24f,.56f,0),.10f,.12f,92,"59696D");
                for(int z=-40;z<=40;z+=8)
                {
                    Models.VisualOnly(Models.Block(root,"Water wake",new Vector3(x+side*.75f,-.477f,z),
                        .11f,.016f,5.75f,"588BA3"));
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
                    Models.Block(root,"Pump door frame",new Vector3(-1.28f,1.10f,depth*.50f),1.02f,1.92f,.12f,"40556A");
                    for(int i=0;i<2;i++)
                    {
                        Transform cap=Models.Part(root,"Pump rotor","turbine",new Vector3(-.12f+i*1.14f,1.54f,depth*.52f),
                            new Vector3(1,.18f,1),"B0C7CA");
                        cap.localRotation=Quaternion.Euler(90,0,0);
                    }
                    Models.Block(root,"Pump enclosure",new Vector3(0,height+.075f,0),width+.24f,.21f,depth+.2f,"8DA8AF");
                    break;
                case 25:
                    Models.Part(root,"Control roof","cowl",new Vector3(0,height+.155f,0),
                        new Vector3(width+.19f,.32f,depth+.21f),"748D9E");
                    Models.Block(root,"Control door",new Vector3(-.97f,1.04f,depth*.50f),.91f,1.76f,.09f,"354E64");
                    Models.Block(root,"Touch panel recess",new Vector3(.76f,1.37f,depth*.5f),1.36f,.61f,.09f,"243C4E");
                    Models.Glow(root,"Water level display",new Vector3(.76f,1.42f,depth*.531f),
                        new Vector3(.99f,.29f,.07f),"92DCCC",.60f);
                    break;
                case 26:
                    Models.Block(root,"Divider cap",new Vector3(0,height,0),width,.18f,depth*.85f,"A5ACAA");
                    for(int i=-2;i<=2;i++)
                        Models.Block(root,"High water stripe",new Vector3(i*.88f,.72f,depth*.51f),
                            .42f,.13f,.043f,i%2==0?"EEC379":"566974");
                    break;
                case 27:
                    Models.Block(root,"Tower roof",new Vector3(0,height+.12f,0),width+.24f,.23f,depth+.19f,"B4A78B");
                    Models.Block(root,"Observation recess",new Vector3(0,2.0f,depth*.50f),width*.77f,.60f,.10f,"374F61");
                    Models.Block(root,"Roof mast",new Vector3(.74f,height+.66f,-.62f),.10f,1.23f,.10f,"637D86");
                    Models.Glow(root,"Inspections signal",new Vector3(.74f,height+1.23f,-.62f),
                        new Vector3(.20f,.22f,.20f),"FFC392",.78f);
                    break;
            }
        }
    }
}
