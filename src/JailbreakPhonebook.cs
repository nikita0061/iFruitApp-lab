using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using GTA;
using GTA.Native;
using iFruitJailbreak;

namespace iFruitAppLab
{
    // The upstream library exposes app registration, but has no public phonebook
    // cursor or outgoing-call API. Keep its version-specific bindings here.
    internal sealed class JailbreakPhonebook
    {
        private const BindingFlags StaticMembers =
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const int FrontendInputGroup = 2;
        private const int NativeContactsApp = 0;
        private readonly Type _memory = typeof(appContacts).Assembly.GetType("iFruitJailbreak.GtaMemory", true);
        private readonly int _phoneState;
        private readonly int _contactListState;
        private readonly int _homeState;
        private readonly int _phoneAwayState;
        private readonly int _dialingState;
        private readonly int _inCallState;
        private readonly int _phoneOwner;
        private readonly int _movie;
        private readonly int _incoming;
        private readonly int _callee;
        private readonly int _flags;
        private readonly int _flags2;
        private readonly int _listModeMask;
        private readonly int _specialModeMask;
        private readonly int _debounce;
        private readonly int _select;
        private readonly int _back;
        private readonly int _pageKey;
        private readonly int _homeLeft;
        private readonly int _homeRight;
        private readonly int _gridSelection;
        private readonly int _appLoadingMask;
        private readonly int _selectedApp;
        private readonly int _nativeAppThread;
        private readonly int _rowMap;
        private readonly int _rowCount;
        private readonly int _maxOwners;
        private readonly int _listed;
        private readonly int _contactsScript = Game.GenerateHash("appcontacts");
        private readonly IDictionary _slots;
        private readonly IDictionary _virtualContacts;
        private readonly IDictionary _registeredApps;
        private readonly Func<int, int, int> _appSlotField;
        private readonly int _appSlots;
        private readonly int _appScriptHashOffset;
        private readonly int _appPositionOffset;
        private readonly int _appNameOffset;
        private readonly int _appIconOffset;
        private readonly int _appLabelCapacity;
        private readonly int _smsArray;
        private readonly int _smsSlotSize;
        private readonly int _emailUnread;
        private readonly Func<int, int> _appGridMap;
        private readonly Func<int, int> _appGridUsed;
        private readonly int _hiddenAppPosition;
        private readonly int _legacyScriptHash;
        private readonly Func<int, int> _virtualAtRow = Bind<Func<int, int>>("VirtualAtRow");
        private readonly Func<List<int>> _visibleVirtual = Bind<Func<List<int>>>("VisibleVirtualContacts");
        private readonly Func<int, int, int> _readPresence = Bind<Func<int, int, int>>("ReadPresence");
        private readonly Func<bool> _navigationPressed = Bind<Func<bool>>("NavigationJustPressed");
        private readonly Func<bool> _callLockAllows = Bind<Func<bool>>("CallLockAllows");
        private readonly Func<int, bool, bool> _startVirtualCall = Bind<Func<int, bool, bool>>("StartVirtualCall");
        private readonly Action _raisePhone = Bind<Action>("RaisePhoneToEar");
        private readonly Func<int> _activeCall;
        private int _query;
        private int _queryFrame;
        private int _queryMovie;
        private int _shortcutContact = -1;
        private int _shortcutCallee = -1;
        private int _toggleContact = -1;
        private bool _toggleContactAttempted;

