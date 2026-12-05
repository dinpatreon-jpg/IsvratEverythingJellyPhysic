using System;
using System.IO;
using HS2Studio.SoftBody;
// Writes glyphs.bin: count, then per glyph: name, and for each size two alpha layers.
int[] sizes = { 64, 22 };
using var w = new BinaryWriter(File.Create(args[0]));
int n = (int)IejGlyph.Count;
w.Write(n - 1);
for (int g = 1; g < n; g++)
{
    w.Write(((IejGlyph)g).ToString());
    foreach (int px in sizes)
    {
        for (int layer = 0; layer < 2; layer++)
        {
            for (int i = 0; i < px; i++)
                for (int j = 0; j < px; j++)
                {
                    float u = (j + 0.5f) / px, v = 1f - (i + 0.5f) / px;
                    float d = IejGlyphs.Sdf((IejGlyph)g, layer, u, v);
                    float a = Math.Clamp(-d * px + 0.5f, 0f, 1f);
                    w.Write((byte)(a * 255));
                }
        }
    }
}
