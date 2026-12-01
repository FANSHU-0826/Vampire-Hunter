import AppKit
import ImageIO
import UniformTypeIdentifiers
let args=CommandLine.arguments
let root=args[1],output=args[2],kind=args[3]
let files=try FileManager.default.contentsOfDirectory(atPath:root+"/frames").filter{$0.hasSuffix(".png")}.sorted()
let lines=(try String(contentsOfFile:root+"/captions.csv",encoding:.utf8)).split(separator:"\n").map{String($0).components(separatedBy:",")}
var captions:[Int:[String]]=[:]
for l in lines {if let n=Int(l[0]){captions[n]=l}}
let labels=["Eating_Action":"Feeding", "Sniff_Action":"Scent tracking", "Crouch_Action":"Low stalking", "Idle2_Action":"Crouched breathing", "Idle1_Action":"Alert idle", "Roar_Action":"Threat display", "Walk1_Action":"Stalking walk", "Walk2_Action":"Aggressive walk", "Punch_Action":"Double claw", "Bite_Action":"Bite", "Pounce":"Composed takeoff / landing", "Recoil":"Authored hit reaction", "Death_Action":"Death"]
let url=URL(fileURLWithPath:output)
guard let dest=CGImageDestinationCreateWithURL(url as CFURL,UTType.gif.identifier as CFString,files.count,nil) else{fatalError("GIF output")}
CGImageDestinationSetProperties(dest,[kCGImagePropertyGIFDictionary:[kCGImagePropertyGIFLoopCount:0]] as CFDictionary)
let w=792,h=650
for (index,file) in files.enumerated(){autoreleasepool{
 guard let input=NSImage(contentsOfFile:root+"/frames/"+file) else{return}
 let out=NSImage(size:NSSize(width:w,height:h));out.lockFocus();NSColor(calibratedRed:0.035,green:0.045,blue:0.06,alpha:1).setFill();NSRect(x:0,y:0,width:w,height:h).fill()
 input.draw(in:NSRect(x:0,y:56,width:w,height:594))
 let c=captions[index] ?? ["","", "?","?"]
 let stage=labels[c[1]] ?? c[1]
 let title=kind=="motions" ? "BLOOD BEAST / MOTION SET" : "HUNTER vs BLOOD BEAST / CONTACT COMBAT"
 (title as NSString).draw(at:NSPoint(x:18,y:621),withAttributes:[.font:NSFont.boldSystemFont(ofSize:16),.foregroundColor:NSColor.white])
 (stage as NSString).draw(at:NSPoint(x:18,y:27),withAttributes:[.font:NSFont.boldSystemFont(ofSize:16),.foregroundColor:NSColor.white])
 let detail=kind=="motions" ? "Unity Play Mode | original clips + composed pounce + authored recoil" : "Hunter HP: \(c[2])    Beast HP: \(c[3])    |    actual blade / bone contact"
 (detail as NSString).draw(at:NSPoint(x:18,y:8),withAttributes:[.font:NSFont.systemFont(ofSize:12),.foregroundColor:NSColor.lightGray])
 out.unlockFocus();let data=out.tiffRepresentation!;let rep=NSBitmapImageRep(data:data)!;let image=rep.cgImage!
 CGImageDestinationAddImage(dest,image,[kCGImagePropertyGIFDictionary:[kCGImagePropertyGIFDelayTime:1.0/15.0,kCGImagePropertyGIFUnclampedDelayTime:1.0/15.0]] as CFDictionary)
}}
if !CGImageDestinationFinalize(dest){fatalError("Finalize failed")}
print("Saved \(files.count) frames: \(output)")
