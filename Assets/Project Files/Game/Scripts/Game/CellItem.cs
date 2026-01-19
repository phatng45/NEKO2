using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon.JellyMerge
{
    [System.Serializable]
    public class CellItem
    {
        [SerializeField]
        private ColorId colorID;
        public ColorId ColorID
        {
            get { return colorID; }
        }

        [SerializeField]
        private CellBehaviour cellBehaviour;
        public CellBehaviour Cell
        {
            get { return cellBehaviour; }
        }

        private Vector2Int position;
        public Vector2Int Position => Cell?.IndexPosition ?? position;

        public CellItem()
        {
            colorID = ColorId.None;
            cellBehaviour = null;
        }

        public void InitEmptyItem(Vector2Int? position = null)
        {
            this.position = position ?? cellBehaviour.IndexPosition;
            colorID = ColorId.None;
            cellBehaviour = null;
        }

        public void InitStaticItem(Vector2Int position)
        {
            this.position = position;
            colorID = ColorId.Static;
            cellBehaviour = null;
        }

        public void InitColoredItem(CellBehaviour cell)
        {
            cellBehaviour = cell;
            colorID = cell.ColorID;
        }

        public void InitColoredItem(ColorId nextLevel)
        {
            Cell.Init(nextLevel);
            colorID = nextLevel;
        }
    }
}