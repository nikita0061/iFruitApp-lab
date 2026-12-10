# iFruitApp-lab

Heftet Mod-Kontakte als einzelne Apps an den Handy-Startbildschirm von GTA V. Ein Druck auf die App löst den Anruf des verknüpften Kontakts aus. Öffnet die Zielmod bei einem Anruf ein Menü, erscheint es an der gewohnten Stelle.

## Installation

Das fertige ZIP gibt es unter [GitHub Releases](https://github.com/nikita0061/iFruitApp-lab/releases).

1. Installiere für deinen GTA-V-Build passende Versionen von Script Hook V und ScriptHookVDotNet 3. Der Build verwendet die API von ScriptHookVDotNet 3.6.0 und .NET Framework 4.8.
2. Installiere [iFruit Jailbreak](https://github.com/sruckstar/iFruitJailbreak) separat. Nutzt deine Zielmod das originale [iFruitAddon2](https://github.com/Bob74/iFruitAddon2), installiere auch dieses aus seiner eigenen Bezugsquelle.
3. Entpacke den Ordner `scripts` aus dem Build-ZIP ins GTA-V-Hauptverzeichnis. Das ZIP enthält `iFruitAppLab.dll` und die Tastenbelegung.
4. Starte den Story-Modus und öffne am Handy die Kontakte.

Falls du den ersten Prototyp schon installiert hast, stelle `iFruit Jailbreak.dll` und gegebenenfalls `iFruitAddon2.dll` aus deinen ursprünglichen Downloads oder deiner Sicherung wieder her. Die Datei `iFruitAppLab.xml` kannst du behalten. Wenn du von Jailbreaks iFruitAddon2-Kompatibilitätsschicht zum originalen iFruitAddon2 wechselst, entferne die alten Einträge für diese Kontakte aus der XML-Datei und hefte sie im Handy erneut an.

## Bedienung

- Markiere einen Mod-Kontakt und drücke **R3** (rechten Stick eindrücken) oder **F10**. Kehre zum Startbildschirm des Handys zurück und öffne die App mit dem Namen des Kontakts.
- Drücke die Taste beim selben Kontakt erneut, um die Verknüpfung zu entfernen.
- Unter `[Controls]` in `scripts/iFruitAppLab.ini` kannst du `PinKey` ändern. Lade danach die Skripte oder das Spiel neu.

Die Apps werden in `scripts/iFruitAppLab.xml` gespeichert. Ist die Zielmod später deinstalliert, bleibt die App gespeichert und meldet den fehlenden Kontakt. Bei geschlossenem Spiel kannst du den zugehörigen `<contact>`-Eintrag aus der Datei entfernen.

## Kompatibilität

Der Prototyp unterstützt Jailbreak-Kontakte einschließlich virtueller Einträge. Beim separat installierten originalen iFruitAddon2 kann er die Kontakte der zuletzt registrierten Telefoninstanz lesen und über deren öffentliche Methode `Call()` aufrufen. Für ältere iFruitAddon2-Versionen oder andere Telefoninstanzen kann diese Schnittstelle fehlen. Zeigt Jailbreak dabei einen Hinweis auf seine eigene Kompatibilitätsschicht, gilt für den Betrieb mit Bob74s Original die Installation oben.

Jailbreak stellt die App-Kacheln bereit. Für den ausgewählten Kontakt und den Anruf greift der Adapter in iFruitAppLab auf interne Jailbreak-Schnittstellen zu. Referenzstand ist [8cf72f4](https://github.com/sruckstar/iFruitJailbreak/tree/8cf72f486d6a39d39d80c32b5158031cd73c60a1). Ändert ein Update diese Schnittstellen, kann für iFruitAppLab ein Adapter-Update nötig sein. Die Bibliotheken werden aus ihren eigenen Quellen aktualisiert.

Verknüpfungen werden nach Quelle, Kontaktname und Kontaktbild wiedergefunden. Ändert eine Zielmod diese Angaben, hefte den Kontakt erneut an. Identische Kombinationen derselben Quelle werden als mehrdeutig behandelt.

Jailbreak hat sechs App-Slots, die mit anderen Mods geteilt werden. Bei einem vollen Raster können angeheftete Apps einige GTA-Kacheln vorübergehend verdrängen. Die Apps verwenden das Telefonhörer-Symbol. Die Zielmod entscheidet über Anrufannahme, Wartezeit und darüber, wo ihr Menü erscheint.

Die unterstützten GTA-Versionen richten sich nach den App-Einträgen in der Versionsdatenbank von Jailbreak. Die erste Ausführung von Jailbreak kann die passende Datenbank herunterladen.

## Build

Benötigt Python ab Version 3.8 und ein .NET SDK ab Version 8. Übergib die Ordner mit `ScriptHookVDotNet3.dll` und der originalen `iFruit Jailbreak.dll`.

```sh
python build.py --shvdn-dir "Pfad/zu/ScriptHookVDotNet" --jailbreak-dir "Pfad/zu/iFruit Jailbreak"
```

Die DLLs dienen als Build-Referenzen. Das Skript erstellt `artifacts/iFruitApp-lab.zip` mit iFruitAppLab und der README.

Ein Versions-Tag wie `v0.1.0` startet den Release-Build in GitHub Actions. Der Workflow lädt das geprüfte ZIP unter dem zugehörigen GitHub-Release hoch.

## Im Spiel prüfen

1. Einen Jailbreak-Kontakt installieren, der beim Annehmen ein Menü öffnet. Den Kontakt zunächst normal anrufen.
2. Den Kontakt per **F10** anheften und über die neue App anrufen. Das Mod-Menü sollte sich wie beim vorherigen Anruf öffnen. Nach einem Neustart denselben Test mit der gespeicherten App wiederholen.
3. Mit **R3** entfernen und den Startbildschirm erneut öffnen. Die Kachel sollte verschwunden sein. Mit einem zweiten Kontakt sowie mit einem virtuellen Jailbreak-Kontakt wiederholen.
4. Beim Klingeln eines Jailbreak-Kontakts über die Auflegen-Taste abbrechen und die App erneut öffnen. Danach einen regulären GTA-Kontakt über das Telefonbuch anrufen.
5. Den Anruf über die App mit einem Kontakt aus dem separat installierten originalen iFruitAddon2 prüfen.
