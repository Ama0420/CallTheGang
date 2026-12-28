using System;
using System.Collections.Generic;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace BanditCallTheGang
{
    /// <summary>
    /// Adds the "call all your brothers" option to vanilla bandit encounter dialogs.
    /// Nearby bandit parties are moved next to the player when the conversation ends;
    /// the vanilla encounter code then starts the battle and pulls them in by its own rules
    /// (v1.3.x: PlayerEncounter.CheckNearbyPartiesToJoinPlayerMapEvent;
    ///  v1.5.x: MapEventComponent.AddNearbyPartiesToPlayerMapEvent -> MapEventComponentHelper; same rules).
    /// Works on land and, with the War Sails DLC, at sea (ships at sea join sea battles).
    /// Stores nothing in the save file.
    /// </summary>
    public class CallTheGangBehavior : CampaignBehaviorBase
    {
        // Vanilla input tokens from BanditInteractionsCampaignBehavior (same in v1.3.15 and v1.5.7)
        private const string TokenPlayerAttacks = "bandit_attacker";
        private const string TokenBanditsAttack = "bandit_defender";

        private const string TokenAnswerAttacker = "bctg_answer_attacker";
        private const string TokenAnswerDefender = "bctg_answer_defender";

        // Party for which "nobody is coming" was already answered in the current conversation
        private MobileParty _alreadyAskedParty;
        // Gangs that will come, decided once when the player asks
        private List<MobileParty> _pending = new List<MobileParty>();
        // True when gangs are near but did not answer (the "chance" setting)
        private bool _refused;

        public override void RegisterEvents()
        {
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        }

        public override void SyncData(IDataStore dataStore)
        {
            // Intentionally empty: the mod is save-safe and can be removed at any time.
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            _pending = new List<MobileParty>();
            _alreadyAskedParty = null;
            try
            {
                AddDialogs(starter);
            }
            catch (Exception e)
            {
                Report("dialog setup", e);
            }
        }

        private void AddDialogs(CampaignGameStarter starter)
        {
            const string playerText = "{=bctg_player_call}Go on, call all your brothers from around here. I'll deal with the whole lot of you at once!";
            // Player attacked the bandits
            const string attYes = "{=bctg_att_yes}You asked for it! Lads, to arms - everyone over here![if:convo_angry][ib:aggressive]";
            const string attNo = "{=bctg_att_no}Heh... None of ours are around. It's just us.";
            const string attRefuse = "{=bctg_att_refuse}I whistled, but nobody's coming... Cowards! Fine, it's just us.";
            // Bandits attacked the player (robbery)
            const string defYes = "{=bctg_def_yes}Want more of us? You'll get more! Lads, everyone over here![if:convo_angry][ib:aggressive]";
            const string defNo = "{=bctg_def_no}We don't need anyone else to deal with you. So - will you pay or not?";
            const string defRefuse = "{=bctg_def_refuse}Bah, the lads won't come. We'll deal with you ourselves. So - will you pay or not?";

            starter.AddPlayerLine("bctg_call_attacker", TokenPlayerAttacks, TokenAnswerAttacker, playerText,
                CanAskCondition, OnPlayerAsked, 105);
            starter.AddDialogLine("bctg_reply_attacker_yes", TokenAnswerAttacker, "close_window", attYes,
                HasHelpCondition, OnHelpComing, 110);
            starter.AddDialogLine("bctg_reply_attacker_refuse", TokenAnswerAttacker, TokenPlayerAttacks, attRefuse,
                RefusedCondition, OnNoHelpAttacker, 105);
            starter.AddDialogLine("bctg_reply_attacker_no", TokenAnswerAttacker, TokenPlayerAttacks, attNo,
                NoHelpCondition, OnNoHelpAttacker, 100);

            starter.AddPlayerLine("bctg_call_defender", TokenBanditsAttack, TokenAnswerDefender, playerText,
                CanAskCondition, OnPlayerAsked, 105);
            starter.AddDialogLine("bctg_reply_defender_yes", TokenAnswerDefender, "close_window", defYes,
                HasHelpCondition, OnHelpComing, 110);
            starter.AddDialogLine("bctg_reply_defender_refuse", TokenAnswerDefender, TokenBanditsAttack, defRefuse,
                RefusedCondition, OnNoHelp, 105);
            starter.AddDialogLine("bctg_reply_defender_no", TokenAnswerDefender, TokenBanditsAttack, defNo,
                NoHelpCondition, OnNoHelp, 100);
        }

        private void OnNoHelpAttacker()
        {
            OnNoHelp();
            try
            {
                // Vanilla player line in "bandit_attacker" shows {BANDIT_ULTIMATUM}, which was written as an answer
                // to the bandits' greeting. Replace it so it fits after "none of ours are around".
                MBTextManager.SetTextVariable("BANDIT_ULTIMATUM", "{=bctg_ultimatum}Then it's just you. Surrender or die!");
            }
            catch (Exception e)
            {
                Report("text", e);
            }
        }

        // ---------- conditions ----------

        private static MobileParty GetBanditPartyInConversation()
        {
            MobileParty party = MobileParty.ConversationParty;
            if (party == null && PlayerEncounter.Current != null)
                party = PlayerEncounter.EncounteredMobileParty;
            return party;
        }

        private bool CanAskCondition()
        {
            try
            {
                McmSettings cfg = ModConfig.Current;
                if (!cfg.Enabled)
                    return false;
                if (Campaign.Current == null || Campaign.Current.CurrentConversationContext != ConversationContext.PartyEncounter)
                    return false;
                if (PlayerEncounter.Current == null || PlayerEncounter.Battle != null)
                    return false;

                MobileParty main = MobileParty.MainParty;
                MobileParty bandit = GetBanditPartyInConversation();
                if (main == null || bandit == null || !bandit.IsBandit)
                    return false;
                if (bandit.IsInRaftState || main.IsInRaftState)
                    return false;
                // Sea (War Sails): both must be at sea, and the sea option must be on
                if (main.IsCurrentlyAtSea || bandit.IsCurrentlyAtSea)
                {
                    if (!cfg.SeaBattles || main.IsCurrentlyAtSea != bandit.IsCurrentlyAtSea)
                        return false;
                }
                if (bandit.CurrentSettlement != null || main.CurrentSettlement != null)
                    return false;
                if (_alreadyAskedParty == bandit)
                    return false;
                // War Sails story: only story parties may join battles, so a call would do nothing
                if (Compat.NavalStorylineActive)
                    return false;
                // Hide the line when there is nobody to call
                if (cfg.HideWhenNobody && FindNearbyBandits(bandit, cfg).Count == 0)
                    return false;
                return true;
            }
            catch (Exception e)
            {
                Report("condition", e);
                return false;
            }
        }

        /// <summary>The player has asked: decide once who comes (and whether they answer at all).</summary>
        private void OnPlayerAsked()
        {
            _refused = false;
            try
            {
                McmSettings cfg = ModConfig.Current;
                _pending = FindNearbyBandits(GetBanditPartyInConversation(), cfg);
                if (_pending.Count > 0 && cfg.AnswerChance < 100 && MBRandom.RandomFloat * 100f >= cfg.AnswerChance)
                {
                    _pending = new List<MobileParty>();
                    _refused = true;
                }
            }
            catch (Exception e)
            {
                Report("search", e);
                _pending = new List<MobileParty>();
            }
            TrySetPlayerTextVariable();
        }

        /// <summary>Makes sure {?PLAYER.GENDER} in the bandits' answers sees the current hero (the game usually sets it already).</summary>
        private static void TrySetPlayerTextVariable()
        {
            try
            {
                SetPlayerTextVariable();
            }
            catch (Exception)
            {
                // Only affects the grammar of one line.
            }
        }

        private static void SetPlayerTextVariable()
        {
            if (Hero.MainHero != null && Hero.MainHero.CharacterObject != null)
                StringHelpers.SetCharacterProperties("PLAYER", Hero.MainHero.CharacterObject);
        }

        private bool HasHelpCondition()
        {
            return _pending != null && _pending.Count > 0;
        }

        private bool RefusedCondition()
        {
            return _refused && (_pending == null || _pending.Count == 0);
        }

        private bool NoHelpCondition()
        {
            return !_refused && (_pending == null || _pending.Count == 0);
        }

        // ---------- consequences ----------

        private void OnNoHelp()
        {
            _alreadyAskedParty = GetBanditPartyInConversation();
            _refused = false;
            if (Campaign.Current != null && Campaign.Current.ConversationManager != null)
            {
                Campaign.Current.ConversationManager.ConversationEndOneShot += ClearAskedFlag;
            }
        }

        private void ClearAskedFlag()
        {
            _alreadyAskedParty = null;
        }

        private void OnHelpComing()
        {
            List<MobileParty> parties = new List<MobileParty>(_pending);
            _pending = new List<MobileParty>();
            _alreadyAskedParty = null;
            _refused = false;
            if (parties.Count == 0 || Campaign.Current == null || Campaign.Current.ConversationManager == null)
                return;

            // Run after the conversation window is closed, exactly like vanilla bandit dialogs do.
            Campaign.Current.ConversationManager.ConversationEndOneShot += () => BringPartiesToPlayer(parties);
        }

        private void BringPartiesToPlayer(List<MobileParty> parties)
        {
            try
            {
                McmSettings cfg = ModConfig.Current;
                MobileParty main = MobileParty.MainParty;
                if (main == null || PlayerEncounter.Current == null)
                    return;
                if (main.IsCurrentlyAtSea && !cfg.SeaBattles)
                    return;

                int partyCount = 0;
                int menCount = 0;
                foreach (MobileParty party in parties)
                {
                    if (!IsValidReinforcement(party, null, cfg))
                        continue;

                    party.Position = NavigationHelper.FindReachablePointAroundPosition(main.Position, party.NavigationCapability, 1f);
                    partyCount++;
                    menCount += party.MemberRoster.TotalHealthyCount;
                }

                if (partyCount > 0 && cfg.ShowMessage)
                {
                    TextObject msg = new TextObject("{=bctg_msg_coming}Bandit gangs are rushing into the fight: {PARTIES} ({MEN} men)!");
                    msg.SetTextVariable("PARTIES", partyCount);
                    msg.SetTextVariable("MEN", menCount);
                    InformationManager.DisplayMessage(new InformationMessage(msg.ToString(), Colors.Yellow));
                }
            }
            catch (Exception e)
            {
                Report("reinforcements", e);
            }
        }

        // ---------- search ----------

        private static float GetSearchRadius(McmSettings cfg)
        {
            float seeing = MobileParty.MainParty.SeeingRange;
            if (seeing <= 0f || float.IsNaN(seeing))
                seeing = 10f;
            float radius = seeing * cfg.RadiusMultiplier;
            return radius > ModConfig.MaxRadius ? ModConfig.MaxRadius : radius;
        }

        private static bool IsValidReinforcement(MobileParty party, MobileParty conversationParty, McmSettings cfg)
        {
            MobileParty main = MobileParty.MainParty;
            if (party == null || main == null || party == main || party == conversationParty)
                return false;
            if (!party.IsActive || !party.IsBandit)
                return false;
            if (party.MapEvent != null || party.SiegeEvent != null || party.CurrentSettlement != null || party.AttachedTo != null)
                return false;
            if (party.IsInRaftState || party.IsCurrentlyUsedByAQuest)
                return false;
            // Land gangs join land battles, ships at sea join sea battles (like the game itself decides)
            if (party.IsCurrentlyAtSea != main.IsCurrentlyAtSea)
                return false;
            if (party.MemberRoster == null || party.MemberRoster.TotalHealthyCount <= 0)
                return false;
            if (party.MemberRoster.TotalHealthyCount < cfg.MinGangSize)
                return false;
            if (party.MapFaction == null || main.MapFaction == null || !party.MapFaction.IsAtWarWith(main.MapFaction))
                return false;
            return true;
        }

        private static List<MobileParty> FindNearbyBandits(MobileParty conversationParty, McmSettings cfg)
        {
            List<MobileParty> result = new List<MobileParty>();
            MobileParty main = MobileParty.MainParty;
            if (main == null || conversationParty == null)
                return result;

            Vec2 center = main.Position.ToVec2();
            float radius = GetSearchRadius(cfg);
            float radiusSq = radius * radius;

            LocatableSearchData<MobileParty> data = MobileParty.StartFindingLocatablesAroundPosition(center, radius);
            for (MobileParty p = MobileParty.FindNextLocatable(ref data); p != null; p = MobileParty.FindNextLocatable(ref data))
            {
                if (!IsValidReinforcement(p, conversationParty, cfg))
                    continue;
                if (!cfg.AllBanditFactions && p.MapFaction != conversationParty.MapFaction)
                    continue;
                if (p.Position.ToVec2().DistanceSquared(center) > radiusSq)
                    continue;
                result.Add(p);
            }

            result.Sort((a, b) => a.Position.ToVec2().DistanceSquared(center).CompareTo(b.Position.ToVec2().DistanceSquared(center)));
            if (result.Count > cfg.MaxParties)
                result.RemoveRange(cfg.MaxParties, result.Count - cfg.MaxParties);
            return result;
        }

        private static void Report(string where, Exception e)
        {
            try
            {
                InformationManager.DisplayMessage(new InformationMessage("[Call The Gang] " + where + " error: " + e.Message, Colors.Red));
            }
            catch (Exception)
            {
            }
        }
    }
}
