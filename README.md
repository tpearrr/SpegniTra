<div align="center">
  <img src="assets/icon-preview.png" alt="SpegniTra" width="96" />
  <h1>SpegniTra</h1>
  <p>App desktop moderna e leggera per Windows e Mac per programmare spegnimento, riavvio e gestione dell'alimentazione del PC.</p>
  <p>
    <a href="https://github.com/tpearrr/SpegniTra/releases/latest/download/SpegniTra.exe">
      <strong>⬇ Scarica per Windows (v1.0.0)</strong>
    </a>
    &nbsp;·&nbsp;
    <a href="https://github.com/tpearrr/SpegniTra/releases/download/mac-v1.0.0/SpegniTra-Mac.zip">
      <strong>⬇ Scarica per Mac (v1.0.0 beta)</strong>
    </a>
    &nbsp;·&nbsp;
    <a href="https://github.com/tpearrr/SpegniTra/releases">Tutte le release</a>
  </p>
</div>

---

## Download rapido

### Windows

Scarica direttamente l'eseguibile standalone (~203 KB, nessuna installazione richiesta, nessuna dipendenza esterna):

- **Download diretto:** https://github.com/tpearrr/SpegniTra/releases/latest/download/SpegniTra.exe

> Requisiti: **Windows 10 / 11** (.NET Framework 4.8 già incluso nel sistema).

### Mac (beta)

- **Download diretto:** https://github.com/tpearrr/SpegniTra/releases/download/mac-v1.0.0/SpegniTra-Mac.zip

> Requisiti: **macOS 14 o successivo**, Apple Silicon o Intel.

1. Apri lo zip e sposta **SpegniTra** nella cartella *Applicazioni*.
2. Aprila: al primo avvio macOS la blocca, perché non è firmata con un account sviluppatore Apple.
3. Vai in *Impostazioni di Sistema › Privacy e sicurezza*, scorri in basso e premi **Apri comunque**.
4. Al primo timer di spegnimento, riavvio o disconnessione, consenti a SpegniTra il permesso di **automazione**.

Il codice sorgente è nel branch [`versione-mac`](https://github.com/tpearrr/SpegniTra/tree/versione-mac/mac).

## Funzionalità principali

- **6 azioni supportate**: Spegni, Riavvia, Sospendi, Iberna, Disconnetti, Blocca.
- **Interfaccia scura moderna (Obsidian Fluent)** con angoli arrotondati nativi su Windows 11, supporto High-DPI Per-Monitor V2 e accento cromatico dinamico per ogni azione.
- **Doppia modalità timer**:
  - **Countdown (`HH:MM:SS`)** con pulsanti `▲`/`▼` (anche tenuti premuti), rotella del mouse (`Shift` = ±5), digitazione diretta e preset rapidi (`15m`, `30m`, `45m`, `1h`, `2h`, `3h`).
  - **Orario preciso (`HH:MM`)** con anteprima automatica (*Oggi* / *Domani* + tempo rimanente) e scelte rapide (`+30m`, `+1h`, `00:00`, `01:00`, `02:00`, `03:00`).
- **Timer live circolare** con:
  - Due pulsanti grandi `−10%` / `+10%` per accorciare o allungare il timer del 10% della durata impostata, in modalità interna (`−10%` non scende mai sotto 1 minuto).
  - **4 quadranti scorrevoli** (rotella, trascinamento, `‹` `›` o tasti `←` `→`): l'anello classico più tre a cifre giganti leggibili da circa 3 metri. L'app ricorda quello scelto.
  - **Freccia in alto a sinistra** per tornare alla home senza fermare il timer; da lì `Torna al timer` riporta al conto alla rovescia.
  - **Opzioni in piccolo sotto il timer**: `Forza app` e `Avviso 60s` si possono cambiare anche a timer in corso.
  - **Avviso 60 secondi prima** con notifica e suono discreto.
  - **Protezione post-sospensione**: se il PC si risveglia oltre 2 minuti dopo la scadenza, mette in attesa e chiede conferma invece di spegnere improvvisamente.
- **Modalità Windows nativa (`shutdown.exe`)** opzionale per Spegnimento e Riavvio: mantiene il timer attivo anche chiudendo l'app.
- **Icona nella tray di sistema** con menu contestuale scuro, tooltip con tempo residuo, `Spegnimento rapido` e gestione a istanza singola.
- **Pulsante `Annulla timer Windows` (`shutdown /a`)** nel footer, protetto da conferma esplicita.
- **Finestra `Sempre in primo piano`** attivabile dalla barra del titolo.

## Scorciatoie da tastiera

| Tasto | Azione |
| --- | --- |
| `Invio` | Avvia il timer (nella schermata di configurazione) |
| `←` / `→` | Cambia quadrante (timer attivo) |
| `Esc` | Riduci nella tray di sistema (timer attivo) |

## Compilazione da sorgente

Non servono Visual Studio né pacchetti esterni: usa il compilatore `csc.exe` incluso in Windows (.NET Framework 4.8).

```powershell
# (Opzionale) rigenera l'icona multi-risoluzione
powershell -ExecutionPolicy Bypass -File .\make_icon.ps1

# Compila SpegniTra.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

## Versione Mac

App nativa in SwiftUI nella cartella [`mac/`](mac), per **macOS 14 o successivo** (Apple Silicon e Intel). Bastano i Command Line Tools (`xcode-select --install`):

```bash
./mac/build.sh
open mac/build/SpegniTra.app
```

Differenze rispetto a Windows:

- **Schermo** (spegne solo il monitor) al posto di *Iberna*, che macOS non offre come comando separato.
- **Tieni sveglio il Mac** al posto della *Modalità Windows*: evita lo stop automatico finché il timer è attivo. Chiudendo il coperchio il Mac va comunque in stop.
- L'icona e il tempo residuo stanno nella **barra dei menu**.
- Al primo timer di spegnimento, riavvio o disconnessione macOS chiede il permesso di **automazione**: va concesso, altrimenti il timer non parte.

## Struttura del progetto

```text
SpegniTra/
├── assets/
│   ├── SpegniTra.ico        # Icona multi-risoluzione (16–256 px)
│   └── icon-preview.png     # Anteprima dell'icona
├── src/
│   ├── Program.cs           # Entry point, istanza singola e AppUserModelID
│   ├── Models.cs            # Modelli, azioni e persistenza settings.ini
│   ├── PowerController.cs   # API Win32/DWM e comandi shutdown.exe
│   ├── Theme.cs             # Palette scura, icone vettoriali e template WPF
│   ├── CustomControls.cs    # RadialProgressRing, spinner, tile, toggle e dialog
│   ├── DistanceDial.cs      # Quadranti a cifre giganti leggibili da lontano
│   ├── TrayService.cs       # Integrazione tray e menu contestuale dark
│   └── MainWindow.cs        # Interfaccia principale e logica countdown
├── mac/                     # Versione macOS (SwiftUI)
│   ├── Sources/             # Logica del timer, quadranti e interfaccia
│   ├── Info.plist
│   └── build.sh             # Compila SpegniTra.app
├── app.manifest             # Manifest Per-Monitor V2 DPI e Windows 10/11
├── build.ps1                # Script di compilazione
└── make_icon.ps1            # Generatore icona
```
