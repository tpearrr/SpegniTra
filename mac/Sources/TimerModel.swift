import Foundation

/// Stato del timer. L'esecuzione dell'azione e gli avvisi sono iniettati, così la logica è verificabile
/// senza spegnere davvero il Mac.
@MainActor
final class TimerModel: ObservableObject {
    static let adjustFraction = 0.10
    /// −10% non scende mai sotto questa soglia: evita di far scattare l'azione con un clic.
    static let minimumAfterShorten = 60
    /// Oltre questo ritardo il Mac era in stop: si chiede conferma invece di spegnere all'improvviso.
    static let missedAfter: TimeInterval = 120

    @Published private(set) var isActive = false
    /// Scaduto mentre il Mac era in stop: attende una scelta.
    @Published private(set) var isWaiting = false
    @Published var showsTimer = false
    @Published private(set) var action: PowerAction = .shutdown
    @Published private(set) var secondsLeft = 0
    @Published private(set) var progress = 1.0
    @Published private(set) var startedAt = Date()
    @Published private(set) var target = Date()
    @Published private(set) var totalSeconds = 1

    let settings: AppSettings
    var onExpire: (PowerAction) -> Void = { _ in }
    var onWarning: (PowerAction, Int) -> Void = { _, _ in }
    var onMissed: () -> Void = {}
    var onStateChange: () -> Void = {}

    private let now: () -> Date
    private var baseSeconds = 1
    private var warningFired = false
    private var ticker: Timer?
    private var awakeToken: NSObjectProtocol?

    init(settings: AppSettings, now: @escaping () -> Date = Date.init) {
        self.settings = settings
        self.now = now
    }

    var configuredTarget: Date {
        switch settings.mode {
        case .countdown:
            return now().addingTimeInterval(TimeInterval(settings.countdownSeconds))
        case .exactTime:
            return TimeFormat.nextOccurrence(hour: settings.exactHour, minute: settings.exactMinute, after: now())
        }
    }

    func start(action: PowerAction, target: Date) {
        let current = now()
        self.action = action
        self.target = target
        startedAt = current
        totalSeconds = max(1, Int(target.timeIntervalSince(current).rounded(.up)))
        baseSeconds = totalSeconds
        warningFired = totalSeconds <= 60
        isWaiting = false
        isActive = true
        showsTimer = true
        updateAwake()

        let timer = Timer(timeInterval: 0.25, repeats: true) { [weak self] _ in
            MainActor.assumeIsolated { self?.tick() }
        }
        RunLoop.main.add(timer, forMode: .common)
        ticker?.invalidate()
        ticker = timer
        tick()
    }

    func cancel() {
        ticker?.invalidate()
        ticker = nil
        isActive = false
        isWaiting = false
        showsTimer = false
        updateAwake()
        onStateChange()
    }

    func executeNow() {
        let expired = action
        cancel()
        onExpire(expired)
    }

    func tick() {
        guard isActive, !isWaiting else { return }
        let remaining = target.timeIntervalSince(now())

        if remaining < -Self.missedAfter {
            isWaiting = true
            showsTimer = true
            publish(remaining: 0)
            onMissed()
            return
        }
        if remaining <= 0 {
            executeNow()
            return
        }

        publish(remaining: remaining)
        if settings.warnBefore, !warningFired, secondsLeft <= 60 {
            warningFired = true
            showsTimer = true
            onWarning(action, secondsLeft)
        }
    }

    private func publish(remaining: TimeInterval) {
        let seconds = max(0, Int(remaining.rounded(.up)))
        let fraction = min(1, max(0, remaining / Double(totalSeconds)))
        guard seconds != secondsLeft || abs(fraction - progress) > 0.001 || isWaiting else { return }
        secondsLeft = seconds
        progress = fraction
        onStateChange()
    }

    // MARK: ±10%

    /// 10% della durata impostata all'avvio: ogni clic vale sempre lo stesso tempo.
    var adjustStep: Int {
        max(1, Int((Double(baseSeconds) * Self.adjustFraction).rounded()))
    }

    var shortenSeconds: Int {
        guard isActive, !isWaiting else { return 0 }
        let available = Int(target.timeIntervalSince(now()).rounded(.down)) - Self.minimumAfterShorten
        return max(0, min(adjustStep, available))
    }

    func shorten() {
        let seconds = shortenSeconds
        if seconds > 0 { add(seconds: -seconds) }
    }

    func extend() {
        add(seconds: adjustStep)
    }

    func add(seconds: Int) {
        guard isActive else { return }
        if isWaiting {
            isWaiting = false
            target = now().addingTimeInterval(TimeInterval(seconds))
            totalSeconds = max(1, seconds)
            warningFired = seconds <= 60
        } else {
            target = target.addingTimeInterval(TimeInterval(seconds))
            let left = Int(target.timeIntervalSince(now()).rounded(.up))
            totalSeconds = max(totalSeconds, left)
            if left > 60 { warningFired = false }
        }
        tick()
    }

    // MARK: Stop automatico

    /// Finché il timer è attivo evita App Nap (che ritarderebbe la scadenza) e, se richiesto,
    /// anche lo stop automatico: con il Mac in stop il timer non scatterebbe.
    func updateAwake() {
        if let token = awakeToken {
            ProcessInfo.processInfo.endActivity(token)
            awakeToken = nil
        }
        guard isActive else { return }
        var options: ProcessInfo.ActivityOptions = .userInitiatedAllowingIdleSystemSleep
        if settings.keepAwake { options.insert(.idleSystemSleepDisabled) }
        awakeToken = ProcessInfo.processInfo.beginActivity(options: options, reason: "Timer SpegniTra attivo")
    }
}
