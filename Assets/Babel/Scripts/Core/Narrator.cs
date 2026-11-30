using System;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// The narrator's voice: a line shown in the middle of the screen (by the HUD), with an optional audio clip.
    /// Rooms and passages call it when they complete or open.
    /// </summary>
    public static class Narrator
    {
        /// <summary>A line to show. The HUD listens to this.</summary>
        public static event Action<string> Spoke;

        static AudioSource voice;

        public static void Speak(string line, AudioClip clip = null)
        {
            if (string.IsNullOrEmpty(line)) return;
            if (Spoke != null) Spoke(line);
            if (clip == null) return;
            if (voice == null)
            {
                var go = new GameObject("Narrator voice");
                UnityEngine.Object.DontDestroyOnLoad(go);
                voice = go.AddComponent<AudioSource>();
                voice.spatialBlend = 0f;
            }
            voice.Stop();
            voice.clip = clip;
            voice.Play();
        }
    }
}
