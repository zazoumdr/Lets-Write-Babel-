using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Babel
{
    /// <summary>
    /// Builds the walkable area (NavMesh) from the scene's colliders when the game starts,
    /// so staff walk around cubicles, desks, bookcases and walls instead of through them.
    /// Needs nothing to be baked by hand. The Game Manager adds it by itself if the scene has none.
    /// Only colliders count: anything without a collider is walked through.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class RuntimeNavMesh : MonoBehaviour
    {
        [Header("Zone couverte")]
        [Tooltip("Coché : la zone de marche suit les salles chargées (leurs cadres orange), une par groupe de salles (Zone). Décoché : les cadres ci-dessous.")]
        public bool fromRooms = true;
        [Tooltip("Centre de la zone où le personnel peut marcher (cadre vert). Seul le sol compte : garde la hauteur basse.")]
        public Vector3 center = new Vector3(0f, 0f, -2f);
        [Tooltip("Taille de la zone, en mètres. La hauteur (Y) ne doit couvrir que le sol et le bas des meubles.")]
        public Vector3 size = new Vector3(40f, 0.9f, 34f);

        [Tooltip("Autres zones séparées (par exemple une salle à une autre hauteur). Chacune a sa propre zone de marche.")]
        public List<Bounds> extraAreas = new List<Bounds>();
        [Tooltip("Passages entre deux zones voisines (le personnel les traverse comme un couloir).")]
        public List<Link> links = new List<Link>();

        [System.Serializable]
        public class Link { public Vector3 start; public Vector3 end; [Min(0.1f)] public float width = 2f; }

        [Header("Personnel")]
        [Tooltip("Rayon d'un personnage, en mètres. Plus grand = il passe plus loin des meubles, mais ne passe plus dans les passages étroits.")]
        [Range(0.1f, 1f)] public float agentRadius = 0.3f;
        [Tooltip("Hauteur d'un personnage, en mètres.")]
        [Min(0.5f)] public float agentHeight = 1.6f;
        [Tooltip("Hauteur de marche franchissable, en mètres.")]
        [Min(0f)] public float maxStep = 0.25f;

        /// <summary>The agent type the staff use on this NavMesh; -1 until built.</summary>
        public static int AgentTypeId = -1;

        readonly List<NavMeshDataInstance> instances = new List<NavMeshDataInstance>();
        readonly List<NavMeshData> datas = new List<NavMeshData>();
        readonly List<Bounds> builtAreas = new List<Bounds>();
        readonly List<NavMeshLinkInstance> linkInstances = new List<NavMeshLinkInstance>();

        // Start, not Awake: by then every wall, desk and cubicle of the scene (or of the Floor 1 builder) exists.
        void Start() { if (datas.Count == 0) Build(); }

        NavMeshBuildSettings Settings()
        {
            var settings = NavMesh.CreateSettings();
            settings.agentRadius = agentRadius;
            settings.agentHeight = agentHeight;
            settings.agentClimb = maxStep;
            settings.agentSlope = 40f;
            // Slightly coarser than the default, so big rooms build in a reasonable time.
            settings.overrideVoxelSize = true;
            settings.voxelSize = agentRadius / 2f;
            return settings;
        }

        List<NavMeshBuildSource> Sources(Bounds bounds)
        {
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            // People are not obstacles: the player, staff and the fox would otherwise punch holes where they stand.
            sources.RemoveAll(src => src.component != null && IsCharacter(src.component));
            return sources;
        }

        /// <summary>The areas to cover: one per group of loaded rooms (their orange boxes put together), or the boxes set here.</summary>
        List<Bounds> Areas()
        {
            var areas = new List<Bounds>();
            var gm = GameManager.Instance;
            if (fromRooms && gm != null && gm.Rooms.Count > 0)
            {
                var byZone = new Dictionary<int, Bounds>();
                foreach (var room in gm.Rooms)
                {
                    if (room == null) continue;
                    var b = new Bounds(room.areaCenter, room.areaSize + new Vector3(2f, 0.6f, 2f));
                    Bounds acc;
                    if (byZone.TryGetValue(room.zone, out acc)) { acc.Encapsulate(b); byZone[room.zone] = acc; }
                    else byZone[room.zone] = b;
                }
                areas.AddRange(byZone.Values);
            }
            else areas.Add(new Bounds(center, size));
            areas.AddRange(extraAreas);
            return areas;
        }

        static bool Same(List<Bounds> a, List<Bounds> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if ((a[i].center - b[i].center).sqrMagnitude > 0.01f || (a[i].size - b[i].size).sqrMagnitude > 0.01f) return false;
            return true;
        }

        [ContextMenu("Reconstruire maintenant")]
        public void Build()
        {
            Clear();
            var settings = Settings();
            var areas = Areas();
            // Built in the background so the game doesn't freeze on big rooms; staff walk in straight lines for the first seconds.
            foreach (var bounds in areas)
            {
                var data = new NavMeshData(settings.agentTypeID);
                datas.Add(data);
                builtAreas.Add(bounds);
                instances.Add(NavMesh.AddNavMeshData(data));
                NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, Sources(bounds), bounds);
            }
            AgentTypeId = settings.agentTypeID;
            foreach (var l in links)
            {
                var d = new NavMeshLinkData();
                d.startPosition = l.start;
                d.endPosition = l.end;
                d.width = l.width;
                d.bidirectional = true;
                d.agentTypeID = settings.agentTypeID;
                d.costModifier = -1f;
                linkInstances.Add(NavMesh.AddLink(d));
            }
        }

        /// <summary>Updates the walkable areas in the background (after a door opens), keeping the old ones until done.</summary>
        public void Rebuild()
        {
            if (datas.Count == 0 || !Same(Areas(), builtAreas)) { Build(); return; }
            var settings = Settings();
            for (int i = 0; i < datas.Count; i++)
                NavMeshBuilder.UpdateNavMeshDataAsync(datas[i], settings, Sources(builtAreas[i]), builtAreas[i]);
        }

        void Clear()
        {
            foreach (var inst in instances) NavMesh.RemoveNavMeshData(inst);
            instances.Clear();
            foreach (var li in linkInstances) NavMesh.RemoveLink(li);
            linkInstances.Clear();
            datas.Clear();
            builtAreas.Clear();
        }

        static bool IsCharacter(Component c)
        {
            return c is CharacterController
                || c.GetComponentInParent<Mover>() != null
                || c.GetComponentInParent<PlayerInteractor>() != null
                || c.GetComponentInParent<Fox>() != null;
        }

        void OnDestroy()
        {
            Clear();
            AgentTypeId = -1;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.4f);
            Gizmos.DrawWireCube(center, size);
            foreach (var b in extraAreas) Gizmos.DrawWireCube(b.center, b.size);
            foreach (var l in links) Gizmos.DrawLine(l.start + Vector3.up * 0.2f, l.end + Vector3.up * 0.2f);
        }
    }
}
