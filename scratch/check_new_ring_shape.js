const fs = require("fs");
const PNG = require("pngjs").PNG;

const data = fs.readFileSync("../Assets/Resources/skills/FrostNova/frost_ring.png");
const png = PNG.sync.read(data);

let cx = png.width / 2, cy = png.height / 2;
// Check brightness at center
const centerIdx = (Math.floor(cy) * png.width + Math.floor(cx)) * 4;
console.log("Center RGB:", png.data[centerIdx], png.data[centerIdx + 1], png.data[centerIdx + 2]);

// Histogram of brightness (max(R,G,B))
let blackCount = 0, brightCount = 0;
let minNonZeroR = png.width, maxNonZeroR = 0;

for (let y = 0; y < png.height; y++) {
  for (let x = 0; x < png.width; x++) {
    const idx = (y * png.width + x) * 4;
    const r = png.data[idx];
    const g = png.data[idx + 1];
    const b = png.data[idx + 2];
    const br = Math.max(r, g, b);
    if (br < 15) {
      blackCount++;
    } else {
      brightCount++;
      const d = Math.sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
      if (d < minNonZeroR) minNonZeroR = d;
      if (d > maxNonZeroR) maxNonZeroR = d;
    }
  }
}

console.log("Black pixels (<15):", blackCount, "Bright pixels:", brightCount);
console.log("Inner empty radius:", minNonZeroR, "Outer max radius:", maxNonZeroR);
console.log("Outer diameter ratio:", (maxNonZeroR * 2) / png.width);
