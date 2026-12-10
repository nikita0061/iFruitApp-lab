using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using iFruitJailbreak;

namespace iFruitAppLab
{
    internal enum ContactSource { Jailbreak, Addon2 }

    internal sealed class Shortcut
    {
        internal Shortcut(string name, string icon, ContactSource source = ContactSource.Jailbreak)
        {
            Name = name;
            Icon = icon;
            Source = source;
        }

        internal string Name { get; }
        internal string Icon { get; }
        internal ContactSource Source { get; }
        internal PhoneApp App { get; set; }

        internal bool Matches(Shortcut other) =>
            other != null && Source == other.Source && Name == other.Name && Icon == other.Icon;
    }

    internal sealed class ShortcutStore
    {
        private readonly string _path;

        internal ShortcutStore(string path)
        {
            _path = path;
        }

        internal List<Shortcut> Load()
        {
            try
            {
                using (var stream = File.OpenRead(_path))
                using (var reader = XmlReader.Create(stream, new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null
                }))
                {
                    var root = XDocument.Load(reader).Root;
                    if (root == null || root.Name != "shortcuts")
                        throw new InvalidDataException("Expected a shortcuts element.");

                    var shortcuts = new List<Shortcut>();
                    foreach (var item in root.Elements())
                    {
                        var name = (string)item.Attribute("name");
                        var icon = (string)item.Attribute("icon");
                        if (item.Name != "contact" || string.IsNullOrEmpty(name) || icon == null)
                            throw new InvalidDataException("Invalid contact shortcut.");

                        var source = (string)item.Attribute("source") switch
                        {
                            null or "jailbreak" => ContactSource.Jailbreak,
                            "addon2" => ContactSource.Addon2,
                            _ => throw new InvalidDataException("Unknown contact source.")
                        };
                        var shortcut = new Shortcut(name, icon, source);
                        if (!shortcuts.Any(shortcut.Matches))
                            shortcuts.Add(shortcut);
                    }
                    return shortcuts;
                }
            }
            catch (FileNotFoundException)
            {
                return new List<Shortcut>();
            }
        }

        internal void Save(IEnumerable<Shortcut> shortcuts)
        {
            var document = new XDocument(new XElement("shortcuts",
                shortcuts.Select(shortcut => new XElement("contact",
                    new XAttribute("name", shortcut.Name),
                    new XAttribute("icon", shortcut.Icon),
                    shortcut.Source == ContactSource.Addon2 ? new XAttribute("source", "addon2") : null))));

            var temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                document.Save(temporary);
                if (File.Exists(_path))
                    File.Replace(temporary, _path, null);
                else
                    File.Move(temporary, _path);
            }
            finally
            {
                File.Delete(temporary);
            }
        }
    }
}
