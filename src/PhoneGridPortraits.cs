using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using GTA;
using GTA.Math;
using GTA.Native;
using iFruitJailbreak;

namespace iFruitAppLab
{
    internal sealed class PhoneGridPortraits
    {
        private const Hash DrawSpriteWithUv = (Hash)0x95812F9B26074726UL;
        private const float TileWidth = 0.205f;
        private const float TileHeight = 0.155f;
        private const int CheckIntervalMs = 250;
        private static readonly string LogPath = Path.Combine("scripts", "iFruitAppLab.Portraits.log");
        private readonly int _columns;
        private readonly string[] _tiles;
        private readonly Dictionary<string, Picture> _pictures =
            new Dictionary<string, Picture>(StringComparer.OrdinalIgnoreCase);
        private int _first;
        private int _count;
        private int _target = -1;
        private int _defaultTarget = -1;
        private bool _canDraw;
        private int _nextTargetCheck;
        private int _nextPictureCheck;
        private int _lastReadyCount = -1;
        private int _readyCells;

        internal PhoneGridPortraits(int pageSize, int columns)
        {
            _tiles = new string[pageSize];
            _columns = columns;
        }

        internal void CaptureTarget()
        {
            // SHVDN 3.6 does not accept a boxed int in OutputArgument's
            // initializer. A typed buffer also distinguishes an unwritten ID
            // from zero, which Rockstar's phone script accepts.
            IntPtr output = Marshal.AllocHGlobal(sizeof(int));
            int target;
            try
            {
                Marshal.WriteInt32(output, -1);
                Function.Call(Hash.GET_MOBILE_PHONE_RENDER_ID, output);
                target = Marshal.ReadInt32(output);
            }
            finally
            {
                Marshal.FreeHGlobal(output);
            }

            int defaultTarget = Function.Call<int>(Hash.GET_DEFAULT_SCRIPT_RENDERTARGET_RENDER_ID);
            _canDraw = target >= 0 && defaultTarget >= 0 && target != defaultTarget;
            if (target != _target || defaultTarget != _defaultTarget || _nextTargetCheck == 0)
                Log($"Phone render ID {target}, default ID {defaultTarget}. " +
                    (_canDraw ? "Phone texture available." : "Keeping native icons."));
            _target = target;
            _defaultTarget = defaultTarget;
            _nextTargetCheck = Game.GameTime + CheckIntervalMs;
        }

        internal void SetPage(IReadOnlyList<Shortcut> shortcuts, int first, int count)
        {
            _first = first;
            _count = count;
            var needed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int cell = 0; cell < count; cell++)
            {
                string icon = shortcuts[first + cell].Icon;
                string name = string.IsNullOrEmpty(icon) ? ContactIcon.Default : icon;
                _tiles[cell] = name;
                if (needed.Add(name) && !_pictures.ContainsKey(name))
                    _pictures.Add(name, new Picture());
            }

            var previous = new List<string>(_pictures.Keys);
            foreach (string name in previous)
            {
                if (needed.Contains(name))
                    continue;

                ReleasePicture(name, _pictures[name]);
                _pictures.Remove(name);
            }
            _nextPictureCheck = Game.GameTime;
            _lastReadyCount = -1;
            _readyCells = 0;
        }

        internal int Refresh()
        {
            int now = Game.GameTime;
            if (now >= _nextTargetCheck)
                CaptureTarget();
            if (!_canDraw)
                return 0;
            if (now >= _nextPictureCheck)
                RefreshPictures(now);
            return _readyCells;
        }

        internal void Draw()
        {
            if (!_canDraw || _readyCells == 0)
                return;

            Function.Call(Hash.SET_TEXT_RENDER_ID, _target);
            try
            {
                Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 5);
                for (int cell = 0; cell < _count; cell++)
                {
                    string name = _tiles[cell];
                    Picture picture = _pictures[name];
                    if (!picture.IsReady)
                        continue;

                    // Normalized coordinates on the phone texture itself.
                    // Keep the GTA wallpaper and its selection border visible.
                    float x = 0.20f + cell % _columns * 0.30f;
                    float y = 0.35f + cell / _columns * 0.22f;
                    if (picture.CropX == 0f && picture.CropY == 0f)
                    {
                        Function.Call(Hash.DRAW_SPRITE, name, name, x, y, TileWidth, TileHeight,
                            0f, 255, 255, 255, 255, false, 0);
                    }
                    else
                    {
                        Function.Call(DrawSpriteWithUv, name, name, x, y, TileWidth, TileHeight,
                            picture.CropX, picture.CropY, 1f - picture.CropX, 1f - picture.CropY,
                            0f, 255, 255, 255, 255, 0);
                    }
                }
            }
            finally
            {
                Function.Call(Hash.SET_SCRIPT_GFX_DRAW_ORDER, 4);
                Function.Call(Hash.SET_TEXT_RENDER_ID, _defaultTarget);
            }
        }

        internal void Close()
        {
            foreach (var entry in _pictures)
                ReleasePicture(entry.Key, entry.Value);
            _pictures.Clear();
            _count = 0;
            _readyCells = 0;
            _nextTargetCheck = 0;
        }

        private void RefreshPictures(int now)
        {
            _nextPictureCheck = now + CheckIntervalMs;
            foreach (var entry in _pictures)
            {
                string name = entry.Key;
                Picture picture = entry.Value;
                if (!Function.Call<bool>(Hash.HAS_STREAMED_TEXTURE_DICT_LOADED, name))
                {
                    picture.IsReady = false;
                    if (!picture.Requested)
                    {
                        Function.Call(Hash.REQUEST_STREAMED_TEXTURE_DICT, name, false);
                        picture.Requested = true;
                    }
                    continue;
                }
                if (picture.IsReady)
                    continue;

                var size = Function.Call<Vector3>(Hash.GET_TEXTURE_RESOLUTION, name, name);
                // GTA reports a 4x4 placeholder for a missing sprite.
                if (size.X <= 4f || size.Y <= 4f)
                    continue;

                picture.CropX = Math.Max(0f, (1f - size.Y / size.X) * 0.5f);
                picture.CropY = Math.Max(0f, (1f - size.X / size.Y) * 0.5f);
                picture.IsReady = true;
            }

            int ready = 0;
            _readyCells = 0;
            for (int cell = 0; cell < _count; cell++)
            {
                if (_pictures[_tiles[cell]].IsReady)
                {
                    _readyCells |= 1 << cell;
                    ready++;
                }
            }

            if (ready != _lastReadyCount)
                Log($"Grid page {_first / _tiles.Length + 1}: {ready}/{_count} portraits ready to draw.");
            _lastReadyCount = ready;
        }

        private static void ReleasePicture(string name, Picture picture)
        {
            if (picture.Requested)
                Function.Call(Hash.SET_STREAMED_TEXTURE_DICT_AS_NO_LONGER_NEEDED, name);
        }

        private static void Log(string message)
        {
            try
            {
                File.AppendAllText(LogPath, $"{DateTime.UtcNow:O} {message}{Environment.NewLine}");
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private sealed class Picture
        {
            internal bool Requested;
            internal bool IsReady;
            internal float CropX;
            internal float CropY;
        }
    }
}
