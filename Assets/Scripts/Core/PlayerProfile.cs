using UnityEngine;

namespace OfflineBR
{
    public enum CharacterId
    {
        KaelMale = 0,
        LyraFemale = 1
    }

    public enum AimAssistMode
    {
        Padrao = 0,       // Magnetic chest lock + upward drag headshot ("Puxar Capa")!
        MiraPrecisa = 1,  // Hip-fire assist only; manual pinpoint aim in ADS/Scope
        ControleTotal = 2 // 100% manual aim
    }

    public enum MatchMode
    {
        BattleRoyale = 0, // 30 combatants, shrinking safe zone, airdrops
        TrainingIsland = 1 // Respawning practice bots, fast combat, all 8 weapons nearby
    }

    public class CharacterSpec
    {
        public CharacterId Id;
        public string Name;
        public string GenderLabel;
        public string RoleTitle;
        public string PassiveName;
        public string PassiveDescription;
        public Color PrimaryColor;
        public Color SecondaryColor;
        public Color AccentColor;
        public Color HairColor;
        public float SpeedMultiplier;
        public float ReloadMultiplier;
        public float HealMultiplier;
        public bool IsFemale;
    }

    public static class PlayerProfile
    {
        public static CharacterId SelectedCharacter = CharacterId.KaelMale;
        public static AimAssistMode AimMode = AimAssistMode.Padrao;
        public static MatchMode SelectedMatchMode = MatchMode.BattleRoyale;
        public static WeaponArchetype LobbyWeapon = WeaponArchetype.AKVortex;
        public static float Sensitivity = 2.3f;
        public static bool Loaded;

        public static void Load()
        {
            if (Loaded) return;
            Loaded = true;
            SelectedCharacter = (CharacterId)PlayerPrefs.GetInt("OBR_Char", 0);
            AimMode = (AimAssistMode)PlayerPrefs.GetInt("OBR_AimMode", 0);
            LobbyWeapon = (WeaponArchetype)PlayerPrefs.GetInt("OBR_Weapon", 0);
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("OBR_Sens", 2.3f), 0.6f, 5.5f);
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("OBR_Char", (int)SelectedCharacter);
            PlayerPrefs.SetInt("OBR_AimMode", (int)AimMode);
            PlayerPrefs.SetInt("OBR_Weapon", (int)LobbyWeapon);
            PlayerPrefs.SetFloat("OBR_Sens", Sensitivity);
            PlayerPrefs.Save();
        }

        public static CharacterSpec GetCharacter(CharacterId id)
        {
            if (id == CharacterId.LyraFemale)
            {
                return new CharacterSpec
                {
                    Id = CharacterId.LyraFemale,
                    Name = "LYRA",
                    GenderLabel = "Feminino",
                    RoleTitle = "Agente Recon Tática",
                    PassiveName = "Mãos Relâmpago",
                    PassiveDescription = "+20% velocidade de recarga e +25% cura mais rápida com Kit Médico.",
                    PrimaryColor = new Color(0.86f, 0.89f, 0.94f),   // Sleek white-silver tactical jacket
                    SecondaryColor = new Color(0.16f, 0.18f, 0.24f), // Dark stealth leggings
                    AccentColor = new Color(0.12f, 0.80f, 0.94f),    // Cyan tactical neon stripe
                    HairColor = new Color(0.24f, 0.11f, 0.18f),      // Dark burgundy ponytail
                    SpeedMultiplier = 1.03f,
                    ReloadMultiplier = 0.80f,
                    HealMultiplier = 0.75f,
                    IsFemale = true
                };
            }

            return new CharacterSpec
            {
                Id = CharacterId.KaelMale,
                Name = "KAEL",
                GenderLabel = "Masculino",
                RoleTitle = "Operador de Assalto",
                PassiveName = "Impulso Urbano",
                PassiveDescription = "+10% velocidade de corrida e +15 de blindagem inicial no colete.",
                PrimaryColor = new Color(0.18f, 0.20f, 0.24f),   // Tactical charcoal jacket
                SecondaryColor = new Color(0.26f, 0.28f, 0.30f), // Tactical cargo pants
                AccentColor = new Color(0.96f, 0.48f, 0.12f),    // Fiery amber scarf/trim
                HairColor = new Color(0.12f, 0.10f, 0.09f),      // Dark tactical hair
                SpeedMultiplier = 1.10f,
                ReloadMultiplier = 1.00f,
                HealMultiplier = 1.00f,
                IsFemale = false
            };
        }

        public static string GetAimModeLabel(AimAssistMode mode)
        {
            if (mode == AimAssistMode.Padrao) return "Padrão (Mira Gruda + Capa)";
            if (mode == AimAssistMode.MiraPrecisa) return "Mira Precisa";
            return "Controle Total";
        }
    }
}
