param(
    [Parameter(Mandatory=$true)][string]$InputPath,
    [Parameter(Mandatory=$true)][string]$OutputPath,
    [int]$TileSize = 512,
    [double]$SeamBlendFraction = 0.14,
    [string]$PreviewOutputPath = ""
)

$ErrorActionPreference = "Stop"

$csharpCode = @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class BiomeTileSeamlessProcessor
{
    public static string Process(
        string inputPath,
        string outputPath,
        int tileSize,
        double seamBlendFraction,
        string previewOutputPath)
    {
        using (var srcRaw = new Bitmap(inputPath))
        using (var resized = new Bitmap(tileSize, tileSize, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(resized))
            using (var ia = new ImageAttributes())
            {
                ia.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(srcRaw, new Rectangle(0, 0, tileSize, tileSize), 0, 0, srcRaw.Width, srcRaw.Height, GraphicsUnit.Pixel, ia);
            }

            var rect = new Rectangle(0, 0, tileSize, tileSize);
            var data = resized.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] orig = new byte[stride * tileSize];
            Marshal.Copy(data.Scan0, orig, 0, orig.Length);

            int half = tileSize / 2;
            double band = Math.Max(8.0, tileSize * Math.Max(0.04, Math.Min(0.30, seamBlendFraction)));
            byte[] shifted = new byte[orig.Length];

            // 1. Shift circularly by (+half, +half) so original edges move to center cross (x = half, y = half)
            for (int y = 0; y < tileSize; y++)
            {
                int sy = (y + half) % tileSize;
                for (int x = 0; x < tileSize; x++)
                {
                    int sx = (x + half) % tileSize;
                    int srcOff = y * stride + x * 4;
                    int dstOff = sy * stride + sx * 4;
                    shifted[dstOff] = orig[srcOff];
                    shifted[dstOff + 1] = orig[srcOff + 1];
                    shifted[dstOff + 2] = orig[srcOff + 2];
                    shifted[dstOff + 3] = 255;
                }
            }

            // 2. Blend unshifted interior cleanly over the center cross seam with subtle organic wave modulation
            byte[] blended = new byte[orig.Length];
            for (int y = 0; y < tileSize; y++)
            {
                double wyMod = Math.Sin(y * (Math.PI * 2.0 / tileSize) * 3.0) * (band * 0.14)
                             + Math.Sin(y * (Math.PI * 2.0 / tileSize) * 7.0 + 1.1) * (band * 0.06);
                for (int x = 0; x < tileSize; x++)
                {
                    double wxMod = Math.Sin(x * (Math.PI * 2.0 / tileSize) * 3.0 + 0.7) * (band * 0.14)
                                 + Math.Sin(x * (Math.PI * 2.0 / tileSize) * 7.0 + 2.3) * (band * 0.06);

                    double distX = Math.Abs((x - half) + wyMod);
                    double distY = Math.Abs((y - half) + wxMod);

                    double wx = SmoothWeight(distX, band);
                    double wy = SmoothWeight(distY, band);
                    double w = 1.0 - (1.0 - wx) * (1.0 - wy);

                    // Guard edges of the shifted buffer so outer borders remain 100% periodic
                    int edgeDist = Math.Min(Math.Min(x, tileSize - 1 - x), Math.Min(y, tileSize - 1 - y));
                    if (edgeDist < 6)
                    {
                        w *= edgeDist / 6.0;
                    }

                    int off = y * stride + x * 4;
                    blended[off]     = (byte)Clamp255(shifted[off]     * (1.0 - w) + orig[off]     * w);
                    blended[off + 1] = (byte)Clamp255(shifted[off + 1] * (1.0 - w) + orig[off + 1] * w);
                    blended[off + 2] = (byte)Clamp255(shifted[off + 2] * (1.0 - w) + orig[off + 2] * w);
                    blended[off + 3] = 255;
                }
            }

            // 3. Shift back by (-half, -half) into final seamless tile
            byte[] finalBuf = new byte[orig.Length];
            double lumSum = 0.0;
            for (int y = 0; y < tileSize; y++)
            {
                int sy = (y + half) % tileSize;
                for (int x = 0; x < tileSize; x++)
                {
                    int sx = (x + half) % tileSize;
                    int srcOff = sy * stride + sx * 4;
                    int dstOff = y * stride + x * 4;
                    byte b = blended[srcOff];
                    byte g = blended[srcOff + 1];
                    byte r = blended[srcOff + 2];
                    finalBuf[dstOff] = b;
                    finalBuf[dstOff + 1] = g;
                    finalBuf[dstOff + 2] = r;
                    finalBuf[dstOff + 3] = 255;
                    lumSum += (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255.0;
                }
            }

            Marshal.Copy(finalBuf, 0, data.Scan0, finalBuf.Length);
            resized.UnlockBits(data);

            string outDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outDir)) Directory.CreateDirectory(outDir);
            resized.Save(outputPath, ImageFormat.Png);

            if (!string.IsNullOrEmpty(previewOutputPath))
            {
                string prevDir = Path.GetDirectoryName(previewOutputPath);
                if (!string.IsNullOrEmpty(prevDir)) Directory.CreateDirectory(prevDir);
                using (var mosaic = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
                using (var mg = Graphics.FromImage(mosaic))
                using (var mia = new ImageAttributes())
                {
                    mia.SetWrapMode(WrapMode.Tile);
                    mg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    mg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    mg.DrawImage(resized, new Rectangle(0, 0, 256, 256), 0, 0, tileSize, tileSize, GraphicsUnit.Pixel, mia);
                    mg.DrawImage(resized, new Rectangle(256, 0, 256, 256), 0, 0, tileSize, tileSize, GraphicsUnit.Pixel, mia);
                    mg.DrawImage(resized, new Rectangle(0, 256, 256, 256), 0, 0, tileSize, tileSize, GraphicsUnit.Pixel, mia);
                    mg.DrawImage(resized, new Rectangle(256, 256, 256, 256), 0, 0, tileSize, tileSize, GraphicsUnit.Pixel, mia);
                    mosaic.Save(previewOutputPath, ImageFormat.Png);
                }
            }

            double avgLum = lumSum / (tileSize * tileSize);
            return string.Format("OK src={0}x{1} out={2}x{2} avgLum={3:F3}", srcRaw.Width, srcRaw.Height, tileSize, avgLum);
        }
    }

    private static double SmoothWeight(double dist, double band)
    {
        if (dist >= band) return 0.0;
        double t = 1.0 - (dist / band);
        return t * t * (3.0 - 2.0 * t);
    }

    private static int Clamp255(double v)
    {
        int iv = (int)Math.Round(v);
        if (iv < 0) return 0;
        if (iv > 255) return 255;
        return iv;
    }
}
'@

if (-not ("BiomeTileSeamlessProcessor" -as [type])) {
    Add-Type -AssemblyName System.Drawing
    $null = [System.Drawing.Bitmap]::new(1, 1)
    $refs = [AppDomain]::CurrentDomain.GetAssemblies() |
        Where-Object { -not $_.IsDynamic -and $_.Location -and ($_.GetName().Name -match "Drawing|GdiPlus|Windows") } |
        Select-Object -ExpandProperty Location -Unique
    Add-Type -TypeDefinition $csharpCode -ReferencedAssemblies $refs
}

$res = [BiomeTileSeamlessProcessor]::Process($InputPath, $OutputPath, $TileSize, $SeamBlendFraction, $PreviewOutputPath)
Write-Host $res
