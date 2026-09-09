const fs = require("fs");
const PNG = require("pngjs").PNG;

const srcPath = "../Assets/Resources/skills/FrostNova/frost_ring.png";
const dstPath = "../Assets/Resources/skills/FrostNova/frost_ring_ready.png";

const data = fs.readFileSync(srcPath);
const src = PNG.sync.read(data);

const dst = new PNG({ width: src.width, height: src.height });

for (let y = 0; y < src.height; y++) {
  for (let x = 0; x < src.width; x++) {
    const idx = (y * src.width + x) * 4;
    const r = src.data[idx];
    const g = src.data[idx + 1];
    const b = src.data[idx + 2];

    // Max component brightness
    const maxVal = Math.max(r, g, b);
    const lum = 0.2126 * r + 0.7152 * g + 0.0722 * b;

    // Black background removal with smooth threshold
    let alpha = 0;
    if (maxVal > 12) {
      if (maxVal < 45) {
        // Smooth transition out of darkness
        const t = (maxVal - 12) / (45 - 12);
        alpha = Math.floor(t * t * 255);
      } else {
        // Boost midtones and highlights
        const t = Math.min(1.0, (maxVal - 15) / 160);
        alpha = Math.min(255, Math.floor(Math.pow(t, 0.75) * 255));
      }
    }

    dst.data[idx] = r;
    dst.data[idx + 1] = g;
    dst.data[idx + 2] = b;
    dst.data[idx + 3] = alpha;
  }
}

const outBuf = PNG.sync.write(dst);
fs.writeFileSync(dstPath, outBuf);
console.log("Processed new frost_ring_ready.png successfully! Size:", outBuf.length);
