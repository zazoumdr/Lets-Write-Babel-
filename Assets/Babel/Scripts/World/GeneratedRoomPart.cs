using UnityEngine;

namespace Babel
{
    /// <summary>
    /// Marks the group "Généré automatiquement" inside a room's scene: what the code builds for that room
    /// (the Belmont walls, the backrooms maze...). The editor rebuilds this group by itself when the code changes,
    /// and never touches anything outside it. Don't put your own things in here: build next to it, under the Room.
    /// It also remembers the Room settings the code last gave, so the ones you change by hand are kept.
    /// </summary>
    [DisallowMultipleComponent]
    public class GeneratedRoomPart : MonoBehaviour
    {
        public const string GroupName = "Généré automatiquement (ne rien mettre dedans)";

        [Tooltip("Version du contenu généré. Le menu Babel le reconstruit quand le code a une autre version.")]
        public string version = "0";

        [HideInInspector] public string appliedName;
        [HideInInspector] public int appliedZone, appliedSaveIndexBase;
        [HideInInspector] public Vector3 appliedAreaCenter, appliedAreaSize;
        [HideInInspector] public string appliedRewardItem, appliedNarratorOnComplete;

        /// <summary>Takes the Room's current settings as the ones the code gave (for rooms made before this marker existed).</summary>
        public void Remember(Room room)
        {
            appliedName = room.displayName;
            appliedZone = room.zone;
            appliedSaveIndexBase = room.saveIndexBase;
            appliedAreaCenter = room.areaCenter;
            appliedAreaSize = room.areaSize;
            appliedRewardItem = room.rewardItem;
            appliedNarratorOnComplete = room.narratorOnComplete;
        }
    }
}
