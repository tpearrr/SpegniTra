import SwiftUI

struct TimerView: View {
    @ObservedObject var model: TimerModel
    @ObservedObject var settings: AppSettings
    @State private var direction = 1
    @State private var lastScroll = Date.distantPast

    var body: some View {
        VStack(spacing: 0) {
            banner.frame(height: 52)
            dial.frame(height: 330)
            navigation.frame(height: 34)
            HStack(spacing: 10) {
                adjustButton("−10%", help: model.shortenSeconds > 0
                    ? "Toglie \(TimeFormat.human(model.shortenSeconds))"
                    : "Non disponibile nell'ultimo minuto") { model.shorten() }
                    .disabled(model.shortenSeconds == 0)
                adjustButton("+10%", help: "Aggiunge \(TimeFormat.human(model.adjustStep))") { model.extend() }
            }
            .frame(height: 64)
            HStack(spacing: 10) {
                if model.isWaiting {
                    Button { model.executeNow() } label: { Text("Esegui ora").font(.system(size: 12.5, weight: .semibold)) }
                        .buttonStyle(PanelButtonStyle(
                            background: AnyShapeStyle(model.action.gradient), hover: AnyShapeStyle(model.action.accent),
                            foreground: Theme.window))
                }
                Button { model.cancel() } label: { Text("Annulla").font(.system(size: 12.5, weight: .semibold)) }
                    .buttonStyle(PanelButtonStyle(
                        background: AnyShapeStyle(Theme.danger.opacity(0.09)), hover: AnyShapeStyle(Theme.danger.opacity(0.17)),
                        border: Theme.danger.opacity(0.33), foreground: Color(hex: 0xFF8A95)))
            }
            .frame(height: 40).padding(.top, 10)
            flags.frame(height: 24).padding(.top, 8)
            Spacer(minLength: 0)
        }
        .frame(width: Theme.contentWidth)
    }

    // MARK: Avvisi

    @ViewBuilder private var banner: some View {
        if model.isWaiting {
            bannerContent("Timer scaduto mentre il Mac era in stop.", color: Theme.warning)
        } else if settings.warnBefore && model.secondsLeft <= 60 {
            bannerContent("\(model.action.capitalizedNoun) tra \(model.secondsLeft)s. Puoi posticipare o annullare.", color: Theme.danger)
        } else {
            Color.clear
        }
    }

    private func bannerContent(_ text: String, color: Color) -> some View {
        HStack(spacing: 9) {
            Image(systemName: "exclamationmark.triangle").foregroundStyle(color)
            Text(text).font(.system(size: 11.8, weight: .semibold)).foregroundStyle(Theme.text)
            Spacer(minLength: 0)
            Button { model.add(seconds: 600) } label: { Text("+10 min").font(.system(size: 11.5, weight: .semibold)) }
                .buttonStyle(PanelButtonStyle(background: AnyShapeStyle(Theme.elevated), radius: 8))
                .frame(width: 68, height: 28)
        }
        .padding(.horizontal, 12).frame(height: 44)
        .background(color.opacity(0.10), in: RoundedRectangle(cornerRadius: 11))
        .overlay(RoundedRectangle(cornerRadius: 11).strokeBorder(color.opacity(0.37)))
    }

    // MARK: Quadranti

    private var style: DialStyle { DialStyle(rawValue: settings.dial) ?? .ring }

