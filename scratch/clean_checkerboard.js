const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const blizzardDir = path.resolve(__dirname, "../Assets/Resources/skills/Blizzard");

function cleanRuneCircle(srcPath, destPath) {
    const buf = fs.readFileSync(srcPath);
    const srcPng = PNG.sync.read(buf);
    const w = srcPng.width;
    const h = srcPng.height;
    const outPng = new PNG({ width: w, height: h });
    const cx = w / 2;
    const cy = h / 2;
    const maxR = 485;
    const fadeR = 450;

    let removedBgCount = 0;
    let keptCount = 0;

    for (let y = 0; y < h; y++) {
        for (let x = 0; x < w; x++) {
            let idx = (y * w + x) * 4;
            let r = srcPng.data[idx];
            let g = srcPng.data[idx + 1];
            let b = srcPng.data[idx + 2];

            let dist = Math.hypot(x - cx, y - cy);
            if (dist >= maxR) {
                // Completely outside circular rune
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
                removedBgCount++;
                continue;
            }

            let maxC = Math.max(r, g, b);
            let minC = Math.min(r, g, b);
            let sat = maxC - minC;

            // Checkerboard pattern detection: gray neutral color
            if (sat <= 16 && maxC <= 130) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
                removedBgCount++;
                continue;
            }

            // Radial falloff near boundary
            let radialFactor = 1.0;
            if (dist > fadeR) {
                radialFactor = (maxR - dist) / (maxR - fadeR);
                radialFactor = Math.max(0, Math.min(1, radialFactor));
            }

            // Color extraction
            // The magic rune is blue/cyan (b > r, g > r)
            let blueDominance = b - r;
            let cyanDominance = ((g + b) / 2) - r;
            let alpha = 0;

            if (cyanDominance > 12) {
                // Highly colored magic line
                let t = Math.min(1.0, cyanDominance / 70.0);
                alpha = Math.round((0.55 + 0.45 * t) * (maxC / 255.0) * 255);
            } else if (maxC > 140) {
                // Bright core highlight
                let t = (maxC - 140) / 115.0;
                alpha = Math.round(t * 255);
            } else {
                // Marginal edge
                let t = Math.max(0, (cyanDominance - 5) / 20.0);
                alpha = Math.round(t * 180);
            }

            alpha = Math.round(alpha * radialFactor);

            if (alpha <= 8) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
                removedBgCount++;
            } else {
                // Unmultiply / boost blue-cyan magic saturation
                let unA = alpha / 255.0;
                let boost = 1.15;
                outPng.data[idx] = Math.min(255, Math.round(Math.max(0, r - 30) * boost));
                outPng.data[idx + 1] = Math.min(255, Math.round(g * boost));
                outPng.data[idx + 2] = Math.min(255, Math.round(b * boost));
                outPng.data[idx + 3] = alpha;
                keptCount++;
            }
        }
    }

    fs.writeFileSync(destPath, PNG.sync.write(outPng));
    console.log(`Saved Rune Circle: ${destPath} (removed: ${removedBgCount}, kept: ${keptCount})`);
}

