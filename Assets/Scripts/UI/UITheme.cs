using UnityEngine;
using UnityEngine.UI;

namespace EchoPets.UI
{
    /// <summary>
    /// Shared cozy-palette helpers for runtime uGUI windows.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color Ink = new Color(0.28f, 0.20f, 0.16f);
        public static readonly Color InkMuted = new Color(0.42f, 0.34f, 0.30f);
        public static readonly Color Cream = new Color(1f, 0.97f, 0.94f, 0.96f);
        public static readonly Color Card = new Color(1f, 0.95f, 0.90f, 0.98f);
        public static readonly Color Header = new Color(0.93f, 0.88f, 0.96f, 0.96f);
        public static readonly Color Button = new Color(0.98f, 0.86f, 0.74f, 1f);
        public static readonly Color ButtonAlt = new Color(0.85f, 0.78f, 0.94f, 1f);
        public static readonly Color ButtonDanger = new Color(0.90f, 0.55f, 0.50f, 1f);
        public static readonly Color ButtonGood = new Color(0.62f, 0.82f, 0.64f, 1f);
        public static readonly Color Dim = new Color(0.12f, 0.08f, 0.06f, 0.55f);
        public static readonly Color Track = new Color(0.90f, 0.86f, 0.82f, 1f);
        public static readonly Color Selected = new Color(0.72f, 0.84f, 0.78f, 1f);
        public static readonly Color White = Color.white;

        public static Font Font
        {
            get
            {
                Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font != null ? font : Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
        }

        public static Image Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Stretch(rt, anchorMin, anchorMax);
            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return image;
        }

        public static Text Label(Transform parent, string name, string content, int size, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax, Color? color = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), anchorMin, anchorMax);
            Text text = go.GetComponent<Text>();
            text.font = Font;
            text.fontSize = size;
            text.alignment = align;
            text.color = color ?? Ink;
            text.text = content;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button ButtonAt(Transform parent, string name, string caption, Vector2 anchorMin, Vector2 anchorMax, Color color, int fontSize = 20)
        {
            Image image = Panel(parent, name, anchorMin, anchorMax, color);
            Button button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = Color.Lerp(color, White, 0.18f);
            colors.pressedColor = Color.Lerp(color, Ink, 0.12f);
            button.colors = colors;
            Label(image.transform, "Label", caption, fontSize, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
            button.colors = EchoPets.Settings.SettingsManager.ApplyFocus(button.colors);
            button.onClick.AddListener(EchoPets.Audio.AudioManager.PlayUiClick);
            return button;
        }

        public static InputField Input(Transform parent, string name, string placeholder, Vector2 anchorMin, Vector2 anchorMax)
        {
            Image image = Panel(parent, name, anchorMin, anchorMax, White);
            InputField field = image.gameObject.AddComponent<InputField>();
            Text text = Label(image.transform, "Text", string.Empty, 22, TextAnchor.MiddleLeft, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f));
            text.supportRichText = false;
            text.raycastTarget = false;
            Text hint = Label(image.transform, "Placeholder", placeholder, 22, TextAnchor.MiddleLeft, new Vector2(0.03f, 0f), new Vector2(0.97f, 1f), InkMuted);
            hint.fontStyle = FontStyle.Italic;
            field.textComponent = text;
            field.placeholder = hint;
            field.characterLimit = 16;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        public static RectTransform ScrollContent(Transform parent, Vector2 anchorMin, Vector2 anchorMax, out ScrollRect scroll)
        {
            Image viewport = Panel(parent, "Scroll", anchorMin, anchorMax, new Color(1f, 1f, 1f, 0.08f));
            viewport.gameObject.AddComponent<RectMask2D>();

            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewport.transform, false);
            RectTransform content = contentGo.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            VerticalLayoutGroup layout = contentGo.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.spacing = 8f;
            layout.padding = new RectOffset(8, 8, 8, 8);

            ContentSizeFitter fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        public static LayoutElement Row(Transform parent, string name, float height, Color color)
        {
            Image image = Panel(parent, name, Vector2.zero, Vector2.one, color);
            LayoutElement layout = image.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
            layout.flexibleWidth = 1f;
            RectTransform rt = image.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            return layout;
        }

        public static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
            }
        }

        public static string JoinList(System.Collections.Generic.IList<string> values)
        {
            if (values == null || values.Count == 0) return "None";
            return string.Join(", ", values);
        }
    }
}
