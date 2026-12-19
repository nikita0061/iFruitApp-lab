using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using iFruitJailbreak;

namespace iFruitAppLab
{
    internal sealed class PhoneShortcutPage
    {
        private const int HomeView = PhoneGridPage.HomeView;
        private const int PortraitListView = 2;
        private const int MoveUp = 1;
        private const int MoveDown = 3;
        private const int AutomaticRefreshMs = 1000;
        private readonly JailbreakPhonebook _phone;
        private readonly IReadOnlyList<Shortcut> _shortcuts;
        private readonly LabSettings _settings;
        private readonly PhoneGridPage _grid;
        private readonly Func<Shortcut, bool> _removePin;
        private readonly Action _refreshEntries;
        private readonly HashSet<string> _requestedPictures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _waitingForPictures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int _movie;
        private int _homeKeyMovie;
        private int _trackedHomeMovie;
        private int _trackedHomeSelection;
        private int _homeSelection;
        private int _selected;
        private bool _showingGrid;
        private int _nextPictureCheck;
        private int _pictureCheckDeadline;
        private int _nextEntriesRefresh;

        internal PhoneShortcutPage(JailbreakPhonebook phone, IReadOnlyList<Shortcut> shortcuts, LabSettings settings,
            Func<Shortcut, bool> removePin, Action refreshEntries)
        {
            _phone = phone;
            _shortcuts = shortcuts;
            _settings = settings;
            _grid = new PhoneGridPage(phone, shortcuts, settings);
            _removePin = removePin;
            _refreshEntries = refreshEntries;
        }

        internal Shortcut Update(bool hotkeyPressed, bool pinButtonPressed)
        {
            if (_movie == 0)
            {
                UpdateHome(hotkeyPressed);
                return null;
            }

            if (!_phone.CanShowShortcutPage || !_phone.IsShortcutPage || _phone.Movie != _movie || _phone.HasNativeApp)
            {
                Close();
                return null;
            }

            if (!JailbreakPhonebook.AllowsInput())
                return null;

            bool backPressed = _phone.BackPressed;
            bool removePressed = pinButtonPressed && !_showingGrid && _shortcuts.Count > 0;
            if (backPressed || (hotkeyPressed && !removePressed))
            {
                Close(consumeInput: true);
                return null;
            }

            if (removePressed)
            {
                if (_removePin(_shortcuts[_selected]))
                {
                    if (_shortcuts.Count == 0)
                    {
                        Close(consumeInput: true);
                        return null;
                    }

                    _selected = Math.Min(_selected, _shortcuts.Count - 1);
                    RenderPage();
                }
                return null;
            }

            if (_showingGrid)
            {
                if (_settings.UsePhoneSoftKey && _phone.PagePressed)
                {
                    if (!_grid.RestoreHome())
                    {
                        _phone.PutPhoneAway();
                        Close();
                        return null;
                    }
                    _showingGrid = false;
                    _selected = 0;
                    RenderPage();
                    return null;
                }

                Shortcut gridSelection = _grid.Update(out bool returnToHome);
                if (returnToHome)
                {
                    _phone.ConsumeHomeLeft();
                    Close(consumeInput: true);
                }
                else if (gridSelection != null)
                {
                    Close(consumeInput: true);
                }
                return gridSelection;
            }

            int pageSize = _settings.ItemsPerPage;
            int currentPage = _selected / pageSize;
            int lastPage = (_shortcuts.Count - 1) / pageSize;
            int next = _selected;
            if (Pressed(Control.PhoneLeft) && currentPage > 0)
                next = (currentPage - 1) * pageSize;
            else if (Pressed(Control.PhoneRight) && currentPage < lastPage)
                next = (currentPage + 1) * pageSize;
            else if (_settings.UsePhoneSoftKey && _phone.PagePressed && lastPage > 0)
                next = ((currentPage + 1) % (lastPage + 1)) * pageSize;
            else if (Pressed(Control.PhoneUp) || (_settings.UseMouseWheel && JailbreakPhonebook.ControlPressed(181)))
                next = Math.Max(0, _selected - 1);
            else if (Pressed(Control.PhoneDown) || (_settings.UseMouseWheel && JailbreakPhonebook.ControlPressed(180)))
                next = Math.Min(_shortcuts.Count - 1, _selected + 1);

            if (next != _selected)
            {
                int movement = next < _selected ? MoveUp : MoveDown;
                _selected = next;
                if (next / pageSize != currentPage)
                    RenderPage();
                else
                    MoveCursor(movement);
                return null;
            }

            if (!_phone.SelectPressed || _shortcuts.Count == 0)
            {
                RefreshLoadedPictures();
                return null;
            }

            Shortcut selected = _shortcuts[_selected];
            Close(consumeInput: true);
            return selected;
        }

