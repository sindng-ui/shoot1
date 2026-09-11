const fs = require('fs');
const { PNG } = require('pngjs');

const filePath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal_raw.png';
const buf = fs.readFileSync(filePath);
const png = PNG.sync.read(buf);

console.log(`Width: ${png.width}, Height: ${png.height}`);

let minR = 255, maxR = 0;
let minG = 255, maxG = 0;
let minB = 255, maxB = 0;
let hist = new Array(256).fill(0);

// Bounding box of content where max(r,g,b) > 20
let minX = png.width, maxX = 0, minY = png.height, maxY = 0;

for (let y = 0; y < png.height; y++) {
  for (let x = 0; x < png.width; x++) {
    const idx = (y * png.width + x) * 4;
    const r = png.data[idx];
    const g = png.data[idx + 1];
    const b = png.data[idx + 2];
    const maxVal = Math.max(r, g, b);

    if (r < minR) minR = r; if (r > maxR) maxR = r;
    if (g < minG) minG = g; if (g > maxG) maxG = g;
    if (b < minB) minB = b; if (b > maxB) maxB = b;

    hist[maxVal]++;

    if (maxVal > 20) {
      if (x < minX) minX = x;
      if (x > maxX) maxX = x;
      if (y < minY) minY = y;
      if (y > maxY) maxY = y;
    }
  }
}

console.log(`R: [${minR}, ${maxR}], G: [${minG}, ${maxG}], B: [${minB}, ${maxB}]`);
console.log(`Content BBox (>20): [${minX}, ${minY}] to [${maxX}, ${maxY}], width=${maxX - minX + 1}, height=${maxY - minY + 1}`);

// Center of content
const centerX = (minX + maxX) / 2;
const centerY = (minY + maxY) / 2;
console.log(`Center: (${centerX.toFixed(1)}, ${centerY.toFixed(1)})`);

// Histogram of darkness
console.log(`Pixels with max <= 5: ${hist.slice(0, 6).reduce((a, b) => a + b, 0)} (${(hist.slice(0, 6).reduce((a, b) => a + b, 0) / (png.width * png.height) * 100).toFixed(1)}%)`);
console.log(`Pixels with max <= 15: ${hist.slice(0, 16).reduce((a, b) => a + b, 0)} (${(hist.slice(0, 16).reduce((a, b) => a + b, 0) / (png.width * png.height) * 100).toFixed(1)}%)`);
console.log(`Pixels with max <= 25: ${hist.slice(0, 26).reduce((a, b) => a + b, 0)} (${(hist.slice(0, 26).reduce((a, b) => a + b, 0) / (png.width * png.height) * 100).toFixed(1)}%)`);
