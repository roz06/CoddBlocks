using System;
using System.Collections.Generic;
using System.Drawing;

namespace CoddBlock
{
    public class BlueprintEngine
    {
        public const int MajorGrid = 80;
        public const int SubGrid = 20;
        public const int SnapStep = 20;
        public const int AlignThreshold = 10;

        public int CanvasWidth { get; set; }
        public int CanvasHeight { get; set; }
        public Point PlayOrigin { get; set; }
        public float ViewScale { get; set; }
        public List<Rectangle> UiExclusionZones { get; private set; }

        public GameMode Mode { get; set; }
        public SnapMode Snap { get; set; }
        public int CurrentLevelIndex { get; set; }
        public BlueprintLevel CurrentLevel { get; private set; }

        public List<PlacedShape> Shapes { get; private set; }
        public List<ConnectionEdge> Connections { get; private set; }
        public int? SelectedShapeId { get; set; }
        public int? SelectedLinkId { get; set; }

        public int MoveCount { get; private set; }
        public bool LevelCompleted { get; private set; }
        public int StarsEarned { get; private set; }
        public string CompletionMessage { get; private set; }

        private int _nextId = 1;
        private int _nextLinkId = 1;
        private readonly Stack<UndoState> _undoStack = new Stack<UndoState>();

        private class UndoState
        {
            public List<PlacedShape> Shapes;
            public List<ConnectionEdge> Links;
        }

        // Creates an engine with default interaction settings and loads the first level.
        public BlueprintEngine(int canvasWidth, int canvasHeight)
        {
            CanvasWidth = canvasWidth;
            CanvasHeight = canvasHeight;
            PlayOrigin = new Point(340, 160);
            ViewScale = 1.0f;
            UiExclusionZones = new List<Rectangle>();
            Mode = GameMode.Challenge;
            Snap = SnapMode.GridAndAlign;
            Shapes = new List<PlacedShape>();
            Connections = new List<ConnectionEdge>();
            LoadLevel(0);
        }

        // Replaces the screen rectangles that placements are not allowed to cover.
        public void SetUiExclusionZones(IEnumerable<Rectangle> zones)
        {
            UiExclusionZones.Clear();
            if (zones != null)
            {
                UiExclusionZones.AddRange(zones);
            }
        }

        // Returns the standard canvas dimensions for a given ERD symbol.
        public static Size GetDefaultSize(ShapeKind kind)
        {
            switch (kind)
            {
                case ShapeKind.Diamond:
                case ShapeKind.IdentifyingRelationship:
                    return new Size(80, 80);
                default:
                    return new Size(80, 40);
            }
        }

        // Builds the toolbox entries, including labels, sizes, and accent colors.
        public List<ToolboxItem> GetToolboxItems()
        {
            return new List<ToolboxItem>
            {
                new ToolboxItem
                {
                    Kind = ShapeKind.Rectangle,
                    Name = "ENTITY",
                    RoleLabel = "RECT  2x1",
                    GridWidth = 80,
                    GridHeight = 40,
                    AccentColor = Color.FromArgb(230, 255, 69) // Acid Yellow
                },
                new ToolboxItem
                {
                    Kind = ShapeKind.Oval,
                    Name = "ATTRIBUTE",
                    RoleLabel = "OVAL  2x1",
                    GridWidth = 80,
                    GridHeight = 40,
                    AccentColor = Color.FromArgb(108, 230, 101) // Bright Green
                },
                new ToolboxItem
                {
                    Kind = ShapeKind.Diamond,
                    Name = "RELATION",
                    RoleLabel = "DIAM  2x2",
                    GridWidth = 80,
                    GridHeight = 80,
                    AccentColor = Color.FromArgb(20, 212, 212) // Vivid Teal
                },
                new ToolboxItem
                {
                    Kind = ShapeKind.WeakEntity,
                    Name = "WEAK ENT",
                    RoleLabel = "DBL-RECT",
                    GridWidth = 80,
                    GridHeight = 40,
                    AccentColor = Color.FromArgb(44, 224, 128) // Emerald
                },
                new ToolboxItem
                {
                    Kind = ShapeKind.IdentifyingRelationship,
                    Name = "ID REL",
                    RoleLabel = "DBL-DIAM",
                    GridWidth = 80,
                    GridHeight = 80,
                    AccentColor = Color.FromArgb(157, 107, 255) // Vivid Violet
                },
                new ToolboxItem
                {
                    Kind = ShapeKind.DerivedAttribute,
                    Name = "DERIVED",
                    RoleLabel = "DASH-OVAL",
                    GridWidth = 80,
                    GridHeight = 40,
                    AccentColor = Color.FromArgb(255, 196, 0) // Amber Gold
                },
                new ToolboxItem
                {
                    Kind = ShapeKind.MultiValuedAttribute,
                    Name = "MULTI-VAL",
                    RoleLabel = "DBL-OVAL",
                    GridWidth = 80,
                    GridHeight = 40,
                    AccentColor = Color.FromArgb(255, 99, 77) // Coral Red
                }
            };
        }

        // Loads a level, clears its diagram and undo history, and refreshes validation.
        public void LoadLevel(int index)
        {
            List<BlueprintLevel> levels = LevelData.GetAllLevels();
            if (index < 0) index = 0;
            if (index >= levels.Count) index = levels.Count - 1;

            CurrentLevelIndex = index;
            CurrentLevel = levels[index];
            Shapes.Clear();
            Connections.Clear();
            _undoStack.Clear();
            SelectedShapeId = null;
            SelectedLinkId = null;
            MoveCount = 0;
            LevelCompleted = false;
            StarsEarned = 0;
            EvaluateBlueprint();
        }

        // Switches play mode and starts it with an empty diagram.
        public void SetMode(GameMode mode)
        {
            Mode = mode;
            Shapes.Clear();
            Connections.Clear();
            _undoStack.Clear();
            SelectedShapeId = null;
            SelectedLinkId = null;
            MoveCount = 0;
            LevelCompleted = false;
            StarsEarned = 0;
            EvaluateBlueprint();
        }

