using System;
using UnityEngine;

namespace Zone04
{
    public sealed partial class Quarantine
    {
        private const float EnemyCellSize=4;
        private const int EnemyGridSide=23;
        private const float MaxEnemyRadius=.70f;
        private readonly Enemy[] enemyGrid=new Enemy[EnemyGridSide*EnemyGridSide];

        private static int EnemyCellCoordinate(float value) =>
            Mathf.Clamp((int)((value+QuarantineMap.Edge)/EnemyCellSize),0,EnemyGridSide-1);

        private static int EnemyCell(Vector2 at) =>
            EnemyCellCoordinate(at.y)*EnemyGridSide+EnemyCellCoordinate(at.x);

        private void ClearEnemyGrid() => Array.Clear(enemyGrid,0,enemyGrid.Length);

        private void AddToEnemyGrid(Enemy enemy,int cell)
        {
            // Preserve spawn order inside a cell when two targets have the same hit distance.
            Enemy previous=null;
            Enemy next=enemyGrid[cell];
            while(next!=null && next.SpawnOrder<enemy.SpawnOrder)
            {
                previous=next;
                next=next.NextInCell;
            }
            enemy.NextInCell=next;
            if(previous==null) enemyGrid[cell]=enemy;
            else previous.NextInCell=enemy;
        }

        private void RemoveFromEnemyGrid(Enemy enemy,int cell)
        {
            Enemy previous=null;
            for(Enemy item=enemyGrid[cell];item!=null;item=item.NextInCell)
            {
                if(item==enemy)
                {
                    if(previous==null) enemyGrid[cell]=item.NextInCell;
                    else previous.NextInCell=item.NextInCell;
                    enemy.NextInCell=null;
                    return;
                }
                previous=item;
            }
        }

        private void MoveInEnemyGrid(Enemy enemy,Vector2 previous)
        {
            int oldCell=EnemyCell(previous),newCell=EnemyCell(enemy.Position);
            if(oldCell==newCell) return;
            RemoveFromEnemyGrid(enemy,oldCell);
            AddToEnemyGrid(enemy,newCell);
        }

        private bool EnemyNear(Vector2 point,float radius)
        {
            int left=EnemyCellCoordinate(point.x-radius),right=EnemyCellCoordinate(point.x+radius);
            int bottom=EnemyCellCoordinate(point.y-radius),top=EnemyCellCoordinate(point.y+radius);
            float limit=radius*radius;
            for(int y=bottom;y<=top;y++)
            for(int x=left;x<=right;x++)
            for(Enemy enemy=enemyGrid[y*EnemyGridSide+x];enemy!=null;enemy=enemy.NextInCell)
                if((enemy.Position-point).sqrMagnitude<limit) return true;
            return false;
        }

        private Enemy FindEnemyHit(Projectile shot,Vector2 delta,Vector2 end,ref float stop)
        {
            int left=EnemyCellCoordinate(Mathf.Min(shot.Position.x,end.x)-MaxEnemyRadius);
            int right=EnemyCellCoordinate(Mathf.Max(shot.Position.x,end.x)+MaxEnemyRadius);
            int bottom=EnemyCellCoordinate(Mathf.Min(shot.Position.y,end.y)-MaxEnemyRadius);
            int top=EnemyCellCoordinate(Mathf.Max(shot.Position.y,end.y)+MaxEnemyRadius);
            Enemy target=null;
            for(int y=bottom;y<=top;y++)
            for(int x=left;x<=right;x++)
            for(Enemy enemy=enemyGrid[y*EnemyGridSide+x];enemy!=null;enemy=enemy.NextInCell)
            {
                if(enemy.Hp<=0 || enemy==shot.DeflectedBy || enemy==shot.Pierced) continue;
                float hit=CircleHit(shot.Position,delta,enemy.Position,enemy.Radius);
                if(hit>=stop) continue;
                stop=hit;
                target=enemy;
            }
            return target;
        }

        private Vector2 SeparateEnemy(Enemy enemy)
        {
            Vector2 point=enemy.Position;
            float reach=enemy.Radius+MaxEnemyRadius;
            int left=EnemyCellCoordinate(point.x-reach), right=EnemyCellCoordinate(point.x+reach);
            int bottom=EnemyCellCoordinate(point.y-reach), top=EnemyCellCoordinate(point.y+reach);
            Vector2 push=Vector2.zero;
            for(int y=bottom;y<=top;y++)
            for(int x=left;x<=right;x++)
            for(Enemy other=enemyGrid[y*EnemyGridSide+x];other!=null;other=other.NextInCell)
            {
                if(other==enemy || other.Hp<=0) continue;
                Vector2 away=point-other.Position;
                float separation=enemy.Radius+other.Radius;
                float distance=away.sqrMagnitude;
                if(distance>=separation*separation*.7f) continue;
                push+=distance>.0001f?away*1.35f:Vector2.right*(enemy.Side*.24f);
            }
            return push;
        }
    }
}
