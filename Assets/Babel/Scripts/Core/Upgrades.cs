using System;
using System.Collections.Generic;
using UnityEngine;

namespace Babel
{
    /// <summary>Which number an upgrade changes. Each upgrade in the Game Config picks one.</summary>
    public enum UpgradeId
    {
        [InspectorName("Vitesse des écrivains (×)")] Typewriters = 0,
        [InspectorName("Lettres par touche tapée (×)")] Quill = 1,
        [InspectorName("Valeur d'un livre (+%)")] Binding = 2,
        [InspectorName("Vitesse des bibliothécaires (+%)")] Shoes = 3,
        [InspectorName("Livres portés par bibliothécaire (+)")] Cart = 4,
        [InspectorName("Livres portés par le joueur (+)")] Satchel = 5,
        [InspectorName("Livres en attente par bureau (+)")] Trays = 6,
    }

    /// <summary>One upgrade sold in the upgrade room. Edited in the Game Config.</summary>
    [Serializable]
    public class UpgradeDef
    {
        [Tooltip("Ce que l'amélioration change. Une seule entrée par effet : la première de la liste compte.")]
        public UpgradeId effect;
        [Tooltip("Nom affiché dans le menu de la salle d'amélioration.")]
        public string displayName;
        [Tooltip("Phrase affichée sous le nom.")]
        [TextArea(1, 3)] public string description;
        [Tooltip("Prix du niveau 1, en pièces.")]
        [Min(0)] public float baseCost;
        [Tooltip("Le prix est multiplié par ce nombre à chaque niveau (2 = le prix double).")]
        [Min(1)] public float costGrowth;
        [Tooltip("Niveau maximum.")]
        [Min(1)] public int maxLevel;
        [Tooltip("Gain par niveau. × : 0.25 = +25 % composé à chaque niveau. +% : 0.5 = +50 % par niveau. + : nombre ajouté par niveau.")]
        public float effectPerLevel;

        public UpgradeDef() { }

        public UpgradeDef(UpgradeId effect, string displayName, string description, float baseCost, float costGrowth, int maxLevel, float effectPerLevel)
        {
            this.effect = effect;
            this.displayName = displayName;
            this.description = description;
            this.baseCost = baseCost;
            this.costGrowth = costGrowth;
            this.maxLevel = maxLevel;
            this.effectPerLevel = effectPerLevel;
        }

        public double CostAt(int level) { return baseCost * Math.Pow(costGrowth, level); }
    }

    public static class Upgrades
    {
        /// <summary>The starting list, used by a new Game Config.</summary>
        public static List<UpgradeDef> Defaults()
        {
            return new List<UpgradeDef>
            {
                new UpgradeDef(UpgradeId.Typewriters, "Better typewriters", "Writers write 25% faster per level.", 30f, 1.6f, 15, 0.25f),
                new UpgradeDef(UpgradeId.Quill, "Sharper quill", "Each key you type writes 50% more letters per level.", 10f, 1.55f, 10, 0.5f),
                new UpgradeDef(UpgradeId.Binding, "Fine binding", "Each book is worth 50% more per level.", 40f, 1.7f, 20, 0.5f),
                new UpgradeDef(UpgradeId.Shoes, "Soft shoes", "Bookkeepers walk 15% faster per level.", 35f, 1.6f, 10, 0.15f),
                new UpgradeDef(UpgradeId.Cart, "Book cart", "Bookkeepers carry 1 more book per level.", 60f, 2.2f, 5, 1f),
                new UpgradeDef(UpgradeId.Satchel, "Satchel", "You carry 2 more books per level.", 20f, 2.0f, 5, 2f),
                new UpgradeDef(UpgradeId.Trays, "Desk trays", "Desks hold 2 more finished books before their writer has to stop.", 25f, 2.0f, 5, 2f),
            };
        }

        public static int Count { get { return Enum.GetValues(typeof(UpgradeId)).Length; } }
    }
}
