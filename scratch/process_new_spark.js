const fs = require('fs');
const path = require('path');
const { PNG } = require('pngjs');

const srcPath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/ChainLightning/lightning_spark.png';
const destReadyPath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/ChainLightning/lightning_spark_ready.png';

const buf = fs.readFileSync(srcPath);
const srcPng = PNG.sync.read(buf);
const { width, height } = srcPng;
const outPng = new PNG({ width, height });

const threshold = 12; // black background cutoff

for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
        let idx = (y * width + x) * 4;
        let r = srcPng.data[idx];
        let g = srcPng.data[idx + 1];
        let b = srcPng.data[idx + 2];
        let maxC = Math.max(r, g, b);

        let alpha = 0;
        if (maxC > threshold) {
            let t = (maxC - threshold) / (255 - threshold);
            // Soft transparent glow curve: maximum alpha ~200 (around 78% opacity)
            alpha = Math.min(200, Math.round(Math.pow(t, 1.25) * 200));
        }

        if (alpha <= 0) {
            outPng.data[idx] = 0;
            outPng.data[idx + 1] = 0;
            outPng.data[idx + 2] = 0;
            outPng.data[idx + 3] = 0;
        } else {
            let aNorm = alpha / 255.0;
            let unR = Math.min(255, Math.round(r / Math.max(0.01, aNorm)));
            let unG = Math.min(255, Math.round(g / Math.max(0.01, aNorm)));
            let unB = Math.min(255, Math.round(b / Math.max(0.01, aNorm)));

            outPng.data[idx] = unR;
            outPng.data[idx + 1] = unG;
            outPng.data[idx + 2] = unB;
            outPng.data[idx + 3] = alpha;
        }
    }
}

const outBuf = PNG.sync.write(outPng);
fs.writeFileSync(destReadyPath, outBuf);
console.log(`Saved transparent spark to: ${destReadyPath} (${width}x${height})`);
