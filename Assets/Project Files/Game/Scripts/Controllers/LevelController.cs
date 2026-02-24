using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Watermelon;

namespace Watermelon.JellyMerge
{
    public class LevelController : MonoBehaviour
    {
        private static LevelController instance;

        [Header("Settings")]
        public int particlesLimit = 50;

        [Header("References")]
        public MeshFilter borderMeshFilter;

        private Level level;
        private IPool cellsPool;
        private IPool cellsBackPool;
        private IPool staticCellsPool;

        private List<List<CellItem>> playground;
        private List<List<int>> sameColoresNeighboursMatrix;
        private List<int> colorsAmount;
        private List<CellBehaviour> lastCellsOfColor;

        private bool isTouchActive = false;
        private bool stuckResolved = true;
        private bool lastMoveHasMerge = false;

        private float ParticlesSpawnChance => Mathf.Clamp01((float)instance.particlesLimit / instance.activeCubesAmount);
        private int activeCubesAmount;

        private Vector3 prevInput;
        private Vector3 startInput;

        private Swipe swipeControls;
        private Vector2Int lastMove;

        public static Vector2Int LastMove
        {
            get { return instance.lastMove; }
        }


        public static float ParticleSpawnChance
        {
            get { return instance.ParticlesSpawnChance; }
        }


        private void Awake()
        {
            instance = this;

            cellsBackPool = PoolManager.GetPoolByName("CellBackground");
            cellsPool = PoolManager.GetPoolByName("CellBehaviour");
            staticCellsPool = PoolManager.GetPoolByName("StaticCell");

            swipeControls = gameObject.AddComponent<Swipe>();
        }

        #region Level Loading

        public static void Load(Level levelToLoad)
        {
            instance.level = levelToLoad;
            instance.LoadLevel();

            instance.isTouchActive = true;

            instance.CheckForLevelComplete();
        }

        private void LoadLevel()
        {
            stuckResolved = false;

            playground = new List<List<CellItem>>();
            colorsAmount = new List<int>();
            lastCellsOfColor = new List<CellBehaviour>();
            cellsPool.ReturnToPoolEverything();
            cellsBackPool.ReturnToPoolEverything();
            staticCellsPool.ReturnToPoolEverything();

            for (int i = 0; i < System.Enum.GetNames(typeof(CellType)).Length; i++)
            {
                colorsAmount.Add(0);
                lastCellsOfColor.Add(null);
            }

            activeCubesAmount = 0;
            int xLength = level.items.Length;
            int zLength = level.items[0].ints.Length;

            for (int i = 0; i < xLength; i++)
            {
                List<CellItem> currentLine = new List<CellItem>();
                for (int j = 0; j < zLength; j++)
                {
                    CellItem newCell = new CellItem();
                    newCell.Position = new Vector2Int(i, j);

                    CellType currentCellType = (CellType)level.items[i].ints[j];

                    if (currentCellType == CellType.None)
                    {
                        newCell.CellType = CellType.None;
                    }
                    else if (currentCellType == CellType.Static)
                    {
                        newCell.CellType = CellType.None;
                        newCell.Cell     = staticCellsPool.GetPooledObject().SetPosition(new Vector3(i, 0f, j)).GetComponent<CellBehaviour>();

                        colorsAmount[(int)CellType.Static]++;
                    }
                    else
                    {
                        activeCubesAmount++;

                        newCell.CellType = currentCellType;
                        newCell.Cell     = cellsPool.GetPooledObject().SetPosition(new Vector3(i, 0f, j)).GetComponent<CellBehaviour>();

                        colorsAmount[level.items[i].ints[j]]++;
                    }

                    currentLine.Add(newCell);
                    cellsBackPool.GetPooledObject().SetPosition(new Vector3(i, 0.01f, j)).SetEulerAngles(new Vector3(90f, 0f, 0));
                }

                playground.Add(currentLine);
            }

            OnLevelLoaded();
        }

        private void OnLevelLoaded()
        {
            Vector3 levelCenter = new Vector3(-0.5f, 0f, -0.5f) + new Vector3(level.size.x * 0.5f, 0f, level.size.y * 0.5f);
            CameraController.Init(levelCenter, level.size);
            borderMeshFilter.mesh = level.GenerateBorder(CameraController.FrustrumSize);
        }

        #endregion

        #region Touch and Movement

