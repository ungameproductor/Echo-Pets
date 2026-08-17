using System;
using System.Collections.Generic;
using UnityEngine;
using EchoPets.Core;
using EchoPets.Inventory;

namespace EchoPets.Room
{
    /// <summary>
    /// Singleton manager oversight for room decoration mode, grid alignment, surface validation,
    /// furniture interaction (dragging, rotation, recall), theme switching, and persistent save data sync.
    /// </summary>
    public class RoomManager : MonoBehaviour
    {
        public static RoomManager Instance { get; private set; }

        [Header("Grid Reference")]
        [Tooltip("Reference to the PlacementGrid mapping room coordinate space.")]
        [SerializeField] private PlacementGrid _placementGrid;

        [Header("Visual Theme Renderers")]
        [Tooltip("SpriteRenderer or Renderer for floor surface visual theme.")]
        [SerializeField] private SpriteRenderer _floorRenderer;

        [Tooltip("SpriteRenderer or Renderer for wall surface visual theme.")]
        [SerializeField] private SpriteRenderer _wallRenderer;

        [Header("Room Setup")]
        [Tooltip("Container Transform under which placed furniture GameObjects are instantiated.")]
        [SerializeField] private Transform _furnitureParent;

        [Tooltip("Fallback default furniture prefab used if ItemData.FurniturePrefab is unassigned.")]
        [SerializeField] private GameObject _defaultFurniturePrefab;

        [Header("Current State")]
        [SerializeField] private bool _isDecorMode = false;
        [SerializeField] private string _floorThemeID = "wood_floor";
        [SerializeField] private string _wallThemeID = "cozy_wallpaper";

        private readonly List<FurnitureObject> _placedFurnitureList = new List<FurnitureObject>();
        private FurnitureObject _selectedFurniture = null;
        private FurnitureObject _draggedFurniture = null;
        private Vector2Int _dragPreviousGridPos = Vector2Int.zero;
        private int _dragPreviousRotation = 0;
        private bool _isNewPlacement = false;

        #region Properties & Events

        /// <summary> True if room is currently in Decor Mode. </summary>
        public bool IsDecorMode => _isDecorMode;

        /// <summary> Currently selected furniture object in Decor Mode. </summary>
        public FurnitureObject SelectedFurniture => _selectedFurniture;

        /// <summary> Reference to active PlacementGrid component. </summary>
        public PlacementGrid PlacementGrid => _placementGrid;

        /// <summary> Currently active floor theme identifier. </summary>
        public string FloorThemeID => _floorThemeID;

        /// <summary> Currently active wall theme identifier. </summary>
        public string WallThemeID => _wallThemeID;

        /// <summary> Read-only list of all placed furniture in the room. </summary>
        public IReadOnlyList<FurnitureObject> PlacedFurniture => _placedFurnitureList;

        /// <summary> Fired when Decor Mode is toggled (active). </summary>
        public static event Action<bool> OnDecorModeToggled;

        /// <summary> Fired when a furniture object is selected or deselected. </summary>
        public static event Action<FurnitureObject> OnFurnitureSelected;

        /// <summary> Fired when a furniture object is successfully placed on grid. </summary>
        public static event Action<FurnitureObject> OnFurniturePlaced;

        /// <summary> Fired when a furniture object is recalled to inventory. </summary>
        public static event Action<FurnitureObject> OnFurnitureRecalled;

        /// <summary> Fired when floor or wall visual themes change (floorThemeID, wallThemeID). </summary>
        public static event Action<string, string> OnRoomThemeChanged;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (_placementGrid == null)
            {
                _placementGrid = GetComponentInChildren<PlacementGrid>();
                if (_placementGrid == null)
                {
                    _placementGrid = gameObject.AddComponent<PlacementGrid>();
                }
            }

            if (_furnitureParent == null)
            {
                _furnitureParent = transform;
            }
        }

        private void OnEnable()
        {
            GameManager.OnSaveDataLoaded += HandleSaveDataLoaded;
        }

        private void OnDisable()
        {
            GameManager.OnSaveDataLoaded -= HandleSaveDataLoaded;
        }

