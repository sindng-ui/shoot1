const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const blizzardDir = path.resolve(__dirname, "../Assets/Resources/skills/Blizzard");

function findGridSize(fileName) {
    const filePath = path.join(blizzardDir, fileName);
    const buf = fs.readFileSync(filePath);
    const png = PNG.sync.read(buf);

    // Look at top-left 100x100 corner
    // Find where colors transition from ~43 to ~94 along x and y
    let xTransitions = [];
    let lastVal = png.data[0];
    for (let x = 1; x < 200; x++) {
        let val = png.data[x * 4];
        if (Math.abs(val - lastVal) > 30) {
            xTransitions.push(x);
            lastVal = val;
        }
    }
    console.log(`${fileName} X transitions:`, xTransitions);
    let diffs = [];
    for (let i = 1; i < xTransitions.length; i++) {
        diffs.push(xTransitions[i] - xTransitions[i-1]);
    }
    console.log(`${fileName} Differences:`, diffs);
}

findGridSize("blizzard_rune_circle.png");
findGridSize("blizzard_vortex.png");
findGridSize("blizzard_icicle.png");
