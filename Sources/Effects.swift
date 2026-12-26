import AppKit

/// Hand-drawn extras around the character: speech bubble, Zzz, hearts, stars, tap marks.
enum Effects {
    static func active(_ a: Animator) -> Bool {
        if a.toyShow > 0.02 { return true }
        switch a.act {
        case .leftPaw, .rightPaw, .bothPaws, .sleep, .meow, .purr, .fall, .bonk: return true
        default: return false
        }
    }

    static func draw(_ c: CGContext, _ a: Animator, _ f: RigFrame, _ s: Style, bones: Bool = false) {
        let t = CGFloat(a.t), head = CGPoint(x: CGFloat(f.head.x), y: CGFloat(f.head.y)), top = CGFloat(f.earTop.y)
        let accent = NSColor(hex: s.accent), white = NSColor(hex: "FAFAF7")
        c.setLineCap(.round); c.setLineJoin(.round)
        if a.toyShow > 0.02 { Plaything.draw(c, a) }
        switch a.act {
        case .leftPaw, .rightPaw, .bothPaws:
            let k = (t - 0.09) / 0.3
            guard k > 0, k < 1 else { break }
            let p = CGPoint(x: CGFloat(f.paw.x), y: CGFloat(f.paw.y)), dir = CGFloat(a.heading)
            let base = atan2(sin(dir) * 0.42, cos(dir))
            for i in -2...2 {
                let g = base + CGFloat(i) * 0.5, r0 = 9 + 7 * k, r1 = r0 + 7 * (1 - k * 0.6)
                let u = CGPoint(x: cos(g), y: sin(g) * 0.75)
                line(c, [CGPoint(x: p.x + u.x * r0, y: p.y + u.y * r0), CGPoint(x: p.x + u.x * r1, y: p.y + u.y * r1)], NSColor(white: 0.1, alpha: 1 - k), 1.7, halo: white.withAlphaComponent(0.8 * (1 - k)))
            }
        case .sleep where t > 1.2:
            for i in 0..<3 {
                let k = ((t - 1.2) / 2.7 + CGFloat(i) / 3).truncatingRemainder(dividingBy: 1)
                guard t - 1.2 > CGFloat(i) * 0.9 * 0 else { continue }
                text(c, "Z", at: CGPoint(x: head.x + 12 + 17 * k + sin(k * 7) * 2, y: top + 2 + 36 * k), size: 9 + 9 * k, color: NSColor(white: 0.15, alpha: min(1, k * 6) * (1 - k)), halo: white, tilt: 0.15)
            }
        case .meow:
            let pop = min(1, t / 0.13), out = max(0, (t - 0.88) / 0.22), k = (pop < 1 ? pop * 1.12 : 1) * (1 - out * 0.35)
            let size = (0.62 + 0.5 * CGFloat(a.loudness)) * k, alpha = 1 - out
            guard size > 0.05 else { break }
            let say = s.call(a.echo)
            c.saveGState(); c.setAlpha(alpha)
            let left: CGFloat = cos(CGFloat(a.heading)) > 0.2 ? 1 : -1
            let font = bubbleFont(23, say), w = max(60, (say as NSString).size(withAttributes: [.font: font]).width + 28)
            let half = w / 2 * size
            let cx = min(max(head.x + left * 26, half + 4), CGFloat(canvasW) - half - 4), cy = min(top + 24, CGFloat(canvasH) - 21)
            c.translateBy(x: cx, y: cy); c.scaleBy(x: size, y: size)
            for (x, y, r) in [(-left * 14, -24.0, 4.2), (-left * 18, -32.0, 2.6)] as [(CGFloat, CGFloat, CGFloat)] { oval(c, CGRect(x: x - r, y: y - r * 0.85, width: 2 * r, height: 1.7 * r), 2) }
            let wob = sin(t * 18) * 0.02
            c.rotate(by: wob + 0.02)
            oval(c, CGRect(x: -w / 2, y: -17, width: w, height: 34), 3)
            text(c, say, at: .zero, size: 23, color: NSColor(white: 0.04, alpha: 1), halo: nil, tilt: 0.03)
            c.restoreGState()
        case .purr:
            for i in 0..<4 {
                let k = t / 1.5 - CGFloat(i) * 0.16
                guard k > 0, k < 1 else { continue }
                let side: CGFloat = i % 2 == 0 ? 1 : -1
                heart(c, CGPoint(x: head.x + side * (17 + CGFloat(i) * 4) + sin(k * 8) * 2, y: top - 8 + 34 * k), 5.5 + CGFloat(i % 3) * 1.6, accent.withAlphaComponent(1 - k * k), white.withAlphaComponent(1 - k * k))
            }
            let v = sin(t * 45) * 1
            for side in [CGFloat(-1), 1] { for (i, r) in [CGFloat(46), 51].enumerated() {
                let q = CGMutablePath(), x = 120 + side * (r + v)
                q.move(to: CGPoint(x: x, y: 82)); q.addQuadCurve(to: CGPoint(x: x, y: 104), control: CGPoint(x: x + side * 5, y: 93))
                c.addPath(q); c.setStrokeColor(NSColor(white: 0.45, alpha: i == 0 ? 0.75 : 0.35).cgColor); c.setLineWidth(1.6); c.strokePath()
            } }
        case .bonk, .fall where t > 0.8:
            let wall = a.act == .bonk; if wall { pow(c, a, t) }
            let fade = wall ? min(1, (t - 1.1) * 4) * min(1, (2.8 - t) * 4) : min(1, (t - 0.8) * 5) * min(1, max(0, (2.6 - t) * 4)); if fade <= 0 { break }
            for i in 0..<5 {
                let g = CGFloat(i) / 5 * 2 * .pi + t * 4
                star(c, CGPoint(x: head.x + cos(g) * 23, y: head.y + 27 + sin(g) * 7), 4.2 + sin(g) * -1, accent.withAlphaComponent(fade), white.withAlphaComponent(fade))
            }
        default: break
        }
        if bones {
            let cols = ["E8536B", "4FB3E0", "E8536B", "4FB3E0", "9A6BE8", "E5B437", "62D08C", "62D08C"]
            for (i, b) in f.bones.enumerated() {
                let col = NSColor(hex: cols[i % cols.count]), pts = b.map { CGPoint(x: CGFloat($0.x), y: CGFloat($0.y)) }
                line(c, pts, col, 1.3, halo: nil)
                for p in pts { let r: CGFloat = 1.5; c.setFillColor(.white); c.fillEllipse(in: CGRect(x: p.x - r, y: p.y - r, width: 2 * r, height: 2 * r)); c.setStrokeColor(col.cgColor); c.setLineWidth(0.7); c.strokeEllipse(in: CGRect(x: p.x - r, y: p.y - r, width: 2 * r, height: 2 * r)) }
            }
        }
    }

