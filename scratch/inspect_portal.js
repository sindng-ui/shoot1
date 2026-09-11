const fs = require('fs');
const { PNG } = require('pngjs');

const filePath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/Resources/Portal/portal.png';

fs.createReadStream(filePath)
  .pipe(new PNG())
  .on('parsed', function() {
    console.log(`Dimensions: ${this.width}x${this.height}`);
    const samples = [
      [0, 0],
      [this.width - 1, 0],
      [0, this.height - 1],
      [this.width - 1, this.height - 1],
      [Math.floor(this.width / 2), 0],
      [0, Math.floor(this.height / 2)],
      [Math.floor(this.width / 2), Math.floor(this.height / 2)]
    ];
    samples.forEach(([x, y]) => {
      const idx = (this.width * y + x) << 2;
      console.log(`Pixel (${x}, ${y}): R=${this.data[idx]}, G=${this.data[idx+1]}, B=${this.data[idx+2]}, A=${this.data[idx+3]}`);
    });
  })
  .on('error', (err) => console.error(err));
