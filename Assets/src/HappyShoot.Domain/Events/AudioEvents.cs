namespace HappyShoot.Domain.Events
{
    public enum BgmTrackType
    {
        TitleMenu,
        Act1Battle,
        BossBattle,
        Act2Bastion,
        Act2Escape,
        SideScrollRush,
        Victory,
        GameOver,
        HubSanctuary,
        Act3Volcano,
        Act4Void
    }

    public enum SoundEffectType
    {
        SlashAttack,
        BowShoot,
        MagicExplosion,
        Fireball,
        BladeOrbit,
        MonsterHit,
        MonsterDeath,
        GemCollect,
        LevelUp,
        WeaponEvolve,
        BossSpawn,
        ChestOpen,
        PlayerHurt,
        GameOver,
        Victory,
        GroundStomp,
        ArrowHit,
        WindGlaiveHit,
        StellarRainHit,
        FireballHit,
        BurnTick,
        ShockTick,
        DashWhoosh,
        UiClick,
        TelegraphWarning,
        CritHit,
        BossRoar,
        SupernovaBlast,
        ShieldBlock,
        CarriageImpact,
        HeartbeatLowHp,
        FeverActivate,
        RelicPickup,
        RuleBreakerTrigger,
        JackpotFanfare,
        ReactionBlast,
        UiPopupOpen
    }

    public readonly struct PlaySoundEvent : IDomainEvent
    {
        public readonly SoundEffectType SoundType;
        public readonly float Volume;

        public PlaySoundEvent(SoundEffectType soundType, float volume = 1.0f)
        {
            SoundType = soundType;
            Volume = volume;
        }
    }

    public readonly struct PlayBgmEvent : IDomainEvent
    {
        public readonly string BgmTrackName;
        public readonly float Volume;
        public readonly BgmTrackType? TrackType;
        public readonly float FadeDuration;

        public PlayBgmEvent(string bgmTrackName, float volume = 0.5f)
        {
            BgmTrackName = bgmTrackName;
            Volume = volume;
            TrackType = null;
            FadeDuration = 0.8f;
        }

        public PlayBgmEvent(BgmTrackType trackType, float volume = 1.0f, float fadeDuration = 0.8f)
        {
            BgmTrackName = trackType.ToString();
            Volume = volume;
            TrackType = trackType;
            FadeDuration = fadeDuration;
        }
    }

    public readonly struct StopBgmEvent : IDomainEvent
    {
    }

    public readonly struct SetBgmTensionEvent : IDomainEvent
    {
        public readonly bool IsHighTension;
        public readonly float TensionLevel;

        public SetBgmTensionEvent(bool isHighTension, float tensionLevel = 1.0f)
        {
            IsHighTension = isHighTension;
            TensionLevel = tensionLevel;
        }
    }
}
