// Setzt aus der Logo-Aufnahme (Bild + Freisteller) die macOS-Kachel des Spiels zusammen.
// Aufruf: swift Tools/logo.swift <bild.png> <maske.png> <auge.txt> <ziel.png> [zoom] [versatzX] [versatzY]
// Die Kachel folgt Apples Raster: 1024er Fläche, darin die stetig gerundete Form mit 824 Punkten Kantenlänge.
import Foundation
import CoreGraphics
import ImageIO
import SwiftUI
import UniformTypeIdentifiers

let args = CommandLine.arguments
guard args.count >= 5 else { print("Aufruf: logo.swift bild maske auge ziel [zoom dx dy]"); exit(1) }
let zoom = args.count > 5 ? CGFloat(Double(args[5]) ?? 1.0) : 1.0
let shiftX = args.count > 6 ? CGFloat(Double(args[6]) ?? 0.0) : 0.0
let shiftY = args.count > 7 ? CGFloat(Double(args[7]) ?? 0.0) : 0.0

func load(_ path: String) -> CGImage {
    guard let src = CGImageSourceCreateWithURL(URL(fileURLWithPath: path) as CFURL, nil), let img = CGImageSourceCreateImageAtIndex(src, 0, nil) else {
        print("Bild fehlt: \(path)"); exit(1)
    }
    return img
}

let space = CGColorSpace(name: CGColorSpace.sRGB)!

