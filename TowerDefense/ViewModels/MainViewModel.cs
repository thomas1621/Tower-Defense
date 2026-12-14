using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using TowerDefense.Models;
using TowerDefense.Models.Maps;
using TowerDefense.Models.Objet;
using TowerDefense.Models.Waves;
using TowerDefense.Models.Scores;

namespace TowerDefense.ViewModels;

// Le ViewModel principal : fait le lien entre le Model (carte, tours, ennemis, or, base, vagues, scores)
// et la Vue (MainWindow.axaml). Contient aussi la boucle de jeu.
public class MainViewModel : ViewModelBase
{
    // Taille d'une case en pixels
    private const double TileSize = 40;

    // Durée d'une image : 1/30 de seconde, donc 30 images par seconde
    private const double FrameTime = 1.0 / 30;

    // "= null!" : ces attributs sont remplis dans StartNewGame() et pas directement dans le constructeur.
    // Le "!" dit au compilateur : "fais-moi confiance, ils seront remplis avant d'être utilisés".
    private EnemyManager enemyManager = null!;
    private TowerManager towerManager = null!;
    private Economy economy = null!;
    private WaveManager waveManager = null!;
    private PlayerBase playerBase = null!;

    // Vaut null avant la toute première partie
    private DispatcherTimer? timer;

    // Créés une seule fois dans le constructeur (ils survivent au bouton "Rejouer")
    private ScoreManager scoreManager;
    private TowerFactory towerFactory;

    // Le score de la partie qui vient de se terminer
    private string finalScoreText = "";

    // Le type de tour qu'on construira au prochain clic sur une case libre
    private TowerTypeViewModel selectedTowerType = null!;

    // La carte jouée (le nom du fichier sans ".txt", par exemple "map1")
    private string selectedMap = "";

    // La stratégie de ciblage choisie, appliquée à toutes les tours.
    // C'est toujours un objet de la liste Strategies, pour que le menu déroulant le retrouve.
    private IStrategy selectedStrategy = null!;

    // La tour construite sur laquelle on a cliqué (null si aucune)
    private TowerViewModel? selectedTower;

    // La fin de partie
    private bool isGameOver = false;   // la partie est-elle finie (gagnée ou perdue) ?
    private bool isGameWon = false;    // si elle est finie : est-ce une victoire ?

    // Pause et vitesse
    private bool isPaused = false;     // en pause, le timer est arrêté
    private double gameSpeed = 1;      // 1 = normal, 2 = vitesse doublée

    // "ObservableCollection" : une liste qui prévient la Vue toute seule quand on ajoute ou retire un élément
    public ObservableCollection<TileViewModel> Tiles { get; } = new ObservableCollection<TileViewModel>();
    public ObservableCollection<EnemyViewModel> Enemies { get; } = new ObservableCollection<EnemyViewModel>();
    public ObservableCollection<TowerViewModel> Towers { get; } = new ObservableCollection<TowerViewModel>();

    // Un bouton par type de tour, remplie à partir de la TowerFactory.
    // "List" suffit : elle ne change jamais pendant la partie.
    public List<TowerTypeViewModel> TowerTypes { get; } = new List<TowerTypeViewModel>();

    // Les cartes disponibles : tous les fichiers .txt du dossier Models/Maps.
    // Pour ajouter une carte, il suffit d'ajouter un fichier.
    public List<string> Maps { get; } = new List<string>();

    // Les 3 stratégies de ciblage du menu déroulant (pattern Strategy).
    // "{ ..., ..., ... }" est un initialiseur de collection : un raccourci pour faire un Add de chaque élément.
    public List<IStrategy> Strategies { get; } = new List<IStrategy>
    {
        new FirstEnemyStrategy(),
        new FastestEnemyStrategy(),
        new StrongestEnemyStrategy()
    };

    // Les boutons du panneau de la tour sélectionnée
    public RelayCommand UpgradeTowerCommand { get; }
    public RelayCommand SellTowerCommand { get; }

    // Le bouton "Rejouer" de l'écran de fin
    public RelayCommand RestartCommand { get; }

    // Les boutons Pause et Vitesse
    public RelayCommand TogglePauseCommand { get; }
    public RelayCommand ToggleSpeedCommand { get; }

    // Les dimensions de la carte, pour la Vue (elles changent si on change de carte)
    public int MapWidth { get; private set; }
    public double MapPixelWidth { get; private set; }
    public double MapPixelHeight { get; private set; }

