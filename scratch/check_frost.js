const fs = require("fs");
const PNG = require("pngjs").PNG;

const data = fs.readFileSync("../Assets/Resources/skills/FrostNova/frost_ring_ready.png");
const png = PNG.sync.read(data);
console.log("Width:", png.width, "Height:", png.height);

let cx = png.width / 2;
let cy = png.height / 2;
let maxRadius = 0;
let coreRadius = 0;

for (let y = 0; y < png.height; y++) {
  for (let x = 0; x < png.width; x++) {
    const idx = (y * png.width + x) * 4;
    const a = png.data[idx + 3];
    if (a > 30) {
      const dist = Math.sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
      if (dist > maxRadius) maxRadius = dist;
    }
    if (a > 120) {
      const dist = Math.sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
      if (dist > coreRadius) coreRadius = dist;
    }
  }
}
console.log("Max visible radius:", maxRadius, "out of", cx);
console.log("Core visible radius:", coreRadius, "out of", cx);
console.log("Outer Ratio:", (maxRadius * 2) / png.width);
console.log("Core Ratio:", (coreRadius * 2) / png.width);
