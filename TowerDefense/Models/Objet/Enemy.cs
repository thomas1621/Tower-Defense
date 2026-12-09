using System;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

public abstract class Enemy
{
    // Le chemin que l'ennemi suit
    private readonly EnemyPath _path;

    // Les caractéristiques fixes du type d'ennemi
    public double MaxHealth { get; }
    public double Speed { get; }          // la vitesse NORMALE, ne change jamais
    public int BaseDamage { get; }        // les dégâts infligés à la base s'il l'atteint
    public int Reward { get; }            // l'or gagné quand il meurt

    // La vie actuelle
    public double Health { get; private set; }
    public bool IsDead => Health <= 0;

    // La progression sur le chemin : la position est calculée à partir de la distance parcourue
    public double DistanceTravelled { get; private set; }
    public Position Position => _path.GetPositionAt(DistanceTravelled);
    public bool HasReachedEnd => DistanceTravelled >= _path.Length;

    // Le ralentissement en cours (tour de glace)
    private double slowFactor;     // 1.0 = vitesse normale, 0.5 = moitié de la vitesse
    private double slowTimeLeft;   // secondes de ralentissement restantes

    protected Enemy(EnemyPath path, double maxHealth, double speed, int baseDamage, int reward)
    {
        _path = path;
        MaxHealth = maxHealth;
        Health = maxHealth;
        Speed = speed;
        BaseDamage = baseDamage;
        Reward = reward;
        DistanceTravelled = 0;

        // Au départ, l'ennemi n'est pas ralenti
        slowFactor = 1.0;
        slowTimeLeft = 0;
    }

    // Vrai si l'ennemi est ralenti en ce moment
    public bool IsSlowed
    {
        get
        {
            return slowTimeLeft > 0;
        }
    }

    // La vitesse réelle en ce moment : réduite tant que le ralentissement dure
    public double CurrentSpeed
    {
        get
        {
            if (IsSlowed)
            {
                return Speed * slowFactor;
            }
            return Speed;
        }
    }

    // Appelée par la tour de glace : ralentit l'ennemi pendant "duration" secondes
    public void SlowDown(double factor, double duration)
    {
        slowFactor = factor;
        slowTimeLeft = duration;
    }

    // Appelée à chaque image : fait avancer l'ennemi sur le chemin
    public void Update(double deltaTime)
    {
        if (IsDead || HasReachedEnd)
            return;

        // Le compte à rebours du ralentissement diminue, sans descendre sous 0
        if (IsSlowed)
        {
            slowTimeLeft -= deltaTime;
            slowTimeLeft = Math.Max(0, slowTimeLeft);
        }

        // L'ennemi avance à sa vitesse ACTUELLE (normale ou ralentie)
        DistanceTravelled += CurrentSpeed * deltaTime;
    }

    // Retire des PV à l'ennemi, sans descendre sous 0
    public void TakeDamage(double damage)
    {
        if (damage < 0)
            throw new ArgumentOutOfRangeException(nameof(damage), "Les dégâts ne peuvent pas être négatifs.");
        if (IsDead)
            return;

        Health = Math.Max(0, Health - damage);
    }
}

// Rapide mais fragile
public class FastEnemy : Enemy
{
    public FastEnemy(EnemyPath path) : base(path, maxHealth: 40, speed: 3.0, baseDamage: 1, reward: 5) { }
}

// Lent mais très résistant
public class TankEnemy : Enemy
{
    public TankEnemy(EnemyPath path) : base(path, maxHealth: 200, speed: 0.8, baseDamage: 3, reward: 15) { }
}

// Vitesse et résistance moyennes
public class FlyingEnemy : Enemy
{
    public FlyingEnemy(EnemyPath path) : base(path, maxHealth: 60, speed: 1.8, baseDamage: 2, reward: 10) { }
}