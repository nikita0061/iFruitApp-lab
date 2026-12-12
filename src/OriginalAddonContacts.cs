using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace iFruitAppLab
{
    internal sealed class OriginalAddonContacts
    {
        private const BindingFlags InstanceMembers =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly FieldInfo _phone;
        private readonly PropertyInfo _contacts;
        private readonly PropertyInfo _index;
        private readonly PropertyInfo _name;
        private readonly PropertyInfo _icon;
        private readonly PropertyInfo _iconName;
        private readonly MethodInfo _call;

        private OriginalAddonContacts(FieldInfo phone, PropertyInfo contacts, PropertyInfo index,
            PropertyInfo name, PropertyInfo icon, PropertyInfo iconName, MethodInfo call)
        {
            _phone = phone;
            _contacts = contacts;
            _index = index;
            _name = name;
            _icon = icon;
            _iconName = iconName;
            _call = call;
        }

        internal static OriginalAddonContacts Discover()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!string.Equals(assembly.GetName().Name, "iFruitAddon2", StringComparison.OrdinalIgnoreCase))
                    continue;

                var phone = assembly.GetType("iFruitAddon2.CustomiFruit");
                var contact = assembly.GetType("iFruitAddon2.iFruitContact");
                var instance = phone?.GetField("Instance", BindingFlags.Static | BindingFlags.NonPublic);
                var contacts = phone?.GetProperty("Contacts");
                var index = contact?.GetProperty("Index");
                var name = contact?.GetProperty("Name");
                var icon = contact?.GetProperty("Icon");
                var iconName = icon?.PropertyType.GetProperty("Name", InstanceMembers)
                    ?? icon?.PropertyType.BaseType?.GetProperty("Name", InstanceMembers);
                var call = contact?.GetMethod("Call", Type.EmptyTypes);

                if (instance != null && instance.FieldType == phone && contacts != null && index?.PropertyType == typeof(int) &&
                    name?.PropertyType == typeof(string) && iconName?.PropertyType == typeof(string) && call != null)
                    return new OriginalAddonContacts(instance, contacts, index, name, icon, iconName, call);
            }
            return null;
        }

        internal Shortcut AtRow(int row)
        {
            var contacts = CurrentContacts();
            if (contacts == null)
                return null;

            foreach (var contact in contacts)
            {
                if (contact != null && (int)_index.GetValue(contact) == row)
                    return ReadIdentity(contact);
            }
            return null;
        }

        internal IEnumerable<(Shortcut Entry, bool Listed)> RegisteredContacts()
        {
            var contacts = CurrentContacts();
            if (contacts == null)
                yield break;

            foreach (var contact in contacts)
            {
                if (contact == null)
                    continue;

                Shortcut entry = ReadIdentity(contact);
                if (entry != null)
                    yield return (entry, (int)_index.GetValue(contact) >= 0);
            }
        }

        internal object Resolve(Shortcut shortcut)
        {
            var contacts = CurrentContacts();
            if (contacts == null)
                return null;

            object match = null;
            foreach (var contact in contacts)
            {
                if (contact == null || !shortcut.Matches(ReadIdentity(contact)))
                    continue;
                if (match != null)
                    return null;
                match = contact;
            }
            return match;
        }

        internal void Call(object contact) => _call.Invoke(contact, null);

        private IEnumerable CurrentContacts()
        {
            var phone = _phone.GetValue(null);
            return phone == null ? null : _contacts.GetValue(phone) as IEnumerable;
        }

        private Shortcut ReadIdentity(object contact)
        {
            var name = (string)_name.GetValue(contact);
            var icon = _icon.GetValue(contact);
            var iconName = icon == null ? "" : (string)_iconName.GetValue(icon) ?? "";
            return string.IsNullOrEmpty(name) ? null : new Shortcut(name, iconName, ContactSource.Addon2);
        }
    }
}
