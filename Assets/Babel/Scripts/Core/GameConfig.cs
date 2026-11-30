using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Every number of the play loop in one file.
    /// Make one with the menu Babel > Créer un Game Config (or Assets > Create > Babel > Game Config).
    /// Without one, the game uses these default values.
    /// </summary>
    [CreateAssetMenu(fileName = "BabelGameConfig", menuName = "Babel/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("Livres")]
        [Tooltip("Lettres dans le livre le plus court. Chaque livre a une longueur tirée au hasard entre le minimum et le maximum.")]
        [Min(1)] public int minBookLetters = 120;
        [Tooltip("Lettres dans le livre le plus long.")]
        [Min(1)] public int maxBookLetters = 360;
        [Tooltip("Pièces gagnées pour chaque livre rangé, avant améliorations.")]
        [Min(0)] public float baseBookValue = 5f;
        [Tooltip("Livres dans une bibliothèque (Shelf Bay). Borges : 32. Une bibliothèque peut avoir son propre nombre (Capacity Override).")]
        [Min(1)] public int booksPerBay = 32;
        [Tooltip("Bonus quand une bibliothèque est pleine, en part de ce que ses livres ont rapporté. 0.5 = +50 % (32 livres à 5 pièces : +80 pièces).")]
        [Min(0)] public float fullShelfBonus = 0.5f;

        [Header("Joueur")]
        [Tooltip("Lettres écrites à chaque touche tapée quand tu es assis à ton bureau. 1 = une touche, une lettre. L'amélioration de la plume l'augmente.")]
        [Min(0)] public float lettersPerKeystroke = 1f;
        [Tooltip("Livres que tu peux porter en même temps, avant améliorations.")]
        [Min(1)] public int playerCarryCapacity = 2;

        [Header("Écrivains (singes)")]
        [Tooltip("Lettres par seconde pour un écrivain, avant améliorations. 6 = un livre moyen (240 lettres) en 40 s.")]
        [Min(0)] public float writerLettersPerSecond = 6f;
        [Tooltip("Prix du premier écrivain, en pièces.")]
        [Min(0)] public float writerBaseCost = 15f;
        [Tooltip("Livres finis qu'un bureau peut garder. Quand c'est plein, l'écrivain s'arrête jusqu'à ce que quelqu'un vienne les prendre.")]
        [Min(1)] public int deskPileMax = 3;

        [Header("Bibliothécaires")]
        [Tooltip("Prix du premier bibliothécaire, en pièces.")]
        [Min(0)] public float bookkeeperBaseCost = 25f;
        [Tooltip("Vitesse de marche, en mètres par seconde (le joueur marche à 4).")]
        [Min(0.1f)] public float bookkeeperSpeed = 2.4f;
        [Tooltip("Livres qu'un bibliothécaire porte par trajet, avant l'amélioration du chariot.")]
        [Min(1)] public int bookkeeperCarry = 1;
        [Tooltip("Secondes pour prendre les livres sur un bureau.")]
        [Min(0)] public float pickUpSeconds = 0.4f;
        [Tooltip("Secondes pour ranger les livres sur une étagère.")]
        [Min(0)] public float shelveSeconds = 0.8f;
        [Tooltip("Nombre maximum de bibliothécaires sur l'étage.")]
        [Min(0)] public int maxBookkeepers = 24;

        [Header("Prix")]
        [Tooltip("Chaque embauche coûte ce nombre de fois plus cher que la précédente (1.15 = +15 %).")]
        [Min(1)] public float hireCostGrowth = 1.15f;

        [Header("Améliorations (salle d'amélioration)")]
        [Tooltip("Les améliorations vendues, dans l'ordre du menu. Clic droit sur le composant > « Remettre les améliorations par défaut » pour revenir à la liste d'origine.")]
        public List<UpgradeDef> upgrades = Upgrades.Defaults();

        [Header("Sauvegarde")]
        [Tooltip("Secondes entre deux sauvegardes automatiques.")]
        [Min(5)] public float autosaveSeconds = 30f;
        [Tooltip("Nom du fichier de sauvegarde, dans le dossier de données de Unity (menu Babel > Ouvrir le dossier de sauvegarde).")]
        public string saveFileName = "babel-save.json";

        /// <summary>The first upgrade in the list with this effect, or null.</summary>
        public UpgradeDef Upgrade(UpgradeId effect)
        {
            if (upgrades == null) return null;
            foreach (var u in upgrades) if (u != null && u.effect == effect) return u;
            return null;
        }

        [ContextMenu("Remettre les améliorations par défaut")]
        void ResetUpgrades() { upgrades = Upgrades.Defaults(); }

        void OnValidate()
        {
            if (string.IsNullOrEmpty(saveFileName)) saveFileName = "babel-save.json";
            if (upgrades == null) upgrades = Upgrades.Defaults();
        }
    }
}
