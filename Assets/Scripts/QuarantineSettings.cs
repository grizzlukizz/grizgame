using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly int[] FrameLimits={60,120,-1};
        private static readonly Color CrosshairLime=Models.Tint("B8FA77");
        private static readonly Color CrosshairEdge=Models.Tint("18212E");
        private ScreenState settingsBack;
        private int frameLimitIndex;
        private bool reducedFlashes, highContrast;

        private void LoadDisplayOptions()
        {
            frameLimitIndex=Mathf.Clamp(PlayerPrefs.GetInt("Zone04.FrameLimit",1),0,FrameLimits.Length-1);
            reducedFlashes=PlayerPrefs.GetInt("Zone04.ReducedFlashes",0)==1;
            highContrast=PlayerPrefs.GetInt("Zone04.Contrast",0)==1;
            ApplyFrameLimit();
        }

        private void ApplyFrameLimit()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=FrameLimits[frameLimitIndex];
        }

        private void OpenSettings()
        {
            settingsBack=state;
            state=ScreenState.Settings;
        }

        private bool SettingButton(Rect bounds,string label,bool enabled,string key)
        {
            if(!GUI.Button(bounds,label+(enabled?" · Вкл.":" · Выкл."),button))
                return enabled;
            PlayerPrefs.SetInt(key,enabled?0:1);
            PlayerPrefs.Save();
            return !enabled;
        }

        private void DrawSettings(float w,float h)
        {
            float x=w/2-272,y=h/2-215;
            Panel(new Rect(x,y,544,430),Mint);
            GUI.Label(new Rect(x+24,y+17,496,74),"Настройки",headline);
            string display=Screen.fullScreenMode==FullScreenMode.Windowed?"Оконный":"Полноэкранный";
            if(GUI.Button(new Rect(x+26,y+106,492,42),"Режим экрана · "+display,button))
                SetDisplay(Screen.fullScreenMode==FullScreenMode.Windowed);

            string limit=FrameLimits[frameLimitIndex]>0?FrameLimits[frameLimitIndex]+" к/с":"Без лимита";
            if(GUI.Button(new Rect(x+26,y+157,492,42),"Ограничение кадров · "+limit,button))
            {
                frameLimitIndex=(frameLimitIndex+1)%FrameLimits.Length;
                ApplyFrameLimit();
                PlayerPrefs.SetInt("Zone04.FrameLimit",frameLimitIndex);
                PlayerPrefs.Save();
            }
            showMap=SettingButton(new Rect(x+26,y+208,238,42),"Мини-карта",showMap,"Zone04.Map");
            highContrast=SettingButton(new Rect(x+280,y+208,238,42),"Контрастный прицел",highContrast,"Zone04.Contrast");
            reducedFlashes=SettingButton(new Rect(x+26,y+259,492,42),
                "Приглушить вспышки",reducedFlashes,"Zone04.ReducedFlashes");

            GUI.Label(new Rect(x+26,y+317,144,28),$"Громкость {volume:P0}",small);
            float changed=GUI.HorizontalSlider(new Rect(x+190,y+325,328,22),volume,0,1);
            if(!Mathf.Approximately(volume,changed))
            {
                volume=changed;
                PlayerPrefs.SetFloat("Zone04.Volume",volume);
                PlayerPrefs.Save();
            }
            if(GUI.Button(new Rect(x+26,y+367,492,42),"Назад · Esc",button))
                state=settingsBack;
        }

        private void DrawCrosshair(float scale)
        {
            Vector2 at=new(Input.mousePosition.x/scale,(Screen.height-Input.mousePosition.y)/scale);
            Color color=highContrast?CrosshairLime:Pale;
            Fill(new Rect(at.x-12,at.y-2,9,4),CrosshairEdge);
            Fill(new Rect(at.x+3,at.y-2,9,4),CrosshairEdge);
            Fill(new Rect(at.x-2,at.y-12,4,9),CrosshairEdge);
            Fill(new Rect(at.x-2,at.y+3,4,9),CrosshairEdge);
            Fill(new Rect(at.x-11,at.y-1,7,2),color);
            Fill(new Rect(at.x+4,at.y-1,7,2),color);
            Fill(new Rect(at.x-1,at.y-11,2,7),color);
            Fill(new Rect(at.x-1,at.y+4,2,7),color);
            if(elapsed<hitMarkerUntil)
                Fill(new Rect(at.x-2,at.y-2,4,4),hitMarkerColor);
        }
    }
}
