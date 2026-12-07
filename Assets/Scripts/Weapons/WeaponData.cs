using System;
using UnityEngine;

namespace OfflineBR
{
    public enum WeaponArchetype
    {
        AKVortex = 0,     // Heavy AR (high dmg, strong drag-headshot)
        M4Pulse = 1,      // Balanced AR
        SCARNova = 2,     // Stable rapid AR
        MP40Blitz = 3,    // Ultra-fast close-range SMG
        UMPStrike = 4,    // Armor-piercing mid-close SMG
        M1887Twin = 5,    // Double-barrel shotgun (2 devastating shots!)
        AWMApex = 6,      // Heavy bolt-action Sniper (4x scope)
        DesertEagleX = 7  // Heavy sidearm (massive headshot!)
    }

    [Serializable]
    public class WeaponSpec
    {
        public string Name;
        public string Category;
        public WeaponArchetype Archetype;
        public float Damage;
        public float HeadshotMultiplier;
        public float ArmorPenetration;
        public float FireRateRpm;
        public int MagazineSize;
        public int StartingReserveAmmo;
        public float ReloadTime;
        public float Range;
        public float HipSpreadDegrees;
        public float AdsSpreadDegrees;
        public float RecoilPitch;
        public float RecoilYaw;
        public float AdsFov;
        public bool IsAutomatic;
        public int PelletsPerShot;
        public string SfxKey;

        public float FireInterval
        {
            get { return 60f / Mathf.Max(1f, FireRateRpm); }
        }
    }

    public class WeaponInstance
    {
        public WeaponSpec Spec;
        public int AmmoInMag;
        public int ReserveAmmo;

        public WeaponInstance(WeaponSpec spec)
        {
            Spec = spec;
            AmmoInMag = spec.MagazineSize;
            ReserveAmmo = spec.StartingReserveAmmo;
        }
    }

    public static class WeaponDatabase
    {
        public static readonly WeaponArchetype[] AllWeapons =
        {
            WeaponArchetype.AKVortex,
            WeaponArchetype.M4Pulse,
            WeaponArchetype.SCARNova,
            WeaponArchetype.MP40Blitz,
            WeaponArchetype.UMPStrike,
            WeaponArchetype.M1887Twin,
            WeaponArchetype.AWMApex,
            WeaponArchetype.DesertEagleX
        };