        // Clears all diagram content while preserving the previous state for undo.
        public void ClearAll()
        {
            if (Shapes.Count == 0 && Connections.Count == 0) return;
            PushUndo();
            Shapes.Clear();
            Connections.Clear();
            SelectedShapeId = null;
            SelectedLinkId = null;
            EvaluateBlueprint();
        }

        // Returns how many more symbols of this kind may be placed, or -1 if unlimited.
        public int GetRemainingBudget(ShapeKind kind)
        {
            if (Mode == GameMode.Sandbox || CurrentLevel == null) return -1;

            int max = CurrentLevel.GetBudget(kind);
            if (max < 0) return -1;

            int used = 0;
            for (int i = 0; i < Shapes.Count; i++)
            {
                if (Shapes[i].Kind == kind) used++;
            }
            return Math.Max(0, max - used);
        }

        // Checks whether the current mode and level budget allow another toolbox symbol.
        public bool CanSpawnFromToolbox(ShapeKind kind)
        {
            int rem = GetRemainingBudget(kind);
            return rem < 0 || rem > 0;
        }

        // Clamps a proposed position, applies the selected snapping rules, and validates it.
        public SnapResult ComputeSnap(ShapeKind kind, int rawX, int rawY, int width, int height, int? ignoreShapeId)
        {
            SnapResult result = new SnapResult();
            int minX = (int)Math.Ceiling(-PlayOrigin.X / ViewScale);
            int minY = (int)Math.Ceiling(-PlayOrigin.Y / ViewScale);
            int maxX = Math.Max(minX, (int)Math.Floor((CanvasWidth - PlayOrigin.X) / ViewScale - width));
            int maxY = Math.Max(minY, (int)Math.Floor((CanvasHeight - PlayOrigin.Y) / ViewScale - height));

            int x = Clamp(rawX, minX, maxX);
            int y = Clamp(rawY, minY, maxY);

            if (Snap == SnapMode.GridAndAlign || Snap == SnapMode.GridOnly)
            {
                x = RoundToStep(x, SnapStep);
                y = RoundToStep(y, SnapStep);
                result.SnappedX = true;
                result.SnappedY = true;
            }

            if (Snap == SnapMode.GridAndAlign)
            {
                // Magnetic alignment guides against existing shapes
                int bestDx = AlignThreshold + 1;
                int bestDy = AlignThreshold + 1;
                int? alignTargetX = null;
                int? alignTargetY = null;
                SnapGuide guideX = null;
                SnapGuide guideY = null;

                for (int i = 0; i < Shapes.Count; i++)
                {
                    PlacedShape other = Shapes[i];
                    if (ignoreShapeId.HasValue && other.Id == ignoreShapeId.Value) continue;

                    // Vertical alignment candidates (X positions)
                    int[] myXEdges = new int[] { rawX, rawX + width / 2, rawX + width };
                    int[] otherXEdges = new int[] { other.X, other.X + other.Width / 2, other.X + other.Width };
                    string[] xLabels = new string[] { "L", "C", "R" };

                    for (int m = 0; m < 3; m++)
                    {
                        for (int o = 0; o < 3; o++)
                        {
                            int diff = otherXEdges[o] - myXEdges[m];
                            int absDiff = Math.Abs(diff);
                            if (absDiff <= AlignThreshold && absDiff < bestDx)
                            {
                                bestDx = absDiff;
                                alignTargetX = rawX + diff;
                                guideX = new SnapGuide
                                {
                                    IsVertical = true,
                                    Position = otherXEdges[o],
                                    Start = Math.Min(y, other.Y) - 16,
                                    End = Math.Max(y + height, other.Y + other.Height) + 16,
                                    Label = xLabels[o]
                                };
                            }
                        }
                    }

                    // Horizontal alignment candidates (Y positions)
                    int[] myYEdges = new int[] { rawY, rawY + height / 2, rawY + height };
                    int[] otherYEdges = new int[] { other.Y, other.Y + other.Height / 2, other.Y + other.Height };
                    string[] yLabels = new string[] { "T", "M", "B" };

                    for (int m = 0; m < 3; m++)
                    {
                        for (int o = 0; o < 3; o++)
                        {
                            int diff = otherYEdges[o] - myYEdges[m];
                            int absDiff = Math.Abs(diff);
                            if (absDiff <= AlignThreshold && absDiff < bestDy)
                            {
                                bestDy = absDiff;
                                alignTargetY = rawY + diff;
                                guideY = new SnapGuide
                                {
                                    IsVertical = false,
                                    Position = otherYEdges[o],
                                    Start = Math.Min(x, other.X) - 16,
                                    End = Math.Max(x + width, other.X + other.Width) + 16,
                                    Label = yLabels[o]
                                };
                            }
                        }
                    }
                }

                if (alignTargetX.HasValue)
                {
                    int alignedX = RoundToStep(alignTargetX.Value, SnapStep);
                    if (Math.Abs(alignedX - alignTargetX.Value) <= 2)
                        x = alignedX;
                    else
                        x = alignTargetX.Value;
                    result.SnappedX = true;
                }
                if (alignTargetY.HasValue)
                {
                    int alignedY = RoundToStep(alignTargetY.Value, SnapStep);
                    if (Math.Abs(alignedY - alignTargetY.Value) <= 2)
                        y = alignedY;
                    else
                        y = alignTargetY.Value;
                    result.SnappedY = true;
                }

                // Collect any active guides matching final snapped position
                if (guideX != null && (x == guideX.Position || x + width / 2 == guideX.Position || x + width == guideX.Position))
                {
                    result.Guides.Add(guideX);
                }
                if (guideY != null && (y == guideY.Position || y + height / 2 == guideY.Position || y + height == guideY.Position))
                {
                    result.Guides.Add(guideY);
                }
            }

            // Final clamp inside blueprint boundaries
            x = Clamp(x, minX, maxX);
            y = Clamp(y, minY, maxY);

            result.X = x;
            result.Y = y;

            // Validate placement without forcing a predefined diagram layout.
            Rectangle candidate = new Rectangle(x, y, width, height);
            string reason;
            result.IsValid = ValidateRect(candidate, ignoreShapeId, out reason);
            result.InvalidReason = reason;

            return result;
        }

