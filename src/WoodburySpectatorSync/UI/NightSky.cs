using System;
using UnityEngine;
using UnityEngine.UI;

namespace WoodburySpectatorSync.UI
{
    // One procedural dusk skyline per menu. No disk reads or work per rendered frame.
    internal static class NightSky
    {
        private const int W = 1280, H = 260;
        internal static Texture2D Create(Transform parent)
        {
            var random = new System.Random(814);
            var pixels = new Color32[W * H];
            var veil = new float[H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)H;
                veil[y] = .86f + .11f * Mathf.Sin(y * .14f) + .03f * Mathf.Sin(y * .27f);
                for (int x = 0; x < W; x++)
                {
                    float dx = x - 874, dy = y - 146;
                    float d = dx * dx + dy * dy;
                    float light = 1f / (1 + d * .000052f);
                    float mist = veil[y] * (1f - v * v);
                    float noise = (float)random.NextDouble() * 5;
                    float glow = (light * (1 - .38f * v) + mist * .11f) * veil[y];
                    float moon = Mathf.Clamp01((1030 - d) / 58f);
                    pixels[x + y * W] = new Color32(
                        (byte)(6 + noise + 120 * glow + 110 * moon),
                        (byte)(10 + noise + 23 * mist + 22 * glow + 67 * moon),
                        (byte)(14 + noise + 25 * mist + 17 * glow + 48 * moon), 255);
                }
            }
            // Stagger the ridgelines and vary branch length on both sides of each tree.
            for (int layer = 0; layer < 3; layer++)
            {
                var shade = new[] { new Color32(38,40,44,255), new Color32(18,23,27,255), new Color32(6,8,10,255) }[layer];
                for (int x = 0; x < W; x += random.Next(3, 9 + layer * 3))
                {
                    int ground = (int)(59 - layer * 25 + Math.Sin(x * .008 + layer) * 17 + Math.Cos(x * .025) * 6);
                    int height = random.Next(14, 53 + layer * 17);
                    if (layer == 2 && (x < 95 || x > 1120 || (x > 595 && x < 685))) height += random.Next(35, 136);
                    int top = Math.Min(H - 1, ground + height);
                    float left = 0, right = 0;
                    for (int y = top; y >= 0; y--)
                    {
                        float depth = top - y;
                        float reach = .5f + depth * .16f;
                        if (random.Next(5) == 0) { left *= .32f; right *= .32f; }
                        left = Math.Min(reach, left + random.Next(0, 4));
                        right = Math.Min(reach, right + random.Next(0, 4));
                        int a = y < ground ? 12 : (int)(left + depth * .022f);
                        int b = y < ground ? 12 : (int)(right + depth * .022f);
                        for (int i = Math.Max(0,x-a); i <= Math.Min(W-1,x+b); i++) pixels[y*W+i] = shade;
                    }
                }
            }
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float fade = Mathf.Clamp01(y / 85f) * Mathf.Clamp((x-300) / 470f, .20f, 1f);
                pixels[y*W+x] = Color32.Lerp(new Color32(6,8,10,255), pixels[y*W+x], fade);
            }
            var texture = new Texture2D(W,H,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels); texture.Apply(false,true);
            var sky = ModernMenuUI.Rect(parent,"Treeline",0,.64f,1,.36f).gameObject.AddComponent<RawImage>();
            sky.texture = texture; sky.raycastTarget = false;
            return texture;
        }
    }
}
