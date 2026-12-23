using UnityEngine;

namespace HappyShoot.View.Utils
{
    /// <summary>
    /// Procedural pixel-art sprite generator for Act 2 Boss: Iron Warlord Balthazar.
    /// Phase 1: Dread Juggernaut (28x28 Colossal Siege Tank with tread tracks, heavy armor, and scorpion laser cannon)
    /// Phase 2: Berserk Warlord (24x24 Dual-Axe Armored Juggernaut with horned helm and crimson battleaxes)
    /// 100% 0-GC static cached sprites. Strictly under 300 lines.
    /// </summary>
    public static class BalthazarSpriteHelper
    {
        private static Sprite _dreadJuggernautSprite;
        private static Sprite _berserkBalthazarSprite;

        public static Sprite GetDreadJuggernautSprite()
        {
            if (_dreadJuggernautSprite != null) return _dreadJuggernautSprite;
            if (CustomMonsterSpriteLoader.TryGetCustomMonsterSprite(HappyShoot.Domain.Entities.MonsterType.BossDreadJuggernaut) is { } cj) return _dreadJuggernautSprite = cj;

            const int w = 28;
            const int h = 28;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var colors = new Color32[w * h];

            Color32 empty = new Color32(0, 0, 0, 0);
            Color32 treadDark = new Color32(28, 30, 36, 255);
            Color32 treadMetal = new Color32(55, 60, 72, 255);
            Color32 plateDark = new Color32(68, 72, 85, 255);
            Color32 plateMid = new Color32(95, 102, 120, 255);
            Color32 plateBright = new Color32(135, 145, 170, 255);
            Color32 redCore = new Color32(235, 45, 45, 255);
            Color32 redGlow = new Color32(255, 120, 60, 255);
            Color32 brassTrim = new Color32(215, 160, 45, 255);

            for (int i = 0; i < colors.Length; i++) colors[i] = empty;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;

                    // 1. Lower Track Treads (Left and Right tracks: y from 2 to 10)
                    bool isLeftTrack = (x >= 2 && x <= 6 && y >= 2 && y <= 12);
                    bool isRightTrack = (x >= 21 && x <= 25 && y >= 2 && y <= 12);
                    if (isLeftTrack || isRightTrack)
                    {
                        bool isRim = (x == 2 || x == 6 || x == 21 || x == 25 || y == 2 || y == 12);
                        bool isWheelCog = (y % 3 == 0);
                        colors[idx] = isRim ? treadDark : (isWheelCog ? treadMetal : plateDark);
                        continue;
                    }

                    // 2. Heavy Front Bumper & Ramming Spikes (y from 4 to 8, x from 7 to 20)
                    if (y >= 3 && y <= 8 && x >= 7 && x <= 20)
                    {
                        bool isSpike = (x == 8 || x == 11 || x == 16 || x == 19) && (y <= 4);
                        bool isRamRim = (y == 3 || x == 7 || x == 20);
                        colors[idx] = isSpike ? brassTrim : (isRamRim ? plateDark : plateMid);
                        continue;
                    }

                    // 3. Main Hull Armor Chassis (y from 9 to 20, x from 5 to 22)
                    if (y >= 9 && y <= 20 && x >= 5 && x <= 22)
                    {
                        bool isEdge = (x == 5 || x == 22 || y == 9 || y == 20);
                        bool isTrim = (x == 6 || x == 21 || y == 10 || y == 19);

                        if (isEdge) colors[idx] = plateDark;
                        else if (isTrim) colors[idx] = brassTrim;
                        else colors[idx] = (x >= 12 && x <= 15 && y >= 13 && y <= 16) ? plateBright : plateMid;
                        continue;
                    }

                    // 4. Central Reactor Core & Observation Visor (y from 13 to 17, x from 10 to 17)
                    if (y >= 13 && y <= 17 && x >= 10 && x <= 17)
                    {
                        bool isInnerEye = (y >= 14 && y <= 16 && x >= 12 && x <= 15);
                        colors[idx] = isInnerEye ? redGlow : redCore;
                        continue;
                    }

                    // 5. Scorpion Laser Beam Turret (y from 21 to 26, x from 10 to 17)
                    if (y >= 21 && y <= 26 && x >= 10 && x <= 17)
                    {
                        bool isTurretEdge = (x == 10 || x == 17 || y == 26);
                        bool isBarrel = (x >= 12 && x <= 15 && y >= 23);
                        if (isBarrel)
                        {
                            colors[idx] = (y >= 25) ? redGlow : redCore;
                        }
                        else
                        {
                            colors[idx] = isTurretEdge ? plateDark : brassTrim;
                        }
                        continue;
                    }
                }
            }

            tex.SetPixels32(colors);
            tex.Apply(false, true);

