using UnityEngine;

/// <summary>
/// ควบคุมเสียงยิงปืนของ Player และ CompanionAI
/// แยก AudioClip ของ Pistol, Shotgun, AssaultRifle และสุ่ม Pitch 0.9 - 1.1 ทุกนัด
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class WeaponAudioController : MonoBehaviour
{
    [Header("Gun Audio Clips")]
    [SerializeField] private AudioClip pistolShootClip;
    [SerializeField] private AudioClip shotgunShootClip;
    [SerializeField] private AudioClip assaultRifleShootClip;
    [SerializeField] private AudioClip defaultReloadClip;

    [Header("Audio Polish Settings")]
    [SerializeField] private float minPitch = 0.9f;
    [SerializeField] private float maxPitch = 1.1f;
    [SerializeField, Range(0f, 1f)] private float shootVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float reloadVolume = 0.85f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            if (!audioSource.outputAudioMixerGroup && CombatSoundSet.Current)
                audioSource.outputAudioMixerGroup = CombatSoundSet.Current.sfxGroup;
        }
    }

    public void PlayShootSound(WeaponType weaponType)
    {
        if (audioSource == null) return;

        AudioClip clip = weaponType switch
        {
            WeaponType.Pistol => pistolShootClip,
            WeaponType.Shotgun => shotgunShootClip,
            WeaponType.AssaultRifle => assaultRifleShootClip,
            _ => pistolShootClip
        };

        if (!clip && CombatSoundSet.Current) clip = CombatSoundSet.Current.Shot(weaponType);
        if (clip == null) return;

        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(clip, shootVolume);
    }

    public void PlayReloadSound(WeaponType type, AudioClip weaponReloadClip = null)
    {
        if (audioSource == null) return;
        AudioClip clip = weaponReloadClip;
        if (!clip && CombatSoundSet.Current) clip = CombatSoundSet.Current.Reload(type);
        if (!clip) clip = defaultReloadClip;
        if (clip == null) return;

        audioSource.pitch = 1f;
        audioSource.PlayOneShot(clip, reloadVolume);
    }
}