    // Le nom affiché de la tour qu'on va construire, par exemple "Tour canon"
    public string SelectedTowerName
    {
        get
        {
            return selectedTowerType.Name;
        }
    }

    // La carte choisie dans le menu déroulant. Changer de carte relance une partie.
    public string SelectedMap
    {
        get
        {
            return selectedMap;
        }
        set
        {
            // Le menu peut renvoyer la même carte (ou rien) : dans ce cas on ne relance pas
            if (value == null || value == selectedMap)
            {
                return;
            }

            selectedMap = value;
            OnPropertyChanged(nameof(SelectedMap));
            StartNewGame();
        }
    }

    // La stratégie choisie dans le menu déroulant, appliquée à toutes les tours.
    // "get" : le menu la lit pour savoir laquelle surligner. "set" : le menu l'écrit quand on choisit.
    public IStrategy SelectedStrategy
    {
        get
        {
            return selectedStrategy;
        }
        set
        {
            selectedStrategy = value;

            // La stratégie appartient à la tour du Model, donc on passe par .Tower
            foreach (TowerViewModel towerViewModel in Towers)
            {
                towerViewModel.Tower.Strategy = selectedStrategy;
            }

            OnPropertyChanged(nameof(SelectedStrategy));
        }
    }

    // L'or vient du Model : on le relit à chaque fois, il faut juste prévenir la Vue quand il change
    public int Gold
    {
        get
        {
            return economy.Gold;
        }
    }

    // Le texte des vagues, selon l'état du WaveManager
    public string WaveText
    {
        get
        {
            switch (waveManager.State)
            {
                // Entre deux vagues : "Vague 2 / 5 dans 3 s"
                case WaveState.Countdown:
                    // Math.Ceiling arrondit vers le haut (2,1 s donne 3 s)
                    int seconds;
                    seconds = (int)Math.Ceiling(waveManager.CountdownRemaining);
                    return "Vague " + (waveManager.CurrentWave + 1) + " / " + waveManager.TotalWaves
                           + " dans " + seconds + " s";

                case WaveState.Finished:
                    return "Toutes les vagues sont terminées !";

                // Pendant une vague : "Vague 2 / 5"
                default:
                    return "Vague " + waveManager.CurrentWave + " / " + waveManager.TotalWaves;
            }
        }
    }

    public int BaseHealth
    {
        get
        {
            return playerBase.Health;
        }
    }

    // La tour sélectionnée, lue par le panneau (SelectedTower.Title, SelectedTower.Damage...)
    public TowerViewModel? SelectedTower
    {
        get
        {
            return selectedTower;
        }
    }

    // Vrai si une tour est sélectionnée : le panneau s'affiche
    public bool HasSelectedTower
    {
        get
        {
            return selectedTower != null;
        }
    }

    // Vrai quand la partie est finie : l'écran de fin s'affiche
    public bool IsGameOver
    {
        get
        {
            return isGameOver;
        }
    }

    // On teste isGameWon (et pas isGameOver, qui est vrai dans les deux cas)
    public string GameOverText
    {
        get
        {
            if (isGameWon)
            {
                return "Victoire !";
            }
            else
            {
                return "Défaite...";
            }
        }
    }

    // Le texte du bouton indique l'action que fera le clic
    public string PauseButtonText
    {
        get
        {
            if (isPaused)
            {
                return "Reprendre";
            }
            else
            {
                return "Pause";
            }
        }
    }

    public string SpeedButtonText
    {
        get
        {
            if (gameSpeed == 1)
            {
                return "Vitesse x2";
            }
            else
            {
                return "Vitesse x1";
            }
        }
    }

    // Le score de la partie, affiché sur l'écran de fin
    public string FinalScoreText
    {
        get
        {
            return finalScoreText;
        }
    }

    // Les lignes du classement, affichées sur l'écran de fin
    public ObservableCollection<string> BestScores { get; } = new ObservableCollection<string>();

    public MainViewModel()
    {
        // Relier chaque commande à la méthode qu'elle appelle quand on clique
        UpgradeTowerCommand = new RelayCommand(UpgradeSelectedTower);
        SellTowerCommand = new RelayCommand(SellSelectedTower);
        RestartCommand = new RelayCommand(StartNewGame);
        TogglePauseCommand = new RelayCommand(TogglePause);
        ToggleSpeedCommand = new RelayCommand(ToggleSpeed);

        // Les scores sont sauvegardés dans ...\AppData\Local\TowerDefense\scores.json
        // pour survivre d'un lancement à l'autre
        string scoresPath;
        scoresPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TowerDefense",
            "scores.json");

