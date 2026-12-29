import SwiftUI

struct HomeView: View {
    @ObservedObject var model: TimerModel
    @ObservedObject var settings: AppSettings
    let start: () -> Void

    var body: some View {
        VStack(spacing: 0) {
            HStack {
                Text("AZIONE").font(.system(size: 10.2, weight: .bold)).foregroundStyle(Theme.textMuted)
                Spacer()
                Text(settings.action.summary).font(.system(size: 10.8)).foregroundStyle(Theme.textSecondary)
            }
            .frame(height: 18)
            LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 3), spacing: 8) {
                ForEach(PowerAction.allCases) { action in
                    ActionTile(action: action, isSelected: action == settings.action) { settings.action = action }
                }
            }
            .padding(.top, 6)
            modePicker.frame(height: 36).padding(.top, 12)
            Group {
                if settings.mode == .countdown {
                    CountdownPicker(settings: settings)
                } else {
                    ExactTimePicker(settings: settings)
                }
            }
            .padding(.horizontal, 14)
            .frame(maxWidth: .infinity).frame(height: 172)
            .background(Theme.card, in: RoundedRectangle(cornerRadius: 14))
            .overlay(RoundedRectangle(cornerRadius: 14).strokeBorder(Theme.border))
            .padding(.top, 10)
            options.padding(.top, 12)
            Spacer(minLength: 0)
            TimelineView(.periodic(from: .now, by: 1)) { _ in
                Button(action: start) { Text(startTitle).font(.system(size: 13.5, weight: .bold).monospacedDigit()) }
                    .buttonStyle(PanelButtonStyle(
                        background: AnyShapeStyle(settings.action.gradient), hover: AnyShapeStyle(settings.action.accent),
                        border: .white.opacity(0.15), foreground: Theme.window, radius: 12))
            }
            .frame(height: 48)
        }
        .frame(width: Theme.contentWidth)
        .padding(.bottom, 8)
    }

    private var startTitle: String {
        if model.isActive { return "Torna al timer  ·  \(TimeFormat.clock(model.secondsLeft))" }
        let verb = "Avvia \(settings.action.noun)"
        switch settings.mode {
        case .countdown:
            return settings.countdownSeconds == 0
                ? "Esegui \(settings.action.noun) adesso"
                : "\(verb)  ·  \(TimeFormat.clock(settings.countdownSeconds))"
        case .exactTime:
            return "\(verb)  ·  alle \(String(format: "%02d:%02d", settings.exactHour, settings.exactMinute))"
        }
    }

    private var modePicker: some View {
        HStack(spacing: 0) {
            modeButton("Countdown", .countdown)
            modeButton("Orario preciso", .exactTime)
        }
        .padding(3)
        .background(Theme.recessed, in: RoundedRectangle(cornerRadius: 11))
        .overlay(RoundedRectangle(cornerRadius: 11).strokeBorder(Theme.border))
    }

    private func modeButton(_ title: String, _ mode: TimerMode) -> some View {
        let selected = settings.mode == mode
        return Button { settings.mode = mode } label: { Text(title).font(.system(size: 12, weight: .semibold)) }
            .buttonStyle(PanelButtonStyle(
                background: AnyShapeStyle(selected ? Theme.cardHover : .clear), border: selected ? Theme.borderHover : .clear,
                foreground: selected ? Theme.text : Theme.textSecondary, radius: 8))
    }

    private var options: some View {
        let accent = settings.action.accent
        return LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 8), count: 2), spacing: 8) {
            OptionCard(title: "Forza app", subtitle: settings.action.endsSession ? "Chiude senza salvare" : "Non previsto per questa azione",
                       isOn: $settings.forceApps, accent: accent)
                .disabled(!settings.action.endsSession)
            OptionCard(title: "Avviso 60s", subtitle: "Notifica e suono prima", isOn: $settings.warnBefore, accent: accent)
            OptionCard(title: "Nascondi all'avvio", subtitle: "Resta nella barra dei menu", isOn: $settings.hideOnStart, accent: accent)
            OptionCard(title: "Tieni sveglio il Mac", subtitle: "Finché il timer è attivo", isOn: $settings.keepAwake, accent: accent)
        }
    }
}

private struct ActionTile: View {
    let action: PowerAction
    let isSelected: Bool
    let select: () -> Void