        public static WeaponSpec Create(WeaponArchetype archetype)
        {
            switch (archetype)
            {
                case WeaponArchetype.AKVortex:
                    return new WeaponSpec
                    {
                        Name = "AK-Vortex",
                        Category = "AR",
                        Archetype = archetype,
                        Damage = 38f,
                        HeadshotMultiplier = 2.8f,
                        ArmorPenetration = 0.25f,
                        FireRateRpm = 530f,
                        MagazineSize = 30,
                        StartingReserveAmmo = 120,
                        ReloadTime = 1.95f,
                        Range = 155f,
                        HipSpreadDegrees = 2.6f,
                        AdsSpreadDegrees = 0.60f,
                        RecoilPitch = 1.25f,
                        RecoilYaw = 0.35f,
                        AdsFov = 40f,
                        IsAutomatic = true,
                        PelletsPerShot = 1,
                        SfxKey = "shot_ar"
                    };

                case WeaponArchetype.M4Pulse:
                    return new WeaponSpec
                    {
                        Name = "M4-Pulse",
                        Category = "AR",
                        Archetype = archetype,
                        Damage = 31f,
                        HeadshotMultiplier = 2.6f,
                        ArmorPenetration = 0.20f,
                        FireRateRpm = 620f,
                        MagazineSize = 32,
                        StartingReserveAmmo = 128,
                        ReloadTime = 1.75f,
                        Range = 165f,
                        HipSpreadDegrees = 2.1f,
                        AdsSpreadDegrees = 0.42f,
                        RecoilPitch = 0.85f,
                        RecoilYaw = 0.22f,
                        AdsFov = 38f,
                        IsAutomatic = true,
                        PelletsPerShot = 1,
                        SfxKey = "shot_ar"
                    };

                case WeaponArchetype.SCARNova:
                    return new WeaponSpec
                    {
                        Name = "SCAR-Nova",
                        Category = "AR",
                        Archetype = archetype,
                        Damage = 33f,
                        HeadshotMultiplier = 2.6f,
                        ArmorPenetration = 0.22f,
                        FireRateRpm = 590f,
                        MagazineSize = 30,
                        StartingReserveAmmo = 120,
                        ReloadTime = 1.80f,
                        Range = 150f,
                        HipSpreadDegrees = 2.0f,
                        AdsSpreadDegrees = 0.48f,
                        RecoilPitch = 0.78f,
                        RecoilYaw = 0.20f,
                        AdsFov = 41f,
                        IsAutomatic = true,
                        PelletsPerShot = 1,
                        SfxKey = "shot_ar"
                    };

                case WeaponArchetype.MP40Blitz:
                    return new WeaponSpec
                    {
                        Name = "MP40-Blitz",
                        Category = "SMG",
                        Archetype = archetype,
                        Damage = 24f,
                        HeadshotMultiplier = 2.5f,
                        ArmorPenetration = 0.15f,
                        FireRateRpm = 940f,
                        MagazineSize = 28,
                        StartingReserveAmmo = 140,
                        ReloadTime = 1.50f,
                        Range = 68f,
                        HipSpreadDegrees = 2.9f,
                        AdsSpreadDegrees = 1.15f,
                        RecoilPitch = 0.72f,
                        RecoilYaw = 0.40f,
                        AdsFov = 48f,
                        IsAutomatic = true,
                        PelletsPerShot = 1,
                        SfxKey = "shot_smg"
                    };

                case WeaponArchetype.UMPStrike:
                    return new WeaponSpec
                    {
                        Name = "UMP-Strike",
                        Category = "SMG",
                        Archetype = archetype,
                        Damage = 26f,
                        HeadshotMultiplier = 2.5f,
                        ArmorPenetration = 0.45f,
                        FireRateRpm = 760f,
                        MagazineSize = 32,
                        StartingReserveAmmo = 128,
                        ReloadTime = 1.55f,
                        Range = 88f,
                        HipSpreadDegrees = 2.4f,
                        AdsSpreadDegrees = 0.85f,
                        RecoilPitch = 0.68f,
                        RecoilYaw = 0.28f,
                        AdsFov = 46f,
                        IsAutomatic = true,
                        PelletsPerShot = 1,
                        SfxKey = "shot_smg"
                    };

                case WeaponArchetype.M1887Twin:
                    return new WeaponSpec
                    {
                        Name = "M1887-Twin",
                        Category = "SG",
                        Archetype = archetype,
                        Damage = 24f,
                        HeadshotMultiplier = 2.3f,
                        ArmorPenetration = 0.35f,
                        FireRateRpm = 115f,
                        MagazineSize = 2,
                        StartingReserveAmmo = 24,
                        ReloadTime = 1.45f,
                        Range = 34f,
                        HipSpreadDegrees = 5.6f,
                        AdsSpreadDegrees = 3.8f,
                        RecoilPitch = 3.1f,
                        RecoilYaw = 0.55f,
                        AdsFov = 52f,
                        IsAutomatic = false,
                        PelletsPerShot = 8,
                        SfxKey = "shot_shotgun"
                    };

                case WeaponArchetype.AWMApex:
                    return new WeaponSpec
                    {
                        Name = "AWM-Apex",
                        Category = "SR",
                        Archetype = archetype,
                        Damage = 150f,
                        HeadshotMultiplier = 3.0f,
                        ArmorPenetration = 0.60f,
                        FireRateRpm = 46f,
                        MagazineSize = 5,
                        StartingReserveAmmo = 25,
                        ReloadTime = 2.50f,
                        Range = 300f,
                        HipSpreadDegrees = 4.6f,
                        AdsSpreadDegrees = 0.05f,
                        RecoilPitch = 3.5f,
                        RecoilYaw = 0.25f,
                        AdsFov = 17f,
                        IsAutomatic = false,
                        PelletsPerShot = 1,
                        SfxKey = "shot_sniper"
                    };

                default: // DesertEagleX
                    return new WeaponSpec
                    {
                        Name = "Desert-Eagle X",
                        Category = "HG",
                        Archetype = WeaponArchetype.DesertEagleX,
                        Damage = 65f,
                        HeadshotMultiplier = 3.0f,
                        ArmorPenetration = 0.35f,
                        FireRateRpm = 220f,
                        MagazineSize = 7,
                        StartingReserveAmmo = 49,
                        ReloadTime = 1.35f,
                        Range = 95f,
                        HipSpreadDegrees = 1.8f,
                        AdsSpreadDegrees = 0.45f,
                        RecoilPitch = 1.9f,
                        RecoilYaw = 0.30f,
                        AdsFov = 48f,
                        IsAutomatic = false,
                        PelletsPerShot = 1,
                        SfxKey = "shot_pistol"
                    };
            }
        }
    }
}
