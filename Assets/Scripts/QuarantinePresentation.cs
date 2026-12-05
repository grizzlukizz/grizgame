using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly (string Sky,string Sun,string Ambient,float Intensity,float Bearing,float Pitch)[] DistrictLight={
            ("334F5F","FFF1D3","A2ADB9",1.28f,-38,1),
            ("344F61","E0EEFA","859EB7",1.13f,-28,.96f),
            ("4F4051","FFDAB0","9D91A5",1.18f,-57,.92f),
            ("272F48","B8CDFF","8293B3",1.02f,-48,.89f),
            ("3B4D50","F8EABE","A6AB9E",1.21f,-34,1.04f),
            ("1F3649","C5EEFF","859DAE",1.12f,-61,.88f)
        };
        private static readonly (string Sky,string Sun,string Ambient,float Intensity,float Bearing,float Pitch) NightLight=
            ("25334A","C6DDFF","879CBB",1.06f,-50,.91f);
        private readonly AudioSource[] positionalVoices=new AudioSource[8];
        private int voiceCursor;
        private float playerStepReady,enemyStepReady;
        private bool rightFoot;
        private Light sun;
        private AudioSource ambience;

        private void ApplyDistrictLight()
        {
            var district=watch==null?DistrictLight[map.Layout.Palette]:NightLight;
            view.backgroundColor=Models.Tint(district.Sky);
            sun.color=Models.Tint(district.Sun);
            sun.intensity=district.Intensity;
            sun.shadows=drawShadows?LightShadows.Soft:LightShadows.None;
            sun.transform.rotation=Quaternion.Euler(47,district.Bearing,0);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=Models.Tint(district.Ambient);
            if(ambience!=null) ambience.pitch=district.Pitch;
            playerStepReady=enemyStepReady=0;
            rightFoot=false;
        }

        private AudioClip GetSound(string name)
        {
            if(!audioClips.TryGetValue(name,out AudioClip clip))
            {
                clip=GameAudio.Load(name);
                audioClips.Add(name,clip);
            }
            return clip;
        }

        private void UpdateAmbience()
        {
            if(ambience==null && ambienceVolume>0)
            {
                ambience=view.gameObject.AddComponent<AudioSource>();
                ambience.playOnAwake=false;
                ambience.clip=GetSound("district");
                ambience.loop=true;
                ambience.pitch=watch==null?DistrictLight[map.Layout.Palette].Pitch:NightLight.Pitch;
                ambience.volume=0;
                if(ambience.clip!=null) ambience.Play();
            }
            if(ambience==null) return;
            float target=ambienceVolume*(state==ScreenState.Playing?.50f:.28f);
            ambience.volume=Mathf.MoveTowards(ambience.volume,target,Time.unscaledDeltaTime*1.1f);
        }

        private void Footstep(bool playerOwned,Vector2 source,float distanceSquared)
        {
            if(distanceSquared<.000001f) return;
            if(playerOwned)
            {
                if(elapsed<playerStepReady) return;
                playerStepReady=elapsed+.31f/speed;
                rightFoot=!rightFoot;
                SoundAt(rightFoot?"step_a":"step_b",source,.25f);
            }
            else if(elapsed>=enemyStepReady && (source-position).sqrMagnitude<100)
            {
                enemyStepReady=elapsed+.29f;
                SoundAt("step_b",source,.28f,.83f);
            }
        }

        private void SoundAt(string name,Vector2 source,float gain,float pitch=1)
        {
            Vector2 offset=source-position;
            float volumeAt=volume*gain*Mathf.Clamp01(1-offset.magnitude/30);
            if(volumeAt<.02f) return;
            AudioClip clip=GetSound(name);
            if(clip==null) return;
            for(int i=0;i<positionalVoices.Length;i++)
            {
                int index=(voiceCursor+i)%positionalVoices.Length;
                AudioSource voice=positionalVoices[index];
                if(voice!=null && voice.isPlaying) continue;
                if(voice==null) voice=positionalVoices[index]=view.gameObject.AddComponent<AudioSource>();
                voice.pitch=pitch;
                voice.panStereo=Mathf.Clamp(offset.x/13,-.85f,.85f);
                voice.PlayOneShot(clip,volumeAt);
                voiceCursor=(index+1)%positionalVoices.Length;
                return;
            }
        }
    }
}
