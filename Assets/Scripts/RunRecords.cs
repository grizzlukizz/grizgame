using UnityEngine;

namespace Zone04
{
    internal static class RunRecords
    {
        public static string ArenaKey(bool generated,ArenaPreset preset,MatchMode mode,int difficulty)
        {
            string arena=generated?"generated":preset switch {ArenaPreset.Dam=>"dam",ArenaPreset.Freight=>"freight",ArenaPreset.Substation=>"substation",_=>"classic"};
            string rules=mode switch {MatchMode.NightWatch=>"watch",MatchMode.Evacuation=>"evacuation",_=>"survival"};
            return $"Zone04.Record.{arena}.{rules}.{difficulty}";
        }

        public static int ArenaBest(string key) => PlayerPrefs.GetInt(key);

        public static bool RecordArena(string key,bool timed,int result) =>
            timed?RecordTime(key,result):RecordHigh(key,result);

        public static (int Time,int Logs) ChapterBest(int chapter,int difficulty)
        {
            string key=$"Zone04.Record.chapter.{chapter}.{difficulty}";
            return (PlayerPrefs.GetInt(key+".time"),PlayerPrefs.GetInt(key+".logs"));
        }

        public static bool RecordChapter(int chapter,int difficulty,int seconds,int logs)
        {
            string key=$"Zone04.Record.chapter.{chapter}.{difficulty}";
            bool timeChanged=RecordTime(key+".time",seconds);
            bool logsChanged=RecordHigh(key+".logs",logs);
            return timeChanged || logsChanged;
        }

        private static bool RecordTime(string key,int seconds)
        {
            int previous=PlayerPrefs.GetInt(key);
            if(seconds<=0 || previous>0 && seconds>=previous) return false;
            PlayerPrefs.SetInt(key,seconds);
            return true;
        }

        private static bool RecordHigh(string key,int score)
        {
            if(score<=PlayerPrefs.GetInt(key)) return false;
            PlayerPrefs.SetInt(key,score);
            return true;
        }

        public static string FormatTime(int seconds) => $"{seconds/60:00}:{seconds%60:00}";
    }
}
