const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const dir = path.resolve(__dirname, "../Assets/Resources/skills/FireBall");
const cometPath = path.join(dir, "fireball_comet.png");
const expPath = path.join(dir, "fireball_explosion.png");
const iconPath = path.join(dir, "icon_fireball.png");

const outCometPath = path.join(dir, "fireball_comet_ready.png");
const outExpPath = path.join(dir, "fireball_explosion_ready.png");
const outIconPath = path.join(dir, "icon_fireball_ready.png");

console.log("=== 1. PROCESSING FIREBALL COMET ===");
{
    const buf = fs.readFileSync(cometPath);
    const srcPng = PNG.sync.read(buf);

    // Crop Y: [360, 840] (height: 480) to center Head Y (598) exactly at 238 (near 0.5)
    const startY = 360;
    const cropHeight = 480;
    const width = srcPng.width; // 896

    const outPng = new PNG({ width: width, height: cropHeight });

    const threshold = 10;

    for (let y = 0; y < cropHeight; y++) {
        let srcY = startY + y;
        for (let x = 0; x < width; x++) {
            let srcIdx = (srcY * width + x) * 4;
            let outIdx = (y * width + x) * 4;

            let r = srcPng.data[srcIdx];
            let g = srcPng.data[srcIdx + 1];
            let b = srcPng.data[srcIdx + 2];

            let maxC = Math.max(r, g, b);

            if (maxC <= threshold) {
                outPng.data[outIdx] = 0;
                outPng.data[outIdx + 1] = 0;
                outPng.data[outIdx + 2] = 0;
                outPng.data[outIdx + 3] = 0;
            } else {
                let t = (maxC - threshold) / (255 - threshold);
                let alpha = Math.min(255, Math.round(Math.pow(t, 0.72) * 255));

                let aFactor = alpha / 255.0;
                let boost = 1.05;
                let unR = Math.min(255, Math.round((r / Math.max(0.01, aFactor)) * boost));
                let unG = Math.min(255, Math.round((g / Math.max(0.01, aFactor)) * boost));
                let unB = Math.min(255, Math.round((b / Math.max(0.01, aFactor)) * boost));

                outPng.data[outIdx] = unR;
                outPng.data[outIdx + 1] = unG;
                outPng.data[outIdx + 2] = unB;
                outPng.data[outIdx + 3] = alpha;
            }
        }
    }

    fs.writeFileSync(outCometPath, PNG.sync.write(outPng));
    console.log(`Saved: ${outCometPath} (${width}x${cropHeight})`);
    console.log(`Pivot recommendation: X = ${(677 / width).toFixed(4)}, Y = ${( (598 - startY) / cropHeight ).toFixed(4)}`);
}

console.log("\n=== 2. PROCESSING FIREBALL EXPLOSION ===");
{
    const buf = fs.readFileSync(expPath);
    const srcPng = PNG.sync.read(buf);

    const width = srcPng.width;
    const height = srcPng.height;
    const outPng = new PNG({ width: width, height: height });

    const threshold = 8;

    for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
            let idx = (y * width + x) * 4;

            let r = srcPng.data[idx];
            let g = srcPng.data[idx + 1];
            let b = srcPng.data[idx + 2];

            let maxC = Math.max(r, g, b);

            if (maxC <= threshold) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
            } else {
                let t = (maxC - threshold) / (255 - threshold);
                let alpha = Math.min(255, Math.round(Math.pow(t, 0.75) * 255));

                let aFactor = alpha / 255.0;
                let boost = 1.05;
                let unR = Math.min(255, Math.round((r / Math.max(0.01, aFactor)) * boost));
                let unG = Math.min(255, Math.round((g / Math.max(0.01, aFactor)) * boost));
                let unB = Math.min(255, Math.round((b / Math.max(0.01, aFactor)) * boost));

                outPng.data[idx] = unR;
                outPng.data[idx + 1] = unG;
                outPng.data[idx + 2] = unB;
                outPng.data[idx + 3] = alpha;
            }
        }
    }

    fs.writeFileSync(outExpPath, PNG.sync.write(outPng));
    console.log(`Saved: ${outExpPath} (${width}x${height})`);
}

console.log("\n=== 3. PROCESSING FIREBALL ICON ===");
{
    const buf = fs.readFileSync(iconPath);
    const srcPng = PNG.sync.read(buf);

    const width = srcPng.width;
    const height = srcPng.height;
    const outPng = new PNG({ width: width, height: height });

    // Round corner masking for square UI icon
    const cornerRadius = width * 0.18; // Smooth rounded rectangle corners

    for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
            let idx = (y * width + x) * 4;

            let r = srcPng.data[idx];
            let g = srcPng.data[idx + 1];
            let b = srcPng.data[idx + 2];

            // Corner distance test
            let cornerDist = 0;
            if (x < cornerRadius && y < cornerRadius) {
                cornerDist = Math.hypot(cornerRadius - x, cornerRadius - y);
            } else if (x > width - cornerRadius && y < cornerRadius) {
                cornerDist = Math.hypot(x - (width - cornerRadius), cornerRadius - y);
            } else if (x < cornerRadius && y > height - cornerRadius) {
                cornerDist = Math.hypot(cornerRadius - x, y - (height - cornerRadius));
            } else if (x > width - cornerRadius && y > height - cornerRadius) {
                cornerDist = Math.hypot(x - (width - cornerRadius), y - (height - cornerRadius));
            }

            let alpha = 255;
            if (cornerDist > cornerRadius) {
                alpha = 0;
            } else if (cornerDist > cornerRadius - 4) {
                alpha = Math.round((cornerRadius - cornerDist) / 4 * 255);
            }

            outPng.data[idx] = r;
            outPng.data[idx + 1] = g;
            outPng.data[idx + 2] = b;
            outPng.data[idx + 3] = alpha;
        }
    }

    fs.writeFileSync(outIconPath, PNG.sync.write(outPng));
    console.log(`Saved: ${outIconPath} (${width}x${height})`);
}

console.log("\n=== ALL FIREBALL ASSETS PROCESSED SUCCESSFULLY! ===");
