using System;
using UnityEngine;

namespace TidyRoom.Data
{
    [Serializable]
    public class ClueEntry
    {
        public string clueId;
        [TextArea(1, 3)]
        public string description;
        public string targetItemId;
        public string preferredZoneId;
    }
}
