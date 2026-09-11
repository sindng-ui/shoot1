const fs = require('fs');
const { PNG } = require('pngjs');

const filePath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal_raw.png';
const buf = fs.readFileSync(filePath);
const png = PNG.sync.read(buf);

const cx = 516;
const cy = 508;

console.log("Center area 5x5 around (516, 508):");
for (let y = cy - 2; y <= cy + 2; y++) {
  let row = [];
  for (let x = cx - 2; x <= cx + 2; x++) {
    const idx = (y * png.width + x) * 4;
    row.push(`(${png.data[idx]},${png.data[idx+1]},${png.data[idx+2]})`);
  }
  console.log(row.join(" "));
}

// Check sample along radius from center to edge (x: 516 to 1023, y: 508)
console.log("\nHorizontal slice from center to right edge:");
for (let x = cx; x < png.width; x += 30) {
  const idx = (cy * png.width + x) * 4;
  console.log(`x=${x}: (${png.data[idx]},${png.data[idx+1]},${png.data[idx+2]})`);
}
