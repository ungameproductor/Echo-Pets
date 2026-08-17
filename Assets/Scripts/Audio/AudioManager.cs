using System;
using UnityEngine;
using UnityEngine.Audio;
using EchoPets.Core;
using EchoPets.Events;
using EchoPets.Minigames;
using EchoPets.Pet;
using EchoPets.Settings;
using EchoPets.Shop;

namespace EchoPets.Audio
{
    /// <summary>
    /// Routes Master / Music / SFX / UI through an AudioMixer when present,
    /// otherwise scales dedicated AudioSources. Plays care, UI, and mini-game cues.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager _instance;

        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<AudioManager>();
                }

                return _instance;
            }
            private set => _instance = value;
        }

        public const string MasterParam = "MasterVol";
        public const string MusicParam = "MusicVol";
        public const string SfxParam = "SfxVol";
        public const string UiParam = "UiVol";

        [SerializeField] private AudioMixer _mixer;
        [SerializeField] private AudioMixerGroup _masterGroup;
        [SerializeField] private AudioMixerGroup _musicGroup;
        [SerializeField] private AudioMixerGroup _sfxGroup;
        [SerializeField] private AudioMixerGroup _uiGroup;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private AudioSource _uiSource;
        private MusicCue _currentCue = MusicCue.None;

        #region Unity Lifecycle

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            ResolveMixer();
            BuildSources();
        }

        private void OnEnable()
        {
            GameManager.OnGameStateChanged += HandleGameStateChanged;
            MinigameManager.OnMinigameStarted += HandleMinigameStarted;
            MinigameManager.OnMinigameCompleted += HandleMinigameFinished;
            MinigameManager.OnMinigameAbandoned += HandleMinigameFinished;
            MinigameManager.OnMinigameBlocked += HandleBlocked;
            CareActionHandler.OnCareActionExecuted += HandleCareExecuted;
            CareActionHandler.OnCareActionFailed += HandleCareFailed;
            ShopManager.OnPurchaseSuccess += HandlePurchase;
            AchievementManager.OnAchievementUnlocked += HandleAchievement;
            DailyRewardManager.OnRewardClaimed += HandleDailyReward;
            SettingsManager.OnAudioChanged += ApplySettings;
        }

        private void OnDisable()
        {
            GameManager.OnGameStateChanged -= HandleGameStateChanged;
            MinigameManager.OnMinigameStarted -= HandleMinigameStarted;
            MinigameManager.OnMinigameCompleted -= HandleMinigameFinished;
            MinigameManager.OnMinigameAbandoned -= HandleMinigameFinished;
            MinigameManager.OnMinigameBlocked -= HandleBlocked;
            CareActionHandler.OnCareActionExecuted -= HandleCareExecuted;
            CareActionHandler.OnCareActionFailed -= HandleCareFailed;
            ShopManager.OnPurchaseSuccess -= HandlePurchase;
            AchievementManager.OnAchievementUnlocked -= HandleAchievement;
            DailyRewardManager.OnRewardClaimed -= HandleDailyReward;
            SettingsManager.OnAudioChanged -= ApplySettings;
        }

        private void Start()
        {
            ApplySettings();
            PlayMusic(MusicCue.Menu);
        }

        #endregion

        #region Public API

        public static void PlayUiClick()
        {
            if (Instance != null)
            {
                Instance.Play(SoundId.UiClick);
            }
        }

        public void Play(SoundId id)
        {
            AudioClip clip = ProceduralAudioLibrary.GetSfx(id);
            if (clip == null) return;

            bool ui = id == SoundId.UiClick || id == SoundId.UiNavigate || id == SoundId.UiSuccess ||
                      id == SoundId.UiError || id == SoundId.TestTone;
            AudioSource source = ui ? _uiSource : _sfxSource;
            if (source != null)
            {
                source.PlayOneShot(clip);
            }
        }

        public void PlayCare(CareActionType action)
        {
            switch (action)
            {
                case CareActionType.Feed:
                    Play(SoundId.CareFeed);
                    break;
                case CareActionType.Clean:
                    Play(SoundId.CareClean);
                    break;
                case CareActionType.Bath:
                    Play(SoundId.CareBath);
                    break;
                case CareActionType.Sleep:
                case CareActionType.Wake:
                    Play(SoundId.CareSleep);
                    break;
                case CareActionType.Play:
                    Play(SoundId.CarePlay);
                    break;
                case CareActionType.Cure:
                    Play(SoundId.CareCure);
                    break;
                default:
                    Play(SoundId.UiClick);
                    break;
            }
        }

        public void PlayMusic(MusicCue cue)
        {
            if (_musicSource == null || cue == _currentCue) return;
            _currentCue = cue;
            if (cue == MusicCue.None)
            {
                _musicSource.Stop();
                return;
            }

            _musicSource.clip = ProceduralAudioLibrary.GetMusic(cue);
            _musicSource.loop = true;
            _musicSource.Play();
        }

        public void ApplySettings()
        {
            SettingsSaveData settings = SettingsManager.Current;
            bool muted = settings != null && settings.isMuted;
            float master = settings != null ? Mathf.Clamp01(settings.masterVolume) : 1f;
            float music = settings != null ? Mathf.Clamp01(settings.musicVolume) : 0.8f;
            float sfx = settings != null ? Mathf.Clamp01(settings.sfxVolume) : 0.8f;
            float ui = settings != null ? Mathf.Clamp01(settings.uiVolume) : 0.8f;

            if (muted)
            {
                master = 0f;
            }

            bool routed = PushMixer(MasterParam, master) |
                          PushMixer(MusicParam, music) |
                          PushMixer(SfxParam, sfx) |
                          PushMixer(UiParam, ui);

            if (routed)
            {
                if (_musicSource != null) _musicSource.volume = 1f;
                if (_sfxSource != null) _sfxSource.volume = 1f;
                if (_uiSource != null) _uiSource.volume = 1f;
            }
            else
            {
                if (_musicSource != null) _musicSource.volume = master * music;
                if (_sfxSource != null) _sfxSource.volume = master * sfx;
                if (_uiSource != null) _uiSource.volume = master * ui;
            }
        }

        #endregion

        #region Event Handlers

        private void HandleGameStateChanged(GameState previous, GameState next)
        {
            if (MinigameManager.Instance != null && MinigameManager.Instance.IsPlaying)
            {
                return;
            }

            switch (next)
            {
                case GameState.Playing:
                    PlayMusic(MusicCue.Home);
                    break;
                case GameState.MainMenu:
                    PlayMusic(MusicCue.Menu);
                    break;
                case GameState.GameOver:
                    PlayMusic(MusicCue.Menu);
                    break;
            }
        }

        private void HandleMinigameStarted(MinigameType type, int difficulty)
        {
            Play(SoundId.MinigameStart);
            PlayMusic(MusicCue.Minigame);
        }

        private void HandleMinigameFinished(MinigameResult result)
        {
            Play(result != null && result.abandoned ? SoundId.MinigameMiss : SoundId.MinigameEnd);
            PlayMusic(MusicCue.Home);
        }

        private void HandleBlocked(string reason)
        {
            Play(SoundId.UiError);
        }

        private void HandleCareExecuted(CareActionType action, CareActionResult result)
        {
            if (result.Success)
            {
                PlayCare(action);
                SettingsManager.TryVibrate();
            }
            else
            {
                Play(SoundId.UiError);
            }
        }

        private void HandleCareFailed(CareActionType action, string reason)
        {
            Play(SoundId.UiError);
        }

        private void HandlePurchase(ShopItem item)
        {
            Play(SoundId.Purchase);
        }

        private void HandleAchievement(AchievementDefinition definition)
        {
            Play(SoundId.Reward);
        }

        private void HandleDailyReward(DailyRewardData reward, int day)
        {
            Play(SoundId.Reward);
        }

        #endregion

        #region Setup

        private void ResolveMixer()
        {
            if (_mixer == null)
            {
                _mixer = Resources.Load<AudioMixer>("Audio/EchoPetsMixer");
            }

            if (_mixer == null) return;

            if (_masterGroup == null)
            {
                AudioMixerGroup[] groups = _mixer.FindMatchingGroups("Master");
                if (groups != null && groups.Length > 0) _masterGroup = groups[0];
            }

            if (_musicGroup == null)
            {
                AudioMixerGroup[] groups = _mixer.FindMatchingGroups("Music");
                if (groups != null && groups.Length > 0) _musicGroup = groups[0];
            }

            if (_sfxGroup == null)
            {
                AudioMixerGroup[] groups = _mixer.FindMatchingGroups("SFX");
                if (groups != null && groups.Length > 0) _sfxGroup = groups[0];
            }

            if (_uiGroup == null)
            {
                AudioMixerGroup[] groups = _mixer.FindMatchingGroups("UI");
                if (groups != null && groups.Length > 0) _uiGroup = groups[0];
            }
        }

        private void BuildSources()
        {
            _musicSource = CreateSource("MusicSource", _musicGroup ?? _masterGroup);
            _sfxSource = CreateSource("SfxSource", _sfxGroup ?? _masterGroup);
            _uiSource = CreateSource("UiSource", _uiGroup ?? _masterGroup);
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;
        }

        private AudioSource CreateSource(string name, AudioMixerGroup group)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            if (group != null)
            {
                source.outputAudioMixerGroup = group;
            }

            return source;
        }

        private bool PushMixer(string parameter, float linear)
        {
            if (_mixer == null) return false;
            return _mixer.SetFloat(parameter, LinearToDecibels(linear));
        }

        private static float LinearToDecibels(float linear)
        {
            if (linear <= 0.0001f) return -80f;
            return Mathf.Log10(linear) * 20f;
        }

        #endregion
    }
}
