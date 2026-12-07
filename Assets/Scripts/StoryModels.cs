using UnityEngine;

namespace Zone04
{
    internal static class StoryModels
    {
        private const string Metal="405561", Edges="91A9AA", Light="A3F2CF", Amber="FFBD65";

        public static Transform BuildSite(Transform parent,Vector3 position,SignalMission.SiteModel kind)
        {
            Transform root=Models.Node(parent,kind.ToString(),position);
            switch(kind)
            {
                case SignalMission.SiteModel.Cache:
                    Box(root,"Battery case",0,.34f,0,1.15f,.63f,.73f,Metal);
                    Box(root,"Padded lid",0,.67f,0,1.18f,.15f,.77f,Edges);
                    for(int side=-1;side<=1;side+=2)
                        Box(root,"Latch",side*.30f,.58f,.39f,.12f,.18f,.05f,Amber);
                    break;
                case SignalMission.SiteModel.Relay:
                    Console(root);
                    Box(root,"Antenna mast",0,1.75f,-.21f,.13f,2.38f,.13f,Edges);
                    Box(root,"Antenna crossbar",0,2.82f,-.21f,1.11f,.07f,.06f,Edges);
                    Box(root,"Antenna crossbar",0,2.48f,-.21f,.74f,.06f,.06f,Edges);
                    Models.Glow(root,"Transmission indicator",new Vector3(0,3,-.21f),new Vector3(.16f,.16f,.16f),Light,.66f);
                    break;
                case SignalMission.SiteModel.Terminal:
                    Console(root);
                    Box(root,"Information hood",0,1.33f,0,1.01f,.14f,.63f,Edges);
                    break;
                case SignalMission.SiteModel.Landing:
                    for(int i=0;i<4;i++)
                    {
                        float angle=i*Mathf.PI/2;
                        Transform edge=Models.Node(root,"Landing light",new Vector3(Mathf.Cos(angle)*2.1f,0,Mathf.Sin(angle)*2.1f));
                        Lamp(edge,Amber);
                    }
                    Box(root,"Landing mark",0,.034f,0,1.48f,.035f,.14f,Light);
                    Box(root,"Landing mark",0,.034f,0,.14f,.035f,1.48f,Light);
                    break;
                case SignalMission.SiteModel.Hospital:
                case SignalMission.SiteModel.Shelter:
                    bool hospital=kind==SignalMission.SiteModel.Hospital;
                    Box(root,"Recessed doorway",0,1.17f,-.38f,2.25f,2.27f,.85f,Metal);
                    Box(root,"Door",0,.94f,.065f,1.14f,1.82f,.12f,hospital?"B3C5BF":"617984");
                    Box(root,"Overhang",0,2.27f,-.21f,2.45f,.22f,1.29f,Edges);
                    if(hospital) Cross(root,0,1.55f,.143f);
                    else Box(root,"Lock indicator",.71f,1.28f,.10f,.18f,.21f,.11f,Amber);
                    break;
                case SignalMission.SiteModel.Generator:
                    Box(root,"Skids",0,.14f,0,1.81f,.24f,1.19f,Metal);
                    Box(root,"Generator housing",0,.72f,0,1.65f,.94f,1.07f,"CA9B56");
                    for(int i=-2;i<=2;i++)
                        Box(root,"Cooling vent",i*.18f-.23f,.72f,.55f,.085f,.39f,.05f,Metal);
                    Box(root,"Voltmeter",.53f,.86f,.55f,.24f,.20f,.05f,Light);
                    Box(root,"Exhaust",.55f,1.27f,-.32f,.14f,.43f,.14f,Metal);
                    break;
                case SignalMission.SiteModel.Ambulance:
                    Ambulance(root);
                    break;
                case SignalMission.SiteModel.Checkpoint:
                case SignalMission.SiteModel.Gate:
                    for(int side=-1;side<=1;side+=2)
                    {
                        Box(root,"Gate support",0,1.42f,side*1.72f,.42f,2.80f,.37f,Metal);
                        Box(root,"Reflective panel",-.23f,.98f,side*1.72f,.045f,.45f,.24f,Amber);
                    }
                    Box(root,"Crossbeam",0,2.76f,0,.38f,.26f,3.8f,Edges);
                    Box(root,"Clearance light",-.21f,2.73f,0,.07f,.11f,.87f,Light);
                    if(kind==SignalMission.SiteModel.Gate)
                    {
                        Transform arm=Models.Node(root,"Barrier arm",new Vector3(0,1.30f,-1.62f));
                        Box(arm,"Barrier beam",0,0,1.51f,.24f,.20f,3.15f,"9C5362");
                        for(int i=1;i<=5;i++) Box(arm,"Hazard panel",-.124f,0,i*.53f,.035f,.15f,.27f,Amber);
                    }
                    break;
                case SignalMission.SiteModel.Beacon:
                    Console(root);
                    Lamp(Models.Node(root,"Runway light",new Vector3(.94f,0,.62f)),Light);
                    Lamp(Models.Node(root,"Runway light",new Vector3(-.94f,0,.62f)),Light);
                    break;
                case SignalMission.SiteModel.Aircraft:
                    Aircraft(root);
                    break;
            }
            return root;
        }

