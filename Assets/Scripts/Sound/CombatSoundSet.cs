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

    [Header("GameOver")]
    public AudioClip gameOverSting;

    [Header("Zombies")]
    [UnityEngine.Serialization.FormerlySerializedAs("walkerAttack")]
    public AudioClip walkerZombie;
    [UnityEngine.Serialization.FormerlySerializedAs("runnerSprint")]
    public AudioClip runnerZombie;
    [UnityEngine.Serialization.FormerlySerializedAs("fatZombieSlam")]
    public AudioClip fatZombie;
    public AudioClip spitterWindup;
    public AudioClip spitterLaunch;
    public AudioClip acidImpact;
    public AudioClip zombieDeath;
    [Tooltip("Optional heavier death sound for the Fat Zombie.")]
    public AudioClip fatZombieDeath;

    [Header("Barricade and Shop")]
    public AudioClip barricadeHit;
    public AudioClip barricadeCritical;
    public AudioClip barricadeCollapse;
    public AudioClip weaponUnlock;
    public AudioClip scrapRepair;
    public AudioClip shopNavigation;
    public AudioClip weaponUpgrade;
    public AudioClip weaponEquip;
    public AudioClip recruitCompanion;
    public AudioClip barricadeUpgrade;

    [Header("Menu UI")]
    public AudioClip menuClick;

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
