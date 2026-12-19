using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml;
using GTA;
using GTA.Native;

namespace iFruitAppLab
{
    public sealed class ContactApps : Script
    {
        private readonly ShortcutStore _store = new ShortcutStore(Path.Combine("scripts", "iFruitAppLab.xml"));
        private readonly LabSettings _settings;
        private readonly List<Shortcut> _appEntries = new List<Shortcut>();
        private List<Shortcut> _shortcuts = new List<Shortcut>();
        private JailbreakPhonebook _phonebook;
        private PhoneShortcutPage _page;
        private OriginalAddonContacts _originalAddon;
        private bool _pinKeyWasDown;
        private bool _openAppsKeyWasDown;
        private bool _canSave;
        private bool _pausedForMission;
        private bool _enabled = true;
        private bool _toggleKeyWasDown;

        public ContactApps()
        {
            _settings = new LabSettings(ScriptSettings.Load(Path.Combine("scripts", "iFruitAppLab.ini")));
            Tick += OnTick;
            Aborted += OnAbort;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (Game.IsLoading || Function.Call<bool>(Hash.NETWORK_IS_GAME_IN_PROGRESS))
            {
                _page?.Close();
                return;
            }

            bool toggleKeyDown = IsKeyDown(_settings.ToggleModKey);
            bool togglePressed = toggleKeyDown && !_toggleKeyWasDown;
            _toggleKeyWasDown = toggleKeyDown;

            bool missionActive = Game.IsMissionActive;
            if (togglePressed && !missionActive)
            {
                SetEnabled(!_enabled);
                return;
            }

            if (!_enabled)
                return;

            if (missionActive)
            {
                if (!_pausedForMission)
                {
                    _page?.YieldToGame();
                    _phonebook?.CancelSelection();
                    _pausedForMission = true;
                }
                return;
            }

            if (_pausedForMission)
            {
                _pinKeyWasDown = IsKeyDown(_settings.PinKey);
                _openAppsKeyWasDown = IsKeyDown(_settings.OpenAppsKey);
                _pausedForMission = false;
            }

            if (_phonebook == null)
            {
                if (!GTA.UI.Screen.IsFadedIn)
                    return;

                try
                {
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

                _pinKeyWasDown = IsKeyDown(_settings.PinKey);
                _openAppsKeyWasDown = IsKeyDown(_settings.OpenAppsKey);
                var entries = _settings.AutoAddModContacts ? _appEntries : _shortcuts;
                _page = new PhoneShortcutPage(_phonebook, entries, _settings, RemovePin,
                    _settings.AutoAddModContacts ? RefreshAutomaticApps : null);
            }

            if (_settings.EnableToggleContact)
                _phonebook.TryRegisterToggleContact();

            _phonebook.Update();
            if (_phonebook.ToggleContactAnswered())
            {
                SetEnabled(false);
                return;
            }
            if (_phonebook.TakeSelection(out int row))
                ToggleContactAtRow(row);

            bool pinKeyDown = IsKeyDown(_settings.PinKey);
            bool openAppsKeyDown = IsKeyDown(_settings.OpenAppsKey);
            bool controllerInput = Game.LastInputMethod == InputMethod.GamePad;
            bool pinButtonPressed = controllerInput && JailbreakPhonebook.ControlPressed((int)_settings.PinButton);
            bool pinPressed = (pinKeyDown && !_pinKeyWasDown) || pinButtonPressed;
            bool openAppsPressed = (openAppsKeyDown && !_openAppsKeyWasDown) ||
                (controllerInput && JailbreakPhonebook.ControlPressed((int)_settings.OpenAppsButton));
            _pinKeyWasDown = pinKeyDown;
            _openAppsKeyWasDown = openAppsKeyDown;

            Shortcut selected = _page.Update(openAppsPressed, pinButtonPressed);
            if (selected != null)
                CallShortcut(selected);

            if (pinPressed && _phonebook.IsBrowsing)
                _phonebook.CaptureSelection();
        }

        private static bool IsKeyDown(Keys key) => key != Keys.None && Game.IsKeyPressed(key);

        private void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (enabled)
            {
                _pinKeyWasDown = IsKeyDown(_settings.PinKey);
                _openAppsKeyWasDown = IsKeyDown(_settings.OpenAppsKey);
                Notify("Eingeschaltet.");
                return;
            }

            _page?.YieldToGame();
            _phonebook?.CancelSelection();
            _phonebook?.Stop();
            _phonebook?.RemoveToggleContact();
            Notify($"Ausgeschaltet. Mit {_settings.ToggleModKey} wieder einschalten.");
        }

        private void RefreshAutomaticApps()
        {
            var registered = _phonebook.RegisteredContacts();
            var addon = _originalAddon ??= OriginalAddonContacts.Discover();
            if (addon != null)
                registered = registered.Concat(addon.RegisteredContacts());

            var pinned = new HashSet<(ContactSource, string, string)>(_shortcuts.Select(entry => entry.Identity));
            // Call resolution requires a unique identity across the source registry.
            var automatic = registered.GroupBy(contact => contact.Entry.Identity)
                .Where(group => !pinned.Contains(group.Key) && group.Count() == 1)
                .Select(group => group.First())
                .Where(contact => contact.Listed)
                .Select(contact => contact.Entry)
                .OrderBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase);

            _appEntries.Clear();
            _appEntries.AddRange(_shortcuts);
            _appEntries.AddRange(automatic);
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
                RemovePin(existing);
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

            if (!TrySave(_shortcuts.Concat(new[] { entry })))
                return;

            _shortcuts.Add(entry);
            Notify("Verknüpfung gespeichert.");
        }

        private bool RemovePin(Shortcut entry)
        {
            if (!_shortcuts.Contains(entry))
            {
                Notify("Dieser Kontakt wird automatisch angezeigt und ist nicht angeheftet.");
                return false;
            }

            if (!TrySave(_shortcuts.Where(shortcut => shortcut != entry)))
                return false;

            _shortcuts.Remove(entry);
            _appEntries.Remove(entry);
            Notify("Verknüpfung entfernt.");
            return true;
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
            if (!_enabled || _phonebook == null)
                return;

            if (Game.IsMissionActive)
            {
                _page?.YieldToGame();
                _phonebook.RemoveToggleContact(duringMission: true);
                return;
            }

            _page?.Close();
            _phonebook.Stop();
            _phonebook.RemoveToggleContact();
        }
    }
}
