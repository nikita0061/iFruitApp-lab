using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
        private JailbreakPhonebook _phonebook;
        private OriginalAddonContacts _originalAddon;
        private bool _pinKeyWasDown;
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

            if (_phonebook == null)
            {
                if (!GTA.UI.Screen.IsFadedIn)
                    return;

                try
                {
                    if (!appHome.Supported)
                    {
                        Notify("Startbildschirm-Apps sind auf diesem GTA-Build nicht verfügbar.");
                        Tick -= OnTick;
                        return;
                    }
                    _phonebook = new JailbreakPhonebook();
                }
                catch (Exception ex) when (ex is MissingMemberException || ex is TypeLoadException ||
                    ex is TypeInitializationException || ex is InvalidCastException || ex is ArgumentException)
                {
                    Notify("Diese Version von iFruit Jailbreak ist mit iFruitApp-lab nicht kompatibel.");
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
            }

            _phonebook.Update();
            RestoreApps();
            appHome.Update();
            OpenPressedApp();
            if (_phonebook.TakeSelection(out int row))
                ToggleContactAtRow(row);

            var pinKeyDown = IsPinKeyDown();
            bool pinPressed = (pinKeyDown && !_pinKeyWasDown) ||
                Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, FrontendInputGroup, FrontendRightStick) ||
                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, FrontendInputGroup, FrontendRightStick);
            _pinKeyWasDown = pinKeyDown;

            if (pinPressed && _phonebook.IsBrowsing)
                _phonebook.CaptureSelection();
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

                CallShortcut(shortcut);
                return;
            }
        }

        private void CallShortcut(Shortcut shortcut)
        {
            if (!_phonebook.CanCallFromHome)
            {
                Notify("Der Kontakt kann momentan nicht angerufen werden.");
                return;
            }

            if (shortcut.Source == ContactSource.Addon2)
            {
                var addon = _originalAddon ??= OriginalAddonContacts.Discover();
                var contact = addon?.Resolve(shortcut);
                if (contact != null)
                {
                    try
                    {
                        addon.Call(contact);
                    }
                    catch (TargetInvocationException)
                    {
                        Notify("iFruitAddon2 konnte den Kontakt nicht anrufen.");
                    }
                    return;
                }
            }
            else
            {
                int contact = _phonebook.Resolve(shortcut);
                if (contact >= 0)
                {
                    if (!_phonebook.TryCall(contact))
                        Notify("Der Kontakt kann momentan nicht angerufen werden.");
                    return;
                }
            }

            Notify("Kontakt fehlt, ist doppelt vorhanden oder für diese Spielfigur nicht verfügbar.");
        }

        private void ToggleContactAtRow(int row)
        {
            if (!_canSave)
            {
                Notify("Die Datei für Verknüpfungen konnte nicht geladen werden.");
                return;
            }

            var addon = _originalAddon ??= OriginalAddonContacts.Discover();
            var jailbreakContact = _phonebook.AtRow(row);
            var addonContact = addon?.AtRow(row);
            if (jailbreakContact != null && addonContact != null)
            {
                Notify("Zwei Kontaktbibliotheken belegen diese Zeile.");
                return;
            }

            var entry = jailbreakContact ?? addonContact;
            if (entry == null)
            {
                Notify("Markiere einen verfügbaren Mod-Kontakt.");
                return;
            }

            var existing = _shortcuts.Find(entry.Matches);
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

            bool unique = entry.Source == ContactSource.Jailbreak
                ? _phonebook.Resolve(entry) >= 0
                : addon.Resolve(entry) != null;
            if (!unique)
            {
                Notify("Der Kontakt lässt sich nicht eindeutig zuordnen.");
                return;
            }

            var app = RegisterApp(entry.Name);
            if (app == null)
            {
                Notify("Kein App-Slot auf dem Startbildschirm frei.");
                return;
            }

            entry.App = app;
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
            if (_phonebook == null)
                return;

            _phonebook.Stop();
            foreach (var shortcut in _shortcuts)
                appHome.Remove(shortcut.App);
        }
    }
}
