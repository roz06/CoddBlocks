using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CoddBlock
{
    public class WelcomeLayout
    {
        public Rectangle CanvasRect { get; set; }
        public int LeftMargin { get; set; }
        public Rectangle BadgeRect { get; set; }
        public float HeroFontSize { get; set; }
        public Point HeroPos { get; set; }
        public int HeroLineStep { get; set; }
        public Rectangle BtnPlayNow { get; set; }
        public Rectangle BtnSettings { get; set; }
        public Rectangle BtnExit { get; set; }

        public int FigX { get; set; }
        public int FigW { get; set; }
        public int FigTopY { get; set; }
        public int FigBottomY { get; set; }
        public int FooterY { get; set; }

        // Settings overlay controls
        public Rectangle SettingsCardRect { get; set; }
        public Rectangle BtnSetMode { get; set; }
        public Rectangle BtnSetSnap { get; set; }
        public Rectangle BtnSetPrevLvl { get; set; }
        public Rectangle BtnSetNextLvl { get; set; }
        public Rectangle BtnSetWindow { get; set; }
        public Rectangle BtnSetBack { get; set; }
    }

    public class LevelSelectLayout
    {
        public Rectangle CanvasRect { get; set; }
        public Rectangle TitleRect { get; set; }
        public Rectangle BtnBack { get; set; }
        public Rectangle[] CategoryRects { get; set; }
        public Rectangle[] LevelCardRects { get; set; }
    }

    public static class WelcomeRenderer
    {
        public static bool IsFullScreen { get; set; }

        private static readonly Color BlueprintBlue = Color.FromArgb(38, 66, 176);
        private static readonly Color GridMinor = Color.FromArgb(16, 255, 255, 255);
        private static readonly Color GridMajor = Color.FromArgb(34, 255, 255, 255);

        private static readonly Color AcidLime = Color.FromArgb(221, 242, 96);
        private static readonly Color AcidLimeHover = Color.FromArgb(245, 255, 130);
        private static readonly Color BoneWhite = Color.FromArgb(242, 239, 233);
        private static readonly Color BoneHover = Color.FromArgb(255, 255, 255);
        private static readonly Color CoralAccent = Color.FromArgb(242, 112, 94);
        private static readonly Color PureBlack = Color.FromArgb(24, 24, 32);
        private static readonly Color PureWhite = Color.FromArgb(255, 255, 255);

        // Calculates responsive positions for welcome, settings, and menu artwork.
        public static WelcomeLayout ComputeLayout(int width, int height)
        {
            WelcomeLayout l = new WelcomeLayout();
            l.CanvasRect = new Rectangle(0, 0, width, height);

            int margin = ClampInt((int)(width * 0.05f), 28, 72);
            l.LeftMargin = margin;
            l.FooterY = height - ClampInt((int)(height * 0.08f), 44, 60);

            int badgeY = ClampInt((int)(height * 0.12f), 28, 100);
            l.BadgeRect = new Rectangle(margin, badgeY, 224, 24);

            float heroSize = Math.Min(width * 0.048f, height * 0.078f);
            if (heroSize < 30f) heroSize = 30f;
            if (heroSize > 72f) heroSize = 72f;
            l.HeroFontSize = heroSize;
            l.HeroLineStep = (int)(heroSize * 1.28f);

            int btnW = ClampInt((int)(width * 0.17f), 156, 220);
            int btnH = ClampInt((int)(height * 0.06f), 32, 44);
            int btnGap = ClampInt((int)(height * 0.018f), 8, 14);
            int menuHeight = btnH * 3 + btnGap * 2;

            int heroY = badgeY + 24 + ClampInt((int)(height * 0.10f), 24, 110);
            int maxHeroY = l.FooterY - 24 - menuHeight - ClampInt((int)(height * 0.04f), 18, 44) - l.HeroLineStep * 2;
            if (heroY > maxHeroY) heroY = Math.Max(badgeY + 34, maxHeroY);
            l.HeroPos = new Point(margin, heroY);

            int btnY = heroY + l.HeroLineStep * 2 + ClampInt((int)(height * 0.035f), 16, 40);
            if (btnY + menuHeight > l.FooterY - 16)
            {
                btnY = Math.Max(heroY + l.HeroLineStep * 2 + 8, l.FooterY - 16 - menuHeight);
            }
            int btnX = margin + 4;
            l.BtnPlayNow = new Rectangle(btnX, btnY, btnW, btnH);
            l.BtnSettings = new Rectangle(btnX, btnY + btnH + btnGap, btnW, btnH);
            l.BtnExit = new Rectangle(btnX, btnY + (btnH + btnGap) * 2, btnW, btnH);

            // Right-hand Figure area
            int minFigX = margin + Math.Max(btnW, 240) + 48;
            l.FigX = Math.Max(minFigX, (int)(width * 0.52f));
            l.FigW = Math.Max(200, width - l.FigX - margin);
            l.FigTopY = badgeY + 18;
            l.FigBottomY = l.FooterY - ClampInt((int)(height * 0.14f), 42, 160);

            int sw = Math.Min(380, width - 40);
            int sh = Math.Min(352, height - 40);
            int sx = (width - sw) / 2;
            int sy = (height - sh) / 2;
            l.SettingsCardRect = new Rectangle(sx, sy, sw, sh);
            l.BtnSetMode = new Rectangle(sx + 150, sy + 74, sw - 176, 36);
            l.BtnSetSnap = new Rectangle(sx + 150, sy + 126, sw - 176, 36);
            l.BtnSetPrevLvl = new Rectangle(sx + 150, sy + 178, 38, 36);
            l.BtnSetNextLvl = new Rectangle(sx + sw - 64, sy + 178, 38, 36);
            l.BtnSetWindow = new Rectangle(sx + 150, sy + 230, sw - 176, 36);
            l.BtnSetBack = new Rectangle(sx + 26, sy + sh - 58, sw - 52, 40);

            return l;
        }

        // Calculates responsive rectangles for proficiency groups, level cards, and navigation.
        public static LevelSelectLayout ComputeLevelSelectLayout(
            int width,
            int height,
            List<BlueprintLevel> levels)
        {
            LevelSelectLayout layout = new LevelSelectLayout();
            layout.CanvasRect = new Rectangle(0, 0, width, height);

            int margin = ClampInt((int)(width * 0.05f), 24, 64);
            int titleY = ClampInt((int)(height * 0.08f), 24, 52);
            int titleH = 54;
            layout.TitleRect = new Rectangle(margin, titleY, ClampInt((int)(width * 0.34f), 240, 360), titleH);
            layout.BtnBack = new Rectangle(width - margin - 168, titleY + 7, 168, 40);

            int rowTop = titleY + titleH + 14;
            int rowGap = 8;
            int bottomMargin = ClampInt((int)(height * 0.05f), 18, 40);

            int groupCount = 0;
            int maxLevelsInGroup = 0;
            int currentGroupSize = 0;
            string currentStage = null;
            for (int i = 0; i < levels.Count; i++)
            {
                if (i == 0 || levels[i].Stage != currentStage)
                {
                    if (currentGroupSize > maxLevelsInGroup) maxLevelsInGroup = currentGroupSize;
                    groupCount++;
                    currentGroupSize = 0;
                    currentStage = levels[i].Stage;
                }
                currentGroupSize++;
            }
            if (currentGroupSize > maxLevelsInGroup) maxLevelsInGroup = currentGroupSize;

            int rowHeight = Math.Max(58,
                (height - rowTop - bottomMargin - rowGap * Math.Max(0, groupCount - 1)) /
                Math.Max(1, groupCount));

            int categoryWidth = ClampInt((int)(width * 0.065f), 46, 64);
            int contentLeft = margin + categoryWidth + 12;
            int contentWidth = Math.Max(0, width - margin - contentLeft);
            int cardGap = 8;
            int columnCount = Math.Min(3, Math.Max(1, maxLevelsInGroup));
            int cardWidth = Math.Max(1, Math.Min(290,
                (contentWidth - cardGap * (columnCount - 1)) / columnCount));

            layout.CategoryRects = new Rectangle[groupCount];
            layout.LevelCardRects = new Rectangle[levels.Count];
            int levelIndex = 0;
            for (int row = 0; row < groupCount; row++)
            {
                int y = rowTop + row * (rowHeight + rowGap);
                layout.CategoryRects[row] = new Rectangle(margin, y, categoryWidth, rowHeight);
                int groupStart = levelIndex;
                string stage = levels[groupStart].Stage;
                while (levelIndex < levels.Count && levels[levelIndex].Stage == stage)
                {
                    levelIndex++;
                }

                int groupSize = levelIndex - groupStart;
                int groupWidth = groupSize * cardWidth + (groupSize - 1) * cardGap;
                int groupLeft = contentLeft + Math.Max(0, (contentWidth - groupWidth) / 2);
                for (int column = 0; column < groupSize; column++)
                {
                    int cardIndex = groupStart + column;
                    layout.LevelCardRects[cardIndex] = new Rectangle(
                        groupLeft + column * (cardWidth + cardGap), y, cardWidth, rowHeight);
                }
            }

            return layout;
        }

        // Draws the level-selection screen and marks levels by unlock and completion status.
        public static void RenderLevelSelect(
            Graphics g,
            LevelSelectLayout layout,
            List<BlueprintLevel> levels,
            int highestUnlockedIndex,
            int highestCompletedIndex,
            bool sandboxMode,
            Point hoverPos)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            DrawBlueprintGrid(g, layout.CanvasRect);

            using (SolidBrush titleFill = new SolidBrush(AcidLime))
            using (Pen border = new Pen(PureBlack, 2f))
            using (Font titleFont = UiFont.Create("Consolas", 19f, FontStyle.Bold))
            using (Font buttonFont = UiFont.Create("Consolas", 8.5f, FontStyle.Bold))
            {
                g.FillRectangle(titleFill, layout.TitleRect);
                g.DrawRectangle(border, layout.TitleRect);
                DrawCenteredText(g, "ERD LEARNING PATH", titleFont, PureBlack, layout.TitleRect);
                DrawHardShadowButton(g, layout.BtnBack, "<  RETURN TO MENU", buttonFont, BoneWhite, BoneHover, hoverPos);
            }

            using (SolidBrush categoryFill = new SolidBrush(BoneWhite))
            using (Pen border = new Pen(PureBlack, 2f))
            using (Font categoryFont = UiFont.Create("Consolas", 7.5f, FontStyle.Bold))
            {
                int levelIndex = 0;
                for (int i = 0; i < layout.CategoryRects.Length; i++)
                {
                    Rectangle categoryRect = layout.CategoryRects[i];
                    string categoryName = levels[levelIndex].Stage;
                    g.FillRectangle(categoryFill, categoryRect);
                    g.DrawRectangle(border, categoryRect);

                    GraphicsState state = g.Save();
                    g.TranslateTransform(categoryRect.X + categoryRect.Width / 2f, categoryRect.Y + categoryRect.Height / 2f);
                    g.RotateTransform(-90f);
                    Rectangle rotated = new Rectangle(
                        -categoryRect.Height / 2, -categoryRect.Width / 2, categoryRect.Height, categoryRect.Width);
                    DrawCenteredText(g, categoryName, categoryFont, PureBlack, rotated);
                    g.Restore(state);

                    while (levelIndex < levels.Count && levels[levelIndex].Stage == categoryName)
                    {
                        levelIndex++;
                    }
                }
            }

            for (int i = 0; i < levels.Count && i < layout.LevelCardRects.Length; i++)
            {
                bool unlocked = sandboxMode || i <= highestUnlockedIndex;
                bool completed = !sandboxMode && i <= highestCompletedIndex;
                DrawLevelCard(g, layout.LevelCardRects[i], levels[i], i, unlocked, completed, hoverPos);
            }
        }

        // Draws one level card with its title, learning focus, and current status.
        private static void DrawLevelCard(
            Graphics g,
            Rectangle rect,
            BlueprintLevel level,
            int levelIndex,
            bool unlocked,
            bool completed,
            Point hoverPos)
        {
            bool hovered = unlocked && rect.Contains(hoverPos);
            float lift = Motion.Ease("btn" + rect, hovered ? 1f : 0f);
            int rise = (int)Math.Round(lift * 3);
            Rectangle drawRect = new Rectangle(rect.X - rise, rect.Y - rise, rect.Width, rect.Height);
            Color fillColor = !unlocked ? Color.FromArgb(188, 184, 176) : (hovered ? AcidLimeHover : BoneWhite);
            using (SolidBrush shadow = new SolidBrush(PureBlack))
            using (SolidBrush fill = new SolidBrush(fillColor))
            using (Pen border = new Pen(PureBlack, 2f))
            using (Font stageFont = UiFont.Create("Consolas", 7.5f, FontStyle.Bold))
            using (Font levelFont = UiFont.Create("Consolas", 9.5f, FontStyle.Bold))
            using (Font detailFont = UiFont.Create("Consolas", 6.5f, FontStyle.Regular))
            using (Font statusFont = UiFont.Create("Consolas", 7f, FontStyle.Bold))
            using (SolidBrush statusBrush = new SolidBrush(unlocked ? Color.FromArgb(32, 112, 52) : Color.FromArgb(108, 40, 32)))
            {
                g.FillRectangle(shadow, rect.X + 4, rect.Y + 4, rect.Width, rect.Height);
                g.FillRectangle(fill, drawRect);
                g.DrawRectangle(border, drawRect);

                Rectangle stage = new Rectangle(drawRect.X + 8, drawRect.Y + 4, drawRect.Width - 16, 12);
                DrawCenteredText(g, "LEVEL " + (levelIndex + 1) + "  //  " + level.Stage, stageFont, PureBlack, stage);

                Rectangle title = new Rectangle(drawRect.X + 8, stage.Bottom + 1, drawRect.Width - 16, 17);
                DrawCenteredText(g, level.Title, levelFont, PureBlack, title);

                string status = !unlocked ? "LOCKED // CLEAR PREVIOUS" :
                    (completed ? "CLEARED" : "READY TO PLAY");
                Rectangle statusRect = new Rectangle(drawRect.X + 8, drawRect.Bottom - 19, drawRect.Width - 16, 15);
                DrawCenteredText(g, status, statusFont, statusBrush.Color, statusRect);

                Rectangle focus = new Rectangle(
                    drawRect.X + 10, title.Bottom + 1, drawRect.Width - 20,
                    Math.Max(8, statusRect.Top - title.Bottom - 3));
                using (StringFormat focusFormat = new StringFormat())
                {
                    focusFormat.Alignment = StringAlignment.Center;
                    focusFormat.LineAlignment = StringAlignment.Near;
                    focusFormat.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(level.LearningFocus, detailFont, Brushes.Black, focus, focusFormat);
                }
            }
        }

        // Paints the welcome screen and optionally overlays the settings panel.
        public static void Render(
            Graphics g,
            WelcomeLayout layout,
            BlueprintEngine engine,
            bool showSettings,
            Point hoverPos,
            float pulsePhase,
            int highestUnlockedIndex)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            DrawBlueprintGrid(g, layout.CanvasRect);
            DrawLavaLampVertices(g, layout.CanvasRect, pulsePhase);
            DrawLeftHeroAndMenu(g, layout, hoverPos);
            DrawRightFigureArtwork(g, layout, pulsePhase);
            DrawFooter(g, layout);

            if (showSettings)
            {
                DrawSettingsOverlay(g, layout, engine, hoverPos, highestUnlockedIndex);
            }
        }

        // Paints the blue background and its minor and major blueprint grid lines.
        private static void DrawBlueprintGrid(Graphics g, Rectangle rect)
        {
            using (SolidBrush bg = new SolidBrush(BlueprintBlue))
            {
                g.FillRectangle(bg, rect);
            }
            using (Pen minor = new Pen(GridMinor, 1f))
            {
                for (int x = 20; x < rect.Width; x += 20)
                {
                    if (x % 80 == 0) continue;
                    g.DrawLine(minor, x, 0, x, rect.Bottom);
                }
                for (int y = 20; y < rect.Height; y += 20)
                {
                    if (y % 80 == 0) continue;
                    g.DrawLine(minor, 0, y, rect.Right, y);
                }
            }
            using (Pen major = new Pen(GridMajor, 1f))
            {
                for (int x = 80; x < rect.Width; x += 80)
                {
                    g.DrawLine(major, x, 0, x, rect.Bottom);
                }
                for (int y = 80; y < rect.Height; y += 80)
                {
                    g.DrawLine(major, 0, y, rect.Right, y);
                }
            }
        }

        // Draws the pulsing field of glowing dots behind the welcome-screen artwork.
        private static void DrawLavaLampVertices(Graphics g, Rectangle rect, float pulsePhase)
        {
            float scale = Math.Min(rect.Width, rect.Height);
            float radius = Math.Max(34f, scale * 0.085f);
            float[] centerX = new float[]
            {
                rect.Width * (0.12f + (float)Math.Sin(pulsePhase * 0.42f) * 0.035f),
                rect.Width * (0.25f + (float)Math.Sin(pulsePhase * 0.31f + 1.8f) * 0.04f),
                rect.Width * (0.40f + (float)Math.Sin(pulsePhase * 0.37f + 3.2f) * 0.035f),
                rect.Width * (0.55f + (float)Math.Sin(pulsePhase * 0.29f + 4.7f) * 0.04f),
                rect.Width * (0.70f + (float)Math.Sin(pulsePhase * 0.35f + 2.1f) * 0.035f),
                rect.Width * (0.85f + (float)Math.Sin(pulsePhase * 0.27f + 5.1f) * 0.04f)
            };
            float[] centerY = new float[]
            {
                rect.Height * (0.66f + (float)Math.Cos(pulsePhase * 0.33f) * 0.07f),
                rect.Height * (0.43f + (float)Math.Cos(pulsePhase * 0.28f + 1.3f) * 0.07f),
                rect.Height * (0.59f + (float)Math.Cos(pulsePhase * 0.36f + 2.7f) * 0.06f),
                rect.Height * (0.36f + (float)Math.Cos(pulsePhase * 0.30f + 4.4f) * 0.07f),
                rect.Height * (0.56f + (float)Math.Cos(pulsePhase * 0.32f + 0.8f) * 0.07f),
                rect.Height * (0.40f + (float)Math.Cos(pulsePhase * 0.26f + 3.5f) * 0.06f)
            };

            using (SolidBrush glow = new SolidBrush(Color.Transparent))
            using (SolidBrush dots = new SolidBrush(Color.Transparent))
            using (SolidBrush highlights = new SolidBrush(Color.Transparent))
            {
                for (int x = 6; x < rect.Width; x += 12)
                {
                    for (int y = 6; y < rect.Height; y += 12)
                    {
                        float field = 0f;
                        for (int i = 0; i < centerX.Length; i++)
                        {
                            float dx = x - centerX[i];
                            float dy = y - centerY[i];
                            float blobRadius = radius * (i % 2 == 0 ? 1f : 0.86f);
                            field += blobRadius * blobRadius / (dx * dx + dy * dy + 120f);
                        }

                        if (field < 0.38f)
                        {
                            continue;
                        }

                        float intensity = Math.Min(1f, Math.Max(0f, (field - 0.38f) * 0.72f));
                        float dotSize = 3f + intensity * 2.5f;
                        int dotAlpha = 30 + (int)(intensity * 205f);
                        int glowAlpha = (int)(intensity * 42f);
                        int red = 45 + (int)(intensity * 185f);
                        int green = 145 + (int)(intensity * 105f);

                        if (glowAlpha > 0)
                        {
                            glow.Color = Color.FromArgb(glowAlpha, 73, 177, 255);
                            float glowSize = dotSize * 2.2f;
                            g.FillEllipse(glow, x - glowSize * 0.5f, y - glowSize * 0.5f, glowSize, glowSize);
                        }

                        dots.Color = Color.FromArgb(dotAlpha, red, green, 255);
                        g.FillEllipse(dots, x - dotSize * 0.5f, y - dotSize * 0.5f, dotSize, dotSize);

                        if (intensity > 0.72f)
                        {
                            highlights.Color = Color.FromArgb((int)((intensity - 0.72f) * 255f), 235, 250, 255);
                            g.FillEllipse(highlights, x - 1f, y - 1f, 2f, 2f);
                        }
                    }
                }
            }
        }

        // Draws the welcome-screen title badge and its main navigation buttons.
        private static void DrawLeftHeroAndMenu(Graphics g, WelcomeLayout layout, Point hoverPos)
        {
            using (SolidBrush lime = new SolidBrush(AcidLime))
            using (Pen black = new Pen(PureBlack, 1.5f))
            using (Font badgeFont = UiFont.Create("Consolas", 7.5f, FontStyle.Bold))
            {
                g.FillRectangle(lime, layout.BadgeRect);
                g.DrawRectangle(black, layout.BadgeRect);
                DrawCenteredText(g, "ERD LEARNING PATH / 5 STAGES", badgeFont, PureBlack, layout.BadgeRect);
            }

            using (Font heroFont = UiFont.Create("Arial Black", layout.HeroFontSize, FontStyle.Bold))
            using (SolidBrush boneBrush = new SolidBrush(BoneWhite))
            {
                g.DrawString("CODD", heroFont, boneBrush, layout.HeroPos.X, layout.HeroPos.Y);
                g.DrawString("BLOCKS", heroFont, boneBrush, layout.HeroPos.X, layout.HeroPos.Y + layout.HeroLineStep);
            }

            using (Font btnFont = UiFont.Create("Consolas", 9.5f, FontStyle.Bold))
            {
                DrawHardShadowButton(g, layout.BtnPlayNow, "PLAY NOW  \u2192", btnFont, AcidLime, AcidLimeHover, hoverPos);
                DrawHardShadowButton(g, layout.BtnSettings, "SETTINGS", btnFont, BoneWhite, BoneHover, hoverPos);
                DrawHardShadowButton(g, layout.BtnExit, "EXIT", btnFont, BoneWhite, BoneHover, hoverPos);
            }
        }

        // Scales and draws the animated isometric illustration on the welcome screen.
        private static void DrawRightFigureArtwork(Graphics g, WelcomeLayout layout, float pulsePhase)
        {
            int figX = layout.FigX;
            int figW = layout.FigW;

            using (Font capFont = UiFont.Create("Consolas", 7.5f, FontStyle.Regular))
            using (SolidBrush faintWhite = new SolidBrush(Color.FromArgb(205, 255, 255, 255)))
            using (Pen rulePen = new Pen(Color.FromArgb(145, 255, 255, 255), 1f))
            {
                g.DrawString("FIG. 01 \u2014 CONTROLLED CHAOS", capFont, faintWhite, figX, layout.FigTopY - 16);
                g.DrawLine(rulePen, figX, layout.FigTopY, figX + figW, layout.FigTopY);

                // Scale & center the isometric cluster cleanly inside [figX..figX+figW] x [FigTopY..FigBottomY]
                float availW = Math.Max(140f, figW - 16f);
                float availH = Math.Max(140f, layout.FigBottomY - layout.FigTopY - 16f);
                float scale = Math.Min(availW / 380f, availH / 310f);
                if (scale < 0.45f) scale = 0.45f;
                if (scale > 1.65f) scale = 1.65f;

                float cx = figX + figW * 0.5f;
                float cy = (layout.FigTopY + layout.FigBottomY) * 0.5f;

                GraphicsState st = g.Save();
                g.TranslateTransform(cx, cy);
                g.ScaleTransform(scale, scale);
                // Base cluster was centered around (765, 270)
                g.TranslateTransform(-765f, -270f);
                DrawIsometricCluster(g, pulsePhase);
                g.Restore(st);

                g.DrawLine(rulePen, figX, layout.FigBottomY, figX + figW, layout.FigBottomY);
                g.DrawString("STACK HEIGHT: \u221E", capFont, faintWhite, figX, layout.FigBottomY + 10);
                if (figW >= 290)
                {
                    g.DrawString("GRAVITY: NON-NEGOTIABLE", capFont, faintWhite, figX + figW - 152, layout.FigBottomY + 10);
                }
            }
        }

        // Draws the animated blocks, sparkles, and accent strokes in the hero illustration.
        private static void DrawIsometricCluster(Graphics g, float pulsePhase)
        {
            float b1 = (float)Math.Sin(pulsePhase * 1.1f) * 3f;
            float b2 = (float)Math.Sin(pulsePhase * 1.1f + 1.2f) * 3.5f;
            float b3 = (float)Math.Sin(pulsePhase * 1.1f + 2.4f) * 2.5f;
            float b4 = (float)Math.Sin(pulsePhase * 1.1f + 3.6f) * 3f;
            float b5 = (float)Math.Sin(pulsePhase * 1.1f + 4.8f) * 3f;
            float b6 = (float)Math.Sin(pulsePhase * 1.1f + 5.5f) * 2.5f;

            DrawBurstTick(g, 680, 210, 650, 192, PureBlack, 2.5f);
            DrawBurstTick(g, 692, 198, 668, 178, PureBlack, 2.5f);
            DrawBurstTick(g, 706, 184, 694, 162, PureWhite, 3f);

            DrawBurstTick(g, 728, 160, 724, 140, PureBlack, 2.5f);
            DrawBurstTick(g, 742, 164, 744, 142, PureBlack, 2.5f);

            DrawBurstTick(g, 892, 240, 914, 224, PureBlack, 2.5f);
            DrawBurstTick(g, 896, 256, 924, 246, PureBlack, 2.5f);
            DrawBurstTick(g, 920, 272, 938, 268, PureWhite, 3f);

            DrawBurstTick(g, 622, 336, 598, 344, PureBlack, 2.5f);
            DrawBurstTick(g, 628, 352, 608, 364, PureBlack, 2.5f);
            DrawBurstTick(g, 636, 376, 624, 392, PureWhite, 3f);

            DrawBurstTick(g, 824, 372, 834, 392, PureBlack, 2.5f);

            DrawSparkleStar(g, 632, 174, 8, true);
            DrawSparkleStar(g, 708, 230, 12, true);
            DrawSparkleStar(g, 836, 232, 11, false);
            DrawSparkleStar(g, 908, 374, 9, true);

            DrawPolyomino(g,
                new Point[] { new Point(0, 0), new Point(1, 0), new Point(2, 0), new Point(3, 0) },
                806, 152 + b1, 24f, 0.52f, 16f, AcidLime, BoneWhite, CoralAccent);

            DrawPolyomino(g,
                new Point[] { new Point(0, 0), new Point(1, 0), new Point(2, 0), new Point(0, 1) },
                644, 242 + b2, 24f, -0.58f, 16f, BoneWhite, AcidLime, BoneWhite);

            DrawPolyomino(g,
                new Point[] { new Point(0, 0), new Point(1, 0), new Point(1, 1) },
                730, 224 + b3, 24f, 0.48f, 16f, AcidLime, BoneWhite, AcidLime);

            DrawPolyomino(g,
                new Point[] { new Point(0, 0), new Point(1, 0), new Point(2, 0), new Point(1, 1) },
                734, 276 + b4, 24f, 0.45f, 16f, AcidLime, BoneWhite, BoneWhite);

            DrawPolyomino(g,
                new Point[] { new Point(0, 0), new Point(1, 0), new Point(0, 1), new Point(1, 1) },
                844, 278 + b5, 25f, 0.48f, 18f, BoneWhite, CoralAccent, BoneWhite);

            DrawPolyomino(g,
                new Point[] { new Point(0, 0), new Point(1, 0), new Point(2, 0), new Point(1, 1) },
                676, 338 + b6, 25f, 0.50f, 17f, AcidLime, BoneWhite, CoralAccent);
        }

        // Draws a set of connected cells as a rotated, extruded isometric block.
        private static void DrawPolyomino(
            Graphics g,
            Point[] cells,
            float originX,
            float originY,
            float cellSize,
            float angleRad,
            float extrudeDepth,
            Color topColor,
            Color sideAColor,
            Color sideBColor)
        {
            float ux = (float)Math.Cos(angleRad) * cellSize;
            float uy = (float)Math.Sin(angleRad) * cellSize * 0.56f;

            float vx = (float)Math.Cos(angleRad + 1.65f) * cellSize;
            float vy = (float)Math.Sin(angleRad + 1.65f) * cellSize * 0.62f;

            List<Point> sorted = new List<Point>(cells);
            sorted.Sort(delegate(Point a, Point b)
            {
                float ay = a.X * uy + a.Y * vy;
                float by = b.X * uy + b.Y * vy;
                return ay.CompareTo(by);
            });

            using (SolidBrush shadowBrush = new SolidBrush(PureBlack))
            {
                for (int i = 0; i < sorted.Count; i++)
                {
                    Point c = sorted[i];
                    float px = originX + c.X * ux + c.Y * vx + 5f;
                    float py = originY + c.X * uy + c.Y * vy + extrudeDepth + 6f;

                    PointF[] shPoly = new PointF[]
                    {
                        new PointF(px, py),
                        new PointF(px + ux, py + uy),
                        new PointF(px + ux + vx, py + uy + vy),
                        new PointF(px + vx, py + vy)
                    };
                    g.FillPolygon(shadowBrush, shPoly);
                }
            }

            float crossZ = ux * vy - uy * vx;
            bool clockwise = crossZ > 0f;

            using (SolidBrush topB = new SolidBrush(topColor))
            using (SolidBrush leftB = new SolidBrush(sideAColor))
            using (SolidBrush rightB = new SolidBrush(sideBColor))
            using (Pen edgePen = new Pen(PureBlack, 2f))
            {
                edgePen.LineJoin = LineJoin.Miter;
                for (int i = 0; i < sorted.Count; i++)
                {
                    Point c = sorted[i];
                    float px = originX + c.X * ux + c.Y * vx;
                    float py = originY + c.X * uy + c.Y * vy;

                    PointF p0 = new PointF(px, py);
                    PointF p1 = new PointF(px + ux, py + uy);
                    PointF p2 = new PointF(px + ux + vx, py + uy + vy);
                    PointF p3 = new PointF(px + vx, py + vy);

                    PointF[] quad = new PointF[] { p0, p1, p2, p3 };
                    int sideIdx = 0;
                    for (int e = 0; e < 4; e++)
                    {
                        PointF a = quad[e];
                        PointF b = quad[(e + 1) % 4];
                        bool facesDown = clockwise ? (a.X > b.X + 0.01f) : (b.X > a.X + 0.01f);
                        if (facesDown)
                        {
                            PointF[] sideFace = new PointF[]
                            {
                                a,
                                b,
                                new PointF(b.X, b.Y + extrudeDepth),
                                new PointF(a.X, a.Y + extrudeDepth)
                            };
                            g.FillPolygon(sideIdx == 0 ? leftB : rightB, sideFace);
                            g.DrawPolygon(edgePen, sideFace);
                            sideIdx++;
                        }
                    }

                    g.FillPolygon(topB, quad);
                    g.DrawPolygon(edgePen, quad);
                }
            }
        }

        // Draws an eight-point decorative star with the selected fill treatment.
        private static void DrawSparkleStar(Graphics g, float cx, float cy, float r, bool filledBlack)
        {
            float inner = r * 0.28f;
            PointF[] pts = new PointF[]
            {
                new PointF(cx, cy - r),
                new PointF(cx + inner, cy - inner),
                new PointF(cx + r, cy),
                new PointF(cx + inner, cy + inner),
                new PointF(cx, cy + r),
                new PointF(cx - inner, cy + inner),
                new PointF(cx - r, cy),
                new PointF(cx - inner, cy - inner)
            };

            if (filledBlack)
            {
                using (SolidBrush b = new SolidBrush(PureBlack))
                {
                    g.FillPolygon(b, pts);
                }
            }
            else
            {
                using (SolidBrush b = new SolidBrush(PureWhite))
                using (Pen p = new Pen(PureBlack, 2f))
                {
                    g.FillPolygon(b, pts);
                    g.DrawPolygon(p, pts);
                }
            }
        }

        // Draws one short decorative stroke in the welcome-screen illustration.
        private static void DrawBurstTick(Graphics g, float x1, float y1, float x2, float y2, Color c, float width)
        {
            using (Pen p = new Pen(c, width))
            {
                g.DrawLine(p, x1, y1, x2, y2);
            }
        }

        // Draws the separator and informational text along the bottom of the welcome screen.
        private static void DrawFooter(Graphics g, WelcomeLayout layout)
        {
            using (Pen rulePen = new Pen(Color.FromArgb(145, 255, 255, 255), 1f))
            using (Font f = UiFont.Create("Consolas", 7.5f, FontStyle.Regular))
            using (SolidBrush txt = new SolidBrush(Color.FromArgb(205, 255, 255, 255)))
            {
                int yRule = layout.FooterY;
                int m = layout.LeftMargin;
                g.DrawLine(rulePen, m, yRule, layout.CanvasRect.Width - m, yRule);

                g.DrawString("\u00A9 2026 CODDBLOCKS", f, txt, m, yRule + 14);
                string mid = "LEARN DATA MODELING BY PLAYING.";
                SizeF midSz = g.MeasureString(mid, f);
                g.DrawString(mid, f, txt, (layout.CanvasRect.Width - midSz.Width) * 0.5f, yRule + 14);

                string right = "LESSONS   /   SANDBOX   /   BP-01..05";
                SizeF rightSz = g.MeasureString(right, f);
                g.DrawString(right, f, txt, layout.CanvasRect.Width - m - rightSz.Width, yRule + 14);
            }
        }

        // Draws the dimmed backdrop and settings card with current mode and snap values.
        private static void DrawSettingsOverlay(
            Graphics g,
            WelcomeLayout layout,
            BlueprintEngine engine,
            Point hoverPos,
            int highestUnlockedIndex)
        {
            using (SolidBrush scrim = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            {
                g.FillRectangle(scrim, layout.CanvasRect);
            }

            Rectangle card = layout.SettingsCardRect;
            using (SolidBrush sh = new SolidBrush(PureBlack))
            {
                g.FillRectangle(sh, card.X + 6, card.Y + 6, card.Width, card.Height);
            }
            using (SolidBrush fill = new SolidBrush(BoneWhite))
            using (Pen border = new Pen(PureBlack, 2f))
            using (Pen rule = new Pen(PureBlack, 1f))
            using (Font titleFont = UiFont.Create("Consolas", 11f, FontStyle.Bold))
            using (Font labelFont = UiFont.Create("Consolas", 9f, FontStyle.Bold))
            using (SolidBrush blackBrush = new SolidBrush(PureBlack))
            {
                g.FillRectangle(fill, card);
                g.DrawRectangle(border, card);

                g.DrawString("SETTINGS // CONFIG", titleFont, blackBrush, card.X + 24, card.Y + 20);
                g.DrawLine(rule, card.X, card.Y + 54, card.Right, card.Y + 54);

                g.DrawString("GAME MODE", labelFont, blackBrush, card.X + 24, layout.BtnSetMode.Y + 10);
                string modeTxt = engine.Mode == GameMode.Challenge ? "LESSONS (BP-01..05)" : "FREE SANDBOX";
                DrawHardShadowButton(g, layout.BtnSetMode, modeTxt, labelFont, PureWhite, AcidLimeHover, hoverPos);

                g.DrawString("SNAP MODE", labelFont, blackBrush, card.X + 24, layout.BtnSetSnap.Y + 10);
                string snapTxt = engine.Snap == SnapMode.GridAndAlign ? "GRID + ALIGN" :
                                 (engine.Snap == SnapMode.GridOnly ? "GRID 20PX" : "FREE");
                DrawHardShadowButton(g, layout.BtnSetSnap, snapTxt, labelFont, PureWhite, AcidLimeHover, hoverPos);

                g.DrawString("START LEVEL", labelFont, blackBrush, card.X + 24, layout.BtnSetPrevLvl.Y + 10);
                bool canGoPrevious = engine.Mode == GameMode.Sandbox || engine.CurrentLevelIndex > 0;
                bool canGoNext = engine.Mode == GameMode.Sandbox || engine.CurrentLevelIndex < highestUnlockedIndex;
                Color disabled = Color.FromArgb(190, 185, 176);
                DrawHardShadowButton(
                    g, layout.BtnSetPrevLvl, "<", labelFont,
                    canGoPrevious ? PureWhite : disabled, canGoPrevious ? AcidLimeHover : disabled,
                    canGoPrevious ? hoverPos : Point.Empty);
                DrawHardShadowButton(
                    g, layout.BtnSetNextLvl, ">", labelFont,
                    canGoNext ? PureWhite : disabled, canGoNext ? AcidLimeHover : disabled,
                    canGoNext ? hoverPos : Point.Empty);
                Rectangle lvlDisplay = new Rectangle(layout.BtnSetPrevLvl.Right + 6, layout.BtnSetPrevLvl.Y,
                    layout.BtnSetNextLvl.Left - layout.BtnSetPrevLvl.Right - 12, layout.BtnSetPrevLvl.Height);
                string lvlName = engine.CurrentLevel != null ? engine.CurrentLevel.Code : "BP-01";
                DrawCenteredText(g, lvlName, labelFont, PureBlack, lvlDisplay);

                g.DrawString("DISPLAY", labelFont, blackBrush, card.X + 24, layout.BtnSetWindow.Y + 10);
                DrawHardShadowButton(g, layout.BtnSetWindow, IsFullScreen ? "FULL SCREEN" : "WINDOWED",
                    labelFont, PureWhite, AcidLimeHover, hoverPos);

                DrawHardShadowButton(g, layout.BtnSetBack, "SAVE & BACK", labelFont, AcidLime, AcidLimeHover, hoverPos);
            }
        }

        // Draws a button with a hard-offset shadow and hover-sensitive fill.
        private static void DrawHardShadowButton(
            Graphics g,
            Rectangle rect,
            string text,
            Font font,
            Color baseColor,
            Color hoverColor,
            Point hoverPos)
        {
            bool hovered = rect.Contains(hoverPos);
            float lift = Motion.Ease("btn" + rect, hovered ? 1f : 0f);
            int rise = (int)Math.Round(lift * 3);
            Rectangle drawRect = new Rectangle(rect.X - rise, rect.Y - rise, rect.Width, rect.Height);

            using (SolidBrush sh = new SolidBrush(PureBlack))
            {
                g.FillRectangle(sh, rect.X + 4, rect.Y + 4, rect.Width, rect.Height);
            }

            using (SolidBrush fill = new SolidBrush(Motion.Blend(baseColor, hoverColor, lift)))
            using (Pen border = new Pen(PureBlack, 2f))
            {
                g.FillRectangle(fill, drawRect);
                g.DrawRectangle(border, drawRect);
            }

            DrawCenteredText(g, text, font, PureBlack, drawRect);
        }

        // Draws text centered horizontally and vertically inside a rectangle.
        private static void DrawCenteredText(Graphics g, string text, Font font, Color color, Rectangle rect)
        {
            using (SolidBrush brush = new SolidBrush(color))
            using (StringFormat fmt = new StringFormat())
            {
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                g.DrawString(text, font, brush, rect, fmt);
            }
        }

        // Restricts an integer value to an inclusive minimum and maximum.
        private static int ClampInt(int v, int min, int max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}