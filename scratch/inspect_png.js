const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const blizzardDir = path.resolve(__dirname, "../Assets/Resources/skills/Blizzard");

function inspect(fileName) {
    const filePath = path.join(blizzardDir, fileName);
    if (!fs.existsSync(filePath)) return;
    const buf = fs.readFileSync(filePath);
    const png = PNG.sync.read(buf);
    console.log(`=== ${fileName} (${png.width}x${png.height}) ===`);
    let minR = 255, maxR = 0, minG = 255, maxG = 0, minB = 255, maxB = 0, minA = 255, maxA = 0;
    
    // Sample a few pixels around the corner
    for (let y = 0; y < 10; y++) {
        let row = [];
        for (let x = 0; x < 10; x++) {
            let idx = (y * png.width + x) * 4;
            row.push(`(${png.data[idx]},${png.data[idx+1]},${png.data[idx+2]},${png.data[idx+3]})`);
        }
        if (y < 4) console.log(`Row ${y}:`, row.slice(0, 4).join(" "));
    }

    for (let i = 0; i < png.data.length; i += 4) {
        let r = png.data[i], g = png.data[i+1], b = png.data[i+2], a = png.data[i+3];
        if (r < minR) minR = r; if (r > maxR) maxR = r;
        if (g < minG) minG = g; if (g > maxG) maxG = g;
        if (b < minB) minB = b; if (b > maxB) maxB = b;
        if (a < minA) minA = a; if (a > maxA) maxA = a;
    }
    console.log(`R:[${minR},${maxR}], G:[${minG},${maxG}], B:[${minB},${maxB}], A:[${minA},${maxA}]`);
}

inspect("blizzard_rune_circle.png");
inspect("blizzard_vortex.png");
inspect("blizzard_icicle.png");
inspect("blizzard_rune_circle_ready.png");
inspect("blizzard_vortex_ready.png");
