using System;
using System.Collections.Generic;

namespace Babel
{
    /// <summary>Everything that is saved. Plain data so JsonUtility can write it.</summary>
    [Serializable]
    public class GameState
    {
        public int version = 1;

        public double coins;
        public double lifetimeCoins;
        public long booksWritten;
        public long booksShelved;

        public int writers;
        public int bookkeepers;
        public int[] upgradeLevels = new int[0];

        public bool floorComplete;
        public int fullShelves;
        public int playerCarrying;
        /// <summary>Books bookkeepers were carrying when the game was saved. They go back on a desk on load.</summary>
        public int booksInTransit;

        /// <summary>Letters written in each desk's book in progress, and how long that book will be.</summary>
        public List<float> deskProgress = new List<float>();
        public List<int> deskBookLengths = new List<int>();
        public List<int> deskPiles = new List<int>();
        public List<int> shelfCounts = new List<int>();

        public float playSeconds;
        public long savedAtUnix;
    }
}
