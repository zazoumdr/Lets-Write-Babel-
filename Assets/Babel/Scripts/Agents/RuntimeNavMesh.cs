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
        [Tooltip("Centre de la zone où le personnel peut marcher (cadre vert). Seul le sol compte : garde la hauteur basse.")]
        public Vector3 center = new Vector3(0f, 0f, -2f);
        [Tooltip("Taille de la zone, en mètres. La hauteur (Y) ne doit couvrir que le sol et le bas des meubles.")]
        public Vector3 size = new Vector3(40f, 0.9f, 34f);

        [Header("Personnel")]
        [Tooltip("Rayon d'un personnage, en mètres. Plus grand = il passe plus loin des meubles, mais ne passe plus dans les passages étroits.")]
        [Range(0.1f, 1f)] public float agentRadius = 0.3f;
        [Tooltip("Hauteur d'un personnage, en mètres.")]
        [Min(0.5f)] public float agentHeight = 1.6f;
        [Tooltip("Hauteur de marche franchissable, en mètres.")]
        [Min(0f)] public float maxStep = 0.25f;

        /// <summary>The agent type the staff use on this NavMesh; -1 until built.</summary>
        public static int AgentTypeId = -1;

        NavMeshDataInstance instance;

        // Start, not Awake: by then every wall, desk and cubicle of the scene (or of the Floor 1 builder) exists.
        void Start() { Build(); }

        [ContextMenu("Reconstruire maintenant")]
        public void Build()
        {
            if (instance.valid) instance.Remove();
            var settings = NavMesh.CreateSettings();
            settings.agentRadius = agentRadius;
            settings.agentHeight = agentHeight;
            settings.agentClimb = maxStep;
            settings.agentSlope = 40f;

            var bounds = new Bounds(center, size);
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            // People are not obstacles: the player, staff and the fox would otherwise punch holes where they stand.
            sources.RemoveAll(s => s.component != null && IsCharacter(s.component));
            var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (data == null) { Debug.LogWarning("Babel: the NavMesh could not be built; staff will walk in straight lines."); return; }
            instance = NavMesh.AddNavMeshData(data);
            AgentTypeId = settings.agentTypeID;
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
            if (instance.valid) instance.Remove();
            AgentTypeId = -1;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.4f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
