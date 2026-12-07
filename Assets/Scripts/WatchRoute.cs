using System.Collections.Generic;
using UnityEngine;

namespace Zone04
{
    internal static class WatchRoute
    {
        public static Vector2 FindEvacuation(QuarantineMap map,Vector2 origin)
        {
            var path=new QuarantineNavigation(map,.53f);
            foreach(float clearance in new[]{3.72f,2.4f,.8f})
            {
                foreach(float distance in new[]{17f,12f,23f,8f})
                for(int i=0;i<36;i++)
                {
                    float angle=i*Mathf.PI/18;
                    Vector2 at=origin+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*distance;
                    if(!map.Blocked(at,clearance) && path.TryGuide(origin,at,.37f,out _)) return at;
                }
            }
            return origin;
        }

        public static bool TryBuild(QuarantineMap map,Vector2[] points)
        {
            var candidates=new List<Vector2>();
            for(int y=-40;y<=40;y+=4)
            for(int x=-40;x<=40;x+=4)
                if(x*x+y*y>=240) candidates.Add(new Vector2(x,y));

            var random=new System.Random(map.Layout.Seed ^ 0x54A26B);
            for(int i=candidates.Count-1;i>0;i--)
            {
                int next=random.Next(i+1);
                (candidates[i],candidates[next])=(candidates[next],candidates[i]);
            }
            var path=new QuarantineNavigation(map,.53f);
            for(int site=0;site<points.Length;site++)
            {
                bool battery=site==1 || site==2;
                if(!Pick(site,battery?1.4f:WatchMission.HoldRadius+.20f,13) &&
                    !Pick(site,battery?.75f:2.55f,8)) return false;
            }
            return true;

            bool Pick(int site,float clearance,float apart)
            {
                foreach(Vector2 candidate in candidates)
                {
                    if(map.Blocked(candidate,clearance)) continue;
                    bool separate=true;
                    for(int i=0;i<site;i++)
                        if((points[i]-candidate).sqrMagnitude<apart*apart) { separate=false; break; }
                    if(!separate || !path.TryGuide(Vector2.zero,candidate,.37f,out _)) continue;
                    points[site]=candidate;
                    return true;
                }
                return false;
            }
        }
    }
}
