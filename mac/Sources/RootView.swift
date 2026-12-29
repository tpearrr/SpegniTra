import SwiftUI

struct RootView: View {
    @ObservedObject var model: TimerModel
    @ObservedObject var settings: AppSettings
    let start: () -> Void
    let hide: () -> Void

    private var showsTimer: Bool { model.isActive && model.showsTimer }
    private var accentAction: PowerAction { showsTimer ? model.action : settings.action }

    var body: some View {
        VStack(spacing: 0) {
            header
            ZStack {
                if showsTimer {
                    TimerView(model: model, settings: settings).transition(.opacity)
                } else {
                    HomeView(model: model, settings: settings, start: start).transition(.opacity)
                }
            }
            .animation(.easeOut(duration: 0.18), value: showsTimer)
            .padding(.top, 4)
            .frame(maxHeight: .infinity)
            footer
        }
        .frame(width: Theme.windowSize.width, height: Theme.windowSize.height)
        .background(alignment: .top) {
            LinearGradient(colors: [accentAction.accent.opacity(0.09), .clear], startPoint: .top, endPoint: .bottom).frame(height: 150)
        }
        .background(Theme.window)
        .ignoresSafeArea()
        .preferredColorScheme(.dark)
        .onChange(of: settings.keepAwake) { model.updateAwake() }
    }

    /// Lo spazio a sinistra è occupato dai tre pulsanti della finestra.
    private var header: some View {
        HStack(spacing: 8) {
            if showsTimer {
                IconButton(symbol: "arrow.left", help: "Torna alla home (il timer continua)", tint: Theme.text) { model.showsTimer = false }
            }
            Image(systemName: "power").font(.system(size: 11, weight: .bold)).foregroundStyle(Theme.text)
                .frame(width: 20, height: 20)
                .background(accentAction.gradient, in: RoundedRectangle(cornerRadius: 6))
            Text("SpegniTra").font(.system(size: 13.5, weight: .bold)).foregroundStyle(Theme.text)
            Spacer()
            IconButton(symbol: settings.alwaysOnTop ? "pin.fill" : "pin", help: "Sempre in primo piano",
                       tint: settings.alwaysOnTop ? Color(hex: 0x38BDF8) : Theme.textSecondary) { settings.alwaysOnTop.toggle() }
            IconButton(symbol: "menubar.arrow.up.rectangle", help: "Nascondi nella barra dei menu", action: hide)
        }
        .frame(height: 28)
        .padding(.leading, 78).padding(.trailing, 10)
        .frame(height: 44, alignment: .top)
    }

    private var footer: some View {
        HStack {
            Text(model.isActive ? "Timer attivo" : "Nessun timer attivo")
            Spacer()
            Text("SpegniTra per Mac")
        }
        .font(.system(size: 10.5)).foregroundStyle(Theme.textMuted)
        .padding(.horizontal, 24)
        .frame(height: 32)
        .overlay(alignment: .top) { Rectangle().fill(Color(hex: 0x161D2B)).frame(height: 1) }
    }
}
