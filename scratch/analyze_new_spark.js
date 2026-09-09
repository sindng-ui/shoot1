const fs = require("fs");
const { PNG } = require("pngjs");

const p = "/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/ChainLightning/lightning_spark.png";
const buf = fs.readFileSync(p);
const png = PNG.sync.read(buf);
console.log("Size:", png.width, "x", png.height);

let maxA = 0, minA = 255, transparentPixels = 0, opaquePixels = 0;
let blackPixels = 0;
for (let i = 0; i < png.data.length; i += 4) {
    let r = png.data[i];
    let g = png.data[i + 1];
    let b = png.data[i + 2];
    let a = png.data[i + 3];
    if (a > maxA) maxA = a;
    if (a < minA) minA = a;
    if (a < 10) transparentPixels++;
    else opaquePixels++;
    if (r < 15 && g < 15 && b < 15 && a > 200) blackPixels++;
}
console.log("Alpha min:", minA, "max:", maxA);
console.log("Transparent (<10):", transparentPixels, "Opaque (>=10):", opaquePixels);
console.log("Black pixels with alpha > 200:", blackPixels);
