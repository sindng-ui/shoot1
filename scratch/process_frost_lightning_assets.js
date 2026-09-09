const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const frostDir = path.resolve(__dirname, "../Assets/Resources/skills/FrostNova");
const lightDir = path.resolve(__dirname, "../Assets/Resources/skills/ChainLightning");

function processBlackBackgroundKeyout(srcPath, destPath, threshold = 10, gamma = 0.75, boost = 1.05) {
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
            let maxC = Math.max(r, g, b);

            if (maxC <= threshold) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
            } else {
                let t = (maxC - threshold) / (255 - threshold);
                let alpha = Math.min(255, Math.round(Math.pow(t, gamma) * 255));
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

function processRoundedIcon(srcPath, destPath, cornerRadiusRatio = 0.18) {
    const buf = fs.readFileSync(srcPath);
    const srcPng = PNG.sync.read(buf);
    const width = srcPng.width;
    const height = srcPng.height;
    const outPng = new PNG({ width: width, height: height });
    const cornerRadius = width * cornerRadiusRatio;

    for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
            let idx = (y * width + x) * 4;
            let r = srcPng.data[idx];
            let g = srcPng.data[idx + 1];
            let b = srcPng.data[idx + 2];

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

    fs.writeFileSync(destPath, PNG.sync.write(outPng));
    console.log(`Saved Icon: ${destPath} (${width}x${height})`);
}

function processLightningBeam(srcPath, destPath, fadeMargin = 64) {
    const buf = fs.readFileSync(srcPath);
    const srcPng = PNG.sync.read(buf);
    const width = srcPng.width;
    const height = srcPng.height;
    const outPng = new PNG({ width: width, height: height });

    const threshold = 10;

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
                alpha = Math.min(255, Math.round(Math.pow(t, 0.75) * 255));
            }

            // Smooth horizontal fade at left and right ends
            let xFactor = 1.0;
            if (x < fadeMargin) {
                let ft = x / fadeMargin;
                xFactor = ft * ft * (3 - 2 * ft);
            } else if (x > width - 1 - fadeMargin) {
                let ft = (width - 1 - x) / fadeMargin;
                xFactor = ft * ft * (3 - 2 * ft);
            }
            alpha = Math.round(alpha * xFactor);

            if (alpha <= 0) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
            } else {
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

    fs.writeFileSync(destPath, PNG.sync.write(outPng));
    console.log(`Saved Lightning Beam: ${destPath} (${width}x${height})`);
}

console.log("=== 1. PROCESSING FROST NOVA ASSETS ===");
processBlackBackgroundKeyout(
    path.join(frostDir, "frost_ring.png"),
    path.join(frostDir, "frost_ring_ready.png"),
    10, 0.72, 1.05
);
processRoundedIcon(
    path.join(frostDir, "ice_frost_nova.png"),
    path.join(frostDir, "icon_frost_nova_ready.png")
);
processBlackBackgroundKeyout(
    path.join(frostDir, "ice_shard.png"),
    path.join(frostDir, "ice_shard_ready.png"),
    10, 0.75, 1.05
);

console.log("\n=== 2. PROCESSING CHAIN LIGHTNING ASSETS ===");
processLightningBeam(
    path.join(lightDir, "chainlightning_ready.png"),
    path.join(lightDir, "chainlightning_ready.png"),
    64
);
processRoundedIcon(
    path.join(lightDir, "icon_chain_lightning.png"),
    path.join(lightDir, "icon_chain_lightning_ready.png")
);
processBlackBackgroundKeyout(
    path.join(lightDir, "lightning_spark.png"),
    path.join(lightDir, "lightning_spark_ready.png"),
    10, 0.75, 1.05
);

console.log("\n=== ALL FROST & LIGHTNING ASSETS PROCESSED SUCCESSFULLY! ===");
