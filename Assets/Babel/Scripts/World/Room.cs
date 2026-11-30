using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// One room of the library (the main room, the municipal library, the Belmont hold, the backrooms...).
    /// Every Shelf Bay under this object belongs to it; when all of them are full the room is complete,
    /// the narrator speaks, and the passages that wait for it open.
    /// Its area (orange box) tells where the player is, for the HUD and to hide far rooms.
    /// </summary>
    public class Room : MonoBehaviour
    {
        [Tooltip("Identifiant unique, utilisé par les passages et la sauvegarde (main, municipal, belmont, backrooms...).")]
        public string roomId = "main";
        [Tooltip("Nom affiché en jeu.")]
        public string displayName = "The main room";
        [Tooltip("Ouverte dès le début (la salle principale). Les autres s'ouvrent par un passage.")]
        public bool startsUnlocked;
        [Tooltip("Premier numéro de sauvegarde des bibliothèques et bureaux de cette salle (salle principale 0, municipale 1000, Belmont 2000, backrooms 3000, une nouvelle salle 4000...). Clic droit > Renuméroter après avoir ajouté ou dupliqué des meubles.")]
        public int saveIndexBase;
        [Tooltip("Groupe de salles reliées à pied. Le personnel ne passe pas d'un groupe à l'autre (par exemple, il ne monte pas à l'échelle). 0 = la salle principale et ce qui y est relié par des couloirs.")]
        public int zone;

        [Header("Zone occupée (pour savoir où est le joueur)")]
        public Vector3 areaCenter;
        public Vector3 areaSize = new Vector3(20f, 6f, 20f);

        [Header("Quand la salle est pleine")]
        [Tooltip("Objet gagné (par exemple « ladder », l'échelle portable). Vide = rien.")]
        public string rewardItem = "";
        [Tooltip("Ce que dit le narrateur quand toutes les bibliothèques de la salle sont pleines. Vide = rien (une porte peut parler à sa place).")]
        [TextArea(2, 5)] public string narratorOnComplete = "";
        [Tooltip("Voix du narrateur pour cette phrase (facultatif).")]
        public AudioClip narratorClip;

        [Header("Chute (un trou dans la salle)")]
        [Tooltip("Si le joueur tombe plus bas que cette hauteur, il revient au point Fall Respawn.")]
        public float fallLimitY = -1000f;
        [Tooltip("Où le joueur se réveille après une chute (vide = pas de chute possible).")]
        public Transform fallRespawn;
        [Tooltip("Ce que dit le narrateur après une chute.")]
        [TextArea(2, 5)] public string narratorOnFall = "";

        [Header("Personnel de ce groupe de salles")]
        [Tooltip("Où apparaît le personnel embauché pour ce groupe (vide = le point du Game Manager).")]
        public Transform staffSpawn;
        [Tooltip("Où les bibliothécaires de ce groupe attendent du travail (vide = le point du Game Manager).")]
        public Transform restPoint;

        public bool Contains(Vector3 p) { return new Bounds(areaCenter, areaSize).Contains(p); }

        /// <summary>
        /// Gives every bookcase and desk of this room its own save number, from Save Index Base, in the order of the hierarchy.
        /// Do it after adding, duplicating or deleting furniture (two bookcases with the same number would share their books in the save).
        /// </summary>
        [ContextMenu("Renuméroter les bibliothèques et bureaux de cette salle")]
        public int Renumber()
        {
            int n = saveIndexBase, changed = 0;
            foreach (var s in GetComponentsInChildren<ShelfBay>(true))
                if (s.GetComponentInParent<Room>() == this) { if (s.saveIndex != n) changed++; s.saveIndex = n++; }
            n = saveIndexBase;
            foreach (var d in GetComponentsInChildren<Desk>(true))
                if (d.GetComponentInParent<Room>() == this) { if (d.saveIndex != n) changed++; d.saveIndex = n++; }
            return changed;
        }

        /// <summary>True when two bookcases or two desks of this room have the same save number.</summary>
        public bool HasDuplicateNumbers()
        {
            var seen = new HashSet<int>();
            foreach (var s in GetComponentsInChildren<ShelfBay>(true)) if (s.GetComponentInParent<Room>() == this && !seen.Add(s.saveIndex)) return true;
            seen.Clear();
            foreach (var d in GetComponentsInChildren<Desk>(true)) if (d.GetComponentInParent<Room>() == this && !seen.Add(d.saveIndex)) return true;
            return false;
        }

        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<Light> lights = new List<Light>();
        bool visible = true;

        /// <summary>Remembers this room's renderers and lights (not those of rooms inside it), to hide them when far.</summary>
        public void CacheVisuals()
        {
            renderers.Clear();
            lights.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.GetComponentInParent<Room>() == this) renderers.Add(r);
            foreach (var l in GetComponentsInChildren<Light>(true)) if (l.GetComponentInParent<Room>() == this) lights.Add(l);
            visible = true;
        }

        /// <summary>Hides or shows the room. Colliders stay, so the walkable area and the staff keep working.</summary>
        public void SetVisible(bool on)
        {
            if (on == visible) return;
            visible = on;
            foreach (var r in renderers) if (r != null) r.enabled = on;
            foreach (var l in lights) if (l != null) l.enabled = on;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f);
            Gizmos.DrawWireCube(areaCenter, areaSize);
        }
    }
}
