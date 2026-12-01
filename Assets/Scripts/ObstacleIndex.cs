using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zone04
{
    internal sealed class ObstacleIndex
    {
        private const int Side=12;
        private const float CellWidth=2*QuarantineMap.Edge/Side;
        private readonly List<Rect> areas=new();
        private readonly List<int>[] cells=new List<int>[Side*Side];
        private int[] visited=new int[64];
        private int query;

        public IReadOnlyList<Rect> Areas => areas;

        private static int Cell(float coordinate) =>
            Math.Clamp((int)((coordinate+QuarantineMap.Edge)/CellWidth),0,Side-1);

        public void Add(Rect area)
        {
            int index=areas.Count;
            areas.Add(area);
            if(index==visited.Length) Array.Resize(ref visited,visited.Length*2);
            int minX=Cell(area.xMin),maxX=Cell(area.xMax);
            int minY=Cell(area.yMin),maxY=Cell(area.yMax);
            for(int y=minY;y<=maxY;y++)
            for(int x=minX;x<=maxX;x++)
                (cells[y*Side+x]??=new List<int>(4)).Add(index);
        }

        public bool Contains(Vector2 point,float margin)
        {
            int minX=Cell(point.x-margin),maxX=Cell(point.x+margin);
            int minY=Cell(point.y-margin),maxY=Cell(point.y+margin);
            for(int y=minY;y<=maxY;y++)
            for(int x=minX;x<=maxX;x++)
            {
                List<int> contents=cells[y*Side+x];
                if(contents==null) continue;
                foreach(int index in contents)
                    if(Expand(areas[index],margin).Contains(point)) return true;
            }
            return false;
        }

        public float FirstImpact(Vector2 a,Vector2 b,float radius)
        {
            int minX=Cell(Math.Min(a.x,b.x)-radius),maxX=Cell(Math.Max(a.x,b.x)+radius);
            int minY=Cell(Math.Min(a.y,b.y)-radius),maxY=Cell(Math.Max(a.y,b.y)+radius);
            Vector2 delta=b-a;
            float best=float.PositiveInfinity;

            // Broad diagonal queries can cover most of the arena.
            if((maxX-minX+1)*(maxY-minY+1)>36)
            {
                foreach(Rect area in areas)
                {
                    best=Math.Min(best,Trace(Expand(area,radius),a,delta));
                    if(best==0) break;
                }
                return best;
            }

            if(query==int.MaxValue)
            {
                Array.Clear(visited,0,visited.Length);
                query=0;
            }
            int stamp=++query;
            for(int y=minY;y<=maxY;y++)
            for(int x=minX;x<=maxX;x++)
            {
                List<int> contents=cells[y*Side+x];
                if(contents==null) continue;
                foreach(int index in contents)
                {
                    if(visited[index]==stamp) continue;
                    visited[index]=stamp;
                    best=Math.Min(best,Trace(Expand(areas[index],radius),a,delta));
                    if(best==0) return 0;
                }
            }
            return best;
        }

        internal static Rect Expand(Rect r,float margin) =>
            Rect.MinMaxRect(r.xMin-margin,r.yMin-margin,r.xMax+margin,r.yMax+margin);

        internal static float Trace(Rect r,Vector2 a,Vector2 delta) =>
            CollisionMath.Box(a.x,a.y,delta.x,delta.y,r.xMin,r.yMin,r.xMax,r.yMax);
    }
}