        private void Update()
        {
            if (!isTouchActive)
                return;

            if (swipeControls.SwipeRight)
            {
                OnSwipe(Vector2Int.right);
            }
            else if (swipeControls.SwipeLeft)
            {
                OnSwipe(Vector2Int.left);
            }
            else if (swipeControls.SwipeTop)
            {
                OnSwipe(Vector2Int.up);
            }
            else if (swipeControls.SwipeBottom)
            {
                OnSwipe(Vector2Int.down);
            }

#if UNITY_EDITOR
            Vector2 input = InputController.MoveAction.ReadValue<Vector2>();
            if (input.magnitude > 0)
            {
                OnSwipe(new Vector2Int(Mathf.RoundToInt(input.x), Mathf.RoundToInt(input.y)));
            }
#endif
        }

        private void ResetStartTouchPostion()
        {
            startInput = InputController.MousePosition;
            prevInput = InputController.MousePosition;
        }

        private void OnSwipe(Vector2Int direction)
        {
            ResetStartTouchPostion();

            // Play swipe sound
            AudioController.PlaySound(AudioController.AudioClips.swipeClip);

            StartCoroutine(Move(direction));

            UIGame gameUI = UIController.GetPage<UIGame>();
            if (!gameUI.IsPageDisplayed)
            {
                GameController.OnTapPerformed();
            }
        }

        private IEnumerator Move(Vector2Int direction)
        {
            isTouchActive = false;

            int lineCount = GetLinesAmount(direction);
            int itemCount = GetItemsInLineAmount(direction);

            for (int line = 0; line < lineCount; line++)
            {
                for (int item = 0; item < itemCount; item++)
                {
                    var cell = GetCell(direction, line, item);
                    if (cell.CellType == CellType.Static)
                    {
                        continue;
                    }

                    // find movable cell
                    CellItem lastMovableCell = null;
                    for (int itemBefore = item - 1; itemBefore >= 0; itemBefore--)
                    {
                        var cellBefore = GetCell(direction, line, itemBefore);
                        if (cellBefore.CellType == CellType.Static)
                        {
                            break;
                        }

                        if (cellBefore.CellType == cell.CellType)
                        {
                            lastMovableCell = null;
                            MoveCell(cellBefore, cellBefore, PostMoveAction.Disable);
                            MoveCell(cell, cellBefore, PostMoveAction.Upgrade);
                        }

                        if (cellBefore.CellType == CellType.None)
                        {
                            lastMovableCell = cellBefore;
                        }
                    }

                    if (lastMovableCell != null)
                    {
                        MoveCell(cell, lastMovableCell, PostMoveAction.None);
                    }
                }
            }

            yield return new WaitForSeconds(CellBehaviour.AnimationTime);

            isTouchActive = true;
            CheckForLevelComplete();
        }


        // private IEnumerator Move(Vector2Int direction)
        // {
        //     isTouchActive = false;
        //
        //     int lineCount = GetLinesAmount(direction);
        //     int itemCount = GetItemsInLineAmount(direction);
        //
        //     for (int line = 0; line < lineCount; line++)
        //     {
        //         for (int item = 0; item < itemCount; item++)
        //         {
        //             var cell = GetCell(direction, line, item);
        //             if (cell.CellType == CellType.Static)
        //             {
        //                 continue;
        //             }
        //
        //             // find movable cell
        //             CellItem lastMovableCell = null;
        //             for (int itemBefore = item - 1; itemBefore >= 0; itemBefore--)
        //             {
        //                 var cellBefore = GetCell(direction, line, itemBefore);
        //                 if (cellBefore.CellType == CellType.Static)
        //                 {
        //                     break;
        //                 }
        //
        //                 if (cellBefore.CellType == cell.CellType)
        //                 {
        //                     lastMovableCell = null;
        //                     MoveCell(cellBefore, cellBefore, PostMoveAction.Disable);
        //                     MoveCell(cell, cellBefore, PostMoveAction.Upgrade);
        //                 }
        //
        //                 if (cellBefore.CellType == CellType.None)
        //                 {
        //                     lastMovableCell = cellBefore;
        //                 }
        //             }
        //
        //             if (lastMovableCell != null)
        //             {
        //                 MoveCell(cell, lastMovableCell, PostMoveAction.None);
        //             }
        //         }
        //     }
        //
        //     yield return new WaitForSeconds(CellBehaviour.AnimationTime);
        //
        //     isTouchActive = true;
        //     CheckForLevelComplete();
        // }

        // returns vertical lines amount on UP or DOWN swipe and oposite
        private int GetLinesAmount(Vector2Int direction)
        {
            if (direction == Vector2Int.up || direction == Vector2Int.down)
            {
                return level.size.x;
            }
            else
            {
                return level.size.y;
            }
        }

