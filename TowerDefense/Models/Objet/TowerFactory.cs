using System;
using System.Collections.Generic;
using TowerDefense.Models.Maps;

namespace TowerDefense.Models.Objet;

// Pattern Factory "à enregistrement" (même principe que EnemyFactory).
// Chaque type de tour est inscrit avec la fonction qui sait le créer.
// Pour ajouter une tour : écrire sa classe, puis UNE ligne Register dans CreateDefault.
// Le reste du jeu (boutons, prix, couleurs) lit la liste des types et s'adapte tout seul.
public class TowerFactory
{
    // Nom du type -> fonction qui crée la tour à une position donnée.
    // Func<Position, Tower> = "une fonction qui reçoit une Position et renvoie une Tower".
    private readonly Dictionary<string, Func<Position, Tower>> creators = new Dictionary<string, Func<Position, Tower>>();

    // Les noms des types, dans l'ordre d'inscription (c'est l'ordre des boutons à l'écran).
    // On garde une liste à part car un dictionnaire ne garantit pas l'ordre.
    private readonly List<string> types = new List<string>();

    // La liste des types inscrits, en lecture seule pour l'extérieur
    public IReadOnlyList<string> Types
    {
        get
        {
            return types;
        }
    }

    // Inscrit un type de tour
    public void Register(string type, Func<Position, Tower> creator)
    {
        if (!creators.ContainsKey(type))
        {
            types.Add(type);
        }
        creators[type] = creator;
    }

    // Crée une tour du type demandé à cette position
    public Tower Create(string type, Position position)
    {
        // TryGetValue renvoie true si le type existe, et remplit "creator" au passage ("out")
        Func<Position, Tower>? creator;
        if (!creators.TryGetValue(type, out creator))
        {
            throw new ArgumentException("Type de tour inconnu : " + type);
        }

        return creator(position);
    }

    // La factory avec toutes les tours du jeu.
    // C'est le SEUL endroit à modifier pour ajouter une tour.
    public static TowerFactory CreateDefault()
    {
        TowerFactory factory;
        factory = new TowerFactory();

        // "position => new BasicTower(position)" est une lambda :
        // une petite fonction sans nom qui reçoit une position et renvoie une tour.
        factory.Register("BasicTower", position => new BasicTower(position));
        factory.Register("CannonTower", position => new CannonTower(position));
        factory.Register("FrostTower", position => new FrostTower(position));

        return factory;
    }
}