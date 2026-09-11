const fs = require('fs');
const path = require('path');
const { PNG } = require('pngjs');

const rawPath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal_raw.png';
const outPath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal.png';

const buf = fs.readFileSync(rawPath);
const srcPng = PNG.sync.read(buf);

const width = srcPng.width;
const height = srcPng.height;

// 1. Center alignment shift
// Current center is ~(516, 509). Target is (512, 512).
const shiftX = Math.round(512 - 516); // -4
const shiftY = Math.round(512 - 509); // +3

// Create shifted buffer
const shifted = new PNG({ width, height });
for (let y = 0; y < height; y++) {
  for (let x = 0; x < width; x++) {
    const srcX = x - shiftX;
    const srcY = y - shiftY;
    const dstIdx = (y * width + x) * 4;

    if (srcX >= 0 && srcX < width && srcY >= 0 && srcY < height) {
      const srcIdx = (srcY * width + srcX) * 4;
      shifted.data[dstIdx] = srcPng.data[srcIdx];
      shifted.data[dstIdx + 1] = srcPng.data[srcIdx + 1];
      shifted.data[dstIdx + 2] = srcPng.data[srcIdx + 2];
      shifted.data[dstIdx + 3] = srcPng.data[srcIdx + 3];
    } else {
      shifted.data[dstIdx] = 0;
      shifted.data[dstIdx + 1] = 0;
      shifted.data[dstIdx + 2] = 0;
      shifted.data[dstIdx + 3] = 255;
    }
  }
}

// 2. Flood fill from outer boundaries to detect outer background
const isBg = new Uint8Array(width * height);
const visited = new Uint8Array(width * height);
const queue = [];

const bgDarkThreshold = 18; // Definitive background black

// Push borders to queue
for (let x = 0; x < width; x++) {
  queue.push(x, 0);
  queue.push(x, height - 1);
  visited[x] = 1;
  visited[(height - 1) * width + x] = 1;
}
for (let y = 0; y < height; y++) {
  queue.push(0, y);
  queue.push(width - 1, y);
  visited[y * width] = 1;
  visited[y * width + (width - 1)] = 1;
}

let head = 0;
while (head < queue.length) {
  const qx = queue[head++];
  const qy = queue[head++];
  const idx = (qy * width + qx) * 4;
  const r = shifted.data[idx];
  const g = shifted.data[idx + 1];
  const b = shifted.data[idx + 2];
  const maxC = Math.max(r, g, b);

  // If dark enough, it is background
  if (maxC <= bgDarkThreshold) {
    isBg[qy * width + qx] = 1;

    // Check 4 neighbors
    const neighbors = [
      [qx + 1, qy],
      [qx - 1, qy],
      [qx, qy + 1],
      [qx, qy - 1]
    ];

    for (let i = 0; i < neighbors.length; i++) {
      const [nx, ny] = neighbors[i];
      if (nx >= 0 && nx < width && ny >= 0 && ny < height) {
        const nIdx = ny * width + nx;
        if (!visited[nIdx]) {
          visited[nIdx] = 1;
          queue.push(nx, ny);
        }
      }
    }
  }
}

// 3. Radial mask & Soft feathering transition on outer edge
// Calculate distance to center (512, 512). Outer boundary is roughly R=450.
const outPng = new PNG({ width, height });
const cx = 512;
const cy = 512;
const maxPortalRadius = 455; // Beyond this, fade completely to 0

for (let y = 0; y < height; y++) {
  for (let x = 0; x < width; x++) {
    const pixIdx = y * width + x;
    const idx = pixIdx * 4;
    const r = shifted.data[idx];
    const g = shifted.data[idx + 1];
    const b = shifted.data[idx + 2];
    const maxC = Math.max(r, g, b);

    const dist = Math.hypot(x - cx, y - cy);

    if (isBg[pixIdx] || dist >= maxPortalRadius) {
      // Pure background
      outPng.data[idx] = 0;
      outPng.data[idx + 1] = 0;
      outPng.data[idx + 2] = 0;
      outPng.data[idx + 3] = 0;
    } else {
      // Portal interior or glow feathering edge
      // Check radial falloff near maxPortalRadius
      let radialAlpha = 1.0;
      if (dist > maxPortalRadius - 35) {
        radialAlpha = (maxPortalRadius - dist) / 35.0;
        radialAlpha = Math.max(0, Math.min(1, radialAlpha));
      }

      // Check darkness defringing on outer fringe
      // If color is relatively dark (near boundary background)
      let colorAlpha = 1.0;
      let outR = r;
      let outG = g;
      let outB = b;

      if (maxC < 60) {
        // Softly ramp alpha from maxC = bgDarkThreshold to 60
        let t = Math.max(0, (maxC - bgDarkThreshold) / (60 - bgDarkThreshold));
        colorAlpha = Math.pow(t, 0.7); // Smooth curve

        // Un-premultiply black fringe so edges stay vibrant purple/cyan instead of dark murky grey
        const boost = 1.1;
        const safeA = Math.max(0.05, colorAlpha);
        outR = Math.min(255, Math.round((r / safeA) * boost));
        outG = Math.min(255, Math.round((g / safeA) * boost));
        outB = Math.min(255, Math.round((b / safeA) * boost));
      }

      const finalAlpha = Math.round(Math.min(255, 255 * colorAlpha * radialAlpha));

      outPng.data[idx] = outR;
      outPng.data[idx + 1] = outG;
      outPng.data[idx + 2] = outB;
      outPng.data[idx + 3] = finalAlpha;
    }
  }
}

// 4. Save processed PNG
fs.writeFileSync(outPath, PNG.sync.write(outPng));
console.log(`Successfully generated transparent portal sprite: ${outPath}`);
