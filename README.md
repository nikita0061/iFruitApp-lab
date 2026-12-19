# iFruitApp-lab

Zeigt angeheftete Mod-Kontakte mit ihren Kontaktbildern auf einer zusätzlichen Apps-Seite im Handy von GTA V. Die Seite ist vom Startbildschirm aus erreichbar. Ein Druck auf einen Eintrag löst den Anruf des verknüpften Kontakts aus. Öffnet die Zielmod bei einem Anruf ein Menü, erscheint es an der gewohnten Stelle.

## Installation

Das fertige ZIP gibt es unter [GitHub Releases](https://github.com/nikita0061/iFruitApp-lab/releases).

1. Installiere für deinen GTA-V-Build passende Versionen von Script Hook V und ScriptHookVDotNet 3. Der Build verwendet die API von ScriptHookVDotNet 3.6.0 und .NET Framework 4.8.
2. Installiere [iFruit Jailbreak](https://github.com/sruckstar/iFruitJailbreak) separat. Nutzt deine Zielmod das originale [iFruitAddon2](https://github.com/Bob74/iFruitAddon2), installiere auch dieses aus seiner eigenen Bezugsquelle.
3. Entpacke den Ordner `scripts` aus dem Build-ZIP ins GTA-V-Hauptverzeichnis. Das ZIP enthält `iFruitAppLab.dll` und die Tastenbelegung.
4. Starte den Story-Modus und öffne am Handy die Kontakte.

Falls du den ersten Prototyp schon installiert hast, stelle `iFruit Jailbreak.dll` und gegebenenfalls `iFruitAddon2.dll` aus deinen ursprünglichen Downloads oder deiner Sicherung wieder her. Die Datei `iFruitAppLab.xml` kannst du behalten. Wenn du von Jailbreaks iFruitAddon2-Kompatibilitätsschicht zum originalen iFruitAddon2 wechselst, entferne die alten Einträge für diese Kontakte aus der XML-Datei und hefte sie im Handy erneut an.

Wenn du von v0.1.0 aktualisierst, starte GTA V einmal vollständig neu. Dadurch lädt das Spiel den Startbildschirm ohne die früheren Kacheln neu.

## Bedienung

- Markiere einen Mod-Kontakt und drücke **R3** (rechten Stick eindrücken) oder **F10**. Öffne am Handy-Startbildschirm **Apps** mit dem Öffnen-Hotkey oder über die linke Bildschirmtaste **Apps**. Diese Softkey-Taste nutzt die Tastenbelegung des GTA-Handys.
- Blättere mit **Links/Rechts** oder scrolle mit **Hoch/Runter** beziehungsweise dem Mausrad. Die Seite zeigt bis zu fünf Kontakte mit ihren Bildern und lässt das GTA-Raster für deine normalen Apps frei.
- Wähle einen Eintrag mit der normalen Bestätigungstaste. Mit **Zurück** kommst du zum GTA-Startbildschirm.
- Drücke die Anheften-Taste beim selben Kontakt erneut, um die Verknüpfung zu entfernen. Der Kontakt ist weiterhin über die normale Kontaktliste erreichbar.
- Markiere in der Softkey-Liste **Apps** eine angeheftete Verknüpfung und drücke **R3** (oder die unter `[Controller]` als `PinButton` eingestellte Taste), um sie direkt zu entfernen. Das funktioniert auch nach einer Umbenennung oder Deinstallation der Kontakt-Mod. Mit **Zurück** verlässt du die Liste.

### Im Spiel ausschalten

Drücke im freien Spiel **F11** oder rufe im normalen Telefonbuch den Kontakt **iFruitApp-lab** an. Beim Ausschalten schließt die Mod ihre Ansicht, entfernt ihren Schaltkontakt und stellt ihre Handy-Aktualisierungen ein. Mit der Ausschalttaste schaltest du sie wieder ein. Die Meldung beim Ausschalten nennt dir die Taste. Der Zustand gilt bis zum nächsten Skript- oder Spielstart. Die gespeicherten Verknüpfungen bleiben erhalten.

Für einen Vergleich bei Cletus schalte die Mod vor dem Missionsstart aus. Andere Mods und die von ihnen verwendeten Handy-Bibliotheken laufen dabei weiter.

## Einstellungen

Bearbeite `scripts/iFruitAppLab.ini` und lade danach die Skripte oder das Spiel neu.

| Abschnitt | Einstellung | Standard | Funktion |
| --- | --- | --- | --- |
| `[Keyboard]` | `PinKey` | `F10` | Kontakt anheften oder lösen |
| `[Keyboard]` | `OpenAppsKey` | `F10` | Apps-Seite öffnen oder schließen |
| `[Keyboard]` | `ToggleModKey` | `F11` | iFruitApp-lab im freien Spiel aus- oder einschalten |
| `[Controller]` | `PinButton` | `R3` | Kontakt anheften oder lösen |
| `[Controller]` | `OpenAppsButton` | `R3` | Apps-Seite öffnen oder schließen |
| `[Phone]` | `UsePhoneSoftKey` | `true` | Linke Bildschirmtaste zum Öffnen und Blättern anzeigen und aktivieren |
| `[Phone]` | `UseMouseWheel` | `true` | Apps-Seite mit dem Mausrad scrollen |
| `[Phone]` | `ItemsPerPage` | `5` | 1 bis 5 Kontakte je Seite in der Softkey-Liste |
| `[Phone]` | `EnableHomeGrid` | `true` | Zusätzliche 3×3-Apps-Seiten rechts vom GTA-Startbildschirm |
| `[Phone]` | `EnableGridPortraits` | `true` | Originalbilder der Kontakte auf den Rasterseiten ausprobieren |
| `[Phone]` | `AutoAddModContacts` | `false` | Verfügbare Mod-Kontakte automatisch als Apps anzeigen |
| `[Phone]` | `EnableToggleContact` | `true` | Kontakt zum Ausschalten anzeigen, wenn eine `ToggleModKey`-Taste gesetzt ist |

Für den Controller stehen `R3`, `L3`, `X`, `Y`, `LB`, `RB`, `LT` und `RT` zur Wahl. `None` deaktiviert eine einzelne Belegung. Ein vorhandener `[Controls]`-Eintrag mit `PinKey` gilt als Standard für beide Tastaturfunktionen, bis du sie unter `[Keyboard]` separat festlegst.

### Mod-Kontakte automatisch anzeigen

Setze `AutoAddModContacts=true` unter `[Phone]` und lade die Skripte oder GTA V neu. In der Softkey-Liste und auf den optionalen Rasterseiten erscheinen zuerst deine angehefteten Apps, danach die verfügbaren Kontakte aus iFruit Jailbreak und der erkannten originalen iFruitAddon2-Instanz. Die zusätzlichen Einträge werden alphabetisch sortiert. Kontakte, die eine Mod später anmeldet, erscheinen beim nächsten Öffnen der App-Ansicht.

Die XML speichert deine manuell angehefteten Apps. Löst du eine Anheftung, kann der Kontakt weiterhin unter den automatisch erkannten Apps erscheinen. Mit `AutoAddModContacts=false` zeigt iFruitAppLab wieder deine manuelle Auswahl.

### Zusätzliches 3×3-Raster

Das Raster ist standardmäßig aktiv. Hefte einen Mod-Kontakt an, markiere dann auf dem GTA-Startbildschirm eine Kachel in der rechten Spalte und drücke nochmals **Rechts**. Dahinter stehen deine angehefteten Kontakte in eigenen Seiten mit bis zu neun Kacheln. Blättere am Seitenrand mit **Links/Rechts**. Links am Rand der ersten Seite oder mit **Zurück** kommst du zum GTA-Startbildschirm.

Mit `EnableHomeGrid=false` kannst du die Rasterseiten abschalten. Wenn du eine ältere INI mit diesem Eintrag behältst, setze ihn auf `true`, um das Raster einzuschalten. Lade danach die Skripte oder GTA V neu.

Das Raster verwendet den vorhandenen Handybildschirm mit dem eingestellten GTA-Hintergrund. Auf den Zusatzseiten bleiben freie Plätze leer. Jede Verknüpfung zeigt ihr Kontaktbild, sobald es geladen ist. Rechteckige Bilder werden mittig quadratisch zugeschnitten. Solange das Bild lädt oder falls es fehlt, zeigt die betreffende Kachel das GTA-Telefonsymbol. Der linke Softkey **Apps** öffnet die Liste mit den Kontaktbildern. Beide Ansichten verwenden dieselben Verknüpfungen.

Falls im Raster weiterhin GTA-Symbole erscheinen oder die Bilder verrutschen, schick einen Screenshot und `scripts/iFruitAppLab.Portraits.log`. Das Log enthält die IDs der Zeichenflächen und die Anzahl der zum Zeichnen verfügbaren Bilder pro Seite.

## Verknüpfungen zurücksetzen

`scripts/iFruitAppLab.xml` enthält die angehefteten Kontakte samt Quelle, Name und Bild. Beende GTA V und lösche diese XML-Datei, um iFruitAppLab beim nächsten Start mit einer leeren Liste zu laden. Beim nächsten Anheften legt der Mod die Datei neu an. Die INI verwaltet deine Einstellungen separat. Angerufene Mods verwalten ihre eigenen Änderungen.

Für einen einzelnen Kontakt kannst du bei geschlossenem Spiel den zugehörigen `<contact>`-Eintrag aus der Datei entfernen. Ist eine Zielmod deinstalliert, meldet eine vorhandene Verknüpfung den fehlenden Kontakt.

## Kompatibilität

Während GTA V eine Mission als aktiv meldet, pausiert iFruitApp-lab. Nach der Mission sind die Apps-Liste, das Raster und die Anheften-Taste wieder verfügbar.

iFruitApp-lab unterstützt Jailbreak-Kontakte einschließlich virtueller Einträge. Beim separat installierten originalen iFruitAddon2 kann iFruitApp-lab die Kontakte der zuletzt registrierten Telefoninstanz lesen und über deren öffentliche Methode `Call()` aufrufen. Für ältere iFruitAddon2-Versionen oder andere Telefoninstanzen kann diese Schnittstelle fehlen. Zeigt Jailbreak dabei einen Hinweis auf seine eigene Kompatibilitätsschicht, gilt für den Betrieb mit Bob74s Original die Installation oben.

Für die Kontaktbilder verwendet iFruitAppLab dieselbe Ansicht wie das GTA-Telefonbuch. Für den ausgewählten Kontakt und den Anruf greift der Adapter auf Jailbreak-Schnittstellen zu. Referenzstand ist [8cf72f4](https://github.com/sruckstar/iFruitJailbreak/tree/8cf72f486d6a39d39d80c32b5158031cd73c60a1). Ändert ein Update diese Schnittstellen, kann für iFruitAppLab ein Adapter-Update nötig sein. Die Bibliotheken werden aus ihren eigenen Quellen aktualisiert.

Verknüpfungen werden nach Quelle, Kontaktname und Kontaktbild wiedergefunden. Ändert eine Zielmod diese Angaben, hefte den Kontakt erneut an. Identische Kombinationen derselben Quelle werden als mehrdeutig behandelt.

Die Zielmod entscheidet über Anrufannahme, Wartezeit und darüber, wo ihr Menü erscheint.

Die unterstützten GTA-Versionen richten sich nach der Versionsdatenbank von Jailbreak. Die erste Ausführung von Jailbreak kann die passende Datenbank herunterladen.

## Build

Benötigt Python ab Version 3.8 und ein .NET SDK ab Version 8. Übergib die Ordner mit `ScriptHookVDotNet3.dll` und der originalen `iFruit Jailbreak.dll`.

```sh
python build.py --shvdn-dir "Pfad/zu/ScriptHookVDotNet" --jailbreak-dir "Pfad/zu/iFruit Jailbreak"
```

Die DLLs dienen als Build-Referenzen. Das Skript erstellt `artifacts/iFruitApp-lab.zip` mit iFruitAppLab und der README.

Ein Versions-Tag wie `v0.4.0` startet den Release-Build in GitHub Actions. Ein Push auf `release/v0.4.0` kann denselben Build starten und legt den Tag beim Veröffentlichen an. Der Workflow lädt das geprüfte ZIP unter dem zugehörigen GitHub-Release hoch.

## Im Spiel prüfen

1. Einen Jailbreak-Kontakt installieren, der beim Annehmen ein Menü öffnet. Den Kontakt zunächst normal anrufen.
2. Den Kontakt per **F10** anheften. Am Startbildschirm **Apps** öffnen und das Kontaktbild sowie den Anruf prüfen. Danach den Test nach einem Neustart wiederholen.
3. Mindestens sechs Kontakte anheften. Vorwärts und zurück blättern und prüfen, ob alle GTA-Apps weiterhin auf dem Startbildschirm erscheinen.
4. Einen angehefteten Kontakt im Telefonbuch mit **R3** entfernen. Die Apps-Seite erneut öffnen und sowohl den benachbarten Eintrag als auch die normale Zurück-Taste prüfen.
5. Beim Klingeln eines Jailbreak-Kontakts über die Auflegen-Taste abbrechen und die App erneut öffnen. Danach einen regulären GTA-Kontakt über das Telefonbuch anrufen.
6. Den Anruf über die Apps-Seite mit einem virtuellen Jailbreak-Kontakt und mit einem Kontakt aus dem separat installierten Original-iFruitAddon2 prüfen.
