using UnityEngine;
using System;
using System.Collections.Generic;

public enum SoundType
{
    // Player
    PlayerAttack,
    PlayerHit,
    PlayerDeath,
    PlayerRespawn,

    // Monsters
    MonsterAttack,
    MonsterHit,
    MonsterDeath,
    MonsterSummon,
    MonsterRecall,

    // Skills
    SkillActivation,
    ProjectileLaunch,
    ProjectileImpact,
    AreaAttack,
    Healing,
    Shield,
    Buff,
    Debuff,

    // Evolution
    EvolutionStart,
    EvolutionLoop,
    EvolutionAura,
    EvolutionSuccess,
    EvolutionFailure,

    // Items
    CardDrop,
    CardPickup,
    ItemPickup,
    PotionUse,

    // Reconstruction
    ReconstructionStart,
    ReconstructionComplete,

    // General
    LevelUp,
    Footstep,
    UIButton,
    UIError,
    PanelOpen,
    PanelClose,
    WoodStep, WaterStep, Objective, QuestFinished, Door, Dialogue
}

[Serializable]
public class SoundEntry
{
    public SoundType soundType;

    public AudioClip[] clips;

    [Range(0f, 1f)]
    public float volume = 1f;

    [Range(0.5f, 2f)]
    public float minPitch = 0.95f;

    [Range(0.5f, 2f)]
    public float maxPitch = 1.05f;
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance
    {
        get;
        private set;
    }

    [Header("Background Music")]
    [SerializeField] private AudioClip backgroundMusic;

    [SerializeField] private bool playMusicOnStart = true;

    [Header("Sound Library")]
    [SerializeField] private SoundEntry[] sounds;

    [Header("Volume Settings")]
    [SerializeField, Range(0f, 1f)]
    private float musicVolume = 0.4f;

    [SerializeField, Range(0f, 1f)]
    private float sfxVolume = 0.8f;

    [Header("Performance")]
    [SerializeField, Min(1)]
    private int maxSoundSources = 20;

    [Header("Positional Audio")]
    [SerializeField, Min(0.1f)]
    private float minSoundDistance = 2f;

    [SerializeField, Min(1f)]
    private float maxSoundDistance = 15f;

    private AudioSource musicSource;

    private readonly Dictionary<SoundType, SoundEntry>
        soundLibrary = new();

    private readonly List<AudioSource>
        soundPool = new();

    private readonly Dictionary<AudioSource, float>
        sourceVolumes = new();

    private const string MusicVolumeKey = "MusicVolume";
    private const string SFXVolumeKey = "SFXVolume";

