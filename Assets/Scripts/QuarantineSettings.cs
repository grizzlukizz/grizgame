using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly int[] FrameLimits={60,120,-1,30};
        private static readonly string[] SettingsTabs={"Изображение","Звук","Управление"};
        private static readonly string[] ActionNames={"Рывок","Перезарядка","Действие и покупка","Подобрать припасы","Тактическая карта","Смена оружия","Полевой модуль"};
        private static readonly Color CrosshairLime=Models.Tint("B8FA77");
        private static readonly Color CrosshairEdge=Models.Tint("18212E");
        private readonly ActionBindings bindings=new();
        private ScreenState settingsBack;
        private int frameLimitIndex, settingsTab;
        private GameAction? bindingAction;
        private bool invalidBinding, reducedFlashes, highContrast, cameraLead, drawShadows;
        private float ambienceVolume;

        private bool ActionPressed(GameAction action) => Input.GetKeyDown(bindings[action]);
        private string ActionKey(GameAction action) => bindings[action] switch {
            KeyCode.Space=>"Пробел", KeyCode.LeftShift=>"L Shift", KeyCode.RightShift=>"R Shift",
            KeyCode.LeftControl=>"L Ctrl", KeyCode.RightControl=>"R Ctrl", var key=>key.ToString()
        };

        private void LoadDisplayOptions()
        {
            frameLimitIndex=Mathf.Clamp(PlayerPrefs.GetInt("Zone04.FrameLimit",1),0,FrameLimits.Length-1);
            reducedFlashes=PlayerPrefs.GetInt("Zone04.ReducedFlashes",0)==1;
            showWeather=PlayerPrefs.GetInt("Zone04.RainOverlay",1)==1;
            highContrast=PlayerPrefs.GetInt("Zone04.Contrast",0)==1;
            cameraLead=PlayerPrefs.GetInt("Zone04.CameraLead",1)==1;
            drawShadows=PlayerPrefs.GetInt("Zone04.Shadows",1)==1;
            ambienceVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("Zone04.Ambience",.28f));
            musicVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("Zone04.Music",.44f));
            for(int i=0;i<bindings.Count;i++)
            {
                var action=(GameAction)i;
                string key="Zone04.Key."+action;
                if(PlayerPrefs.HasKey(key)) bindings.Assign(action,(KeyCode)PlayerPrefs.GetInt(key));
            }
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
            bindingAction=null;
            invalidBinding=false;
        }

        private void CloseSettings()
        {
            if(bindingAction.HasValue)
            {
                bindingAction=null;
                invalidBinding=false;
                return;
            }
            state=settingsBack;
        }

        private void SaveBindings()
        {
            for(int i=0;i<bindings.Count;i++)
            {
                var action=(GameAction)i;
                PlayerPrefs.SetInt("Zone04.Key."+action,(int)bindings[action]);
            }
            PlayerPrefs.Save();
        }

        private bool SettingButton(Rect bounds,string label,bool enabled,string key)
        {
            if(!GUI.Button(bounds,label+(enabled?" · Вкл.":" · Выкл."),button)) return enabled;
            PlayerPrefs.SetInt(key,enabled?0:1);
            PlayerPrefs.Save();
            return !enabled;
        }

        private void DrawSettings(float w,float h)
        {
            float x=w/2-304,y=h/2-279;
            Panel(new Rect(x,y,608,558),Mint);
            GUI.Label(new Rect(x+24,y+17,560,74),"Настройки",headline);
            for(int i=0;i<SettingsTabs.Length;i++)
            {
                Color previous=GUI.color;
                if(i==settingsTab) GUI.color=Mint;
                if(GUI.Button(new Rect(x+26+i*188,y+105,180,40),SettingsTabs[i],button))
                {
                    settingsTab=i;
                    bindingAction=null;
                    invalidBinding=false;
                }
                GUI.color=previous;
            }
            if(settingsTab==0) DrawVideoOptions(x,y);
            else if(settingsTab==1) DrawSoundOptions(x,y);
            else DrawControlOptions(x,y);
            if(GUI.Button(new Rect(x+26,y+492,556,42),bindingAction.HasValue?"Отменить назначение · Esc":"Назад · Esc",button))
                CloseSettings();
        }

        private void DrawVideoOptions(float x,float y)
        {
            string display=Screen.fullScreenMode==FullScreenMode.Windowed?"Оконный":"Полноэкранный";
            if(GUI.Button(new Rect(x+26,y+169,556,42),"Режим экрана · "+display,button))
                SetDisplay(Screen.fullScreenMode==FullScreenMode.Windowed);
            string limit=FrameLimits[frameLimitIndex]>0?FrameLimits[frameLimitIndex]+" к/с":"Без лимита";
            if(GUI.Button(new Rect(x+26,y+220,556,42),"Ограничение кадров · "+limit,button))
            {
                frameLimitIndex=(frameLimitIndex+1)%FrameLimits.Length;
                ApplyFrameLimit();
                PlayerPrefs.SetInt("Zone04.FrameLimit",frameLimitIndex);
                PlayerPrefs.Save();
            }
            showMap=SettingButton(new Rect(x+26,y+271,272,42),"Мини-карта",showMap,"Zone04.Map");
            highContrast=SettingButton(new Rect(x+310,y+271,272,42),"Контрастный прицел",highContrast,"Zone04.Contrast");
            reducedFlashes=SettingButton(new Rect(x+26,y+322,272,42),"Приглушить вспышки",reducedFlashes,"Zone04.ReducedFlashes");
            bool shadows=SettingButton(new Rect(x+310,y+322,272,42),"Динамические тени",drawShadows,"Zone04.Shadows");
            if(shadows!=drawShadows)
            {
                drawShadows=shadows;
                sun.shadows=shadows?LightShadows.Soft:LightShadows.None;
            }
            cameraLead=SettingButton(new Rect(x+26,y+373,556,42),"Смещение камеры к курсору",cameraLead,"Zone04.CameraLead");
            showWeather=SettingButton(new Rect(x+26,y+424,556,42),"Капли дождя на экране",showWeather,"Zone04.RainOverlay");
        }

        private void DrawSoundOptions(float x,float y)
        {
            volume=VolumeSlider(x,y+183,"Выстрелы и эффекты",volume,"Zone04.Volume");
            ambienceVolume=VolumeSlider(x,y+245,"Фон района",ambienceVolume,"Zone04.Ambience");
            musicVolume=VolumeSlider(x,y+307,"Музыка",musicVolume,"Zone04.Music");
        }

        private float VolumeSlider(float x,float y,string title,float previous,string key)
        {
            GUI.Label(new Rect(x+26,y,244,28),$"{title} · {previous:P0}",small);
            float changed=GUI.HorizontalSlider(new Rect(x+276,y+8,302,22),previous,0,1);
            if(Mathf.Approximately(previous,changed)) return previous;
            PlayerPrefs.SetFloat(key,changed);
            PlayerPrefs.Save();
            return changed;
        }

        private void DrawControlOptions(float x,float y)
        {
            Event current=Event.current;
            if(bindingAction.HasValue && current.type==EventType.KeyDown && current.keyCode!=KeyCode.None)
            {
                invalidBinding=!bindings.Assign(bindingAction.Value,current.keyCode);
                if(!invalidBinding)
                {
                    bindingAction=null;
                    SaveBindings();
                }
                current.Use();
            }
            for(int i=0;i<bindings.Count;i++)
            {
                var action=(GameAction)i;
                float row=y+157+i*36;
                GUI.Label(new Rect(x+28,row+5,352,29),ActionNames[i],small);
                if(GUI.Button(new Rect(x+391,row,191,32),bindingAction==action?"Нажми клавишу":ActionKey(action),button))
                {
                    bindingAction=action;
                    invalidBinding=false;
                }
            }
            if(GUI.Button(new Rect(x+26,y+424,205,40),"Сбросить клавиши",button))
            {
                bindings.Reset();
                bindingAction=null;
                invalidBinding=false;
                SaveBindings();
            }
            string hint=invalidBinding?"Выбери другую клавишу":bindingAction.HasValue?"Буква, пробел, Shift или Ctrl":"WASD или стрелки · движение";
            GUI.Label(new Rect(x+244,y+431,338,31),hint,small);
        }

        private void DrawCrosshair(float scale)
        {
            Vector2 at=new(Input.mousePosition.x/scale,(Screen.height-Input.mousePosition.y)/scale);
            Color color=highContrast?CrosshairLime:reloadTimer>0 || Magazine==0?LowAmmo:Pale;
            float kick=Mathf.Round(recoil*(Weapons[ActiveWeapon].Pellets>1?5:3));
            Fill(new Rect(at.x-12-kick,at.y-2,9,4),CrosshairEdge);
            Fill(new Rect(at.x+3+kick,at.y-2,9,4),CrosshairEdge);
            Fill(new Rect(at.x-2,at.y-12-kick,4,9),CrosshairEdge);
            Fill(new Rect(at.x-2,at.y+3+kick,4,9),CrosshairEdge);
            Fill(new Rect(at.x-11-kick,at.y-1,7,2),color);
            Fill(new Rect(at.x+4+kick,at.y-1,7,2),color);
            Fill(new Rect(at.x-1,at.y-11-kick,2,7),color);
            Fill(new Rect(at.x-1,at.y+4+kick,2,7),color);
            if(elapsed<hitMarkerUntil)
            {
                Fill(new Rect(at.x-5,at.y-1,10,2),hitMarkerColor);
                Fill(new Rect(at.x-1,at.y-5,2,10),hitMarkerColor);
            }
        }
    }
}
