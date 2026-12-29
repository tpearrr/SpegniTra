import CoreText
import SwiftUI

/// Il primo è l'anello classico; gli altri tre sono pensati per essere letti da circa 3 metri.
enum DialStyle: Int, CaseIterable {
    case ring, row, stacked, minutes
}

struct RingDial: View {
    @ObservedObject var model: TimerModel

    var body: some View {
        let action = model.action
        ZStack {
            Circle().stroke(Theme.track, lineWidth: 11)
            if model.progress > 0.001 {
                arc.stroke(action.gradient, style: StrokeStyle(lineWidth: 16, lineCap: .round))
                    .opacity(0.5).blur(radius: 7)
                arc.stroke(action.gradient, style: StrokeStyle(lineWidth: 11, lineCap: .round))
            }
            VStack(spacing: 0) {
                Label(action.noun.uppercased(), systemImage: action.symbol)
                    .font(.system(size: 10, weight: .bold))
                    .foregroundStyle(action.accent)
                    .padding(.horizontal, 9).padding(.vertical, 4)
                    .background(action.accent.opacity(0.12), in: Capsule())
                    .overlay(Capsule().strokeBorder(action.accent.opacity(0.37)))
                    .padding(.bottom, 6)
                Text(TimeFormat.clock(model.secondsLeft))
                    .font(.system(size: 64, weight: .semibold).monospacedDigit())
                    .foregroundStyle(Theme.text)
                    .lineLimit(1).minimumScaleFactor(0.5)
                    .frame(width: 246)
                Text(model.isWaiting ? "Scaduto in stop" : "Previsto · \(TimeFormat.hourMinute(model.target))")
                    .font(.system(size: 12)).foregroundStyle(Theme.textSecondary)
                    .padding(.top, 4).padding(.bottom, 10)
                HStack(spacing: 6) {
                    Circle().fill(model.isWaiting ? Theme.warning : action.accent).frame(width: 7, height: 7)
                    Text(model.isWaiting ? "IN ATTESA" : "IN CORSO")
                        .font(.system(size: 9.8, weight: .bold)).foregroundStyle(Theme.textMuted)
                }
            }
        }
        .frame(width: 300, height: 300)
    }

    private var arc: some Shape {
        Circle().trim(from: 0, to: model.progress).rotation(.degrees(-90))
    }
}

/// Quadranti a cifre giganti: le cifre sono tracciati scalati sulla loro altezza reale,
/// così riempiono lo spazio senza i margini di riga del font.
struct DistanceDial: View {
    let style: DialStyle
    let seconds: Int
    let progress: Double
    let action: PowerAction

    static let size = CGSize(width: 436, height: 330)
    private static let digits = DigitShapes()
    private static let maxDigitsWidth: CGFloat = 428
    private static let colonRatio: CGFloat = 0.26
    private static let labelHeight: CGFloat = 24
    private static let bar: CGFloat = 16

    var body: some View {
        Canvas { context, size in
            switch style {
            case .minutes: drawMinutes(context, size)
            case .stacked: drawStacked(context, size)
            default: drawRow(context, size)
            }
        }
        .frame(width: Self.size.width, height: Self.size.height)
        .accessibilityLabel("Tempo rimanente \(TimeFormat.human(seconds))")
    }

    private var parts: (first: String, second: String, firstLabel: String, secondLabel: String) {
        if seconds >= 3600 {
            return (pad(seconds / 3600), pad(seconds % 3600 / 60), "ORE", "MIN")
        }
        return (pad(seconds / 60), pad(seconds % 60), "MIN", "SEC")
    }

    private func pad(_ value: Int) -> String { String(format: "%02d", value) }

    private func width(_ text: String, _ height: CGFloat) -> CGFloat {
        CGFloat(text.count) * Self.digits.cellRatio * height
    }

    private func drawRow(_ context: GraphicsContext, _ size: CGSize) {
        let p = parts
        let count = CGFloat(p.first.count + p.second.count)
        let h = Self.maxDigitsWidth / (count * Self.digits.cellRatio + Self.colonRatio)
        let firstWidth = width(p.first, h), secondWidth = width(p.second, h), colon = Self.colonRatio * h
        let x = (size.width - firstWidth - colon - secondWidth) / 2
        let y = (size.height - (h + 18 + Self.labelHeight + 26 + Self.bar)) / 2

        drawDigits(context, p.first, x: x, y: y, height: h)
        let dot = h * 0.075, colonX = x + firstWidth + colon / 2
        for position in [0.30, 0.74] {
            let rect = CGRect(x: colonX - dot, y: y + h * position - dot, width: dot * 2, height: dot * 2)
            context.fill(Path(ellipseIn: rect), with: .color(Theme.text))
        }
        let secondX = x + firstWidth + colon
        drawDigits(context, p.second, x: secondX, y: y, height: h)

        let labelY = y + h + 18
        drawLabel(context, p.firstLabel, centerX: x + firstWidth / 2, top: labelY)
        drawLabel(context, p.secondLabel, centerX: secondX + secondWidth / 2, top: labelY)
        drawBar(context, CGRect(x: 12, y: labelY + Self.labelHeight + 26, width: size.width - 24, height: Self.bar))
    }

