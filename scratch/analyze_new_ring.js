const fs = require("fs");
const PNG = require("pngjs").PNG;

const data = fs.readFileSync("../Assets/Resources/skills/FrostNova/frost_ring.png");
const png = PNG.sync.read(data);
console.log("Width:", png.width, "Height:", png.height);

let hasTransparent = false;
let minA = 255, maxA = 0;
let cx = png.width / 2, cy = png.height / 2;
let maxR = 0;

for (let y = 0; y < png.height; y++) {
  for (let x = 0; x < png.width; x++) {
    const idx = (y * png.width + x) * 4;
    const a = png.data[idx + 3];
    if (a < minA) minA = a;
    if (a > maxA) maxA = a;
    if (a < 250) hasTransparent = true;
    if (a > 30) {
      const d = Math.sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
      if (d > maxR) maxR = d;
    }
  }
}

console.log("Min Alpha:", minA, "Max Alpha:", maxA);
console.log("Has Transparency:", hasTransparent);
console.log("Max visible radius:", maxR, "Ratio:", (maxR * 2) / png.width);
console.log("Corner pixel:", [png.data[0], png.data[1], png.data[2], png.data[3]]);
