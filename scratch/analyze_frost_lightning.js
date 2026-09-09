const fs = require("fs");
const path = require("path");
const { PNG } = require("./node_modules/pngjs");

const frostDir = path.resolve(__dirname, "../Assets/Resources/skills/FrostNova");
const lightDir = path.resolve(__dirname, "../Assets/Resources/skills/ChainLightning");

function analyzePng(name, filePath) {
    console.log(`\n=== ANALYZING ${name} ===`);
    const buf = fs.readFileSync(filePath);
    const png = PNG.sync.read(buf);
    console.log(`Dimensions: ${png.width} x ${png.height}`);

    let minX = png.width, maxX = 0;
    let minY = png.height, maxY = 0;
    let totalBright = 0;

    for (let y = 0; y < png.height; y++) {
        for (let x = 0; x < png.width; x++) {
            let idx = (y * png.width + x) * 4;
            let maxC = Math.max(png.data[idx], png.data[idx+1], png.data[idx+2]);
            if (maxC > 15) {
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
                totalBright += maxC;
            }
        }
    }
    console.log(`BBox: X[${minX} ~ ${maxX}] (w: ${maxX - minX + 1}), Y[${minY} ~ ${maxY}] (h: ${maxY - minY + 1})`);
    console.log(`Center: (${(minX + maxX)/2}, ${(minY + maxY)/2})`);
}

analyzePng("Frost Ring", path.join(frostDir, "frost_ring.png"));
analyzePng("Frost Icon", path.join(frostDir, "ice_frost_nova.png"));
analyzePng("Ice Shard", path.join(frostDir, "ice_shard.png"));

analyzePng("Lightning Beam", path.join(lightDir, "chainlightning_ready.png"));
analyzePng("Lightning Icon", path.join(lightDir, "icon_chain_lightning.png"));
analyzePng("Lightning Spark", path.join(lightDir, "lightning_spark.png"));
