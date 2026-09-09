const fs = require('fs');
const { PNG } = require('pngjs');

function boostAlpha(inputPath, outputPath, alphaGamma, alphaScale) {
    if (!fs.existsSync(inputPath)) {
        console.error('File not found:', inputPath);
        return;
    }
    const data = fs.readFileSync(inputPath);
    const png = PNG.sync.read(data);
    const { width, height, data: pixels } = png;

    for (let i = 0; i < pixels.length; i += 4) {
        let a = pixels[i + 3];
        if (a > 5) {
            // Apply gamma curve to boost mid-tones to solid opacity
            let normA = a / 255.0;
            let boosted = Math.pow(normA, alphaGamma) * alphaScale;
            pixels[i + 3] = Math.min(255, Math.round(boosted * 255));
            
            // Also brighten slightly to keep crispness
            pixels[i] = Math.min(255, Math.round(pixels[i] * 1.15));
            pixels[i + 1] = Math.min(255, Math.round(pixels[i + 1] * 1.15));
            pixels[i + 2] = Math.min(255, Math.round(pixels[i + 2] * 1.15));
        }
    }

    const outBuf = PNG.sync.write(png);
    fs.writeFileSync(outputPath, outBuf);
    console.log(`Boosted ${outputPath} successfully.`);
}

// 1. Ice Shard: make ice shard solid and opaque
boostAlpha(
    '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/FrostNova/ice_shard_ready.png',
    '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/FrostNova/ice_shard_ready.png',
    0.45, // aggressively boost mid-transparency to solid
    1.35
);

// 2. Lightning Spark: make electrical spark crisp and opaque
boostAlpha(
    '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/ChainLightning/lightning_spark_ready.png',
    '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/ChainLightning/lightning_spark_ready.png',
    0.40,
    1.40
);
