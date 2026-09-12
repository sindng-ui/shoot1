const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const blizzardDir = path.resolve(__dirname, "../Assets/Resources/skills/Blizzard");

function analyzeBackground(fileName) {
    const filePath = path.join(blizzardDir, fileName);
    const buf = fs.readFileSync(filePath);
    const png = PNG.sync.read(buf);

    console.log(`\nAnalyzing ${fileName}...`);
    // Sample along top-left 64x64 corner
    let colorCounts = {};
    for (let y = 0; y < 64; y++) {
        for (let x = 0; x < 64; x++) {
            let idx = (y * png.width + x) * 4;
            let key = `${png.data[idx]},${png.data[idx+1]},${png.data[idx+2]}`;
            colorCounts[key] = (colorCounts[key] || 0) + 1;
        }
    }
    let sorted = Object.entries(colorCounts).sort((a, b) => b[1] - a[1]).slice(0, 10);
    console.log("Top colors in 64x64 corner:", sorted);
}

analyzeBackground("blizzard_rune_circle.png");
analyzeBackground("blizzard_vortex.png");
analyzeBackground("blizzard_icicle.png");
