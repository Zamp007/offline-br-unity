using System;
using UnityEngine;

namespace OfflineBR
{
    public enum WeaponArchetype
    {
        AssaultRifle = 0,
        SMG = 1,
        Shotgun = 2,
        SniperRifle = 3,
        Pistol = 4
    }

    [Serializable]
    public class WeaponSpec
    {
        public string Name;
        public WeaponArchetype Archetype;
        public float Damage;
        public float HeadshotMultiplier;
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
        public static WeaponSpec Create(WeaponArchetype archetype)
        {
            switch (archetype)
            {
                case WeaponArchetype.AssaultRifle:
                    return new WeaponSpec
                    {
                        Name = "AR-47 Tático",
                        Archetype = WeaponArchetype.AssaultRifle,
                        Damage = 32f,
                        HeadshotMultiplier = 2.5f,
                        FireRateRpm = 560f,
                        MagazineSize = 30,
                        StartingReserveAmmo = 90,
                        ReloadTime = 1.9f,
                        Range = 140f,
                        HipSpreadDegrees = 2.6f,
                        AdsSpreadDegrees = 0.65f,
                        RecoilPitch = 1.15f,
                        RecoilYaw = 0.35f,
                        AdsFov = 42f,
                        IsAutomatic = true,
                        PelletsPerShot = 1,
                        SfxKey = "shot_ar"
                    };

                case WeaponArchetype.SMG:
                    return new WeaponSpec
                    {
                        Name = "SMG-9 Viper",
                        Archetype = WeaponArchetype.SMG,
                        Damage = 22f,
                        HeadshotMultiplier = 2.2f,
                        FireRateRpm = 820f,
                        MagazineSize = 36,
                        StartingReserveAmmo = 120,
                        ReloadTime = 1.55f,
                        Range = 85f,
                        HipSpreadDegrees = 3.2f,
                        AdsSpreadDegrees = 1.1f,
                        RecoilPitch = 0.78f,
                        RecoilYaw = 0.42f,
                        AdsFov = 48f,
                        IsAutomatic = true,
                        PelletsPerShot = 1,
                        SfxKey = "shot_smg"
                    };

                case WeaponArchetype.Shotgun:
                    return new WeaponSpec
                    {
                        Name = "SG-12 Impact",
                        Archetype = WeaponArchetype.Shotgun,
                        Damage = 18f,
                        HeadshotMultiplier = 2.0f,
                        FireRateRpm = 85f,
                        MagazineSize = 6,
                        StartingReserveAmmo = 24,
                        ReloadTime = 2.2f,
                        Range = 36f,
                        HipSpreadDegrees = 6.5f,
                        AdsSpreadDegrees = 4.2f,
                        RecoilPitch = 3.2f,
                        RecoilYaw = 0.7f,
                        AdsFov = 52f,
                        IsAutomatic = false,
                        PelletsPerShot = 7,
                        SfxKey = "shot_shotgun"
                    };

                case WeaponArchetype.SniperRifle:
                    return new WeaponSpec
                    {
                        Name = "SR-50 Falcon",
                        Archetype = WeaponArchetype.SniperRifle,
                        Damage = 115f,
                        HeadshotMultiplier = 2.8f,
                        FireRateRpm = 42f,
                        MagazineSize = 5,
                        StartingReserveAmmo = 20,
                        ReloadTime = 2.6f,
                        Range = 280f,
                        HipSpreadDegrees = 5.0f,
                        AdsSpreadDegrees = 0.08f,
                        RecoilPitch = 3.8f,
                        RecoilYaw = 0.3f,
                        AdsFov = 18f,
                        IsAutomatic = false,
                        PelletsPerShot = 1,
                        SfxKey = "shot_sniper"
                    };

                default:
                    return new WeaponSpec
                    {
                        Name = "P-18 Compact",
                        Archetype = WeaponArchetype.Pistol,
                        Damage = 24f,
                        HeadshotMultiplier = 2.3f,
                        FireRateRpm = 340f,
                        MagazineSize = 15,
                        StartingReserveAmmo = 60,
                        ReloadTime = 1.3f,
                        Range = 65f,
                        HipSpreadDegrees = 2.0f,
                        AdsSpreadDegrees = 0.7f,
                        RecoilPitch = 0.9f,
                        RecoilYaw = 0.25f,
                        AdsFov = 50f,
                        IsAutomatic = false,
                        PelletsPerShot = 1,
                        SfxKey = "shot_pistol"
                    };
            }
        }
    }
}