        private void Start()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                LoadFromSaveData(SaveManager.Instance.CurrentSaveData);
            }
        }

        private void Update()
        {
            if (!_isDecorMode) return;

            // Optional keyboard shortcuts for Decor Mode control
            if (Input.GetKeyDown(KeyCode.R) && _selectedFurniture != null)
            {
                RotateSelectedFurniture();
            }

            if (Input.GetKeyDown(KeyCode.Delete) && _selectedFurniture != null)
            {
                RecallSelectedFurniture();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                DeselectFurniture();
            }
        }

        #endregion

        #region Decor Mode Toggle

        /// <summary>
        /// Toggles Decor Mode on/off.
        /// </summary>
        public void ToggleDecorMode()
        {
            SetDecorMode(!_isDecorMode);
        }

        /// <summary>
        /// Sets Decor Mode active state.
        /// </summary>
        public void SetDecorMode(bool active)
        {
            if (_isDecorMode == active) return;

            _isDecorMode = active;

            if (!_isDecorMode)
            {
                DeselectFurniture();
            }

            OnDecorModeToggled?.Invoke(_isDecorMode);
            Debug.Log($"[RoomManager] Decor Mode set to: {_isDecorMode}");
        }

        #endregion

        #region Furniture Selection & Mouse Input Handlers

        /// <summary>
        /// Selects a furniture object.
        /// </summary>
        public void SelectFurniture(FurnitureObject furniture)
        {
            if (_selectedFurniture == furniture) return;

            if (_selectedFurniture != null)
            {
                _selectedFurniture.SetVisualState(PlacementVisualState.Normal);
            }

            _selectedFurniture = furniture;

            if (_selectedFurniture != null)
            {
                _selectedFurniture.SetVisualState(PlacementVisualState.Selected);
            }

            OnFurnitureSelected?.Invoke(_selectedFurniture);
        }

        /// <summary>
        /// Clears furniture selection.
        /// </summary>
        public void DeselectFurniture()
        {
            if (_selectedFurniture != null)
            {
                _selectedFurniture.SetVisualState(PlacementVisualState.Normal);
                _selectedFurniture = null;
                OnFurnitureSelected?.Invoke(null);
            }
        }

        /// <summary>
        /// Called from FurnitureObject OnMouseDown.
        /// </summary>
        public void OnFurnitureClicked(FurnitureObject furniture)
        {
            if (!_isDecorMode || furniture == null) return;

            SelectFurniture(furniture);

            _draggedFurniture = furniture;
            _dragPreviousGridPos = furniture.GridPosition;
            _dragPreviousRotation = furniture.RotationIndex;
            _isNewPlacement = false;

            // Temporarily unregister from grid while dragging
            _placementGrid.UnregisterFurniture(furniture);
        }

        /// <summary>
        /// Called from FurnitureObject OnMouseDrag.
        /// </summary>
        public void OnFurnitureDragged(FurnitureObject furniture)
        {
            if (!_isDecorMode || furniture == null || _draggedFurniture != furniture) return;

            Vector3 mouseWorldPos = GetMouseWorldPosition();
            Vector2Int newGridPos = _placementGrid.WorldToGridPosition(mouseWorldPos);

            furniture.SetGridPosition(newGridPos);
            Vector2Int rotatedSize = furniture.GetRotatedSizeCells();
            furniture.transform.position = _placementGrid.GridToWorldPosition(newGridPos, rotatedSize);

            bool isValid = _placementGrid.IsValidPlacement(newGridPos, rotatedSize, furniture.SurfaceType, furniture);
            furniture.SetVisualState(isValid ? PlacementVisualState.Valid : PlacementVisualState.Invalid);
        }

        /// <summary>
        /// Called from FurnitureObject OnMouseUp.
        /// </summary>
        public void OnFurnitureMouseUp(FurnitureObject furniture)
        {
            if (!_isDecorMode || furniture == null || _draggedFurniture != furniture) return;

            Vector2Int currentGridPos = furniture.GridPosition;
            Vector2Int rotatedSize = furniture.GetRotatedSizeCells();

            bool isValid = _placementGrid.IsValidPlacement(currentGridPos, rotatedSize, furniture.SurfaceType, furniture);

            if (isValid)
            {
                // Finalize placement at current position
                _placementGrid.RegisterFurniture(furniture, currentGridPos, rotatedSize);
                furniture.SetVisualState(PlacementVisualState.Selected);
                OnFurniturePlaced?.Invoke(furniture);
                SyncToSaveData();
            }
            else
            {
                if (_isNewPlacement)
                {
                    // Cancel placement and destroy
                    Destroy(furniture.gameObject);
                    if (furniture.ItemData != null && InventoryManager.Instance != null)
                    {
                        InventoryManager.Instance.AddItem(furniture.ItemData, 1);
                    }
                    DeselectFurniture();
                }
                else
                {
                    // Revert to previous position and rotation
                    furniture.SetRotation(_dragPreviousRotation);
                    furniture.SetGridPosition(_dragPreviousGridPos);
                    Vector2Int prevRotatedSize = furniture.GetRotatedSizeCells();
                    furniture.transform.position = _placementGrid.GridToWorldPosition(_dragPreviousGridPos, prevRotatedSize);
                    _placementGrid.RegisterFurniture(furniture, _dragPreviousGridPos, prevRotatedSize);
                    furniture.SetVisualState(PlacementVisualState.Selected);
                }
            }

            _draggedFurniture = null;
            _isNewPlacement = false;
        }

        #endregion

        #region Placement Mechanics

        /// <summary>
        /// Instantiates and places a decoration item from inventory into the room.
        /// Consumes 1 count from InventoryManager if successfully initialized.
        /// </summary>
        public bool TryPlaceFurnitureFromInventory(ItemData itemData)
        {
            if (itemData == null || itemData.Type != ItemType.Decoration)
            {
                Debug.LogWarning("[RoomManager] Item is not a Decoration item!");
                return false;
            }

            if (InventoryManager.Instance != null && !InventoryManager.Instance.HasItem(itemData.ItemID, 1))
            {
                Debug.LogWarning($"[RoomManager] Inventory does not contain item '{itemData.ItemID}'!");
                return false;
            }

            // Find default candidate grid cell based on surface type
            Vector2Int candidateCell = GetDefaultCandidateCell(itemData.SurfaceType);

            FurnitureObject furniture = InstantiateFurnitureObject(itemData, candidateCell, 0, Guid.NewGuid().ToString());
            if (furniture == null) return false;

            // Remove 1 from inventory
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.RemoveItem(itemData.ItemID, 1);
            }

            // Enable Decor Mode if not active
            SetDecorMode(true);
            SelectFurniture(furniture);

            // Trigger drag placement
            _draggedFurniture = furniture;
            _dragPreviousGridPos = candidateCell;
            _dragPreviousRotation = 0;
            _isNewPlacement = true;

            // Register on grid if valid immediately
            Vector2Int rotatedSize = furniture.GetRotatedSizeCells();
            if (_placementGrid.IsValidPlacement(candidateCell, rotatedSize, furniture.SurfaceType, furniture))
            {
                _placementGrid.RegisterFurniture(furniture, candidateCell, rotatedSize);
                furniture.SetVisualState(PlacementVisualState.Selected);
                OnFurniturePlaced?.Invoke(furniture);
                SyncToSaveData();
            }
            else
            {
                furniture.SetVisualState(PlacementVisualState.Invalid);
            }

            return true;
        }

        /// <summary>
        /// Directly instantiates a furniture object at a specified grid position.
        /// </summary>
        public FurnitureObject PlaceFurniture(ItemData itemData, Vector2Int gridPos, int rotationIndex = 0, string instanceID = null)
        {
            FurnitureObject furniture = InstantiateFurnitureObject(itemData, gridPos, rotationIndex, instanceID);
            if (furniture == null) return null;

            Vector2Int rotatedSize = furniture.GetRotatedSizeCells();
            _placementGrid.RegisterFurniture(furniture, gridPos, rotatedSize);

            OnFurniturePlaced?.Invoke(furniture);
            return furniture;
        }

        private FurnitureObject InstantiateFurnitureObject(ItemData itemData, Vector2Int gridPos, int rotationIndex, string instanceID)
        {
            GameObject prefab = (itemData != null && itemData.FurniturePrefab != null)
                ? itemData.FurniturePrefab
                : _defaultFurniturePrefab;

            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, _furnitureParent);
            }
            else
            {
                go = new GameObject(itemData != null ? itemData.ItemName : "FurnitureObject");
                go.transform.SetParent(_furnitureParent);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                if (itemData != null && itemData.Icon != null)
                {
                    sr.sprite = itemData.Icon;
                }
            }

            FurnitureObject furniture = go.GetComponent<FurnitureObject>();
            if (furniture == null)
            {
                furniture = go.AddComponent<FurnitureObject>();
            }

            furniture.Initialize(itemData, instanceID, itemData != null ? itemData.SurfaceType : DecorSurfaceType.Floor);
            furniture.SetRotation(rotationIndex);
            furniture.SetGridPosition(gridPos);

            Vector2Int rotatedSize = furniture.GetRotatedSizeCells();
            go.transform.position = _placementGrid.GridToWorldPosition(gridPos, rotatedSize);

            if (!_placedFurnitureList.Contains(furniture))
            {
                _placedFurnitureList.Add(furniture);
            }

            return furniture;
        }

        #endregion

        #region Rotation Mechanics

        /// <summary>
        /// Rotates currently selected furniture clockwise by 90 degrees if valid placement, or updates drag preview.
        /// </summary>
        public bool RotateSelectedFurniture()
        {
            if (_selectedFurniture == null) return false;
            return RotateFurniture(_selectedFurniture);
        }

        /// <summary>
        /// Rotates a furniture object 90 degrees clockwise and validates grid footprint.
        /// </summary>
        public bool RotateFurniture(FurnitureObject furniture)
        {
            if (furniture == null) return false;

            int oldRot = furniture.RotationIndex;
            int newRot = (oldRot + 1) % 4;

            furniture.SetRotation(newRot);
            Vector2Int rotatedSize = furniture.GetRotatedSizeCells();
            furniture.transform.position = _placementGrid.GridToWorldPosition(furniture.GridPosition, rotatedSize);

            bool isValid = _placementGrid.IsValidPlacement(furniture.GridPosition, rotatedSize, furniture.SurfaceType, furniture);

            if (_isDecorMode)
            {
                furniture.SetVisualState(isValid ? PlacementVisualState.Valid : PlacementVisualState.Invalid);
            }

            if (isValid)
            {
                _placementGrid.RegisterFurniture(furniture, furniture.GridPosition, rotatedSize);
                SyncToSaveData();
                return true;
            }

            return false;
        }

        #endregion

        #region Recall Mechanics

        /// <summary>
        /// Recalls currently selected furniture object back into player inventory and removes from room.
        /// </summary>
        public bool RecallSelectedFurniture()
        {
            if (_selectedFurniture == null) return false;
            return RecallFurniture(_selectedFurniture);
        }

        /// <summary>
        /// Recalls specified furniture object back into player inventory and removes from room.
        /// </summary>
        public bool RecallFurniture(FurnitureObject furniture)
        {
            if (furniture == null) return false;

            _placementGrid.UnregisterFurniture(furniture);
            _placedFurnitureList.Remove(furniture);

            if (_selectedFurniture == furniture)
            {
                _selectedFurniture = null;
            }

            // Return item back to inventory
            if (furniture.ItemData != null && InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(furniture.ItemData, 1);
            }

            OnFurnitureRecalled?.Invoke(furniture);

            Destroy(furniture.gameObject);
            SyncToSaveData();

            Debug.Log($"[RoomManager] Recalled furniture '{furniture.name}' back to inventory.");
            return true;
        }

        #endregion

        #region Floor & Wall Theme Mechanics

        /// <summary>
        /// Changes active floor theme identifier and updates visual theme renderer.
        /// </summary>
        public void SetFloorTheme(string themeID)
        {
            if (string.IsNullOrEmpty(themeID) || _floorThemeID == themeID) return;

            _floorThemeID = themeID;
            ApplyFloorThemeVisual(themeID);
            OnRoomThemeChanged?.Invoke(_floorThemeID, _wallThemeID);
            SyncToSaveData();
        }

        /// <summary>
        /// Changes active wall theme identifier and updates visual theme renderer.
        /// </summary>
        public void SetWallTheme(string themeID)
        {
            if (string.IsNullOrEmpty(themeID) || _wallThemeID == themeID) return;

            _wallThemeID = themeID;
            ApplyWallThemeVisual(themeID);
            OnRoomThemeChanged?.Invoke(_floorThemeID, _wallThemeID);
            SyncToSaveData();
        }

        private void ApplyFloorThemeVisual(string themeID)
        {
            if (_floorRenderer == null) return;
            ItemData themeItem = ItemDatabase.EnsureInstance().GetItem(themeID);
            if (themeItem != null && themeItem.Icon != null)
            {
                _floorRenderer.sprite = themeItem.Icon;
            }
        }

        private void ApplyWallThemeVisual(string themeID)
        {
            if (_wallRenderer == null) return;
            ItemData themeItem = ItemDatabase.EnsureInstance().GetItem(themeID);
            if (themeItem != null && themeItem.Icon != null)
            {
                _wallRenderer.sprite = themeItem.Icon;
            }
        }

        #endregion

        #region Save / Load Persistence Sync

        private void HandleSaveDataLoaded()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                LoadFromSaveData(SaveManager.Instance.CurrentSaveData);
            }
        }

        /// <summary>
        /// Restores floor/wall themes and instantiates all placed furniture from SaveData.
        /// </summary>
        public void LoadFromSaveData(SaveData saveData)
        {
            if (saveData == null) return;

            // Clear active placed furniture GameObjects
            ClearAllPlacedFurniture();

            // Load themes
            _floorThemeID = !string.IsNullOrEmpty(saveData.floorThemeID) ? saveData.floorThemeID : "wood_floor";
            _wallThemeID = !string.IsNullOrEmpty(saveData.wallThemeID) ? saveData.wallThemeID : "cozy_wallpaper";

            ApplyFloorThemeVisual(_floorThemeID);
            ApplyWallThemeVisual(_wallThemeID);

            ItemDatabase db = ItemDatabase.EnsureInstance();

            // Load placed furniture
            if (saveData.placedFurniture != null)
            {
                foreach (FurniturePlacementSaveData data in saveData.placedFurniture)
                {
                    ItemData item = db.GetItem(data.itemID);
                    if (item == null)
                    {
                        Debug.LogWarning($"[RoomManager] Item '{data.itemID}' not found in ItemDatabase during load.");
                        continue;
                    }

                    Vector3 pos = data.GetPosition();
                    Vector2Int gridPos = _placementGrid.WorldToGridPosition(pos);
                    int rotationIndex = Mathf.RoundToInt(data.rotZ / 90f) % 4;

                    PlaceFurniture(item, gridPos, rotationIndex, data.instanceID);
                }
            }

            Debug.Log($"[RoomManager] Loaded {_placedFurnitureList.Count} placed furniture items from save data.");
        }

        /// <summary>
        /// Serializes current room themes and placed furniture objects into SaveData.
        /// </summary>
        public void SaveToSaveData(SaveData saveData)
        {
            if (saveData == null) return;

            saveData.floorThemeID = _floorThemeID;
            saveData.wallThemeID = _wallThemeID;

            saveData.placedFurniture.Clear();

            foreach (FurnitureObject furniture in _placedFurnitureList)
            {
                if (furniture == null || furniture.ItemData == null) continue;

                Vector3 pos = furniture.transform.position;
                float rotZ = furniture.RotationIndex * 90f;

                FurniturePlacementSaveData saveDataEntry = new FurniturePlacementSaveData(
                    furniture.InstanceID,
                    furniture.ItemData.ItemID,
                    pos,
                    rotZ,
                    furniture.SurfaceType
                );

                saveData.placedFurniture.Add(saveDataEntry);
            }
        }

        /// <summary>
        /// Syncs current room state to SaveManager active save data.
        /// </summary>
        public void SyncToSaveData()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSaveData != null)
            {
                SaveToSaveData(SaveManager.Instance.CurrentSaveData);
            }
        }

        private void ClearAllPlacedFurniture()
        {
            _placementGrid.ClearGrid();

            for (int i = _placedFurnitureList.Count - 1; i >= 0; i--)
            {
                if (_placedFurnitureList[i] != null)
                {
                    Destroy(_placedFurnitureList[i].gameObject);
                }
            }

            _placedFurnitureList.Clear();
            _selectedFurniture = null;
            _draggedFurniture = null;
        }

        #endregion

        #region Helpers

        private Vector3 GetMouseWorldPosition()
        {
            Vector3 mouseScreen = Input.mousePosition;
            if (Camera.main != null)
            {
                Vector3 worldPos = Camera.main.ScreenToWorldPoint(mouseScreen);
                worldPos.z = 0f;
                return worldPos;
            }
            return Vector3.zero;
        }

        private Vector2Int GetDefaultCandidateCell(DecorSurfaceType surfaceType)
        {
            RectInt bounds = (surfaceType == DecorSurfaceType.Wall) ? _placementGrid.WallBounds : _placementGrid.FloorBounds;
            return new Vector2Int(bounds.x + bounds.width / 2, bounds.y + bounds.height / 2);
        }

        #endregion
    }
}
