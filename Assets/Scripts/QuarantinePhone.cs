using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly Color PhoneColor=Models.Tint("E8A7FD");
        private PhoneSignal phoneSignal;
        private Vector2 phonePosition, phoneOutward;
        private GameObject phoneReadyLamp, phoneIdleLamp;

        private void SetupPhone()
        {
            phoneSignal=new PhoneSignal();
            (phonePosition,phoneOutward)=map.MountPhone();
            Transform stand=Models.Node(arenaContents,"Wall-mounted payphone",World(phonePosition));
            stand.rotation=Quaternion.Euler(0,Yaw(phoneOutward),0);
            Models.DetailBlock(stand,"Mounting back",new Vector3(0,1.21f,-.12f),.72f,1.16f,.16f,"344C63");
            Models.DetailBlock(stand,"Cabinet",new Vector3(0,1.20f,0),.66f,.95f,.28f,"687C99");
            Models.DetailBlock(stand,"Receiver",new Vector3(-.225f,1.28f,.16f),.14f,.58f,.09f,"273349");
            foreach(float y in new[]{1.06f,1.49f})
                Models.DetailBlock(stand,"Receiver end",new Vector3(-.225f,y,.19f),.18f,.16f,.11f,"26394D");
            Models.DetailBlock(stand,"Keypad",new Vector3(.093f,1.22f,.15f),.28f,.38f,.05f,"3B5065");
            for(int row=0;row<4;row++)
            for(int column=0;column<3;column++)
                Models.DetailBlock(stand,"Key",new Vector3(.023f+column*.069f,1.33f-row*.071f,.178f),
                    .044f,.043f,.025f,"C4D2CD");
            Transform cable=Models.Part(stand,"Receiver cord","tire",new Vector3(-.142f,.93f,.196f),
                new Vector3(.218f,.28f,.038f),"283848");
            cable.localRotation=Quaternion.Euler(0,0,16);
            Models.DetailBlock(stand,"Coin slot",new Vector3(.247f,1.46f,.156f),.072f,.178f,.046f,"BDC4AC");
            Models.DetailBlock(stand,"Coin return",new Vector3(.079f,.92f,.15f),.22f,.09f,.04f,"313B58");
            phoneReadyLamp=Models.Block(stand,"Incoming call",new Vector3(0,1.80f,.04f),
                .44f,.09f,.22f,"FFA9FA").gameObject;
            phoneIdleLamp=Models.Block(stand,"Idle lamp",new Vector3(0,1.80f,.04f),
                .44f,.09f,.22f,"49627D").gameObject;
            RefreshPhone();
        }

        private void RefreshPhone()
        {
            bool ready=phoneSignal.Ready(wave);
            phoneReadyLamp.SetActive(ready);
            phoneIdleLamp.SetActive(!ready);
        }

        private bool NearPhone()
        {
            Vector2 delta=position-phonePosition;
            if(delta.sqrMagnitude>2.15f*2.15f || Vector2.Dot(delta,phoneOutward)<.23f) return false;
            return map.FirstCover(position,phonePosition+phoneOutward*.37f)>=1;
        }

        private string PhoneHint()
        {
            if(phoneSignal.Ready(wave))
                return ActionKey(GameAction.Use)+"  Ответить · тебе +14% урона, зомби +10% скорости и +8% урона";
            if(story!=null && phoneSignal.Calls>0)
                return "Таксофон · звонок принят";
            return "Таксофон · следующий звонок на волне "+phoneSignal.NextWave(wave);
        }

        private void AnswerPhone()
        {
            if(!phoneSignal.TryAnswer(wave))
            {
                Announce(PhoneHint());
                return;
            }
            RefreshPhone();
            Sound("call");
            Announce($"Боец и зомби усилены · рикошет {phoneSignal.RicochetPercent}%");
        }

        private void DrawPhoneSign(float scale)
        {
            bool ready=phoneSignal.Ready(wave);
            if((position-phonePosition).sqrMagnitude>(ready?170:36)) return;
            Vector2 p=Project(phonePosition,2.08f,scale);
            string label=ready?"ТАКСОФОН ЗВОНИТ":"Таксофон";
            var rect=new Rect(p.x-85,p.y-11,170,24);
            Fill(rect,new Color(.11f,.14f,.23f,.92f));
            if(ready) Fill(new Rect(rect.x,rect.y,3,rect.height),PhoneColor);
            GUI.Label(new Rect(rect.x+7,rect.y,rect.width-12,rect.height),label,small);
        }

        private void DrawPhoneOnMap(Rect area,float scale)
        {
            MarkMap(area,phonePosition,6*scale,phoneSignal.Ready(wave)?PhoneColor:Models.Tint("9D89B7"));
        }
    }
}