function cleanVortex(srcPath, destPath) {
    const buf = fs.readFileSync(srcPath);
    const srcPng = PNG.sync.read(buf);
    const w = srcPng.width;
    const h = srcPng.height;
    const outPng = new PNG({ width: w, height: h });
    const cx = w / 2;
    const cy = h / 2;
    const maxR = 460;
    const fadeR = 340;

    let removedBgCount = 0;
    let keptCount = 0;

    for (let y = 0; y < h; y++) {
        for (let x = 0; x < w; x++) {
            let idx = (y * w + x) * 4;
            let r = srcPng.data[idx];
            let g = srcPng.data[idx + 1];
            let b = srcPng.data[idx + 2];

            let dist = Math.hypot(x - cx, y - cy);
            if (dist >= maxR) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
                removedBgCount++;
                continue;
            }

            let maxC = Math.max(r, g, b);
            let minC = Math.min(r, g, b);
            let sat = maxC - minC;

            // Checkerboard detection
            if (sat <= 18 && maxC <= 140) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
                removedBgCount++;
                continue;
            }

            let radialFactor = 1.0;
            if (dist > fadeR) {
                radialFactor = (maxR - dist) / (maxR - fadeR);
                radialFactor = Math.max(0, Math.min(1, radialFactor));
            }

            let cyanDominance = ((g + b) / 2) - r;
            let alpha = 0;

            if (cyanDominance > 14) {
                let t = Math.min(1.0, cyanDominance / 80.0);
                alpha = Math.round((0.50 + 0.50 * t) * (maxC / 255.0) * 255);
            } else if (maxC > 150) {
                let t = (maxC - 150) / 105.0;
                alpha = Math.round(t * 255);
            } else {
                let t = Math.max(0, (cyanDominance - 6) / 20.0);
                alpha = Math.round(t * 160);
            }

            alpha = Math.round(alpha * radialFactor);

            if (alpha <= 8) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
                removedBgCount++;
            } else {
                let boost = 1.15;
                outPng.data[idx] = Math.min(255, Math.round(Math.max(0, r - 25) * boost));
                outPng.data[idx + 1] = Math.min(255, Math.round(g * boost));
                outPng.data[idx + 2] = Math.min(255, Math.round(b * boost));
                outPng.data[idx + 3] = alpha;
                keptCount++;
            }
        }
    }

    fs.writeFileSync(destPath, PNG.sync.write(outPng));
    console.log(`Saved Vortex: ${destPath} (removed: ${removedBgCount}, kept: ${keptCount})`);
}

function cleanIcicle(srcPath, destPath) {
    const buf = fs.readFileSync(srcPath);
    const srcPng = PNG.sync.read(buf);
    const w = srcPng.width;
    const h = srcPng.height;
    const outPng = new PNG({ width: w, height: h });

    let removedBgCount = 0;
    let keptCount = 0;

    for (let y = 0; y < h; y++) {
        for (let x = 0; x < w; x++) {
            let idx = (y * w + x) * 4;
            let r = srcPng.data[idx];
            let g = srcPng.data[idx + 1];
            let b = srcPng.data[idx + 2];

            let maxC = Math.max(r, g, b);
            let minC = Math.min(r, g, b);
            let sat = maxC - minC;

            // Checkerboard detection
            if (sat <= 18 && maxC <= 135) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
                removedBgCount++;
                continue;
            }

            let cyanDominance = ((g + b) / 2) - r;
            let alpha = 0;

            if (cyanDominance > 12) {
                let t = Math.min(1.0, cyanDominance / 70.0);
                alpha = Math.round((0.60 + 0.40 * t) * (maxC / 255.0) * 255);
            } else if (maxC > 140) {
                let t = (maxC - 140) / 115.0;
                alpha = Math.round(t * 255);
            } else {
                let t = Math.max(0, (cyanDominance - 5) / 20.0);
                alpha = Math.round(t * 180);
            }

            if (alpha <= 8) {
                outPng.data[idx] = 0;
                outPng.data[idx + 1] = 0;
                outPng.data[idx + 2] = 0;
                outPng.data[idx + 3] = 0;
                removedBgCount++;
            } else {
                let boost = 1.15;
                outPng.data[idx] = Math.min(255, Math.round(Math.max(0, r - 25) * boost));
                outPng.data[idx + 1] = Math.min(255, Math.round(g * boost));
                outPng.data[idx + 2] = Math.min(255, Math.round(b * boost));
                outPng.data[idx + 3] = alpha;
                keptCount++;
            }
        }
    }

    fs.writeFileSync(destPath, PNG.sync.write(outPng));
    console.log(`Saved Icicle: ${destPath} (removed: ${removedBgCount}, kept: ${keptCount})`);
}

console.log("Cleaning checkerboard backgrounds...");
cleanRuneCircle(
    path.join(blizzardDir, "blizzard_rune_circle.png"),
    path.join(blizzardDir, "blizzard_rune_circle_ready.png")
);
cleanVortex(
    path.join(blizzardDir, "blizzard_vortex.png"),
    path.join(blizzardDir, "blizzard_vortex_ready.png")
);
cleanIcicle(
    path.join(blizzardDir, "blizzard_icicle.png"),
    path.join(blizzardDir, "blizzard_icicle_ready.png")
);
console.log("Finished cleaning checkerboard backgrounds!");