    /// The comic burst when it runs into a wall. Every word has its own shape of star.
    private static func pow(_ c: CGContext, _ a: Animator, _ t: CGFloat) {
        let grow = min(1, t / 0.09), end = max(0, (t - 1.15) / 0.2), pop = t < 0.09 ? 0.3 + 0.9 * grow : 1 + 0.2 * max(0, 1 - (t - 0.09) / 0.12), size = pop * (1 - 0.5 * end), al = 1 - end; if al <= 0 { return }
        let say = L("pow.\(a.pow + 1)"), n = 11 + a.pow % 3 * 2, wide = (say as NSString).size(withAttributes: [.font: bubbleFont(23, say)]).width, w = min(wide, 130), rx = w / 2 + 25, ry: CGFloat = 34, seed = Double(a.pow)
        let x0 = min(max(120 + CGFloat(cos(a.heading)) * 26, rx * 1.12 + 3), CGFloat(canvasW) - rx * 1.12 - 3), turn: CGFloat = (a.pow % 2 == 0 ? 7 : -7) + sin(t * 30) * 2 * max(0, 1 - t * 2)
        func burst(_ k: CGFloat) -> CGPath {
            let p = CGMutablePath()
            for i in 0..<2 * n { let q = Double(i) * .pi / Double(n) + 0.3 + seed, r = CGFloat(i % 2 == 0 ? 1 + 0.12 * sin(Double(i) * 2.7 + seed * 1.9) : 0.7) * k, o = CGPoint(x: CGFloat(cos(q)) * rx * r, y: CGFloat(sin(q)) * ry * r); i == 0 ? p.move(to: o) : p.addLine(to: o) }
            p.closeSubpath(); return p
        }
        c.saveGState(); c.setAlpha(al); c.translateBy(x: x0, y: 156); c.rotate(by: turn * .pi / 180); c.scaleBy(x: size, y: size)
        let ink = NSColor(white: 0.04, alpha: 1), star = burst(1)
        c.addPath(star); c.setStrokeColor(NSColor(hex: "FAFAF7").cgColor); c.setLineWidth(7); c.strokePath(); c.addPath(star); c.setStrokeColor(ink.cgColor); c.setLineWidth(3); c.strokePath()
        c.addPath(star); c.setFillColor(NSColor(hex: "FFD52E").cgColor); c.fillPath(); c.addPath(burst(0.8)); c.setFillColor(NSColor(hex: "FFF3A6").cgColor); c.fillPath()
        let font = 23 * min(1, 130 / max(1, wide)); text(c, say, at: CGPoint(x: 1.3, y: -1.5), size: font, color: ink, halo: ink, tilt: 0.03); text(c, say, at: .zero, size: font, color: NSColor(hex: a.pow % 3 == 1 ? "F2571B" : "E0252F"), halo: ink, tilt: 0.03)
        c.restoreGState()
    }