    var body: some View {
        Button(action: select) {
            VStack(spacing: 5) {
                Image(systemName: action.symbol)
                    .font(.system(size: 14, weight: .semibold))
                    .foregroundStyle(isSelected ? action.accent : Theme.textSecondary)
                    .frame(width: 28, height: 28)
                    .background(isSelected ? action.accent.opacity(0.15) : Theme.elevated, in: RoundedRectangle(cornerRadius: 8))
                Text(action.title).font(.system(size: 11.8, weight: .semibold))
            }
        }
        .buttonStyle(PanelButtonStyle(
            background: AnyShapeStyle(isSelected ? action.accent.opacity(0.14) : Theme.card),
            hover: AnyShapeStyle(isSelected ? action.accent.opacity(0.18) : Theme.cardHover),
            border: isSelected ? action.accent.opacity(0.69) : Theme.border,
            foreground: isSelected ? Theme.text : Theme.textSecondary, radius: 12))
        .frame(height: 64)
        .help(action.summary)
        .accessibilityAddTraits(isSelected ? .isSelected : [])
    }
}

private struct OptionCard: View {
    let title: String
    let subtitle: String
    @Binding var isOn: Bool
    let accent: Color

    var body: some View {
        Button { isOn.toggle() } label: {
            HStack {
                VStack(alignment: .leading, spacing: 1) {
                    Text(title).font(.system(size: 11.8, weight: .semibold)).foregroundStyle(Theme.text)
                    Text(subtitle).font(.system(size: 10.2)).foregroundStyle(Theme.textMuted)
                }
                .lineLimit(1)
                Spacer(minLength: 6)
                Capsule().fill(isOn ? accent : Color(hex: 0x283347)).frame(width: 36, height: 20)
                    .overlay(alignment: isOn ? .trailing : .leading) { Circle().fill(Theme.text).padding(2) }
                    .animation(.easeOut(duration: 0.15), value: isOn)
            }
            .padding(.leading, 12).padding(.trailing, 10)
        }
        .buttonStyle(PanelButtonStyle())
        .frame(height: 46)
        .accessibilityAddTraits(isOn ? .isSelected : [])
    }
}

// MARK: Scelta del tempo

private struct CountdownPicker: View {
    @ObservedObject var settings: AppSettings
    private let presets = [(900, "15m"), (1800, "30m"), (2700, "45m"), (3600, "1h"), (7200, "2h"), (10800, "3h")]

    var body: some View {
        VStack(spacing: 10) {
            HStack(spacing: 0) {
                Spinner(caption: "ORE", range: 0...99, wraps: false, value: part(3600, count: 100))
                Colon().padding(.bottom, 16)
                Spinner(caption: "MIN", range: 0...59, wraps: true, value: part(60, count: 60))
                Colon().padding(.bottom, 16)
                Spinner(caption: "SEC", range: 0...59, wraps: true, value: part(1, count: 60))
            }
            HStack(spacing: 6) {
                ForEach(presets, id: \.0) { seconds, label in
                    Chip(title: label, accent: settings.countdownSeconds == seconds ? settings.action.accent : nil) {
                        settings.countdownSeconds = seconds
                    }
                }
            }
        }
    }

    /// Una singola unità (ore, minuti o secondi) della durata totale.
    private func part(_ unit: Int, count: Int) -> Binding<Int> {
        Binding(
            get: { settings.countdownSeconds / unit % count },
            set: { settings.countdownSeconds += ($0 - settings.countdownSeconds / unit % count) * unit })
    }
}

private struct ExactTimePicker: View {
    @ObservedObject var settings: AppSettings

    var body: some View {
        VStack(spacing: 8) {
            TimelineView(.periodic(from: .now, by: 1)) { context in
                let now = context.date
                let target = TimeFormat.nextOccurrence(hour: settings.exactHour, minute: settings.exactMinute, after: now)
                Text("\(TimeFormat.dayAndTime(target, now: now))  ·  tra \(TimeFormat.human(Int(target.timeIntervalSince(now).rounded(.up))))")
                    .font(.system(size: 11, weight: .semibold)).foregroundStyle(settings.action.accent)
                    .padding(.horizontal, 10).padding(.vertical, 3)
                    .background(settings.action.accent.opacity(0.11), in: Capsule())
                    .overlay(Capsule().strokeBorder(settings.action.accent.opacity(0.31)))
            }
            HStack(spacing: 0) {
                Spinner(caption: nil, range: 0...23, wraps: true, value: $settings.exactHour)
                Colon()
                Spinner(caption: nil, range: 0...59, wraps: true, value: $settings.exactMinute)
            }
            HStack(spacing: 6) {
                Chip(title: "+30m") { set(minutesFromNow: 30) }
                Chip(title: "+1h") { set(minutesFromNow: 60) }
                ForEach(0..<4) { hour in
                    Chip(title: "0\(hour):00") {
                        settings.exactHour = hour
                        settings.exactMinute = 0
                    }
                }
            }
        }
    }