        // returns vertical lines items amount on UP or DOWN swipe and oposite
        private int GetItemsInLineAmount(Vector2Int direction)
        {
            if (direction == Vector2Int.up || direction == Vector2Int.down)
            {
                return level.size.y;
            }
            else
            {
                return level.size.x;
            }
        }

        private CellItem GetCell(Vector2Int direction, int line, int item)
        {
            if (direction == Vector2Int.up || direction == Vector2Int.down)
            {
                return playground[line][direction.y == -1 ? item : level.size.y - 1 - item];
            }
            else
            {
                return playground[direction.x == -1 ? item : level.size.x - 1 - item][line];
            }
        }

        private void MoveCell(CellItem from, CellItem to, PostMoveAction action)
        {
            // if (from.Cell == null)
            //     return;
            //
            // var offset = to.Position - from.Position;
            // from.Cell.Move(offset, action);
            //
            // if (action == PostMoveAction.Upgrade)
            // {
            //     to.Init(to.CellType + 1);
            //     from.Init(CellType.None);
            // }
            // else if (action == PostMoveAction.None)
            // {
            //     to.Init(to.CellType);
            //     from.Init(CellType.None);
            // }
            // else if (action == PostMoveAction.Disable)
            // {
            //     to.Init(CellType.None);
            //     from.Init(CellType.None);
            // }
        }

        public static void OnCellDeactivated()
        {
            if (instance.activeCubesAmount > 0)
            {
                instance.activeCubesAmount--;
            }
        }

#endregion

        #region Level Logic

        private void CheckForLevelComplete()
        {
            if (IsLevelComplete())
            {
                LevelComplete();
            }
            else if (!lastMoveHasMerge && IsLevelStucked())
            {
                ResolveStuckSituation();
            }
        }

        private bool IsLevelComplete()
        {
            bool isLevelComplete = true;

            for (int i = 2; i < colorsAmount.Count; i++)
            {
                if (colorsAmount[i] > 1 && i != (int)CellType.None && i != (int)CellType.Static)
                {
                    isLevelComplete = false;
                }
            }

            return isLevelComplete;
        }

        private bool IsLevelStucked()
        {
            if (stuckResolved || colorsAmount[(int)CellType.Static] > 0)
            {
                return false;
            }

            int[] xFilledCells = new int[level.size.x];
            int[] zFilledCells = new int[level.size.y];

            int maxNumberX = 0;
            int maxNumberZ = 0;

            int notZeroItemsAmountX = 0;
            int notZeroItemsAmountZ = 0;

            for (int i = 0; i < level.size.x; i++)
            {
                for (int j = 0; j < level.size.y; j++)
                {
                    if (playground[i][j].CellType != CellType.None && playground[i][j].CellType != CellType.Static)
                    {
                        xFilledCells[i]++;
                        zFilledCells[j]++;

                        if (xFilledCells[i] > maxNumberX)
                        {
                            maxNumberX = xFilledCells[i];
                        }

                        if (zFilledCells[j] > maxNumberZ)
                        {
                            maxNumberZ = zFilledCells[j];
                        }

                        if (xFilledCells[i] == 1)
                        {
                            notZeroItemsAmountX++;
                        }

                        if (zFilledCells[j] == 1)
                        {
                            notZeroItemsAmountZ++;
                        }
                    }
                    else if (playground[i][j].CellType == CellType.Static)
                    {
                        return false;
                    }
                }
            }

            // first check for rectangle or corner figure
            if (maxNumberX != notZeroItemsAmountZ || maxNumberZ != notZeroItemsAmountX)
            {
                return false;
            }

            // trying to find rectangle
            if (FindRectangle(xFilledCells, zFilledCells))
            {
                Debug.Log("Level stucked: Rectangle");
                return true;
            }

            // corner should have not paired sides lenght
            if (maxNumberX % 2 == 0 || maxNumberZ % 2 == 0)
            {
                return false;
            }

            // trying to find corner
            if (FindCorner(xFilledCells, zFilledCells))
            {
                Debug.Log("Level stucked: Corner");
                return true;
            }

            return false;
        }

