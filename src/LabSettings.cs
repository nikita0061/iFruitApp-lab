using System;
using System.Windows.Forms;
using GTA;

namespace iFruitAppLab
{
    // GTA's INPUT_FRONTEND_* control IDs for the labeled controller buttons.
    internal enum ControllerButton
    {
        None = -1,
        X = 203,
        Y = 204,
        LB = 205,
        RB = 206,
        LT = 207,
        RT = 208,
        L3 = 209,
        R3 = 210
    }

    internal sealed class LabSettings
    {
        private const int MaxItemsPerPage = 5;

        internal LabSettings(ScriptSettings ini)
        {
            var legacyPinKey = ini.GetValue("Controls", "PinKey", Keys.F10);
            PinKey = ini.GetValue("Keyboard", "PinKey", legacyPinKey);
            OpenAppsKey = ini.GetValue("Keyboard", "OpenAppsKey", PinKey);
            PinButton = ReadControllerButton(ini, "PinButton");
            OpenAppsButton = ReadControllerButton(ini, "OpenAppsButton");
            UsePhoneSoftKey = ini.GetValue("Phone", "UsePhoneSoftKey", true);
            UseMouseWheel = ini.GetValue("Phone", "UseMouseWheel", true);
            EnableHomeGrid = ini.GetValue("Phone", "EnableHomeGrid", false);
            EnableGridPortraits = ini.GetValue("Phone", "EnableGridPortraits", true);
            AutoAddModContacts = ini.GetValue("Phone", "AutoAddModContacts", false);
            ItemsPerPage = Math.Max(1, Math.Min(MaxItemsPerPage,
                ini.GetValue("Phone", "ItemsPerPage", MaxItemsPerPage)));
        }

        internal Keys PinKey { get; }
        internal Keys OpenAppsKey { get; }
        internal ControllerButton PinButton { get; }
        internal ControllerButton OpenAppsButton { get; }
        internal bool UsePhoneSoftKey { get; }
        internal bool UseMouseWheel { get; }
        internal bool EnableHomeGrid { get; }
        internal bool EnableGridPortraits { get; }
        internal bool AutoAddModContacts { get; }
        internal int ItemsPerPage { get; }

        private static ControllerButton ReadControllerButton(ScriptSettings ini, string key)
        {
            var button = ini.GetValue("Controller", key, ControllerButton.R3);
            return Enum.IsDefined(typeof(ControllerButton), button) ? button : ControllerButton.R3;
        }
    }
}
