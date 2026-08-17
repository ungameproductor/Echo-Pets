using System.Collections.Generic;
using UnityEngine;
using EchoPets.Inventory;

namespace EchoPets.Room
{
    /// <summary>
    /// Represents a 2D grid space in the pet's room for furniture placement.
    /// Manages coordinate mapping, floor vs wall surface bounds, cell occupancy tracking,
    /// and spatial collision queries.
    /// </summary>
    public class PlacementGrid : MonoBehaviour
    {
        [Header("Grid Configuration")]
        [Tooltip("Width of the grid in cells.")]
        [SerializeField] private int _gridWidth = 10;

        [Tooltip("Height of the grid in cells.")]
        [SerializeField] private int _gridHeight = 10;

        [Tooltip("Size of each grid cell in world units.")]
        [SerializeField] private float _cellSize = 1.0f;

        [Tooltip("World position corresponding to grid coordinate (0, 0) - bottom-left corner.")]
        [SerializeField] private Vector3 _gridOrigin = new Vector3(-5f, -5f, 0f);

        [Header("Surface Bounds")]
        [Tooltip("Cell bounds defining the floor surface region.")]
        [SerializeField] private RectInt _floorBounds = new RectInt(0, 0, 10, 5);

        [Tooltip("Cell bounds defining the wall surface region.")]
        [SerializeField] private RectInt _wallBounds = new RectInt(0, 5, 10, 5);

        // Occupancy tracking grid: [x, y] contains the occupying FurnitureObject reference or null.
        private FurnitureObject[,] _occupancyGrid;

        #region Properties

        public int GridWidth => _gridWidth;
        public int GridHeight => _gridHeight;
        public float CellSize => _cellSize;
        public Vector3 GridOrigin => _gridOrigin;
        public RectInt FloorBounds => _floorBounds;
        public RectInt WallBounds => _wallBounds;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            InitializeGrid();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Initializes the occupancy grid array.
        /// </summary>
        public void InitializeGrid()
        {
            _occupancyGrid = new FurnitureObject[_gridWidth, _gridHeight];
        }

        #endregion

        #region Coordinate Mapping

