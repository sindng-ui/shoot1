const fs = require('fs');
const { PNG } = require('pngjs');

function checkAlpha(filePath) {
    if (!fs.existsSync(filePath)) {
        console.log('Not found:', filePath);
        return;
    }
    const data = fs.readFileSync(filePath);
    const png = PNG.sync.read(data);
    let maxA = 0, sumA = 0, nonZero = 0, above200 = 0;
    for (let i = 3; i < png.data.length; i += 4) {
        const a = png.data[i];
        if (a > 10) {
            nonZero++;
            sumA += a;
            if (a > maxA) maxA = a;
            if (a > 200) above200++;
        }
    }
    console.log(filePath);
    console.log(`  Nonzero(>10): ${nonZero}, MaxA: ${maxA}, AvgA: ${(sumA / nonZero).toFixed(1)}, Above200: ${above200} (${(above200/nonZero*100).toFixed(1)}%)`);
}

checkAlpha('/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/FrostNova/ice_shard_ready.png');
checkAlpha('/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/ChainLightning/lightning_spark_ready.png');
