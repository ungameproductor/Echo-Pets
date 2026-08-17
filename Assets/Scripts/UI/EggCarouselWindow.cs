using System;
using UnityEngine;
using UnityEngine.UI;
using EchoPets.Core;
using EchoPets.Pet;
using EchoPets.Settings;

namespace EchoPets.UI
{
    /// <summary>
    /// Five-theme egg carousel, hatch reveal, and pet naming.
    /// </summary>
    public class EggCarouselWindow : OverlayWindowView
    {
        public static bool HatchAsSuccessor;

        private enum Phase
        {
            Select,
            Reveal
        }

        protected override string LocalizedTitle =>
            _phase == Phase.Select ? Localization.Get("window.EggCarousel") : Localization.Get("window.EggReveal");

        private Phase _phase = Phase.Select;
        private EggTheme _selectedTheme = EggTheme.Fire;
        private PetDNA _hatchedDna;
        private GameObject _selectRoot;
        private GameObject _revealRoot;
        private Text _promiseText;
        private Text _revealText;
        private InputField _nameField;
        private readonly Button[] _themeButtons = new Button[5];

        private void Awake()
        {
            BuildShell(UIWindowId.EggCarousel, "Choose an Egg", new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
            BuildSelectPhase();
            BuildRevealPhase();
        }

        public override void Open()
        {
            _phase = Phase.Select;
            _hatchedDna = null;
            base.Open();
        }

        public override void Refresh()
        {
            base.Refresh();
            if (_selectRoot != null) _selectRoot.SetActive(_phase == Phase.Select);
            if (_revealRoot != null) _revealRoot.SetActive(_phase == Phase.Reveal);
            HighlightThemes();
            UpdatePromise();

            if (_phase == Phase.Reveal && _revealText != null && _hatchedDna != null)
            {
                _revealText.text = FormatDna(_hatchedDna);
            }
        }

        private void BuildSelectPhase()
        {
            _selectRoot = UITheme.Panel(ContentRoot, "Select", Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0f)).gameObject;

            EggTheme[] themes = (EggTheme[])Enum.GetValues(typeof(EggTheme));
            for (int i = 0; i < themes.Length; i++)
            {
                EggTheme theme = themes[i];
                EggData data = EggData.GetDefaultEggData(theme);
                float xMin = 0.03f + i * 0.19f;
                float xMax = xMin + 0.17f;
                Button button = UITheme.ButtonAt(_selectRoot.transform, theme.ToString(), data.ThemeName, new Vector2(xMin, 0.42f), new Vector2(xMax, 0.86f), data.PrimaryThemeColor, 18);
                int captured = i;
                EggTheme capturedTheme = theme;
                button.onClick.AddListener(() =>
                {
                    _selectedTheme = capturedTheme;
                    HighlightThemes();
                    UpdatePromise();
                });
                _themeButtons[captured] = button;
            }

            _promiseText = UITheme.Label(_selectRoot.transform, "Promise", string.Empty, 20, TextAnchor.UpperCenter, new Vector2(0.08f, 0.16f), new Vector2(0.92f, 0.40f), UITheme.InkMuted);

            Button hatch = UITheme.ButtonAt(_selectRoot.transform, "Hatch", "Hatch Egg", new Vector2(0.32f, 0.04f), new Vector2(0.68f, 0.14f), UITheme.ButtonGood, 22);
            hatch.onClick.AddListener(HatchSelected);
        }

        private void BuildRevealPhase()
        {
            _revealRoot = UITheme.Panel(ContentRoot, "Reveal", Vector2.zero, Vector2.one, new Color(1f, 1f, 1f, 0f)).gameObject;
            _revealText = UITheme.Label(_revealRoot.transform, "Dna", string.Empty, 20, TextAnchor.UpperLeft, new Vector2(0.06f, 0.38f), new Vector2(0.94f, 0.94f));
            _nameField = UITheme.Input(_revealRoot.transform, "Name", "Name your pet", new Vector2(0.22f, 0.20f), new Vector2(0.78f, 0.34f));
            Button welcome = UITheme.ButtonAt(_revealRoot.transform, "Welcome", "Welcome home", new Vector2(0.28f, 0.04f), new Vector2(0.72f, 0.16f), UITheme.ButtonGood, 22);
            welcome.onClick.AddListener(ConfirmHatch);
            _revealRoot.SetActive(false);
        }

        private void HatchSelected()
        {
            _hatchedDna = PetDNAGenerator.GenerateDNA(_selectedTheme);
            _phase = Phase.Reveal;
            if (_nameField != null)
            {
                _nameField.text = "Echo";
            }

            Refresh();
        }

        private void ConfirmHatch()
        {
            string petName = _nameField != null ? _nameField.text : "Echo";
            if (string.IsNullOrWhiteSpace(petName))
            {
                petName = "Echo";
            }

            if (HatchAsSuccessor)
            {
                GameManager.Instance?.HatchSuccessor(petName.Trim(), _hatchedDna);
            }
            else
            {
                GameManager.Instance?.StartNewGame(petName.Trim(), _hatchedDna);
            }

            HatchAsSuccessor = false;
        }

        private void HighlightThemes()
        {
            EggTheme[] themes = (EggTheme[])Enum.GetValues(typeof(EggTheme));
            for (int i = 0; i < _themeButtons.Length && i < themes.Length; i++)
            {
                if (_themeButtons[i] == null) continue;
                Image image = _themeButtons[i].GetComponent<Image>();
                EggData data = EggData.GetDefaultEggData(themes[i]);
                image.color = themes[i] == _selectedTheme
                    ? Color.Lerp(data.PrimaryThemeColor, Color.white, 0.25f)
                    : data.PrimaryThemeColor;
            }
        }

        private void UpdatePromise()
        {
            if (_promiseText == null) return;
            EggData data = EggData.GetDefaultEggData(_selectedTheme);
            _promiseText.text = data != null ? data.PromiseDescription : string.Empty;
        }

        private static string FormatDna(PetDNA dna)
        {
            if (dna == null) return "Something went wrong.";
            return $"{dna.Species}  ·  {dna.Rarity}\n" +
                   $"Shape: {dna.BodyShape}\n" +
                   $"Traits: {UITheme.JoinList(dna.SpecialTraits)}\n" +
                   $"Mutations: {UITheme.JoinList(dna.Mutations)}\n" +
                   $"Personality: {UITheme.JoinList(dna.PersonalityTraits)}";
        }
    }
}
