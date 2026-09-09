const fs = require("fs");
const PNG = require("pngjs").PNG;

const data = fs.readFileSync("../Assets/Resources/skills/ChainLightning/chainlightning_ready.png");
const png = PNG.sync.read(data);
console.log("Width:", png.width, "Height:", png.height);

let minX = png.width, maxX = 0, minY = png.height, maxY = 0;
for (let y = 0; y < png.height; y++) {
  for (let x = 0; x < png.width; x++) {
    const idx = (y * png.width + x) * 4;
    const a = png.data[idx + 3];
    if (a > 20) {
      if (x < minX) minX = x;
      if (x > maxX) maxX = x;
      if (y < minY) minY = y;
      if (y > maxY) maxY = y;
    }
  }
}
console.log("X range:", minX, "to", maxX, "out of", png.width);
console.log("Y range:", minY, "to", maxY, "out of", png.height);
