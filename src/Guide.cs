using System;
using System.Drawing;

namespace CoddBlock
{
    // Guided introduction for the first three lessons, plus toolbar tooltips on every level.
    internal static class Guide
    {
        // Indexed by ShapeKind, which matches the toolbar order.
        private static readonly string[] Tips =
        {
            "ENTITY: a thing you keep data about, such as a customer. It usually becomes a table.",
            "ATTRIBUTE: one fact about an entity, such as a name. It usually becomes a column.",
            "RELATIONSHIP: how entities interact. In the database it becomes a foreign key or a linking table.",
            "WEAK ENTITY: cannot be identified without an owner, such as a line on an order.",
            "IDENTIFYING RELATIONSHIP: joins a weak entity to the owner that helps identify it.",
            "DERIVED ATTRIBUTE: calculated from other data, such as a total. It is usually not stored.",
            "MULTI-VALUED ATTRIBUTE: holds several values, such as tags. It usually gets its own table."
        };

        // A null entry stands for the tip of the next shape in toolbar order.
        private static readonly string[][] Lessons =
        {
            new[] {
                "A database stores facts about things and how they connect. An ER diagram is its plan. Drag symbols from the left onto this board, then name them from the name bank.",
                null, null, null, null, null, null, null,
                "Now connect them: Shift-drag between two symbols, or press L. Then select the weak entity's link to its identifying relationship and press T for total participation. Finish when every checklist box is ticked." },
            new[] {
                "Build a database in order. First, find the things you must remember: place your ENTITIES and name them.",
                "Next, ask how those things interact. Place RELATIONSHIPS between the entities and link them.",
                "Last, describe them. Add ATTRIBUTES and link each one to what it describes." },
            new[] {
                "Cardinality says how many of one thing can go with another. 1:M means one has many; M:N means many on both sides.",
                "Click a link to choose it, then use its buttons to set each end to 1, M or N. The checklist shows what is needed." }
        };

        private static int _level = -1, _step;
        private static bool _hidden;
        private static Rectangle _next, _back, _toggle;

        public static bool Click(Point p)
        {
            if (_toggle.Contains(p)) { _hidden = !_hidden; return true; }
            if (_next.Contains(p)) { if (++_step >= Lessons[_level].Length) { _step = 0; _hidden = true; } return true; }
            if (_back.Contains(p)) { _step = Math.Max(0, _step - 1); return true; }
            return false;
        }

        public static void Draw(Graphics g, UiLayout layout, BlueprintEngine engine, Point hover)
        {
            _next = _back = _toggle = Rectangle.Empty;
            using (Font font = UiFont.Create("Consolas", 8f, FontStyle.Regular))
            using (Font bold = UiFont.Create("Consolas", 8f, FontStyle.Bold))
            {
                Rectangle tools = layout.ToolboxRect;
                int row = hover.Y >= layout.ToolboxSlotTop ? (hover.Y - layout.ToolboxSlotTop) / layout.ToolboxRowHeight : -1;
                if (hover.X >= tools.Left && hover.X < tools.Right && row >= 0 && row < Tips.Length)
                {
                    Card(g, new Rectangle(tools.Right + 12, layout.ToolboxSlotTop + row * layout.ToolboxRowHeight, 250, 62));
                    g.DrawString(Tips[row], font, Brushes.Black,
                        new Rectangle(tools.Right + 20, layout.ToolboxSlotTop + row * layout.ToolboxRowHeight + 7, 236, 52));
                }

                int level = engine.CurrentLevelIndex;
                if (engine.Mode != GameMode.Challenge || level >= Lessons.Length) return;
                if (level != _level) { _level = level; _step = 0; _hidden = false; }

                Rectangle board = layout.BoardRect;
                if (_hidden)
                {
                    _toggle = new Rectangle(board.Left + 8, board.Bottom - 34, 70, 26);
                    Button(g, _toggle, "GUIDE ?", bold, hover);
                    return;
                }

                int w = Math.Min(480, board.Width - 16);
                Rectangle card = new Rectangle(board.Left + (board.Width - w) / 2, board.Bottom - 132, w, 124);
                Card(g, card);
                string text = Lessons[level][_step];
                if (text == null)
                {
                    int shape = _step - 1;
                    text = Tips[shape] + " Try it: drag one from the highlighted tool.";
                    using (Pen mark = new Pen(Color.FromArgb(221, 242, 96), 4f))
                        g.DrawRectangle(mark, tools.Left, layout.ToolboxSlotTop + shape * layout.ToolboxRowHeight,
                            tools.Width, layout.ToolboxRowHeight);
                }
                g.DrawString("GUIDE " + (_step + 1) + "/" + Lessons[level].Length, bold, Brushes.Black, card.X + 12, card.Y + 10);
                g.DrawString(text, font, Brushes.Black, new Rectangle(card.X + 12, card.Y + 30, w - 24, 56));
                _toggle = new Rectangle(card.Right - 66, card.Y + 6, 58, 22);
                _back = new Rectangle(card.Right - 160, card.Bottom - 32, 70, 24);
                _next = new Rectangle(card.Right - 82, card.Bottom - 32, 74, 24);
                Button(g, _toggle, "HIDE", bold, hover);
                if (_step > 0) Button(g, _back, "BACK", bold, hover); else _back = Rectangle.Empty;
                Button(g, _next, _step == Lessons[level].Length - 1 ? "DONE" : "NEXT", bold, hover);
            }
        }

        private static void Card(Graphics g, Rectangle r)
        {
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(24, 24, 32)))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(242, 239, 233)))
            {
                g.FillRectangle(shadow, r.X + 4, r.Y + 4, r.Width, r.Height);
                g.FillRectangle(fill, r);
                g.DrawRectangle(Pens.Black, r);
            }
        }

        private static void Button(Graphics g, Rectangle r, string text, Font font, Point hover)
        {
            using (SolidBrush fill = new SolidBrush(r.Contains(hover) ? Color.White : Color.FromArgb(221, 242, 96)))
            using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.FillRectangle(fill, r);
                g.DrawRectangle(Pens.Black, r);
                g.DrawString(text, font, Brushes.Black, r, center);
            }
        }
    }
}