    private static func line(_ c: CGContext, _ p: [CGPoint], _ col: NSColor, _ w: CGFloat, halo: NSColor?) {
        if let halo { c.addLines(between: p); c.setLineWidth(w + 2.4); c.setStrokeColor(halo.cgColor); c.strokePath() }
        c.addLines(between: p); c.setLineWidth(w); c.setStrokeColor(col.cgColor); c.strokePath()
    }
    private static func oval(_ c: CGContext, _ r: CGRect, _ w: CGFloat) {
        c.setFillColor(.white); c.fillEllipse(in: r); c.setStrokeColor(NSColor(white: 0.04, alpha: 1).cgColor); c.setLineWidth(w); c.strokeEllipse(in: r)
        if r.width > 30 { c.setLineWidth(w * 0.55); c.strokeEllipse(in: r.insetBy(dx: -0.6, dy: 1).offsetBy(dx: 1.1, dy: -0.8)) }
    }
    /// The hand-written font has no Chinese, Japanese or Korean, and what macOS puts in its place is thin. The heavy system font suits a shout better.
    static func bubbleFont(_ s: CGFloat, _ t: String = "") -> NSFont { (t.unicodeScalars.contains { $0.value >= 0x2E80 && $0.value < 0x10000 } ? nil : NSFont(name: "ChalkboardSE-Bold", size: s)) ?? .systemFont(ofSize: s, weight: .black) }
    private static func text(_ c: CGContext, _ s: String, at p: CGPoint, size: CGFloat, color: NSColor, halo: NSColor?, tilt: CGFloat) {
        let font = bubbleFont(size, s), lang = NSAttributedString.Key(kCTLanguageAttributeName as String), code = Lang.now?.code ?? "en"      // Chinese and Japanese share characters but not shapes
        c.saveGState(); c.translateBy(x: p.x, y: p.y); c.rotate(by: tilt)
        let old = NSGraphicsContext.current; NSGraphicsContext.current = NSGraphicsContext(cgContext: c, flipped: false)
        let a = NSAttributedString(string: s, attributes: [.font: font, .foregroundColor: color, lang: code]), z = a.size(), at = CGPoint(x: -z.width / 2, y: -z.height / 2)
        if let halo { NSAttributedString(string: s, attributes: [.font: font, .strokeColor: halo.withAlphaComponent(color.alphaComponent * 0.9), .strokeWidth: 22]).draw(at: at) }
        a.draw(at: at)
        NSGraphicsContext.current = old; c.restoreGState()
    }
    private static func shape(_ c: CGContext, _ p: CGPath, _ col: NSColor, _ halo: NSColor) {
        c.addPath(p); c.setStrokeColor(halo.cgColor); c.setLineWidth(2.4); c.strokePath(); c.addPath(p); c.setFillColor(col.cgColor); c.fillPath()
    }
    private static func heart(_ c: CGContext, _ o: CGPoint, _ r: CGFloat, _ col: NSColor, _ halo: NSColor) {
        let p = CGMutablePath(); func q(_ x: CGFloat, _ y: CGFloat) -> CGPoint { CGPoint(x: o.x + x * r, y: o.y + y * r) }
        p.move(to: q(0, -0.9)); p.addCurve(to: q(0, 0.5), control1: q(-1.5, 0.1), control2: q(-0.8, 1.25)); p.addCurve(to: q(0, -0.9), control1: q(0.8, 1.25), control2: q(1.5, 0.1)); p.closeSubpath()
        shape(c, p, col, halo)
    }
    private static func star(_ c: CGContext, _ o: CGPoint, _ r: CGFloat, _ col: NSColor, _ halo: NSColor) {
        let p = CGMutablePath()
        for i in 0..<10 { let g = CGFloat(i) / 10 * 2 * .pi + .pi / 2, k = i % 2 == 0 ? r : r * 0.48, q = CGPoint(x: o.x + cos(g) * k, y: o.y + sin(g) * k); i == 0 ? p.move(to: q) : p.addLine(to: q) }
        p.closeSubpath(); shape(c, p, col, halo)
    }
}