        internal JailbreakPhonebook()
        {
            _phoneState = Index("PhoneStateGlobal");
            _contactListState = Index("PhoneStateContactList");
            _homeState = Index("PhoneStateHomeScreenVisible");
            _phoneAwayState = Index("PhoneStateHomeScreen");
            _dialingState = Index("PhoneStateDialing");
            _inCallState = Index("PhoneStateInCall");
            _phoneOwner = Index("PhoneOwnerIndex");
            _movie = Index("PhoneScaleformHandleGlobal");
            _incoming = Index("IncomingCallFlagGlobal");
            _callee = Index("ContactInvolvedInCallGlobal");
            _flags = Index("CellphoneFlagsGlobal");
            _flags2 = Index("CellphoneFlags2Global");
            _listModeMask = (1 << Index("ContactPickModeBit")) | (1 << Index("ContactListAltInputBit"));
            _specialModeMask = 1 << Index("ContactListSpecialModeBit");
            _debounce = Index("PhoneInputDebounceGlobal");
            _select = Index("PhoneSelectControlGlobal");
            _back = Index("PhoneBackControlGlobal");
            // Same field as Global_21621 in the Legacy flashhand page handler.
            _pageKey = _phoneOwner - 28;
            _homeLeft = Index("PhoneListPageUpControlGlobal");
            _homeRight = Index("PhoneListPageDownControlGlobal");
            _gridSelection = Index("AppGridSelectionGlobal");
            _appLoadingMask = 1 << Index("AppLoadingBit");
            _selectedApp = Index("SelectedAppGlobal");
            _nativeAppThread = _phoneOwner - 2;
            _rowMap = Index("ContactListRowMapBase");
            _rowCount = Index("ContactListRowCount");
            _maxOwners = Index("MaxPhoneOwners");
            _listed = Index("PhonebookListed");
            _slots = (IDictionary)ReadField(typeof(appContacts), "_slotInfo");
            _virtualContacts = (IDictionary)ReadField(typeof(appContacts), "_virtual");
            if (appHome.Supported)
            {
                _registeredApps = (IDictionary)ReadField(typeof(appHome), "_apps");
                _appSlotField = Bind<Func<int, int, int>>(_memory, "AppSlotField");
                _appSlots = Index("AppSlotCount");
                _appScriptHashOffset = Index("AppSlotScriptHashOffset");
                _appPositionOffset = Index("AppSlotPositionOffset");
                _appNameOffset = Index("AppSlotNameOffset");
                _appIconOffset = Index("AppSlotIconOffset");
                _appLabelCapacity = Index("AppSlotLabelCapacity");
                _appGridMap = Bind<Func<int, int>>(_memory, "AppGridMap");
                _appGridUsed = Bind<Func<int, int>>(_memory, "AppGridUsed");
                _smsArray = Index("ArrayBase");
                _smsSlotSize = Index("SlotSize");
                _emailUnread = Index("EmailUnreadCountBase");
                _hiddenAppPosition = Index("AppPositionHidden");
                _legacyScriptHash = Game.GenerateHash("ifruit_jb_app");
            }
            var getter = typeof(appContacts).GetProperty("ActiveCallSlot", StaticMembers)?.GetGetMethod(true);
            _activeCall = getter?.CreateDelegate(typeof(Func<int>)) as Func<int>
                ?? throw new MissingMemberException(typeof(appContacts).FullName, "ActiveCallSlot");
        }

        internal bool IsBrowsing => Read(_phoneState) == _contactListState && NormalPhoneMode() && HasNativeContacts;
        internal bool HasNativeContacts =>
            Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, _contactsScript) > 0;

        internal int Movie => Read(_movie);
        internal bool IsHome => Read(_phoneState) == _homeState;
        internal bool IsShortcutPage => Read(_phoneState) == _contactListState &&
            Read(_selectedApp) == NativeContactsApp && (Read(_flags) & _appLoadingMask) == 0;
        internal bool SelectPressed => ControlPressed(Read(_select));
        internal bool BackPressed => ControlPressed(Read(_back));
        internal bool PagePressed => ControlPressed(Read(_pageKey));
        internal bool HomeLeftPressed => PhoneDirectionPressed(Control.PhoneLeft, _homeLeft);
        internal bool HomeRightPressed => PhoneDirectionPressed(Control.PhoneRight, _homeRight);

