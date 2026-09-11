const fs = require('fs');
const { PNG } = require('pngjs');

const p = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal.png';
const buf = fs.readFileSync(p);
const src = PNG.sync.read(buf);

const width = src.width;
const height = src.height;
const cx = 512;
const cy = 512;

const framePng = new PNG({ width, height });
const corePng = new PNG({ width, height });

// Inner boundary radius between core vortex and stone frame: ~275
const rSplit = 278;
const feather = 18;

for (let y = 0; y < height; y++) {
  for (let x = 0; x < width; x++) {
    const idx = (y * width + x) * 4;
    const r = src.data[idx];
    const g = src.data[idx + 1];
    const b = src.data[idx + 2];
    const a = src.data[idx + 3];

    const dist = Math.hypot(x - cx, y - cy);

    // Frame: keep dist >= rSplit, fade out towards center
    let frameFactor = 0;
    if (dist >= rSplit + feather) {
      frameFactor = 1.0;
    } else if (dist > rSplit - feather) {
      frameFactor = (dist - (rSplit - feather)) / (feather * 2);
    }

    framePng.data[idx] = r;
    framePng.data[idx + 1] = g;
    framePng.data[idx + 2] = b;
    framePng.data[idx + 3] = Math.round(a * frameFactor);

    // Core: keep dist <= rSplit + feather, fade out towards stone frame
    let coreFactor = 0;
    if (dist <= rSplit - feather) {
      coreFactor = 1.0;
    } else if (dist < rSplit + feather) {
      coreFactor = 1.0 - (dist - (rSplit - feather)) / (feather * 2);
    }

    corePng.data[idx] = r;
    corePng.data[idx + 1] = g;
    corePng.data[idx + 2] = b;
    corePng.data[idx + 3] = Math.round(a * coreFactor);
  }
}

const framePath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal_frame.png';
const corePath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal_core.png';

fs.writeFileSync(framePath, PNG.sync.write(framePng));
fs.writeFileSync(corePath, PNG.sync.write(corePng));

console.log('Successfully split into portal_frame.png and portal_core.png');
