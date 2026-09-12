const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const blizzardDir = path.resolve(__dirname, "../Assets/Resources/skills/Blizzard");

function checkPatternPeriod(fileName) {
    const filePath = path.join(blizzardDir, fileName);
    const buf = fs.readFileSync(filePath);
    const png = PNG.sync.read(buf);

    console.log(`Checking period on ${fileName}...`);
    // Sample first row x from 0 to 64
    let rowVals = [];
    for (let x = 0; x < 64; x++) {
        let idx = x * 4;
        rowVals.push(png.data[idx]);
    }
    console.log("X 0..63 gray values:", rowVals.join(" "));
}

checkPatternPeriod("blizzard_rune_circle.png");
checkPatternPeriod("blizzard_vortex.png");
