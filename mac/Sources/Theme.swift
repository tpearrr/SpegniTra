import SwiftUI

extension Color {
    init(hex: UInt32) {
        self.init(.sRGB, red: Double(hex >> 16 & 0xFF) / 255, green: Double(hex >> 8 & 0xFF) / 255, blue: Double(hex & 0xFF) / 255)
    }
}

/// Stessa palette della versione Windows (src/Theme.cs).
enum Theme {
    static let window = Color(hex: 0x0B0E14)
    static let card = Color(hex: 0x131924)
    static let cardHover = Color(hex: 0x1A2232)
    static let recessed = Color(hex: 0x0F141E)
    static let elevated = Color(hex: 0x171E2C)
    static let track = Color(hex: 0x1A2333)
    static let border = Color(hex: 0x1F293B)
    static let borderHover = Color(hex: 0x303E56)
    static let text = Color(hex: 0xF1F5F9)
    static let textSecondary = Color(hex: 0x94A3B8)
    static let textMuted = Color(hex: 0x64748B)
    static let danger = Color(hex: 0xFF5D6C)
    static let warning = Color(hex: 0xFBBF24)

    static let contentWidth: CGFloat = 438
    static let windowSize = CGSize(width: 484, height: 656)
}

extension PowerAction {
    var accent: Color {
        switch self {
        case .shutdown: return Color(hex: 0xFF5D6C)
        case .restart: return Color(hex: 0x38BDF8)
        case .sleep: return Color(hex: 0x818CF8)
        case .display: return Color(hex: 0x34D399)
        case .logout: return Color(hex: 0xFBBF24)
        case .lock: return Color(hex: 0x93C5FD)
        }
    }

    var accentEnd: Color {
        switch self {
        case .shutdown: return Color(hex: 0xFF8A5B)
        case .restart: return Color(hex: 0x60A5FA)
        case .sleep: return Color(hex: 0xA78BFA)
        case .display: return Color(hex: 0x2DD4BF)
        case .logout: return Color(hex: 0xFB923C)
        case .lock: return Color(hex: 0x67E8F9)
        }
    }

    var gradient: LinearGradient {
        LinearGradient(colors: [accent, accentEnd], startPoint: .topLeading, endPoint: .bottomTrailing)
    }
}

/// Pulsante rettangolare con bordo, hover e pressione.
struct PanelButtonStyle: ButtonStyle {
    var background: AnyShapeStyle = AnyShapeStyle(Theme.card)
    var hover: AnyShapeStyle = AnyShapeStyle(Theme.cardHover)
    var border: Color = Theme.border
    var foreground: Color = Theme.text
    var radius: CGFloat = 11

    func makeBody(configuration: Configuration) -> some View {
        PanelButtonBody(configuration: configuration, style: self)
    }

    private struct PanelButtonBody: View {
        let configuration: Configuration
        let style: PanelButtonStyle
        @Environment(\.isEnabled) private var isEnabled
        @State private var hovering = false

        var body: some View {
            let shape = RoundedRectangle(cornerRadius: style.radius, style: .continuous)
            configuration.label
                .frame(maxWidth: .infinity, maxHeight: .infinity)
                .foregroundStyle(style.foreground)
                .background(hovering ? style.hover : style.background, in: shape)
                .overlay(shape.strokeBorder(style.border))
                .contentShape(shape)
                .opacity(isEnabled ? (configuration.isPressed ? 0.8 : 1) : 0.38)
                .onHover { hovering = $0 }
        }
    }
}

struct IconButton: View {
    let symbol: String
    let help: String
    var size: CGFloat = 13
    var width: CGFloat = 32
    var tint: Color = Theme.textSecondary
    let action: () -> Void

    var body: some View {
        Button(action: action) {
            Image(systemName: symbol).font(.system(size: size, weight: .semibold))
        }
        .buttonStyle(PanelButtonStyle(background: AnyShapeStyle(.clear), border: .clear, foreground: tint, radius: 7))
        .frame(width: width, height: 26)
        .help(help)
        .accessibilityLabel(help)
    }
}

/// SwiftUI su macOS non espone la rotella: un solo monitor inoltra gli eventi alla vista sotto il puntatore.
@MainActor
final class ScrollRouter {
    static let shared = ScrollRouter()
    private var owner: AnyHashable?
    private var handler: ((NSEvent) -> Void)?

    private init() {
        NSEvent.addLocalMonitorForEvents(matching: .scrollWheel) { [weak self] event in
            let handled = MainActor.assumeIsolated {
                self?.handler?(event) != nil
            }
            return handled ? nil : event
        }
    }

    func setHover(_ hovering: Bool, owner: AnyHashable, handler: @escaping (NSEvent) -> Void) {
        if hovering {
            self.owner = owner
            self.handler = handler
        } else if self.owner == owner {
            self.owner = nil
            self.handler = nil
        }
    }
}
