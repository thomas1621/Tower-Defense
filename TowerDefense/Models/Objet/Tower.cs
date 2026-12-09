using System;
using System.Collections.Generic;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

public abstract class Tower
{
    public Position Position { get; }

    public double Range { get; protected set; }
    public double Damage { get; protected set; }
    public double FireRate { get; }
    public int Cost { get; }

    public int Level { get; private set; }
    public int UpgradeCost { get; private set; }

    private int totalSpent;

    public IStrategy Strategy { get; set; } = new FirstStrategy();

    private double _delay;

    protected Tower(Position position, double range, double damage, double fireRate, int cost, int upgradeCost)
    {
        Position = position;
        Range = range;
        Damage = damage;
        FireRate = fireRate;
        Cost = cost;
        UpgradeCost = upgradeCost;
        Level = 1;
        totalSpent = cost;
    }

    public int SellValue
    {
        get
        {
            return (int)(0.75 * totalSpent);
        }
    }

    // La partie COMMUNE à toutes les tours (le paiement est vérifié AVANT, par le TowerManager)
    public void Upgrade()
    {
        totalSpent += UpgradeCost;
        Level++;
        UpgradeCost = (int)(UpgradeCost * 1.5); // La prochaine amélioration coûte plus cher

        OnUpgrade(); // Appelle la version "propre" à chaque tour
    }

    // La partie PROPRE à chaque tour. Version par défaut : plus de dégâts et de portée.
    // "virtual" : une sous-classe PEUT la remplacer avec "override", mais n'y est pas obligée.
    protected virtual void OnUpgrade()
    {
        Damage *= 1.2; // +20% de dégâts
        Range *= 1.1;  // +10% de portée
    }

    public void Update(double deltaTime, EnemyManager enemies)
    {
        _delay -= deltaTime;
        if (_delay > 0)
        {
            return;
        }

        List<Enemy> inRange = enemies.GetEnemiesInRange(Position, Range);
        Enemy? target = Strategy.chooseTarget(inRange);
        if (target == null)
        {
            return;
        }

        Attack(target, inRange);
        _delay = 1.0 / FireRate;
    }

    protected abstract void Attack(Enemy target, IReadOnlyList<Enemy> inRange);
}

// Tir simple : une seule cible.
// Pas d'OnUpgrade ici : elle garde la version par défaut de Tower.
public class BasicTower : Tower
{
    public BasicTower(Position position)
        : base(position, range: 4.0, damage: 10.0, fireRate: 1.0, cost: 40, upgradeCost: 30)
    {
    }

    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        target.TakeDamage(Damage);
    }
}

// Dégâts de zone : gros dégâts autour de la cible, mais tire lentement
public class CannonTower : Tower
{
    // Le rayon de l'explosion : il grandit avec les améliorations
    private double splashRadius;

    public CannonTower(Position position)
        : base(position, range: 3.5, damage: 30.0, fireRate: 0.4, cost: 60, upgradeCost: 45)
    {
        splashRadius = 1.0; // le rayon de départ
    }

    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        foreach (Enemy enemy in inRange)
        {
            double distanceToTarget;
            distanceToTarget = enemy.Position.DistanceTo(target.Position);

            if (distanceToTarget <= splashRadius)
            {
                enemy.TakeDamage(Damage);
            }
        }
    }

    // Le canon s'améliore à sa façon : explosion plus large et plus forte
    protected override void OnUpgrade()
    {
        splashRadius *= 1.2; // +20% de rayon
        Damage *= 1.2;       // +20% de dégâts
    }
}

// Ralentissement : très peu de dégâts, ralentit la cible et ses voisins pendant quelques secondes
public class FrostTower : Tower
{
    // La zone, la force et la durée du ralentissement grandissent avec les améliorations
    private double slowRadius;
    private double slowFactor;   // multiplicateur de vitesse : plus il est PETIT, plus l'ennemi est lent
    private double slowDuration; // en secondes

    public FrostTower(Position position)
        : base(position, range: 3.5, damage: 2.0, fireRate: 1.0, cost: 50, upgradeCost: 35)
    {
        slowRadius = 1.0;   // le rayon de départ
        slowFactor = 0.5;   // l'ennemi avance à 50 % de sa vitesse
        slowDuration = 2.0; // pendant 2 secondes
    }

    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        foreach (Enemy enemy in inRange)
        {
            double distanceToTarget;
            distanceToTarget = enemy.Position.DistanceTo(target.Position);

            if (distanceToTarget <= slowRadius)
            {
                enemy.TakeDamage(Damage);
                enemy.SlowDown(slowFactor, slowDuration);
            }
        }
    }

    // La glace s'améliore à sa façon : zone plus large, ralentissement plus fort et plus long
    protected override void OnUpgrade()
    {
        slowRadius *= 1.2;   // +20% de rayon
        slowDuration *= 1.2; // +20% de durée

        slowFactor = slowFactor * 0.9; // un peu plus lent à chaque niveau
        if (slowFactor < 0.2)
        {
            slowFactor = 0.2;          // jamais moins de 20 % de la vitesse
        }
    }
}

// Factory : crée la bonne tour à partir de son nom
public class TowerFactory
{
    public static Tower CreateTower(string towerType, Position position)
    {
        switch (towerType)
        {
            case "BasicTower":
                return new BasicTower(position);
            case "CannonTower":
                return new CannonTower(position);
            case "FrostTower":
                return new FrostTower(position);
            default:
                throw new ArgumentException("Unknown tower type: " + towerType);
        }
    }
}