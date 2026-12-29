import AppKit
import Combine
import SwiftUI
import UserNotifications

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSWindowDelegate, NSMenuDelegate, UNUserNotificationCenterDelegate {
    private let settings = AppSettings()
    private lazy var model = TimerModel(settings: settings)
    private var window: NSWindow!
    private var statusItem: NSStatusItem!
    private var cancellables: Set<AnyCancellable> = []
    private var isStarting = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        buildMainMenu()
        buildWindow()
        buildStatusItem()
        wireModel()
        installKeyboardShortcuts()
        UNUserNotificationCenter.current().delegate = self
        showWindow()
    }

    private func wireModel() {
        model.onExpire = { [weak self] action in self?.execute(action) }
        model.onWarning = { [weak self] action, seconds in
            NSSound(named: "Glass")?.play()
            self?.showWindow()
            self?.notify("Avviso imminente", "Previsto \(action.noun) tra \(seconds) secondi.")
        }
        model.onMissed = { [weak self] in
            self?.showWindow()
            self?.notify("Timer scaduto", "Il Mac era in stop oltre la scadenza prevista.")
        }
        model.onStateChange = { [weak self] in self?.updateStatusItem() }
        settings.$alwaysOnTop.sink { [weak self] onTop in self?.window.level = onTop ? .floating : .normal }
            .store(in: &cancellables)
    }

    // MARK: Avvio ed esecuzione

    private func startOrReturn() {
        if model.isActive {
            model.showsTimer = true
            return
        }
        if settings.mode == .countdown && settings.countdownSeconds == 0 {
            let action = settings.action
            if confirm("Eseguire subito?", "Il timer è impostato a zero: vuoi avviare subito \(action.noun)?", ok: "Esegui adesso") {
                execute(action)
            }
            return
        }
        start(settings.action, hide: settings.hideOnStart) { [model] in model.configuredTarget }
    }

    private func start(_ action: PowerAction, hide: Bool, target: @escaping () -> Date) {
        guard !isStarting, !model.isActive else { return }
        isStarting = true
        Task {
            defer { isStarting = false }
            guard await PowerController.requestPermission(for: action) == .granted else {
                showPermissionHelp()
                return
            }
            if settings.warnBefore {
                // Senza attendere la risposta: il timer deve partire anche se la richiesta viene ignorata.
                Task { _ = try? await UNUserNotificationCenter.current().requestAuthorization(options: [.alert, .sound]) }
            }
            model.start(action: action, target: target())
            if hide { hideWindow() }
        }
    }

    private func execute(_ action: PowerAction) {
        Task {
            do {
                try await PowerController.execute(action, force: settings.forceApps)
            } catch {
                showWindow()
                let message = (error as? PowerError)?.message ?? error.localizedDescription
                alert("\(action.capitalizedNoun) non riuscito", message).runModal()
            }
        }
    }

    // MARK: Dialoghi e notifiche

    private func alert(_ title: String, _ text: String) -> NSAlert {
        let alert = NSAlert()
        alert.messageText = title
        alert.informativeText = text
        return alert
    }

    private func confirm(_ title: String, _ text: String, ok: String) -> Bool {
        showWindow()
        let dialog = alert(title, text)
        dialog.addButton(withTitle: ok)
        dialog.addButton(withTitle: "Annulla")
        return dialog.runModal() == .alertFirstButtonReturn
    }

    private func showPermissionHelp() {
        let text = "Senza questo permesso macOS bloccherebbe l'azione alla scadenza, quindi il timer non è partito.\n\n"
            + "Attivalo in Impostazioni di Sistema › Privacy e sicurezza › Automazione › SpegniTra."
        if confirm("Serve il permesso di automazione", text, ok: "Apri Impostazioni"),
           let url = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Automation") {
            NSWorkspace.shared.open(url)
        }
    }

    private func notify(_ title: String, _ body: String) {
        let content = UNMutableNotificationContent()
        content.title = title
        content.body = body
        UNUserNotificationCenter.current().add(UNNotificationRequest(identifier: UUID().uuidString, content: content, trigger: nil))
    }

    nonisolated func userNotificationCenter(_ center: UNUserNotificationCenter, willPresent notification: UNNotification) async -> UNNotificationPresentationOptions {
        [.banner]
    }

    // MARK: Finestra

    private func buildWindow() {
        window = NSWindow(contentRect: NSRect(origin: .zero, size: Theme.windowSize),
                          styleMask: [.titled, .closable, .miniaturizable, .fullSizeContentView], backing: .buffered, defer: false)
        window.title = "SpegniTra"
        window.titleVisibility = .hidden
        window.titlebarAppearsTransparent = true
        window.backgroundColor = NSColor(Theme.window)
        window.isReleasedWhenClosed = false
        window.delegate = self
        let root = RootView(model: model, settings: settings, start: { [weak self] in self?.startOrReturn() },
                            hide: { [weak self] in self?.hideWindow() })
        let host = NSHostingView(rootView: root)
        host.sizingOptions = []
        window.contentView = host
        window.setContentSize(Theme.windowSize)
        window.center()
    }

    @objc private func showWindow() {
        NSApp.setActivationPolicy(.regular)
        window.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
    }

    private func hideWindow() {
        window.orderOut(nil)
        NSApp.setActivationPolicy(.accessory)
    }

    func windowShouldClose(_ sender: NSWindow) -> Bool {
        if model.isActive {
            hideWindow()
            return false
        }
        return true
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool {
        // La finestra nascosta con un timer attivo non deve chiudere l'app.
        !model.isActive && NSApp.activationPolicy() == .regular
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows: Bool) -> Bool {
        showWindow()
        return true
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        guard model.isActive else { return .terminateNow }
        // Se è macOS a chiudere la sessione, non va bloccato con una domanda.
        let isSystemQuit = NSAppleEventManager.shared().currentAppleEvent?.attributeDescriptor(forKeyword: AEKeyword(kAEQuitReason)) != nil
        if isSystemQuit { return .terminateNow }
        return confirm("Uscire da SpegniTra?", "C'è un timer attivo: uscendo verrà annullato.", ok: "Esci e annulla") ? .terminateNow : .terminateCancel
    }

    // MARK: Tastiera

    private func installKeyboardShortcuts() {
        NSEvent.addLocalMonitorForEvents(matching: .keyDown) { [weak self] event in
            let handled = MainActor.assumeIsolated { self?.handle(event) == true }
            return handled ? nil : event
        }
    }

    private func handle(_ event: NSEvent) -> Bool {
        guard event.window === window, !(window.firstResponder is NSTextView),
              event.modifierFlags.intersection([.command, .option, .control]).isEmpty else { return false }
        let onTimer = model.isActive && model.showsTimer
        switch event.keyCode {
        case 36, 76: // Invio
            guard !onTimer, !event.isARepeat else { return false }
            startOrReturn()
        case 53 where model.isActive: // Esc
            hideWindow()
        case 123 where onTimer: // ←
            settings.changeDial(by: -1)
        case 124 where onTimer: // →
            settings.changeDial(by: 1)
        default:
            return false
        }
        return true
    }

    // MARK: Barra dei menu

    private func buildStatusItem() {
        statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        statusItem.button?.image = NSImage(systemSymbolName: "power", accessibilityDescription: "SpegniTra")
        statusItem.button?.imagePosition = .imageLeading
        statusItem.button?.font = .monospacedDigitSystemFont(ofSize: NSFont.systemFontSize, weight: .regular)
        let menu = NSMenu()
        menu.delegate = self
        statusItem.menu = menu
    }

    private func updateStatusItem() {
        statusItem.button?.title = model.isActive ? " " + TimeFormat.clock(model.secondsLeft) : ""
    }

    func menuNeedsUpdate(_ menu: NSMenu) {
        menu.removeAllItems()
        let status = model.isActive
            ? "\(model.action.capitalizedNoun)\(model.isWaiting ? " (in attesa)" : " alle " + TimeFormat.hourMinute(model.target))"
            : "Nessun timer attivo"
        menu.addItem(withTitle: status, action: nil, keyEquivalent: "")
        menu.addItem(.separator())
        add(to: menu, "Apri SpegniTra", #selector(showWindow))
        if model.isActive {
            add(to: menu, "Posticipa +10 min", #selector(postpone))
            add(to: menu, "Annulla timer attivo", #selector(cancelTimer))
        } else {
            let quick = NSMenu()
            for (title, seconds) in [("Tra 15 minuti", 900), ("Tra 30 minuti", 1800), ("Tra 1 ora", 3600), ("Tra 2 ore", 7200)] {
                add(to: quick, title, #selector(quickShutdown(_:))).tag = seconds
            }
            menu.addItem(withTitle: "Spegnimento rapido", action: nil, keyEquivalent: "").submenu = quick
        }
        menu.addItem(.separator())
        menu.addItem(withTitle: "Esci", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "")
    }

    @discardableResult
    private func add(to menu: NSMenu, _ title: String, _ action: Selector) -> NSMenuItem {
        let item = menu.addItem(withTitle: title, action: action, keyEquivalent: "")
        item.target = self
        return item
    }

    @objc private func postpone() { model.add(seconds: 600) }
    @objc private func cancelTimer() { model.cancel() }
    @objc private func quickShutdown(_ sender: NSMenuItem) {
        let seconds = TimeInterval(sender.tag)
        start(.shutdown, hide: true) { Date().addingTimeInterval(seconds) }
    }

    /// Menu minimo: serve per ⌘Q, ⌘W, ⌘M e per copia/incolla nei campi.
    private func buildMainMenu() {
        let main = NSMenu()
        let app = NSMenu()
        app.addItem(withTitle: "Informazioni su SpegniTra", action: #selector(NSApplication.orderFrontStandardAboutPanel(_:)), keyEquivalent: "")
        app.addItem(.separator())
        app.addItem(withTitle: "Esci da SpegniTra", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        let edit = NSMenu(title: "Modifica")
        edit.addItem(withTitle: "Taglia", action: #selector(NSText.cut(_:)), keyEquivalent: "x")
        edit.addItem(withTitle: "Copia", action: #selector(NSText.copy(_:)), keyEquivalent: "c")
        edit.addItem(withTitle: "Incolla", action: #selector(NSText.paste(_:)), keyEquivalent: "v")
        edit.addItem(withTitle: "Seleziona tutto", action: #selector(NSText.selectAll(_:)), keyEquivalent: "a")
        let windowMenu = NSMenu(title: "Finestra")
        windowMenu.addItem(withTitle: "Contrai", action: #selector(NSWindow.performMiniaturize(_:)), keyEquivalent: "m")
        windowMenu.addItem(withTitle: "Chiudi", action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w")
        for menu in [app, edit, windowMenu] {
            let item = NSMenuItem()
            item.submenu = menu
            main.addItem(item)
        }
        NSApp.mainMenu = main
        NSApp.windowsMenu = windowMenu
    }
}