    private var dial: some View {
        ZStack {
            Group {
                if style == .ring {
                    RingDial(model: model)
                } else {
                    DistanceDial(style: style, seconds: model.secondsLeft, progress: model.progress, action: model.action)
                }
            }
            .id(style)
            .transition(.asymmetric(insertion: .offset(x: CGFloat(direction) * 60).combined(with: .opacity), removal: .identity))
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .contentShape(Rectangle())
        .gesture(DragGesture(minimumDistance: 20).onEnded { value in
            if abs(value.translation.width) >= 40 { change(by: value.translation.width > 0 ? -1 : 1) }
        })
        .onHover { hovering in
            ScrollRouter.shared.setHover(hovering, owner: "dial") { scroll($0) }
        }
        .onDisappear { ScrollRouter.shared.setHover(false, owner: "dial") { _ in } }
    }

    private var navigation: some View {
        ZStack(alignment: .top) {
            HStack {
                IconButton(symbol: "chevron.left", help: "Quadrante precedente", width: 44) { change(by: -1) }
                Spacer()
                IconButton(symbol: "chevron.right", help: "Quadrante successivo", width: 44) { change(by: 1) }
            }
            VStack(spacing: 5) {
                Text(caption).font(.system(size: 11.6)).foregroundStyle(Theme.textMuted)
                HStack(spacing: 6) {
                    ForEach(DialStyle.allCases, id: \.self) { item in
                        Circle().fill(item == style ? Theme.text : Theme.borderHover).frame(width: 5, height: 5)
                    }
                }
            }
            .padding(.top, 3)
        }
        .frame(maxHeight: .infinity, alignment: .top)
    }

    private var caption: String {
        if style == .ring {
            return "Avviato alle \(TimeFormat.hourMinute(model.startedAt))  ·  Totale \(TimeFormat.human(model.totalSeconds))"
        }
        return model.isWaiting
            ? "Scaduto in stop"
            : "\(model.action.capitalizedNoun) alle \(TimeFormat.hourMinute(model.target))"
    }

    private func scroll(_ event: NSEvent) {
        // Un quadrante per gesto: si ignora l'inerzia del trackpad.
        guard event.momentumPhase.isEmpty, Date().timeIntervalSince(lastScroll) > 0.35 else { return }
        let delta = abs(event.scrollingDeltaX) > abs(event.scrollingDeltaY) ? event.scrollingDeltaX : event.scrollingDeltaY
        guard abs(delta) >= (event.hasPreciseScrollingDeltas ? 4 : 0.1) else { return }
        lastScroll = Date()
        change(by: delta > 0 ? -1 : 1)
    }

    private func change(by step: Int) {
        direction = step
        withAnimation(.easeOut(duration: 0.18)) { settings.changeDial(by: step) }
    }

    // MARK: Comandi

    private func adjustButton(_ title: String, help: String, action: @escaping () -> Void) -> some View {
        Button(action: action) { Text(title).font(.system(size: 26, weight: .semibold)) }
            .buttonStyle(PanelButtonStyle())
            .help(help)
    }

    private var flags: some View {
        HStack(spacing: 14) {
            MiniFlag(title: "Forza app", isOn: $settings.forceApps, accent: model.action.accent)
                .disabled(!model.action.endsSession)
            MiniFlag(title: "Avviso 60s", isOn: $settings.warnBefore, accent: model.action.accent)
            MiniFlag(title: "Nascondi", isOn: $settings.hideOnStart, accent: model.action.accent)
                .help("Nasconde la finestra nella barra dei menu all'avvio del timer (vale dal prossimo avvio)")
            MiniFlag(title: "Tieni sveglio", isOn: $settings.keepAwake, accent: model.action.accent)
        }
    }
}

extension AppSettings {
    func changeDial(by step: Int) {
        let count = DialStyle.allCases.count
        dial = (dial + step + count) % count
    }
}

private struct MiniFlag: View {
    let title: String
    @Binding var isOn: Bool
    let accent: Color
    @Environment(\.isEnabled) private var isEnabled

    var body: some View {
        Button { isOn.toggle() } label: {
            HStack(spacing: 6) {
                RoundedRectangle(cornerRadius: 4)
                    .fill(isOn ? accent : Theme.card)
                    .overlay(RoundedRectangle(cornerRadius: 4).strokeBorder(isOn ? accent : Theme.borderHover))
                    .overlay {
                        if isOn { Image(systemName: "checkmark").font(.system(size: 8, weight: .black)).foregroundStyle(Theme.window) }
                    }
                    .frame(width: 14, height: 14)
                Text(title).font(.system(size: 11)).foregroundStyle(Theme.textSecondary)
            }
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .opacity(isEnabled ? 1 : 0.44)
        .accessibilityAddTraits(isOn ? .isSelected : [])
    }
}
