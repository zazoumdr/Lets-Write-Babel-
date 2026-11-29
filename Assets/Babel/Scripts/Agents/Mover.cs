using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Babel
{
    /// <summary>
    /// Walks a character to a destination. Added automatically to hired staff.
    /// Uses the NavMesh built at start (Runtime NavMesh) or one you baked yourself, so it walks around furniture.
    /// Without any NavMesh it falls back to straight lines that only step around the pillar.
    /// </summary>
    public class Mover : MonoBehaviour
    {
        [Tooltip("Vitesse en mètres par seconde. Réglée par le jeu (Game Config > Bookkeeper Speed et l'amélioration des chaussures).")]
        public float speed = 2.4f;
        [Tooltip("Vitesse de rotation pour se tourner vers la direction de marche.")]
        [Min(0)] public float turnSpeed = 10f;

        NavMeshAgent agent;
        readonly List<Vector3> path = new List<Vector3>();
        bool hasDestination;

        public bool UsesNavMesh { get { return agent != null && agent.isOnNavMesh; } }

        public bool Arrived
        {
            get
            {
                if (UsesNavMesh) return hasDestination && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f;
                return path.Count == 0;
            }
        }

        void Awake() { TryUseNavMesh(); }

        /// <summary>Hooks a NavMeshAgent up once a NavMesh exists under the character (it may be built after this one appears).</summary>
        void TryUseNavMesh()
        {
            if (agent != null) return;
            int type = RuntimeNavMesh.AgentTypeId >= 0 ? RuntimeNavMesh.AgentTypeId : 0;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(transform.position, out hit, 2f, Filter(type)))
            {
                agent = GetComponent<NavMeshAgent>();
                if (agent == null) agent = gameObject.AddComponent<NavMeshAgent>();
                agent.agentTypeID = type;
                agent.radius = 0.3f;
                agent.height = 1.6f;
                agent.stoppingDistance = 0.05f;
                agent.angularSpeed = 720f;
                agent.acceleration = 20f;
                agent.autoBraking = true;
                agent.Warp(hit.position);
            }
        }

        static NavMeshQueryFilter Filter(int type)
        {
            var f = new NavMeshQueryFilter();
            f.agentTypeID = type;
            f.areaMask = NavMesh.AllAreas;
            return f;
        }

        /// <summary>The closest walkable point to `p` (or `p` itself when there is none nearby).</summary>
        Vector3 OnMesh(Vector3 p)
        {
            NavMeshHit hit;
            return NavMesh.SamplePosition(p, out hit, 2f, Filter(agent.agentTypeID)) ? hit.position : p;
        }

        /// <summary>Walk to `destination`, passing through `via` first when given.</summary>
        public void MoveTo(Vector3 destination, Vector3? via = null)
        {
            TryUseNavMesh();
            hasDestination = true;
            if (UsesNavMesh)
            {
                agent.speed = speed;
                agent.isStopped = false;
                agent.SetDestination(OnMesh(destination));
                return;
            }
            path.Clear();
            Vector3 from = transform.position;
            if (via.HasValue) { AddLeg(from, via.Value); from = via.Value; }
            AddLeg(from, destination);
        }

        public void Stop()
        {
            path.Clear();
            hasDestination = false;
            if (UsesNavMesh) { agent.ResetPath(); agent.isStopped = true; }
        }

        /// <summary>Teleports without walking (used when loading a save).</summary>
        public void Place(Vector3 position)
        {
            path.Clear();
            TryUseNavMesh();
            if (UsesNavMesh) agent.Warp(position);
            else transform.position = position;
        }

        void AddLeg(Vector3 from, Vector3 to)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.pillar != null && gm.pillarAvoidRadius > 0f)
            {
                Vector3 c = gm.pillar.position;
                float r = gm.pillarAvoidRadius;
                if (SegmentHitsCircle(from, to, c, r))
                {
                    // Go round the pillar on the shorter side, through points on a slightly larger circle.
                    float a0 = Mathf.Atan2(from.z - c.z, from.x - c.x);
                    float a1 = Mathf.Atan2(to.z - c.z, to.x - c.x);
                    float d = Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(d) / (Mathf.PI / 6f)));
                    float ring = r + 0.8f;
                    for (int i = 1; i < steps; i++)
                    {
                        float a = a0 + d * i / steps;
                        path.Add(new Vector3(c.x + Mathf.Cos(a) * ring, to.y, c.z + Mathf.Sin(a) * ring));
                    }
                }
            }
            path.Add(to);
        }

        static bool SegmentHitsCircle(Vector3 a, Vector3 b, Vector3 c, float r)
        {
            Vector2 p = new Vector2(a.x, a.z), q = new Vector2(b.x, b.z), o = new Vector2(c.x, c.z);
            Vector2 d = q - p;
            float len2 = d.sqrMagnitude;
            float t = len2 > 0f ? Mathf.Clamp01(Vector2.Dot(o - p, d) / len2) : 0f;
            return (p + d * t - o).magnitude < r;
        }

        void Update()
        {
            if (UsesNavMesh) { agent.speed = speed; return; }
            if (path.Count == 0) return;
            Vector3 pos = transform.position;
            Vector3 target = path[0];
            target.y = pos.y;
            Vector3 to = target - pos;
            float step = speed * Time.deltaTime;
            if (to.magnitude <= step) { transform.position = target; path.RemoveAt(0); return; }
            transform.position = pos + to.normalized * step;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), turnSpeed * Time.deltaTime);
        }

        void OnDrawGizmosSelected()
        {
            if (path.Count == 0) return;
            Gizmos.color = Color.white;
            Vector3 prev = transform.position + Vector3.up * 0.1f;
            foreach (var p in path) { Gizmos.DrawLine(prev, p + Vector3.up * 0.1f); prev = p + Vector3.up * 0.1f; }
        }
    }
}
