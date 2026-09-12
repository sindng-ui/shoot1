const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const blizzardDir = path.resolve(__dirname, "../Assets/Resources/skills/Blizzard");

function testCheckerFilter(fileName) {
    const filePath = path.join(blizzardDir, fileName);
    const buf = fs.readFileSync(filePath);
    const png = PNG.sync.read(buf);

    let totalPixels = png.width * png.height;
    let checkerCount = 0;
    let coloredCount = 0;
    let brightWhiteCount = 0;

    for (let i = 0; i < png.data.length; i += 4) {
        let r = png.data[i], g = png.data[i+1], b = png.data[i+2];
        let maxC = Math.max(r, g, b);
        let minC = Math.min(r, g, b);
        let sat = maxC - minC;

        // Is it gray checkerboard?
        if (sat <= 14 && maxC <= 125) {
            checkerCount++;
        } else if (maxC > 200 && minC > 180) {
            brightWhiteCount++;
        } else {
            coloredCount++;
        }
    }

    console.log(`${fileName}:`);
    console.log(`  Checkerboard BG: ${(checkerCount / totalPixels * 100).toFixed(1)}%`);
    console.log(`  Colored (Ice/Magic): ${(coloredCount / totalPixels * 100).toFixed(1)}%`);
    console.log(`  Bright Core: ${(brightWhiteCount / totalPixels * 100).toFixed(1)}%`);
}

testCheckerFilter("blizzard_rune_circle.png");
testCheckerFilter("blizzard_vortex.png");
testCheckerFilter("blizzard_icicle.png");
