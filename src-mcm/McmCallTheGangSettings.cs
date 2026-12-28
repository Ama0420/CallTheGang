using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using BanditCallTheGang;

namespace BanditCallTheGang.Mcm
{
    /// <summary>
    /// Settings page shown by Mod Configuration Menu v5 (Esc -> Options -> Mod Options).
    /// MCM finds this class automatically and saves the values itself.
    /// This class is in its own DLL: without MCM the game never sees it, so it cannot crash on it.
    /// Id stays "BanditCallTheGang_v1", so settings saved by v1.2/v1.3.0 are kept.
    /// </summary>
    public sealed class McmCallTheGangSettings : AttributeGlobalSettings<McmCallTheGangSettings>
    {
        public override string Id => "BanditCallTheGang_v1";
        // MCM does not translate the page title, so plain text + version.
        public override string DisplayName => "Call The Gang " + SubModule.VersionText;
        public override string FolderName => "BanditCallTheGang";
        public override string FormatType => "json2";

        // ---------------- Main ----------------

        [SettingPropertyBool("{=bctg_mcm_enabled}Enable the \"call your gang\" line", Order = 0, RequireRestart = false,
            HintText = "{=bctg_mcm_enabled_hint}Adds the line \"Go on, call all your brothers...\" to conversations with bandits on the map. Default: on.")]
        [SettingPropertyGroup("{=bctg_mcm_group}Main", GroupOrder = 0)]
        public bool Enabled { get; set; } = ModConfig.DefaultEnabled;

        [SettingPropertyBool("{=bctg_mcm_all}Call all bandit factions", Order = 1, RequireRestart = false,
            HintText = "{=bctg_mcm_all_hint}On: looters, forest, mountain, steppe and desert bandits, sea raiders and deserters all come. Off: only bandits of the same faction as the ones you are talking to. Default: on.")]
        [SettingPropertyGroup("{=bctg_mcm_group}Main", GroupOrder = 0)]
        public bool AllBanditFactions { get; set; } = ModConfig.DefaultAllBanditFactions;

        [SettingPropertyInteger("{=bctg_mcm_parties}Max gangs per call", ModConfig.MinParties, ModConfig.MaxPartiesLimit, "0", Order = 2, RequireRestart = false,
            HintText = "{=bctg_mcm_parties_hint}How many nearby bandit parties can join one battle, closest first. From 1 to 20. Default: 10.")]
        [SettingPropertyGroup("{=bctg_mcm_group}Main", GroupOrder = 0)]
        public int MaxParties { get; set; } = ModConfig.DefaultMaxParties;

        [SettingPropertyFloatingInteger("{=bctg_mcm_radius}Gathering radius (x view range)", ModConfig.MinRadiusMultiplier, ModConfig.MaxRadiusMultiplier, "0.0", Order = 3, RequireRestart = false,
            HintText = "{=bctg_mcm_radius_hint}How far the call reaches. 1.0 = as far as your party can see on the map, 0.5 = half of that, 3.0 = three times as far. Default: 1.0.")]
        [SettingPropertyGroup("{=bctg_mcm_group}Main", GroupOrder = 0)]
        public float RadiusMultiplier { get; set; } = ModConfig.DefaultRadiusMultiplier;

        [SettingPropertyInteger("{=bctg_mcm_min}Minimum gang size (men)", ModConfig.MinGangSizeLimit, ModConfig.MaxGangSizeLimit, "0", Order = 4, RequireRestart = false,
            HintText = "{=bctg_mcm_min_hint}Gangs with fewer healthy men than this ignore the call. 1 = every gang comes. From 1 to 100. Default: 1.")]
        [SettingPropertyGroup("{=bctg_mcm_group}Main", GroupOrder = 0)]
        public int MinGangSize { get; set; } = ModConfig.DefaultMinGangSize;

        [SettingPropertyInteger("{=bctg_mcm_chance}Chance the gangs come (%)", 0, 100, "0", Order = 5, RequireRestart = false,
            HintText = "{=bctg_mcm_chance_hint}How likely the call is answered. 100 = always. If it fails, the bandits say that nobody is coming. Default: 100.")]
        [SettingPropertyGroup("{=bctg_mcm_group}Main", GroupOrder = 0)]
        public int AnswerChance { get; set; } = ModConfig.DefaultAnswerChance;

        // ---------------- Extra ----------------

        [SettingPropertyBool("{=bctg_mcm_msg}Reinforcement message", Order = 0, RequireRestart = false,
            HintText = "{=bctg_mcm_msg_hint}Shows on screen how many gangs and men are coming. Default: on.")]
        [SettingPropertyGroup("{=bctg_mcm_group_extra}Extra", GroupOrder = 1)]
        public bool ShowMessage { get; set; } = ModConfig.DefaultShowMessage;

        [SettingPropertyBool("{=bctg_mcm_hide}Show the line only if there is someone to call", Order = 1, RequireRestart = false,
            HintText = "{=bctg_mcm_hide_hint}On: the line appears only when bandit gangs are near enough to come. Off: the line is always there, and the bandits answer that none of theirs are around. Default: off.")]
        [SettingPropertyGroup("{=bctg_mcm_group_extra}Extra", GroupOrder = 1)]
        public bool HideWhenNobody { get; set; } = ModConfig.DefaultHideWhenNobody;

        [SettingPropertyBool("{=bctg_mcm_sea}Pirates at sea (War Sails)", Order = 2, RequireRestart = false,
            HintText = "{=bctg_mcm_sea_hint}Needs the War Sails DLC. When you meet pirates at sea, nearby pirate ships join the sea battle. Off: the line is not shown at sea. Default: on.")]
        [SettingPropertyGroup("{=bctg_mcm_group_extra}Extra", GroupOrder = 1)]
        public bool SeaBattles { get; set; } = ModConfig.DefaultSeaBattles;
    }

    /// <summary>Called by the main DLL right after it loads this one.</summary>
    public static class McmBridge
    {
        public static void Register()
        {
            ModConfig.McmProvider = Get;
        }

        private static McmSettings Get()
        {
            McmCallTheGangSettings s = McmCallTheGangSettings.Instance;
            if (s == null) return null;
            return new McmSettings
            {
                Enabled = s.Enabled,
                AllBanditFactions = s.AllBanditFactions,
                MaxParties = s.MaxParties,
                RadiusMultiplier = s.RadiusMultiplier,
                ShowMessage = s.ShowMessage,
                MinGangSize = s.MinGangSize,
                AnswerChance = s.AnswerChance,
                HideWhenNobody = s.HideWhenNobody,
                SeaBattles = s.SeaBattles
            };
        }
    }
}
