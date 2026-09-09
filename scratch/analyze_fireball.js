const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const dir = path.resolve(__dirname, "../Assets/Resources/skills/FireBall");
const cometPath = path.join(dir, "fireball_comet.png");
const expPath = path.join(dir, "fireball_explosion.png");
const iconPath = path.join(dir, "icon_fireball.png");

// 1. Analyze Comet
console.log("=== 1. ANALYZING COMET ===");
const cometBuf = fs.readFileSync(cometPath);
const cometPng = PNG.sync.read(cometBuf);
console.log(`Comet dimensions: ${cometPng.width} x ${cometPng.height}`);

let cMinX = cometPng.width, cMaxX = 0;
let cMinY = cometPng.height, cMaxY = 0;
let cBrightSum = 0, cBrightX = 0, cBrightY = 0;

// To find head center (blinding core has highest brightness, r+g+b > 700)
let coreCount = 0, coreSumX = 0, coreSumY = 0;

for (let y = 0; y < cometPng.height; y++) {
    for (let x = 0; x < cometPng.width; x++) {
        let idx = (y * cometPng.width + x) * 4;
        let r = cometPng.data[idx];
        let g = cometPng.data[idx + 1];
        let b = cometPng.data[idx + 2];
        let maxC = Math.max(r, g, b);
        let sumC = r + g + b;

        if (maxC > 15) {
            if (x < cMinX) cMinX = x;
            if (x > cMaxX) cMaxX = x;
            if (y < cMinY) cMinY = y;
            if (y > cMaxY) cMaxY = y;

            cBrightSum += maxC;
            cBrightX += x * maxC;
            cBrightY += y * maxC;
        }

        if (sumC > 720) { // Incandescent white head
            coreCount++;
            coreSumX += x;
            coreSumY += y;
        }
    }
}

console.log(`Comet BBox: X[${cMinX} ~ ${cMaxX}] (w: ${cMaxX - cMinX + 1}), Y[${cMinY} ~ ${cMaxY}] (h: ${cMaxY - cMinY + 1})`);
if (coreCount > 0) {
    const headX = Math.round(coreSumX / coreCount);
    const headY = Math.round(coreSumY / coreCount);
    console.log(`Comet Head Core center: (${headX}, ${headY}) with ${coreCount} white-hot pixels`);
}

// 2. Analyze Explosion
console.log("\n=== 2. ANALYZING EXPLOSION ===");
const expBuf = fs.readFileSync(expPath);
const expPng = PNG.sync.read(expBuf);
console.log(`Explosion dimensions: ${expPng.width} x ${expPng.height}`);

let eMinX = expPng.width, eMaxX = 0;
let eMinY = expPng.height, eMaxY = 0;
for (let y = 0; y < expPng.height; y++) {
    for (let x = 0; x < expPng.width; x++) {
        let idx = (y * expPng.width + x) * 4;
        let maxC = Math.max(expPng.data[idx], expPng.data[idx + 1], expPng.data[idx + 2]);
        if (maxC > 15) {
            if (x < eMinX) eMinX = x;
            if (x > eMaxX) eMaxX = x;
            if (y < eMinY) eMinY = y;
            if (y > eMaxY) eMaxY = y;
        }
    }
}
console.log(`Explosion BBox: X[${eMinX} ~ ${eMaxX}] (w: ${eMaxX - eMinX + 1}), Y[${eMinY} ~ ${eMaxY}] (h: ${eMaxY - eMinY + 1})`);