/// Bild als RGBA-Bytes (Farbe mit Alpha vormultipliziert, Zeile 0 oben).
func bytes(_ img: CGImage) -> [UInt8] {
    let w = img.width, h = img.height
    var data = [UInt8](repeating: 0, count: w * h * 4)
    data.withUnsafeMutableBytes { buf in
        let ctx = CGContext(data: buf.baseAddress, width: w, height: h, bitsPerComponent: 8, bytesPerRow: w * 4, space: space, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
        ctx.draw(img, in: CGRect(x: 0, y: 0, width: w, height: h))
    }
    return data
}

func color(_ r: Double, _ g: Double, _ b: Double, _ a: Double = 1) -> CGColor { CGColor(colorSpace: space, components: [CGFloat(r), CGFloat(g), CGFloat(b), CGFloat(a)])! }

// ---------------------------------------------------------------- Freisteller: Farbe aus dem Bild, Deckung aus der Maske
let picture = load(args[1]), matte = load(args[2])
let W = picture.width, H = picture.height
var rgb = bytes(picture)
let alpha = bytes(matte)
for i in 0..<(W * H) {
    let a = Int(alpha[i * 4 + 3])
    rgb[i * 4] = UInt8(Int(rgb[i * 4]) * a / 255)
    rgb[i * 4 + 1] = UInt8(Int(rgb[i * 4 + 1]) * a / 255)
    rgb[i * 4 + 2] = UInt8(Int(rgb[i * 4 + 2]) * a / 255)
    rgb[i * 4 + 3] = UInt8(a)
}
let cutout: CGImage = rgb.withUnsafeMutableBytes { buf in
    CGContext(data: buf.baseAddress, width: W, height: H, bitsPerComponent: 8, bytesPerRow: W * 4, space: space, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!.makeImage()!
}

var eyeX: CGFloat = 0.5, eyeY: CGFloat = 0.5
if let text = try? String(contentsOfFile: args[3], encoding: .utf8) {
    let parts = text.split(whereSeparator: { $0 == " " || $0 == "\n" }).compactMap { Double($0) }
    if parts.count >= 2 { eyeX = CGFloat(parts[0]); eyeY = CGFloat(parts[1]) }
}

// ---------------------------------------------------------------- Kachel
let size: CGFloat = 1024
let ctx = CGContext(data: nil, width: Int(size), height: Int(size), bitsPerComponent: 8, bytesPerRow: 0, space: space, bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue)!
ctx.interpolationQuality = .high
let tile = CGRect(x: 100, y: 100, width: 824, height: 824)
let shape = RoundedRectangle(cornerRadius: 185.4, style: .continuous).path(in: tile).cgPath

// Schatten unter der Kachel
ctx.saveGState()
ctx.setShadow(offset: CGSize(width: 0, height: -14), blur: 30, color: color(0, 0, 0, 0.42))
ctx.addPath(shape)
ctx.setFillColor(color(0.03, 0.10, 0.13))
ctx.fillPath()
ctx.restoreGState()

ctx.saveGState()
ctx.addPath(shape)
ctx.clip()

// Grund: Abendhimmel von Petrol nach tiefem Blaugrün
let sky = CGGradient(colorsSpace: space, colors: [color(0.02, 0.08, 0.11), color(0.05, 0.20, 0.25), color(0.10, 0.36, 0.40)] as CFArray, locations: [0, 0.55, 1])!
ctx.drawLinearGradient(sky, start: CGPoint(x: tile.midX, y: tile.minY), end: CGPoint(x: tile.midX, y: tile.maxY), options: [])

// tiefe Sonne hinter dem Kopf: große, weiche Scheibe mit Hof
let sun = CGPoint(x: tile.minX + tile.width * 0.56, y: tile.minY + tile.height * 0.58)
let halo = CGGradient(colorsSpace: space, colors: [color(1.0, 0.62, 0.26, 0.55), color(1.0, 0.45, 0.20, 0.18), color(1.0, 0.40, 0.2, 0)] as CFArray, locations: [0, 0.5, 1])!
ctx.drawRadialGradient(halo, startCenter: sun, startRadius: tile.width * 0.20, endCenter: sun, endRadius: tile.width * 0.72, options: [])
let disc = CGGradient(colorsSpace: space, colors: [color(1.0, 0.86, 0.56), color(1.0, 0.62, 0.30), color(0.93, 0.36, 0.20)] as CFArray, locations: [0, 0.55, 1])!
ctx.saveGState()
ctx.addEllipse(in: CGRect(x: sun.x - tile.width * 0.33, y: sun.y - tile.width * 0.33, width: tile.width * 0.66, height: tile.width * 0.66))
ctx.clip()
ctx.drawLinearGradient(disc, start: CGPoint(x: sun.x, y: sun.y + tile.width * 0.33), end: CGPoint(x: sun.x, y: sun.y - tile.width * 0.33), options: [])
ctx.restoreGState()

// Roboter mit weichem Schatten auf dem Grund
let side = tile.width * zoom
let place = CGRect(x: tile.midX - side / 2 + shiftX * tile.width, y: tile.midY - side / 2 + shiftY * tile.height, width: side, height: side)
ctx.saveGState()
ctx.setShadow(offset: CGSize(width: -10, height: -16), blur: 36, color: color(0, 0.03, 0.05, 0.55))
ctx.draw(cutout, in: place)
ctx.restoreGState()

// Lichtschein des Auges
let eye = CGPoint(x: place.minX + eyeX * place.width, y: place.minY + eyeY * place.height)
ctx.saveGState()
ctx.setBlendMode(.screen)
let glow = CGGradient(colorsSpace: space, colors: [color(0.45, 1.0, 0.72, 0.60), color(0.2, 1.0, 0.6, 0.20), color(0.1, 1.0, 0.5, 0)] as CFArray, locations: [0, 0.35, 1])!
ctx.drawRadialGradient(glow, startCenter: eye, startRadius: 0, endCenter: eye, endRadius: tile.width * 0.17 * zoom, options: [])
ctx.restoreGState()

// Glas: weicher Glanz über der oberen Hälfte
let sheen = CGGradient(colorsSpace: space, colors: [color(1, 1, 1, 0.16), color(1, 1, 1, 0.03), color(1, 1, 1, 0)] as CFArray, locations: [0, 0.45, 1])!
ctx.drawLinearGradient(sheen, start: CGPoint(x: tile.midX, y: tile.maxY), end: CGPoint(x: tile.midX, y: tile.midY - 40), options: [])
// dunkler Fuß
let foot = CGGradient(colorsSpace: space, colors: [color(0, 0.02, 0.04, 0.30), color(0, 0, 0, 0)] as CFArray, locations: [0, 1])!
ctx.drawLinearGradient(foot, start: CGPoint(x: tile.midX, y: tile.minY), end: CGPoint(x: tile.midX, y: tile.minY + 200), options: [])
ctx.restoreGState()

// Glaskante: helle Lichtlinie oben, dunkle unten, beide innerhalb der Form
ctx.saveGState()
ctx.addPath(shape)
ctx.clip()
ctx.addPath(shape)
ctx.setLineWidth(7)
ctx.replacePathWithStrokedPath()
ctx.clip()
let edge = CGGradient(colorsSpace: space, colors: [color(1, 1, 1, 0.55), color(1, 1, 1, 0.10), color(0, 0, 0, 0.22)] as CFArray, locations: [0, 0.5, 1])!
ctx.drawLinearGradient(edge, start: CGPoint(x: tile.minX + 120, y: tile.maxY), end: CGPoint(x: tile.maxX - 120, y: tile.minY), options: [])
ctx.restoreGState()

let out = ctx.makeImage()!
let dest = CGImageDestinationCreateWithURL(URL(fileURLWithPath: args[4]) as CFURL, UTType.png.identifier as CFString, 1, nil)!
CGImageDestinationAddImage(dest, out, nil)
if !CGImageDestinationFinalize(dest) { print("Schreiben fehlgeschlagen"); exit(1) }
print("Kachel geschrieben: \(args[4])")
