using System.Collections.Generic;
using TowerDefense.Models.Maps;
using System;

namespace TowerDefense.Models.Objet;

public class EnemyManager
{
    private List<Enemy> enemies;
    public event Action<Enemy>? EnemyKilled;
    public event Action<Enemy>? EnemyReachedBase;
    public bool HasEnemies => enemies.Count > 0;


    public EnemyManager()
    {
        enemies = new List<Enemy>();
    }

    public void AddEnemy(Enemy enemy)
    {
        enemies.Add(enemy);
    }

    public void Update(double deltaTime)
    {
        foreach (var enemy in enemies)
        {
            enemy.Update(deltaTime);
        }
    }
    public void RemoveFinishedEnemies()
    {
        for (int i = enemies.Count - 1; i >= 0; i = i - 1)
        {
            Enemy enemy = enemies[i];
            if (enemy.IsDead)
            {
                enemies.RemoveAt(i);
                EnemyKilled?.Invoke(enemy);
            }
            else if (enemy.HasReachedEnd)
            {
                enemies.RemoveAt(i);
                EnemyReachedBase?.Invoke(enemy);
            }
        }
    }
    public List<Enemy> GetEnemiesInRange(Position position, double range)
    {
        List<Enemy> enemiesInRange = new List<Enemy>();
        foreach (var enemy in enemies)
        {
            // On ignore les ennemis morts et ceux déjà arrivés à la base
            if (!enemy.IsDead && !enemy.HasReachedEnd && enemy.Position.DistanceTo(position) <= range)
            {
                enemiesInRange.Add(enemy);
            }


        }
        return enemiesInRange;
    }
}
