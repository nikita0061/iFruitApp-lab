# iFruitApp-lab

Heftet Mod-Kontakte als einzelne Apps an den Handy-Startbildschirm von GTA V. Ein Druck auf die App löst den Anruf des verknüpften Kontakts aus. Öffnet die Zielmod bei einem Anruf ein Menü, erscheint es an der gewohnten Stelle.

## Installation

1. Installiere für deinen GTA-V-Build passende Versionen von Script Hook V und ScriptHookVDotNet 3. Der Build verwendet die API von ScriptHookVDotNet 3.6.0 und .NET Framework 4.8.
2. Entpacke aus dem Build-ZIP den Ordner `scripts` ins GTA-V-Hauptverzeichnis. Die gepatchte `iFruit Jailbreak.dll` enthält die Schnittstelle für die Verknüpfungen. Für iFruitAddon2-Mods gehört auch die mitgelieferte `iFruitAddon2.dll` an die Stelle der Originaldatei. Pro Bibliothek sollte sich eine DLL-Kopie im Ordner `scripts` und seinen Unterordnern befinden.
3. Starte den Story-Modus und öffne am Handy die Kontakte.

## Bedienung

- Markiere einen Mod-Kontakt und drücke **R3** (rechten Stick eindrücken) oder **F10**. Kehre zum Startbildschirm des Handys zurück und öffne die App mit dem Namen des Kontakts.
- Drücke die Taste beim selben Kontakt erneut, um die Verknüpfung zu entfernen.
- Unter `[Controls]` in `scripts/iFruitAppLab.ini` kannst du `PinKey` ändern. Lade danach die Skripte oder das Spiel neu.

Die Apps werden in `scripts/iFruitAppLab.xml` gespeichert. Ist die Zielmod später deinstalliert, bleibt die App gespeichert und meldet den fehlenden Kontakt. Bei geschlossenem Spiel kannst du den zugehörigen `<contact>`-Eintrag aus der Datei entfernen.

## Kompatibilität

Der Prototyp unterstützt sichtbare Kontakte, die über [iFruit Jailbreak](https://github.com/sruckstar/iFruitJailbreak) oder dessen iFruitAddon2-Kompatibilitätsschicht registriert sind, einschließlich virtueller Kontakte. Die Verknüpfung wird nach einem Neustart anhand von Kontaktname und Kontaktbild wiedergefunden. Ändert eine Zielmod diese Angaben, hefte den Kontakt erneut an. Identische Kombinationen werden als mehrdeutig behandelt.

Jailbreak hat sechs App-Slots, die mit anderen Mods geteilt werden. Bei einem vollen Raster können angeheftete Apps einige GTA-Kacheln vorübergehend verdrängen. Die Apps verwenden das Telefonhörer-Symbol. Die Zielmod entscheidet über Anrufannahme, Wartezeit und darüber, wo ihr Menü erscheint.

Die unterstützten GTA-Versionen richten sich nach den App-Einträgen in der Versionsdatenbank von Jailbreak. Die erste Ausführung von Jailbreak kann die passende Datenbank herunterladen.

## Build

Benötigt Git, Python ab Version 3.8 und ein .NET SDK ab Version 8. Übergib den Ordner deiner entpackten ScriptHookVDotNet-Version.

```sh
python build.py --shvdn-dir "Pfad/zum/ScriptHookVDotNet-Ordner"
```

Das Skript holt die festgelegte Revision des Forks in `.deps/`, wendet den Patch an und erstellt `artifacts/iFruitApp-lab.zip`.

## Im Spiel prüfen

1. Einen Kontakt mit iFruitAddon2 installieren, der beim Annehmen ein Menü öffnet. Den Kontakt zunächst normal anrufen.
2. Den Kontakt per **F10** anheften und über die neue App anrufen. Das Mod-Menü sollte sich wie beim vorherigen Anruf öffnen. Nach einem Neustart denselben Test mit der gespeicherten App wiederholen.
3. Mit **R3** entfernen und den Startbildschirm erneut öffnen. Die Kachel sollte verschwunden sein. Mit einem zweiten Kontakt sowie mit einem virtuellen Jailbreak-Kontakt wiederholen.
4. Beim Klingeln über die Auflegen-Taste abbrechen und die App erneut öffnen. Danach einen regulären GTA-Kontakt über das Telefonbuch anrufen.
