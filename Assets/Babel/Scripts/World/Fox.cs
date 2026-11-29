using UnityEngine;

namespace Babel
{
    /// <summary>The pet fox: wanders inside an area and can be petted with E. Needs a collider to be aimed at.</summary>
    public class Fox : MonoBehaviour, IInteractable
    {
        [Header("Promenade")]
        [Tooltip("Centre de la zone où le renard se promène (repère orange).")]
        public Vector3 areaCenter;
        [Tooltip("Taille de la zone, en mètres (X et Z ; Y n'est pas utilisé).")]
        public Vector3 areaSize = new Vector3(4f, 0f, 5f);
        [Tooltip("Vitesse de marche, en mètres par seconde.")]
        [Min(0)] public float speed = 0.9f;
        [Tooltip("Pause minimum entre deux trajets, en secondes.")]
        [Min(0)] public float pauseMin = 1.5f;
        [Tooltip("Pause maximum entre deux trajets, en secondes.")]
        [Min(0)] public float pauseMax = 4f;

        [Header("Caresses")]
        [Tooltip("Texte affiché quand on regarde le renard.")]
        public string prompt = "E  Pet the fox";
        [Tooltip("Messages affichés à tour de rôle quand on le caresse.")]
        [TextArea(1, 2)]
        public string[] lines =
        {
            "The fox leans into your hand.",
            "The fox yawns, unimpressed by literature.",
            "The fox sniffs your sleeve for ink.",
            "The fox curls up again.",
        };

        Vector3 target;
        float wait;
        int lineIndex;

        void Start() { PickTarget(); }

        void Update()
        {
            if (wait > 0f) { wait -= Time.deltaTime; return; }
            Vector3 pos = transform.position;
            Vector3 to = target - pos; to.y = 0f;
            if (to.magnitude < 0.1f) { wait = Random.Range(pauseMin, Mathf.Max(pauseMin, pauseMax)); PickTarget(); return; }
            transform.position = Vector3.MoveTowards(pos, new Vector3(target.x, pos.y, target.z), speed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), 6f * Time.deltaTime);
        }

        void PickTarget()
        {
            target = areaCenter + new Vector3(Random.Range(-0.5f, 0.5f) * areaSize.x, 0f, Random.Range(-0.5f, 0.5f) * areaSize.z);
        }

        [ContextMenu("Centrer la zone sur le renard")]
        void CenterArea() { areaCenter = transform.position; }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            Gizmos.DrawWireCube(areaCenter + Vector3.up * 0.05f, new Vector3(areaSize.x, 0.1f, areaSize.z));
        }

        public string Prompt(PlayerInteractor p) { return prompt; }
        public void Interact(PlayerInteractor p)
        {
            wait = 2.5f;
            if (GameManager.Instance != null && lines != null && lines.Length > 0) GameManager.Instance.Say(lines[lineIndex++ % lines.Length]);
        }
        public void HoldInteract(PlayerInteractor p, float dt) { }
    }
}