    public float MusicVolume => musicVolume;
    public float SFXVolume => sfxVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        LoadVolumeSettings();
        InitializeSoundLibrary();
        AddWorldSounds();
        InitializeMusicSource();
        InitializeSoundPool();
    }

    private void Start()
    {
        if (playMusicOnStart && backgroundMusic != null)
        {
            PlayMusic(backgroundMusic);
        }
    }

    private void InitializeSoundLibrary()
    {
        soundLibrary.Clear();

        if (sounds == null)
            return;

        foreach (SoundEntry sound in sounds)
        {
            if (sound == null)
                continue;

            if (soundLibrary.ContainsKey(sound.soundType))
            {
                Debug.LogWarning(
                    "Duplicate sound type: " +
                    sound.soundType
                );

                continue;
            }

            soundLibrary.Add(
                sound.soundType,
                sound
            );
        }
    }

    // Preserve Inspector assignments and fill only missing sounds.
    private readonly Dictionary<SoundType,float> lastCue = new();
    private void AddWorldSounds()
    {
        var bank=Resources.Load<Era.Hud.TamerMenuArt>("TamerMenuArt");
        if(!bank) return;
        void Add(SoundType key,float volume,params AudioClip[] clips)
        {
            if(soundLibrary.TryGetValue(key,out var old) && old.clips!=null &&
               Array.Exists(old.clips,c=>c!=null)) return;
            soundLibrary[key]=new SoundEntry { soundType=key, clips=clips, volume=volume,
                minPitch=.91f, maxPitch=1.09f };
        }
        Add(SoundType.Footstep,.17f,bank.stepA,bank.stepB);
        Add(SoundType.WoodStep,.18f,bank.timberA,bank.timberB);
        Add(SoundType.WaterStep,.19f,bank.drop,bank.splash);
        Add(SoundType.Door,.28f,bank.timberB);
        Add(SoundType.Dialogue,.13f,bank.clack);
        Add(SoundType.Objective,.24f,bank.drop);
        Add(SoundType.QuestFinished,.48f,bank.magic);
        Add(SoundType.PlayerAttack,.3f,bank.clack);
        Add(SoundType.PlayerHit,.35f,bank.stepB);
        Add(SoundType.PlayerDeath,.43f,bank.impact);
        Add(SoundType.PlayerRespawn,.34f,bank.magic);
        Add(SoundType.MonsterHit,.24f,bank.timberA,bank.timberB);
        Add(SoundType.MonsterDeath,.32f,bank.impact);
        Add(SoundType.MonsterSummon,.28f,bank.magic);
        Add(SoundType.MonsterRecall,.28f,bank.drop);
        Add(SoundType.AreaAttack,.27f,bank.impact);
        Add(SoundType.SkillActivation,.21f,bank.splash);
        Add(SoundType.Healing,.23f,bank.magic);
        Add(SoundType.CardPickup,.3f,bank.drop);
        Add(SoundType.ItemPickup,.24f,bank.clack);
        Add(SoundType.ReconstructionStart,.3f,bank.splash);
        Add(SoundType.ReconstructionComplete,.39f,bank.magic);
        Add(SoundType.LevelUp,.45f,bank.magic);
        Add(SoundType.EvolutionStart,.3f,bank.impact);
        Add(SoundType.EvolutionAura,.14f,bank.drop);
        Add(SoundType.EvolutionSuccess,.42f,bank.magic);
        Add(SoundType.EvolutionFailure,.35f,bank.impact);
        Add(SoundType.UIButton,.22f,bank.clack);
        Add(SoundType.PanelOpen,.17f,bank.drop);
        Add(SoundType.PanelClose,.14f,bank.clack);
    }

    private void InitializeMusicSource()
    {
        musicSource =
            gameObject.AddComponent<AudioSource>();

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;
        musicSource.priority = 0;
    }

    private void InitializeSoundPool()
    {
        for (int i = 0; i < maxSoundSources; i++)
        {
            GameObject sourceObject =
                new GameObject("SoundSource_" + i);

            sourceObject.transform.SetParent(
                transform
            );

            AudioSource source =
                sourceObject.AddComponent<AudioSource>();

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;

            source.minDistance = minSoundDistance;

            source.maxDistance = Mathf.Max(
                minSoundDistance,
                maxSoundDistance
            );

            source.rolloffMode =
                AudioRolloffMode.Linear;

            soundPool.Add(source);
        }
    }

    private AudioSource GetAvailableSource()
    {
        foreach (AudioSource source in soundPool)
        {
            if (!source.isPlaying && !source.loop)
            {
                return source;
            }
        }

        return null;
    }

    private AudioClip GetRandomClip(SoundEntry sound)
    {
        if (sound.clips == null ||
            sound.clips.Length == 0)
        {
            return null;
        }

        int startIndex = UnityEngine.Random.Range(
            0,
            sound.clips.Length
        );

        for (int i = 0; i < sound.clips.Length; i++)
        {
            int index =
                (startIndex + i) % sound.clips.Length;

            if (sound.clips[index] != null)
                return sound.clips[index];
        }

        return null;
    }

    // Play normal non-positional sound.
    public void PlaySound(SoundType soundType)
    {
        PlayInternal(
            soundType,
            Vector3.zero,
            false,
            false
        );
    }

    // Play sound at a world position.
    public void PlaySoundAtPosition(
        SoundType soundType,
        Vector3 position)
    {
        PlayInternal(
            soundType,
            position,
            true,
            false
        );
    }

    // Start a continuous looping sound.
    public AudioSource PlayLoop(
        SoundType soundType,
        Vector3 position)
    {
        return PlayInternal(
            soundType,
            position,
            true,
            true
        );
    }

    private AudioSource PlayInternal(
        SoundType soundType,
        Vector3 position,
        bool positional,
        bool loop)
    {
        if (!soundLibrary.TryGetValue(
            soundType,
            out SoundEntry sound))
        {
            return null;
        }

        if(!loop && (soundType==SoundType.MonsterHit || soundType==SoundType.SkillActivation ||
            soundType==SoundType.AreaAttack || soundType==SoundType.ItemPickup || soundType==SoundType.Healing))
        {
            if(lastCue.TryGetValue(soundType,out float last) && Time.unscaledTime-last<.12f) return null;
            lastCue[soundType]=Time.unscaledTime;
        }
        AudioClip clip = GetRandomClip(sound);

        if (clip == null)
            return null;

        AudioSource source = GetAvailableSource();

        if (source == null)
            return null;

        source.Stop();

        source.transform.position = position;

        source.clip = clip;
        source.loop = loop;

        source.spatialBlend =
            positional ? 1f : 0f;

        source.volume =
            sound.volume * sfxVolume;

        sourceVolumes[source] = sound.volume;

        float minPitch = Mathf.Min(
            sound.minPitch,
            sound.maxPitch
        );

        float maxPitch = Mathf.Max(
            sound.minPitch,
            sound.maxPitch
        );

        source.pitch = loop
            ? 1f
            : UnityEngine.Random.Range(
                minPitch,
                maxPitch
            );

        source.Play();

        return source;
    }

    public void StopLoop(AudioSource source)
    {
        if (source == null ||
            !soundPool.Contains(source))
        {
            return;
        }

        source.Stop();
        source.loop = false;
        source.clip = null;

        sourceVolumes.Remove(source);
    }

    public void StopAllSounds()
    {
        foreach (AudioSource source in soundPool)
        {
            source.Stop();
            source.loop = false;
            source.clip = null;
        }

        sourceVolumes.Clear();
    }

    // Background music.
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null)
            return;

        if (musicSource.clip == clip &&
            musicSource.isPlaying)
        {
            return;
        }

        musicSource.Stop();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    public void StopMusic()
    {
        musicSource.Stop();
    }

    // Volume controls.
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);

        musicSource.volume = musicVolume;

        PlayerPrefs.SetFloat(
            MusicVolumeKey,
            musicVolume
        );
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);

        foreach (AudioSource source in soundPool)
        {
            if (sourceVolumes.TryGetValue(
                source,
                out float originalVolume))
            {
                source.volume =
                    originalVolume * sfxVolume;
            }
        }

        PlayerPrefs.SetFloat(
            SFXVolumeKey,
            sfxVolume
        );
    }

    private void LoadVolumeSettings()
    {
        musicVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                MusicVolumeKey,
                musicVolume
            )
        );

        sfxVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(
                SFXVolumeKey,
                sfxVolume
            )
        );
    }

    public void SaveVolumeSettings()
    {
        PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
            SaveVolumeSettings();
    }

    private void OnApplicationQuit()
    {
        SaveVolumeSettings();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}