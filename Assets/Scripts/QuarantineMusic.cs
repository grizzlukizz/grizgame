using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private static readonly string[] ScoreNames={"music_base","music_action","music_peak","music_rain"};
        private readonly AudioSource[] score=new AudioSource[ScoreNames.Length];
        private bool scoreLoaded;
        private float musicVolume;

        private void UpdateScore()
        {
            if(!scoreLoaded && musicVolume>0) StartScore();
            if(!scoreLoaded) return;

            bool playing=state==ScreenState.Playing;
            float rain=(playing?1:.40f)*weather.Rain;
            bool defense=playing && (watch!=null && watch.IsHolding || story!=null && story.Current.Seconds>0 ||
                extraction!=null && extraction.Open);
            float danger=playing?Mathf.Clamp01((enemies.Count+(defense?5:0))/15f):0;
            float climax=defense?Mathf.Lerp(.30f,.85f,danger):danger*danger*.35f;
            float bed=(state is ScreenState.Title or ScreenState.Briefing or ScreenState.Gear)?.76f:playing?.66f:.39f;
            FadeScore(0,bed*(1-rain));
            FadeScore(1,danger*Mathf.Lerp(.64f,.52f,rain));
            FadeScore(2,climax*.64f);
            FadeScore(3,bed*rain);
        }

        private void StartScore()
        {
            scoreLoaded=true;
            for(int i=0;i<score.Length;i++)
            {
                AudioClip clip=GetSound(ScoreNames[i]);
                if(clip==null) continue;
                AudioSource source=score[i]=view.gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.clip=clip;
                source.loop=true;
                source.volume=0;
            }
            double start=AudioSettings.dspTime+.16;
            foreach(AudioSource source in score)
                if(source!=null) source.PlayScheduled(start);
        }

        private void FadeScore(int index,float level)
        {
            AudioSource source=score[index];
            if(source==null) return;
            source.volume=Mathf.MoveTowards(source.volume,musicVolume*level,Time.unscaledDeltaTime*.62f);
        }
    }
}
