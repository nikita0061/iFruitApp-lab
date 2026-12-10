using System;
using System.Collections.Generic;
using System.Globalization;
using GTA;
using GTA.Native;

namespace iFruitAppLab
{
    internal sealed class PhoneGridPage
    {
        internal const int Columns = 3;
        private const int Rows = 3;
        private const int PageSize = Columns * Rows;
        private const int MaxLabelLength = 28;
        private readonly JailbreakPhonebook _phone;
        private readonly IReadOnlyList<Shortcut> _shortcuts;
        private readonly LabSettings _settings;
        private readonly HashSet<string> _requestedPictures = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private int _renderId;
        private int _defaultRenderId;
        private int _selected;

        internal PhoneGridPage(JailbreakPhonebook phone, IReadOnlyList<Shortcut> shortcuts, LabSettings settings)
        {
            _phone = phone;
            _shortcuts = shortcuts;
            _settings = settings;
        }

        internal bool TryOpen()
        {
            // This native writes the render ID to an output buffer.
            // ScriptHookVDotNet rejects a boxed int as an initial value.
            using (var returnValue = new OutputArgument())
            {
                Function.Call(Hash.GET_MOBILE_PHONE_RENDER_ID, returnValue);
                _renderId = returnValue.GetResult<int>();
            }

            _defaultRenderId = Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID);
            if (_renderId <= 0 || _renderId == _defaultRenderId)
                return false;

            _selected = 0;
            PreparePictures();
            return true;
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

            if (Pressed(Control.PhoneLeft))
            {
                if (column > 0)
                    next--;
                else if (page > 0)
                    next = first - PageSize + row * Columns + Columns - 1;
                else
                    returnToHome = true;
            }
            else if (Pressed(Control.PhoneRight))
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

            _selected = next;
            if (next / PageSize != page)
                PreparePictures();

            Draw();
            return null;
        }

        internal void Draw()
        {
            int page = _selected / PageSize;
            int first = page * PageSize;
            int count = Math.Min(PageSize, _shortcuts.Count - first);
            int pages = (_shortcuts.Count - 1) / PageSize + 1;
            Function.Call(Hash.SET_TEXT_RENDER_ID, _renderId);
            try
            {
                // The native phone movie draws at order 4. Render this page
                // above it on the phone texture itself, leaving its home
                // screen data and all native app registrations intact.
                Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 5);
                Rect(0.5f, 0.5f, 1f, 1f, 15, 25, 39);
                Rect(0.5f, 0.08f, 1f, 0.16f, 28, 43, 62);
                Text(pages == 1 ? "Apps" : $"Apps {page + 1}/{pages}", 0.5f, 0.035f, 0.40f);

                for (int cell = 0; cell < count; cell++)
                {
                    int index = first + cell;
                    DrawTile(_shortcuts[index], cell, index == _selected);
                }

                Text(TileLabel(_shortcuts[_selected].Name), 0.5f, 0.805f, 0.33f);
                Rect(0.5f, 0.95f, 1f, 0.10f, 28, 43, 62);
                if (_settings.UsePhoneSoftKey)
                    Text("Liste", 0.17f, 0.92f, 0.27f);
                Text("Öffnen", 0.5f, 0.92f, 0.27f);
                Text("Zurück", 0.83f, 0.92f, 0.27f);
            }
            finally
            {
                Function.Call(Hash.SET_TEXT_CENTRE, false);
                Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 0);
                Function.Call(Hash.SET_TEXT_RENDER_ID, _defaultRenderId);
            }
        }

        internal void Close()
        {
            foreach (string picture in _requestedPictures)
                ReleasePicture(picture);
            _requestedPictures.Clear();
        }

        private void PreparePictures()
        {
            int first = _selected / PageSize * PageSize;
            int end = Math.Min(first + PageSize, _shortcuts.Count);
            var visible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int index = first; index < end; index++)
            {
                string picture = _shortcuts[index].Icon;
                if (string.IsNullOrEmpty(picture) || !visible.Add(picture) || IsTextureLoaded(picture))
                    continue;

                if (_requestedPictures.Add(picture))
                    Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, picture, false);
            }

            foreach (string picture in _requestedPictures)
            {
                if (!visible.Contains(picture))
                    ReleasePicture(picture);
            }
            _requestedPictures.IntersectWith(visible);
        }

        private static void DrawTile(Shortcut shortcut, int cell, bool selected)
        {
            float x = 0.20f + (cell % Columns) * 0.30f;
            float y = 0.28f + (cell / Columns) * 0.205f;
            if (selected)
                Rect(x, y, 0.276f, 0.176f, 117, 204, 255);

            Rect(x, y, 0.25f, 0.15f, 45, 70, 91);
            if (!string.IsNullOrEmpty(shortcut.Icon) && IsTextureLoaded(shortcut.Icon))
            {
                Function.Call(Hash.DRAW_SPRITE, shortcut.Icon, shortcut.Icon, x, y,
                    0.23f, 0.138f, 0f, 255, 255, 255, 255);
            }
            else
            {
                string initial = StringInfo.GetNextTextElement(shortcut.Name);
                Text(initial, x, y - 0.037f, 0.45f);
            }
        }

        private static string TileLabel(string name)
        {
            if (name.Length <= MaxLabelLength)
                return name;

            int length = char.IsHighSurrogate(name[MaxLabelLength - 1]) ? MaxLabelLength - 1 : MaxLabelLength;
            return name.Substring(0, length) + "…";
        }

        private static void Rect(float x, float y, float width, float height, int red, int green, int blue) =>
            Function.Call(Hash.DRAW_RECT, x, y, width, height, red, green, blue, 255, false);

        private static void Text(string text, float x, float y, float scale)
        {
            Function.Call(Hash.SET_TEXT_FONT, 0);
            Function.Call(Hash.SET_TEXT_SCALE, 0f, scale);
            Function.Call(Hash.SET_TEXT_COLOUR, 248, 251, 255, 255);
            Function.Call(Hash.SET_TEXT_CENTRE, true);
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_TEXT, "CELL_2000");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_TEXT, x, y, 0);
        }

        private static bool IsTextureLoaded(string picture) =>
            Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, picture);

        private static void ReleasePicture(string picture) =>
            Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, picture);

        private static bool Pressed(Control control) => JailbreakPhonebook.ControlPressed((int)control);
    }
}
