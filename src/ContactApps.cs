using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using GTA;
using GTA.Native;
using iFruitJailbreak;

namespace iFruitAppLab
{
    public sealed class ContactApps : Script
    {
        private const int FrontendRightStick = 210; // INPUT_FRONTEND_RS (R3)
        private const int FrontendInputGroup = 2;
        private readonly ShortcutStore _store = new ShortcutStore(Path.Combine("scripts", "iFruitAppLab.xml"));
        private readonly Keys _pinKey;
        private List<Shortcut> _shortcuts = new List<Shortcut>();
        private bool _pinKeyWasDown;
        private bool _initialized;
        private bool _canSave;
        private int _nextRestoreAttempt;

        public ContactApps()
        {
            var settings = ScriptSettings.Load(Path.Combine("scripts", "iFruitAppLab.ini"));
            _pinKey = settings.GetValue("Controls", "PinKey", Keys.F10);
            Tick += OnTick;
            Aborted += OnAbort;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (Game.IsLoading || Function.Call<bool>(Hash.NETWORK_IS_GAME_IN_PROGRESS))
                return;

            if (!_initialized)
            {
                if (!GTA.UI.Screen.IsFadedIn)
                    return;

                if (!appHome.Supported)
                {
                    Notify("Startbildschirm-Apps sind auf diesem GTA-Build nicht verfügbar.");
                    Tick -= OnTick;
                    return;
                }

                try
                {
                    _shortcuts = _store.Load();
                    _canSave = true;
                }
                catch (Exception ex) when (IsStorageError(ex))
                {
                    Notify("Verknüpfungen konnten nicht geladen werden. Prüfe scripts/iFruitAppLab.xml.");
                }

                _pinKeyWasDown = IsPinKeyDown();
                appContacts.TrackHighlightedContact = true;
                _initialized = true;
            }

            appContacts.Update();
            RestoreApps();
            appHome.Update();
            OpenPressedApp();

            var pinKeyDown = IsPinKeyDown();
            bool pinPressed = (pinKeyDown && !_pinKeyWasDown) ||
                Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, FrontendInputGroup, FrontendRightStick) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, FrontendInputGroup, FrontendRightStick);
            _pinKeyWasDown = pinKeyDown;

            if (pinPressed && appContacts.IsBrowsingPhonebook() &&
                !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) &&
                !Function.Call<bool>(Hash.IS_WARNING_MESSAGE_ACTIVE) &&
                Function.Call<int>(Hash.UPDATE_ONSCREEN_KEYBOARD) != 0)
                ToggleHighlightedContact();
        }

        private bool IsPinKeyDown()
        {
            return _pinKey != Keys.None && Game.IsKeyPressed(_pinKey);
        }

        private void RestoreApps()
        {
            if (Game.GameTime < _nextRestoreAttempt)
                return;

            _nextRestoreAttempt = Game.GameTime + 2000;
            foreach (var shortcut in _shortcuts)
            {
                if (shortcut.App == null)
                    shortcut.App = RegisterApp(shortcut.Name);
            }
        }

        private static PhoneApp RegisterApp(string name)
        {
            // A short fallback fits the label that GTA borrows during its
            // rebuild. Jailbreak then paints the full contact name itself.
            var app = appHome.RegisterIcon("App", PhoneIcon.Call, page: 1);
            if (app != null)
            {
                app.Rename(name);
                app.MayReplaceGameApp = true;
            }
            return app;
        }

        private void OpenPressedApp()
        {
            foreach (var shortcut in _shortcuts)
            {
                if (shortcut.App == null || !shortcut.App.JustOpened())
                    continue;

                if (!appContacts.TryResolveModContact(shortcut.Name, shortcut.Icon, out int contact))
                    Notify("Kontakt fehlt, ist doppelt vorhanden oder ist für diese Spielfigur nicht verfügbar.");
                else if (!appContacts.TryCallFromHomeScreen(contact))
                    Notify("Der Kontakt kann momentan nicht angerufen werden.");

                return;
            }
        }

        private void ToggleHighlightedContact()
        {
            if (!_canSave)
            {
                Notify("Die Datei für Verknüpfungen konnte nicht geladen werden.");
                return;
            }

            if (!appContacts.TryGetHighlightedModContact(out int contact))
            {
                Notify("Markiere einen Mod-Kontakt und warte nach dem Scrollen kurz.");
                return;
            }

            var name = appContacts.GetContactName(contact);
            var icon = appContacts.GetContactIcon(contact);
            var existing = _shortcuts.Find(shortcut => shortcut.Name == name && shortcut.Icon == icon);
            if (existing != null)
            {
                if (TrySave(_shortcuts.Where(shortcut => shortcut != existing)))
                {
                    appHome.Remove(existing.App);
                    _shortcuts.Remove(existing);
                    Notify("Verknüpfung entfernt.");
                }
                return;
            }

            if (!appContacts.TryResolveModContact(name, icon, out int resolved) || resolved != contact)
            {
                Notify("Der Kontakt lässt sich nicht eindeutig zuordnen.");
                return;
            }

            var app = RegisterApp(name);
            if (app == null)
            {
                Notify("Kein App-Slot auf dem Startbildschirm frei.");
                return;
            }

            var entry = new Shortcut(name, icon) { App = app };
            if (!TrySave(_shortcuts.Concat(new[] { entry })))
            {
                appHome.Remove(app);
                return;
            }

            _shortcuts.Add(entry);
            Notify("Verknüpfung gespeichert.");
        }

        private bool TrySave(IEnumerable<Shortcut> shortcuts)
        {
            try
            {
                _store.Save(shortcuts);
                return true;
            }
            catch (Exception ex) when (IsStorageError(ex) || ex is ArgumentException)
            {
                Notify("Verknüpfung konnte nicht gespeichert werden. Prüfe scripts/iFruitAppLab.xml.");
                return false;
            }
        }

        private static bool IsStorageError(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException ||
                ex is InvalidDataException || ex is XmlException;
        }

        private static void Notify(string message)
        {
            GTA.UI.Screen.ShowSubtitle("iFruitApp-lab: " + message, 3500);
        }

        private void OnAbort(object sender, EventArgs e)
        {
            if (!_initialized)
                return;

            appContacts.TrackHighlightedContact = false;
            appContacts.EndHomeScreenCall();
            foreach (var shortcut in _shortcuts)
                appHome.Remove(shortcut.App);
        }
    }
}
