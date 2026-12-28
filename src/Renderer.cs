using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace CoddBlock
{
    public class DragVisualState
    {
        public bool IsDragging { get; set; }
        public bool FromToolbox { get; set; }
        public int? MovingShapeId { get; set; }
        public ShapeKind Kind { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int RotationDeg { get; set; }
        public Point CursorScreenPos { get; set; }
        public SnapResult Snap { get; set; }
        public bool OverBlueprint { get; set; }
        public bool OverToolboxDelete { get; set; }
    }

    public class LinkDragState
    {
        public bool IsLinking { get; set; }
        public int FromShapeId { get; set; }
        public Point StartWorldPos { get; set; }
        public Point CursorWorldPos { get; set; }
        public int? HoverTargetShapeId { get; set; }
    }

    public class UiLayout
    {
        public Rectangle CanvasRect { get; set; }
        public Rectangle TopHudRect { get; set; }
        public Rectangle ToolboxRect { get; set; }
        public Rectangle NameBankRect { get; set; }
        public Rectangle InstructionRect { get; set; }
        public Rectangle BoardRect { get; set; }
        public Point PlayOrigin { get; set; }
        public float MaxZoom { get; set; }
        public float FitZoom { get; set; }
        public int ToolboxRowHeight { get; set; }
        public int ToolboxSlotTop { get; set; }

        // Top HUD controls
        public Rectangle BtnPrevLevel { get; set; }
        public Rectangle BtnNextLevel { get; set; }
        public Rectangle BtnModeToggle { get; set; }
        public Rectangle BtnUndo { get; set; }
        public Rectangle BtnReset { get; set; }
        public Rectangle BtnZoomOut { get; set; }
        public Rectangle BtnZoomIn { get; set; }

        // Toolbox controls
        public Rectangle BtnSnapMode { get; set; }
        public Rectangle BtnRotate { get; set; }
        public Rectangle BtnLinkMode { get; set; }
        public Rectangle BtnDelete { get; set; }

        // Link Inspector buttons (shown when a link is selected)
        public Rectangle BtnLinkCardA { get; set; }
        public Rectangle BtnLinkCardB { get; set; }
        public Rectangle BtnLinkPart { get; set; }
        public Rectangle BtnLinkDel { get; set; }

        // Level complete banner buttons
        public Rectangle BannerRect { get; set; }
        public Rectangle BtnBannerReplay { get; set; }
        public Rectangle BtnBannerNext { get; set; }
    }

    public static class Renderer
    {
        private static readonly Color BlueprintBlue = Color.FromArgb(38, 66, 176);
        private static readonly Color GridMinor = Color.FromArgb(16, 255, 255, 255);
        private static readonly Color GridMajor = Color.FromArgb(34, 255, 255, 255);

        private static readonly Color BoneWhite = Color.FromArgb(242, 239, 233);
        private static readonly Color BoneHover = Color.FromArgb(255, 255, 255);
        private static readonly Color MutedPanel = Color.FromArgb(214, 210, 202);
        private static readonly Color AcidLime = Color.FromArgb(221, 242, 96);
        private static readonly Color PureBlack = Color.FromArgb(24, 24, 32);
        private static readonly Color PureWhite = Color.FromArgb(255, 255, 255);
        private static readonly Color CoralAccent = Color.FromArgb(242, 112, 94);
        private static readonly Color HazardRed = Color.FromArgb(255, 64, 64);

        // Maps each symbol kind to its visual accent color.
        public static Color GetShapeColor(ShapeKind kind)
        {
            switch (kind)
            {
                case ShapeKind.Rectangle:
                    return Color.FromArgb(230, 255, 69); // Acid Yellow
                case ShapeKind.Oval:
                    return Color.FromArgb(108, 230, 101); // Bright Green
                case ShapeKind.Diamond:
                    return Color.FromArgb(20, 212, 212); // Vivid Teal
                case ShapeKind.WeakEntity:
                    return Color.FromArgb(44, 224, 128); // Emerald
                case ShapeKind.IdentifyingRelationship:
                    return Color.FromArgb(157, 107, 255); // Electric Violet
                case ShapeKind.DerivedAttribute:
                    return Color.FromArgb(255, 196, 0); // Amber Gold
                case ShapeKind.MultiValuedAttribute:
                    return Color.FromArgb(255, 99, 77); // Coral Red
                default:
                    return AcidLime;
            }
        }

        // Returns the compact label used to identify a symbol kind in the interface.
        public static string GetShapeShortCode(ShapeKind kind)
        {
            switch (kind)
            {
                case ShapeKind.Rectangle:
                    return "ENT";
                case ShapeKind.Oval:
                    return "ATTR";
                case ShapeKind.Diamond:
                    return "REL";
                case ShapeKind.WeakEntity:
                    return "WEAK";
                case ShapeKind.IdentifyingRelationship:
                    return "ID-R";
                case ShapeKind.DerivedAttribute:
                    return "DERV";
                case ShapeKind.MultiValuedAttribute:
                    return "MULT";
                default:
                    return "BLK";
            }
        }

        // Calculates the positions and sizes of gameplay controls for the current window.
        public static UiLayout ComputeLayout(int clientWidth, int clientHeight, BlueprintEngine engine)
        {
            UiLayout layout = new UiLayout();
            layout.CanvasRect = new Rectangle(0, 0, clientWidth, clientHeight);

            const int sideW = 200, pad = 10, gap = 8;
            int marginX = pad, marginY = pad;
            int panelW = sideW - pad * 2;
            int hudH = 56, row1H = 28, row2H = 28, headerH = 26, actionH = 30;

            layout.TopHudRect = new Rectangle(pad, pad, panelW, hudH);
            int tbY = pad + hudH + gap;
            int bankRows = (engine.CurrentLevel.NameWords.Count + 1) / 2;
            int bankH = 27 + bankRows * 19;
            int rowH = ClampInt((clientHeight - tbY - headerH - actionH - gap - bankH - pad) / 7, 22, 34);
            layout.ToolboxRect = new Rectangle(pad, tbY, panelW, headerH + rowH * 7 + actionH);
            layout.ToolboxSlotTop = tbY + headerH;
            layout.ToolboxRowHeight = rowH;
            layout.NameBankRect = new Rectangle(pad, layout.ToolboxRect.Bottom + gap, panelW,
                Math.Min(bankH, clientHeight - layout.ToolboxRect.Bottom - gap - pad));

            int instructionW = clientWidth >= 1000 ? 224 : 180;
            layout.InstructionRect = new Rectangle(
                clientWidth - pad - instructionW, pad, instructionW, clientHeight - pad * 2 - 54);
            int boardLeft = sideW + 10;
            int boardRight = layout.InstructionRect.Left - 10;
            layout.BoardRect = new Rectangle(boardLeft, pad, Math.Max(1, boardRight - boardLeft), clientHeight - pad * 2);
            layout.MaxZoom = 2f;
            layout.FitZoom = Math.Min(1f, Math.Min(
                (float)layout.BoardRect.Width / LevelData.SchematicWidth,
                (float)layout.BoardRect.Height / LevelData.SchematicHeight));

            // Top HUD buttons
            int navW = 28;
            layout.BtnPrevLevel = new Rectangle(marginX + panelW - navW * 2, marginY, navW, row1H);
            layout.BtnNextLevel = new Rectangle(marginX + panelW - navW, marginY, navW, row1H);

            int modeW = (int)(panelW * 0.38f);
            int undoW = (panelW - modeW) / 2;
            int rstW = panelW - modeW - undoW;
            layout.BtnModeToggle = new Rectangle(marginX, marginY + row1H, modeW, row2H);
            layout.BtnUndo = new Rectangle(marginX + modeW, marginY + row1H, undoW, row2H);
            layout.BtnReset = new Rectangle(marginX + modeW + undoW, marginY + row1H, rstW, row2H);
            layout.BtnZoomIn = new Rectangle(clientWidth - marginX - 26, clientHeight - marginY - 40, 26, 26);
            layout.BtnZoomOut = new Rectangle(layout.BtnZoomIn.X - 72, layout.BtnZoomIn.Y, 26, 26);

            // Toolbox header snap toggle
            int snapW = 76;
            layout.BtnSnapMode = new Rectangle(marginX + panelW - snapW, tbY, snapW, headerH);

            // Toolbox action row (3 equal cells: ROT [R] | LINK [L] | DEL)
            int actionY = layout.ToolboxSlotTop + rowH * 7;
            int w3 = panelW / 3;
            layout.BtnRotate = new Rectangle(marginX, actionY, w3, actionH);
            layout.BtnLinkMode = new Rectangle(marginX + w3, actionY, w3, actionH);
            layout.BtnDelete = new Rectangle(marginX + w3 * 2, actionY, panelW - w3 * 2, actionH);

            // Link inspector 4-cell action row (when link selected)
            int w4 = panelW / 4;
            layout.BtnLinkCardA = new Rectangle(marginX, actionY, w4, actionH);
            layout.BtnLinkCardB = new Rectangle(marginX + w4, actionY, w4, actionH);
            layout.BtnLinkPart = new Rectangle(marginX + w4 * 2, actionY, w4, actionH);
            layout.BtnLinkDel = new Rectangle(marginX + w4 * 3, actionY, panelW - w4 * 3, actionH);

            // Responsive PlayOrigin centered in open right-hand blueprint region
            float zoom = Math.Min(engine.ViewScale, layout.MaxZoom);
            int scaledBoardWidth = (int)Math.Round(LevelData.SchematicWidth * zoom);
            int scaledBoardHeight = (int)Math.Round(LevelData.SchematicHeight * zoom);
            int ox = layout.BoardRect.X + (layout.BoardRect.Width - scaledBoardWidth) / 2;
            int oy = layout.BoardRect.Y + (layout.BoardRect.Height - scaledBoardHeight) / 2;
            // Snap the board origin while keeping the scaled drawing inside its reserved viewport.
            ox = ClampInt(((ox + 10) / 20) * 20,
                layout.BoardRect.Left, layout.BoardRect.Right - scaledBoardWidth);
            oy = ClampInt(((oy + 10) / 20) * 20,
                layout.BoardRect.Top, layout.BoardRect.Bottom - scaledBoardHeight);
            layout.PlayOrigin = new Point(ox, oy);

            // Level complete banner centered in open blueprint space
            int bw = Math.Min(360, Math.Max(220, layout.BoardRect.Width - 24));
            int bh = 116;
            int bx = layout.BoardRect.X + (layout.BoardRect.Width - bw) / 2;
            int by = layout.BoardRect.Y + 24;
            layout.BannerRect = new Rectangle(bx, by, bw, bh);
            layout.BtnBannerReplay = new Rectangle(bx, by + 76, bw / 2, 40);
            layout.BtnBannerNext = new Rectangle(bx + bw / 2, by + 76, bw - bw / 2, 40);

            return layout;
        }

        // Draws the complete gameplay frame, including the board, controls, and drag previews.
        public static void RenderAll(
            Graphics g,
            UiLayout layout,
            BlueprintEngine engine,
            List<ToolboxItem> toolboxItems,
            DragVisualState drag,
            LinkDragState linkDrag,
            bool linkModeActive,
            Point hoverScreenPos,
            float zoom,
            float flowPhase,
            string draggingNameWord)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            DrawBlueprintField(g, layout, engine, drag, linkDrag, hoverScreenPos, zoom, flowPhase);
            DrawTopHud(g, layout, engine, hoverScreenPos);
            DrawToolbox(g, layout, engine, toolboxItems, drag, linkModeActive, hoverScreenPos);
            DrawNameBank(g, layout, engine, draggingNameWord, hoverScreenPos);
            DrawInstructions(g, layout, engine);

            if (engine.Mode == GameMode.Challenge && engine.LevelCompleted)
            {
                DrawLevelCompleteBanner(g, layout, engine, hoverScreenPos);
            }

            if (drag != null && drag.IsDragging && !drag.OverBlueprint)
            {
                DrawFloatingDragPreview(g, drag);
            }
            if (!string.IsNullOrEmpty(draggingNameWord))
            {
                DrawFloatingNameWord(g, draggingNameWord, hoverScreenPos);
            }

            DrawZoomControls(g, layout, hoverScreenPos, zoom);
        }

        // Paints the blueprint canvas, grid, symbols, connections, and interaction previews.
        private static void DrawBlueprintField(
            Graphics g,
            UiLayout layout,
            BlueprintEngine engine,
            DragVisualState drag,
            LinkDragState linkDrag,
            Point hoverScreenPos,
            float zoom,
            float flowPhase)
        {
            using (SolidBrush bg = new SolidBrush(BlueprintBlue))
            {
                g.FillRectangle(bg, layout.CanvasRect);
            }

            Point origin = layout.PlayOrigin;
            GraphicsState gridState = ApplyZoomTransform(g, origin, zoom);
            using (Pen minorPen = new Pen(GridMinor, 1f))
            {
                for (int x = BlueprintEngine.SubGrid; x < layout.CanvasRect.Width; x += BlueprintEngine.SubGrid)
                {
                    if (x % BlueprintEngine.MajorGrid == 0) continue;
                    g.DrawLine(minorPen, x, 0, x, layout.CanvasRect.Bottom);
                }
                for (int y = BlueprintEngine.SubGrid; y < layout.CanvasRect.Height; y += BlueprintEngine.SubGrid)
                {
                    if (y % BlueprintEngine.MajorGrid == 0) continue;
                    g.DrawLine(minorPen, 0, y, layout.CanvasRect.Right, y);
                }
            }

            using (Pen majorPen = new Pen(GridMajor, 1f))
            {
                for (int x = BlueprintEngine.MajorGrid; x < layout.CanvasRect.Width; x += BlueprintEngine.MajorGrid)
                {
                    g.DrawLine(majorPen, x, 0, x, layout.CanvasRect.Bottom);
                }
                for (int y = BlueprintEngine.MajorGrid; y < layout.CanvasRect.Height; y += BlueprintEngine.MajorGrid)
                {
                    g.DrawLine(majorPen, 0, y, layout.CanvasRect.Right, y);
                }
            }

            g.Restore(gridState);

            int stampX = layout.ToolboxRect.Right + 28;
            int stampY = layout.TopHudRect.Y + 4;
            using (Font stampFont = UiFont.Create("Consolas", 8f, FontStyle.Bold))
            using (SolidBrush whiteBrush = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
            using (SolidBrush faintBrush = new SolidBrush(Color.FromArgb(165, 255, 255, 255)))
            {
                string headerLine = engine.Mode == GameMode.Challenge && engine.CurrentLevel != null
                    ? string.Format("{0} // {1}", engine.CurrentLevel.Code, engine.CurrentLevel.Title)
                    : "SANDBOX // DRAG SYMBOLS; DRAG WORDS TO LABEL; SHIFT+DRAG TO CONNECT";
                RectangleF headerRect = new RectangleF(
                    stampX, stampY, Math.Max(0, layout.InstructionRect.Left - stampX - 8), stampFont.Height + 2);
                using (StringFormat headerFormat = new StringFormat())
                {
                    headerFormat.FormatFlags = StringFormatFlags.NoWrap;
                    headerFormat.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(headerLine, stampFont, whiteBrush, headerRect, headerFormat);
                }

                string meta = engine.Mode == GameMode.Challenge && engine.CurrentLevel != null
                    ? string.Format("SYMBOLS {0:D2}  |  LINKS {1:D2}  |  MOVES {2:D2}",
                        engine.Shapes.Count, engine.Connections.Count, engine.MoveCount)
                    : string.Format("SYMBOLS {0:D2}  |  LINKS {1:D2}  |  GRID {2}PX",
                        engine.Shapes.Count, engine.Connections.Count, BlueprintEngine.SnapStep);
                g.DrawString(meta, stampFont, faintBrush, stampX, stampY + 18);

                RectangleF statusRect = new RectangleF(
                    stampX, stampY + 34, Math.Max(0, layout.InstructionRect.Left - stampX - 8), stampFont.Height + 2);
                using (StringFormat statusFormat = new StringFormat())
                {
                    statusFormat.FormatFlags = StringFormatFlags.NoWrap;
                    statusFormat.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(engine.CompletionMessage ?? "", stampFont, whiteBrush, statusRect, statusFormat);
                }
            }

            GraphicsState viewportState = g.Save();
            g.SetClip(layout.BoardRect, CombineMode.Intersect);
            GraphicsState worldState = ApplyZoomTransform(g, origin, zoom);

            // Draw ERD relationship lines underneath shape edges, with cardinality badges on top
            DrawConnections(g, origin, engine, hoverScreenPos, flowPhase);

            for (int i = 0; i < engine.Shapes.Count; i++)
            {
                PlacedShape s = engine.Shapes[i];
                if (drag != null && drag.IsDragging && drag.MovingShapeId.HasValue && drag.MovingShapeId.Value == s.Id)
                {
                    DrawMovingOriginGhost(g, origin, s);
                    continue;
                }
                bool selected = engine.SelectedShapeId.HasValue && engine.SelectedShapeId.Value == s.Id;
                bool linkTarget = linkDrag != null && linkDrag.IsLinking && linkDrag.HoverTargetShapeId.HasValue && linkDrag.HoverTargetShapeId.Value == s.Id;
                DrawPlacedShape(g, origin, s, selected || linkTarget);
            }

            // Draw cardinality badges above shapes so they never clip behind shape borders
            DrawConnectionCardinalityBadges(g, origin, engine);

            // Live link-creation wire preview
            if (linkDrag != null && linkDrag.IsLinking)
            {
                DrawLinkDragPreview(g, origin, engine, linkDrag);
            }

            if (drag != null && drag.IsDragging && drag.OverBlueprint && drag.Snap != null)
            {
                DrawDragGhostAndSnap(g, layout, origin, drag);
            }

            g.Restore(worldState);
            g.Restore(viewportState);
        }

        // Applies and returns the graphics transform that zooms around the play origin.
        private static GraphicsState ApplyZoomTransform(Graphics g, Point origin, float zoom)
        {
            GraphicsState state = g.Save();
            using (Matrix transform = new Matrix(
                zoom, 0f, 0f, zoom,
                origin.X * (1f - zoom),
                origin.Y * (1f - zoom)))
            {
                g.MultiplyTransform(transform); // keep the window-level UI scale
            }
            return state;
        }

        // Draws the level navigation and mode, undo, and reset controls.
        private static void DrawTopHud(Graphics g, UiLayout layout, BlueprintEngine engine, Point hoverPos)
        {
            Rectangle r = layout.TopHudRect;
            using (SolidBrush sh = new SolidBrush(PureBlack))
            {
                g.FillRectangle(sh, r.X + 4, r.Y + 4, r.Width, r.Height);
            }
            using (SolidBrush fill = new SolidBrush(BoneWhite))
            {
                g.FillRectangle(fill, r);
            }

            int row1H = layout.BtnModeToggle.Y - r.Y;
            using (Font boldFont = UiFont.Create("Consolas", 8.5f, FontStyle.Bold))
            using (Font smallFont = UiFont.Create("Consolas", 8f, FontStyle.Bold))
            using (Pen blackPen = new Pen(PureBlack, 2f))
            using (Pen rulePen = new Pen(PureBlack, 1f))
            {
                if (engine.Mode == GameMode.Challenge && engine.CurrentLevel != null)
                {
                    Rectangle titleCell = new Rectangle(r.X, r.Y, layout.BtnPrevLevel.X - r.X, row1H);
                    string label = string.Format("{0} {1}", engine.CurrentLevel.Code, engine.CurrentLevel.Title);
                    DrawCenteredText(g, label, boldFont, PureBlack, titleCell);

                    DrawBrutalistCellButton(g, layout.BtnPrevLevel, "<", boldFont, false, AcidLime, hoverPos, true);
                    DrawBrutalistCellButton(g, layout.BtnNextLevel, ">", boldFont, false, AcidLime, hoverPos, true);
                }
                else
                {
                    Rectangle sandCell = new Rectangle(r.X, r.Y, r.Width, row1H);
                    using (SolidBrush limeFill = new SolidBrush(AcidLime))
                    {
                        g.FillRectangle(limeFill, sandCell);
                    }
                    DrawCenteredText(g, "FREE SANDBOX", boldFont, PureBlack, sandCell);
                }

                string modeLabel = engine.Mode == GameMode.Challenge ? "LESSON" : "FREE";
                DrawBrutalistCellButton(g, layout.BtnModeToggle, modeLabel, smallFont, true, AcidLime, hoverPos, true);
                DrawBrutalistCellButton(g, layout.BtnUndo, "UNDO", smallFont, false, AcidLime, hoverPos, engine.CanUndo);
                DrawBrutalistCellButton(g, layout.BtnReset, engine.Mode == GameMode.Challenge ? "RST" : "CLR", smallFont, false, CoralAccent, hoverPos, true);

                g.DrawLine(rulePen, r.X, r.Y + row1H, r.Right, r.Y + row1H);
                if (engine.Mode == GameMode.Challenge)
                {
                    g.DrawLine(rulePen, layout.BtnPrevLevel.X, r.Y, layout.BtnPrevLevel.X, r.Y + row1H);
                    g.DrawLine(rulePen, layout.BtnNextLevel.X, r.Y, layout.BtnNextLevel.X, r.Y + row1H);
                }
                g.DrawLine(rulePen, layout.BtnUndo.X, r.Y + row1H, layout.BtnUndo.X, r.Bottom);
                g.DrawLine(rulePen, layout.BtnReset.X, r.Y + row1H, layout.BtnReset.X, r.Bottom);
                g.DrawRectangle(blackPen, r);
            }
        }

        // Draws zoom buttons and the current zoom percentage.
        private static void DrawZoomControls(Graphics g, UiLayout layout, Point hoverPos, float zoom)
        {
            using (Font zoomFont = UiFont.Create("Consolas", 12f, FontStyle.Bold))
            using (Font zoomLabelFont = UiFont.Create("Consolas", 7.5f, FontStyle.Bold))
            {
                DrawBrutalistCellButton(g, layout.BtnZoomOut, "-", zoomFont, false, AcidLime,
                    hoverPos, zoom > 0.45f);
                DrawBrutalistCellButton(g, layout.BtnZoomIn, "+", zoomFont, false, AcidLime,
                    hoverPos, zoom < layout.MaxZoom);
                Rectangle labelRect = new Rectangle(
                    layout.BtnZoomOut.X, layout.BtnZoomOut.Bottom + 2,
                    layout.BtnZoomIn.Right - layout.BtnZoomOut.X, 14);
                DrawCenteredText(g, string.Format("{0:P0}", zoom), zoomLabelFont, PureWhite, labelRect);
            }
        }

        // Draws available symbols, toolbox actions, and contextual link or selection details.
        private static void DrawToolbox(
            Graphics g,
            UiLayout layout,
            BlueprintEngine engine,
            List<ToolboxItem> items,
            DragVisualState drag,
            bool linkModeActive,
            Point hoverPos)
        {
            Rectangle tb = layout.ToolboxRect;
            using (SolidBrush sh = new SolidBrush(PureBlack))
            {
                g.FillRectangle(sh, tb.X + 4, tb.Y + 4, tb.Width, tb.Height);
            }
            using (SolidBrush fill = new SolidBrush(BoneWhite))
            {
                g.FillRectangle(fill, tb);
            }

            int headerH = layout.ToolboxSlotTop - tb.Y;
            int slotTop = layout.ToolboxSlotTop;
            int slotH = layout.ToolboxRowHeight;

            using (Font headerFont = UiFont.Create("Consolas", 9.5f, FontStyle.Bold))
            using (Font subFont = UiFont.Create("Consolas", 7.8f, FontStyle.Bold))
            using (Font nameFont = UiFont.Create("Consolas", slotH >= 44 ? 9f : 8f, FontStyle.Bold))
            using (Pen blackPen = new Pen(PureBlack, 2f))
            using (Pen rulePen = new Pen(PureBlack, 1f))
            using (SolidBrush blackBrush = new SolidBrush(PureBlack))
            {
                Rectangle headerCell = new Rectangle(tb.X, tb.Y, layout.BtnSnapMode.X - tb.X, headerH);
                DrawCenteredText(g, "ERD TOOLS", headerFont, PureBlack, headerCell);

                string snapShort = "SNAP:20";
                if (engine.Snap == SnapMode.GridOnly) snapShort = "GRID:20";
                else if (engine.Snap == SnapMode.Free) snapShort = "FREE";
                DrawBrutalistCellButton(g, layout.BtnSnapMode, snapShort, subFont, engine.Snap != SnapMode.Free, AcidLime, hoverPos, true);

                g.DrawLine(rulePen, tb.X, slotTop, tb.Right, slotTop);
                g.DrawLine(rulePen, layout.BtnSnapMode.X, tb.Y, layout.BtnSnapMode.X, slotTop);

                for (int i = 0; i < items.Count; i++)
                {
                    ToolboxItem item = items[i];
                    Rectangle cell = new Rectangle(tb.X, slotTop + i * slotH, tb.Width, slotH);
                    item.HitBounds = cell;

                    int rem = engine.GetRemainingBudget(item.Kind);
                    bool available = rem < 0 || rem > 0;
                    bool hovered = available && cell.Contains(hoverPos);
                    bool activeDrag = drag != null && drag.IsDragging && drag.FromToolbox && drag.Kind == item.Kind;

                    float glow = Motion.Ease("tool" + i, hovered || activeDrag ? 1f : 0f);
                    if (glow > 0.01f)
                    {
                        using (SolidBrush hb = new SolidBrush(Color.FromArgb((int)(255 * glow), BoneHover)))
                        {
                            g.FillRectangle(hb, cell);
                        }
                        using (SolidBrush accentBar = new SolidBrush(item.AccentColor))
                        {
                            g.FillRectangle(accentBar, cell.X, cell.Y, 6f * glow, cell.Height);
                        }
                    }
                    if (!available)
                    {
                        using (SolidBrush db = new SolidBrush(MutedPanel))
                        {
                            g.FillRectangle(db, cell);
                        }
                    }

                    int iconH = Math.Max(16, slotH - 8);
                    Rectangle iconRect;
                    if (item.Kind == ShapeKind.Diamond || item.Kind == ShapeKind.IdentifyingRelationship)
                    {
                        int sz = Math.Min(24, slotH - 8);
                        iconRect = new Rectangle(cell.X + 14, cell.Y + (slotH - sz) / 2, sz, sz);
                    }
                    else
                    {
                        int w = Math.Min(32, (int)(iconH * 1.85f));
                        iconRect = new Rectangle(cell.X + 10, cell.Y + (slotH - iconH) / 2, w, iconH);
                    }

                    Color shapeColor = available ? item.AccentColor : Color.FromArgb(170, 170, 170);
                    Color strokeColor = available ? PureBlack : Color.FromArgb(110, 110, 110);
                    DrawErdShape(g, item.Kind, iconRect, shapeColor, strokeColor, 2f, available, 2, true);

                    int textX = cell.X + 48;
                    int labelY = cell.Y + Math.Max(2, (slotH - nameFont.Height) / 2);
                    string compactQty = rem < 0 ? "INF" : (available ? rem.ToString() : "USED");
                    using (SolidBrush itemTextBrush = new SolidBrush(
                        available ? PureBlack : Color.FromArgb(110, 110, 110)))
                    {
                        g.DrawString(item.Name, nameFont, itemTextBrush, textX, labelY);
                        g.DrawString(compactQty, subFont, itemTextBrush, cell.Right - 32, labelY + 1);
                    }

                    if (i < items.Count - 1)
                    {
                        g.DrawLine(rulePen, cell.X, cell.Bottom, cell.Right, cell.Bottom);
                    }
                }

                if (drag != null && drag.IsDragging && !drag.FromToolbox && drag.OverToolboxDelete)
                {
                    Rectangle delBox = new Rectangle(tb.X, slotTop, tb.Width, slotH * items.Count);
                    using (SolidBrush df = new SolidBrush(CoralAccent))
                    {
                        g.FillRectangle(df, delBox);
                    }
                    DrawCenteredText(g, "DROP TO REMOVE", headerFont, PureBlack, delBox);
                }

                // Bottom Action Row
                int actionY = layout.BtnRotate.Y;
                int actionBottom = layout.BtnRotate.Bottom;
                g.DrawLine(rulePen, tb.X, actionY, tb.Right, actionY);

                ConnectionEdge selLink = engine.SelectedLinkId.HasValue ? engine.FindLink(engine.SelectedLinkId.Value) : null;
                PlacedShape selShape = engine.SelectedShapeId.HasValue ? engine.FindShape(engine.SelectedShapeId.Value) : null;

                if (selLink != null)
                {
                    string ca = string.IsNullOrEmpty(selLink.FromCardinality) ? "A:-" : "A:" + selLink.FromCardinality;
                    string cb = string.IsNullOrEmpty(selLink.ToCardinality) ? "B:-" : "B:" + selLink.ToCardinality;
                    string pt = selLink.IsTotalParticipation ? "==" : "--";
                    DrawBrutalistCellButton(g, layout.BtnLinkCardA, ca, subFont, !string.IsNullOrEmpty(selLink.FromCardinality), AcidLime, hoverPos, true);
                    DrawBrutalistCellButton(g, layout.BtnLinkCardB, cb, subFont, !string.IsNullOrEmpty(selLink.ToCardinality), AcidLime, hoverPos, true);
                    DrawBrutalistCellButton(g, layout.BtnLinkPart, pt, subFont, selLink.IsTotalParticipation, Color.FromArgb(20, 212, 212), hoverPos, true);
                    DrawBrutalistCellButton(g, layout.BtnLinkDel, "DEL", subFont, false, CoralAccent, hoverPos, selLink.IsManual);
                    g.DrawLine(rulePen, layout.BtnLinkCardB.X, actionY, layout.BtnLinkCardB.X, actionBottom);
                    g.DrawLine(rulePen, layout.BtnLinkPart.X, actionY, layout.BtnLinkPart.X, actionBottom);
                    g.DrawLine(rulePen, layout.BtnLinkDel.X, actionY, layout.BtnLinkDel.X, actionBottom);
                }
                else
                {
                    DrawBrutalistCellButton(g, layout.BtnRotate, "ROT[R]", subFont, false, AcidLime, hoverPos, selShape != null);
                    DrawBrutalistCellButton(g, layout.BtnLinkMode, "LINK[L]", subFont, linkModeActive, AcidLime, hoverPos, true);
                    DrawBrutalistCellButton(g, layout.BtnDelete, "DEL", subFont, false, CoralAccent, hoverPos, selShape != null);
                    g.DrawLine(rulePen, layout.BtnLinkMode.X, actionY, layout.BtnLinkMode.X, actionBottom);
                    g.DrawLine(rulePen, layout.BtnDelete.X, actionY, layout.BtnDelete.X, actionBottom);
                }

                g.DrawLine(rulePen, tb.X, actionBottom, tb.Right, actionBottom);

                g.DrawRectangle(blackPen, tb);
            }
        }

        // Draws categorized naming words and dims entries already assigned to a symbol.
        private static void DrawNameBank(
            Graphics g,
            UiLayout layout,
            BlueprintEngine engine,
            string draggingWord,
            Point hoverPos)
        {
            Rectangle bank = layout.NameBankRect;
            using (SolidBrush shadow = new SolidBrush(PureBlack))
            using (SolidBrush fill = new SolidBrush(BoneWhite))
            using (Pen border = new Pen(PureBlack, 2f))
            using (Pen rule = new Pen(PureBlack, 1f))
            using (Font headerFont = UiFont.Create("Consolas", 7.5f, FontStyle.Bold))
            using (Font wordFont = UiFont.Create("Consolas", 6.3f, FontStyle.Bold))
            {
                g.FillRectangle(shadow, bank.X + 3, bank.Y + 3, bank.Width, bank.Height);
                g.FillRectangle(fill, bank);
                g.DrawRectangle(border, bank);
                DrawCenteredText(g, "NAME BANK", headerFont, PureBlack,
                    new Rectangle(bank.X + 4, bank.Y + 2, bank.Width - 8, 20));
                g.DrawLine(rule, bank.X, bank.Y + 24, bank.Right, bank.Y + 24);

                int rows = Math.Max(1, (engine.CurrentLevel.NameWords.Count + 1) / 2);
                int cellHeight = Math.Max(1, (bank.Height - 27) / rows);
                int cellWidth = Math.Max(1, (bank.Width - 8) / 2);
                for (int i = 0; i < engine.CurrentLevel.NameWords.Count; i++)
                {
                    NameWord word = engine.CurrentLevel.NameWords[i];
                    int column = i % 2;
                    int row = i / 2;
                    Rectangle cell = new Rectangle(
                        bank.X + 4 + column * cellWidth,
                        bank.Y + 27 + row * cellHeight,
                        cellWidth - 2,
                        Math.Max(1, cellHeight - 2));
                    bool available = engine.IsNameWordAvailable(word.Text);
                    bool hovered = available && cell.Contains(hoverPos);
                    bool isDragging = string.Equals(draggingWord, word.Text, StringComparison.OrdinalIgnoreCase);
                    word.HitBounds = available ? cell : Rectangle.Empty;

                    Color accent = GetShapeColor(word.Kind);
                    using (SolidBrush cellFill = new SolidBrush(
                        !available ? MutedPanel : Motion.Blend(Color.White, AcidLime,
                            Motion.Ease("word" + i, hovered || isDragging ? 1f : 0f))))
                    using (SolidBrush tag = new SolidBrush(available ? accent : Color.Gray))
                    using (Pen cellBorder = new Pen(PureBlack, 1f))
                    {
                        g.FillRectangle(cellFill, cell);
                        g.FillRectangle(tag, cell.X, cell.Y, 3, cell.Height);
                        g.DrawRectangle(cellBorder, cell);
                    }

                    string label = WordKindTag(word.Kind) + ":" + word.Text;
                    using (StringFormat format = new StringFormat())
                    {
                        format.Alignment = StringAlignment.Center;
                        format.LineAlignment = StringAlignment.Center;
                        format.Trimming = StringTrimming.EllipsisCharacter;
                        g.DrawString(label, wordFont, available ? Brushes.Black : Brushes.DimGray,
                            new Rectangle(cell.X + 2, cell.Y, cell.Width - 3, cell.Height), format);
                    }
                }
            }
        }

        // Draws the mission and a live checklist in the top-right corner.
        private static void DrawInstructions(Graphics g, UiLayout layout, BlueprintEngine engine)
        {
            Rectangle area = layout.InstructionRect;
            bool challenge = engine.Mode == GameMode.Challenge;
            List<NameWord> words = engine.CurrentLevel.NameWords;
            List<RequiredConnection> links = engine.CurrentLevel.RequiredConnections;
            int nameRows = (words.Count + 1) / 2;
            bool ignored;
            List<RequiredConnection> totals = links.FindAll(l => engine.NeedsTotalParticipation(l, out ignored));
            int rows = Math.Max(1, nameRows + links.Count + totals.Count);
            int rowH = ClampInt((area.Height - 130) / rows, 11, 17);
            int height = challenge ? Math.Min(area.Height, 130 + rows * rowH) : 100;
            Rectangle panel = new Rectangle(area.X, area.Y, area.Width, height);

            using (SolidBrush shadow = new SolidBrush(PureBlack))
            using (SolidBrush fill = new SolidBrush(BoneWhite))
            using (Pen border = new Pen(PureBlack, 2f))
            using (Font head = UiFont.Create("Consolas", 8f, FontStyle.Bold))
            using (Font body = UiFont.Create("Consolas", 7f, FontStyle.Regular))
            using (Font item = UiFont.Create("Consolas", 6.5f, FontStyle.Bold))
            {
                g.FillRectangle(shadow, panel.X + 3, panel.Y + 3, panel.Width, panel.Height);
                g.FillRectangle(fill, panel);
                g.DrawRectangle(border, panel);

                int x = panel.X + 10, w = panel.Width - 20, y = panel.Y + 9;
                g.DrawString(challenge ? "MISSION" : "SANDBOX", head, shadow, x, y);
                y += 15;
                DrawWrappedText(g, challenge ? engine.CurrentLevel.Scenario
                    : "Build any ER diagram. Shift-drag or press L to link symbols.",
                    body, shadow, new Rectangle(x, y, w, 58));
                if (!challenge) return;
                y += 64;

                g.DrawString("NAME THE SHAPES", head, shadow, x, y);
                y += 16;
                for (int i = 0; i < words.Count; i++)
                {
                    int cx = x + (i % 2) * (w / 2), cy = y + (i / 2) * rowH;
                    DrawCheck(g, cx, cy, !engine.IsNameWordAvailable(words[i].Text));
                    g.DrawString(words[i].Text, item, shadow, new Rectangle(cx + 12, cy - 1, w / 2 - 12, rowH));
                }
                y += nameRows * rowH + 6;

                g.DrawString("LINK + CARDINALITY", head, shadow, x, y);
                y += 16;
                for (int i = 0; i < links.Count; i++)
                {
                    RequiredConnection link = links[i];
                    bool linked, cardinality;
                    engine.GetConnectionStatus(link, out linked, out cardinality);
                    bool needs = !string.IsNullOrEmpty(link.ExpectedFirstCardinality) ||
                                 !string.IsNullOrEmpty(link.ExpectedSecondCardinality);
                    int cy = y + i * rowH;
                    DrawCheck(g, x, cy, linked);
                    if (needs) DrawCheck(g, x + 12, cy, cardinality);
                    string text = needs
                        ? link.FirstWord + " " + link.ExpectedFirstCardinality + ":" +
                          link.ExpectedSecondCardinality + " " + link.SecondWord
                        : link.FirstWord + " - " + link.SecondWord;
                    g.DrawString(text, item, shadow, new Rectangle(x + 25, cy - 1, w - 25, rowH));
                }
                for (int i = 0; i < totals.Count; i++)
                {
                    bool done;
                    engine.NeedsTotalParticipation(totals[i], out done);
                    int cy = y + (links.Count + i) * rowH;
                    DrawCheck(g, x, cy, done);
                    g.DrawString("TOTAL (T): " + totals[i].FirstWord + " - " + totals[i].SecondWord,
                        item, shadow, new Rectangle(x + 25, cy - 1, w - 25, rowH));
                }
            }
        }

        // Draws one checklist box, filled lime with a tick when done.
        private static void DrawCheck(Graphics g, int x, int y, bool done)
        {
            using (SolidBrush fill = new SolidBrush(done ? AcidLime : Color.White))
            using (Pen line = new Pen(PureBlack, 1f))
            {
                // A newly ticked box pops and then settles.
                float t = Motion.Ease("check" + x + "," + y, done ? 1f : 0f);
                int grow = (int)Math.Round(Math.Sin(t * Math.PI) * 3);
                g.FillRectangle(fill, x - grow, y - grow, 9 + grow * 2, 9 + grow * 2);
                g.DrawRectangle(line, x - grow, y - grow, 9 + grow * 2, 9 + grow * 2);
                if (done)
                {
                    g.DrawLines(line, new Point[] { new Point(x + 2, y + 4), new Point(x + 4, y + 7), new Point(x + 7, y + 2) });
                }
            }
        }

        // Draws wrapped text within the supplied instruction-panel bounds.
        private static void DrawWrappedText(Graphics g, string text, Font font, Brush brush, Rectangle bounds)
        {
            using (StringFormat format = new StringFormat())
            {
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.LineAlignment = StringAlignment.Near;
                g.DrawString(text, font, brush, bounds, format);
            }
        }

        // Returns a compact category prefix for word-bank entries.
        private static string WordKindTag(ShapeKind kind)
        {
            switch (kind)
            {
                case ShapeKind.Rectangle: return "ENT";
                case ShapeKind.WeakEntity: return "WEAK";
                case ShapeKind.Diamond: return "VERB";
                case ShapeKind.IdentifyingRelationship: return "ID";
                case ShapeKind.Oval: return "ATTR";
                case ShapeKind.DerivedAttribute: return "DER";
                case ShapeKind.MultiValuedAttribute: return "MULT";
                default: return "?";
            }
        }

        // Draws the currently dragged word-bank label beside the pointer.
        private static void DrawFloatingNameWord(Graphics g, string word, Point cursor)
        {
            using (Font font = UiFont.Create("Consolas", 8f, FontStyle.Bold))
            using (SolidBrush fill = new SolidBrush(AcidLime))
            using (Pen border = new Pen(PureBlack, 2f))
            {
                SizeF measured = g.MeasureString(word, font);
                Rectangle rect = new Rectangle(cursor.X + 12, cursor.Y + 12,
                    (int)Math.Ceiling(measured.Width) + 14, 24);
                g.FillRectangle(fill, rect);
                g.DrawRectangle(border, rect);
                DrawCenteredText(g, word, font, PureBlack, rect);
            }
        }

        // Draws a placed symbol, its label, drop animation, and selection marks.
        private static void DrawPlacedShape(Graphics g, Point origin, PlacedShape s, bool isSelected)
        {
            Rectangle r = new Rectangle(origin.X + s.X, origin.Y + s.Y, s.Width, s.Height);

            if (s.DropAnimProgress < 1.0f)
            {
                int exp = (int)(s.DropAnimProgress * 12f);
                int alpha = Math.Max(0, (int)((1.0f - s.DropAnimProgress) * 200));
                Rectangle rip = new Rectangle(r.X - exp, r.Y - exp, r.Width + exp * 2, r.Height + exp * 2);
                using (Pen rp = new Pen(Color.FromArgb(alpha, PureWhite), 2f))
                {
                    DrawShapeOutline(g, s.Kind, rip, rp);
                }
            }

            Color fillColor = GetShapeColor(s.Kind);
            DrawErdShape(g, s.Kind, r, fillColor, PureBlack, 2f, true, 3, false);

            if (!string.IsNullOrWhiteSpace(s.Label))
            {
                Rectangle labelRect = new Rectangle(r.X + 4, r.Y + 2, Math.Max(1, r.Width - 8), Math.Max(1, r.Height - 4));
                using (Font labelFont = UiFont.Create("Consolas", 7f, FontStyle.Bold))
                using (StringFormat labelFormat = new StringFormat())
                {
                    labelFormat.Alignment = StringAlignment.Center;
                    labelFormat.LineAlignment = StringAlignment.Center;
                    labelFormat.FormatFlags = StringFormatFlags.NoWrap;
                    labelFormat.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(s.Label, labelFont, Brushes.Black, labelRect, labelFormat);
                }
            }

            if (isSelected)
            {
                using (Pen selPen = new Pen(PureWhite, 2.5f))
                {
                    int pad = 5;
                    int arm = 8;
                    int x1 = r.Left - pad, y1 = r.Top - pad, x2 = r.Right + pad, y2 = r.Bottom + pad;
                    g.DrawLine(selPen, x1, y1, x1 + arm, y1);
                    g.DrawLine(selPen, x1, y1, x1, y1 + arm);
                    g.DrawLine(selPen, x2, y1, x2 - arm, y1);
                    g.DrawLine(selPen, x2, y1, x2, y1 + arm);
                    g.DrawLine(selPen, x1, y2, x1 + arm, y2);
                    g.DrawLine(selPen, x1, y2, x1, y2 - arm);
                    g.DrawLine(selPen, x2, y2, x2 - arm, y2);
                    g.DrawLine(selPen, x2, y2, x2, y2 - arm);
                }
            }
        }

        // Draws the dotted placeholder at a symbol's original position while it is moved.
        private static void DrawMovingOriginGhost(Graphics g, Point origin, PlacedShape s)
        {
            Rectangle r = new Rectangle(origin.X + s.X, origin.Y + s.Y, s.Width, s.Height);
            using (Pen p = new Pen(Color.FromArgb(120, 255, 255, 255), 1.5f))
            {
                p.DashStyle = DashStyle.Dot;
                DrawShapeOutline(g, s.Kind, r, p);
            }
        }

        // Draws each ERD connection with its participation style and selection highlight.
        private static void DrawConnections(
            Graphics g,
            Point origin,
            BlueprintEngine engine,
            Point hoverScreenPos,
            float flowPhase)
        {
            for (int i = 0; i < engine.Connections.Count; i++)
            {
                ConnectionEdge e = engine.Connections[i];
                Point a = new Point(origin.X + e.A.X, origin.Y + e.A.Y);
                Point b = new Point(origin.X + e.B.X, origin.Y + e.B.Y);
                bool selected = engine.SelectedLinkId.HasValue && engine.SelectedLinkId.Value == e.Id;

                float dx = b.X - a.X;
                float dy = b.Y - a.Y;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                Color wireColor = selected ? AcidLime : PureWhite;

                if (len >= 6f)
                {
                    float nx = -dy / len;
                    float ny = dx / len;

                    if (e.IsTotalParticipation)
                    {
                        float off = 2.8f;
                        PointF a1 = new PointF(a.X + nx * off, a.Y + ny * off);
                        PointF b1 = new PointF(b.X + nx * off, b.Y + ny * off);
                        PointF a2 = new PointF(a.X - nx * off, a.Y - ny * off);
                        PointF b2 = new PointF(b.X - nx * off, b.Y - ny * off);

                        using (Pen casing = new Pen(PureBlack, 4f))
                        using (Pen wire = new Pen(wireColor, 2f))
                        {
                            g.DrawLine(casing, a1, b1);
                            g.DrawLine(casing, a2, b2);
                            g.DrawLine(wire, a1, b1);
                            g.DrawLine(wire, a2, b2);
                        }
                    }
                    else
                    {
                        using (Pen casing = new Pen(PureBlack, 4.5f))
                        using (Pen wire = new Pen(wireColor, 2.2f))
                        {
                            g.DrawLine(casing, a, b);
                            g.DrawLine(wire, a, b);
                        }
                    }

                    // Endpoint terminal dots
                    using (SolidBrush dotB = new SolidBrush(wireColor))
                    using (Pen dotP = new Pen(PureBlack, 1.5f))
                    {
                        g.FillEllipse(dotB, a.X - 3.5f, a.Y - 3.5f, 7f, 7f);
                        g.DrawEllipse(dotP, a.X - 3.5f, a.Y - 3.5f, 7f, 7f);
                        g.FillEllipse(dotB, b.X - 3.5f, b.Y - 3.5f, 7f, 7f);
                        g.DrawEllipse(dotP, b.X - 3.5f, b.Y - 3.5f, 7f, 7f);
                    }

                    if (len >= 36f)
                    {
                        float progress = 0.32f + flowPhase * 0.36f;
                        DrawFlowMarker(g, a, dx / len, dy / len, progress);
                    }
                }
                else
                {
                    // Adjacent contact junction rivet (double bar if Total Participation)
                    int mx = (a.X + b.X) / 2;
                    int my = (a.Y + b.Y) / 2;
                    Rectangle rivet = new Rectangle(mx - 5, my - 5, 10, 10);
                    using (SolidBrush rb = new SolidBrush(wireColor))
                    using (Pen rp = new Pen(PureBlack, 2f))
                    {
                        g.FillRectangle(rb, rivet);
                        g.DrawRectangle(rp, rivet);
                    }
                    if (e.IsTotalParticipation)
                    {
                        using (Pen dbl = new Pen(wireColor, 2f))
                        {
                            g.DrawRectangle(dbl, mx - 7, my - 7, 14, 14);
                        }
                    }
                }
            }
        }

        // Draws a moving arrowhead along a connection from its From endpoint to its To endpoint.
        private static void DrawFlowMarker(Graphics g, Point start, float dx, float dy, float progress)
        {
            float x = start.X + dx * progress;
            float y = start.Y + dy * progress;
            float nx = -dy;
            float ny = dx;

            PointF[] outline =
            {
                new PointF(x + dx * 5f, y + dy * 5f),
                new PointF(x - dx * 4f + nx * 4.5f, y - dy * 4f + ny * 4.5f),
                new PointF(x - dx * 4f - nx * 4.5f, y - dy * 4f - ny * 4.5f)
            };
            PointF[] arrow =
            {
                new PointF(x + dx * 3.5f, y + dy * 3.5f),
                new PointF(x - dx * 3f + nx * 3f, y - dy * 3f + ny * 3f),
                new PointF(x - dx * 3f - nx * 3f, y - dy * 3f - ny * 3f)
            };

            using (SolidBrush outlineBrush = new SolidBrush(PureBlack))
            using (SolidBrush arrowBrush = new SolidBrush(AcidLime))
            {
                g.FillPolygon(outlineBrush, outline);
                g.FillPolygon(arrowBrush, arrow);
            }
        }

        // Draws cardinality markers near the endpoints of connections that have values.
        private static void DrawConnectionCardinalityBadges(Graphics g, Point origin, BlueprintEngine engine)
        {
            using (Font cardFont = UiFont.Create("Consolas", 7.5f, FontStyle.Bold))
            {
                for (int i = 0; i < engine.Connections.Count; i++)
                {
                    ConnectionEdge e = engine.Connections[i];
                    bool hasA = !string.IsNullOrEmpty(e.FromCardinality);
                    bool hasB = !string.IsNullOrEmpty(e.ToCardinality);
                    if (!hasA && !hasB) continue;

                    PlacedShape fa = engine.FindShape(e.FromShapeId);
                    PlacedShape fb = engine.FindShape(e.ToShapeId);

                    Point a = new Point(origin.X + e.A.X, origin.Y + e.A.Y);
                    Point b = new Point(origin.X + e.B.X, origin.Y + e.B.Y);
                    float dist = (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));

                    PointF posA;
                    PointF posB;
                    if (dist >= 28f)
                    {
                        posA = new PointF(a.X + (b.X - a.X) * 0.22f, a.Y + (b.Y - a.Y) * 0.22f);
                        posB = new PointF(a.X + (b.X - a.X) * 0.78f, a.Y + (b.Y - a.Y) * 0.78f);
                    }
                    else if (fa != null && fb != null)
                    {
                        // Offset slightly into each shape's border edge so touching shapes clearly show 1 : M
                        Point ca = new Point(origin.X + fa.Center.X, origin.Y + fa.Center.Y);
                        Point cb = new Point(origin.X + fb.Center.X, origin.Y + fb.Center.Y);
                        float cdx = cb.X - ca.X;
                        float cdy = cb.Y - ca.Y;
                        float clen = Math.Max(1f, (float)Math.Sqrt(cdx * cdx + cdy * cdy));
                        float mx = (a.X + b.X) * 0.5f;
                        float my = (a.Y + b.Y) * 0.5f;
                        posA = new PointF(mx - (cdx / clen) * 14f, my - (cdy / clen) * 14f);
                        posB = new PointF(mx + (cdx / clen) * 14f, my + (cdy / clen) * 14f);
                    }
                    else
                    {
                        posA = new PointF(a.X - 10, a.Y - 10);
                        posB = new PointF(b.X + 10, b.Y + 10);
                    }

                    bool selected = engine.SelectedLinkId.HasValue && engine.SelectedLinkId.Value == e.Id;
                    Color badgeBg = selected ? AcidLime : BoneWhite;

                    if (hasA) DrawCardinalityChip(g, posA, e.FromCardinality, cardFont, badgeBg);
                    if (hasB) DrawCardinalityChip(g, posB, e.ToCardinality, cardFont, badgeBg);
                }
            }
        }

        // Draws a small bordered badge centered on a cardinality marker.
        private static void DrawCardinalityChip(Graphics g, PointF center, string label, Font font, Color bg)
        {
            Rectangle r = new Rectangle((int)(center.X - 8), (int)(center.Y - 8), 16, 16);
            using (SolidBrush sh = new SolidBrush(PureBlack))
            using (SolidBrush b = new SolidBrush(bg))
            using (Pen p = new Pen(PureBlack, 1.5f))
            {
                g.FillRectangle(sh, r.X + 2, r.Y + 2, r.Width, r.Height);
                g.FillRectangle(b, r);
                g.DrawRectangle(p, r);
            }
            DrawCenteredText(g, label, font, PureBlack, r);
        }

        // Draws the dashed wire from a link's starting symbol to the current pointer or target.
        private static void DrawLinkDragPreview(Graphics g, Point origin, BlueprintEngine engine, LinkDragState linkDrag)
        {
            Point start = new Point(origin.X + linkDrag.StartWorldPos.X, origin.Y + linkDrag.StartWorldPos.Y);
            Point end = new Point(origin.X + linkDrag.CursorWorldPos.X, origin.Y + linkDrag.CursorWorldPos.Y);

            if (linkDrag.HoverTargetShapeId.HasValue)
            {
                PlacedShape from = engine.FindShape(linkDrag.FromShapeId);
                PlacedShape to = engine.FindShape(linkDrag.HoverTargetShapeId.Value);
                if (from != null && to != null)
                {
                    Point pa, pb;
                    BlueprintEngine.ComputeEdgeAnchors(from, to, out pa, out pb);
                    start = new Point(origin.X + pa.X, origin.Y + pa.Y);
                    end = new Point(origin.X + pb.X, origin.Y + pb.Y);
                }
            }

            using (Pen casing = new Pen(PureBlack, 4.5f))
            using (Pen wire = new Pen(AcidLime, 2f))
            {
                wire.DashStyle = DashStyle.Dash;
                g.DrawLine(casing, start, end);
                g.DrawLine(wire, start, end);
            }
        }

        // Draws a translucent dragged-symbol preview and any active alignment guides.
        private static void DrawDragGhostAndSnap(Graphics g, UiLayout layout, Point origin, DragVisualState drag)
        {
            SnapResult snap = drag.Snap;
            Rectangle r = new Rectangle(origin.X + snap.X, origin.Y + snap.Y, drag.Width, drag.Height);

            using (Pen guidePen = new Pen(AcidLime, 1f))
            using (Font guideFont = UiFont.Create("Consolas", 7f, FontStyle.Bold))
            using (SolidBrush guideBrush = new SolidBrush(AcidLime))
            {
                guidePen.DashStyle = DashStyle.Dash;
                for (int i = 0; i < snap.Guides.Count; i++)
                {
                    SnapGuide guide = snap.Guides[i];
                    if (guide.IsVertical)
                    {
                        int gx = origin.X + guide.Position;
                        int y1 = Math.Max(0, origin.Y + guide.Start);
                        int y2 = Math.Min(layout.CanvasRect.Bottom, origin.Y + guide.End);
                        g.DrawLine(guidePen, gx, y1, gx, y2);
                        g.DrawString(guide.Label, guideFont, guideBrush, gx + 3, y1 + 2);
                    }
                    else
                    {
                        int gy = origin.Y + guide.Position;
                        int x1 = Math.Max(0, origin.X + guide.Start);
                        int x2 = Math.Min(layout.CanvasRect.Right, origin.X + guide.End);
                        g.DrawLine(guidePen, x1, gy, x2, gy);
                        g.DrawString(guide.Label, guideFont, guideBrush, x1 + 2, gy + 2);
                    }
                }
            }

            Color shapeColor = GetShapeColor(drag.Kind);
            Color outlineColor = !snap.IsValid ? HazardRed : PureWhite;
            int fillAlpha = snap.IsValid ? 160 : 75;

            using (SolidBrush fill = new SolidBrush(Color.FromArgb(fillAlpha, snap.IsValid ? shapeColor : HazardRed)))
            using (Pen outline = new Pen(outlineColor, 2f))
            {
                outline.DashStyle = snap.IsValid ? DashStyle.Solid : DashStyle.Dash;
                FillShape(g, drag.Kind, r, fill);
                DrawShapeOutline(g, drag.Kind, r, outline);
            }

            using (Pen cross = new Pen(outlineColor, 1.5f))
            {
                g.DrawLine(cross, r.X - 6, r.Y, r.X + 6, r.Y);
                g.DrawLine(cross, r.X, r.Y - 6, r.X, r.Y + 6);
            }

        }

        // Draws the completion panel with rating, takeaway, replay, and next-level actions.
        private static void DrawLevelCompleteBanner(Graphics g, UiLayout layout, BlueprintEngine engine, Point hoverPos)
        {
            Rectangle b = layout.BannerRect;
            using (SolidBrush sh = new SolidBrush(PureBlack))
            {
                g.FillRectangle(sh, b.X + 5, b.Y + 5, b.Width, b.Height);
            }
            using (SolidBrush fill = new SolidBrush(BoneWhite))
            using (Pen blackPen = new Pen(PureBlack, 2f))
            using (Pen rulePen = new Pen(PureBlack, 1f))
            using (Font titleFont = UiFont.Create("Consolas", 10.5f, FontStyle.Bold))
            using (Font subFont = UiFont.Create("Consolas", 8.5f, FontStyle.Bold))
            using (SolidBrush blackBrush = new SolidBrush(PureBlack))
            {
                g.FillRectangle(fill, b);

                string stars = new string('*', engine.StarsEarned);
                string title = string.Format("DIAGRAM BUILT // {0}   [{1}]", engine.CurrentLevel.Code, stars);
                g.DrawString(title, titleFont, blackBrush, b.X + 16, b.Y + 14);

                string stats = string.Format("MOVES: {0:D2}/{1:D2}   RATING: {2}/3",
                    engine.MoveCount, engine.CurrentLevel.ParMoves, engine.StarsEarned);
                g.DrawString(stats, subFont, blackBrush, b.X + 16, b.Y + 42);

                Rectangle takeawayRect = new Rectangle(b.X + 16, b.Y + 59, b.Width - 32, 14);
                using (Font takeawayFont = UiFont.Create("Consolas", 7.5f, FontStyle.Bold))
                using (StringFormat takeawayFormat = new StringFormat())
                {
                    takeawayFormat.FormatFlags = StringFormatFlags.NoWrap;
                    takeawayFormat.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString("TAKEAWAY // " + engine.CurrentLevel.Milestone,
                        takeawayFont, blackBrush, takeawayRect, takeawayFormat);
                }

                DrawBrutalistCellButton(g, layout.BtnBannerReplay, "REPLAY", subFont, false, BoneHover, hoverPos, true);
                bool hasNext = engine.CurrentLevelIndex < LevelData.GetAllLevels().Count - 1;
                DrawBrutalistCellButton(g, layout.BtnBannerNext, hasNext ? "NEXT >" : "AGAIN", subFont, true, AcidLime, hoverPos, true);

                g.DrawLine(rulePen, b.X, layout.BtnBannerReplay.Y, b.Right, layout.BtnBannerReplay.Y);
                g.DrawLine(rulePen, layout.BtnBannerNext.X, layout.BtnBannerReplay.Y, layout.BtnBannerNext.X, b.Bottom);
                g.DrawRectangle(blackPen, b);
            }
        }

        // Draws a toolbox symbol following the pointer before it reaches the canvas.
        private static void DrawFloatingDragPreview(Graphics g, DragVisualState drag)
        {
            Rectangle r = new Rectangle(
                drag.CursorScreenPos.X - drag.Width / 2,
                drag.CursorScreenPos.Y - drag.Height / 2,
                drag.Width,
                drag.Height);

            DrawErdShape(g, drag.Kind, r, GetShapeColor(drag.Kind), PureBlack, 2f, true, 3, false);
        }

        // Renders an ERD symbol with its fill, outline, optional shadow, and double border.
        private static void DrawErdShape(
            Graphics g,
            ShapeKind kind,
            Rectangle r,
            Color fillColor,
            Color borderColor,
            float borderWidth,
            bool drawShadow,
            int shadowOffset,
            bool compactIcon)
        {
            if (drawShadow)
            {
                Rectangle sr = new Rectangle(r.X + shadowOffset, r.Y + shadowOffset, r.Width, r.Height);
                using (SolidBrush sb = new SolidBrush(PureBlack))
                {
                    FillShape(g, kind, sr, sb);
                }
            }

            using (SolidBrush fill = new SolidBrush(fillColor))
            using (Pen border = new Pen(borderColor, borderWidth))
            {
                FillShape(g, kind, r, fill);

                if (kind == ShapeKind.DerivedAttribute)
                {
                    border.DashPattern = compactIcon ? new float[] { 3f, 2.5f } : new float[] { 5f, 3.5f };
                    DrawShapeOutline(g, kind, r, border);
                }
                else
                {
                    DrawShapeOutline(g, kind, r, border);
                }

                if (kind == ShapeKind.WeakEntity ||
                    kind == ShapeKind.IdentifyingRelationship ||
                    kind == ShapeKind.MultiValuedAttribute)
                {
                    int inset = (kind == ShapeKind.IdentifyingRelationship)
                        ? (compactIcon ? 5 : 7)
                        : (compactIcon ? 4 : 5);
                    if (r.Width > inset * 2 + 4 && r.Height > inset * 2 + 4)
                    {
                        Rectangle inner = new Rectangle(r.X + inset, r.Y + inset, r.Width - inset * 2, r.Height - inset * 2);
                        using (Pen innerPen = new Pen(borderColor, compactIcon ? 1.5f : 1.75f))
                        {
                            DrawShapeOutline(g, kind, inner, innerPen);
                        }
                    }
                }
            }
        }

        // Draws a button using its enabled, active, and hover appearance.
        private static void DrawBrutalistCellButton(
            Graphics g,
            Rectangle rect,
            string text,
            Font font,
            bool activeAccent,
            Color accentColor,
            Point hoverPos,
            bool enabled)
        {
            bool hovered = enabled && rect.Contains(hoverPos);
            Color bg;
            Color fg;

            if (!enabled)
            {
                bg = MutedPanel;
                fg = Color.FromArgb(135, 135, 135);
            }
            else if (activeAccent)
            {
                bg = hovered ? BoneHover : accentColor;
                fg = PureBlack;
            }
            else
            {
                bg = hovered ? accentColor : BoneWhite;
                fg = PureBlack;
            }

            using (SolidBrush b = new SolidBrush(bg))
            {
                g.FillRectangle(b, rect);
            }
            DrawCenteredText(g, text, font, fg, rect);
        }

        // Fills the geometric interior used by the requested ERD symbol kind.
        private static void FillShape(Graphics g, ShapeKind kind, Rectangle r, Brush brush)
        {
            switch (kind)
            {
                case ShapeKind.Rectangle:
                case ShapeKind.WeakEntity:
                    g.FillRectangle(brush, r);
                    break;
                case ShapeKind.Diamond:
                case ShapeKind.IdentifyingRelationship:
                    g.FillPolygon(brush, GetDiamondPoints(r));
                    break;
                case ShapeKind.Oval:
                case ShapeKind.DerivedAttribute:
                case ShapeKind.MultiValuedAttribute:
                    g.FillEllipse(brush, r);
                    break;
            }
        }

        // Draws the geometric outline used by the requested ERD symbol kind.
        private static void DrawShapeOutline(Graphics g, ShapeKind kind, Rectangle r, Pen pen)
        {
            switch (kind)
            {
                case ShapeKind.Rectangle:
                case ShapeKind.WeakEntity:
                    g.DrawRectangle(pen, r);
                    break;
                case ShapeKind.Diamond:
                case ShapeKind.IdentifyingRelationship:
                    g.DrawPolygon(pen, GetDiamondPoints(r));
                    break;
                case ShapeKind.Oval:
                case ShapeKind.DerivedAttribute:
                case ShapeKind.MultiValuedAttribute:
                    g.DrawEllipse(pen, r);
                    break;
            }
        }

        // Calculates the four vertices of a diamond inside the supplied rectangle.
        private static Point[] GetDiamondPoints(Rectangle r)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            return new Point[]
            {
                new Point(cx, r.Top),
                new Point(r.Right, cy),
                new Point(cx, r.Bottom),
                new Point(r.Left, cy)
            };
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

    // Eases UI values toward their targets, advancing once per repainted frame.
    internal static class Motion
    {
        private static readonly Dictionary<string, float> Values = new Dictionary<string, float>();

        public static float Ease(string key, float target)
        {
            float value;
            if (!Values.TryGetValue(key, out value)) value = target;
            value += (target - value) * 0.22f;
            if (Math.Abs(target - value) < 0.01f) value = target;
            Values[key] = value;
            return value;
        }

        public static Color Blend(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }
    }

    internal static class UiFont
    {
        // Sizes text in pixels (as at 96 DPI) so it scales together with the layout, not the system DPI.
        public static Font Create(string family, float points, FontStyle style)
        {
            return new Font(family, points * 96f / 72f, style, GraphicsUnit.Pixel);
        }
    }
}