using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using iFruitJailbreak;

namespace iFruitAppLab
{
    internal readonly struct HomeTile
    {
        internal HomeTile(int icon, int badge, string label, int opacity, bool isGxtLabel)
        {
            Icon = icon;
            Badge = badge;
            Label = label;
            Opacity = opacity;
            IsGxtLabel = isGxtLabel;
        }

        internal int Icon { get; }
        internal int Badge { get; }
        internal string Label { get; }
        internal int Opacity { get; }
        internal bool IsGxtLabel { get; }
    }

    internal sealed class PhoneGridPage
    {
        internal const int Columns = 3;
        internal const int HomeView = 1;
        private const int Rows = 3;
        private const int PageSize = Columns * Rows;
        private readonly JailbreakPhonebook _phone;
        private readonly IReadOnlyList<Shortcut> _shortcuts;
        private readonly LabSettings _settings;
        private readonly PhoneGridPortraits _portraits;
        private int _movie;
        private int _selected;

        internal PhoneGridPage(JailbreakPhonebook phone, IReadOnlyList<Shortcut> shortcuts, LabSettings settings)
        {
            _phone = phone;
            _shortcuts = shortcuts;
            _settings = settings;
            if (settings.EnableGridPortraits)
                _portraits = new PhoneGridPortraits(PageSize, Columns);
        }

        internal bool IsOpen => _movie != 0;

        internal bool TryOpen(int movie)
        {
            _portraits?.CaptureTarget();
            _phone.EnterShortcutPage();
            _movie = movie;
            _selected = 0;
            return DrawPage();
        }

        internal Shortcut Update(out bool returnToHome)
        {
            returnToHome = false;
            int page = _selected / PageSize;
            int cell = _selected % PageSize;
            int column = cell % Columns;
            int row = cell / Columns;
            int first = page * PageSize;
            int last = Math.Min(first + PageSize, _shortcuts.Count) - 1;
            int next = _selected;

            if (_phone.HomeLeftPressed)
            {
                if (column > 0)
                    next--;
                else if (page > 0)
                    next = first - PageSize + row * Columns + Columns - 1;
                else
                    returnToHome = true;
            }
            else if (_phone.HomeRightPressed)
            {
                if (column < Columns - 1 && next < last)
                    next++;
                else if (column == Columns - 1 && first + PageSize < _shortcuts.Count)
                {
                    int nextPage = first + PageSize;
                    int lastNextRow = (_shortcuts.Count - nextPage - 1) / Columns;
                    next = nextPage + Math.Min(row, lastNextRow) * Columns;
                }
            }
            else if (Pressed(Control.PhoneUp) && row > 0)
            {
                next -= Columns;
            }
            else if (Pressed(Control.PhoneDown) && first + (row + 1) * Columns <= last)
            {
                next = Math.Min(next + Columns, last);
            }
            else if (_settings.UseMouseWheel && JailbreakPhonebook.ControlPressed(180))
            {
                next = Math.Min(next + 1, _shortcuts.Count - 1);
            }
            else if (_settings.UseMouseWheel && JailbreakPhonebook.ControlPressed(181))
            {
                next = Math.Max(next - 1, 0);
            }
            else if (_phone.SelectPressed)
            {
                return _shortcuts[_selected];
            }

            if (returnToHome)
                return null;

            bool pageChanged = next / PageSize != page;
            _selected = next;
            if (pageChanged)
                returnToHome = !DrawPage();
            else if (next != first + cell)
                returnToHome = !ShowSelection();
            if (!returnToHome)
                _portraits?.Draw();
            return null;
        }

        internal bool RestoreHome()
        {
            if (_movie == 0)
                return true;

            int movie = _movie;
            _movie = 0;
            _portraits?.Close();
            if (_phone.Movie != movie || !ClearTiles(movie))
                return false;

            // Repaint from the real grid mapping. It was never changed by
            // this page, so the icons painted here and GTA's click targets
            // remain in sync.
            for (int cell = 0; cell < PageSize; cell++)
            {
                if (_phone.TryReadHomeTile(cell, out HomeTile tile) && !SetTile(movie, cell, tile))
                    return false;
            }
            return true;
        }

        private bool DrawPage()
        {
            // Use the existing phone movie and its native home-screen view.
            // The data slots describe tiles. The movie still draws the
            // player's wallpaper, status bar, theme and selection itself.
            if (!ClearTiles(_movie))
                return false;

            int first = _selected / PageSize * PageSize;
            int count = Math.Min(PageSize, _shortcuts.Count - first);
            for (int cell = 0; cell < count; cell++)
            {
                var tile = new HomeTile(PhoneIcon.Call, 0, _shortcuts[first + cell].Name, 255, isGxtLabel: false);
                if (!SetTile(_movie, cell, tile))
                    return false;
            }
            if (!ShowSelection())
                return false;
            _portraits?.SetPage(_shortcuts, first, count);
            return true;
        }

        private bool ShowSelection()
        {
            if (!Begin(_movie, "DISPLAY_VIEW"))
                return false;
            AddInt(HomeView);
            AddInt(_selected % PageSize);
            End();
            return true;
        }

        private static bool ClearTiles(int movie)
        {
            if (!Begin(movie, "SET_DATA_SLOT_EMPTY"))
                return false;
            AddInt(HomeView);
            End();
            return true;
        }

        private static bool SetTile(int movie, int cell, HomeTile tile)
        {
            if (!Begin(movie, "SET_DATA_SLOT"))
                return false;

            AddInt(HomeView);
            AddInt(cell);
            AddInt(tile.Icon);
            AddInt(tile.Badge);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING,
                tile.IsGxtLabel && !string.IsNullOrEmpty(tile.Label) ? tile.Label : "CELL_2000");
            if (!tile.IsGxtLabel || string.IsNullOrEmpty(tile.Label))
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, tile.Label);
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
            AddInt(tile.Opacity);
            End();
            return true;
        }

        private static bool Begin(int movie, string method) =>
            Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, method);

        private static void AddInt(int value) => Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, value);
        private static void End() => Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        private static bool Pressed(Control control) => JailbreakPhonebook.ControlPressed((int)control);
    }
}
