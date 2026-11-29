using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Put this on an empty GameObject in an empty scene and press Play:
    /// it builds a greybox of floor 1 (from the declared rooms) with the whole play loop wired up.
    /// If the scene already has a GameManager, it does nothing, so you can keep it around
    /// while you replace the greybox with your own rooms.
    /// </summary>
    public class BabelBootstrap : MonoBehaviour
    {
        [Tooltip("Facultatif : le fichier de réglages à utiliser. Vide = valeurs par défaut.")]
        public GameConfig config;

        void Awake()
        {
            if (FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length > 0) return;
            Floor1Builder.Build(config);
        }
    }
}
