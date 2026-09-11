const fs = require('fs');
const { PNG } = require('pngjs');
const p = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal.png';
const buf = fs.readFileSync(p);
const png = PNG.sync.read(buf);

const cx = 512, cy = 512;
for (let r = 0; r <= 460; r += 20) {
  let sumBright = 0, count = 0;
  for (let a = 0; a < 360; a += 10) {
    const rad = a * Math.PI / 180;
    const x = Math.round(cx + r * Math.cos(rad));
    const y = Math.round(cy + r * Math.sin(rad));
    if (x >= 0 && x < png.width && y >= 0 && y < png.height) {
      const idx = (y * png.width + x) * 4;
      const bright = (png.data[idx] + png.data[idx+1] + png.data[idx+2]) / 3;
      sumBright += bright;
      count++;
    }
  }
  console.log(`R=${r}: avgBright=${(sumBright / count).toFixed(1)}`);
}
