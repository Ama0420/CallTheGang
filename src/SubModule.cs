using System;
using System.IO;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace BanditCallTheGang
{
    /// <summary>
    /// Entry point. Only adds one campaign behavior; no Harmony, no model replacement.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        public const string ModuleId = "BanditCallTheGang";
        public const string VersionText = "v1.4.0";

        private static bool _loadedMessageShown;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            TryLoadMcmIntegration();
        }

        /// <summary>
        /// The MCM settings page lives in a separate DLL (BanditCallTheGang.MCM.dll) that is NOT listed in SubModule.xml.
        /// The game lists every class of every DLL it loads, and a class based on a missing MCM type crashes the game.
        /// So the page DLL is loaded only when MCM itself is enabled. MCM finds settings classes later,
        /// when the main menu opens, so loading it here is in time.
        /// </summary>
        private static void TryLoadMcmIntegration()
        {
            try
            {
                if (!Compat.McmPresent)
                    return;
                string path = FindMcmDll();
                if (path == null)
                    return;
                Assembly asm = Assembly.LoadFrom(path);
                Type bridge = asm.GetType("BanditCallTheGang.Mcm.McmBridge", false);
                MethodInfo register = bridge != null ? bridge.GetMethod("Register", BindingFlags.Public | BindingFlags.Static) : null;
                if (register != null)
                    register.Invoke(null, null);
            }
            catch (Exception)
            {
                // Without the MCM page the mod simply uses its defaults.
                ModConfig.McmProvider = null;
            }
        }

        /// <summary>Next to our own DLL; if that path is unknown, in our module folder (works for Steam Workshop too).</summary>
        private static string FindMcmDll()
        {
            string file = ModuleId + ".MCM.dll";
            try
            {
                string dir = Path.GetDirectoryName(typeof(SubModule).Assembly.Location);
                if (!string.IsNullOrEmpty(dir) && File.Exists(Path.Combine(dir, file)))
                    return Path.Combine(dir, file);
            }
            catch (Exception)
            {
            }
            try
            {
                string module = TaleWorlds.ModuleManager.ModuleHelper.GetModuleFullPath(ModuleId);
                if (!string.IsNullOrEmpty(module))
                {
                    string p = Path.Combine(Path.Combine(Path.Combine(module, "bin"), "Win64_Shipping_Client"), file);
                    if (File.Exists(p))
                        return p;
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            // Called every time the main menu opens; show the message only once per game launch.
            if (_loadedMessageShown)
                return;
            _loadedMessageShown = true;
            try
            {
                TextObject msg = new TextObject("{=bctg_loaded}Call The Gang {VERSION} loaded");
                msg.SetTextVariable("VERSION", VersionText);
                InformationManager.DisplayMessage(new InformationMessage(msg.ToString(), Color.FromUint(0xFFE8B04Bu)));
            }
            catch (Exception)
            {
                // A greeting must never break game loading.
            }
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);
            try
            {
                if (game.GameType is Campaign && gameStarterObject is CampaignGameStarter starter)
                {
                    starter.AddBehavior(new CallTheGangBehavior());
                }
            }
            catch (Exception e)
            {
                InformationManager.DisplayMessage(new InformationMessage("[Call The Gang] init error: " + e.Message, Colors.Red));
            }
        }
    }
}