        /// <summary>
        /// Converts a world space position to 2D grid coordinates.
        /// </summary>
        public Vector2Int WorldToGridPosition(Vector3 worldPos)
        {
            Vector3 relativePos = worldPos - _gridOrigin;
            int x = Mathf.FloorToInt(relativePos.x / _cellSize);
            int y = Mathf.FloorToInt(relativePos.y / _cellSize);
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// Converts 2D grid coordinates to world space position (center of the footprint cell area).
        /// </summary>
        public Vector3 GridToWorldPosition(Vector2Int gridPos, Vector2Int sizeCells = default)
        {
            if (sizeCells == default) sizeCells = Vector2Int.one;

            float xWorld = _gridOrigin.x + (gridPos.x + sizeCells.x * 0.5f) * _cellSize;
            float yWorld = _gridOrigin.y + (gridPos.y + sizeCells.y * 0.5f) * _cellSize;
            float zWorld = _gridOrigin.z;

            return new Vector3(xWorld, yWorld, zWorld);
        }

        #endregion

        #region Surface Bounds & Validation

        /// <summary>
        /// Checks whether a single cell coordinate is within grid bounds.
        /// </summary>
        public bool IsWithinGrid(int x, int y)
        {
            return x >= 0 && x < _gridWidth && y >= 0 && y < _gridHeight;
        }

        /// <summary>
        /// Checks whether a rectangular footprint area fits completely within grid bounds.
        /// </summary>
        public bool IsWithinBounds(Vector2Int gridPos, Vector2Int sizeCells)
        {
            return gridPos.x >= 0 && gridPos.y >= 0 &&
                   (gridPos.x + sizeCells.x) <= _gridWidth &&
                   (gridPos.y + sizeCells.y) <= _gridHeight;
        }

        /// <summary>
        /// Checks whether a rectangular footprint fits completely within the target surface bounds (Floor vs Wall).
        /// </summary>
        public bool IsWithinSurfaceBounds(Vector2Int gridPos, Vector2Int sizeCells, DecorSurfaceType surfaceType)
        {
            if (!IsWithinBounds(gridPos, sizeCells)) return false;

            RectInt targetBounds;
            switch (surfaceType)
            {
                case DecorSurfaceType.Floor:
                    targetBounds = _floorBounds;
                    break;

                case DecorSurfaceType.Wall:
                    targetBounds = _wallBounds;
                    break;

                default:
                    // If None, allow anywhere on grid
                    return true;
            }

            return gridPos.x >= targetBounds.x &&
                   gridPos.y >= targetBounds.y &&
                   (gridPos.x + sizeCells.x) <= (targetBounds.x + targetBounds.width) &&
                   (gridPos.y + sizeCells.y) <= (targetBounds.y + targetBounds.height);
        }

        #endregion

        #region Occupancy & Collision Checks

        /// <summary>
        /// Checks if any cell in the target rectangular area is currently occupied by another furniture object.
        /// </summary>
        public bool IsAreaOccupied(Vector2Int gridPos, Vector2Int sizeCells, FurnitureObject ignoreObject = null)
        {
            if (_occupancyGrid == null) InitializeGrid();

            for (int x = 0; x < sizeCells.x; x++)
            {
                for (int y = 0; y < sizeCells.y; y++)
                {
                    int cellX = gridPos.x + x;
                    int cellY = gridPos.y + y;

                    if (!IsWithinGrid(cellX, cellY)) return true;

                    FurnitureObject occupant = _occupancyGrid[cellX, cellY];
                    if (occupant != null && occupant != ignoreObject)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Checks whether placing a furniture item at gridPos with sizeCells and surfaceType is valid (within bounds, matching surface, non-overlapping).
        /// </summary>
        public bool IsValidPlacement(Vector2Int gridPos, Vector2Int sizeCells, DecorSurfaceType surfaceType, FurnitureObject ignoreObject = null)
        {
            if (!IsWithinSurfaceBounds(gridPos, sizeCells, surfaceType)) return false;
            if (IsAreaOccupied(gridPos, sizeCells, ignoreObject)) return false;

            return true;
        }

        /// <summary>
        /// Registers a furniture object on the grid across all cells covered by its footprint.
        /// </summary>
        public bool RegisterFurniture(FurnitureObject furniture, Vector2Int gridPos, Vector2Int sizeCells)
        {
            if (furniture == null) return false;
            if (_occupancyGrid == null) InitializeGrid();

            // Clear any prior registration for this furniture object
            UnregisterFurniture(furniture);

            for (int x = 0; x < sizeCells.x; x++)
            {
                for (int y = 0; y < sizeCells.y; y++)
                {
                    int cellX = gridPos.x + x;
                    int cellY = gridPos.y + y;

                    if (IsWithinGrid(cellX, cellY))
                    {
                        _occupancyGrid[cellX, cellY] = furniture;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Removes a furniture object from all occupied grid cells.
        /// </summary>
        public void UnregisterFurniture(FurnitureObject furniture)
        {
            if (furniture == null || _occupancyGrid == null) return;

            for (int x = 0; x < _gridWidth; x++)
            {
                for (int y = 0; y < _gridHeight; y++)
                {
                    if (_occupancyGrid[x, y] == furniture)
                    {
                        _occupancyGrid[x, y] = null;
                    }
                }
            }
        }

        /// <summary>
        /// Gets the FurnitureObject occupying a specific cell coordinate, if any.
        /// </summary>
        public FurnitureObject GetFurnitureAtCell(Vector2Int gridPos)
        {
            if (_occupancyGrid == null || !IsWithinGrid(gridPos.x, gridPos.y)) return null;
            return _occupancyGrid[gridPos.x, gridPos.y];
        }

        /// <summary>
        /// Clears all occupancy registrations on the grid.
        /// </summary>
        public void ClearGrid()
        {
            if (_occupancyGrid == null)
            {
                InitializeGrid();
                return;
            }

            for (int x = 0; x < _gridWidth; x++)
            {
                for (int y = 0; y < _gridHeight; y++)
                {
                    _occupancyGrid[x, y] = null;
                }
            }
        }

        #endregion

        #region Debug Gizmos

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            // Draw overall grid
            Gizmos.color = new Color(0.8f, 0.8f, 0.8f, 0.3f);
            for (int x = 0; x <= _gridWidth; x++)
            {
                Vector3 start = _gridOrigin + new Vector3(x * _cellSize, 0, 0);
                Vector3 end = _gridOrigin + new Vector3(x * _cellSize, _gridHeight * _cellSize, 0);
                Gizmos.DrawLine(start, end);
            }

            for (int y = 0; y <= _gridHeight; y++)
            {
                Vector3 start = _gridOrigin + new Vector3(0, y * _cellSize, 0);
                Vector3 end = _gridOrigin + new Vector3(_gridWidth * _cellSize, y * _cellSize, 0);
                Gizmos.DrawLine(start, end);
            }

            // Draw Floor surface bounds (Green)
            Gizmos.color = new Color(0.2f, 0.9f, 0.2f, 0.25f);
            Vector3 floorCenter = _gridOrigin + new Vector3((_floorBounds.x + _floorBounds.width * 0.5f) * _cellSize,
                                                           (_floorBounds.y + _floorBounds.height * 0.5f) * _cellSize, 0);
            Vector3 floorSize = new Vector3(_floorBounds.width * _cellSize, _floorBounds.height * _cellSize, 0.1f);
            Gizmos.DrawCube(floorCenter, floorSize);

            // Draw Wall surface bounds (Blue)
            Gizmos.color = new Color(0.2f, 0.5f, 0.9f, 0.25f);
            Vector3 wallCenter = _gridOrigin + new Vector3((_wallBounds.x + _wallBounds.width * 0.5f) * _cellSize,
                                                          (_wallBounds.y + _wallBounds.height * 0.5f) * _cellSize, 0);
            Vector3 wallSize = new Vector3(_wallBounds.width * _cellSize, _wallBounds.height * _cellSize, 0.1f);
            Gizmos.DrawCube(wallCenter, wallSize);
        }
#endif

        #endregion
    }
}