    private func drawStacked(_ context: GraphicsContext, _ size: CGSize) {
        let gap: CGFloat = 26, barX: CGFloat = 12, labelWidth: CGFloat = 60
        let p = parts
        let left = barX + Self.bar + 24
        let available = size.width - left - labelWidth - 14
        let columns = CGFloat(max(p.first.count, p.second.count))
        let h = min((size.height - gap - 8) / 2, available / (columns * Self.digits.cellRatio))
        let block = columns * Self.digits.cellRatio * h
        let x = left + (available - block) / 2
        let top = (size.height - (2 * h + gap)) / 2
        let labelX = x + block + 14 + labelWidth / 2

        for (text, label, y) in [(p.first, p.firstLabel, top), (p.second, p.secondLabel, top + h + gap)] {
            drawDigits(context, text, x: x + block - width(text, h), y: y, height: h)
            drawLabel(context, label, centerX: labelX, top: y + h - Self.labelHeight)
        }
        drawBar(context, CGRect(x: barX, y: top, width: Self.bar, height: 2 * h + gap))
    }

    private func drawMinutes(_ context: GraphicsContext, _ size: CGSize) {
        let lastMinute = seconds <= 60
        let value = lastMinute ? seconds : (seconds + 59) / 60
        let text = String(value)
        let label = lastMinute ? (value == 1 ? "SECONDO" : "SECONDI") : "MINUTI"
        let below = 18 + Self.labelHeight + 22 + Self.bar
        let h = min(size.height - below - 12, Self.maxDigitsWidth / (CGFloat(text.count) * Self.digits.cellRatio))
        let y = (size.height - h - below) / 2

        drawDigits(context, text, x: (size.width - width(text, h)) / 2, y: y, height: h)
        drawLabel(context, label, centerX: size.width / 2, top: y + h + 18)
        drawBar(context, CGRect(x: 12, y: y + h + below - Self.bar, width: size.width - 24, height: Self.bar))
    }

    private func drawDigits(_ context: GraphicsContext, _ text: String, x: CGFloat, y: CGFloat, height: CGFloat) {
        let cell = Self.digits.cellRatio * height
        for (index, character) in text.enumerated() {
            guard let digit = character.wholeNumberValue else { continue }
            let path = Self.digits.path(digit, height: height, cellX: x + CGFloat(index) * cell, y: y)
            context.fill(path, with: .color(Theme.text))
        }
    }

    private func drawLabel(_ context: GraphicsContext, _ text: String, centerX: CGFloat, top: CGFloat) {
        let label = Text(text).font(.system(size: 24, weight: .bold)).foregroundColor(Theme.textSecondary)
        context.draw(label, at: CGPoint(x: centerX, y: top + Self.labelHeight / 2), anchor: .center)
    }

    /// Orizzontale si svuota verso sinistra, verticale verso il basso.
    private func drawBar(_ context: GraphicsContext, _ rect: CGRect) {
        let radius = Self.bar / 2
        context.fill(Path(roundedRect: rect, cornerRadius: radius), with: .color(Theme.track))
        guard progress > 0 else { return }
        var filled = rect
        if rect.width > rect.height {
            filled.size.width = max(Self.bar, rect.width * progress)
        } else {
            filled.size.height = max(Self.bar, rect.height * progress)
            filled.origin.y = rect.maxY - filled.height
        }
        let shading = GraphicsContext.Shading.linearGradient(
            Gradient(colors: [action.accent, action.accentEnd]),
            startPoint: filled.origin, endPoint: CGPoint(x: filled.maxX, y: filled.maxY))
        context.fill(Path(roundedRect: filled, cornerRadius: radius), with: shading)
    }
}

/// Contorni delle cifre 0–9 estratti una sola volta dal font di sistema.
private struct DigitShapes {
    /// Larghezza della cella rispetto all'altezza della cifra.
    let cellRatio: CGFloat
    private let paths: [CGPath]
    private let advances: [CGFloat]
    private let reference: CGRect

    init() {
        let font = NSFont.monospacedDigitSystemFont(ofSize: 100, weight: .semibold) as CTFont
        var glyphs = [CGGlyph](repeating: 0, count: 10)
        let characters = Array("0123456789".utf16)
        CTFontGetGlyphsForCharacters(font, characters, &glyphs, 10)
        var sizes = [CGSize](repeating: .zero, count: 10)
        CTFontGetAdvancesForGlyphs(font, .horizontal, glyphs, &sizes, 10)

        paths = glyphs.map { CTFontCreatePathForGlyph(font, $0, nil) ?? CGMutablePath() }
        advances = sizes.map(\.width)
        reference = paths[0].boundingBoxOfPath
        cellRatio = (advances.max() ?? 0) / reference.height
    }

    func path(_ digit: Int, height: CGFloat, cellX: CGFloat, y: CGFloat) -> Path {
        let scale = height / reference.height
        let inset = (cellRatio * height - advances[digit] * scale) / 2
        // I tracciati CoreText hanno l'asse y verso l'alto.
        let transform = CGAffineTransform(a: scale, b: 0, c: 0, d: -scale, tx: cellX + inset, ty: y + reference.maxY * scale)
        return Path(paths[digit]).applying(transform)
    }
}
