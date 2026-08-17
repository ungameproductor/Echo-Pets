using System;
using UnityEngine;
using EchoPets.Inventory;

namespace EchoPets.Room
{
    public enum PlacementVisualState
    {
        Normal,
        Selected,
        Valid,
        Invalid
    }

    /// <summary>
    /// MonoBehaviour attached to placed furniture GameObjects in the room.
    /// Manages item binding, grid coordinate, rotation state, footprint size, surface type,
    /// drag input detection, and visual selection/validity highlights.
    /// </summary>
    public class FurnitureObject : MonoBehaviour
    {
        [Header("Identity & Item Data")]
        [SerializeField] private string _instanceID;
        [SerializeField] private ItemData _itemData;

        [Header("Grid & Footprint")]
        [SerializeField] private Vector2Int _gridPosition = Vector2Int.zero;
        [SerializeField] private Vector2Int _baseSizeCells = Vector2Int.one;
        [SerializeField] private int _rotationIndex = 0; // 0 = 0 deg, 1 = 90 deg, 2 = 180 deg, 3 = 270 deg
        [SerializeField] private DecorSurfaceType _surfaceType = DecorSurfaceType.Floor;

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _selectedColor = new Color(1f, 0.92f, 0.01f, 0.9f);
        [SerializeField] private Color _validPlacementColor = new Color(0.2f, 1f, 0.2f, 0.8f);
        [SerializeField] private Color _invalidPlacementColor = new Color(1f, 0.2f, 0.2f, 0.8f);

        private PlacementVisualState _currentVisualState = PlacementVisualState.Normal;

        #region Properties

        /// <summary> Unique runtime instance string ID. </summary>
        public string InstanceID => _instanceID;

        /// <summary> Associated ItemData definition asset. </summary>
        public ItemData ItemData => _itemData;

        /// <summary> Current 2D grid cell coordinate (bottom-left cell of footprint). </summary>
        public Vector2Int GridPosition => _gridPosition;

        /// <summary> Base footprint cell dimensions (unrotated). </summary>
        public Vector2Int BaseSizeCells => _baseSizeCells;

        /// <summary> Rotation index (0 = 0°, 1 = 90°, 2 = 180°, 3 = 270°). </summary>
        public int RotationIndex => _rotationIndex;

        /// <summary> Surface placement category (Floor vs Wall). </summary>
        public DecorSurfaceType SurfaceType => _surfaceType;

        /// <summary> SpriteRenderer used for visual display. </summary>
        public SpriteRenderer SpriteRenderer => _spriteRenderer;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (string.IsNullOrEmpty(_instanceID))
            {
                _instanceID = Guid.NewGuid().ToString();
            }

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        #endregion

        #region Initialization & Setup

        /// <summary>
        /// Initializes the furniture object with item data, instance ID, surface type, grid position, and rotation index.
        /// </summary>
        public void Initialize(ItemData itemData, string instanceID = null, DecorSurfaceType surfaceType = DecorSurfaceType.None, Vector2Int? baseSize = null)
        {
            _itemData = itemData;
            _instanceID = !string.IsNullOrEmpty(instanceID) ? instanceID : Guid.NewGuid().ToString();

            if (itemData != null)
            {
                _surfaceType = surfaceType != DecorSurfaceType.None ? surfaceType : itemData.SurfaceType;

                // Update sprite if present
                if (_spriteRenderer != null && itemData.Icon != null)
                {
                    _spriteRenderer.sprite = itemData.Icon;
                }
            }

            if (baseSize.HasValue)
            {
                _baseSizeCells = baseSize.Value;
            }
        }

        #endregion

        #region Footprint & Rotation

        /// <summary>
        /// Gets the current cell footprint size taking rotation into account (swaps x/y when rotated 90 or 270 degrees).
        /// </summary>
        public Vector2Int GetRotatedSizeCells()
        {
            if (_rotationIndex % 2 == 1) // 90° or 270°
            {
                return new Vector2Int(_baseSizeCells.y, _baseSizeCells.x);
            }
            return _baseSizeCells;
        }

        /// <summary>
        /// Sets grid position coordinate.
        /// </summary>
        public void SetGridPosition(Vector2Int pos)
        {
            _gridPosition = pos;
        }

        /// <summary>
        /// Sets rotation index and updates transform Z rotation angle.
        /// </summary>
        public void SetRotation(int rotationIndex)
        {
            _rotationIndex = (rotationIndex % 4 + 4) % 4;
            float eulerZ = _rotationIndex * 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, eulerZ);
        }

        /// <summary>
        /// Rotates furniture clockwise by 90 degrees.
        /// </summary>
        public void RotateClockwise()
        {
            SetRotation(_rotationIndex + 1);
        }

        #endregion

        #region Visual Feedback

        /// <summary>
        /// Updates visual highlight color tint depending on placement validity or selection mode.
        /// </summary>
        public void SetVisualState(PlacementVisualState state)
        {
            _currentVisualState = state;
            if (_spriteRenderer == null) return;

            switch (state)
            {
                case PlacementVisualState.Normal:
                    _spriteRenderer.color = _normalColor;
                    break;
                case PlacementVisualState.Selected:
                    _spriteRenderer.color = _selectedColor;
                    break;
                case PlacementVisualState.Valid:
                    _spriteRenderer.color = _validPlacementColor;
                    break;
                case PlacementVisualState.Invalid:
                    _spriteRenderer.color = _invalidPlacementColor;
                    break;
            }
        }

        #endregion

        #region Mouse Input Handlers (Decor Mode)

        private void OnMouseDown()
        {
            if (RoomManager.Instance != null && RoomManager.Instance.IsDecorMode)
            {
                RoomManager.Instance.OnFurnitureClicked(this);
            }
        }

        private void OnMouseDrag()
        {
            if (RoomManager.Instance != null && RoomManager.Instance.IsDecorMode)
            {
                RoomManager.Instance.OnFurnitureDragged(this);
            }
        }

        private void OnMouseUp()
        {
            if (RoomManager.Instance != null && RoomManager.Instance.IsDecorMode)
            {
                RoomManager.Instance.OnFurnitureMouseUp(this);
            }
        }

        #endregion
    }
}
