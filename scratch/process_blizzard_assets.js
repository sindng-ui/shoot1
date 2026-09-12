const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const blizzardDir = path.resolve(__dirname, "../Assets/Resources/skills/Blizzard");

function processBlackBackgroundKeyout(srcPath, destPath, threshold = 12, gamma = 0.8, boost = 1.05) {
    if (!fs.existsSync(srcPath)) {
        console.warn(`Source not found: ${srcPath}`);
        return;
    }
    const buf = fs.readFileSync(srcPath);
    const srcPng = PNG.sync.read(buf);
    const width = srcPng.width;
    const height = srcPng.height;
    const outPng = new PNG({ width: width, height: height });

    for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
            let idx = (y * width + x) * 4;
            let r = srcPng.data[idx];
            let g = srcPng.data[idx + 1];
            let b = srcPng.data[idx + 2];
            let srcA = srcPng.data[idx + 3] !== undefined ? srcPng.data[idx + 3] : 255;
            let maxC = Math.max(r, g, b);

            if (maxC <= threshold) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
            } else {
                let t = (maxC - threshold) / (255 - threshold);
                let alpha = Math.min(255, Math.round(Math.pow(t, gamma) * 255));
                if (srcA < alpha) alpha = srcA;
                let aFactor = alpha / 255.0;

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

    fs.writeFileSync(destPath, PNG.sync.write(outPng));
    console.log(`Saved Keyout: ${destPath} (${width}x${height})`);
}

function checkIcon(srcPath) {
    if (!fs.existsSync(srcPath)) return;
    const buf = fs.readFileSync(srcPath);
    const srcPng = PNG.sync.read(buf);
    console.log(`Icon ${srcPath}: ${srcPng.width}x${srcPng.height}, hasAlpha: ${srcPng.alpha}`);
}

console.log("Processing Blizzard Assets...");
checkIcon(path.join(blizzardDir, "icon_blizzard_ready.png"));

processBlackBackgroundKeyout(
    path.join(blizzardDir, "blizzard_rune_circle.png"),
    path.join(blizzardDir, "blizzard_rune_circle_ready.png"),
    12, 0.75, 1.1
);

processBlackBackgroundKeyout(
    path.join(blizzardDir, "blizzard_vortex.png"),
    path.join(blizzardDir, "blizzard_vortex_ready.png"),
    10, 0.70, 1.05
);

processBlackBackgroundKeyout(
    path.join(blizzardDir, "blizzard_icicle.png"),
    path.join(blizzardDir, "blizzard_icicle_ready.png"),
    10, 0.75, 1.1
);

console.log("Blizzard Assets processing finished!");