        private void UpdateHome(bool hotkeyPressed)
        {
            int movie = _phone.Movie;
            bool canShowPage = _phone.IsHome && movie != 0 && (_refreshEntries != null || _shortcuts.Count > 0) &&
                _phone.CanShowShortcutPage && !_phone.HasNativePageKey &&
                Function.Call<bool>(Hash.HAS_SCALEFORM_MOVIE_LOADED, movie);

            if (!canShowPage)
            {
                HideHomeKey();
                _trackedHomeMovie = 0;
                return;
            }

            // GTA may already have wrapped its highlight on this frame's
            // Right press. Use the cell observed before the press.
            bool sameHome = _trackedHomeMovie == movie;
            int previousSelection = _trackedHomeSelection;
            bool gridPressed = _settings.EnableHomeGrid && sameHome &&
                previousSelection % PhoneGridPage.Columns == PhoneGridPage.Columns - 1 &&
                _phone.HomeRightPressed;
            bool softKeyPressed = _settings.UsePhoneSoftKey && _phone.PagePressed;
            bool openRequested = hotkeyPressed || softKeyPressed || gridPressed;

            // While an app view is open, keep its entries and selection stable.
            // An open request uses a fresh snapshot even between periodic checks.
            if (_refreshEntries != null && (!sameHome || openRequested || Game.GameTime >= _nextEntriesRefresh))
            {
                _refreshEntries();
                _nextEntriesRefresh = Game.GameTime + AutomaticRefreshMs;
            }

            _trackedHomeSelection = _phone.GridSelection;
            _trackedHomeMovie = movie;
            if (_shortcuts.Count == 0)
            {
                HideHomeKey();
                return;
            }

            if (_settings.UsePhoneSoftKey && _homeKeyMovie != movie)
            {
                SetSoftKey(movie, 1, true, SoftKey.Pages, "Apps");
                _homeKeyMovie = movie;
            }

            if (!openRequested || !_phone.CanEnterShortcutPage)
                return;

            bool openGrid = gridPressed;
            if (openGrid && !_phone.CanRestoreHomeGrid)
                return;

            _homeSelection = openGrid ? previousSelection : _trackedHomeSelection;
            _homeKeyMovie = 0;
            _trackedHomeMovie = 0;
            _selected = 0;
            _movie = movie;
            _showingGrid = openGrid;
            if (!_showingGrid)
            {
                _phone.EnterShortcutPage();
                RenderPage();
                return;
            }

            if (!_grid.TryOpen(movie))
            {
                Close();
                return;
            }

            SetSoftKey(movie, 1, _settings.UsePhoneSoftKey, SoftKey.Pages2, "Liste");
            SetSoftKey(movie, 2, true, SoftKey.Select);
            SetSoftKey(movie, 3, true, SoftKey.Back);
        }

        internal void YieldToMission()
        {
            // Return from our own screen if GTA has not already taken over.
            if (_phone.CanShowShortcutPage && !_phone.HasNativePageKey &&
                !_phone.HasNativeApp && !_phone.HasNativeContacts &&
                (_phone.IsHome || (_phone.IsShortcutPage && _movie != 0 && _phone.Movie == _movie)))
            {
                Close();
                return;
            }

            _grid.Release();
            ResetPage();
        }

        internal void Close(bool consumeInput = false)
        {
            bool wasGrid = _grid.IsOpen;
            bool homeRestored = _grid.RestoreHome();
            if (_movie != 0 && _phone.IsShortcutPage && !_phone.HasNativeApp)
            {
                if (_phone.Movie == _movie && homeRestored)
                {
                    _phone.ReturnFromShortcutPage(_homeSelection, consumeInput);
                    DisplayView(_movie, HomeView, _homeSelection);
                    SetSoftKey(_movie, 1, false, SoftKey.Blank);
                    SetSoftKey(_movie, 2, true, SoftKey.Select);
                    SetSoftKey(_movie, 3, true, SoftKey.Back);
                }
                else
                {
                    _phone.PutPhoneAway();
                }
            }
            else if (wasGrid && _phone.IsHome && _phone.Movie == _movie)
            {
                if (homeRestored)
                    DisplayView(_movie, HomeView, _phone.GridSelection);
                else
                    _phone.PutPhoneAway();
            }
            HideHomeKey();
            ResetPage();
        }

        private void ResetPage()
        {
            _movie = 0;
            _homeKeyMovie = 0;
            _trackedHomeMovie = 0;
            _showingGrid = false;
            ReleasePictures();
            _waitingForPictures.Clear();
        }

