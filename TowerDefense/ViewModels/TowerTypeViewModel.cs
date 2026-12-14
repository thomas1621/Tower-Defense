using System;
using CommunityToolkit.Mvvm.Input;
using TowerDefense.Models.Objet;

namespace TowerDefense.ViewModels;

// Représente UN type de tour dans la liste des boutons "Choisir une tour".
// Le MainViewModel en crée un par type inscrit dans la TowerFactory :
// une nouvelle tour a donc son bouton automatiquement, sans toucher au XAML.
// Même principe que TileViewModel : on reçoit la méthode à appeler quand on clique.
public class TowerTypeViewModel : ViewModelBase
{
    private string type;      // la clé dans la factory, par exemple "CannonTower"
    private string name;      // le nom affiché, par exemple "Tour canon"
    private int cost;
    private string color;

    // La méthode du MainViewModel à appeler quand on clique sur ce bouton
    private Action<TowerTypeViewModel> onSelect;

    public RelayCommand SelectCommand { get; }

    // "example" : une tour créée juste pour lire son nom, son prix et sa couleur (jamais construite)
    public TowerTypeViewModel(string type, Tower example, Action<TowerTypeViewModel> onSelect)
    {
        this.type = type;
        this.onSelect = onSelect;
        name = example.Name;
        cost = example.Cost;
        color = example.ColorName;

        SelectCommand = new RelayCommand(Select);
    }

    public string Type
    {
        get
        {
            return type;
        }
    }

    public string Name
    {
        get
        {
            return name;
        }
    }

    public int Cost
    {
        get
        {
            return cost;
        }
    }

    // La couleur du petit carré dans le bouton (la même que la tour sur la carte)
    public string Color
    {
        get
        {
            return color;
        }
    }

    // Le texte du bouton, par exemple "Tour canon (60 or)"
    public string ButtonText
    {
        get
        {
            return name + " (" + cost + " or)";
        }
    }

    private void Select()
    {
        onSelect(this);
    }
}
