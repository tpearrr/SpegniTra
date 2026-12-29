import AppKit

struct PowerError: Error {
    let message: String
}

enum PowerController {
    enum Permission {
        case granted, denied
    }

    private static let loginWindow = NSAppleEventDescriptor(bundleIdentifier: "com.apple.loginwindow")

    /// Chiede in anticipo il permesso di controllare loginwindow. Va fatto all'avvio del timer:
    /// alla scadenza potrebbe non esserci nessuno a rispondere alla richiesta di macOS.
    static func requestPermission(for action: PowerAction, ask: Bool = true) async -> Permission {
        guard action.endsSession else { return .granted }
        return await Task.detached {
            guard let target = loginWindow.aeDesc else { return Permission.granted }
            let status = AEDeterminePermissionToAutomateTarget(target, typeWildCard, typeWildCard, ask)
            return status == OSStatus(errAEEventNotPermitted) ? .denied : .granted
        }.value
    }

    @MainActor
    static func execute(_ action: PowerAction, force: Bool) async throws {
        switch action {
        case .shutdown, .restart, .logout:
            if force {
                forceQuitApps()
                try? await Task.sleep(nanoseconds: 1_500_000_000)
            }
            try sendToLoginWindow(eventID(for: action))
        case .sleep:
            try runPmset("sleepnow")
        case .display:
            try runPmset("displaysleepnow")
        case .lock:
            try lockScreen()
        }
    }

    private static func eventID(for action: PowerAction) -> AEEventID {
        switch action {
        case .restart: return AEEventID(kAERestart)
        case .logout: return AEEventID(kAEReallyLogOut)
        default: return AEEventID(kAEShutDown)
        }
    }

    private static func sendToLoginWindow(_ id: AEEventID) throws {
        let event = NSAppleEventDescriptor(
            eventClass: AEEventClass(kCoreEventClass), eventID: id, targetDescriptor: loginWindow,
            returnID: AEReturnID(kAutoGenerateReturnID), transactionID: AETransactionID(kAnyTransactionID))
        do {
            _ = try event.sendEvent(options: [.noReply], timeout: 10)
        } catch {
            throw PowerError(message: "macOS non ha accettato il comando.\n\n\(error.localizedDescription)")
        }
    }

    @MainActor
    private static func forceQuitApps() {
        let own = ProcessInfo.processInfo.processIdentifier
        for app in NSWorkspace.shared.runningApplications
        where app.activationPolicy == .regular && app.processIdentifier != own && app.bundleIdentifier != "com.apple.finder" {
            app.forceTerminate()
        }
    }

    private static func runPmset(_ argument: String) throws {
        let process = Process()
        process.executableURL = URL(fileURLWithPath: "/usr/bin/pmset")
        process.arguments = [argument]
        do {
            try process.run()
        } catch {
            throw PowerError(message: "Impossibile eseguire pmset \(argument).\n\n\(error.localizedDescription)")
        }
        process.waitUntilExit()
        if process.terminationStatus != 0 {
            throw PowerError(message: "pmset \(argument) non riuscito (codice \(process.terminationStatus)).")
        }
    }

    /// macOS non offre un'API pubblica per il blocco: si usa la stessa funzione di ⌃⌘Q.
    private static func lockScreen() throws {
        typealias LockFunction = @convention(c) () -> Int32
        guard let handle = dlopen("/System/Library/PrivateFrameworks/login.framework/Versions/Current/login", RTLD_LAZY),
              let symbol = dlsym(handle, "SACLockScreenImmediate") else {
            throw PowerError(message: "Il blocco schermo non è disponibile in questa versione di macOS.")
        }
        let result = unsafeBitCast(symbol, to: LockFunction.self)()
        if result != 0 {
            throw PowerError(message: "Blocco schermo non riuscito (codice \(result)).")
        }
    }
}
