using System;
using System.Collections.Generic;
using System.Reflection;
using TaleWorlds.Engine;

namespace BanditCallTheGang
{
    /// <summary>
    /// Knows which other modules are loaded. Nothing here references another mod or DLC directly,
    /// so the mod works the same with and without them.
    /// </summary>
    internal static class Compat
    {
        public const string McmModuleId = "Bannerlord.MBOptionScreen";

        private static HashSet<string> _modules;
        private static bool _navalChecked;
        private static MethodInfo _navalStorylineActive;

        /// <summary>MCM is enabled: its module is in the list, or its DLL is already loaded (it loads before us).</summary>
        public static bool McmPresent
        {
            get
            {
                if (IsLoaded(McmModuleId))
                    return true;
                try
                {
                    foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                        if (a.GetName().Name == "MCMv5")
                            return true;
                }
                catch (Exception)
                {
                }
                return false;
            }
        }

        public static bool IsLoaded(string moduleId)
        {
            if (_modules == null)
            {
                HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                try
                {
                    string[] names = Utilities.GetModulesNames();
                    if (names != null)
                        foreach (string n in names)
                            if (!string.IsNullOrEmpty(n)) set.Add(n);
                }
                catch (Exception)
                {
                    // If the list cannot be read we assume nothing else is loaded.
                }
                _modules = set;
            }
            return _modules.Contains(moduleId);
        }

        /// <summary>
        /// True while the War Sails story line is running. During it the DLC lets only story parties
        /// join the player's battles, so calling gangs would just put them next to you without a fight.
        /// Found by name, so the mod has no reference to the DLC. False if the DLC is not installed.
        /// </summary>
        public static bool NavalStorylineActive
        {
            get
            {
                try
                {
                    if (!_navalChecked)
                    {
                        _navalChecked = true;
                        foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                        {
                            if (a.GetName().Name != "NavalDLC")
                                continue;
                            Type t = a.GetType("NavalDLC.Storyline.NavalStorylineData", false);
                            if (t != null)
                                _navalStorylineActive = t.GetMethod("IsNavalStoryLineActive", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                            break;
                        }
                    }
                    if (_navalStorylineActive == null || _navalStorylineActive.ReturnType != typeof(bool))
                        return false;
                    return (bool)_navalStorylineActive.Invoke(null, null);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }
    }
}
