using System;
using UnityEngine;

namespace Watermelon.JellyMerge
{
    [Serializable]
    public class CellItem
    {
        public Vector2Int Position { get; set; }
        public CellType CellType { get; set; } = CellType.None;
        public CellBehaviour Cell { get; set; }
    }
}