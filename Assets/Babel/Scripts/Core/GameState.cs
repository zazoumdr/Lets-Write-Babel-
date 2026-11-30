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

        /// <summary>True once the main room is full (kept for older saves).</summary>
        public bool floorComplete;
        /// <summary>Rooms whose shelves are all full, passages opened, items owned (ladder...).</summary>
        public List<string> roomsComplete = new List<string>();
        public List<string> passagesOpen = new List<string>();
        public List<string> items = new List<string>();
        /// <summary>Which group of rooms each bookkeeper works in (see Room.zone).</summary>
        public List<int> bookkeeperZones = new List<int>();
        public int fullShelves;
        public int playerCarrying;
        /// <summary>Books bookkeepers were carrying when the game was saved. They go back on a desk on load.</summary>
        public int booksInTransit;

        /// <summary>Letters written in each desk's book in progress, and how long that book will be.</summary>
        /// <summary>Save number (Desk.saveIndex) of each entry in the desk lists below; same for shelves.
        /// Rooms are loaded only once they open, so entries are matched by number, not by position.</summary>
        public List<int> deskIds = new List<int>();
        public List<int> shelfIds = new List<int>();
        /// <summary>The desk of each hired writer (Desk.saveIndex).</summary>
        public List<int> writerDesks = new List<int>();
        public List<float> deskProgress = new List<float>();
        public List<int> deskBookLengths = new List<int>();
        public List<int> deskPiles = new List<int>();
        public List<int> shelfCounts = new List<int>();

        public float playSeconds;
        public long savedAtUnix;
    }
}
