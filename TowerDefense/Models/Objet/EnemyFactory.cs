using System;
using System.Collections.Generic;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

public class EnemyFactory
{
    private readonly Dictionary<string, Func<EnemyPath, Enemy>> _creators = new Dictionary<string, Func<EnemyPath, Enemy>>();

    public void Register(string type, Func<EnemyPath, Enemy> creator)
    {
        _creators[type] = creator;
    }

    public Enemy Create(string type, EnemyPath path)
    {
        if (!_creators.TryGetValue(type, out Func<EnemyPath, Enemy>? create))
        {
            throw new ArgumentException("Type d'ennemi inconnu : " + type);
        }
        return create(path);
    }

    public static EnemyFactory CreateDefault()
    {
        EnemyFactory factory = new EnemyFactory();
        factory.Register("Fast", path => new FastEnemy(path));
        factory.Register("Tank", path => new TankEnemy(path));
        factory.Register("Flying", path => new FlyingEnemy(path));
        return factory;
    }
}