        private static bool PhoneDirectionPressed(Control fallback, int nativeControlIndex)
        {
            int control = Read(nativeControlIndex);
            return ControlPressed((int)fallback) || (control > 0 && ControlPressed(control));
        }
        internal bool HasNativePageKey => (Read(_flags) & (1 << 17)) != 0;
        internal bool HasNativeApp => Function.Call<bool>(Hash.IS_THREAD_ACTIVE, Read(_nativeAppThread));
        internal bool CanShowShortcutPage => NormalPhoneMode() && (Read(_flags) & _appLoadingMask) == 0;
        internal bool CanEnterShortcutPage => IsHome && Movie != 0 && !HasNativePageKey &&
            CanShowShortcutPage && !HasNativeApp && Read(_debounce) == 0 &&
            !SelectPressed && !BackPressed && AllowsInput();
        internal int GridSelection => Math.Max(0, Math.Min(Read(_gridSelection), 8));
        internal bool CanRestoreHomeGrid => _appSlotField != null;

        internal bool TryReadHomeTile(int cell, out HomeTile tile)
        {
            tile = default;
            if (!CanRestoreHomeGrid || Read(_appGridUsed(cell)) == 0)
                return false;

            int app = Read(_appGridMap(cell));
            if (app < 0 || app >= _appSlots)
                return false;

            int icon = Read(_appSlotField(app, _appIconOffset));
            if (icon <= 0)
                return false;

            if (_registeredApps[app] is PhoneApp custom)
            {
                tile = new HomeTile(icon, 0, custom.Name, 255, isGxtLabel: false);
                return true;
            }

            string label = ReadAppLabel(app);
            int opacity = HomeTileOpacity(app, label);
            tile = new HomeTile(icon, UnreadBadge(app), label, opacity, isGxtLabel: true);
            return true;
        }

        private string ReadAppLabel(int app)
        {
            IntPtr address = GlobalVariable.Get(_appSlotField(app, _appNameOffset)).MemoryAddress;
            if (address == IntPtr.Zero)
                return "";

            string label = Marshal.PtrToStringAnsi(address, _appLabelCapacity);
            int terminator = label.IndexOf('\0');
            return terminator >= 0 ? label.Substring(0, terminator) : label;
        }

        private int UnreadBadge(int app)
        {
            int owner = Read(_phoneOwner);
            if (owner < 0 || owner > 2)
                return 0;

            if (app == 7) // Email
                return Math.Max(0, Read(_emailUnread + owner));
            if (app != 1) // Text messages
                return 0;

            int unread = 0;
            // Same inbox counters as GTA's story-mode home screen.
            for (int i = 0; i < 35; i++)
            {
                int message = _smsArray + i * _smsSlotSize;
                if (Read(message + 24) != 0 && Read(message + 28) == 0 &&
                    Read(message + 100 + owner) == 1)
                    unread++;
            }
            return unread;
        }

        private int HomeTileOpacity(int app, string label)
        {
            int flags = Read(_flags2);
            if (app == 8 || (app == 3 && (flags & (1 << 3)) != 0) ||
                ((app == 2 || (app == 24 && label == "CELL_BENWEB")) && (flags & (1 << 6)) != 0))
                return 42;
            if (app == 20) // Story-mode quick save
                return Read(_flags + 6) == 42 ? 42 : 255;
            return 255;
        }

        internal void EnterShortcutPage()
        {
            // A top-level screen retains GTA's own Back handling as a
            // fallback. The native app ID keeps Jailbreak's app dispatcher
            // idle, and no script is requested for this screen.
            Write(_selectedApp, NativeContactsApp);
            Write(_phoneState, _contactListState);
        }

        internal void PutPhoneAway() => Write(_phoneState, _phoneAwayState);

        internal void ConsumeHomeLeft()
        {
            int control = Read(_homeLeft);
            if (control > 0 && control <= 400)
                Function.Call(Hash.DISABLE_CONTROL_ACTION, FrontendInputGroup, control, true);
        }

        internal void ReturnFromShortcutPage(int gridSelection, bool consumeInput)
        {
            if (consumeInput)
                Write(_debounce, 1);
            Write(_gridSelection, gridSelection);
            Write(_phoneState, _homeState);
        }

        internal bool CanCallFromHome => IsHome && Movie != 0 &&
            _activeCall() < 0 && NormalPhoneMode() && _callLockAllows() && AllowsInput() &&
            !Function.Call<bool>(Hash.IS_PLAYER_CLIMBING, Game.Player.Handle);

