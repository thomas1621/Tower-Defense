# Rapport : Tower Defense

## 1. Introduction

Ce rapport présente notre Tower Defense réalisé en binôme. Notre version propose une carte chargée depuis un fichier (avec un menu pour en choisir une autre), trois tours (basique, canon et glace) qu'on peut construire, améliorer et revendre, trois types d'ennemis, cinq vagues décrites dans un fichier JSON, trois stratégies de ciblage modifiables en jeu et un classement des dix meilleurs scores. Comme fonctionnalité supplémentaire, nous avons ajouté la pause et la vitesse x2.

Nous présentons d'abord cette fonctionnalité, puis les diagrammes de classes, de séquence et d'activité, les design patterns et principes SOLID utilisés, et enfin la façon d'ajouter une nouvelle tour ou un nouvel ennemi.

## 2. Fonctionnalité supplémentaire : pause et vitesse x2

### La pause

Pendant une partie, le joueur doit souvent acheter, améliorer ou revendre des tours alors que les ennemis avancent. Faire ces choix en temps réel est difficile et provoque des erreurs de clic. Nous avons donc ajouté un bouton Pause : le jeu est gelé (les ennemis, les tours et le compte à rebours des vagues s'arrêtent), et le joueur peut réfléchir et réorganiser sa défense.

La pause arrête simplement le `DispatcherTimer` de la boucle de jeu. Comme les clics ne passent pas par cette boucle, on peut quand même construire, améliorer et revendre pendant la pause. Nous l'avons gardé volontairement : c'est justement le moment où le joueur a le temps de réfléchir.

### L'accélération x2

À l'inverse, certaines vagues contiennent des ennemis très lents et très résistants, et peuvent durer longtemps sans que le joueur ait quoi que ce soit à faire. Le bouton x2 double alors la vitesse du jeu.

Nous avions deux possibilités : faire tourner le timer deux fois plus vite, ou doubler le temps (`deltaTime`) donné au Model à chaque image. Nous avons choisi la deuxième, parce que la première double aussi les calculs et les rafraîchissements de l'écran. Comme tout le Model dépend du `deltaTime`, tout reste cohérent : les ennemis avancent deux fois plus loin, les tours rechargent deux fois plus vite et le compte à rebours des vagues descend deux fois plus vite.

« Rejouer » remet la pause et la vitesse à zéro, pour qu'une nouvelle partie ne commence jamais en pause ou en accéléré.

## 3. Diagramme de classes

Le diagramme complet étant illisible en un seul morceau, nous l'avons découpé en trois parties.

**Les tours et l'économie**

```mermaid
classDiagram
    class Tower {
        <<abstract>>
        +Position Position
        +string Name
        +string ColorName
        +double Range
        +double Damage
        +int Cost
        +int Level
        +int UpgradeCost
        +int SellValue
        +IStrategy Strategy
        +Upgrade()
        +Update(double deltaTime, EnemyManager enemies)
        #OnUpgrade()
        #Attack(Enemy target, IReadOnlyList~Enemy~ inRange)
    }
    Tower <|-- BasicTower
    Tower <|-- CannonTower
    Tower <|-- FrostTower

    class IStrategy {
        <<interface>>
        +string Name
        +chooseTarget(IReadOnlyList~Enemy~ candidates) Enemy
    }
    IStrategy <|.. FirstEnemyStrategy
    IStrategy <|.. FastestEnemyStrategy
    IStrategy <|.. StrongestEnemyStrategy
    Tower --> "1" IStrategy : cible avec

    class TowerFactory {
        +IReadOnlyList~string~ Types
        +Register(string type, Func creator)
        +Create(string type, Position position) Tower
        +CreateDefault()$ TowerFactory
    }
    TowerFactory ..> Tower : crée

    class TowerManager {
        +GetTowerAt(Position position) Tower
        +Build(Tower tower) bool
        +Upgrade(Tower tower) bool
        +Sell(Tower tower) bool
        +Update(double deltaTime, EnemyManager enemies)
    }
    TowerManager "1" o-- "*" Tower : gère
    TowerManager --> Map : vérifie les cases
    TowerManager --> IWallet : paie avec

    class IWallet {
        <<interface>>
        +int Gold
        +TrySpend(int amount) bool
        +Add(int amount)
    }
    IWallet <|.. Economy
    FrostTower ..> SlowEffect : crée
```

**Les ennemis, les effets et les vagues**

```mermaid
classDiagram
    class Enemy {
        <<abstract>>
        +double MaxHealth
        +double Health
        +double Speed
        +double CurrentSpeed
        +int BaseDamage
        +int Reward
        +string ColorName
        +bool IsDead
        +bool HasReachedEnd
        +AddEffect(IEffect effect)
        +Update(double deltaTime)
        +TakeDamage(double damage)
    }
    Enemy <|-- FastEnemy
    Enemy <|-- TankEnemy
    Enemy <|-- FlyingEnemy
    Enemy --> EnemyPath : suit

    class IEffect {
        <<interface>>
        +double SpeedMultiplier
        +bool IsFinished
        +Update(double deltaTime, Enemy enemy)
    }
    IEffect <|.. SlowEffect
    IEffect <|.. PoisonEffect
    Enemy "1" *-- "*" IEffect : subit

    class EnemyManager {
        +bool HasEnemies
        +event EnemyKilled
        +event EnemyReachedBase
        +AddEnemy(Enemy enemy)
        +Update(double deltaTime)
        +RemoveFinishedEnemies()
        +GetEnemiesInRange(Position position, double range) List~Enemy~
    }
    EnemyManager "1" o-- "*" Enemy : gère

    class EnemyFactory {
        +Register(string type, Func creator)
        +Create(string type, EnemyPath path) Enemy
        +CreateDefault()$ EnemyFactory
    }
    EnemyFactory ..> Enemy : crée

    class WaveManager {
        +WaveState State
        +int CurrentWave
        +int TotalWaves
        +event EnemySpawned
        +Update(double deltaTime)
    }
    WaveManager --> WaveConfig : lit
    WaveManager --> EnemyFactory : crée les ennemis avec
    WaveManager --> EnemyManager : ajoute les ennemis dans
    WaveLoader ..> WaveConfig : lit waves.json
```

**La base et les scores**

```mermaid
classDiagram
    class PlayerBase {
        +int MaxHealth
        +int Health
        +bool IsDestroyed
        +TakeDamage(int damage)
    }

    class Score {
        +int Points
        +int WaveReached
        +bool Won
        +DateTime Date
        +Create(int waveReached, int baseHealth, int gold, bool won)$ Score
    }

    class IScoreRepository {
        <<interface>>
        +Load() List~Score~
        +Save(List~Score~ scores)
    }
    IScoreRepository <|.. JsonScoreRepository

    class ScoreManager {
        +IReadOnlyList~Score~ BestScores
        +Add(Score score) int
    }
    ScoreManager --> IScoreRepository : charge et sauvegarde avec
    ScoreManager "1" o-- "0..10" Score : garde les meilleurs

    MainViewModel --> ScoreManager
    MainViewModel --> PlayerBase
```

## 4. Diagramme de séquence : construire une tour

Le joueur clique sur une case libre pour y construire une tour. Le `TowerManager` vérifie la case avant de demander le paiement : un mauvais clic (sur l'herbe ou sur une case occupée) ne fait donc jamais perdre d'or.

```mermaid
sequenceDiagram
    actor J as Joueur
    participant V as Vue (MainWindow)
    participant T as TileViewModel
    participant M as MainViewModel
    participant F as TowerFactory
    participant TM as TowerManager
    participant W as IWallet (Economy)

    J->>V: clique sur une case
    V->>T: ClickCommand
    T->>M: OnTileClicked(case)
    M->>TM: GetTowerAt(position)
    TM-->>M: null (pas de tour sur cette case)
    M->>F: Create(type choisi, position)
    F-->>M: nouvelle tour
    M->>TM: Build(tour)
    TM->>TM: la case est-elle constructible et libre ?
    TM->>W: TrySpend(prix)
    W-->>TM: true
    TM-->>M: true
    M->>M: Towers.Add(new TowerViewModel(tour))
    M-->>V: OnPropertyChanged(Gold)
    V-->>J: la tour apparaît et l'or diminue
```

## 5. Diagramme d'activité : une image de la boucle de jeu

Le `DispatcherTimer` appelle `OnTick` 30 fois par seconde. Nous retirons les ennemis morts ou arrivés seulement après le tir des tours, et nous vérifions la victoire seulement après ce retrait. Sinon, on pourrait déclarer une victoire alors que la base vient de tomber dans la même image.

```mermaid
flowchart TD
    START((Début)) --> TICK["Le timer appelle OnTick"]
    TICK --> DT["deltaTime = durée d'une image x vitesse du jeu"]
    DT --> WAVE["Le WaveManager avance : compte à rebours ou apparition d'ennemis"]
    WAVE --> MOVE["Chaque ennemi subit ses effets puis avance sur le chemin"]
    MOVE --> SHOOT["Chaque tour recharge, choisit une cible avec sa stratégie et tire"]
    SHOOT --> REMOVE["On retire les ennemis morts ou arrivés à la base"]
    REMOVE --> EVENTS["Ennemi mort : le joueur gagne de l'or. Ennemi arrivé : la base perd des PV"]
    EVENTS --> LOST{"Base détruite ?"}
    LOST -- oui --> DEFEAT["Défaite : arrêt du timer et enregistrement du score"]
    DEFEAT --> END((Fin))
    LOST -- non --> WON{"Toutes les vagues finies et plus aucun ennemi ?"}
    WON -- oui --> VICTORY["Victoire : arrêt du timer et enregistrement du score"]
    VICTORY --> END
    WON -- non --> DISPLAY["Mise à jour de l'affichage des ennemis"]
    DISPLAY --> WAIT["Attente de l'image suivante"]
    WAIT --> TICK
```

## 6. Design patterns utilisés

### 6.1 Strategy : le choix de la cible des tours

**Problème.** Une tour doit choisir quel ennemi attaquer, et le joueur veut pouvoir changer cette règle pendant la partie (viser l'ennemi le plus avancé, le plus rapide ou le plus résistant).

**Sans le pattern.** Toutes les règles auraient été écrites dans la classe `Tower`, dans une suite de `if` / `else`. Pour ajouter une règle, il aurait fallu rouvrir `Tower` et risquer de casser celles qui fonctionnent déjà.

**Avec le pattern.** Nous avons créé l'interface `IStrategy`, qui impose une méthode `chooseTarget`. Chaque règle est une classe séparée qui respecte cette interface : `FirstEnemyStrategy`, `FastestEnemyStrategy` et `StrongestEnemyStrategy`. Chaque tour possède une propriété `IStrategy Strategy` et l'appelle pour choisir sa cible, sans savoir quelle règle se cache derrière.

Nous avons choisi une stratégie globale : le menu déroulant change la stratégie de toutes les tours d'un coup, et les tours construites ensuite reçoivent la stratégie choisie. Comme une stratégie ne retient rien, toutes les tours peuvent partager le même objet.

**Intérêt.** Ajouter une nouvelle règle de ciblage revient à créer une nouvelle classe, sans toucher à `Tower`. Nous avons réutilisé la même idée pour les effets : l'ennemi garde une liste d'`IEffect` et les applique sans savoir s'il s'agit d'un ralentissement ou d'un poison.

### 6.2 Observer : la réaction aux événements du jeu

**Problème.** Quand un ennemi meurt, le joueur doit gagner de l'or. Quand un ennemi arrive au bout du chemin, la base doit perdre des points de vie. Mais `EnemyManager` a pour seul rôle de gérer les ennemis. Il ne doit pas connaître l'économie, la base du joueur ni l'interface.

**Sans le pattern.** `EnemyManager` aurait appelé directement `economy.Add()` et `playerBase.TakeDamage()`. Il aurait dépendu de plusieurs autres classes, serait devenu difficile à tester seul, et aurait pris en charge des règles qui ne sont pas les siennes.

**Avec le pattern.** `EnemyManager` déclare des événements (`EnemyKilled` et `EnemyReachedBase`) et les déclenche pour annoncer ce qui vient de se passer. Le `MainViewModel` s'y abonne avec `+=` et décide quoi faire : donner l'or de la récompense ou retirer des points de vie à la base. `WaveManager` fait de même avec `EnemySpawned`, pour que le ViewModel crée de quoi afficher chaque nouvel ennemi. Le timer (`timer.Tick += OnTick`) et les bindings (`OnPropertyChanged`) reposent sur le même principe.

**Intérêt.** Celui qui émet l'événement ne connaît pas ceux qui l'écoutent. On peut ajouter de nouveaux abonnés (sons, statistiques) sans modifier `EnemyManager`.

### 6.3 Factory : la création des tours et des ennemis

**Problème.** Le jeu doit créer des tours et des ennemis à partir d'un nom : le type de tour choisi par le joueur, ou le type d'ennemi écrit dans `waves.json`.

**Sans le pattern.** Au début, notre `TowerFactory` contenait un `switch` sur le nom de la tour. Ajouter une tour obligeait à modifier ce `switch`, mais aussi le `MainViewModel` (une commande et un prix par tour), le XAML (un bouton par tour) et le `TowerViewModel` (un `if` par tour pour la couleur) : cinq endroits pour une seule tour.

**Avec le pattern.** `TowerFactory` et `EnemyFactory` sont des factories « à enregistrement » : un dictionnaire associe chaque nom à la fonction qui crée l'objet, et chaque type est inscrit une seule fois dans `CreateDefault` :

```csharp
factory.Register("BasicTower", position => new BasicTower(position));
factory.Register("CannonTower", position => new CannonTower(position));
factory.Register("FrostTower", position => new FrostTower(position));
```

Le `MainViewModel` parcourt la liste des types inscrits pour créer un bouton par tour, avec son nom, son prix et sa couleur. On retrouve aussi ce pattern dans `MapLoader` (une lettre du fichier devient une case du bon type) et dans `Score.Create` (le seul endroit qui calcule les points).

**Intérêt.** Ajouter un type se fait en une ligne, et le reste du jeu s'adapte tout seul.

### 6.4 Template Method : l'amélioration des tours

**Problème.** Toutes les tours s'améliorent de la même façon pour la partie commune (monter d'un niveau, augmenter le prix de la prochaine amélioration, compter l'or dépensé pour la revente), mais chacune gagne des choses différentes. Nous voulions que la tour de glace ralentisse plus fort et plus longtemps plutôt que de faire plus de dégâts, et que le canon ait une explosion plus large.

**Sans le pattern.** Chaque tour aurait réécrit toute la méthode d'amélioration, avec le risque d'oublier une étape commune.

**Avec le pattern.** `Upgrade()` fait la partie commune, puis appelle `OnUpgrade()`. Par défaut, `OnUpgrade()` augmente les dégâts et la portée. `CannonTower` et `FrostTower` la redéfinissent avec leurs propres améliorations.

**Intérêt.** Le déroulement de l'amélioration ne peut pas être cassé par une sous-classe, qui n'écrit que ce qui lui est propre.

## 7. Principes SOLID

### 7.1 Single Responsibility (responsabilité unique)

Chaque classe n'a qu'un rôle. `Tower` décrit une tour : ses statistiques, sa recharge et sa façon d'attaquer. `TowerManager` construit, améliore, revend et fait tirer les tours. `EnemyManager` gère la liste des ennemis, `WaveManager` enchaîne les vagues, `Economy` tient le compte de l'or et `PlayerBase` celui des points de vie de la base. Pour les scores, `Score` contient les données d'une partie, `ScoreManager` gère le classement et `JsonScoreRepository` s'occupe du fichier. La lecture des fichiers est aussi séparée : `MapLoader` et `WaveLoader` lisent les fichiers, la carte et les vagues ne savent pas d'où elles viennent.

Par exemple, une `Tower` ne sait pas comment on la paie : c'est le `TowerManager` qui vérifie la case, demande le paiement puis ajoute la tour. Si la formule du score change, seul `Score` est modifié, et si le format de sauvegarde change, seul `JsonScoreRepository` est modifié.

**Un choix d'organisation.** Nous n'avons pas fait un fichier par classe, mais un fichier par thème. `Tower.cs` contient la classe `Tower` et ses trois sous-classes, `Enemy.cs` la classe `Enemy` et ses trois ennemis, `Strategy.cs` l'interface `IStrategy` et ses trois stratégies, `Effects.cs` l'interface `IEffect` et ses effets, et `Tile.cs` tous les types de cases. Ces classes sont courtes et vont toujours ensemble : quand on travaille sur les tours, tout est sous les yeux. Ce regroupement ne change rien au principe, qui porte sur les classes et pas sur les fichiers : chaque classe garde un seul rôle. Les classes qui ont un rôle à part, comme `TowerFactory` ou `TowerManager`, ont leur propre fichier.

### 7.2 Open/Closed (ouvert / fermé)

C'est le principe qui nous a demandé le plus de travail, puisque l'énoncé demande d'ajouter des tours, des ennemis, des effets ou des cartes sans modifier le code existant. Nous l'avons appliqué de trois façons :

- **Chaque objet se décrit lui-même.** Au lieu que le ViewModel teste le type d'une tour (`if (tower is CannonTower)`) pour choisir sa couleur, chaque tour et chaque ennemi donne son nom et sa couleur (`Name`, `ColorName`).
- **Une interface et une liste.** Les tours utilisent une `IStrategy`, les ennemis une liste d'`IEffect`. Une nouvelle règle ou un nouvel effet est une nouvelle classe.
- **Un registre qu'on parcourt.** Les factories gardent la liste des tours et des ennemis qui existent, et le menu des cartes liste les fichiers `.txt` du dossier `Maps`.

La partie 8 montre ce que cela donne concrètement.

### 7.3 Liskov Substitution (substitution)

`BasicTower`, `CannonTower` et `FrostTower` héritent de `Tower`, et le `TowerManager` ne manipule que des `Tower`, sans savoir quel type de tour il traite. Chaque sous-classe respecte le contrat de la classe mère : `Attack` accepte toujours une cible et la liste des ennemis à portée. Le canon fait des dégâts de zone et la tour de glace ralentit, mais pour le reste du programme l'appel est le même. C'est pareil pour `OnUpgrade`, pour les ennemis (`EnemyManager` manipule des `Enemy`, qu'ils soient rapides, résistants ou volants) et pour les effets (un `Enemy` manipule des `IEffect` sans savoir si c'est un ralentissement ou un poison).

Grâce à ce principe, ajouter un nouveau type de tour ou d'ennemi ne demande aucune modification des classes qui les utilisent.

### 7.4 Interface Segregation (ségrégation des interfaces)

Nos interfaces sont petites et ne contiennent que le nécessaire. `IWallet` ne contient que ce dont le `TowerManager` a besoin : connaître l'or (`Gold`), payer (`TrySpend`) et rembourser (`Add`). `IStrategy` ne sait que choisir une cible, `IEffect` qu'agir sur un ennemi, et `IScoreRepository` que charger et sauvegarder des scores.

### 7.5 Dependency Inversion (inversion des dépendances)

Le `TowerManager` ne reçoit pas une `Economy` mais un `IWallet`, et le `ScoreManager` ne reçoit pas un `JsonScoreRepository` mais un `IScoreRepository`. Ils ne savent pas comment l'or est stocké ni que les scores sont dans un fichier JSON.

C'est ce qui rend ces classes testables : on peut donner au `ScoreManager` un faux dépôt qui garde les scores en mémoire, et vérifier qu'il trie bien les scores et n'en garde que dix, sans fichier et sans Avalonia.

## 8. Démonstration de l'extensibilité

### 8.1 Ajouter un nouveau type de tour

**1. Écrire la classe de la tour**, qui hérite de `Tower` : ses statistiques, son nom, sa couleur et sa façon d'attaquer (et `OnUpgrade` si elle s'améliore à sa façon).

```csharp
public class PoisonTower : Tower
{
    private double poisonDamagePerSecond;
    private double poisonDuration;

    public PoisonTower(Position position)
        : base(position, range: 3.5, damage: 2.0, fireRate: 0.8, cost: 55, upgradeCost: 40)
    {
        poisonDamagePerSecond = 4.0;
        poisonDuration = 3.0;
    }

    public override string Name
    {
        get
        {
            return "Tour poison";
        }
    }

    public override string ColorName
    {
        get
        {
            return "MediumSeaGreen";
        }
    }

    protected override void Attack(Enemy target, IReadOnlyList<Enemy> inRange)
    {
        target.TakeDamage(Damage);
        target.AddEffect(new PoisonEffect(poisonDamagePerSecond, poisonDuration));
    }
}
```

**2. L'inscrire dans la factory**, avec une ligne dans `TowerFactory.CreateDefault()` :

```csharp
factory.Register("PoisonTower", position => new PoisonTower(position));
```

C'est tout : au lancement, le bouton de la tour apparaît avec son nom, son prix et sa couleur, et la construction, l'amélioration, la revente et les stratégies fonctionnent sans rien ajouter. Nous avons fait le test avec cette tour poison sans modifier aucun autre fichier, puis nous l'avons retirée pour garder les trois tours demandées. L'effet `PoisonEffect` est resté dans le code comme exemple.

### 8.2 Ajouter un nouveau type d'ennemi

1. Écrire la classe de l'ennemi, qui hérite de `Enemy` : points de vie, vitesse, dégâts à la base, récompense et couleur.
2. L'inscrire dans `EnemyFactory.CreateDefault()` avec `Register("NomDuType", path => new NouvelEnnemi(path))`.
3. Écrire son nom dans un groupe de `waves.json`.

Les vagues, l'affichage et les tours le prennent en charge sans modification.

## 9. Conclusion

a faire encore
