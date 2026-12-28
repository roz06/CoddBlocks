using System;
using System.Collections.Generic;
using System.Drawing;

namespace CoddBlock
{
    public enum ShapeKind
    {
        Rectangle,              // Entity
        Oval,                   // Attribute
        Diamond,                // Relationship
        WeakEntity,             // Weak Entity (double rectangle)
        IdentifyingRelationship,// Identifying Relationship (double diamond)
        DerivedAttribute,       // Derived Attribute (dashed oval)
        MultiValuedAttribute    // Multi-Valued Attribute (double oval)
    }

    public enum GameMode
    {
        Challenge,
        Sandbox
    }

    public enum SnapMode
    {
        GridAndAlign,
        GridOnly,
        Free
    }

    public enum AppScreen
    {
        Welcome,
        Settings,
        LevelSelect,
        Playing
    }

    public sealed class LevelProgress
    {
        private readonly int _levelCount;

        public int HighestUnlockedIndex { get; private set; }
        public int HighestCompletedIndex { get; private set; }

        // Initializes progress with only the first level unlocked.
        public LevelProgress(int levelCount)
        {
            if (levelCount < 1)
            {
                throw new ArgumentOutOfRangeException("levelCount");
            }

            _levelCount = levelCount;
            HighestUnlockedIndex = 0;
            HighestCompletedIndex = -1;
        }

        // Returns whether the requested level is within the progression range and unlocked.
        public bool IsUnlocked(int levelIndex)
        {
            return levelIndex >= 0 && levelIndex < _levelCount && levelIndex <= HighestUnlockedIndex;
        }

        // Records a completed unlocked level and unlocks its immediate successor.
        public bool RecordCompletion(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= _levelCount)
            {
                throw new ArgumentOutOfRangeException("levelIndex");
            }

            if (!IsUnlocked(levelIndex))
            {
                return false;
            }

            if (levelIndex > HighestCompletedIndex)
            {
                HighestCompletedIndex = levelIndex;
            }

            if (levelIndex < _levelCount - 1 && levelIndex + 1 > HighestUnlockedIndex)
            {
                HighestUnlockedIndex = levelIndex + 1;
            }

            return true;
        }
    }

    public class ToolboxItem
    {
        public ShapeKind Kind { get; set; }
        public string Name { get; set; }
        public string RoleLabel { get; set; }
        public int GridWidth { get; set; }
        public int GridHeight { get; set; }
        public Color AccentColor { get; set; }
        public Rectangle HitBounds { get; set; }
    }

    public class PlacedShape
    {
        public int Id { get; set; }
        public ShapeKind Kind { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int RotationDeg { get; set; } // 0, 90, 180, 270
        public string Label { get; set; }
        public float DropAnimProgress { get; set; } // 0 -> 1

        public Rectangle Bounds
        {
            get { return new Rectangle(X, Y, Width, Height); }
        }

        public Point Center
        {
            get { return new Point(X + Width / 2, Y + Height / 2); }
        }

        // Creates an independent copy of this shape for undo snapshots.
        public PlacedShape Clone()
        {
            return new PlacedShape
            {
                Id = this.Id,
                Kind = this.Kind,
                X = this.X,
                Y = this.Y,
                Width = this.Width,
                Height = this.Height,
                RotationDeg = this.RotationDeg,
                Label = this.Label,
                DropAnimProgress = this.DropAnimProgress
            };
        }
    }

    public class BlueprintLevel
    {
        public int Index { get; set; }
        public string Code { get; set; }
        public string Title { get; set; }
        public string Stage { get; set; }
        public string LearningFocus { get; set; }
        public string Milestone { get; set; }
        public string Scenario { get; set; }
        public Dictionary<ShapeKind, int> ShapeBudgets { get; set; }
        public Dictionary<ShapeKind, int> RequiredShapeCounts { get; set; }
        public List<NameWord> NameWords { get; set; }
        public List<RequiredConnection> RequiredConnections { get; set; }
        public int ParMoves { get; set; }

        // Initializes the per-shape budget and requirement maps for a level.
        public BlueprintLevel()
        {
            ShapeBudgets = new Dictionary<ShapeKind, int>();
            RequiredShapeCounts = new Dictionary<ShapeKind, int>();
            NameWords = new List<NameWord>();
            RequiredConnections = new List<RequiredConnection>();
        }

        // Returns the allowed placement count for a shape kind, or zero when unspecified.
        public int GetBudget(ShapeKind kind)
        {
            int val;
            if (ShapeBudgets != null && ShapeBudgets.TryGetValue(kind, out val))
            {
                return val;
            }
            return 0;
        }

        // Returns the required count for a shape kind, or zero when unspecified.
        public int GetRequiredCount(ShapeKind kind)
        {
            int val;
            return RequiredShapeCounts != null && RequiredShapeCounts.TryGetValue(kind, out val) ? val : 0;
        }
    }

    public class NameWord
    {
        public ShapeKind Kind { get; set; }
        public string Text { get; set; }
        public Rectangle HitBounds { get; set; }
    }

    public class RequiredConnection
    {
        public string FirstWord { get; set; }
        public string SecondWord { get; set; }
        public string ExpectedFirstCardinality { get; set; }
        public string ExpectedSecondCardinality { get; set; }
    }

    public class SnapGuide
    {
        public bool IsVertical { get; set; }
        public int Position { get; set; }
        public int Start { get; set; }
        public int End { get; set; }
        public string Label { get; set; }
    }

    public class SnapResult
    {
        public int X { get; set; }
        public int Y { get; set; }
        public bool SnappedX { get; set; }
        public bool SnappedY { get; set; }
        public bool IsValid { get; set; }
        public string InvalidReason { get; set; }
        public List<SnapGuide> Guides { get; set; }

        // Initializes the collection used to display alignment guides during snapping.
        public SnapResult()
        {
            Guides = new List<SnapGuide>();
        }
    }

    public class ConnectionEdge
    {
        public int Id { get; set; }
        public int FromShapeId { get; set; }
        public int ToShapeId { get; set; }
        public Point A { get; set; }
        public Point B { get; set; }
        public string FromCardinality { get; set; } // "", "1", "M", "N"
        public string ToCardinality { get; set; }   // "", "1", "M", "N"
        public bool IsTotalParticipation { get; set; } // double line vs single line
        public bool IsManual { get; set; }

        // Creates an independent copy of this connection for undo snapshots.
        public ConnectionEdge Clone()
        {
            return new ConnectionEdge
            {
                Id = this.Id,
                FromShapeId = this.FromShapeId,
                ToShapeId = this.ToShapeId,
                A = this.A,
                B = this.B,
                FromCardinality = this.FromCardinality,
                ToCardinality = this.ToCardinality,
                IsTotalParticipation = this.IsTotalParticipation,
                IsManual = this.IsManual
            };
        }
    }
}