        public static Transform BuildRunwayLights(Transform parent)
        {
            Transform root=Models.Node(parent,"Runway lighting",new Vector3(0,0,34));
            for(int x=22;x<=43;x+=3)
            for(int side=-1;side<=1;side+=2)
            {
                Transform fixture=Models.Node(root,"Runway fixture",new Vector3(x,0,side*3.35f));
                Lamp(fixture,x>=40?Amber:Light);
            }
            root.gameObject.SetActive(false);
            return root;
        }

        public static Transform BuildRecorder(Transform parent,Vector3 position)
        {
            Transform root=Models.Node(parent,"Radio recorder",position+Vector3.up*.29f);
            Box(root,"Radio housing",0,0,0,.50f,.46f,.31f,Metal);
            Box(root,"Display",-.06f,.096f,.16f,.24f,.12f,.034f,Light);
            Box(root,"Speaker",.14f,-.075f,.16f,.13f,.10f,.034f,Edges);
            Box(root,"Antenna",.19f,.32f,-.05f,.036f,.34f,.036f,Edges);
            return root;
        }

        private static void Console(Transform root)
        {
            Box(root,"Base",0,.10f,0,1.13f,.18f,.78f,Edges);
            Models.Detail(root,"Electronics","cowl",new Vector3(0,.61f,0),new Vector3(.89f,1.08f,.60f),Metal);
            Models.DetailBlock(root,"Console reflector",new Vector3(.27f,.335f,.292f),.122f,.090f,.024f,Amber,shadows:false);
            Box(root,"Display",0,.93f,.31f,.62f,.25f,.055f,Light);
            Box(root,"Controls",0,.65f,.33f,.54f,.096f,.05f,Edges);
        }

        private static void Lamp(Transform root,string color)
        {
            Models.Detail(root,"Lamp bracket","barrel",new Vector3(0,.15f,0),new Vector3(.37f,.29f,.37f),Metal);
            Models.VisualOnly(Models.Part(root,"Lamp lens","helmet",new Vector3(0,.32f,0),new Vector3(.26f,.17f,.26f),color,.64f));
        }

        private static void Ambulance(Transform root)
        {
            Box(root,"Chassis",0,.54f,0,3.22f,.33f,1.37f,Metal);
            Box(root,"Medical cabin",-.42f,1.21f,0,2.13f,1.48f,1.48f,"D6E4DA");
            Box(root,"Driver cab",1.06f,.98f,0,1.08f,1.04f,1.30f,"B7C7C4");
            Box(root,"Windscreen",1.61f,1.26f,0,.06f,.35f,1.10f,"385767");
            Box(root,"Emergency light bar",.28f,2.00f,0,.19f,.11f,1.21f,"FF9781");
            for(int side=-1;side<=1;side+=2)
            {
                float z=side*.755f;
                Box(root,"Visibility stripe",-.42f,.92f,z,2.07f,.15f,.052f,"E8765C");
                Cross(root,-.45f,1.43f,z);
                for(int wheel=-1;wheel<=1;wheel+=2)
                    Models.Wheel(root,new Vector3(wheel*1.03f,.32f,side*.67f),.61f,.21f);
            }
        }

        private static void Aircraft(Transform root)
        {
            root.localRotation=Quaternion.Euler(0,90,0);
            Transform body=Models.Part(root,"Fuselage","barrel",new Vector3(0,1.39f,0),new Vector3(2.40f,6.53f,2.14f),"A1B8B8");
            body.localRotation=Quaternion.Euler(90,0,0);
            Box(root,"Wing",0,1.76f,.30f,9.24f,.23f,1.69f,"8FA4AB");
            Box(root,"Tailplane",0,1.85f,-2.70f,3.05f,.19f,.78f,Edges);
            Box(root,"Tail fin",0,2.33f,-2.73f,.22f,1.19f,.84f,Metal);
            Box(root,"Cockpit glazing",0,1.90f,2.97f,1.71f,.49f,.31f,"41596D");
            Box(root,"Boarding ramp",0,.44f,-3.45f,1.56f,.26f,1.70f,Metal);
            for(int side=-1;side<=1;side+=2)
            {
                Box(root,"Engine nacelle",side*2.7f,1.66f,.71f,.83f,.80f,2.01f,Metal);
                Box(root,"Propeller",side*2.7f,1.66f,1.76f,.11f,1.43f,.072f,Edges);
                Box(root,"Wing light",side*4.55f,1.76f,.53f,.18f,.27f,.40f,side<0?"F48D77":Light);
            }
        }

        private static void Cross(Transform root,float x,float y,float z)
        {
            Box(root,"Medical cross",x,y,z,.35f,.105f,.054f,"DC6858");
            Box(root,"Medical cross",x,y,z,.105f,.35f,.057f,"DC6858");
        }

        private static Transform Box(Transform root,string name,float x,float y,float z,
            float w,float h,float d,string color) => Models.Block(root,name,new Vector3(x,y,z),w,h,d,color);
    }
}