        private void HideHomeKey()
        {
            if (_homeKeyMovie != 0 && _phone.IsHome && _phone.Movie == _homeKeyMovie && !_phone.HasNativePageKey)
                SetSoftKey(_homeKeyMovie, 1, false, SoftKey.Blank);
            _homeKeyMovie = 0;
        }

        private void RenderPage(bool startPictureChecks = true)
        {
            if (!Begin(_movie, "SET_DATA_SLOT_EMPTY"))
            {
                Close();
                return;
            }

            AddInt(PortraitListView);
            End();

            int pageSize = _settings.ItemsPerPage;
            int currentPage = _selected / pageSize;
            int pageStart = currentPage * pageSize;
            int rows = Math.Min(pageSize, _shortcuts.Count - pageStart);
            var neededPictures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            _waitingForPictures.Clear();
            for (int row = 0; row < rows; row++)
            {
                var shortcut = _shortcuts[pageStart + row];
                string picture = string.IsNullOrEmpty(shortcut.Icon) ? ContactIcon.Default : shortcut.Icon;
                if (!picture.StartsWith("CHAR_", StringComparison.OrdinalIgnoreCase))
                {
                    neededPictures.Add(picture);
                    if (!PictureIsLoaded(picture))
                    {
                        _waitingForPictures.Add(picture);
                        if (_requestedPictures.Add(picture))
                            Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, picture, false);
                    }
                }
                DrawRow(_movie, row, shortcut.Name, picture);
            }
            foreach (string picture in _requestedPictures)
            {
                if (!neededPictures.Contains(picture))
                    ReleasePicture(picture);
            }
            _requestedPictures.IntersectWith(neededPictures);

            DisplayView(_movie, PortraitListView);
            for (int row = 0; row < _selected - pageStart; row++)
                MoveCursor(MoveDown);

            int pages = (_shortcuts.Count - 1) / pageSize + 1;
            if (Begin(_movie, "SET_HEADER"))
            {
                AddText(pages == 1 ? "Apps" : $"Apps {currentPage + 1}/{pages}");
                End();
            }
            SetSoftKey(_movie, 1, _settings.UsePhoneSoftKey && pages > 1, SoftKey.Pages, "Seite");
            SetSoftKey(_movie, 2, true, SoftKey.Select);
            SetSoftKey(_movie, 3, true, SoftKey.Back);

            if (startPictureChecks)
                _pictureCheckDeadline = Game.GameTime + 2500;
            _nextPictureCheck = Game.GameTime + 150;
        }

        private void RefreshLoadedPictures()
        {
            if (_waitingForPictures.Count == 0 || Game.GameTime < _nextPictureCheck ||
                Game.GameTime >= _pictureCheckDeadline)
                return;

            _nextPictureCheck = Game.GameTime + 150;
            if (_waitingForPictures.Any(PictureIsLoaded))
                RenderPage(startPictureChecks: false);
        }

        private static void DrawRow(int movie, int row, string name, string picture)
        {
            if (!Begin(movie, "SET_DATA_SLOT"))
                return;

            AddInt(PortraitListView);
            AddInt(row);
            AddInt(0);
            AddText(name);
            AddText(name);
            AddText(picture);
            End();
        }

        private static void DisplayView(int movie, int view, int? row = null)
        {
            if (!Begin(movie, "DISPLAY_VIEW"))
                return;
            AddInt(view);
            if (row.HasValue)
                AddInt(row.Value);
            End();
        }

        private void MoveCursor(int direction)
        {
            if (!Begin(_movie, "SET_INPUT_EVENT"))
                return;
            AddInt(direction);
            End();
        }

        private static void SetSoftKey(int movie, int button, bool visible, int icon, string label = null)
        {
            if (!Begin(movie, "SET_SOFT_KEYS"))
                return;
            AddInt(button);
            AddInt(visible ? 1 : 0);
            AddInt(icon);
            if (label != null)
                AddText(label);
            End();
        }

        private void ReleasePictures()
        {
            foreach (string picture in _requestedPictures)
                ReleasePicture(picture);
            _requestedPictures.Clear();
        }

        private static void ReleasePicture(string picture) =>
            Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, picture);

        private static bool PictureIsLoaded(string picture) =>
            Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, picture);

        private static bool Pressed(Control control) => JailbreakPhonebook.ControlPressed((int)control);

        private static bool Begin(int movie, string method) =>
            Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, method);

        private static void AddInt(int value) => Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, value);

        private static void AddText(string text)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "CELL_2000");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
        }

        private static void End() => Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
    }
}
