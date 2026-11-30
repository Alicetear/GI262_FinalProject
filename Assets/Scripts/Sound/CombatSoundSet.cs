using UnityEngine;
using UnityEngine.Audio;

public sealed class CombatSoundSet : ScriptableObject
{
    private static CombatSoundSet cached;
    public static CombatSoundSet Current => cached ? cached : (cached = Resources.Load<CombatSoundSet>("Combat Sounds"));

    [Header("Gunfire")]
    public AudioClip pistolShot;
    public AudioClip shotgunShot;
    public AudioClip rifleShot;

    [Header("Reload")]
    public AudioClip pistolReload;
    public AudioClip shotgunReload;
    public AudioClip rifleReload;

    [Header("Impact")]
    public AudioClip zombieHit;

    [Header("Night Defense Loops")]
    public AudioClip defenseMusic;
    public AudioClip nightWind;
    [Range(0, 1)] public float musicVolume = 0.45f;
    [Range(0, 1)] public float windVolume = 0.25f;

    [Header("Output")]
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;

    public AudioClip Shot(WeaponType type) => type switch
    {
        WeaponType.Pistol => pistolShot,
        WeaponType.Shotgun => shotgunShot,
        WeaponType.AssaultRifle => rifleShot,
        _ => null
    };

    public AudioClip Reload(WeaponType type) => type switch
    {
        WeaponType.Pistol => pistolReload,
        WeaponType.Shotgun => shotgunReload,
        WeaponType.AssaultRifle => rifleReload,
        _ => null
    };
}
