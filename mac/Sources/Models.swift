import Foundation

enum PowerAction: String, CaseIterable, Identifiable {
    case shutdown, restart, sleep, display, logout, lock

    var id: String { rawValue }

    var title: String {
        switch self {
        case .shutdown: return "Spegni"
        case .restart: return "Riavvia"
        case .sleep: return "Sospendi"
        case .display: return "Schermo"
        case .logout: return "Disconnetti"
        case .lock: return "Blocca"
        }
    }

    var noun: String {
        switch self {
        case .shutdown: return "spegnimento"
        case .restart: return "riavvio"
        case .sleep: return "sospensione"
        case .display: return "spegnimento schermo"
        case .logout: return "disconnessione"
        case .lock: return "blocco schermo"
        }
    }

    var capitalizedNoun: String { noun.prefix(1).uppercased() + noun.dropFirst() }

    var summary: String {
        switch self {
        case .shutdown: return "Spegne completamente il Mac"
        case .restart: return "Chiude la sessione e riavvia il Mac"
        case .sleep: return "Mette il Mac in stop"
        case .display: return "Spegne solo lo schermo"
        case .logout: return "Chiude la sessione utente corrente"
        case .lock: return "Blocca la schermata (come ⌃⌘Q)"
        }
    }

    var symbol: String {
        switch self {
        case .shutdown: return "power"
        case .restart: return "arrow.clockwise"
        case .sleep: return "moon"
        case .display: return "display"
        case .logout: return "rectangle.portrait.and.arrow.right"
        case .lock: return "lock"
        }
    }

    /// Azioni eseguite da loginwindow: chiudono le app e richiedono il permesso di automazione.
    var endsSession: Bool {
        self == .shutdown || self == .restart || self == .logout
    }
}

enum TimerMode: String {
    case countdown, exactTime
}

/// Preferenze persistenti. Le opzioni sono lette al momento dell'uso: valgono subito anche a timer in corso.
final class AppSettings: ObservableObject {
    private let store: UserDefaults

    @Published var action: PowerAction { didSet { store.set(action.rawValue, forKey: "action") } }
    @Published var mode: TimerMode { didSet { store.set(mode.rawValue, forKey: "mode") } }
    @Published var countdownSeconds: Int { didSet { store.set(countdownSeconds, forKey: "countdownSeconds") } }
    @Published var exactHour: Int { didSet { store.set(exactHour, forKey: "exactHour") } }
    @Published var exactMinute: Int { didSet { store.set(exactMinute, forKey: "exactMinute") } }
    @Published var forceApps: Bool { didSet { store.set(forceApps, forKey: "forceApps") } }
    @Published var warnBefore: Bool { didSet { store.set(warnBefore, forKey: "warnBefore") } }
    @Published var hideOnStart: Bool { didSet { store.set(hideOnStart, forKey: "hideOnStart") } }
    @Published var keepAwake: Bool { didSet { store.set(keepAwake, forKey: "keepAwake") } }
    @Published var alwaysOnTop: Bool { didSet { store.set(alwaysOnTop, forKey: "alwaysOnTop") } }
    @Published var dial: Int { didSet { store.set(dial, forKey: "dial") } }

    init(store: UserDefaults = .standard) {
        self.store = store
        store.register(defaults: [
            "countdownSeconds": 1800, "exactHour": 2, "warnBefore": true, "keepAwake": true,
        ])
        action = PowerAction(rawValue: store.string(forKey: "action") ?? "") ?? .shutdown
        mode = TimerMode(rawValue: store.string(forKey: "mode") ?? "") ?? .countdown
        countdownSeconds = min(max(store.integer(forKey: "countdownSeconds"), 0), 359_999)
        exactHour = min(max(store.integer(forKey: "exactHour"), 0), 23)
        exactMinute = min(max(store.integer(forKey: "exactMinute"), 0), 59)
        forceApps = store.bool(forKey: "forceApps")
        warnBefore = store.bool(forKey: "warnBefore")
        hideOnStart = store.bool(forKey: "hideOnStart")
        keepAwake = store.bool(forKey: "keepAwake")
        alwaysOnTop = store.bool(forKey: "alwaysOnTop")
        dial = min(max(store.integer(forKey: "dial"), 0), DialStyle.allCases.count - 1)
    }
}

enum TimeFormat {
    static func clock(_ seconds: Int) -> String {
        let s = max(0, seconds)
        return String(format: "%02d:%02d:%02d", s / 3600, s % 3600 / 60, s % 60)
    }

    static func human(_ seconds: Int) -> String {
        guard seconds > 0 else { return "adesso" }
        let h = seconds / 3600, m = seconds % 3600 / 60, s = seconds % 60
        if h > 0 && m > 0 { return "\(h)h \(m)m" }
        if h > 0 { return h == 1 ? "1 ora" : "\(h) ore" }
        if m > 0 && s > 0 && seconds < 600 { return "\(m)m \(s)s" }
        if m > 0 { return "\(m) min" }
        return "\(s) sec"
    }

    static func hourMinute(_ date: Date, calendar: Calendar = .current) -> String {
        let c = calendar.dateComponents([.hour, .minute], from: date)
        return String(format: "%02d:%02d", c.hour ?? 0, c.minute ?? 0)
    }

    /// Prossima occorrenza dell'orario. Calendar gestisce anche il cambio dell'ora legale.
    static func nextOccurrence(hour: Int, minute: Int, after now: Date, calendar: Calendar = .current) -> Date {
        let parts = DateComponents(hour: hour, minute: minute, second: 0)
        return calendar.nextDate(after: now, matching: parts, matchingPolicy: .nextTime)
            ?? now.addingTimeInterval(86_400)
    }

    static func dayAndTime(_ date: Date, now: Date, calendar: Calendar = .current) -> String {
        let day = calendar.isDate(date, inSameDayAs: now) ? "Oggi" : "Domani"
        return "\(day), \(hourMinute(date, calendar: calendar))"
    }
}
