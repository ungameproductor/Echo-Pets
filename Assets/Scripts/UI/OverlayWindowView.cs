using UnityEngine;
using UnityEngine.UI;
using EchoPets.Settings;

namespace EchoPets.UI
{
    /// <summary>
    /// Runtime overlay shell (dim + card + title + close) used by Step 15 windows.
    /// </summary>
    public abstract class OverlayWindowView : WindowView
    {
        protected RectTransform ContentRoot { get; private set; }
        protected Text TitleLabel { get; private set; }
        protected Canvas WindowCanvas { get; private set; }

        public RectTransform CardRect => _cardImage != null ? _cardImage.rectTransform : transform as RectTransform;

        private Text _closeLabel;
        private Image _cardImage;
        private Image _headerImage;

        protected virtual string LocalizedTitle => Localization.WindowTitle(WindowId);

        protected void BuildShell(UIWindowId id, string title, Vector2 cardMin, Vector2 cardMax, bool showClose = true)
        {
            SetWindowId(id);

            WindowCanvas = gameObject.GetComponent<Canvas>();
            if (WindowCanvas == null)
            {
                if (GetComponent<RectTransform>() == null)
                {
                    gameObject.AddComponent<RectTransform>();
                }

                WindowCanvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<CanvasScaler>();
                gameObject.AddComponent<GraphicRaycaster>();
            }

            WindowCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            WindowCanvas.sortingOrder = 150;
            CanvasScaler scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            UITheme.Panel(transform, "Dim", Vector2.zero, Vector2.one, UITheme.Dim);
            _cardImage = UITheme.Panel(transform, "Card", cardMin, cardMax, UITheme.Card);

            _headerImage = UITheme.Panel(_cardImage.transform, "Header", new Vector2(0f, 0.9f), Vector2.one, UITheme.Header);
            TitleLabel = UITheme.Label(_headerImage.transform, "Title", title, 28, TextAnchor.MiddleLeft, new Vector2(0.03f, 0f), new Vector2(showClose ? 0.82f : 0.97f, 1f));

            if (showClose)
            {
                Button close = UITheme.ButtonAt(_headerImage.transform, "Close", Localization.Get("ui.close"), new Vector2(0.84f, 0.15f), new Vector2(0.98f, 0.85f), UITheme.ButtonAlt, 18);
                _closeLabel = close.GetComponentInChildren<Text>();
                close.onClick.AddListener(() =>
                {
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.CloseWindow(WindowId);
                    }
                    else
                    {
                        Close();
                    }
                });
            }

            Image content = UITheme.Panel(_cardImage.transform, "Content", Vector2.zero, new Vector2(1f, 0.9f), new Color(1f, 1f, 1f, 0.04f));
            ContentRoot = content.rectTransform;
            ApplyChrome();
        }

        protected void SetTitle(string title)
        {
            if (TitleLabel != null)
            {
                TitleLabel.text = title;
            }
        }

        public override void Open()
        {
            base.Open();
            if (WindowCanvas != null)
            {
                WindowCanvas.sortingOrder = 150 + (UIManager.Instance != null ? 1 : 0);
            }

            transform.SetAsLastSibling();
            ApplyChrome();
        }

        public override void Refresh()
        {
            ApplyChrome();
        }

        protected void ApplyChrome()
        {
            SetTitle(LocalizedTitle);
            if (_closeLabel != null)
            {
                _closeLabel.text = Localization.Get("ui.close");
            }

            if (TitleLabel != null)
            {
                TitleLabel.fontSize = Mathf.RoundToInt(28f * SettingsManager.TextScale);
                TitleLabel.color = SettingsManager.HighContrast ? Color.black : UITheme.Ink;
            }

            if (_cardImage != null)
            {
                _cardImage.color = SettingsManager.HighContrast ? Color.white : UITheme.Card;
            }

            if (_headerImage != null)
            {
                _headerImage.color = SettingsManager.HighContrast ? new Color(1f, 0.92f, 0.35f) : UITheme.Header;
            }
        }
    }
}
