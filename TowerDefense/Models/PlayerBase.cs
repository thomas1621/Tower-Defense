namespace TowerDefense.Models;

// La base du joueur : elle perd des PV quand un ennemi arrive au bout du chemin.
// Aucune dépendance à Avalonia → testable seule.
public class PlayerBase
{
    // Les PV de départ. Seulement un "get" : rempli une fois dans le constructeur, puis fixe.
    public int MaxHealth { get; }

    // Les PV actuels. "private set" : seule la classe PlayerBase peut les modifier (dans TakeDamage).
    public int Health { get; private set; }

    // Vrai quand la base n'a plus de PV. Recalculé à chaque lecture.
    public bool IsDestroyed
    {
        get
        {
            return Health <= 0;
        }
    }

    public PlayerBase(int startingHealth)
    {
        MaxHealth = startingHealth;
        Health = startingHealth;
    }

    // Retire des PV à la base, sans jamais descendre sous 0
    public void TakeDamage(int damage)
    {
        Health -= damage;   // "-=" : retire de la valeur actuelle

        if (Health < 0)
        {
            Health = 0;     // la base a 2 PV et prend 3 dégâts → 0, pas -1
        }
    }
}