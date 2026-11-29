using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Warm music inside the zone (the living hall), a cold library hum outside.
    /// Leaving cuts the music almost at once; coming back fades it in slowly.
    /// Drop your own clips in the two slots; left empty, placeholder tones are generated.
    /// Uses no collider: it checks whether the player stands inside the box.
    /// </summary>
    public class MusicZone : MonoBehaviour
    {
        [Header("Zone")]
        [Tooltip("Taille de la zone autour de cet objet, en mètres (repère orange). Le joueur est « dedans » quand ses pieds y sont.")]
        public Vector3 size = new Vector3(5.5f, 4f, 6f);

        [Header("Sons")]
        [Tooltip("Musique jouée dans la zone (le salon). Vide = une nappe chaude provisoire générée par le jeu.")]
        public AudioClip insideClip;
        [Tooltip("Son joué hors de la zone (la bibliothèque). Vide = un bourdonnement froid provisoire.")]
        public AudioClip outsideClip;
        [Tooltip("Volume de la musique dans la zone.")]
        [Range(0f, 1f)] public float insideVolume = 0.45f;
        [Tooltip("Volume du son hors de la zone.")]
        [Range(0f, 1f)] public float outsideVolume = 0.35f;

        [Header("Transitions")]
        [Tooltip("Secondes pour que la musique disparaisse quand on sort. Petit = coupure brutale.")]
        [Min(0)] public float leaveSeconds = 0.12f;
        [Tooltip("Secondes pour que la musique revienne quand on rentre.")]
        [Min(0)] public float returnSeconds = 1.5f;

        AudioSource inside, outside;

        public bool PlayerInside
        {
            get
            {
                var p = PlayerInteractor.Instance;
                if (p == null) return false;
                return new Bounds(transform.position, size).Contains(p.transform.position + Vector3.up * 0.5f);
            }
        }

        void Start()
        {
            inside = MakeSource("Inside music", insideClip != null ? insideClip : ProceduralAudio.WarmPad());
            outside = MakeSource("Library ambience", outsideClip != null ? outsideClip : ProceduralAudio.LibraryHum());
            bool isIn = PlayerInside;
            inside.volume = isIn ? insideVolume : 0f;
            outside.volume = isIn ? 0f : outsideVolume;
        }

        AudioSource MakeSource(string label, AudioClip clip)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.Play();
            return s;
        }

        void Update()
        {
            if (inside == null) return;
            bool isIn = PlayerInside;
            float dt = Time.unscaledDeltaTime;
            if (isIn)
            {
                inside.volume = Mathf.MoveTowards(inside.volume, insideVolume, insideVolume * dt / Mathf.Max(0.01f, returnSeconds));
                outside.volume = Mathf.MoveTowards(outside.volume, 0f, outsideVolume * dt / Mathf.Max(0.01f, returnSeconds * 0.5f));
            }
            else
            {
                inside.volume = Mathf.MoveTowards(inside.volume, 0f, insideVolume * dt / Mathf.Max(0.01f, leaveSeconds));
                outside.volume = Mathf.MoveTowards(outside.volume, outsideVolume, outsideVolume * dt / Mathf.Max(0.01f, leaveSeconds * 4f));
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.7f, 0.3f, 0.6f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }

    /// <summary>Placeholder sounds made in code, so there is something to hear before real music exists.</summary>
    public static class ProceduralAudio
    {
        const int Rate = 22050;
        const float Seconds = 8f;

        /// <summary>A soft, warm chord that loops cleanly.</summary>
        public static AudioClip WarmPad()
        {
            int n = (int)(Rate * Seconds);
            var data = new float[n];
            // Frequencies chosen to complete whole cycles in 8 s, so the loop doesn't click.
            float[] freqs = { 110f, 164.875f, 220f, 277.125f, 329.625f };
            float[] tremolo = { 0.125f, 0.25f, 0.375f, 0.125f, 0.25f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float amp = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * tremolo[k] * t + k);
                    v += amp * Mathf.Sin(2f * Mathf.PI * freqs[k] * t) / (1f + k * 0.6f);
                }
                data[i] = v * 0.18f;
            }
            var clip = AudioClip.Create("Warm pad (placeholder)", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>A low, empty hum for the library outside.</summary>
        public static AudioClip LibraryHum()
        {
            int n = (int)(Rate * Seconds);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.125f * t);
                data[i] = swell * (0.20f * Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.06f * Mathf.Sin(2f * Mathf.PI * 110.5f * t));
            }
            var clip = AudioClip.Create("Library hum (placeholder)", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
