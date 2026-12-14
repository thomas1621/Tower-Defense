using System;
using System.Collections.Generic;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

public abstract class Enemy
{
    // Le chemin que l'ennemi suit
    private readonly EnemyPath _path;

    // Les effets en cours sur l'ennemi (ralentissement, poison...)
    private readonly List<IEffect> effects = new List<IEffect>();

    // Les caractéristiques fixes du type d'ennemi
    public double MaxHealth { get; }
    public double Speed { get; }          // la vitesse normale, ne change jamais
    public int BaseDamage { get; }        // les dégâts infligés à la base s'il l'atteint
    public int Reward { get; }            // l'or gagné quand il meurt

    // La couleur du rond à l'écran : chaque type d'ennemi donne la sienne.
    // Comme ça, un nouvel ennemi n'oblige pas à modifier le ViewModel.
    public abstract string ColorName { get; }

    // La vie actuelle
    public double Health { get; private set; }

    // La progression sur le chemin : la position est calculée à partir de la distance parcourue
    public double DistanceTravelled { get; private set; }

    protected Enemy(EnemyPath path, double maxHealth, double speed, int baseDamage, int reward)
    {
        _path = path;
        MaxHealth = maxHealth;
        Health = maxHealth;
        Speed = speed;
        BaseDamage = baseDamage;
        Reward = reward;
        DistanceTravelled = 0;
    }

    public bool IsDead
    {
        get
        {
            return Health <= 0;
        }
    }

    public Position Position
    {
        get
        {
            return _path.GetPositionAt(DistanceTravelled);
        }
    }

    public bool HasReachedEnd
    {
        get
        {
            return DistanceTravelled >= _path.Length;
        }
    }

    // La vitesse réelle en ce moment.
    // Si plusieurs ralentissements sont actifs, on garde seulement le plus fort (ils ne s'additionnent pas).
    public double CurrentSpeed
    {
        get
        {
            double multiplier;
            multiplier = 1.0;

            foreach (IEffect effect in effects)
            {
                if (effect.SpeedMultiplier < multiplier)
                {
                    multiplier = effect.SpeedMultiplier;
                }
            }

            return Speed * multiplier;
        }
    }

    // Vrai si l'ennemi va moins vite que d'habitude en ce moment
    public bool IsSlowed
    {
        get
        {
            return CurrentSpeed < Speed;
        }
    }

    // Appelée par une tour pour poser un effet sur l'ennemi
    public void AddEffect(IEffect effect)
    {
        effects.Add(effect);
    }

    // Appelée à chaque image : applique les effets puis fait avancer l'ennemi sur le chemin
    public void Update(double deltaTime)
    {
        if (IsDead || HasReachedEnd)
        {
            return;
        }

        // 1. Chaque effet agit (le poison peut retirer des PV ici)
        foreach (IEffect effect in effects)
        {
            effect.Update(deltaTime, this);
        }

        // 2. On retire les effets terminés (à l'envers, pour ne pas sauter d'élément)
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            if (effects[i].IsFinished)
            {
                effects.RemoveAt(i);
            }
        }

        // 3. Un ennemi tué par le poison n'avance plus
        if (IsDead)
        {
            return;
        }

        // 4. L'ennemi avance à sa vitesse actuelle (normale ou ralentie)
        DistanceTravelled += CurrentSpeed * deltaTime;
    }

    // Retire des PV à l'ennemi, sans descendre sous 0
    public void TakeDamage(double damage)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), "Les dégâts ne peuvent pas être négatifs.");
        }
        if (IsDead)
        {
            return;
        }

        Health = Math.Max(0, Health - damage);
    }
}

// Rapide mais fragile
public class FastEnemy : Enemy
{
    public FastEnemy(EnemyPath path) : base(path, maxHealth: 40, speed: 3.0, baseDamage: 1, reward: 5)
    {
    }

    public override string ColorName
    {
        get
        {
            return "Yellow";
        }
    }
}

// Lent mais très résistant
public class TankEnemy : Enemy
{
    public TankEnemy(EnemyPath path) : base(path, maxHealth: 200, speed: 0.8, baseDamage: 3, reward: 15)
    {
    }

    public override string ColorName
    {
        get
        {
            return "Purple";
        }
    }
}

// Vitesse et résistance moyennes
public class FlyingEnemy : Enemy
{
    public FlyingEnemy(EnemyPath path) : base(path, maxHealth: 60, speed: 1.8, baseDamage: 2, reward: 10)
    {
    }

    public override string ColorName
    {
        get
        {
            return "White";
        }
    }
}