        // Checks that a candidate rectangle fits the canvas and avoids UI and other shapes.
        public bool ValidateRect(Rectangle candidate, int? ignoreShapeId, out string reason)
        {
            Rectangle screenRect = new Rectangle(
                PlayOrigin.X + (int)Math.Round(candidate.X * ViewScale),
                PlayOrigin.Y + (int)Math.Round(candidate.Y * ViewScale),
                (int)Math.Round(candidate.Width * ViewScale),
                (int)Math.Round(candidate.Height * ViewScale));

            if (screenRect.Left < 0 || screenRect.Top < 0 || screenRect.Right > CanvasWidth || screenRect.Bottom > CanvasHeight)
            {
                reason = "OUT OF BOUNDS";
                return false;
            }

            for (int i = 0; i < UiExclusionZones.Count; i++)
            {
                if (RectanglesOverlapStrict(screenRect, UiExclusionZones[i]))
                {
                    reason = "UI PANEL";
                    return false;
                }
            }

            for (int i = 0; i < Shapes.Count; i++)
            {
                PlacedShape s = Shapes[i];
                if (ignoreShapeId.HasValue && s.Id == ignoreShapeId.Value) continue;
                if (RectanglesOverlapStrict(candidate, s.Bounds))
                {
                    reason = "OVERLAPS SHAPE";
                    return false;
                }
            }

            reason = null;
            return true;
        }

        // Validates and adds a new symbol, updating selection, move count, and completion state.
        public PlacedShape PlaceNewShape(ShapeKind kind, int x, int y, int width, int height, int rotationDeg)
        {
            string reason;
            Rectangle rect = new Rectangle(x, y, width, height);
            if (!ValidateRect(rect, null, out reason)) return null;
            if (!CanSpawnFromToolbox(kind)) return null;

            PushUndo();

            PlacedShape shape = new PlacedShape
            {
                Id = _nextId++,
                Kind = kind,
                X = x,
                Y = y,
                Width = width,
                Height = height,
                RotationDeg = rotationDeg,
                Label = "",
                DropAnimProgress = 0.0f
            };
            Shapes.Add(shape);
            SelectedShapeId = shape.Id;
            SelectedLinkId = null;
            MoveCount++;
            EvaluateBlueprint();
            return shape;
        }