        internal void CaptureSelection()
        {
            int movie = Read(_movie);
            if (movie == 0 || !SelectionInputIsClear() ||
                !Function.Call<bool>(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, movie, "GET_CURRENT_SELECTION"))
                return;

            _query = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
            _queryFrame = Function.Call<int>(Hash.GET_FRAME_COUNT);
            _queryMovie = movie;
        }

        internal bool TakeSelection(out int row)
        {
            row = -1;
            if (_query == 0)
                return false;

            int frame = Function.Call<int>(Hash.GET_FRAME_COUNT);
            if (!IsBrowsing || !SelectionInputIsClear() || Read(_movie) != _queryMovie || frame - _queryFrame > 30)
            {
                _query = 0;
                return false;
            }

            if (frame == _queryFrame || !Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, _query))
                return false;

            row = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, _query);
            _query = 0;
            return row >= 0;
        }

        internal void CancelSelection() => _query = 0;

        internal Shortcut AtRow(int row)
        {
            int contact = _virtualAtRow(row);
            if (contact < 0 && row >= 0 && row < _rowCount)
                contact = Read(_rowMap + 1 + row);

            return IsListed(contact) ? ReadIdentity(contact) : null;
        }

        internal IEnumerable<(Shortcut Entry, bool Listed)> RegisteredContacts()
        {
            int owner = Read(_phoneOwner);
            if (owner < 0 || owner >= _maxOwners)
                yield break;

            foreach (int slot in _slots.Keys)
            {
                if (slot != _toggleContact)
                    yield return (ReadIdentity(slot), _readPresence(slot, owner) == _listed);
            }

            var listedVirtual = appContacts.UseVirtualContacts ? new HashSet<int>(_visibleVirtual()) : null;
            foreach (int id in _virtualContacts.Keys)
            {
                if (id != _toggleContact)
                    yield return (ReadIdentity(id), listedVirtual?.Contains(id) == true);
            }
        }

        internal int Resolve(Shortcut shortcut)
        {
            int match = -1;
            foreach (IDictionary registry in new[] { _slots, _virtualContacts })
            {
                foreach (int contact in registry.Keys)
                {
                    if (contact == _toggleContact || appContacts.GetContactName(contact) != shortcut.Name ||
                        appContacts.GetContactIcon(contact) != shortcut.Icon)
                        continue;

                    if (match >= 0)
                        return -1;
                    match = contact;
                }
            }
            return IsListed(match) ? match : -1;
        }

        private static Shortcut ReadIdentity(int contact) =>
            new Shortcut(appContacts.GetContactName(contact), appContacts.GetContactIcon(contact));

        internal void TryRegisterToggleContact()
        {
            if (_toggleContactAttempted || !IsHome || !CanShowShortcutPage || HasNativeApp)
                return;

            _toggleContactAttempted = true;
            try
            {
                _toggleContact = appContacts.AddContact("iFruitApp-lab", ContactIcon.SocialClub);
            }
            catch (InvalidOperationException)
            {
                // A full Jailbreak contact pool still leaves the keyboard switch available.
                return;
            }
            appContacts.SetDialTimeout(_toggleContact, 0);
        }

        internal bool ToggleContactAnswered() => _toggleContact >= 0 && appContacts.JustConnected(_toggleContact);

        internal void RemoveToggleContact(bool duringMission = false)
        {
            _toggleContactAttempted = false;
            if (_toggleContact < 0)
                return;

            if (_activeCall() == _toggleContact)
            {
                // Removing an active contact also changes the phone's call state.
                if (duringMission)
                    return;
                if (Read(_phoneState) == _inCallState && NormalPhoneMode())
                    appContacts.EndCall();
            }

            appContacts.RemoveContact(_toggleContact);
            _toggleContact = -1;
        }

        internal bool TryCall(int contact)
        {
            if (!CanCallFromHome || !IsListed(contact))
                return false;

            if (appContacts.IsVirtualContact(contact))
            {
                if (!_startVirtualCall(contact, true))
                    return false;
            }
            else
            {
                Write(_callee, contact);
                Write(_debounce, 1);
                _raisePhone();
                Write(_phoneState, _dialingState);
                appContacts.Update();
            }

            _shortcutContact = contact;
            _shortcutCallee = Read(_callee);
            return true;
        }

        internal void Update()
        {
            RecoverOrphanedApp();
            if (_shortcutContact >= 0)
            {
                if (!OwnsShortcutCall())
                    _shortcutContact = -1;
                else if (Read(_debounce) == 0 && ControlPressed(Read(_back)) && AllowsInput())
                {
                    Write(_debounce, 1);
                    Stop();
                }
            }
            appContacts.Update();
        }

        // v0.1.0 registered individual tiles. If the movie or app table
        // survived a script reload, a removed tile can still ask GTA to load
        // Jailbreak's placeholder script. Only handle slots with no owner.
        private void RecoverOrphanedApp()
        {
            if (_registeredApps == null || Read(_phoneState) != _contactListState)
                return;

            int flags = Read(_flags);
            if ((flags & _appLoadingMask) == 0)
                return;

            int slot = Read(_selectedApp);
            if (slot < 0 || slot >= _appSlots || _registeredApps.Contains(slot) ||
                Read(_appSlotField(slot, _appScriptHashOffset)) != _legacyScriptHash)
                return;

            Write(_appSlotField(slot, _appPositionOffset), _hiddenAppPosition);
            Write(_flags, flags & ~_appLoadingMask);
            PutPhoneAway();
        }

        internal void Stop()
        {
            if (OwnsShortcutCall())
                appContacts.EndCall();
            _shortcutContact = -1;
        }

        internal static bool AllowsInput()
        {
            return !Function.Call<bool>(Hash.IS_PAUSE_MENU_ACTIVE) &&
                !Function.Call<bool>(Hash.IS_WARNING_MESSAGE_ACTIVE) &&
                Function.Call<int>(Hash.UPDATE_ONSCREEN_KEYBOARD) != 0;
        }

        private bool OwnsShortcutCall()
        {
            return _shortcutContact >= 0 && _activeCall() == _shortcutContact &&
                Read(_phoneState) == _inCallState && Read(_incoming) == 0 && Read(_callee) == _shortcutCallee;
        }

        private bool IsListed(int contact)
        {
            int owner = Read(_phoneOwner);
            if (contact == _toggleContact || owner < 0 || owner >= _maxOwners)
                return false;
            if (appContacts.IsVirtualContact(contact))
                return appContacts.UseVirtualContacts && _visibleVirtual().Contains(contact);
            return _slots.Contains(contact) && _readPresence(contact, owner) == _listed;
        }

        private bool SelectionInputIsClear()
        {
            return AllowsInput() && !_navigationPressed() &&
                !ControlPressed(Read(_select)) && !ControlPressed(Read(_back));
        }

        private bool NormalPhoneMode()
        {
            return (Read(_flags) & _listModeMask) == 0 &&
                (Read(_flags2) & _specialModeMask) == 0 && Read(_incoming) == 0;
        }

        internal static bool ControlPressed(int id)
        {
            return id >= 0 && id <= 400 &&
                (Function.Call<bool>(Hash.IS_CONTROL_JUST_PRESSED, FrontendInputGroup, id) ||
                 Function.Call<bool>(Hash.IS_DISABLED_CONTROL_JUST_PRESSED, FrontendInputGroup, id));
        }

        private int Index(string name) => (int)ReadField(_memory, name);

        private static object ReadField(Type type, string name)
        {
            var field = type.GetField(name, StaticMembers) ?? throw new MissingFieldException(type.FullName, name);
            return field.GetValue(null);
        }

        private static T Bind<T>(string name) where T : Delegate => Bind<T>(typeof(appContacts), name);

        private static T Bind<T>(Type type, string name) where T : Delegate
        {
            var method = type.GetMethod(name, StaticMembers)
                ?? throw new MissingMethodException(type.FullName, name);
            return (T)method.CreateDelegate(typeof(T));
        }

        private static int Read(int index) => GlobalVariable.Get(index).Read<int>();
        private static void Write(int index, int value) => GlobalVariable.Get(index).Write(value);
    }
}
