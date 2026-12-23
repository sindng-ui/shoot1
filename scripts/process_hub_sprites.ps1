param(
    [Parameter(Mandatory=$true)][string]$InputPath,
    [Parameter(Mandatory=$true)][string]$OutputPath,
    [int]$MaxWidth = 512,
    [int]$MaxHeight = 512,
    [int]$ChromaTolerance = 92,
    [switch]$CleanInteriorHoles,
    [int]$Padding = 4
)

$ErrorActionPreference = "Stop"

$csharpCode = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class HubChromaProcessor
{
    public static string Process(
        string inputPath,
        string outputPath,
        int maxWidth,
        int maxHeight,
        int tolerance,
        bool cleanInteriorHoles,
        int padding)
    {
        using (var srcRaw = new Bitmap(inputPath))
        using (var bmp = new Bitmap(srcRaw.Width, srcRaw.Height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.DrawImage(srcRaw, 0, 0, srcRaw.Width, srcRaw.Height);
            }

            int w = bmp.Width;
            int h = bmp.Height;
            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] buf = new byte[stride * h];
            Marshal.Copy(data.Scan0, buf, 0, buf.Length);

            // Sample border corners to detect exact chroma color
            int[] sx = { 2, w - 3, 2, w - 3, w / 2, w / 2, 2, w - 3 };
            int[] sy = { 2, 2, h - 3, h - 3, 2, h - 3, h / 2, h / 2 };
            int sumR = 0, sumG = 0, sumB = 0, count = 0;
            for (int i = 0; i < sx.Length; i++)
            {
                int px = Math.Max(0, Math.Min(w - 1, sx[i]));
                int py = Math.Max(0, Math.Min(h - 1, sy[i]));
                int off = py * stride + px * 4;
                byte b = buf[off];
                byte gr = buf[off + 1];
                byte r = buf[off + 2];
                // Prefer strong magenta/green samples if present
                if ((r > 150 && b > 150 && gr < 120) || i < 4)
                {
                    sumR += r; sumG += gr; sumB += b; count++;
                }
            }
            int bgR = count > 0 ? sumR / count : 255;
            int bgG = count > 0 ? sumG / count : 0;
            int bgB = count > 0 ? sumB / count : 255;
            bool isMagentaBg = (bgR + bgB - 2 * bgG) > 120;

            bool[] transparent = new bool[w * h];
            bool[] visited = new bool[w * h];
            int[] queue = new int[w * h];
            int qHead = 0, qTail = 0;

            Func<int, bool> isChroma = (idx) =>
            {
                int y = idx / w;
                int x = idx - y * w;
                int off = y * stride + x * 4;
                int b = buf[off];
                int gr = buf[off + 1];
                int r = buf[off + 2];

                int dr = r - bgR;
                int dg = gr - bgG;
                int db = b - bgB;
                int distSq = dr * dr + dg * dg + db * db;
                if (distSq <= tolerance * tolerance) return true;

                if (isMagentaBg)
                {
                    int magScore = (r + b) - 2 * gr;
                    if (r > 145 && b > 145 && gr < 135 && magScore > 145) return true;
                }
                return false;
            };

            Action<int, int> enqueueIfChroma = (x, y) =>
            {
                int idx = y * w + x;
                if (visited[idx]) return;
                visited[idx] = true;
                if (isChroma(idx))
                {
                    transparent[idx] = true;
                    queue[qTail++] = idx;
                }
            };

            for (int x = 0; x < w; x++)
            {
                enqueueIfChroma(x, 0);
                enqueueIfChroma(x, h - 1);
            }
            for (int y = 0; y < h; y++)
            {
                enqueueIfChroma(0, y);
                enqueueIfChroma(w - 1, y);
            }

            int[] dx8 = { -1, 1, 0, 0, -1, 1, -1, 1 };
            int[] dy8 = { 0, 0, -1, 1, -1, -1, 1, 1 };
            while (qHead < qTail)
            {
                int cur = queue[qHead++];
                int cy = cur / w;
                int cx = cur - cy * w;
                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + dx8[d];
                    int ny = cy + dy8[d];
                    if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                    int nIdx = ny * w + nx;
                    if (visited[nIdx]) continue;
                    visited[nIdx] = true;
                    if (isChroma(nIdx))
                    {
                        transparent[nIdx] = true;
                        queue[qTail++] = nIdx;
                    }
                }
            }

            // Optional interior magenta hole cleanup (for terrain bridge gaps, wagon wheel spokes, astrolabe rings, tree branches)
            if (cleanInteriorHoles && isMagentaBg)
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        int idx = y * w + x;
                        if (transparent[idx]) continue;
                        int off = y * stride + x * 4;
                        int b = buf[off];
                        int gr = buf[off + 1];
                        int r = buf[off + 2];
                        int magScore = (r + b) - 2 * gr;
                        if (r > 135 && b > 135 && gr < 145 && magScore > 130)
                        {
                            transparent[idx] = true;
                        }
                    }
                }
            }

            // Apply transparency
            for (int i = 0; i < w * h; i++)
            {
                if (transparent[i])
                {
                    int y = i / w;
                    int x = i - y * w;
                    int off = y * stride + x * 4;
                    buf[off] = 0;
                    buf[off + 1] = 0;
                    buf[off + 2] = 0;
                    buf[off + 3] = 0;
                }
            }

            // 2-pass anti-halo despill around transparent edges
            int[] newlyTransparent = new int[w * h];
            for (int pass = 0; pass < 2; pass++)
            {
                int ntCount = 0;
                for (int y = 1; y < h - 1; y++)
                {
                    for (int x = 1; x < w - 1; x++)
                    {
                        int idx = y * w + x;
                        if (transparent[idx]) continue;
                        bool nearTrans =
                            transparent[idx - 1] || transparent[idx + 1] ||
                            transparent[idx - w] || transparent[idx + w];
                        if (!nearTrans) continue;

                        int off = y * stride + x * 4;
                        int b = buf[off];
                        int gr = buf[off + 1];
                        int r = buf[off + 2];
                        if (isMagentaBg)
                        {
                            int magExcess = ((r + b) / 2) - gr;
                            if (magExcess > 65 && gr < 120)
                            {
                                newlyTransparent[ntCount++] = idx;
                            }
                            else if (magExcess > 18)
                            {
                                // Neutralize pink fringe to dark crisp outline
                                int cap = Math.Min(255, gr + 12);
                                buf[off + 2] = (byte)Math.Min(r, cap);
                                buf[off] = (byte)Math.Min(b, cap);
                                if (pass == 0 && magExcess > 40) buf[off + 3] = 175;
                            }
                        }
                    }
                }
                for (int i = 0; i < ntCount; i++)
                {
                    int idx = newlyTransparent[i];
                    transparent[idx] = true;
                    int y = idx / w;
                    int x = idx - y * w;
                    int off = y * stride + x * 4;
                    buf[off] = 0; buf[off + 1] = 0; buf[off + 2] = 0; buf[off + 3] = 0;
                }
            }

            // Compute tight opaque bounding box
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int off = y * stride + x * 4;
                    if (buf[off + 3] > 20)
                    {
                        if (x < minX) minX = x;
                        if (y < minY) minY = y;
                        if (x > maxX) maxX = x;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);

            if (maxX < minX || maxY < minY)
            {
                throw new Exception("No opaque pixels survived chroma removal!");
            }

            minX = Math.Max(0, minX - padding);
            minY = Math.Max(0, minY - padding);
            maxX = Math.Min(w - 1, maxX + padding);
            maxY = Math.Min(h - 1, maxY + padding);
            int cropW = maxX - minX + 1;
            int cropH = maxY - minY + 1;

            double scale = Math.Min(1.0, Math.Min((double)maxWidth / cropW, (double)maxHeight / cropH));
            int outW = Math.Max(4, (int)Math.Round(cropW * scale));
            int outH = Math.Max(4, (int)Math.Round(cropH * scale));

            using (var outBmp = new Bitmap(outW, outH, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(outBmp))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(bmp, new Rectangle(0, 0, outW, outH), new Rectangle(minX, minY, cropW, cropH), GraphicsUnit.Pixel);

                string dir = System.IO.Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                outBmp.Save(outputPath, ImageFormat.Png);
            }

            return string.Format("OK src={0}x{1} bg=({2},{3},{4}) crop=({5},{6},{7}x{8}) out={9}x{10}",
                w, h, bgR, bgG, bgB, minX, minY, cropW, cropH, outW, outH);
        }
    }
}
'@

if (-not ("HubChromaProcessor" -as [type])) {
    Add-Type -AssemblyName System.Drawing
    $null = [System.Drawing.Bitmap]::new(1, 1)
    $refs = [AppDomain]::CurrentDomain.GetAssemblies() |
        Where-Object { -not $_.IsDynamic -and $_.Location -and ($_.GetName().Name -match "Drawing|GdiPlus|Windows") } |
        Select-Object -ExpandProperty Location -Unique
    Add-Type -TypeDefinition $csharpCode -ReferencedAssemblies $refs
}

$result = [HubChromaProcessor]::Process(
    $InputPath,
    $OutputPath,
    $MaxWidth,
    $MaxHeight,
    $ChromaTolerance,
    $CleanInteriorHoles.IsPresent,
    $Padding
)
Write-Host $result
