using System;

namespace BanditCallTheGang
{
    /// <summary>
    /// Current settings. Values come from MCM (Esc -> Options -> Mod Options) when MCM is installed,
    /// otherwise the defaults below are used. MCM is a soft dependency: this main DLL has no reference
    /// to MCM at all, so it can never fail to load without it. The MCM page lives in
    /// BanditCallTheGang.MCM.dll, which is loaded only when MCM is enabled (see SubModule).
    /// All defaults keep the classic behaviour of v1.3.0.
    /// </summary>
    public static class ModConfig
    {
        // ---- Main (since v1.0) ----
        public const bool DefaultEnabled = true;
        public const bool DefaultAllBanditFactions = true;
        public const int DefaultMaxParties = 10;            // 1..20
        public const float DefaultRadiusMultiplier = 1.0f;  // "medium" = player's seeing range

        public const int MinParties = 1;
        public const int MaxPartiesLimit = 20;
        public const float MinRadiusMultiplier = 0.5f;
        public const float MaxRadiusMultiplier = 3.0f;
        public const float MaxRadius = 50f; // hard cap in map units

        // ---- Added in v1.4.0 ----
        public const bool DefaultShowMessage = true;
        public const int DefaultMinGangSize = 1;            // 1 = every gang comes
        public const int MinGangSizeLimit = 1;
        public const int MaxGangSizeLimit = 100;
        public const int DefaultAnswerChance = 100;         // percent, 100 = always
        public const bool DefaultHideWhenNobody = false;
        public const bool DefaultSeaBattles = true;         // only matters with the War Sails DLC

        private static bool _mcmBroken;
        private static readonly McmSettings Defaults = new McmSettings();

        /// <summary>
        /// Set by BanditCallTheGang.MCM.dll (McmBridge.Register) when MCM is installed.
        /// </summary>
        public static Func<McmSettings> McmProvider;

        /// <summary>All settings at once (a fresh snapshot). Read it once per action.</summary>
        public static McmSettings Current
        {
            get
            {
                McmSettings s = TryGetMcm();
                return s != null ? Clamp(s) : Defaults;
            }
        }

        private static McmSettings Clamp(McmSettings s)
        {
            s.MaxParties = Clamp(s.MaxParties, MinParties, MaxPartiesLimit);
            if (float.IsNaN(s.RadiusMultiplier)) s.RadiusMultiplier = DefaultRadiusMultiplier;
            if (s.RadiusMultiplier < MinRadiusMultiplier) s.RadiusMultiplier = MinRadiusMultiplier;
            if (s.RadiusMultiplier > MaxRadiusMultiplier) s.RadiusMultiplier = MaxRadiusMultiplier;
            s.MinGangSize = Clamp(s.MinGangSize, MinGangSizeLimit, MaxGangSizeLimit);
            s.AnswerChance = Clamp(s.AnswerChance, 0, 100);
            return s;
        }

        private static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private static McmSettings TryGetMcm()
        {
            if (_mcmBroken) return null;
            try
            {
                Func<McmSettings> p = McmProvider;
                return p != null ? p() : null;
            }
            catch (Exception)
            {
                // MCM failed -> use defaults from now on
                _mcmBroken = true;
                return null;
            }
        }
    }

    /// <summary>
    /// Plain snapshot of all settings (no MCM types here). The initial values are the defaults
    /// used without MCM, and the MCM page uses the same values as its own defaults.
    /// </summary>
    public sealed class McmSettings
    {
        public bool Enabled = ModConfig.DefaultEnabled;
        public bool AllBanditFactions = ModConfig.DefaultAllBanditFactions;
        public int MaxParties = ModConfig.DefaultMaxParties;
        public float RadiusMultiplier = ModConfig.DefaultRadiusMultiplier;

        public bool ShowMessage = ModConfig.DefaultShowMessage;
        public int MinGangSize = ModConfig.DefaultMinGangSize;
        public int AnswerChance = ModConfig.DefaultAnswerChance;
        public bool HideWhenNobody = ModConfig.DefaultHideWhenNobody;
        public bool SeaBattles = ModConfig.DefaultSeaBattles;
    }
}
