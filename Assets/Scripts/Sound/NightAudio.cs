using UnityEngine;
using UnityEngine.Audio;

public sealed class NightAudio : MonoBehaviour
{
    private AudioSource music, wind, impacts;
    private CombatSoundSet sounds;
    private bool campaignAudioActive;
    private int lastImpactFrame = -1;

    private void Awake()
    {
        sounds = CombatSoundSet.Current;
        if (!sounds) { enabled = false; return; }
        music = CreateSource(sounds.musicGroup, sounds.defenseMusic, sounds.musicVolume);
        wind = CreateSource(sounds.sfxGroup, sounds.nightWind, sounds.windVolume);
        impacts = CreateSource(sounds.sfxGroup, null, 0.65f);
    }

    private AudioSource CreateSource(AudioMixerGroup group, AudioClip clip, float volume)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = group;
        source.loop = clip != null;
        source.clip = clip;
        source.volume = volume;
        return source;
    }

    private void Update()
    {
        var state = GameManager.Instance.currentState;
        bool inCampaign = state == GameState.NightDefense || state == GameState.MorningShop;
        if (campaignAudioActive == inCampaign) return;
        campaignAudioActive = inCampaign;
        if (inCampaign)
        {
            if (music.clip) music.Play();
            if (wind.clip) wind.Play();
        }
        else
        {
            music.Stop();
            wind.Stop();
        }
    }

    // Keep UI clicks audible across immediate restart and menu scene changes.
    private static AudioSource menuSource;

    public static void PlayMenuClick()
    {
        var bank = CombatSoundSet.Current;
        if (!bank || !bank.menuClick) return;
        if (!menuSource)
        {
            menuSource = GameManager.Instance.gameObject.AddComponent<AudioSource>();
            menuSource.playOnAwake = false;
            menuSource.outputAudioMixerGroup = bank.sfxGroup;
        }
        menuSource.PlayOneShot(bank.menuClick);
    }

    public static void PlayEffect(AudioClip clip)
    {
        if (!clip || !WaveManager.Instance) return;
        var sound = WaveManager.Instance.Sound;
        if (sound && sound.impacts) sound.impacts.PlayOneShot(clip);
    }

    public void HitZombie()
    {
        if (!impacts || !sounds.zombieHit || lastImpactFrame == Time.frameCount) return;
        lastImpactFrame = Time.frameCount;
        impacts.PlayOneShot(sounds.zombieHit);
    }
}
