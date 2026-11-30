using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        public event Action<Room> RoomCompleted;
        public event Action<Passage> PassageOpened;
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
            var nav = FindAnyObjectByType<RuntimeNavMesh>();
            if (nav != null) nav.Rebuild(); // now that the rooms are known
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void SetConfig(GameConfig c) { if (c != null) config = c; }

        readonly List<Room> rooms = new List<Room>();
        readonly List<Passage> passages = new List<Passage>();
        public IList<Room> Rooms { get { return rooms; } }

        void CollectWorld()
        {
            rooms.Clear();
            rooms.AddRange(FindObjectsByType<Room>(FindObjectsSortMode.None));
            foreach (var r in rooms) r.CacheVisuals();
            passages.Clear();
            passages.AddRange(FindObjectsByType<Passage>(FindObjectsSortMode.None));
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

        public int WriterDeskCount { get { int t = 0; foreach (var d in desks) if (!d.isPlayerDesk && IsRoomUnlocked(RoomOf(d))) t++; return t; } }
        public int FreeWriterDesks { get { int t = 0; foreach (var d in desks) if (!d.isPlayerDesk && d.Occupant == null && IsRoomUnlocked(RoomOf(d))) t++; return t; } }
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
            State.writerDesks.Add(desk.saveIndex);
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
            int zone = ZoneForNewBookkeeper();
            SpawnBookkeeper(true, zone);
            State.bookkeeperZones.Add(zone);
            Say(zone == 0 ? "A bookkeeper rolls up their sleeves." : "A bookkeeper rolls up their sleeves and climbs the ladder.");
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
            if (bay != null) CheckRoom(RoomOf(bay), false);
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
        }

        public void Say(string msg) { if (Message != null) Message(msg); }

        // ---------- finding work for the staff ----------

        public Desk FreeWriterDesk()
        {
            foreach (var d in desks) if (!d.isPlayerDesk && d.Occupant == null && IsRoomUnlocked(RoomOf(d))) return d;
            return null;
        }

        /// <summary>The desk with the most books waiting; the nearest one breaks ties.</summary>
        public Desk FindDeskWithBooks(Vector3 from, int zone = 0)
        {
            Desk best = null; int bestPile = 0; float bestDist = float.MaxValue;
            foreach (var d in desks)
            {
                if (ZoneOf(RoomOf(d)) != zone) continue;
                int p = d.AvailablePile;
                if (p <= 0) continue;
                float dist = (d.ApproachPoint - from).sqrMagnitude;
                if (p > bestPile || (p == bestPile && dist < bestDist)) { best = d; bestPile = p; bestDist = dist; }
            }
            return best;
        }

        /// <summary>The nearest shelf bay that still has room.</summary>
        public ShelfBay FindShelfWithSpace(Vector3 from, int zone = 0)
        {
            ShelfBay best = null; float bestDist = float.MaxValue;
            foreach (var s in shelves)
            {
                if (s.Free <= 0) continue;
                var room = RoomOf(s);
                if (!IsRoomUnlocked(room) || ZoneOf(room) != zone) continue;
                float dist = (s.ApproachPoint - from).sqrMagnitude;
                if (dist < bestDist) { best = s; bestDist = dist; }
            }
            return best;
        }

        public Vector3 RestPoint(BookkeeperAgent who)
        {
            Vector3 basePos = bookkeeperRest != null ? bookkeeperRest.position : Vector3.zero;
            var zoneRoom = ZoneRoom(who != null ? who.zone : 0);
            if (zoneRoom != null && zoneRoom.restPoint != null) basePos = zoneRoom.restPoint.position;
            int i = 0;
            foreach (var b in bookkeepers) { if (b == who) break; if (b != null && who != null && b.zone == who.zone) i++; }
            return basePos + new Vector3((i % 4) * 0.9f, 0f, -(i / 4) * 0.9f);
        }

        void SpawnWriter(Desk desk, bool walkIn)
        {
            if (ZoneOf(RoomOf(desk)) != 0) walkIn = false; // no walking up ladders: they start at their desk
            Vector3 start = walkIn && staffSpawn != null ? staffSpawn.position : desk.SeatPoint;
            var w = WriterAgent.Spawn(writerPrefab, desk, start, walkIn && staffDoor != null ? staffDoor.position : (Vector3?)null);
            writers.Add(w);
        }

        void SpawnBookkeeper(bool walkIn, int zone)
        {
            Vector3 start;
            Vector3? via = null;
            var zoneRoom = ZoneRoom(zone);
            if (zone == 0)
            {
                start = walkIn && staffSpawn != null ? staffSpawn.position : (bookkeeperRest != null ? bookkeeperRest.position : Vector3.zero);
                if (walkIn && staffDoor != null) via = staffDoor.position;
            }
            else start = zoneRoom != null && zoneRoom.staffSpawn != null ? zoneRoom.staffSpawn.position
                : (zoneRoom != null && zoneRoom.restPoint != null ? zoneRoom.restPoint.position : Vector3.zero);
            var b = BookkeeperAgent.Spawn(bookkeeperPrefab, start, via);
            b.zone = zone;
            bookkeepers.Add(b);
        }

        /// <summary>The group of rooms that needs a new bookkeeper most: the most writers per bookkeeper.</summary>
        int ZoneForNewBookkeeper()
        {
            int bestZone = 0; float bestNeed = -1f;
            var zones = new List<int>();
            foreach (var r in rooms) if (IsRoomUnlocked(r) && !zones.Contains(r.zone)) zones.Add(r.zone);
            if (!zones.Contains(0)) zones.Add(0);
            foreach (int z in zones)
            {
                int w = 0, k = 0;
                foreach (var wr in writers) if (wr != null && ZoneOf(RoomOf(wr.Desk)) == z) w++;
                foreach (var b in bookkeepers) if (b != null && b.zone == z) k++;
                bool hasShelves = false;
                foreach (var s in shelves) { var r = RoomOf(s); if (ZoneOf(r) == z && IsRoomUnlocked(r) && s.Free > 0) { hasShelves = true; break; } }
                if (!hasShelves && z != 0) continue;
                float need = (w + (z == 0 ? 1 : 0.5f)) / (k + 1f);
                if (need > bestNeed) { bestNeed = need; bestZone = z; }
            }
            return bestZone;
        }

        // ---------- rooms, passages, items ----------

        readonly Dictionary<Component, Room> roomOf = new Dictionary<Component, Room>();

        /// <summary>The room a desk, bookcase or passage belongs to (remembered: it is asked thousands of times).</summary>
        public Room RoomOf(Component c)
        {
            if (c == null) return null;
            Room r;
            if (roomOf.TryGetValue(c, out r)) return r;
            r = c.GetComponentInParent<Room>();
            roomOf[c] = r;
            return r;
        }
        public static int ZoneOf(Room r) { return r != null ? r.zone : 0; }
        public Room FindRoom(string id) { foreach (var r in rooms) if (r.roomId == id) return r; return null; }
        Room ZoneRoom(int zone) { foreach (var r in rooms) if (r.zone == zone && (r.staffSpawn != null || r.restPoint != null)) return r; return null; }

        /// <summary>The room the point is in, or null between rooms.</summary>
        public Room RoomAt(Vector3 p) { foreach (var r in rooms) if (r.Contains(p)) return r; return null; }

        public bool IsRoomComplete(string id) { return State.roomsComplete.Contains(id); }

        public bool IsRoomUnlocked(Room r)
        {
            if (r == null || r.startsUnlocked) return true;
            foreach (var p in passages) if (p.leadsTo == r.roomId && p.IsOpen && p.kind != PassageKind.Climb) return true;
            return false;
        }

        public int RoomCapacity(Room r) { int t = 0; foreach (var s in shelves) if (RoomOf(s) == r) t += s.Capacity; return t; }
        public int RoomBooks(Room r) { int t = 0; foreach (var s in shelves) if (RoomOf(s) == r) t += s.Count; return t; }

        public bool HasItem(string id) { return !string.IsNullOrEmpty(id) && State.items.Contains(id); }

        public void GiveItem(string id)
        {
            if (string.IsNullOrEmpty(id) || State.items.Contains(id)) return;
            State.items.Add(id);
        }

        public bool IsPassageOpen(string id) { return State.passagesOpen.Contains(id); }

        // ---------- saving by number ----------

        void StoreDesk(Desk d)
        {
            int i = State.deskIds.IndexOf(d.saveIndex);
            if (i < 0) { State.deskIds.Add(d.saveIndex); State.deskProgress.Add(0f); State.deskPiles.Add(0); State.deskBookLengths.Add(0); i = State.deskIds.Count - 1; }
            while (State.deskProgress.Count <= i) State.deskProgress.Add(0f);
            while (State.deskPiles.Count <= i) State.deskPiles.Add(0);
            while (State.deskBookLengths.Count <= i) State.deskBookLengths.Add(0);
            State.deskProgress[i] = d.Progress;
            State.deskPiles[i] = d.Pile;
            State.deskBookLengths[i] = d.BookLength;
        }

        void RestoreDesk(Desk d)
        {
            int i = State.deskIds.IndexOf(d.saveIndex);
            if (i < 0) { d.Restore(0f, 0); return; }
            d.Restore(i < State.deskProgress.Count ? State.deskProgress[i] : 0f, i < State.deskPiles.Count ? State.deskPiles[i] : 0,
                i < State.deskBookLengths.Count ? State.deskBookLengths[i] : 0);
        }

        // Where each shelf number sits in the saved lists (rebuilt when the lists are replaced by a load).
        readonly Dictionary<int, int> shelfSlot = new Dictionary<int, int>();
        List<int> shelfSlotSource;

        int ShelfSlot(int id)
        {
            if (shelfSlotSource != State.shelfIds || shelfSlot.Count != State.shelfIds.Count)
            {
                shelfSlot.Clear();
                for (int k = 0; k < State.shelfIds.Count; k++) shelfSlot[State.shelfIds[k]] = k;
                shelfSlotSource = State.shelfIds;
            }
            int i;
            return shelfSlot.TryGetValue(id, out i) ? i : -1;
        }

        void StoreShelf(ShelfBay s)
        {
            int i = ShelfSlot(s.saveIndex);
            if (i < 0) { State.shelfIds.Add(s.saveIndex); State.shelfCounts.Add(0); i = State.shelfIds.Count - 1; shelfSlot[s.saveIndex] = i; }
            while (State.shelfCounts.Count <= i) State.shelfCounts.Add(0);
            State.shelfCounts[i] = s.Count;
        }

        int SavedShelf(int id)
        {
            int i = ShelfSlot(id);
            return i >= 0 && i < State.shelfCounts.Count ? State.shelfCounts[i] : 0;
        }

        /// <summary>Seats the writers whose desk is loaded, and brings the bookkeepers of every loaded group of rooms.</summary>
        void SpawnMissingStaff()
        {
            foreach (int id in State.writerDesks)
            {
                Desk d = null;
                foreach (var x in desks) if (x.saveIndex == id) { d = x; break; }
                if (d != null && d.Occupant == null) SpawnWriter(d, false);
            }
            var wanted = new Dictionary<int, int>();
            foreach (int z in State.bookkeeperZones) wanted[z] = (wanted.ContainsKey(z) ? wanted[z] : 0) + 1;
            foreach (var kv in wanted)
            {
                if (kv.Key != 0 && ZoneRoom(kv.Key) == null) continue;
                int have = 0;
                foreach (var b in bookkeepers) if (b != null && b.zone == kv.Key) have++;
                for (; have < kv.Value; have++) SpawnBookkeeper(false, kv.Key);
            }
        }

        // ---------- rooms are loaded when they open ----------

        readonly HashSet<string> loadingRooms = new HashSet<string>();
        readonly HashSet<string> requestedRooms = new HashSet<string>();

        /// <summary>
        /// Loads a room the first time it is opened: its own scene (Assets/Babel/Scenes/Rooms/Room_id, added to the build
        /// by the Babel menu), or, without that scene, built from code. Locked rooms cost nothing.
        /// </summary>
        public void EnsureRoomLoaded(string roomId)
        {
            if (string.IsNullOrEmpty(roomId) || FindRoom(roomId) != null || loadingRooms.Contains(roomId) || requestedRooms.Contains(roomId)) return;
            loadingRooms.Add(roomId);
            requestedRooms.Add(roomId); // never load or build the same room twice
            string scene = "Room_" + roomId;
            if (Application.isPlaying && Application.CanStreamedLevelBeLoaded(scene))
            {
                var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);
                op.completed += _ =>
                {
                    loadingRooms.Remove(roomId);
                    var loadedScene = SceneManager.GetSceneByName(scene);
                    foreach (var root in loadedScene.GetRootGameObjects()) OnRoomLoaded(root);
                };
                return;
            }
            var built = Floor1Builder.BuildRoom(roomId);
            loadingRooms.Remove(roomId);
            if (built != null) OnRoomLoaded(built);
        }

        void OnRoomLoaded(GameObject root)
        {
            foreach (var r in root.GetComponentsInChildren<Room>(true))
                if (r.HasDuplicateNumbers())
                {
                    r.Renumber();
                    Debug.LogWarning("Babel: in " + r.displayName + ", two bookcases or desks had the same save number. They were renumbered for this session; open the room's scene, right-click its Room component > Renuméroter, and save the scene.");
                }
            foreach (var r in root.GetComponentsInChildren<Room>(true)) if (!rooms.Contains(r)) { rooms.Add(r); r.CacheVisuals(); }
            foreach (var d in root.GetComponentsInChildren<Desk>(true)) if (!desks.Contains(d)) { desks.Add(d); RestoreDesk(d); }
            foreach (var s in root.GetComponentsInChildren<ShelfBay>(true)) if (!shelves.Contains(s)) { shelves.Add(s); s.Restore(SavedShelf(s.saveIndex)); }
            var added = new List<Passage>();
            foreach (var p in root.GetComponentsInChildren<Passage>(true)) if (!passages.Contains(p)) { passages.Add(p); added.Add(p); }
            SpawnMissingStaff();
            foreach (var r in root.GetComponentsInChildren<Room>(true)) CheckRoom(r, true);
            foreach (var p in passages.ToArray()) p.Refresh(true);
            var nav = FindAnyObjectByType<RuntimeNavMesh>();
            if (nav != null && Application.isPlaying) nav.Rebuild();
            visibilityTimer = 0f;
        }

        /// <summary>Opens a passage: the narrator speaks (unless silent), the door goes, the staff can walk through.</summary>
        public void OpenPassage(Passage p, bool silent)
        {
            if (p == null) return;
            if (!State.passagesOpen.Contains(p.passageId)) State.passagesOpen.Add(p.passageId);
            p.ApplyVisual();
            EnsureRoomLoaded(p.leadsTo);
            if (!silent) Narrator.Speak(p.narratorOnOpen, p.narratorClip);
            var nav = FindAnyObjectByType<RuntimeNavMesh>();
            if (nav != null && Application.isPlaying && !silent) nav.Rebuild();
            if (PassageOpened != null) PassageOpened(p);
            if (!silent) Save();
        }

        /// <summary>When every shelf of the room is full: the room is complete, its reward is given, its doors open.</summary>
        void CheckRoom(Room room, bool silent)
        {
            if (room == null || IsRoomComplete(room.roomId)) return;
            int cap = RoomCapacity(room);
            if (cap <= 0 || RoomBooks(room) < cap) return;
            State.roomsComplete.Add(room.roomId);
            if (room.startsUnlocked) State.floorComplete = true;
            GiveItem(room.rewardItem);
            if (!silent) Narrator.Speak(room.narratorOnComplete, room.narratorClip);
            if (RoomCompleted != null) RoomCompleted(room);
            if (room.startsUnlocked && FloorCompleted != null) FloorCompleted();
            foreach (var p in passages.ToArray()) p.Refresh(silent);
            if (!silent) Save();
        }

        /// <summary>Shows only the room the player is in and the rooms its open doors lead to.</summary>
        void UpdateRoomVisibility()
        {
            var player = PlayerInteractor.Instance;
            if (player == null || rooms.Count < 2) return;
            var here = RoomAt(player.transform.position);
            if (here == null) return; // between two rooms: keep what is shown
            foreach (var r in rooms)
            {
                bool show = r == here;
                foreach (var p in passages)
                {
                    if (p.kind != PassageKind.Door || !p.IsOpen) continue;
                    var from = RoomOf(p);
                    var to = FindRoom(p.leadsTo);
                    if ((from == here && to == r) || (to == here && from == r)) show = true;
                }
                r.SetVisible(show);
            }
        }

        // ---------- time and saving ----------

        float visibilityTimer;
        Room lastRoom;

        /// <summary>Someone fell into a hole: back to the room's respawn point, and the narrator comments.</summary>
        void CheckFall()
        {
            var player = PlayerInteractor.Instance;
            if (player == null) return;
            var pos = player.transform.position;
            var here = RoomAt(pos);
            if (here != null) { lastRoom = here; return; }
            if (lastRoom == null || lastRoom.fallRespawn == null || pos.y > lastRoom.fallLimitY) return;
            player.TeleportTo(lastRoom.fallRespawn.position, lastRoom.fallRespawn.eulerAngles.y);
            Narrator.Speak(lastRoom.narratorOnFall);
        }

        void Update()
        {
            CheckFall();
            visibilityTimer -= Time.unscaledDeltaTime;
            if (visibilityTimer <= 0f) { visibilityTimer = 0.3f; UpdateRoomVisibility(); }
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
            foreach (var d in desks) StoreDesk(d);
            foreach (var s in shelves) StoreShelf(s);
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
            // Saves from before rooms were loaded on demand listed desks and shelves in order of their numbers.
            if (State.deskIds.Count == 0) for (int i = 0; i < State.deskProgress.Count; i++) State.deskIds.Add(i);
            if (State.shelfIds.Count == 0) for (int i = 0; i < State.shelfCounts.Count; i++) State.shelfIds.Add(i);
            bool oldWriters = State.writerDesks.Count == 0 && State.writers > 0;

            foreach (var d in desks) RestoreDesk(d);
            foreach (var s in shelves) s.Restore(SavedShelf(s.saveIndex));

            // Rooms already full and passages already open come back as they were, without the narrator.
            // Open passages load the rooms behind them.
            if (State.floorComplete && FindRoom("main") != null && !State.roomsComplete.Contains("main")) State.roomsComplete.Add("main");
            foreach (var r in rooms.ToArray()) CheckRoom(r, true);
            foreach (var p in passages.ToArray()) p.Refresh(true);

            // Books that were in a bookkeeper's arms go back on the player's desk.
            if (State.booksInTransit > 0 && desks.Count > 0)
            {
                Desk home = desks[0];
                foreach (var d in desks) if (d.isPlayerDesk) { home = d; break; }
                home.AddBooks(State.booksInTransit);
                State.booksInTransit = 0;
            }

            // Staff come back already at work (those of rooms not loaded yet come when their room loads).
            if (oldWriters)
            {
                for (int i = 0; i < State.writers; i++)
                {
                    Desk d = FreeWriterDesk();
                    if (d == null) break;
                    State.writerDesks.Add(d.saveIndex);
                }
                State.writers = State.writerDesks.Count;
            }
            while (State.bookkeeperZones.Count < State.bookkeepers) State.bookkeeperZones.Add(0);
            SpawnMissingStaff();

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
            foreach (var p in passages) p.ApplyVisual();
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
            foreach (var s in shelves.ToArray()) s.ShelveDirect(s.Free); // fills the rooms loaded now; the next click fills those it opened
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
