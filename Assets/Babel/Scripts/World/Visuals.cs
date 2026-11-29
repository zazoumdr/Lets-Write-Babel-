using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Babel
{
    /// <summary>
    /// Placeholder shapes built from Unity primitives, so the loop runs before any art exists.
    /// Works in the built-in, URP and HDRP pipelines because it reuses the primitives' default material.
    /// Works in Play mode and in the editor (the menu Babel > Construire l'étage 1 dans la scène).
    /// </summary>
    public static class Visuals
    {
        /// <summary>Set by the editor menu so that materials made outside Play mode are saved as assets.</summary>
        public static Func<Material, Color, Material> MaterialFactory;

        /// <summary>Turns every colour into a shade of grey (used for the grey prefabs).</summary>
        public static bool Greyscale;

        /// <summary>Model used for one book in piles. Set by the Game Manager (Book Prefab). Null = a box.</summary>
        public static GameObject BookPrefab;

        public static void ClearCache() { cache.Clear(); }

        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        static Material baseMaterial;

        public static readonly Color[] Leather =
        {
            new Color(0.55f, 0.20f, 0.16f), new Color(0.36f, 0.20f, 0.12f), new Color(0.52f, 0.36f, 0.18f),
            new Color(0.25f, 0.33f, 0.38f), new Color(0.33f, 0.22f, 0.34f), new Color(0.62f, 0.48f, 0.22f),
            new Color(0.22f, 0.36f, 0.30f),
        };

        /// <summary>Destroys now in the editor, at the end of the frame in Play mode.</summary>
        public static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        public static Material Mat(Color c)
        {
            if (Greyscale)
            {
                float l = 0.30f + 0.55f * (0.3f * c.r + 0.59f * c.g + 0.11f * c.b);
                c = new Color(l, l, l, 1f);
            }
            Material m;
            if (cache.TryGetValue(c, out m) && m != null) return m;
            if (baseMaterial == null)
            {
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                baseMaterial = probe.GetComponent<Renderer>().sharedMaterial;
                Kill(probe);
            }
            m = new Material(baseMaterial);
            m.color = c;
            if (MaterialFactory != null) m = MaterialFactory(m, c);
            cache[c] = m;
            return m;
        }

        public static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 size, Color color, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Mat(color);
            if (!collider) Kill(go.GetComponent<Collider>());
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Color color, bool collider = true)
        {
            return Shape(PrimitiveType.Cube, name, parent, localPos, size, color, collider);
        }

        /// <summary>An empty child object used as a marker point (seat, approach, pile...).</summary>
        public static Transform ChildPoint(Transform parent, string name, Vector3 localPos)
        {
            var existing = parent.Find(name);
            if (existing != null) return existing;
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        /// <summary>A simple standing figure: body and head, no colliders.</summary>
        public static GameObject Figure(string name, Color body, Color head, float height)
        {
            var root = new GameObject(name);
            Shape(PrimitiveType.Capsule, "Body", root.transform, new Vector3(0f, height * 0.35f, 0f), new Vector3(0.45f, height * 0.35f, 0.45f), body, false);
            Shape(PrimitiveType.Sphere, "Head", root.transform, new Vector3(0f, height * 0.82f, 0f), Vector3.one * 0.32f, head, false);
            Shape(PrimitiveType.Cube, "Nose", root.transform, new Vector3(0f, height * 0.82f, 0.17f), new Vector3(0.08f, 0.08f, 0.08f), head * 0.8f, false);
            return root;
        }

        /// <summary>A stack of book blocks under a parent, rebuilt to show `count` books (capped at `max`).</summary>
        public static void BookStack(Transform parent, List<GameObject> books, int count, int max)
        {
            int shown = Mathf.Min(count, max);
            while (books.Count < shown)
            {
                int i = books.Count;
                GameObject b;
                if (BookPrefab != null)
                {
                    b = Object.Instantiate(BookPrefab, parent);
                    b.transform.localPosition = new Vector3(0f, i * 0.07f, 0f);
                    foreach (var col in b.GetComponentsInChildren<Collider>()) Kill(col);
                }
                else b = Box("Book", parent, new Vector3(0f, 0.035f + i * 0.07f, 0f), new Vector3(0.22f, 0.06f, 0.3f), Leather[i % Leather.Length], false);
                b.transform.localRotation = Quaternion.Euler(0f, (i * 37) % 20 - 10, 0f);
                books.Add(b);
            }
            for (int i = 0; i < books.Count; i++) if (books[i] != null) books[i].SetActive(i < shown);
        }
    }
}