        scoreManager = new ScoreManager(new JsonScoreRepository(scoresPath));

        // Un bouton par type de tour inscrit dans la factory.
        // On crée une tour "pour voir" (jamais construite) juste pour lire son nom, son prix et sa couleur.
        towerFactory = TowerFactory.CreateDefault();

        foreach (string type in towerFactory.Types)
        {
            Tower example;
            example = towerFactory.Create(type, new Position(0, 0));

            TowerTypeViewModel towerType;
            towerType = new TowerTypeViewModel(type, example, OnTowerTypeSelected);

            TowerTypes.Add(towerType);
        }

        // Les cartes : tous les fichiers .txt copiés à côté du .exe
        string mapsFolder;
        mapsFolder = Path.Combine(AppContext.BaseDirectory, "Models", "Maps");

        // GetFiles renvoie les chemins complets ; Array.Sort les range par ordre alphabétique
        string[] mapFiles;
        mapFiles = Directory.GetFiles(mapsFolder, "*.txt");
        Array.Sort(mapFiles);

        foreach (string file in mapFiles)
        {
            // "C:\...\Models\Maps\map1.txt" devient "map1"
            Maps.Add(Path.GetFileNameWithoutExtension(file));
        }

        if (Maps.Count == 0)
        {
            throw new InvalidOperationException("Aucune carte (.txt) trouvée dans " + mapsFolder);
        }

        selectedMap = Maps[0];

