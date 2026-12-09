using System;
using System.Collections.ObjectModel;
using System.IO;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;
using TowerDefense.Models;

namespace TowerDefense.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private const double TileSize = 40;

    private const double FrameTime = 1.0 / 30;

    private EnemyManager enemyManager;
    private TowerManager towerManager;
    private DispatcherTimer timer;
    private string selectedTowerType = "BasicTower";
    private Economy economy;

    [ObservableProperty]
    private int gold;

    public ObservableCollection<TileViewModel> Tiles { get; }
    public ObservableCollection<EnemyViewModel> Enemies { get; }
    public ObservableCollection<TowerViewModel> Towers { get; }
    public int BasicCost => new BasicTower(new Position(0, 0)).Cost;
    public int SniperCost => new SniperTower(new Position(0, 0)).Cost;
    public int RapidFireCost => new RapidFireTower(new Position(0, 0)).Cost;
    // Commandes pour les boutons de sélection de tours
    public RelayCommand SelectBasicTowerCommand { get; }
    public RelayCommand SelectSniperTowerCommand { get; }
    public RelayCommand SelectRapidFireTowerCommand { get; }

    public int MapWidth { get; }

    public double MapPixelWidth { get; }
    public double MapPixelHeight { get; }
    // Le type de tour sélectionné, pour la Vue
    public string SelectedTowerType
    {
        get
        {
            return selectedTowerType;
        }
    }

    public MainViewModel()
    {
        // Les commandes des boutons de sélection 
        SelectBasicTowerCommand = new RelayCommand(SelectBasicTower);
        SelectSniperTowerCommand = new RelayCommand(SelectSniperTower);
        SelectRapidFireTowerCommand = new RelayCommand(SelectRapidFireTower);

        //  La carte
        string filePath;
        filePath = Path.Combine(AppContext.BaseDirectory, "Models", "Maps", "map1.txt");

        MapLoader loader;
        loader = new MapLoader();

        Map map;
        map = loader.Load(filePath);

        MapWidth = map.Width;
        MapPixelWidth = map.Width * TileSize;
        MapPixelHeight = map.Height * TileSize;

        //  Les tours
        economy = new Economy(startingGold: 10);
        Gold = economy.Gold;
        towerManager = new TowerManager(map, economy);
        Towers = new ObservableCollection<TowerViewModel>();

        // Les cases 
        Tiles = new ObservableCollection<TileViewModel>();

        for (int y = 0; y < map.Height; y = y + 1)
        {
            for (int x = 0; x < map.Width; x = x + 1)
            {
                Tile tile;
                tile = map.GetTile(x, y);

                TileViewModel tileViewModel;
                tileViewModel = new TileViewModel(tile, OnTileClicked);

                Tiles.Add(tileViewModel);
            }
        }

        //  Le chemin des ennemis 
        PathFinder pathFinder;
        pathFinder = new PathFinder();

        EnemyPath path;
        path = pathFinder.FindPath(map);

        //  Les ennemis 
        enemyManager = new EnemyManager();
        enemyManager.EnemyKilled += enemy =>
        {
            economy.Add(enemy.Reward);
            Gold = economy.Gold;
        };
        Enemies = new ObservableCollection<EnemyViewModel>();

        Enemy enemy;
        enemy = new TankEnemy(path);

        enemyManager.AddEnemy(enemy);

        EnemyViewModel enemyViewModel;
        enemyViewModel = new EnemyViewModel(enemy);

        Enemies.Add(enemyViewModel);

        //  La boucle de jeu
        timer = new DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(FrameTime);
        timer.Tick += OnTick;
        timer.Start();
    }

    // Change le type de tour sélectionné et prévient la Vue
    private void SelectTowerType(string towerType)
    {
        selectedTowerType = towerType;
        OnPropertyChanged(nameof(SelectedTowerType));
    }

    private void SelectBasicTower()
    {
        SelectTowerType("BasicTower");
    }

    private void SelectSniperTower()
    {
        SelectTowerType("SniperTower");
    }

    private void SelectRapidFireTower()
    {
        SelectTowerType("RapidFireTower");
    }

    // Appelée par une case quand on clique dessus
    private void OnTileClicked(TileViewModel tileViewModel)
    {
        BuildTower(tileViewModel.X, tileViewModel.Y);
    }

    // Essaie de construire une tour sur la case (x, y)
    private void BuildTower(int x, int y)
    {
        Position position;
        position = new Position(x, y);

        Tower tower;
        tower = TowerFactory.CreateTower(selectedTowerType, position);

        bool built;
        built = towerManager.Build(tower);

        if (built == true)
        {
            Gold = economy.Gold;
            TowerViewModel towerViewModel;
            towerViewModel = new TowerViewModel(tower);

            Towers.Add(towerViewModel);
        }
    }

    // Appelée automatiquement 30 fois par seconde par le timer
    private void OnTick(object? sender, EventArgs e)
    {
        // 1. Faire avancer les ennemis
        enemyManager.Update(FrameTime);

        // 2. Faire tirer les tours
        towerManager.Update(FrameTime, enemyManager);

        // 3. Retirer du Model les ennemis morts ou arrivés
        enemyManager.RemoveFinishedEnemies();

        // 4. Mettre à jour l'affichage, en partant de la fin
        for (int i = Enemies.Count - 1; i >= 0; i = i - 1)
        {
            EnemyViewModel enemyViewModel;
            enemyViewModel = Enemies[i];

            if (enemyViewModel.IsGone)
            {
                Enemies.RemoveAt(i);
            }
            else
            {
                enemyViewModel.Refresh();
            }
        }
    }
}