    private func set(minutesFromNow minutes: Int) {
        let parts = Calendar.current.dateComponents([.hour, .minute], from: Date().addingTimeInterval(Double(minutes) * 60))
        settings.exactHour = parts.hour ?? 0
        settings.exactMinute = parts.minute ?? 0
    }
}

private struct Colon: View {
    var body: some View {
        Text(":").font(.system(size: 34, weight: .semibold)).foregroundStyle(Color(hex: 0x475569)).frame(width: 18)
    }
}

private struct Chip: View {
    let title: String
    var accent: Color? = nil
    let action: () -> Void

    var body: some View {
        Button(action: action) { Text(title).font(.system(size: 11.5, weight: .semibold)) }
            .buttonStyle(PanelButtonStyle(
                background: AnyShapeStyle(accent?.opacity(0.13) ?? Theme.elevated), border: accent?.opacity(0.57) ?? Theme.border,
                foreground: accent ?? Theme.textSecondary, radius: 8))
            .frame(height: 28)
    }
}

/// Frecce (anche tenute premute), rotella, oppure clic sulla cifra per scriverla.
private struct Spinner: View {
    let caption: String?
    let range: ClosedRange<Int>
    let wraps: Bool
    @Binding var value: Int

    @State private var id = UUID()
    @State private var isEditing = false
    @State private var draft = ""
    @State private var scrolled: CGFloat = 0
    @FocusState private var focused: Bool

    var body: some View {
        VStack(spacing: 0) {
            stepButton("chevron.up", 1, "Aumenta")
            ZStack {
                if isEditing {
                    TextField("", text: $draft)
                        .textFieldStyle(.plain)
                        .multilineTextAlignment(.center)
                        .font(.system(size: 35, weight: .semibold).monospacedDigit())
                        .frame(width: 64, height: 44)
                        .background(Theme.elevated, in: RoundedRectangle(cornerRadius: 6))
                        .overlay(RoundedRectangle(cornerRadius: 6).strokeBorder(Theme.borderHover))
                        .focused($focused)
                        .onSubmit(commit)
                        .onExitCommand { isEditing = false }
                        .onChange(of: focused) { _, isFocused in if !isFocused { commit() } }
                } else {
                    Text(String(format: "%02d", value))
                        .font(.system(size: 39, weight: .semibold).monospacedDigit())
                        .contentShape(Rectangle())
                        .onTapGesture(perform: beginEditing)
                        .help("Clicca per scrivere il valore o usa la rotella")
                }
            }
            .foregroundStyle(Theme.text)
            .frame(height: 48)
            stepButton("chevron.down", -1, "Diminuisci")
            if let caption {
                Text(caption).font(.system(size: 9.5, weight: .semibold)).foregroundStyle(Theme.textMuted).frame(height: 14)
            }
        }
        .frame(width: 74)
        .contentShape(Rectangle())
        .onHover { ScrollRouter.shared.setHover($0, owner: id) { scroll($0) } }
        .onDisappear { ScrollRouter.shared.setHover(false, owner: id) { _ in } }
    }

    private func stepButton(_ symbol: String, _ delta: Int, _ help: String) -> some View {
        IconButton(symbol: symbol, help: help, size: 10, width: 44, tint: Theme.textMuted) { step(delta) }
            .buttonRepeatBehavior(.enabled)
            .frame(height: 22)
    }

    private func step(_ delta: Int) {
        if isEditing { commit() }
        let next = value + delta
        let count = range.count
        value = wraps
            ? range.lowerBound + ((next - range.lowerBound) % count + count) % count
            : min(max(next, range.lowerBound), range.upperBound)
    }

    private func scroll(_ event: NSEvent) {
        guard event.momentumPhase.isEmpty else { return }
        if event.phase == .began { scrolled = 0 }
        scrolled += event.scrollingDeltaY
        let threshold: CGFloat = event.hasPreciseScrollingDeltas ? 12 : 0.1
        guard abs(scrolled) >= threshold else { return }
        let size = event.modifierFlags.contains(.shift) ? 5 : 1
        step(scrolled > 0 ? size : -size)
        scrolled = 0
    }

    private func beginEditing() {
        draft = String(format: "%02d", value)
        isEditing = true
        DispatchQueue.main.async { focused = true }
    }

    private func commit() {
        guard isEditing else { return }
        isEditing = false
        if let typed = Int(draft.trimmingCharacters(in: .whitespaces)) {
            value = min(max(typed, range.lowerBound), range.upperBound)
        }
    }
}
