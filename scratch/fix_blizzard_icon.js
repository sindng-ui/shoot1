const fs = require('fs');
const zlib = require('zlib');

// CRC32 Table
const crcTable = new Uint32Array(256);
for (let n = 0; n < 256; n++) {
    let c = n;
    for (let k = 0; k < 8; k++) {
        c = (c & 1) ? (0xEDB88320 ^ (c >>> 1)) : (c >>> 1);
    }
    crcTable[n] = c;
}

function crc32(buf) {
    let c = 0xFFFFFFFF;
    for (let i = 0; i < buf.length; i++) {
        c = crcTable[(c ^ buf[i]) & 0xFF] ^ (c >>> 8);
    }
    return (c ^ 0xFFFFFFFF) >>> 0;
}

function makeChunk(type, data) {
    const len = data.length;
    const buf = Buffer.alloc(12 + len);
    buf.writeUInt32BE(len, 0);
    buf.write(type, 4, 4, 'ascii');
    data.copy(buf, 8);
    const crc = crc32(buf.slice(4, 8 + len));
    buf.writeUInt32BE(crc, 8 + len);
    return buf;
}

function encodePng(width, height, rgbaBuffer) {
    const sig = Buffer.from([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
    
    // IHDR
    const ihdrData = Buffer.alloc(13);
    ihdrData.writeUInt32BE(width, 0);
    ihdrData.writeUInt32BE(height, 4);
    ihdrData[8] = 8; // bit depth
    ihdrData[9] = 6; // color type RGBA
    ihdrData[10] = 0; // compression
    ihdrData[11] = 0; // filter
    ihdrData[12] = 0; // interlace
    const ihdrChunk = makeChunk('IHDR', ihdrData);

    // IDAT
    // Raw scanlines: 1 filter byte (0 = none) + width * 4 bytes per row
    const stride = 1 + width * 4;
    const rawData = Buffer.alloc(height * stride);
    for (let y = 0; y < height; y++) {
        rawData[y * stride] = 0; // Filter None
        rgbaBuffer.copy(rawData, y * stride + 1, y * width * 4, (y + 1) * width * 4);
    }

    const compressed = zlib.deflateSync(rawData, { level: 9 });
    const idatChunk = makeChunk('IDAT', compressed);

    // IEND
    const iendChunk = makeChunk('IEND', Buffer.alloc(0));

    return Buffer.concat([sig, ihdrChunk, idatChunk, iendChunk]);
}

function decodePng(filePath) {
    const buf = fs.readFileSync(filePath);
    let offset = 8, idatChunks = [], width = 0, height = 0;
    while (offset < buf.length) {
        const length = buf.readUInt32BE(offset);
        const type = buf.toString('ascii', offset + 4, offset + 8);
        if (type === 'IHDR') { width = buf.readUInt32BE(offset + 8); height = buf.readUInt32BE(offset + 12); }
        else if (type === 'IDAT') { idatChunks.push(buf.slice(offset + 8, offset + 8 + length)); }
        else if (type === 'IEND') break;
        offset += 12 + length;
    }
    const raw = zlib.inflateSync(Buffer.concat(idatChunks));
    const bpp = 4, stride = 1 + width * bpp;
    const pixels = Buffer.alloc(width * height * bpp);
    let prevRow = Buffer.alloc(width * bpp);
    for (let y = 0; y < height; y++) {
        const filter = raw[y * stride], rowIn = raw.slice(y * stride + 1, (y + 1) * stride), rowOut = Buffer.alloc(width * bpp);
        for (let x = 0; x < width * bpp; x++) {
            const rawByte = rowIn[x], a = (x >= bpp) ? rowOut[x - bpp] : 0, b = prevRow[x], c = (x >= bpp) ? prevRow[x - bpp] : 0;
            let val = rawByte;
            if (filter === 1) val = (rawByte + a) & 0xFF;
            else if (filter === 2) val = (rawByte + b) & 0xFF;
            else if (filter === 3) val = (rawByte + Math.floor((a + b) / 2)) & 0xFF;
            else if (filter === 4) {
                const p = a + b - c, pa = Math.abs(p - a), pb = Math.abs(p - b), pc = Math.abs(p - c);
                val = (rawByte + (pa <= pb && pa <= pc ? a : (pb <= pc ? b : c))) & 0xFF;
            }
            rowOut[x] = val;
        }
        rowOut.copy(pixels, y * width * bpp);
        prevRow = rowOut;
    }
    return { width, height, pixels };
}

// 1. Load Blizzard Icon
const inputPath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/Blizzard/icon_blizzard_ready.png';
const { width: srcW, height: srcH, pixels: srcPx } = decodePng(inputPath);

// Target Bounding Box
const cropX = 118;
const cropY = 122;
const cropW = 787;
const cropH = 786;

console.log(`Cropping from (${cropX}, ${cropY}) with size ${cropW}x${cropH}...`);

// 2. High-quality Bilinear Resample to target 1024x1024
const dstW = 1024;
const dstH = 1024;
const dstPx = Buffer.alloc(dstW * dstH * 4);

function getSrcPixel(x, y) {
    // Clamp to crop bounds
    x = Math.max(0, Math.min(cropW - 1, x));
    y = Math.max(0, Math.min(cropH - 1, y));
    const srcIndex = ((cropY + y) * srcW + (cropX + x)) * 4;
    return [
        srcPx[srcIndex],
        srcPx[srcIndex + 1],
        srcPx[srcIndex + 2],
        srcPx[srcIndex + 3]
    ];
}

for (let dy = 0; dy < dstH; dy++) {
    for (let dx = 0; dx < dstW; dx++) {
        // Map dst coordinate to src crop float coordinate
        const sx = (dx / (dstW - 1)) * (cropW - 1);
        const sy = (dy / (dstH - 1)) * (cropH - 1);

        const x0 = Math.floor(sx);
        const y0 = Math.floor(sy);
        const x1 = Math.min(cropW - 1, x0 + 1);
        const y1 = Math.min(cropH - 1, y0 + 1);

        const fx = sx - x0;
        const fy = sy - y0;

        const p00 = getSrcPixel(x0, y0);
        const p10 = getSrcPixel(x1, y0);
        const p01 = getSrcPixel(x0, y1);
        const p11 = getSrcPixel(x1, y1);

        const dstIdx = (dy * dstW + dx) * 4;

        for (let c = 0; c < 4; c++) {
            const top = p00[c] * (1 - fx) + p10[c] * fx;
            const btm = p01[c] * (1 - fx) + p11[c] * fx;
            dstPx[dstIdx + c] = Math.round(top * (1 - fy) + btm * fy);
        }

        // Apply smooth rounded corner alpha (similar to Fireball squircle)
        // Corner radius around 60px
        const cornerR = 72;
        let distFromCorner = 0;
        let inCorner = false;

        if (dx < cornerR && dy < cornerR) {
            distFromCorner = Math.hypot(cornerR - dx, cornerR - dy);
            inCorner = true;
        } else if (dx > dstW - 1 - cornerR && dy < cornerR) {
            distFromCorner = Math.hypot(dx - (dstW - 1 - cornerR), cornerR - dy);
            inCorner = true;
        } else if (dx < cornerR && dy > dstH - 1 - cornerR) {
            distFromCorner = Math.hypot(cornerR - dx, dy - (dstH - 1 - cornerR));
            inCorner = true;
        } else if (dx > dstW - 1 - cornerR && dy > dstH - 1 - cornerR) {
            distFromCorner = Math.hypot(dx - (dstW - 1 - cornerR), dy - (dstH - 1 - cornerR));
            inCorner = true;
        }

        if (inCorner && distFromCorner > cornerR - 1.5) {
            const alphaFactor = Math.max(0, Math.min(1, cornerR + 0.5 - distFromCorner));
            dstPx[dstIdx + 3] = Math.round(dstPx[dstIdx + 3] * alphaFactor);
        }
    }
}

// 3. Save new PNG
const encoded = encodePng(dstW, dstH, dstPx);

// Backup original first
const backupPath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/Blizzard/icon_blizzard_ready.png.bak';
if (!fs.existsSync(backupPath)) {
    fs.copyFileSync(inputPath, backupPath);
    console.log(`Original backed up to ${backupPath}`);
}

fs.writeFileSync(inputPath, encoded);
console.log(`Successfully replaced ${inputPath} with clean 1024x1024 cropped icon!`);

// Also update icon_blizzard.png if exists
const iconBlizzardPath = '/mnt/k/unityprojects/shoot1/shoot1/Assets/Resources/skills/Blizzard/icon_blizzard.png';
if (fs.existsSync(iconBlizzardPath)) {
    fs.writeFileSync(iconBlizzardPath, encoded);
    console.log(`Also updated ${iconBlizzardPath}`);
}