        StartNewGame();
    }

    // Lance (ou relance) une partie complète. Appelée au démarrage, par "Rejouer" et quand on change de carte.
    private void StartNewGame()
    {
        // 0. Remise à zéro de ce qui reste de la partie précédente
        if (timer != null)
        {
            timer.Stop();
        }
        Tiles.Clear();
        Enemies.Clear();
        Towers.Clear();
        BestScores.Clear();
        selectedTower = null;
        selectedTowerType = TowerTypes[0];
        isGameOver = false;
        isGameWon = false;
        finalScoreText = "";
        isPaused = false;
        gameSpeed = 1;

        // 1. Charger la carte choisie.
        // AppContext.BaseDirectory = le dossier du .exe ; Path.Combine assemble le chemin avec le bon séparateur.
        string mapPath;
        mapPath = Path.Combine(AppContext.BaseDirectory, "Models", "Maps", selectedMap + ".txt");

        MapLoader loader;
        loader = new MapLoader();

        Map map;
        map = loader.Load(mapPath);

        MapWidth = map.Width;
        MapPixelWidth = map.Width * TileSize;
        MapPixelHeight = map.Height * TileSize;

        // 2. L'économie, la base et les tours : tout neuf.
        // Pas de type devant : on remplit les attributs déclarés en haut de la classe.
        economy = new Economy(100);
        playerBase = new PlayerBase(25);
        towerManager = new TowerManager(map, economy);

        // Stratégie par défaut : la première de la liste
        selectedStrategy = Strategies[0];

        // 3. Les cases, ligne par ligne (y), puis case par case (x)
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                Tile tile;
                tile = map.GetTile(x, y);

                // La case appellera OnTileClicked quand on clique dessus
                TileViewModel tileViewModel;
                tileViewModel = new TileViewModel(tile, OnTileClicked);

                Tiles.Add(tileViewModel);
            }
        }

        // 4. Le chemin que suivent les ennemis
        PathFinder pathFinder;
        pathFinder = new PathFinder();

        EnemyPath path;
        path = pathFinder.FindPath(map);

        // 5. Les ennemis. "+=" abonne une méthode à un événement (pattern Observer).
        enemyManager = new EnemyManager();
        enemyManager.EnemyKilled += OnEnemyKilled;
        enemyManager.EnemyReachedBase += OnEnemyReachedBase;

        // 6. Les vagues, lues depuis waves.json
        string wavesPath;
        wavesPath = Path.Combine(AppContext.BaseDirectory, "Models", "Waves", "waves.json");

        WaveConfig waveConfig;
        waveConfig = new WaveLoader().Load(wavesPath);

        // Le WaveManager crée les ennemis avec la factory d'ennemis et les ajoute à l'EnemyManager
        waveManager = new WaveManager(waveConfig, EnemyFactory.CreateDefault(), path, enemyManager);
        waveManager.EnemySpawned += OnEnemySpawned;

        // 7. La boucle de jeu : le timer appelle OnTick toutes les FrameTime secondes
        timer = new DispatcherTimer();
        timer.Interval = TimeSpan.FromSeconds(FrameTime);
        timer.Tick += OnTick;
        timer.Start();

        // 8. Prévenir la Vue que tout a changé
        OnPropertyChanged(nameof(MapWidth));
        OnPropertyChanged(nameof(MapPixelWidth));
        OnPropertyChanged(nameof(MapPixelHeight));
        OnPropertyChanged(nameof(Gold));
        OnPropertyChanged(nameof(BaseHealth));
        OnPropertyChanged(nameof(WaveText));
        OnPropertyChanged(nameof(IsGameOver));
        OnPropertyChanged(nameof(GameOverText));
        OnPropertyChanged(nameof(FinalScoreText));
        OnPropertyChanged(nameof(SelectedTower));
        OnPropertyChanged(nameof(HasSelectedTower));
        OnPropertyChanged(nameof(SelectedTowerName));
        OnPropertyChanged(nameof(SelectedStrategy));
        OnPropertyChanged(nameof(PauseButtonText));
        OnPropertyChanged(nameof(SpeedButtonText));
    }

    // Appelée par l'EnemyManager quand un ennemi meurt
    private void OnEnemyKilled(Enemy enemy)
    {
        economy.Add(enemy.Reward);
        OnPropertyChanged(nameof(Gold));
    }

    // Appelée par le WaveManager à chaque apparition d'un ennemi
    private void OnEnemySpawned(Enemy enemy)
    {
        EnemyViewModel enemyViewModel;
        enemyViewModel = new EnemyViewModel(enemy);

        Enemies.Add(enemyViewModel);
    }

    // Appelée par l'EnemyManager quand un ennemi arrive au bout du chemin
    private void OnEnemyReachedBase(Enemy enemy)
    {
        playerBase.TakeDamage(enemy.BaseDamage);
        OnPropertyChanged(nameof(BaseHealth));

        if (playerBase.IsDestroyed)
        {
            EndGame(false);
        }
    }

    // Termine la partie. won : true = victoire, false = défaite.
    private void EndGame(bool won)
    {
        // Si la partie est déjà finie (deux ennemis arrivent dans la même image),
        // on ne fait rien : le score n'est pas enregistré deux fois
        if (isGameOver)
        {
            return;
        }

        isGameOver = true;
        isGameWon = won;

        // "?." : appelle Stop() seulement si timer n'est pas null
        timer?.Stop();

        // Calculer et enregistrer le score de cette partie
        Score score;
        score = Score.Create(waveManager.CurrentWave, playerBase.Health, economy.Gold, won);
        scoreManager.Add(score);

        finalScoreText = "Score : " + score.Points;
        OnPropertyChanged(nameof(FinalScoreText));

        // Remplir le classement affiché
        BestScores.Clear();
        int rank;
        rank = 1;
        foreach (Score best in scoreManager.BestScores)
        {
            string line;
            line = rank + ".  " + best.Points + " pts  -  vague " + best.WaveReached;
            if (best.Won)
            {
                line = line + "  (victoire)";
            }

            // "dd/MM/yyyy" : jour/mois/année ("MM" = mois, "mm" = minutes)
            line = line + "  -  " + best.Date.ToString("dd/MM/yyyy");

            BestScores.Add(line);
            rank = rank + 1;
        }

        OnPropertyChanged(nameof(IsGameOver));
        OnPropertyChanged(nameof(GameOverText));
    }

    // Bouton Pause : arrête ou relance le timer.
    // Pendant la pause on peut encore construire, améliorer et revendre (les clics ne passent pas par OnTick).
    private void TogglePause()
    {
        if (isGameOver)
        {
            return;
        }

        if (isPaused)
        {
            timer?.Start();
            isPaused = false;
        }
        else
        {
            timer?.Stop();
            isPaused = true;
        }

        OnPropertyChanged(nameof(PauseButtonText));
    }

    // Bouton Vitesse : le timer garde le même rythme, c'est le deltaTime donné au Model qui est doublé (voir OnTick)
    private void ToggleSpeed()
    {
        if (gameSpeed == 1)
        {
            gameSpeed = 2;
        }
        else
        {
            gameSpeed = 1;
        }

        OnPropertyChanged(nameof(SpeedButtonText));
    }

    // Appelée par un bouton de la liste "Choisir une tour" (voir TowerTypeViewModel).
    // Une seule méthode pour toutes les tours, au lieu d'une méthode par tour.
    private void OnTowerTypeSelected(TowerTypeViewModel towerType)
    {
        selectedTowerType = towerType;
        OnPropertyChanged(nameof(SelectedTowerName));
    }

    // Un clic sur une case sélectionne la tour qui s'y trouve, ou construit si la case est libre
    private void OnTileClicked(TileViewModel tile)
    {
        if (isGameOver)
        {
            return;
        }

        Position position;
        position = new Position(tile.X, tile.Y);

        // Y a-t-il déjà une tour sur cette case ? (null si non)
        Tower? tower;
        tower = towerManager.GetTowerAt(position);

        if (tower != null)
        {
            SelectTower(FindTowerViewModel(tower));
        }
        else
        {
            SelectTower(null);
            BuildTower(tile.X, tile.Y);
        }
    }

    // Retrouve le TowerViewModel qui représente cette tour du Model.
    // "==" entre deux objets : vrai si c'est le même objet en mémoire.
    private TowerViewModel? FindTowerViewModel(Tower tower)
    {
        foreach (TowerViewModel towerViewModel in Towers)
        {
            if (towerViewModel.Tower == tower)
            {
                return towerViewModel;
            }
        }
        return null;
    }

    // Change la sélection (null = désélectionner) et prévient la Vue
    private void SelectTower(TowerViewModel? tower)
    {
        selectedTower = tower;
        OnPropertyChanged(nameof(SelectedTower));
        OnPropertyChanged(nameof(HasSelectedTower));
    }

    // Bouton "Améliorer"
    private void UpgradeSelectedTower()
    {
        if (selectedTower == null)
        {
            return;
        }

        // Upgrade renvoie false s'il n'y a pas assez d'or
        bool upgraded;
        upgraded = towerManager.Upgrade(selectedTower.Tower);

        if (upgraded)
        {
            selectedTower.Refresh();
            OnPropertyChanged(nameof(Gold));
        }
    }

    // Bouton "Revendre"
    private void SellSelectedTower()
    {
        if (selectedTower == null)
        {
            return;
        }

        bool sold;
        sold = towerManager.Sell(selectedTower.Tower);

        if (sold)
        {
            // On retire avant de désélectionner, sinon selectedTower vaudrait déjà null
            Towers.Remove(selectedTower);
            SelectTower(null);
            OnPropertyChanged(nameof(Gold));
        }
    }

    private void BuildTower(int x, int y)
    {
        Position position;
        position = new Position(x, y);

        // La factory crée la bonne tour à partir de la clé du type choisi (pattern Factory)
        Tower tower;
        tower = towerFactory.Create(selectedTowerType.Type, position);

        // La nouvelle tour suit la stratégie choisie dans le menu
        tower.Strategy = selectedStrategy;

        // Build renvoie false si la case n'est pas constructible ou s'il manque de l'or
        bool built;
        built = towerManager.Build(tower);

        if (built)
        {
            OnPropertyChanged(nameof(Gold));

            TowerViewModel towerViewModel;
            towerViewModel = new TowerViewModel(tower);

            Towers.Add(towerViewModel);
        }
    }

    // Appelée 30 fois par seconde par le DispatcherTimer.
    // "object? sender, EventArgs e" : la signature imposée par l'événement Tick (on ne s'en sert pas).
    private void OnTick(object? sender, EventArgs e)
    {
        // Le temps "vécu" par le Model pendant cette image : 2 fois plus en vitesse x2
        double deltaTime;
        deltaTime = FrameTime * gameSpeed;

        // 1. Les vagues : compte à rebours et apparition des ennemis
        waveManager.Update(deltaTime);
        OnPropertyChanged(nameof(WaveText));

        // 2. Les ennemis avancent (et subissent leurs effets)
        enemyManager.Update(deltaTime);

        // 3. Les tours tirent
        towerManager.Update(deltaTime, enemyManager);

        // 4. On retire du Model les ennemis morts ou arrivés (c'est ici que la défaite peut arriver)
        enemyManager.RemoveFinishedEnemies();

        // 5. Victoire : toutes les vagues sont passées et plus aucun ennemi en jeu.
        //    "!isGameOver" : si la base vient de tomber dans cette même image, c'est une défaite.
        if (waveManager.State == WaveState.Finished && !enemyManager.HasEnemies && !isGameOver)
        {
            EndGame(true);
        }

        // 6. L'affichage suit. On parcourt à l'envers pour pouvoir retirer sans sauter d'élément.
        for (int i = Enemies.Count - 1; i >= 0; i--)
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