        // Assigns an unused word-bank entry of the matching symbol kind to a shape.
        public bool AssignNameWord(int shapeId, string word)
        {
            PlacedShape shape = FindShape(shapeId);
            if (shape == null) return false;

            NameWord entry = null;
            for (int i = 0; i < CurrentLevel.NameWords.Count; i++)
            {
                if (string.Equals(CurrentLevel.NameWords[i].Text, word, StringComparison.OrdinalIgnoreCase))
                {
                    entry = CurrentLevel.NameWords[i];
                    break;
                }
            }
            if (entry == null || entry.Kind != shape.Kind) return false;

            for (int i = 0; i < Shapes.Count; i++)
            {
                if (Shapes[i].Id != shapeId &&
                    string.Equals(Shapes[i].Label, entry.Text, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            if (string.Equals(shape.Label, entry.Text, StringComparison.OrdinalIgnoreCase)) return true;

            PushUndo();
            shape.Label = entry.Text;
            SelectedShapeId = shape.Id;
            SelectedLinkId = null;
            MoveCount++;
            EvaluateBlueprint();
            return true;
        }

        // Reports whether a word-bank entry has not yet been assigned to a symbol.
        public bool IsNameWordAvailable(string word)
        {
            for (int i = 0; i < Shapes.Count; i++)
            {
                if (string.Equals(Shapes[i].Label, word, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            return true;
        }

        // Moves an existing symbol if its new position passes placement validation.
        public bool MoveShape(int shapeId, int newX, int newY)
        {
            PlacedShape shape = FindShape(shapeId);
            if (shape == null) return false;
            if (shape.X == newX && shape.Y == newY) return true;

            string reason;
            Rectangle rect = new Rectangle(newX, newY, shape.Width, shape.Height);
            if (!ValidateRect(rect, shapeId, out reason)) return false;

            PushUndo();
            shape.X = newX;
            shape.Y = newY;
            shape.DropAnimProgress = 0.0f;
            MoveCount++;
            EvaluateBlueprint();
            return true;
        }

        // Rotates a symbol by 90 degrees while preserving its center when possible.
        public bool RotateShape(int shapeId)
        {
            PlacedShape shape = FindShape(shapeId);
            if (shape == null) return false;

            int newW = shape.Height;
            int newH = shape.Width;
            int cx = shape.X + shape.Width / 2;
            int cy = shape.Y + shape.Height / 2;
            int rawX = cx - newW / 2;
            int rawY = cy - newH / 2;

            SnapResult snap = ComputeSnap(shape.Kind, rawX, rawY, newW, newH, shapeId);
            if (!snap.IsValid)
            {
                // Try keeping top-left anchored if centered rotation hits something
                snap = ComputeSnap(shape.Kind, shape.X, shape.Y, newW, newH, shapeId);
                if (!snap.IsValid) return false;
            }

            PushUndo();
            shape.Width = newW;
            shape.Height = newH;
            shape.X = snap.X;
            shape.Y = snap.Y;
            shape.RotationDeg = (shape.RotationDeg + 90) % 360;
            shape.DropAnimProgress = 0.25f;
            MoveCount++;
            EvaluateBlueprint();
            return true;
        }

        // Removes a symbol and all its incident connections.
        public bool RemoveShape(int shapeId)
        {
            int idx = -1;
            for (int i = 0; i < Shapes.Count; i++)
            {
                if (Shapes[i].Id == shapeId)
                {
                    idx = i;
                    break;
                }
            }
            if (idx < 0) return false;

            PushUndo();
            Shapes.RemoveAt(idx);
            for (int i = Connections.Count - 1; i >= 0; i--)
            {
                if (Connections[i].FromShapeId == shapeId || Connections[i].ToShapeId == shapeId)
                {
                    if (SelectedLinkId == Connections[i].Id) SelectedLinkId = null;
                    Connections.RemoveAt(i);
                }
            }
            if (SelectedShapeId == shapeId) SelectedShapeId = null;
            EvaluateBlueprint();
            return true;
        }

        // Adds a manual connection between two distinct placed symbols.
        public ConnectionEdge AddManualLink(int fromShapeId, int toShapeId)
        {
            if (fromShapeId == toShapeId) return null;
            PlacedShape a = FindShape(fromShapeId);
            PlacedShape b = FindShape(toShapeId);
            if (a == null || b == null) return null;

            for (int i = 0; i < Connections.Count; i++)
            {
                ConnectionEdge ex = Connections[i];
                if ((ex.FromShapeId == fromShapeId && ex.ToShapeId == toShapeId) ||
                    (ex.FromShapeId == toShapeId && ex.ToShapeId == fromShapeId))
                {
                    SelectedLinkId = ex.Id;
                    SelectedShapeId = null;
                    return ex;
                }
            }

            PushUndo();
            ConnectionEdge link = CreateDefaultLink(a, b, true);
            Connections.Add(link);
            SelectedLinkId = link.Id;
            SelectedShapeId = null;
            MoveCount++;
            EvaluateBlueprint();
            return link;
        }

        // Removes the connection with the requested identifier.
        public bool RemoveLink(int linkId)
        {
            for (int i = 0; i < Connections.Count; i++)
            {
                if (Connections[i].Id == linkId)
                {
                    PushUndo();
                    Connections.RemoveAt(i);
                    if (SelectedLinkId == linkId) SelectedLinkId = null;
                    EvaluateBlueprint();
                    return true;
                }
            }
            return false;
        }

        // Advances one endpoint's cardinality through the supported ERD values.
        public bool CycleLinkCardinality(int linkId, bool fromEnd)
        {
            ConnectionEdge link = FindLink(linkId);
            if (link == null) return false;
            PushUndo();
            string cur = fromEnd ? link.FromCardinality : link.ToCardinality;
            string next = NextCardinality(cur);
            if (fromEnd) link.FromCardinality = next;
            else link.ToCardinality = next;
            SelectedLinkId = link.Id;
            SelectedShapeId = null;
            MoveCount++;
            EvaluateBlueprint();
            return true;
        }

        // Switches the connection between partial and total participation.
        public bool ToggleLinkParticipation(int linkId)
        {
            ConnectionEdge link = FindLink(linkId);
            if (link == null) return false;
            PushUndo();
            link.IsTotalParticipation = !link.IsTotalParticipation;
            SelectedLinkId = link.Id;
            SelectedShapeId = null;
            MoveCount++;
            EvaluateBlueprint();
            return true;
        }

        // Finds and returns a connection by its identifier.
        public ConnectionEdge FindLink(int linkId)
        {
            for (int i = 0; i < Connections.Count; i++)
            {
                if (Connections[i].Id == linkId) return Connections[i];
            }
            return null;
        }

        // Finds a connection near a world point and identifies its start, middle, or end.
        // The returned part is 0 for FromEnd, 1 for Middle, and 2 for ToEnd.
        public ConnectionEdge HitTestLink(Point worldPt, out int part)
        {
            part = 1;
            for (int i = Connections.Count - 1; i >= 0; i--)
            {
                ConnectionEdge e = Connections[i];
                float lenSq = DistSq(e.A, e.B);
                if (lenSq < 16f)
                {
                    float dMid = (float)Math.Sqrt(DistSq(worldPt, e.A));
                    if (dMid <= 14f)
                    {
                        PlacedShape fa = FindShape(e.FromShapeId);
                        PlacedShape fb = FindShape(e.ToShapeId);
                        if (fa != null && fb != null)
                        {
                            float da = DistSq(worldPt, fa.Center);
                            float db = DistSq(worldPt, fb.Center);
                            part = da < db ? 0 : 2;
                        }
                        else
                        {
                            part = 1;
                        }
                        return e;
                    }
                    continue;
                }

                // Projection parameter t in [0..1]
                float t = ((worldPt.X - e.A.X) * (e.B.X - e.A.X) + (worldPt.Y - e.A.Y) * (e.B.Y - e.A.Y)) / lenSq;
                float tc = Math.Max(0f, Math.Min(1f, t));
                float projX = e.A.X + tc * (e.B.X - e.A.X);
                float projY = e.A.Y + tc * (e.B.Y - e.A.Y);
                float dist = (float)Math.Sqrt((worldPt.X - projX) * (worldPt.X - projX) + (worldPt.Y - projY) * (worldPt.Y - projY));

                if (dist <= 12f)
                {
                    if (tc <= 0.35f) part = 0;
                    else if (tc >= 0.65f) part = 2;
                    else part = 1;
                    return e;
                }
            }
            return null;
        }

        // Restores the latest saved diagram snapshot and reevaluates its completion state.
        public bool Undo()
        {
            if (_undoStack.Count == 0) return false;
            UndoState prev = _undoStack.Pop();
            Shapes.Clear();
            for (int i = 0; i < prev.Shapes.Count; i++)
            {
                Shapes.Add(prev.Shapes[i].Clone());
            }
            Connections.Clear();
            for (int i = 0; i < prev.Links.Count; i++)
            {
                Connections.Add(prev.Links[i].Clone());
            }
            SelectedShapeId = null;
            SelectedLinkId = null;
            EvaluateBlueprint();
            return true;
        }

        public bool CanUndo
        {
            get { return _undoStack.Count > 0; }
        }

        // Finds and returns a placed symbol by its identifier.
        public PlacedShape FindShape(int id)
        {
            for (int i = 0; i < Shapes.Count; i++)
            {
                if (Shapes[i].Id == id) return Shapes[i];
            }
            return null;
        }

        // Returns the topmost symbol containing the supplied diagram point.
        public PlacedShape HitTestShape(Point pt)
        {
            // Topmost first (reverse order)
            for (int i = Shapes.Count - 1; i >= 0; i--)
            {
                if (IsPointInShape(Shapes[i], pt))
                {
                    return Shapes[i];
                }
            }
            return null;
        }

        // Tests a point against the actual rectangle, diamond, or ellipse of a symbol.
        public static bool IsPointInShape(PlacedShape s, Point pt)
        {
            if (!s.Bounds.Contains(pt)) return false;

            float cx = s.X + s.Width * 0.5f;
            float cy = s.Y + s.Height * 0.5f;
            float rx = s.Width * 0.5f;
            float ry = s.Height * 0.5f;
            if (rx <= 0 || ry <= 0) return false;

            float dx = Math.Abs(pt.X - cx) / rx;
            float dy = Math.Abs(pt.Y - cy) / ry;

            switch (s.Kind)
            {
                case ShapeKind.Rectangle:
                case ShapeKind.WeakEntity:
                    return true;
                case ShapeKind.Diamond:
                case ShapeKind.IdentifyingRelationship:
                    return (dx + dy) <= 1.05f;
                case ShapeKind.Oval:
                case ShapeKind.DerivedAttribute:
                case ShapeKind.MultiValuedAttribute:
                    return (dx * dx + dy * dy) <= 1.05f;
                default:
                    return true;
            }
        }

        // Rebuilds automatic connections and recalculates challenge completion and rating.
        public void EvaluateBlueprint()
        {
            Dictionary<string, ConnectionEdge> prevByPair = new Dictionary<string, ConnectionEdge>();
            List<ConnectionEdge> manualLinks = new List<ConnectionEdge>();
            for (int i = 0; i < Connections.Count; i++)
            {
                ConnectionEdge ex = Connections[i];
                if (FindShape(ex.FromShapeId) == null || FindShape(ex.ToShapeId) == null) continue;
                string key = MakePairKey(ex.FromShapeId, ex.ToShapeId);
                if (!prevByPair.ContainsKey(key)) prevByPair[key] = ex;
                if (ex.IsManual) manualLinks.Add(ex);
            }

            Connections.Clear();
            for (int i = 0; i < manualLinks.Count; i++)
            {
                ConnectionEdge m = manualLinks[i];
                PlacedShape a = FindShape(m.FromShapeId);
                PlacedShape b = FindShape(m.ToShapeId);
                Point pa, pb;
                ComputeEdgeAnchors(a, b, out pa, out pb);
                m.A = pa;
                m.B = pb;
                Connections.Add(m);
            }

            for (int i = 0; i < Shapes.Count; i++)
            {
                for (int j = i + 1; j < Shapes.Count; j++)
                {
                    Point contactA, contactB;
                    if (AreShapesConnected(Shapes[i], Shapes[j], out contactA, out contactB))
                    {
                        string key = MakePairKey(Shapes[i].Id, Shapes[j].Id);
                        ConnectionEdge existing;
                        if (prevByPair.TryGetValue(key, out existing))
                        {
                            if (existing.IsManual)
                            {
                                continue;
                            }
                            else
                            {
                                existing.A = contactA;
                                existing.B = contactB;
                                Connections.Add(existing);
                            }
                        }
                        else
                        {
                            ConnectionEdge autoLink = CreateDefaultLink(Shapes[i], Shapes[j], false);
                            autoLink.A = contactA;
                            autoLink.B = contactB;
                            Connections.Add(autoLink);
                        }
                    }
                }
            }

            if (Mode != GameMode.Challenge || CurrentLevel == null)
            {
                LevelCompleted = false;
                CompletionMessage = "FREE BUILD // NAME SYMBOLS AND CONNECT THE DIAGRAM.";
                return;
            }

            string validationMessage = GetDiagramValidationMessage();
            LevelCompleted = validationMessage == null;
            CompletionMessage = LevelCompleted
                ? "DIAGRAM COMPLETE // " + CurrentLevel.Milestone
                : validationMessage;
            if (LevelCompleted)
            {
                if (MoveCount <= CurrentLevel.ParMoves) StarsEarned = 3;
                else if (MoveCount <= CurrentLevel.ParMoves + 8) StarsEarned = 2;
                else StarsEarned = 1;
            }
            else
            {
                StarsEarned = 0;
            }
        }

        // Reports whether a required link exists and whether its cardinalities match.
        public void GetConnectionStatus(RequiredConnection required, out bool linked, out bool cardinality)
        {
            ConnectionEdge edge = FindNamedConnection(required.FirstWord, required.SecondWord);
            linked = edge != null;
            cardinality = false;
            if (edge == null) return;
            bool forward = string.Equals(FindShape(edge.FromShapeId).Label, required.FirstWord,
                StringComparison.OrdinalIgnoreCase);
            string first = forward ? edge.FromCardinality : edge.ToCardinality;
            string second = forward ? edge.ToCardinality : edge.FromCardinality;
            cardinality =
                (string.IsNullOrEmpty(required.ExpectedFirstCardinality) ||
                 string.Equals(first, required.ExpectedFirstCardinality, StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrEmpty(required.ExpectedSecondCardinality) ||
                 string.Equals(second, required.ExpectedSecondCardinality, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsIdentifyingPair(ShapeKind a, ShapeKind b)
        {
            return (a == ShapeKind.WeakEntity && b == ShapeKind.IdentifyingRelationship) ||
                   (b == ShapeKind.WeakEntity && a == ShapeKind.IdentifyingRelationship);
        }

        // Reports whether a required link must be total, and whether the player has made it so.
        public bool NeedsTotalParticipation(RequiredConnection required, out bool done)
        {
            ConnectionEdge edge = FindNamedConnection(required.FirstWord, required.SecondWord);
            done = edge != null && edge.IsTotalParticipation;
            NameWord first = CurrentLevel.NameWords.Find(w => w.Text == required.FirstWord);
            NameWord second = CurrentLevel.NameWords.Find(w => w.Text == required.SecondWord);
            return first != null && second != null && IsIdentifyingPair(first.Kind, second.Kind);
        }

        // Returns the first unmet rule for the current challenge diagram, or null if valid.
        private string GetDiagramValidationMessage()
        {
            ShapeKind[] kinds = (ShapeKind[])Enum.GetValues(typeof(ShapeKind));
            for (int k = 0; k < kinds.Length; k++)
            {
                ShapeKind kind = kinds[k];
                int required = CurrentLevel.GetRequiredCount(kind);
                int actual = 0;
                for (int i = 0; i < Shapes.Count; i++)
                {
                    if (Shapes[i].Kind == kind) actual++;
                }

                if (actual < required)
                {
                    return string.Format("ADD {0} MORE {1} SYMBOL(S).", required - actual, GetShapeName(kind));
                }
                if (actual > required)
                {
                    return string.Format("REMOVE {0} EXTRA {1} SYMBOL(S).", actual - required, GetShapeName(kind));
                }
            }

            if (Shapes.Count == 0)
            {
                return "START THE DIAGRAM BY ADDING ITS REQUIRED SYMBOLS.";
            }

            for (int i = 0; i < Shapes.Count; i++)
            {
                NameWord word = null;
                for (int j = 0; j < CurrentLevel.NameWords.Count; j++)
                {
                    if (string.Equals(CurrentLevel.NameWords[j].Text, Shapes[i].Label, StringComparison.OrdinalIgnoreCase))
                    {
                        word = CurrentLevel.NameWords[j];
                        break;
                    }
                }
                if (word == null || word.Kind != Shapes[i].Kind)
                {
                    return "DRAG A WORD FROM THE BANK ONTO EACH MATCHING SYMBOL.";
                }
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(Shapes[j].Label, Shapes[i].Label, StringComparison.OrdinalIgnoreCase))
                    {
                        return "USE EACH WORD-BANK LABEL ONLY ONCE.";
                    }
                }
            }

            List<int>[] adjacency = new List<int>[Shapes.Count];
            for (int i = 0; i < adjacency.Length; i++)
            {
                adjacency[i] = new List<int>();
            }

            for (int i = 0; i < Connections.Count; i++)
            {
                ConnectionEdge edge = Connections[i];
                int fromIndex = FindShapeIndex(edge.FromShapeId);
                int toIndex = FindShapeIndex(edge.ToShapeId);
                if (fromIndex < 0 || toIndex < 0) continue;

                PlacedShape from = Shapes[fromIndex];
                PlacedShape to = Shapes[toIndex];
                bool entityRelationship = (IsEntity(from.Kind) && IsRelationship(to.Kind)) ||
                                          (IsRelationship(from.Kind) && IsEntity(to.Kind));
                bool validLink = entityRelationship ||
                                 (IsAttribute(from.Kind) && (IsEntity(to.Kind) || IsRelationship(to.Kind))) ||
                                 (IsAttribute(to.Kind) && (IsEntity(from.Kind) || IsRelationship(from.Kind)));
                if (!validLink)
                {
                    return "LINK ENTITIES THROUGH RELATIONSHIPS; ATTACH ATTRIBUTES TO ENTITIES OR RELATIONSHIPS.";
                }

                if (entityRelationship &&
                    (string.IsNullOrEmpty(edge.FromCardinality) || string.IsNullOrEmpty(edge.ToCardinality)))
                {
                    return "SET CARDINALITY AT BOTH ENDS OF EVERY ENTITY-RELATIONSHIP LINK.";
                }
                // Only the weak entity's own link to its identifying relationship must be total.
                if (IsIdentifyingPair(from.Kind, to.Kind) &&
                    !edge.IsTotalParticipation)
                {
                    return "USE TOTAL PARTICIPATION ON WEAK-ENTITY IDENTIFYING LINKS.";
                }

                adjacency[fromIndex].Add(toIndex);
                adjacency[toIndex].Add(fromIndex);
            }

            for (int i = 0; i < CurrentLevel.RequiredConnections.Count; i++)
            {
                RequiredConnection required = CurrentLevel.RequiredConnections[i];
                ConnectionEdge requiredEdge = FindNamedConnection(required.FirstWord, required.SecondWord);
                if (requiredEdge == null)
                {
                    return string.Format("CONNECT {0} TO {1}.", required.FirstWord, required.SecondWord);
                }

                string firstCardinality = string.Equals(
                    FindShape(requiredEdge.FromShapeId).Label, required.FirstWord, StringComparison.OrdinalIgnoreCase)
                    ? requiredEdge.FromCardinality
                    : requiredEdge.ToCardinality;
                string secondCardinality = string.Equals(
                    FindShape(requiredEdge.FromShapeId).Label, required.SecondWord, StringComparison.OrdinalIgnoreCase)
                    ? requiredEdge.FromCardinality
                    : requiredEdge.ToCardinality;
                if ((!string.IsNullOrEmpty(required.ExpectedFirstCardinality) &&
                     !string.Equals(firstCardinality, required.ExpectedFirstCardinality, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(required.ExpectedSecondCardinality) &&
                     !string.Equals(secondCardinality, required.ExpectedSecondCardinality, StringComparison.OrdinalIgnoreCase)))
                {
                    return string.Format(
                        "SET {0} CARDINALITY TO {1} AND {2} CARDINALITY TO {3}.",
                        required.FirstWord,
                        required.ExpectedFirstCardinality,
                        required.SecondWord,
                        required.ExpectedSecondCardinality);
                }
            }
            for (int i = 0; i < Connections.Count; i++)
            {
                PlacedShape first = FindShape(Connections[i].FromShapeId);
                PlacedShape second = FindShape(Connections[i].ToShapeId);
                if (first != null && second != null &&
                    !IsRequiredNamedConnection(first.Label, second.Label))
                {
                    return string.Format("REMOVE THE UNEXPECTED LINK BETWEEN {0} AND {1}.", first.Label, second.Label);
                }
            }

            for (int i = 0; i < Shapes.Count; i++)
            {
                PlacedShape shape = Shapes[i];
                int connectedEntities = 0;
                bool connectedRelationship = false;
                bool connectedWeakEntity = false;
                bool connectedStrongEntity = false;

                for (int j = 0; j < adjacency[i].Count; j++)
                {
                    PlacedShape neighbor = Shapes[adjacency[i][j]];
                    if (IsEntity(neighbor.Kind))
                    {
                        connectedEntities++;
                        if (neighbor.Kind == ShapeKind.WeakEntity) connectedWeakEntity = true;
                        else connectedStrongEntity = true;
                    }
                    if (IsRelationship(neighbor.Kind)) connectedRelationship = true;
                }

                if (IsRelationship(shape.Kind) && connectedEntities < 2)
                {
                    return "CONNECT EACH RELATIONSHIP TO AT LEAST TWO ENTITIES.";
                }
                if (IsEntity(shape.Kind) && !connectedRelationship)
                {
                    return "CONNECT EVERY ENTITY TO A RELATIONSHIP.";
                }
                if (shape.Kind == ShapeKind.WeakEntity && !HasIdentifyingRelationship(i, adjacency))
                {
                    return "CONNECT EACH WEAK ENTITY THROUGH AN IDENTIFYING RELATIONSHIP.";
                }
                if (shape.Kind == ShapeKind.IdentifyingRelationship &&
                    (!connectedWeakEntity || !connectedStrongEntity))
                {
                    return "IDENTIFYING RELATIONSHIPS MUST CONNECT A WEAK AND A STRONG ENTITY.";
                }
                if (IsAttribute(shape.Kind) && adjacency[i].Count == 0)
                {
                    return "ATTACH EACH ATTRIBUTE TO AN ENTITY OR RELATIONSHIP.";
                }
            }

            bool[] visited = new bool[Shapes.Count];
            Queue<int> queue = new Queue<int>();
            queue.Enqueue(0);
            visited[0] = true;
            int visitedCount = 0;
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                visitedCount++;
                for (int i = 0; i < adjacency[current].Count; i++)
                {
                    int next = adjacency[current][i];
                    if (!visited[next])
                    {
                        visited[next] = true;
                        queue.Enqueue(next);
                    }
                }
            }

            if (visitedCount != Shapes.Count)
            {
                return "CONNECT ALL SYMBOLS INTO ONE DIAGRAM.";
            }

            return null;
        }

        // Checks whether two labels are connected by any manual or touching-symbol link.
        private ConnectionEdge FindNamedConnection(string firstWord, string secondWord)
        {
            for (int i = 0; i < Connections.Count; i++)
            {
                PlacedShape first = FindShape(Connections[i].FromShapeId);
                PlacedShape second = FindShape(Connections[i].ToShapeId);
                if (first == null || second == null) continue;

                if ((string.Equals(first.Label, firstWord, StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(second.Label, secondWord, StringComparison.OrdinalIgnoreCase)) ||
                    (string.Equals(first.Label, secondWord, StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(second.Label, firstWord, StringComparison.OrdinalIgnoreCase)))
                {
                    return Connections[i];
                }
            }
            return null;
        }

        // Checks whether a label pair is one of the level's required semantic links.
        private bool IsRequiredNamedConnection(string firstWord, string secondWord)
        {
            for (int i = 0; i < CurrentLevel.RequiredConnections.Count; i++)
            {
                RequiredConnection required = CurrentLevel.RequiredConnections[i];
                if ((string.Equals(required.FirstWord, firstWord, StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(required.SecondWord, secondWord, StringComparison.OrdinalIgnoreCase)) ||
                    (string.Equals(required.FirstWord, secondWord, StringComparison.OrdinalIgnoreCase) &&
                     string.Equals(required.SecondWord, firstWord, StringComparison.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }
            return false;
        }

        // Checks whether a symbol is adjacent to an identifying relationship.
        private bool HasIdentifyingRelationship(int shapeIndex, List<int>[] adjacency)
        {
            for (int i = 0; i < adjacency[shapeIndex].Count; i++)
            {
                if (Shapes[adjacency[shapeIndex][i]].Kind == ShapeKind.IdentifyingRelationship)
                {
                    return true;
                }
            }
            return false;
        }

        // Finds a symbol's position in the Shapes list by identifier.
        private int FindShapeIndex(int shapeId)
        {
            for (int i = 0; i < Shapes.Count; i++)
            {
                if (Shapes[i].Id == shapeId) return i;
            }
            return -1;
        }

        // Identifies regular and weak entity symbols.
        private static bool IsEntity(ShapeKind kind)
        {
            return kind == ShapeKind.Rectangle || kind == ShapeKind.WeakEntity;
        }

        // Identifies regular and identifying relationship symbols.
        private static bool IsRelationship(ShapeKind kind)
        {
            return kind == ShapeKind.Diamond || kind == ShapeKind.IdentifyingRelationship;
        }

        // Identifies single-valued, derived, and multivalued attribute symbols.
        private static bool IsAttribute(ShapeKind kind)
        {
            return kind == ShapeKind.Oval ||
                   kind == ShapeKind.DerivedAttribute ||
                   kind == ShapeKind.MultiValuedAttribute;
        }

        // Returns the user-facing category name for a symbol kind.
        private static string GetShapeName(ShapeKind kind)
        {
            switch (kind)
            {
                case ShapeKind.Rectangle: return "ENTITY";
                case ShapeKind.WeakEntity: return "WEAK ENTITY";
                case ShapeKind.Diamond: return "RELATIONSHIP";
                case ShapeKind.IdentifyingRelationship: return "IDENTIFYING RELATIONSHIP";
                case ShapeKind.Oval: return "ATTRIBUTE";
                case ShapeKind.DerivedAttribute: return "DERIVED ATTRIBUTE";
                case ShapeKind.MultiValuedAttribute: return "MULTIVALUED ATTRIBUTE";
                default: return "ERD";
            }
        }

        // Detects edge-to-edge contact between two symbols and returns their contact points.
        public static bool AreShapesConnected(PlacedShape a, PlacedShape b, out Point contactA, out Point contactB)
        {
            contactA = Point.Empty;
            contactB = Point.Empty;

            // Horizontal adjacency (a right == b left or vice versa)
            int overlapY1 = Math.Max(a.Y, b.Y);
            int overlapY2 = Math.Min(a.Y + a.Height, b.Y + b.Height);
            if (overlapY2 - overlapY1 >= 12)
            {
                if (Math.Abs((a.X + a.Width) - b.X) <= 2)
                {
                    int midY = (overlapY1 + overlapY2) / 2;
                    contactA = new Point(a.X + a.Width, midY);
                    contactB = new Point(b.X, midY);
                    return true;
                }
                if (Math.Abs((b.X + b.Width) - a.X) <= 2)
                {
                    int midY = (overlapY1 + overlapY2) / 2;
                    contactA = new Point(a.X, midY);
                    contactB = new Point(b.X + b.Width, midY);
                    return true;
                }
            }

            // Vertical adjacency (a bottom == b top or vice versa)
            int overlapX1 = Math.Max(a.X, b.X);
            int overlapX2 = Math.Min(a.X + a.Width, b.X + b.Width);
            if (overlapX2 - overlapX1 >= 12)
            {
                if (Math.Abs((a.Y + a.Height) - b.Y) <= 2)
                {
                    int midX = (overlapX1 + overlapX2) / 2;
                    contactA = new Point(midX, a.Y + a.Height);
                    contactB = new Point(midX, b.Y);
                    return true;
                }
                if (Math.Abs((b.Y + b.Height) - a.Y) <= 2)
                {
                    int midX = (overlapX1 + overlapX2) / 2;
                    contactA = new Point(midX, a.Y);
                    contactB = new Point(midX, b.Y + b.Height);
                    return true;
                }
            }

            return false;
        }

        // Tests whether two rectangles overlap by a nonzero area.
        private static bool RectanglesOverlapStrict(Rectangle a, Rectangle b)
        {
            return a.Left < b.Right && a.Right > b.Left && a.Top < b.Bottom && a.Bottom > b.Top;
        }

        // Pushes deep copies of the current symbols and connections onto the undo stack.
        private void PushUndo()
        {
            UndoState state = new UndoState();
            state.Shapes = new List<PlacedShape>(Shapes.Count);
            for (int i = 0; i < Shapes.Count; i++)
            {
                state.Shapes.Add(Shapes[i].Clone());
            }
            state.Links = new List<ConnectionEdge>(Connections.Count);
            for (int i = 0; i < Connections.Count; i++)
            {
                state.Links.Add(Connections[i].Clone());
            }
            _undoStack.Push(state);
        }

        // Creates a connection with default cardinality and participation for its endpoints.
        private ConnectionEdge CreateDefaultLink(PlacedShape a, PlacedShape b, bool isManual)
        {
            Point pa, pb;
            ComputeEdgeAnchors(a, b, out pa, out pb);

            bool aIsEnt = a.Kind == ShapeKind.Rectangle || a.Kind == ShapeKind.WeakEntity;
            bool bIsEnt = b.Kind == ShapeKind.Rectangle || b.Kind == ShapeKind.WeakEntity;
            bool aIsRel = a.Kind == ShapeKind.Diamond || a.Kind == ShapeKind.IdentifyingRelationship;
            bool bIsRel = b.Kind == ShapeKind.Diamond || b.Kind == ShapeKind.IdentifyingRelationship;

            string cardA = "";
            string cardB = "";
            if ((aIsEnt && bIsRel) || (bIsEnt && aIsRel))
            {
                cardA = "1";
                cardB = "M";
            }

            bool totalPart = a.Kind == ShapeKind.WeakEntity || b.Kind == ShapeKind.WeakEntity ||
                             a.Kind == ShapeKind.IdentifyingRelationship || b.Kind == ShapeKind.IdentifyingRelationship;

            return new ConnectionEdge
            {
                Id = _nextLinkId++,
                FromShapeId = a.Id,
                ToShapeId = b.Id,
                A = pa,
                B = pb,
                FromCardinality = cardA,
                ToCardinality = cardB,
                IsTotalParticipation = totalPart,
                IsManual = isManual
            };
        }

        // Chooses connection endpoints on the sides of two symbol rectangles facing each other.
        public static void ComputeEdgeAnchors(PlacedShape a, PlacedShape b, out Point pa, out Point pb)
        {
            Point ca = a.Center;
            Point cb = b.Center;
            int dx = cb.X - ca.X;
            int dy = cb.Y - ca.Y;

            if (Math.Abs(dx) >= Math.Abs(dy))
            {
                if (dx >= 0)
                {
                    pa = new Point(a.X + a.Width, ca.Y);
                    pb = new Point(b.X, cb.Y);
                }
                else
                {
                    pa = new Point(a.X, ca.Y);
                    pb = new Point(b.X + b.Width, cb.Y);
                }
            }
            else
            {
                if (dy >= 0)
                {
                    pa = new Point(ca.X, a.Y + a.Height);
                    pb = new Point(cb.X, b.Y);
                }
                else
                {
                    pa = new Point(ca.X, a.Y);
                    pb = new Point(cb.X, b.Y + b.Height);
                }
            }
        }

        // Returns the next cardinality marker in the cycle 1, M, N, blank.
        private static string NextCardinality(string cur)
        {
            if (string.IsNullOrEmpty(cur)) return "1";
            if (cur == "1") return "M";
            if (cur == "M") return "N";
            return "";
        }

        // Creates an order-independent key for a pair of symbol identifiers.
        private static string MakePairKey(int idA, int idB)
        {
            return idA < idB ? (idA + ":" + idB) : (idB + ":" + idA);
        }

        // Calculates squared point distance without taking a square root.
        private static float DistSq(Point a, Point b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        // Rounds an integer to the nearest multiple of the requested step.
        private static int RoundToStep(int val, int step)
        {
            return ((val + step / 2) / step) * step;
        }

        // Restricts an integer value to an inclusive minimum and maximum.
        private static int Clamp(int val, int min, int max)
        {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }
    }
}