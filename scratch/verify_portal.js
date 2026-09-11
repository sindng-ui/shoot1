const fs = require('fs');
const { PNG } = require('pngjs');
const p = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal.png';
const buf = fs.readFileSync(p);
const png = PNG.sync.read(buf);

let transparentCount = 0;
let opaqueCount = 0;
let semiCount = 0;

for (let i = 3; i < png.data.length; i += 4) {
  const a = png.data[i];
  if (a === 0) transparentCount++;
  else if (a === 255) opaqueCount++;
  else semiCount++;
}

console.log(`Width x Height: ${png.width}x${png.height}`);
console.log(`Transparent: ${transparentCount} (${(transparentCount / (png.width*png.height)*100).toFixed(1)}%)`);
console.log(`Opaque: ${opaqueCount} (${(opaqueCount / (png.width*png.height)*100).toFixed(1)}%)`);
console.log(`Semi-transparent: ${semiCount} (${(semiCount / (png.width*png.height)*100).toFixed(1)}%)`);

const centerIdx = (512 * png.width + 512) * 4;
console.log(`Center pixel (512, 512): R=${png.data[centerIdx]}, G=${png.data[centerIdx+1]}, B=${png.data[centerIdx+2]}, A=${png.data[centerIdx+3]}`);
