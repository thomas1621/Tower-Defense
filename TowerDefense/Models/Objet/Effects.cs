namespace TowerDefense.Models.Objet;

// Un effet qu'une tour peut poser sur un ennemi (ralentissement, poison...).
// L'ennemi garde une liste d'effets et ne sait pas lesquels exactement :
// pour ajouter un nouvel effet, on écrit une nouvelle classe, sans toucher à Enemy.
public interface IEffect
{
    // Multiplicateur de vitesse : 1 = pas d'effet, 0.5 = moitié de la vitesse
    double SpeedMultiplier { get; }

    // Vrai quand l'effet est terminé : l'ennemi le retire alors de sa liste
    bool IsFinished { get; }

    // Appelée à chaque image par l'ennemi qui subit l'effet
    void Update(double deltaTime, Enemy enemy);
}

// Ralentit l'ennemi pendant un certain temps (tour de glace)
public class SlowEffect : IEffect
{
    private double factor;     // 0.5 = l'ennemi avance à 50 % de sa vitesse
    private double timeLeft;   // secondes restantes

    public SlowEffect(double factor, double duration)
    {
        this.factor = factor;
        timeLeft = duration;
    }

    public double SpeedMultiplier
    {
        get
        {
            return factor;
        }
    }

    public bool IsFinished
    {
        get
        {
            return timeLeft <= 0;
        }
    }

    public void Update(double deltaTime, Enemy enemy)
    {
        timeLeft -= deltaTime;
    }
}

// Fait perdre des PV à l'ennemi chaque seconde, pendant un certain temps.
// Pas encore utilisé par une tour : c'est un exemple d'effet qu'on peut ajouter sans toucher à Enemy.
public class PoisonEffect : IEffect
{
    private double damagePerSecond;
    private double timeLeft;

    public PoisonEffect(double damagePerSecond, double duration)
    {
        this.damagePerSecond = damagePerSecond;
        timeLeft = duration;
    }

    // Le poison ne ralentit pas
    public double SpeedMultiplier
    {
        get
        {
            return 1.0;
        }
    }

    public bool IsFinished
    {
        get
        {
            return timeLeft <= 0;
        }
    }

    public void Update(double deltaTime, Enemy enemy)
    {
        // Sur la dernière image, on ne compte que le temps qui restait vraiment
        double time;
        time = deltaTime;
        if (time > timeLeft)
        {
            time = timeLeft;
        }

        enemy.TakeDamage(damagePerSecond * time);
        timeLeft -= deltaTime;
    }
}