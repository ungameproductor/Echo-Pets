namespace EchoPets.Audio
{
    /// <summary>
    /// Mixer-style output buses used by AudioManager.
    /// </summary>
    public enum AudioBus
    {
        Master,
        Music,
        Sfx,
        Ui
    }

    /// <summary>
    /// Procedural one-shot and music cues for UI, care, and mini-games.
    /// </summary>
    public enum SoundId
    {
        UiClick,
        UiNavigate,
        UiSuccess,
        UiError,
        Reward,
        Purchase,
        CareFeed,
        CareClean,
        CareBath,
        CareSleep,
        CarePlay,
        CareCure,
        MinigameStart,
        MinigameHit,
        MinigameMiss,
        MinigameEnd,
        TestTone
    }

    /// <summary>
    /// Background music beds.
    /// </summary>
    public enum MusicCue
    {
        None,
        Menu,
        Home,
        Minigame
    }
}
