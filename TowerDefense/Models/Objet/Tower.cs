using System;
using System.Collections.Generic;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

// Classe mère de toutes les tours. "abstract" : on ne crée jamais "une tour" tout court,
// toujours un type précis (BasicTower, CannonTower, FrostTower).
public abstract class Tower
{
    // La case sur laquelle la tour est posée
    public Position Position { get; }

    // Le nom affiché au joueur.
    // "abstract" sur une propriété : pas de valeur ici, chaque sous-classe DOIT donner la sienne avec "override".
    public abstract string Name { get; }

    // Les stats. "protected set" : modifiables par Tower ET par ses sous-classes (dans OnUpgrade),
    // mais pas depuis l'extérieur.
    public double Range { get; protected set; }
    public double Damage { get; protected set; }
    public double FireRate { get; }       // tirs par seconde
    public int Cost { get; }              // prix de construction

    // Les niveaux. "private set" : seule la classe Tower peut les changer (dans Upgrade).
    public int Level { get; private set; }
    public int UpgradeCost { get; private set; }

    // Tout l'or dépensé dans cette tour (construction + améliorations), pour calculer la revente
    private int totalSpent;

    // La stratégie de ciblage (pattern Strategy). "= new FirstStrategy()" : valeur par défaut.
    // "set" public : on peut la changer en cours de partie.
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
    // "(int)" convertit le résultat en entier en coupant la partie après la virgule (37,5 → 37).
    public int SellValue
    {
        get
        {
            return (int)(0.75 * totalSpent);
        }
    }

    // La partie COMMUNE de l'amélioration, pour toutes les tours.
    // Le paiement est vérifié AVANT, par le TowerManager.
    public void Upgrade()
    {
        totalSpent += UpgradeCost;                 // "+=" : ajoute à la valeur actuelle
        Level++;                                   // "++" : ajoute 1
        UpgradeCost = (int)(UpgradeCost * 1.5);    // la prochaine amélioration coûte plus cher

        // Appelle la partie PROPRE à chaque tour. C# choisit tout seul la bonne version
        // selon le vrai type de la tour (polymorphisme) : pas besoin de "if".
        OnUpgrade();
    }

    // La partie PROPRE de l'amélioration (pattern Template Method).
    // "virtual" : version par défaut, qu'une sous-classe PEUT remplacer avec "override" (sans y être obligée).
    protected virtual void OnUpgrade()
    {
        Damage *= 1.2;   // "*=" : multiplie la valeur actuelle → +20 % de dégâts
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
        List<Enemy> inRange = enemies.GetEnemiesInRange(Position, Range);

        // 3. La stratégie choisit la cible. "Enemy?" : peut valoir null (personne à portée).
        Enemy? target = Strategy.chooseTarget(inRange);
        if (target == null)
        {
            return;
        }

        // 4. Tirer (chaque type de tour à sa façon), puis recharger
        Attack(target, inRange);
        _delay = 1.0 / FireRate;
    }

    // La façon de tirer. "abstract" : chaque sous-classe DOIT l'écrire.
    protected abstract void Attack(Enemy target, IReadOnlyList<Enemy> inRange);
}

// Tir simple : une seule cible.
// Pas d'OnUpgrade ici : elle garde la version par défaut de Tower.
public class BasicTower : Tower
{
    // "=>" est la version courte de : get { return "Basic Tower"; }
    public override string Name => "Basic Tower";

    // ": base(...)" appelle le constructeur de Tower avec les stats de cette tour.
    // "range: 4.0" est un argument nommé : on écrit le nom du paramètre devant la valeur, pour la lisibilité.
    public BasicTower(Position position)
        : base(position, range: 4.0, damage: 10.0, fireRate: 1.0, cost: 40, upgradeCost: 30)
    {
    }

    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        target.TakeDamage(Damage);
    }
}

// Dégâts de zone : gros dégâts sur la cible ET les ennemis proches d'elle, mais tire lentement
public class CannonTower : Tower
{
    public override string Name => "Cannon Tower";

    // Le rayon de l'explosion autour de la cible, en cases. Grandit avec les améliorations.
    private double splashRadius;

    public CannonTower(Position position)
        : base(position, range: 3.5, damage: 30.0, fireRate: 0.4, cost: 60, upgradeCost: 45)
    {
        splashRadius = 1.0;
    }

    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        // On parcourt tous les ennemis à portée. La cible est aussi dans la liste
        // (sa distance avec elle-même vaut 0), donc elle est touchée aussi.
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
        splashRadius *= 1.2;   // +20 % de rayon
        Damage *= 1.2;         // +20 % de dégâts
    }
}

// Ralentissement : très peu de dégâts, ralentit la cible et ses voisins pendant quelques secondes
public class FrostTower : Tower
{
    public override string Name => "Frost Tower";

    private double slowRadius;     // le rayon de l'effet autour de la cible, en cases
    private double slowFactor;     // multiplicateur de vitesse : plus il est PETIT, plus l'ennemi est lent
    private double slowDuration;   // en secondes

    public FrostTower(Position position)
        : base(position, range: 3.5, damage: 2.0, fireRate: 1.0, cost: 50, upgradeCost: 35)
    {
        slowRadius = 1.0;
        slowFactor = 0.5;    // l'ennemi avance à 50 % de sa vitesse
        slowDuration = 2.0;  // pendant 2 secondes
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
        slowRadius *= 1.2;     // +20 % de rayon
        slowDuration *= 1.2;   // +20 % de durée

        slowFactor = slowFactor * 0.9;   // un peu plus lent à chaque niveau
        if (slowFactor < 0.2)
        {
            slowFactor = 0.2;            // jamais moins de 20 % de la vitesse
        }
    }
}

// Pattern Factory : le seul endroit qui sait créer chaque type de tour à partir de son nom.
// "static" : on l'appelle avec le nom de la classe, sans "new" → TowerFactory.CreateTower(...)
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
                // Lance une erreur si le nom ne correspond à aucune tour
                throw new ArgumentException("Unknown tower type: " + towerType);
        }
    }
}