            _dreadJuggernautSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.45f), 16);
            return _dreadJuggernautSprite;
        }

        public static Sprite GetBerserkBalthazarSprite()
        {
            if (_berserkBalthazarSprite != null) return _berserkBalthazarSprite;
            if (CustomMonsterSpriteLoader.TryGetCustomMonsterSprite(HappyShoot.Domain.Entities.MonsterType.BossBerserkBalthazar) is { } cb) return _berserkBalthazarSprite = cb;

            const int w = 24;
            const int h = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            var colors = new Color32[w * h];

            Color32 empty = new Color32(0, 0, 0, 0);
            Color32 blackPlate = new Color32(32, 34, 42, 255);
            Color32 metalMid = new Color32(75, 80, 95, 255);
            Color32 metalBright = new Color32(120, 130, 150, 255);
            Color32 crimsonTrim = new Color32(215, 35, 35, 255);
            Color32 crimsonGlow = new Color32(255, 85, 45, 255);
            Color32 axeBlade = new Color32(190, 205, 225, 255);
            Color32 axeHandle = new Color32(95, 55, 30, 255);
            Color32 hornColor = new Color32(230, 190, 90, 255);

            for (int i = 0; i < colors.Length; i++) colors[i] = empty;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;

                    // 1. Armored Greaves & Sturdy Boots (y from 1 to 6, x from 7 to 16)
                    if (y >= 1 && y <= 6)
                    {
                        bool isLeftLeg = (x >= 7 && x <= 10);
                        bool isRightLeg = (x >= 13 && x <= 16);
                        if (isLeftLeg || isRightLeg)
                        {
                            bool isFoot = (y <= 2);
                            colors[idx] = isFoot ? blackPlate : metalMid;
                            continue;
                        }
                    }

                    // 2. Heavy Torso & Spiked Pauldrons (y from 7 to 15, x from 5 to 18)
                    if (y >= 7 && y <= 15 && x >= 5 && x <= 18)
                    {
                        bool isSpikePauldron = (x <= 6 || x >= 17) && (y >= 12);
                        bool isTorsoEdge = (x == 7 || x == 16 || y == 7);
                        bool isCrimsonChest = (x >= 10 && x <= 13 && y >= 9 && y <= 13);

                        if (isSpikePauldron) colors[idx] = hornColor;
                        else if (isCrimsonChest) colors[idx] = (y == 11) ? crimsonGlow : crimsonTrim;
                        else if (isTorsoEdge) colors[idx] = blackPlate;
                        else colors[idx] = metalMid;
                        continue;
                    }

                    // 3. Horned Helmet & Glowing Visor (y from 16 to 22, x from 6 to 17)
                    if (y >= 16 && y <= 22 && x >= 6 && x <= 17)
                    {
                        // Curved Demon Horns (Left x: 6~8, Right x: 15~17, y: 19~22)
                        bool isLeftHorn = (x <= 8 && y >= 19 && (y - 19) >= (8 - x));
                        bool isRightHorn = (x >= 15 && y >= 19 && (y - 19) >= (x - 15));
                        if (isLeftHorn || isRightHorn)
                        {
                            colors[idx] = hornColor;
                            continue;
                        }

                        // Helm Faceplate (x from 9 to 14, y from 16 to 21)
                        if (x >= 9 && x <= 14 && y >= 16 && y <= 21)
                        {
                            bool isVisorSlit = (y == 18 && x >= 10 && x <= 13);
                            if (isVisorSlit) colors[idx] = crimsonGlow;
                            else colors[idx] = (x == 9 || x == 14 || y == 21) ? blackPlate : metalMid;
                            continue;
                        }
                    }

                    // 4. Dual Battleaxes (Left Axe x: 1~4, Right Axe x: 19~22, y: 6~17)
                    bool isLeftAxe = (x >= 1 && x <= 4 && y >= 6 && y <= 17);
                    bool isRightAxe = (x >= 19 && x <= 22 && y >= 6 && y <= 17);
                    if (isLeftAxe || isRightAxe)
                    {
                        int relX = isLeftAxe ? x : (w - 1 - x);
                        bool isHandle = (relX == 3 && y >= 6 && y <= 15);
                        bool isBlade = (relX <= 2 && y >= 10 && y <= 16);
                        bool isBladeEdge = (relX == 1 && y >= 11 && y <= 15);

                        if (isBladeEdge) colors[idx] = crimsonGlow;
                        else if (isBlade) colors[idx] = axeBlade;
                        else if (isHandle) colors[idx] = axeHandle;
                        continue;
                    }
                }
            }

            tex.SetPixels32(colors);
            tex.Apply(false, true);

            _berserkBalthazarSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.40f), 16);
            return _berserkBalthazarSprite;
        }
    }
}
