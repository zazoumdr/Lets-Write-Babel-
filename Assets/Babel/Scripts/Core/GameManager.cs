using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// The play loop:
    ///   write pages at a desk -> a book is finished -> carry it to a shelf -> earn coins
    ///   -> hire writers and bookkeepers, buy upgrades -> fill every shelf on the floor -> the staircase opens.
    /// Holds the money, the hires and the upgrades, finds work for the staff, and saves.
    /// One per scene.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Réglages")]
        [Tooltip("Le fichier de réglages (Game Config). Vide = valeurs par défaut. Menu Babel > Créer un Game Config pour en créer un.")]
        [SerializeField] GameConfig config;

        [Header("Personnel")]
        [Tooltip("Où apparaît le personnel embauché (dans la salle d'embauche).")]
        public Transform staffSpawn;
        [Tooltip("Un point dans l'ouverture entre la salle d'embauche et le hall : le personnel passe par là.")]
        public Transform staffDoor;
        [Tooltip("Où les bibliothécaires attendent quand il n'y a rien à faire. Ils se rangent en lignes de 4 à partir de ce point.")]
        public Transform bookkeeperRest;
        [Tooltip("Modèle d'écrivain (facultatif). Vide = forme provisoire. Les scripts nécessaires sont ajoutés tout seuls.")]
        public GameObject writerPrefab;
        [Tooltip("Modèle de bibliothécaire (facultatif). Vide = forme provisoire. Un enfant nommé « Hands » sert à porter les livres.")]
        public GameObject bookkeeperPrefab;
        [Tooltip("Modèle d'un livre, utilisé pour les piles sur les bureaux et dans les mains (facultatif). Vide = un bloc.")]
        public GameObject bookPrefab;

        [Header("Déplacements")]
        [Tooltip("Construit au lancement la zone où le personnel peut marcher, pour qu'il contourne les meubles. Décoche si tu as cuit ton propre NavMesh.")]
        public bool buildNavMeshAtStart = true;

        [Header("Pilier central")]
        [Tooltip("Le pilier au centre de l'étage. Le personnel en fait le tour au lieu de le traverser (inutile avec un NavMesh).")]
        public Transform pillar;
        [Tooltip("Rayon de la zone à contourner autour du pilier, en mètres (pilier + étagères).")]
        [Min(0)] public float pillarAvoidRadius = 4.5f;

        public GameState State { get; private set; }
        public GameConfig Config { get { return config; } }

        public event Action<string> Message;
        public event Action FloorCompleted;
        /// <summary>A shelf got its last book; the number is the bonus paid.</summary>
        public event Action<ShelfBay, double> ShelfFilled;

        readonly List<Desk> desks = new List<Desk>();
        readonly List<ShelfBay> shelves = new List<ShelfBay>();
        readonly List<WriterAgent> writers = new List<WriterAgent>();
        readonly List<BookkeeperAgent> bookkeepers = new List<BookkeeperAgent>();

        public IList<Desk> Desks { get { return desks; } }
        public IList<ShelfBay> Shelves { get { return shelves; } }
        public IList<WriterAgent> Writers { get { return writers; } }
        public IList<BookkeeperAgent> Bookkeepers { get { return bookkeepers; } }

        float autosaveTimer;
        bool loaded;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (config == null) config = ScriptableObject.CreateInstance<GameConfig>();
            Visuals.BookPrefab = bookPrefab;
            if (buildNavMeshAtStart && FindObjectsByType<RuntimeNavMesh>(FindObjectsSortMode.None).Length == 0)
                gameObject.AddComponent<RuntimeNavMesh>();
            State = new GameState();
            FixUpgradeArray();
        }

        void Start()
        {
            CollectWorld();
            Load();
            loaded = true;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void SetConfig(GameConfig c) { if (c != null) config = c; }

        void CollectWorld()
        {
            desks.Clear();
            desks.AddRange(FindObjectsByType<Desk>(FindObjectsSortMode.None));
            desks.Sort((a, b) => a.saveIndex != b.saveIndex ? a.saveIndex.CompareTo(b.saveIndex) : string.CompareOrdinal(a.name, b.name));
            shelves.Clear();
            shelves.AddRange(FindObjectsByType<ShelfBay>(FindObjectsSortMode.None));
            shelves.Sort((a, b) => a.saveIndex != b.saveIndex ? a.saveIndex.CompareTo(b.saveIndex) : string.CompareOrdinal(a.name, b.name));
        }

        void FixUpgradeArray()
        {
            int n = Upgrades.Count;
            if (State.upgradeLevels == null || State.upgradeLevels.Length != n)
            {
                var levels = new int[n];
                if (State.upgradeLevels != null)
                    for (int i = 0; i < Mathf.Min(n, State.upgradeLevels.Length); i++) levels[i] = State.upgradeLevels[i];
                State.upgradeLevels = levels;
            }
        }

        // ---------- numbers that upgrades change ----------

        public int Level(UpgradeId id) { return State.upgradeLevels[(int)id]; }

        /// <summary>Gain per level of the upgrade with this effect (0 if the Game Config has none).</summary>
        float Effect(UpgradeId id) { var u = config.Upgrade(id); return u != null ? u.effectPerLevel : 0f; }

        public float WriterLettersPerSecond { get { return config.writerLettersPerSecond * Mathf.Pow(1f + Effect(UpgradeId.Typewriters), Level(UpgradeId.Typewriters)); } }
        public float LettersPerKeystroke { get { return config.lettersPerKeystroke * Mathf.Pow(1f + Effect(UpgradeId.Quill), Level(UpgradeId.Quill)); } }
        public double BookValue { get { return config.baseBookValue * (1.0 + Effect(UpgradeId.Binding) * Level(UpgradeId.Binding)); } }
        public float BookkeeperSpeed { get { return config.bookkeeperSpeed * (1f + Effect(UpgradeId.Shoes) * Level(UpgradeId.Shoes)); } }
        public int BookkeeperCarry { get { return config.bookkeeperCarry + Mathf.RoundToInt(Effect(UpgradeId.Cart) * Level(UpgradeId.Cart)); } }
        public int PlayerCarryCapacity { get { return config.playerCarryCapacity + Mathf.RoundToInt(Effect(UpgradeId.Satchel) * Level(UpgradeId.Satchel)); } }
        public int DeskPileMax { get { return config.deskPileMax + Mathf.RoundToInt(Effect(UpgradeId.Trays) * Level(UpgradeId.Trays)); } }

        public double WriterCost { get { return config.writerBaseCost * Math.Pow(config.hireCostGrowth, State.writers); } }
        public double BookkeeperCost { get { return config.bookkeeperBaseCost * Math.Pow(config.hireCostGrowth, State.bookkeepers); } }

        public int ShelfCapacity { get { int t = 0; foreach (var s in shelves) t += s.Capacity; return t; } }
        public int BooksOnShelves { get { int t = 0; foreach (var s in shelves) t += s.Count; return t; } }

        public int WriterDeskCount { get { int t = 0; foreach (var d in desks) if (!d.isPlayerDesk) t++; return t; } }
        public int FreeWriterDesks { get { int t = 0; foreach (var d in desks) if (!d.isPlayerDesk && d.Occupant == null) t++; return t; } }
        public int BlockedWriters { get { int t = 0; foreach (var w in writers) if (w.IsBlocked) t++; return t; } }
        public float LettersPerSecond { get { int t = 0; foreach (var w in writers) if (w.IsSeated && !w.IsBlocked) t++; return t * WriterLettersPerSecond; } }

        /// <summary>A random length for a new book, between the Game Config's shortest and longest.</summary>
        public int RandomBookLength()
        {
            int lo = Mathf.Max(1, Mathf.Min(config.minBookLetters, config.maxBookLetters));
            int hi = Mathf.Max(lo, Mathf.Max(config.minBookLetters, config.maxBookLetters));
            return Mathf.Clamp(Mathf.FloorToInt(UnityEngine.Random.Range(lo, hi + 1f)), lo, hi);
        }

        // ---------- what the player can buy ----------

        public bool TryHireWriter()
        {
            Desk desk = FreeWriterDesk();
            if (desk == null) { Say("Every desk on this floor is taken."); return false; }
            double cost = WriterCost;
            if (State.coins < cost) { Say("Not enough coins."); return false; }
            State.coins -= cost;
            State.writers++;
            SpawnWriter(desk, true);
            Say("A monkey takes a seat at a typewriter.");
            return true;
        }

        public bool TryHireBookkeeper()
        {
            if (State.bookkeepers >= config.maxBookkeepers) { Say("This floor can't use more bookkeepers."); return false; }
            double cost = BookkeeperCost;
            if (State.coins < cost) { Say("Not enough coins."); return false; }
            State.coins -= cost;
            State.bookkeepers++;
            SpawnBookkeeper(true);
            Say("A bookkeeper rolls up their sleeves.");
            return true;
        }

        public bool TryBuyUpgrade(UpgradeId id)
        {
            UpgradeDef def = config.Upgrade(id);
            if (def == null) return false;
            int level = Level(id);
            if (level >= def.maxLevel) return false;
            double cost = def.CostAt(level);
            if (State.coins < cost) { Say("Not enough coins."); return false; }
            State.coins -= cost;
            State.upgradeLevels[(int)id] = level + 1;
            Say(def.displayName + " is now level " + (level + 1) + ".");
            return true;
        }

        // ---------- reports from the world ----------

        public void NotifyBookWritten()
        {
            State.booksWritten++;
            if (State.booksWritten == 1) Say("Your first book of nonsense is done. Press Esc to stand up, E to pick it up, then carry it to a shelf.");
        }

        public void NotifyBooksShelved(int n, ShelfBay bay = null)
        {
            if (n <= 0) return;
            State.booksShelved += n;
            double gain = n * BookValue;
            State.coins += gain;
            State.lifetimeCoins += gain;
            if (State.booksShelved == n) Say("Shelved. Every book on a shelf earns coins: spend them in the hiring room.");
            // The shelf just got its last book: bonus.
            if (bay != null && bay.Count >= bay.Capacity && bay.Count - n < bay.Capacity)
            {
                double bonus = bay.Capacity * BookValue * config.fullShelfBonus;
                if (bonus > 0)
                {
                    State.coins += bonus;
                    State.lifetimeCoins += bonus;
                    State.fullShelves++;
                    Say("Shelf full! +" + DebugHud.Fmt(bonus) + " bonus coins.");
                    if (ShelfFilled != null) ShelfFilled(bay, bonus);
                }
            }
            CheckFloorComplete();
        }

        void CheckFloorComplete()
        {
            if (State.floorComplete || ShelfCapacity <= 0 || BooksOnShelves < ShelfCapacity) return;
            State.floorComplete = true;
            Say("Every shelf on this floor is full. The staircase in the pillar is open.");
            if (FloorCompleted != null) FloorCompleted();
            Save();
        }

        public void Say(string msg) { if (Message != null) Message(msg); }

        // ---------- finding work for the staff ----------

        public Desk FreeWriterDesk()
        {
            foreach (var d in desks) if (!d.isPlayerDesk && d.Occupant == null) return d;
            return null;
        }

        /// <summary>The desk with the most books waiting; the nearest one breaks ties.</summary>
        public Desk FindDeskWithBooks(Vector3 from)
        {
            Desk best = null; int bestPile = 0; float bestDist = float.MaxValue;
            foreach (var d in desks)
            {
                int p = d.AvailablePile;
                if (p <= 0) continue;
                float dist = (d.ApproachPoint - from).sqrMagnitude;
                if (p > bestPile || (p == bestPile && dist < bestDist)) { best = d; bestPile = p; bestDist = dist; }
            }
            return best;
        }

        /// <summary>The nearest shelf bay that still has room.</summary>
        public ShelfBay FindShelfWithSpace(Vector3 from)
        {
            ShelfBay best = null; float bestDist = float.MaxValue;
            foreach (var s in shelves)
            {
                if (s.Free <= 0) continue;
                float dist = (s.ApproachPoint - from).sqrMagnitude;
                if (dist < bestDist) { best = s; bestDist = dist; }
            }
            return best;
        }

        public Vector3 RestPoint(BookkeeperAgent who)
        {
            Vector3 basePos = bookkeeperRest != null ? bookkeeperRest.position : Vector3.zero;
            int i = Mathf.Max(0, bookkeepers.IndexOf(who));
            return basePos + new Vector3((i % 4) * 0.9f, 0f, -(i / 4) * 0.9f);
        }

        void SpawnWriter(Desk desk, bool walkIn)
        {
            Vector3 start = walkIn && staffSpawn != null ? staffSpawn.position : desk.SeatPoint;
            var w = WriterAgent.Spawn(writerPrefab, desk, start, walkIn && staffDoor != null ? staffDoor.position : (Vector3?)null);
            writers.Add(w);
        }

        void SpawnBookkeeper(bool walkIn)
        {
            Vector3 start = walkIn && staffSpawn != null ? staffSpawn.position : (bookkeeperRest != null ? bookkeeperRest.position : Vector3.zero);
            var b = BookkeeperAgent.Spawn(bookkeeperPrefab, start, walkIn && staffDoor != null ? staffDoor.position : (Vector3?)null);
            bookkeepers.Add(b);
        }

        // ---------- time and saving ----------

        void Update()
        {
            State.playSeconds += Time.deltaTime;
            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer >= config.autosaveSeconds) { autosaveTimer = 0f; Save(); }
        }

        void OnApplicationPause(bool paused) { if (paused) Save(); }
        void OnApplicationQuit() { Save(); }

        public string SavePath { get { return Path.Combine(Application.persistentDataPath, config != null ? config.saveFileName : "babel-save.json"); } }

        public void Save()
        {
            if (!loaded) return;
            State.deskProgress.Clear();
            State.deskPiles.Clear();
            State.deskBookLengths.Clear();
            foreach (var d in desks) { State.deskProgress.Add(d.Progress); State.deskPiles.Add(d.Pile); State.deskBookLengths.Add(d.BookLength); }
            State.shelfCounts.Clear();
            foreach (var s in shelves) State.shelfCounts.Add(s.Count);
            int inTransit = 0;
            foreach (var b in bookkeepers) inTransit += b.Carrying;
            State.booksInTransit = inTransit;
            State.playerCarrying = PlayerInteractor.Instance != null ? PlayerInteractor.Instance.Carrying : 0;
            State.savedAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(State, true)); }
            catch (Exception e) { Debug.LogWarning("Babel: could not save: " + e.Message); }
        }

        void Load()
        {
            if (File.Exists(SavePath))
            {
                try
                {
                    var s = JsonUtility.FromJson<GameState>(File.ReadAllText(SavePath));
                    if (s != null) State = s;
                }
                catch (Exception e) { Debug.LogWarning("Babel: could not read the save, starting fresh: " + e.Message); }
            }
            FixUpgradeArray();

            for (int i = 0; i < desks.Count; i++)
            {
                float progress = i < State.deskProgress.Count ? State.deskProgress[i] : 0f;
                int pile = i < State.deskPiles.Count ? State.deskPiles[i] : 0;
                int length = i < State.deskBookLengths.Count ? State.deskBookLengths[i] : 0;
                desks[i].Restore(progress, pile, length);
            }
            for (int i = 0; i < shelves.Count; i++)
                shelves[i].Restore(i < State.shelfCounts.Count ? State.shelfCounts[i] : 0);

            // Books that were in a bookkeeper's arms go back on the player's desk.
            if (State.booksInTransit > 0 && desks.Count > 0)
            {
                Desk home = desks[0];
                foreach (var d in desks) if (d.isPlayerDesk) { home = d; break; }
                home.AddBooks(State.booksInTransit);
                State.booksInTransit = 0;
            }

            // Staff come back already at work.
            int seated = 0;
            for (int i = 0; i < State.writers; i++)
            {
                Desk d = FreeWriterDesk();
                if (d == null) break;
                SpawnWriter(d, false);
                seated++;
            }
            State.writers = seated;
            for (int i = 0; i < State.bookkeepers; i++) SpawnBookkeeper(false);

            if (PlayerInteractor.Instance != null) PlayerInteractor.Instance.SetCarrying(State.playerCarrying);
            if (State.booksShelved == 0 && State.booksWritten == 0)
                Say("Sit at your desk (E) and type on your keyboard: every key writes a letter. When the book is long enough, it is done.");
        }

        /// <summary>Deletes the save and starts again from nothing, without reloading the scene.</summary>
        public void EraseSaveAndRestart()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); }
            catch (Exception e) { Debug.LogWarning("Babel: could not delete the save: " + e.Message); }
            if (!Application.isPlaying || State == null) return;
            foreach (var w in writers) if (w != null) Destroy(w.gameObject);
            foreach (var b in bookkeepers) if (b != null) Destroy(b.gameObject);
            writers.Clear();
            bookkeepers.Clear();
            State = new GameState();
            FixUpgradeArray();
            foreach (var d in desks) { d.Occupant = null; d.Restore(0f, 0); }
            foreach (var s in shelves) s.Restore(0);
            if (PlayerInteractor.Instance != null) PlayerInteractor.Instance.SetCarrying(0);
            autosaveTimer = 0f;
            Say("The library is empty again. Sit at your desk (E) and type to write.");
        }

        // ---------- test tools (right-click the component, or the buttons in its Inspector) ----------

        /// <summary>Gives coins, for testing.</summary>
        public void AddCoins(double amount)
        {
            if (State == null) return;
            State.coins += amount;
            Say("+" + amount + " coins (test).");
        }

        [ContextMenu("Test : donner 1000 pièces")]
        void Give1000() { if (Application.isPlaying) AddCoins(1000); }

        [ContextMenu("Test : remplir toutes les étagères")]
        public void FillAllShelves()
        {
            if (!Application.isPlaying) return;
            foreach (var s in shelves) s.ShelveDirect(s.Free);
        }

        [ContextMenu("Sauvegarder maintenant")]
        void SaveNow() { if (Application.isPlaying) { Save(); Say("Saved."); } }

        [ContextMenu("Effacer la sauvegarde")]
        void EraseNow() { EraseSaveAndRestart(); }

        /// <summary>Gives every desk and shelf bay in the scene its own save number: your desk first, then by position.</summary>
        [ContextMenu("Renuméroter bureaux et étagères")]
        public void RenumberWorld()
        {
            var ds = new List<Desk>(FindObjectsByType<Desk>(FindObjectsSortMode.None));
            ds.Sort((a, b) =>
            {
                if (a.isPlayerDesk != b.isPlayerDesk) return a.isPlayerDesk ? -1 : 1;
                return ComparePositions(a.transform.position, b.transform.position);
            });
            for (int i = 0; i < ds.Count; i++) { ds[i].saveIndex = i; MarkDirty(ds[i]); }
            var ss = new List<ShelfBay>(FindObjectsByType<ShelfBay>(FindObjectsSortMode.None));
            ss.Sort((a, b) => ComparePositions(a.transform.position, b.transform.position));
            for (int i = 0; i < ss.Count; i++) { ss[i].saveIndex = i; MarkDirty(ss[i]); }
            Debug.Log("Babel: " + ds.Count + " desks and " + ss.Count + " shelf bays renumbered. Erase the old save if the layout changed.");
        }

        static int ComparePositions(Vector3 a, Vector3 b)
        {
            int c = (-a.z).CompareTo(-b.z);
            return Mathf.Abs(a.z - b.z) > 0.5f ? c : a.x.CompareTo(b.x);
        }

        static void MarkDirty(UnityEngine.Object o)
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(o);
#endif
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            if (staffSpawn != null) Gizmos.DrawWireSphere(staffSpawn.position + Vector3.up * 0.1f, 0.3f);
            if (staffDoor != null) Gizmos.DrawWireSphere(staffDoor.position + Vector3.up * 0.1f, 0.3f);
            if (staffSpawn != null && staffDoor != null) Gizmos.DrawLine(staffSpawn.position, staffDoor.position);
            if (bookkeeperRest != null)
                for (int i = 0; i < 8; i++)
                    Gizmos.DrawWireCube(bookkeeperRest.position + new Vector3((i % 4) * 0.9f, 0.05f, -(i / 4) * 0.9f), new Vector3(0.5f, 0.1f, 0.5f));
            if (pillar != null && pillarAvoidRadius > 0f)
            {
                Gizmos.color = Color.red;
                Vector3 c = pillar.position;
                Vector3 prev = c + new Vector3(pillarAvoidRadius, 0.05f, 0f);
                for (int i = 1; i <= 48; i++)
                {
                    float a = i * Mathf.PI * 2f / 48f;
                    Vector3 p = c + new Vector3(Mathf.Cos(a) * pillarAvoidRadius, 0.05f, Mathf.Sin(a) * pillarAvoidRadius);
                    Gizmos.DrawLine(prev, p);
                    prev = p;
                }
            }
        }
    }
}
