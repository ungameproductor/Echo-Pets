using UnityEngine;

namespace EchoPets.UI
{
    /// <summary>
    /// Base class for overlay windows. Step 15 screens inherit this and register with UIManager.
    /// </summary>
    public abstract class WindowView : MonoBehaviour
    {
        [SerializeField] private UIWindowId _windowId = UIWindowId.None;

        public UIWindowId WindowId => _windowId;

        protected void SetWindowId(UIWindowId id) => _windowId = id;

        public virtual void Open()
        {
            gameObject.SetActive(true);
        }

        public virtual void Close()
        {
            gameObject.SetActive(false);
        }

        public virtual void Refresh() { }
    }
}
