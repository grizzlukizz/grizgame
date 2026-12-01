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

        private void ResetEnemyGrid()
        {
            Array.Clear(enemyGrid,0,enemyGrid.Length);
            for(int i=enemies.Count-1;i>=0;i--)
            {
                Enemy enemy=enemies[i];
                AddToEnemyGrid(enemy,EnemyCell(enemy.Position));
            }
        }

        private void AddToEnemyGrid(Enemy enemy,int cell)
        {
            enemy.NextInCell=enemyGrid[cell];
            enemyGrid[cell]=enemy;
        }

        private void MoveInEnemyGrid(Enemy enemy,Vector2 previous)
        {
            int oldCell=EnemyCell(previous), newCell=EnemyCell(enemy.Position);
            if(oldCell==newCell) return;
            Enemy prior=null;
            for(Enemy item=enemyGrid[oldCell];item!=null;item=item.NextInCell)
            {
                if(item==enemy)
                {
                    if(prior==null) enemyGrid[oldCell]=enemy.NextInCell;
                    else prior.NextInCell=enemy.NextInCell;
                    AddToEnemyGrid(enemy,newCell);
                    return;
                }
                prior=item;
            }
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
