using System.Collections.Generic;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

// Classe mère de toutes les tours. "abstract" : on ne crée jamais "une tour" tout court,
// toujours un type précis (BasicTower, CannonTower, FrostTower).
public abstract class Tower
{
    // La case sur laquelle la tour est posée
    public Position Position { get; }

    // Le nom affiché au joueur. "abstract" : chaque sous-classe doit donner le sien avec "override".
    public abstract string Name { get; }

    // La couleur du carré à l'écran : chaque tour donne la sienne, comme pour Name.
    // Comme ça, une nouvelle tour n'oblige pas à modifier le ViewModel.
    public abstract string ColorName { get; }

    // Les stats. "protected set" : modifiables par Tower et ses sous-classes (dans OnUpgrade), pas de l'extérieur.
    public double Range { get; protected set; }
    public double Damage { get; protected set; }
    public double FireRate { get; }       // tirs par seconde
    public int Cost { get; }              // prix de construction

    // Les niveaux. "private set" : seule la classe Tower peut les changer (dans Upgrade).
    public int Level { get; private set; }
    public int UpgradeCost { get; private set; }

    // Tout l'or dépensé dans cette tour (construction + améliorations), pour calculer la revente
    private int totalSpent;

    // La stratégie de ciblage (pattern Strategy). On peut la changer en cours de partie.
    public IStrategy Strategy { get; set; } = new FirstEnemyStrategy();

    // Le temps restant avant de pouvoir tirer à nouveau (recharge), en secondes
    private double _delay;

    // "protected" : seul le constructeur d'une sous-classe peut l'appeler, avec ": base(...)"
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

    // La revente rend 75 % de tout ce qui a été dépensé.
    // "(int)" coupe la partie après la virgule (37,5 devient 37).
    public int SellValue
    {
        get
        {
            return (int)(0.75 * totalSpent);
        }
    }

    // La partie commune de l'amélioration, pour toutes les tours.
    // Le paiement est vérifié avant, par le TowerManager.
    public void Upgrade()
    {
        totalSpent += UpgradeCost;
        Level++;
        UpgradeCost = (int)(UpgradeCost * 1.5);    // la prochaine amélioration coûte plus cher

        // La partie propre à chaque tour. C# appelle la bonne version tout seul (polymorphisme).
        OnUpgrade();
    }

    // Pattern Template Method : version par défaut, qu'une sous-classe peut remplacer avec "override"
    protected virtual void OnUpgrade()
    {
        Damage *= 1.2;   // +20 % de dégâts
        Range *= 1.1;    // +10 % de portée
    }

    // Appelée à chaque image par le TowerManager
    public void Update(double deltaTime, EnemyManager enemies)
    {
        // 1. La recharge : tant qu'il reste du délai, la tour ne tire pas
        _delay -= deltaTime;
        if (_delay > 0)
        {
            return;
        }

        // 2. Les ennemis à portée
        List<Enemy> inRange;
        inRange = enemies.GetEnemiesInRange(Position, Range);

        // 3. La stratégie choisit la cible (null si personne à portée)
        Enemy? target;
        target = Strategy.chooseTarget(inRange);
        if (target == null)
        {
            return;
        }

        // 4. Tirer (chaque type de tour à sa façon), puis recharger
        Attack(target, inRange);
        _delay = 1.0 / FireRate;
    }

    // La façon de tirer. "abstract" : chaque sous-classe doit l'écrire.
    protected abstract void Attack(Enemy target, IReadOnlyList<Enemy> inRange);
}

// Tir simple : une seule cible. Garde l'amélioration par défaut de Tower.
public class BasicTower : Tower
{
    // "range: 4.0" est un argument nommé : on écrit le nom du paramètre devant la valeur, pour la lisibilité
    public BasicTower(Position position)
        : base(position, range: 4.0, damage: 10.0, fireRate: 1.0, cost: 40, upgradeCost: 30)
    {
    }

    public override string Name
    {
        get
        {
            return "Tour basique";
        }
    }

    public override string ColorName
    {
        get
        {
            return "DarkCyan";
        }
    }

    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        target.TakeDamage(Damage);
    }
}

// Dégâts de zone : gros dégâts sur la cible et les ennemis proches d'elle, mais tire lentement
public class CannonTower : Tower
{
    // Le rayon de l'explosion autour de la cible, en cases
    private double splashRadius;

    public CannonTower(Position position)
        : base(position, range: 3.5, damage: 30.0, fireRate: 0.4, cost: 60, upgradeCost: 45)
    {
        splashRadius = 1.0;
    }

    public override string Name
    {
        get
        {
            return "Tour canon";
        }
    }

    public override string ColorName
    {
        get
        {
            return "Black";
        }
    }

    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        // La cible est aussi dans la liste (distance 0 avec elle-même), donc elle est touchée aussi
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
        splashRadius *= 1.2;
        Damage *= 1.2;
    }
}

// Ralentissement : très peu de dégâts, ralentit la cible et ses voisins pendant quelques secondes
public class FrostTower : Tower
{
    private double slowRadius;     // le rayon de l'effet autour de la cible, en cases
    private double slowFactor;     // plus il est petit, plus l'ennemi est lent
    private double slowDuration;   // en secondes

    public FrostTower(Position position)
        : base(position, range: 3.5, damage: 2.0, fireRate: 1.0, cost: 50, upgradeCost: 35)
    {
        slowRadius = 1.0;
        slowFactor = 0.5;    // l'ennemi avance à 50 % de sa vitesse
        slowDuration = 2.0;  // pendant 2 secondes
    }

    public override string Name
    {
        get
        {
            return "Tour de glace";
        }
    }

    public override string ColorName
    {
        get
        {
            return "DeepSkyBlue";
        }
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

                // Le ralentissement est maintenant un effet posé sur l'ennemi (voir Effects.cs)
                enemy.AddEffect(new SlowEffect(slowFactor, slowDuration));
            }
        }
    }

    // La glace s'améliore à sa façon : zone plus large, ralentissement plus fort et plus long
    protected override void OnUpgrade()
    {
        slowRadius *= 1.2;
        slowDuration *= 1.2;

        slowFactor = slowFactor * 0.9;
        if (slowFactor < 0.2)
        {
            slowFactor = 0.2;            // jamais moins de 20 % de la vitesse
        }
    }
}