        private bool FindCorner(int[] xFilledCells, int[] zFilledCells)
        {
            int lastNumber = xFilledCells[0];
            bool increasing = xFilledCells[0] <= 1;

            for (int i = 1; i < xFilledCells.Length; i++)
            {
                if (increasing)
                {
                    if (xFilledCells[i] != lastNumber)
                    {
                        if (lastNumber == 0)
                        {
                            if (xFilledCells[i] == 1)
                            {
                                lastNumber = 1;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else if (lastNumber == 1)
                        {
                            if (xFilledCells[i] <= 1 || i != xFilledCells.Length - 1)
                            {
                                return false;
                            }
                        }
                    }
                }
                else
                {
                    if (xFilledCells[i] != lastNumber)
                    {
                        if (lastNumber > 1)
                        {
                            if (xFilledCells[i] == 1)
                            {
                                lastNumber = 1;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else if (lastNumber == 1)
                        {
                            if (xFilledCells[i] == 0)
                            {
                                lastNumber = 0;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else
                        {
                            return false;
                        }
                    }
                    else if (xFilledCells[i] > 1)
                    {
                        return false;
                    }
                }
            }

            lastNumber = zFilledCells[0];
            increasing = zFilledCells[0] <= 1;

            for (int i = 1; i < zFilledCells.Length; i++)
            {
                if (increasing)
                {
                    if (zFilledCells[i] != lastNumber)
                    {
                        if (lastNumber == 0)
                        {
                            if (zFilledCells[i] == 1)
                            {
                                lastNumber = 1;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else if (lastNumber == 1)
                        {
                            if (zFilledCells[i] <= 1 || i != zFilledCells.Length - 1)
                            {
                                return false;
                            }
                        }
                    }
                }
                else
                {
                    if (zFilledCells[i] != lastNumber)
                    {
                        if (lastNumber > 1)
                        {
                            if (zFilledCells[i] == 1)
                            {
                                lastNumber = 1;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else if (lastNumber == 1)
                        {
                            if (zFilledCells[i] == 0)
                            {
                                lastNumber = 0;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else
                        {
                            return false;
                        }
                    }
                    else if (zFilledCells[i] > 1)
                    {
                        return false;
                    }
                }
            }

            return CheckForChessLayout();
        }

        private bool FindRectangle(int[] xFilledCells, int[] zFilledCells)
        {

            int expectedNumber = xFilledCells[0];
            bool foundFigure = xFilledCells[0] != 0;

            for (int i = 1; i < xFilledCells.Length; i++)
            {
                if (xFilledCells[i] != expectedNumber)
                {
                    if (foundFigure && xFilledCells[i] == 0)
                    {
                        expectedNumber = 0;
                    }
                    else if (!foundFigure && expectedNumber == 0)
                    {
                        expectedNumber = xFilledCells[i];
                    }
                    else
                    {
                        return false;
                    }
                }
            }


            expectedNumber = zFilledCells[0];
            foundFigure = zFilledCells[0] != 0;

            for (int i = 1; i < zFilledCells.Length; i++)
            {
                if (zFilledCells[i] != expectedNumber)
                {
                    if (foundFigure && zFilledCells[i] == 0)
                    {
                        expectedNumber = 0;
                    }
                    else if (!foundFigure && expectedNumber == 0)
                    {
                        expectedNumber = zFilledCells[i];
                    }
                    else
                    {
                        return false;
                    }
                }
            }

            return CheckForChessLayout();
        }

        private bool CheckForChessLayout()
        {
            bool isStuked = true;

            CellItem firstItem = null;

            for (int i = 0; i < level.size.x; i++)
            {
                for (int j = 0; j < level.size.y; j++)
                {
                    if (firstItem == null && playground[i][j].CellType != CellType.None && playground[i][j].CellType != CellType.Static)
                    {
                        firstItem = playground[i][j];
                    }
                }
            }

            if (firstItem == null)
            {
                LevelComplete();
                return false;
            }

            sameColoresNeighboursMatrix = new List<List<int>>();

            for (int i = 0; i < level.size.x; i++)
            {
                List<int> currentLine = new List<int>();

                for (int j = 0; j < level.size.y; j++)
                {
                    currentLine.Add(-1);
                }

                sameColoresNeighboursMatrix.Add(currentLine);
            }

            isStuked = !FoundSameColoredNeighbour(firstItem.Cell);

            return isStuked;
        }

        private bool FoundSameColoredNeighbour(CellBehaviour currentCell)
        {
            sameColoresNeighboursMatrix[currentCell.IndexPosition.x][currentCell.IndexPosition.y] = 0;

            bool result = CheckNeightbourOnDirection(currentCell, Vector2Int.right);
            if (result)
                return true;

            result = CheckNeightbourOnDirection(currentCell, Vector2Int.up);
            if (result)
                return true;

            result = CheckNeightbourOnDirection(currentCell, Vector2Int.left);
            if (result)
                return true;

            result = CheckNeightbourOnDirection(currentCell, Vector2Int.down);
            if (result)
                return true;

            return false;
        }

        private bool CheckNeightbourOnDirection(CellBehaviour currentCell, Vector2Int direction)
        {
            Vector2Int neighbourIndex = currentCell.IndexPosition + direction;

            if (neighbourIndex.x >= 0 && neighbourIndex.x < level.size.x && neighbourIndex.y >= 0 && neighbourIndex.y < level.size.y)
            {
                CellItem neighbour = playground[neighbourIndex.x][neighbourIndex.y];

                // if neighbour has same color
                if (neighbour.CellType == currentCell.CellType)
                {
                    return true;
                }
                // if neighbour is of other color and it's not checked already
                else if (neighbour.CellType != CellType.None && neighbour.CellType != CellType.Static && sameColoresNeighboursMatrix[neighbourIndex.x][neighbourIndex.y] == -1)
                {
                    bool neighbourFoundSameColor = FoundSameColoredNeighbour(neighbour.Cell);

                    if (neighbourFoundSameColor)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void ResolveStuckSituation()
        {
            if (playground[0][0].CellType == CellType.None)
            {
                stuckResolved = true;

                SpawnStaticCell(new Vector2Int(0, 0));
                return;
            }

            if (playground[0][level.size.y - 1].CellType == CellType.None)
            {
                stuckResolved = true;

                SpawnStaticCell(new Vector2Int(0, level.size.y - 1));
                return;
            }

            if (playground[level.size.x - 1][0].CellType == CellType.None)
            {
                stuckResolved = true;

                SpawnStaticCell(new Vector2Int(level.size.x - 1, 0));
                return;
            }

            if (playground[level.size.x - 1][level.size.y - 1].CellType == CellType.None)
            {
                stuckResolved = true;

                SpawnStaticCell(new Vector2Int(level.size.x - 1, level.size.y - 1));
                return;
            }
        }

        private void SpawnStaticCell(Vector2Int indexPosition)
        {
            staticCellsPool.GetPooledObject().SetPosition(new Vector3(indexPosition.x, 0f, indexPosition.y));
            playground[indexPosition.x][indexPosition.y].CellType = CellType.Static;
            playground[indexPosition.x][indexPosition.y].Cell     = staticCellsPool.GetPooledObject().SetPosition(new Vector3(indexPosition.x, 0f, indexPosition.y)).GetComponent<CellBehaviour>();
        }

        #endregion

        #region Final Animations
        public static void SkipLevel()
        {
            instance.StartCoroutine(instance.SkipLevelCoroutine());
        }

        private void LevelComplete()
        {
            isTouchActive = false;

            StartCoroutine(LevelCompleteAnimation());
        }

        private IEnumerator SkipLevelCoroutine()
        {
            yield return ClearCoroutine();

            GameController.OnLevelComplete();
        }

        private IEnumerator LevelCompleteAnimation()
        {
            for (int i = 2; i < colorsAmount.Count; i++)
            {
                if (lastCellsOfColor[i] != null)
                {
                    Vector2Int cellIndex = lastCellsOfColor[i].IndexPosition;
                    playground[cellIndex.x][cellIndex.y].CellType = CellType.None;

                    lastCellsOfColor[i].Hide();

                    lastCellsOfColor[i] = null;
                }
            }

            yield return new WaitForSeconds(1f);
            GameController.OnLevelComplete();
        }

        private Vector3 GetFireworkOffset()
        {
            return new Vector3(Random.Range(-level.size.x * 0.7f, level.size.x * 0.7f), 0f, Random.Range(-level.size.y * 0.25f, level.size.y * 0.25f));
        }

        public static void Restart()
        {
            if (instance.isTouchActive)
                instance.StartCoroutine(instance.RestartCoroutine());
        }

        private IEnumerator RestartCoroutine()
        {
            yield return ClearCoroutine();

            Load(level);
        }

        public static void ClearLevel()
        {
            instance.StartCoroutine(instance.ClearCoroutine());
        }

        private IEnumerator ClearCoroutine()
        {
            for (int i = 0; i < playground.Count; i++)
            {
                for (int j = 0; j < playground[i].Count; j++)
                {
                    if (playground[i][j].CellType != CellType.None && playground[i][j].CellType != CellType.Static)
                    {
                        playground[i][j].Cell.Hide();
                    }
                }
            }

            yield return new WaitForSeconds(0.8f);

            cellsPool.ReturnToPoolEverything();
            staticCellsPool.ReturnToPoolEverything();
        }

        #endregion
    }
}