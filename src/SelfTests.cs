using System;
using System.Collections.Generic;
using System.Drawing;

namespace CoddBlock
{
    public static class SelfTests
    {
        // Runs the complete self-test suite and returns a process exit code.
        public static int RunAll()
        {
            TestGridAndAlignSnap();
            TestDiagramPlacementAndUiPanelBlocking();
            TestRotationAndUndo();
            TestTypedWordBankAssignments();
            TestErdRelationshipLinksAndCardinality();
            TestDiagramValidation();
            TestResponsiveLayouts();
            TestZoomPlacementValidation();
            TestLevelProgression();
            TestCurriculumStages();
            TestAllCurriculumLevelsSolvable();
            Console.WriteLine("ALL CODDBLOCK SELF-TESTS PASSED.");
            return 0;
        }

        // Throws an exception with the supplied message when a test condition fails.
        private static void Assert(bool cond, string msg)
        {
            if (!cond)
            {
                throw new Exception("Assertion failed: " + msg);
            }
        }

        // Creates an engine and layout configured like the standard test window.
        private static BlueprintEngine CreateTestEngine()
        {
            BlueprintEngine engine = new BlueprintEngine(1060, 660);
            UiLayout layout = Renderer.ComputeLayout(1060, 660, engine);
            engine.ViewScale = layout.FitZoom;
            layout = Renderer.ComputeLayout(1060, 660, engine);
            engine.PlayOrigin = layout.PlayOrigin;
            engine.SetUiExclusionZones(new Rectangle[]
            {
                layout.TopHudRect,
                layout.ToolboxRect,
                layout.NameBankRect,
                layout.InstructionRect,
                layout.BtnZoomOut,
                layout.BtnZoomIn,
                new Rectangle(0, 0, layout.BoardRect.Left, 660),
                new Rectangle(layout.BoardRect.Right, 0, 1060 - layout.BoardRect.Right, 660),
                new Rectangle(layout.BoardRect.Left, 0, layout.BoardRect.Width, layout.BoardRect.Top),
                new Rectangle(layout.BoardRect.Left, layout.BoardRect.Bottom, layout.BoardRect.Width,
                    660 - layout.BoardRect.Bottom)
            });
            return engine;
        }

        // Checks grid snapping and magnetic alignment against an existing shape.
        private static void TestGridAndAlignSnap()
        {
            BlueprintEngine engine = CreateTestEngine();
            engine.SetMode(GameMode.Sandbox);

            SnapResult r1 = engine.ComputeSnap(ShapeKind.Rectangle, 113, 149, 80, 40, null);
            Assert(r1.X == 120 && r1.Y == 140, "Expected 20px grid snap to (120, 140)");
            Assert(r1.IsValid, "Expected valid placement on open blueprint");

            PlacedShape first = engine.PlaceNewShape(ShapeKind.Rectangle, r1.X, r1.Y, 80, 40, 0);
            Assert(first != null, "Failed to place first shape");

            SnapResult r2 = engine.ComputeSnap(ShapeKind.MultiValuedAttribute, 126, 200, 80, 40, null);
            Assert(r2.X == 120, "Expected magnetic alignment snap to X=120");
            Assert(r2.Guides.Count >= 1, "Expected alignment guide when aligned with existing shape");
        }

        // Verifies canvas bounds, UI-panel blocking, and overlap checks for placements.
        private static void TestDiagramPlacementAndUiPanelBlocking()
        {
            BlueprintEngine engine = CreateTestEngine();
            engine.LoadLevel(3);

            // Dropping over left Toolbox in screen coords (world X = 80 - PlayOrigin.X) must block
            SnapResult uiSnap = engine.ComputeSnap(ShapeKind.Rectangle, 80 - engine.PlayOrigin.X, 200 - engine.PlayOrigin.Y, 80, 40, null);
            Assert(!uiSnap.IsValid && uiSnap.InvalidReason == "UI PANEL", "Expected UI panel block");

            UiLayout layout = Renderer.ComputeLayout(1060, 660, engine);
            Point bankCenter = new Point(layout.NameBankRect.Left + layout.NameBankRect.Width / 2,
                layout.NameBankRect.Top + layout.NameBankRect.Height / 2);
            Rectangle bankCandidate = new Rectangle(
                (int)Math.Round((bankCenter.X - engine.PlayOrigin.X) / engine.ViewScale),
                (int)Math.Round((bankCenter.Y - engine.PlayOrigin.Y) / engine.ViewScale),
                40, 30);
            string reason;
            Assert(!engine.ValidateRect(bankCandidate, null, out reason) && reason == "UI PANEL",
                "The naming word bank must be excluded from symbol placement");

            Point instructionCenter = new Point(layout.InstructionRect.Left + layout.InstructionRect.Width / 2,
                layout.InstructionRect.Top + layout.InstructionRect.Height / 2);
            Rectangle instructionCandidate = new Rectangle(
                (int)Math.Round((instructionCenter.X - engine.PlayOrigin.X) / engine.ViewScale),
                (int)Math.Round((instructionCenter.Y - engine.PlayOrigin.Y) / engine.ViewScale),
                40, 30);
            Assert(!engine.ValidateRect(instructionCandidate, null, out reason) && reason == "UI PANEL",
                "The instruction panel must be excluded from symbol placement");

            SnapResult openSnap = engine.ComputeSnap(ShapeKind.Rectangle, 240, 120, 80, 40, null);
            Assert(openSnap.IsValid, "The diagram canvas should not contain route hazards or fixed slots");

            PlacedShape p = engine.PlaceNewShape(ShapeKind.Rectangle, openSnap.X, openSnap.Y, 80, 40, 0);
            Assert(p != null, "Expected placement to succeed");

            SnapResult overlapSnap = engine.ComputeSnap(ShapeKind.WeakEntity, 240, 120, 80, 40, null);
            Assert(!overlapSnap.IsValid && overlapSnap.InvalidReason == "OVERLAPS SHAPE", "Expected shape overlap block");
        }

        // Verifies shape rotation and that undo restores the prior dimensions.
        private static void TestRotationAndUndo()
        {
            BlueprintEngine engine = CreateTestEngine();
            engine.SetMode(GameMode.Sandbox);

            PlacedShape s = engine.PlaceNewShape(ShapeKind.WeakEntity, 140, 100, 80, 40, 0);
            Assert(s != null, "Place failed");
            Assert(engine.RotateShape(s.Id), "Rotate failed");
            Assert(s.Width == 40 && s.Height == 80 && s.RotationDeg == 90, "Expected 40x80 at 90 deg");

            Assert(engine.Undo(), "Undo rotation failed");
            PlacedShape afterUndo = engine.FindShape(s.Id);
            Assert(afterUndo != null && afterUndo.Width == 80 && afterUndo.Height == 40, "Expected 80x40 after undo");
        }

        // Checks manual ER links, default cardinality, participation, hit-testing, and undo.
        private static void TestErdRelationshipLinksAndCardinality()
        {
            BlueprintEngine engine = CreateTestEngine();
            engine.SetMode(GameMode.Sandbox);

            // Place Entity and distant Relationship (gap of 80px)
            PlacedShape ent = engine.PlaceNewShape(ShapeKind.Rectangle, 40, 140, 80, 40, 0);
            PlacedShape rel = engine.PlaceNewShape(ShapeKind.Diamond, 200, 120, 80, 80, 0);
            Assert(ent != null && rel != null, "Failed to place shapes for link test");

            ConnectionEdge link = engine.AddManualLink(ent.Id, rel.Id);
            Assert(link != null && link.IsManual, "Manual link creation failed");
            Assert(link.FromCardinality == "1" && link.ToCardinality == "M", "Expected default 1:M cardinality between Entity and Relation");
            Assert(!link.IsTotalParticipation, "Expected partial participation by default for strong Entity");
            Assert(!engine.LevelCompleted, "A single link is not a completed ER diagram");

            // Cycle cardinality: 1 -> M -> N -> ""
            Assert(engine.CycleLinkCardinality(link.Id, true), "Cycle FromCardinality failed");
            Assert(link.FromCardinality == "M", "Expected M");
            Assert(engine.CycleLinkCardinality(link.Id, true), "Cycle 2 failed");
            Assert(link.FromCardinality == "N", "Expected N");

            // Toggle Total Participation (double line)
            Assert(engine.ToggleLinkParticipation(link.Id), "Toggle participation failed");
            Assert(link.IsTotalParticipation, "Expected Total Participation = true");

            // HitTestLink on midpoint
            int part;
            ConnectionEdge hit = engine.HitTestLink(new Point(160, 160), out part);
            Assert(hit != null && hit.Id == link.Id && part == 1, "Expected HitTestLink to hit center of manual link");

            // Undo removes link
            Assert(engine.Undo(), "Undo participation failed");
            Assert(!engine.FindLink(link.Id).IsTotalParticipation, "Expected participation reverted by undo");
        }

        // Checks diagram validation messages and acceptance of a valid weak-entity model.
        private static void TestDiagramValidation()
        {
            BlueprintEngine engine = CreateTestEngine();
            engine.LoadLevel(0);
            Assert(!engine.LevelCompleted && engine.CompletionMessage.StartsWith("ADD "),
                "A new challenge should explain which diagram symbols are missing");

            List<PlacedShape> entities;
            List<PlacedShape> relationships;
            List<PlacedShape> attributes;
            PlaceRequiredNamedShapes(engine, out entities, out relationships, out attributes);

            Assert(engine.CompletionMessage.StartsWith("CONNECT CUSTOMER TO SELLS"),
                "A complete label set must still require the specified semantic links");
            Assert(engine.AddManualLink(entities[0].Id, entities[1].Id) != null,
                "Test should create a direct entity-to-entity link");
            Assert(!engine.LevelCompleted && engine.CompletionMessage.StartsWith("LINK ENTITIES THROUGH"),
                "ER diagrams should connect entities through relationships");

            BlueprintEngine extraLinkEngine = CreateTestEngine();
            extraLinkEngine.LoadLevel(0);
            BuildValidDiagram(extraLinkEngine);
            PlacedShape customer = FindShapeByLabel(extraLinkEngine, "CUSTOMER");
            PlacedShape contains = FindShapeByLabel(extraLinkEngine, "CONTAINS");
            Assert(extraLinkEngine.AddManualLink(customer.Id, contains.Id) != null,
                "Test should create a structurally valid but unexpected link");
            Assert(!extraLinkEngine.LevelCompleted &&
                   extraLinkEngine.CompletionMessage.StartsWith("REMOVE THE UNEXPECTED LINK"),
                "A structurally valid link must still match the required semantic pair");

            BlueprintEngine weakEntityEngine = CreateTestEngine();
            weakEntityEngine.LoadLevel(4);
            BuildValidDiagram(weakEntityEngine);
            Assert(weakEntityEngine.LevelCompleted,
                "A complete weak-entity diagram should pass validation: " + weakEntityEngine.CompletionMessage);

            BlueprintEngine cardinalityEngine = CreateTestEngine();
            cardinalityEngine.LoadLevel(1);
            BuildValidDiagram(cardinalityEngine);
            RequiredConnection cardinalityRequirement = cardinalityEngine.CurrentLevel.RequiredConnections[0];
            PlacedShape firstCardinalityShape = FindShapeByLabel(cardinalityEngine, cardinalityRequirement.FirstWord);
            PlacedShape secondCardinalityShape = FindShapeByLabel(cardinalityEngine, cardinalityRequirement.SecondWord);
            ConnectionEdge cardinalityLink = null;
            for (int i = 0; i < cardinalityEngine.Connections.Count; i++)
            {
                ConnectionEdge candidate = cardinalityEngine.Connections[i];
                if ((candidate.FromShapeId == firstCardinalityShape.Id &&
                     candidate.ToShapeId == secondCardinalityShape.Id) ||
                    (candidate.FromShapeId == secondCardinalityShape.Id &&
                     candidate.ToShapeId == firstCardinalityShape.Id))
                {
                    cardinalityLink = candidate;
                    break;
                }
            }
            Assert(cardinalityLink != null, "The cardinality test needs a required entity-relationship link");
            string wrongCardinality = cardinalityRequirement.ExpectedFirstCardinality == "1" ? "M" : "1";
            if (cardinalityLink.FromShapeId == firstCardinalityShape.Id)
            {
                cardinalityLink.FromCardinality = wrongCardinality;
            }
            else
            {
                cardinalityLink.ToCardinality = wrongCardinality;
            }
            cardinalityEngine.EvaluateBlueprint();
            Assert(!cardinalityEngine.LevelCompleted &&
                   cardinalityEngine.CompletionMessage.StartsWith(
                       "SET " + cardinalityRequirement.FirstWord + " CARDINALITY TO " +
                       cardinalityRequirement.ExpectedFirstCardinality),
                "A required link with the wrong endpoint cardinality must not complete the level");

            ConnectionEdge identifyingLink = null;
            for (int i = 0; i < weakEntityEngine.Connections.Count; i++)
            {
                ConnectionEdge link = weakEntityEngine.Connections[i];
                PlacedShape from = weakEntityEngine.FindShape(link.FromShapeId);
                PlacedShape to = weakEntityEngine.FindShape(link.ToShapeId);
                if ((from.Kind == ShapeKind.WeakEntity && to.Kind == ShapeKind.IdentifyingRelationship) ||
                    (to.Kind == ShapeKind.WeakEntity && from.Kind == ShapeKind.IdentifyingRelationship))
                {
                    identifyingLink = link;
                    break;
                }
            }
            Assert(identifyingLink != null, "The weak-entity solution should contain an identifying link");
            Assert(weakEntityEngine.ToggleLinkParticipation(identifyingLink.Id),
                "Could not toggle identifying-link participation");
            Assert(!weakEntityEngine.LevelCompleted &&
                   weakEntityEngine.CompletionMessage.StartsWith("USE TOTAL PARTICIPATION"),
                "Weak-entity identifying links should require total participation");
        }

        // Checks that the main layouts remain usable at supported window sizes.
        private static void TestResponsiveLayouts()
        {
            int[][] sizes = new int[][]
            {
                new int[] { 760, 520 },
                new int[] { 1060, 660 },
                new int[] { 1600, 900 }
            };

            BlueprintEngine engine = new BlueprintEngine(1060, 660);
            for (int i = 0; i < sizes.Length; i++)
            {
                int w = sizes[i][0];
                int h = sizes[i][1];
                UiLayout ui = Renderer.ComputeLayout(w, h, engine);
                engine.ViewScale = ui.FitZoom;
                ui = Renderer.ComputeLayout(w, h, engine);
                Assert(ui.TopHudRect.Bottom < ui.ToolboxRect.Top, "HUD and Toolbox must not overlap");
                Assert(ui.ToolboxRect.Bottom <= h, "Toolbox must fit inside window height");
                Assert(ui.NameBankRect.Bottom <= h, "The naming word bank must fit inside the window");
                Assert(!ui.ToolboxRect.IntersectsWith(ui.NameBankRect), "The word bank must sit below the toolbox");
                Assert(ui.InstructionRect.Right <= w, "The instruction panel must fit inside the window");
                Assert(!ui.BoardRect.IntersectsWith(ui.InstructionRect), "The board must not overlap instructions");
                Assert(ui.ToolboxRect.Width <= 200, "Toolbox should stay slim");
                Assert(ui.BtnZoomOut.Right <= w && ui.BtnZoomIn.Right <= w, "Zoom controls must fit inside the window");
                Assert(!ui.ToolboxRect.IntersectsWith(ui.BtnZoomOut) && !ui.ToolboxRect.IntersectsWith(ui.BtnZoomIn),
                    "Zoom controls must not overlap the toolbox");
                Assert(ui.PlayOrigin.X > ui.ToolboxRect.Right, "PlayOrigin must clear right edge of Toolbox");
                Assert(ui.FitZoom >= 0.45f && ui.MaxZoom == 2f,
                    "The board should fit initially while retaining zoom controls");

                WelcomeLayout wl = WelcomeRenderer.ComputeLayout(w, h);
                Assert(wl.BtnExit.Bottom < wl.FooterY, "Welcome buttons must stay above footer");
                Assert(wl.FigX > wl.BtnPlayNow.Right, "Welcome figure must not overlap menu buttons");

                List<BlueprintLevel> curriculum = LevelData.GetAllLevels();
                LevelSelectLayout levels = WelcomeRenderer.ComputeLevelSelectLayout(w, h, curriculum);
                Assert(levels.BtnBack.Right <= w && levels.BtnBack.Bottom <= h, "Level select back button must fit");
                Assert(levels.CategoryRects.Length == 5, "Level select should show one category for each proficiency");
                Assert(levels.LevelCardRects.Length == curriculum.Count, "Every level should have a menu card");
                for (int cardIndex = 0; cardIndex < levels.LevelCardRects.Length; cardIndex++)
                {
                    Rectangle card = levels.LevelCardRects[cardIndex];
                    Assert(card.Width > 0 && card.Height > 0, "Level cards must have a visible size");
                    Assert(card.Right <= w && card.Bottom + 4 <= h, "Level cards and shadows must fit the window");
                    for (int categoryIndex = 0; categoryIndex < levels.CategoryRects.Length; categoryIndex++)
                    {
                        Assert(!card.IntersectsWith(levels.CategoryRects[categoryIndex]),
                            "Level cards must not overlap proficiency labels");
                    }
                }
            }
        }

        // Verifies placement validation still respects UI panels when the canvas is zoomed.
        private static void TestZoomPlacementValidation()
        {
            BlueprintEngine engine = CreateTestEngine();
            engine.ViewScale = 1.5f;
            engine.SetUiExclusionZones(new Rectangle[]
            {
                new Rectangle(engine.PlayOrigin.X + 110, engine.PlayOrigin.Y + 100, 8, 8)
            });

            string reason;
            bool valid = engine.ValidateRect(new Rectangle(60, 60, 40, 40), null, out reason);
            Assert(!valid && reason == "UI PANEL", "Zoomed shapes should respect scaled UI exclusion zones");
        }

        // Checks that completing a level unlocks only the next level in sequence.
        private static void TestLevelProgression()
        {
            LevelProgress progress = new LevelProgress(11);
            Assert(progress.IsUnlocked(0), "First level should start unlocked");
            Assert(!progress.IsUnlocked(1), "Later levels should start locked");
            Assert(!progress.RecordCompletion(2), "Completing a locked level must not advance progression");

            Assert(progress.RecordCompletion(0), "Completing the first unlocked level should be recorded");
            Assert(progress.IsUnlocked(1) && !progress.IsUnlocked(2), "Completing a level should unlock only its successor");
            Assert(progress.HighestCompletedIndex == 0, "Progress should record completed levels");
            Assert(progress.RecordCompletion(1), "Completing the second level should be recorded");
            Assert(progress.IsUnlocked(2), "Completing the second level should unlock the third");
            Assert(progress.HighestCompletedIndex == 1, "Progress should advance the completion marker");
            Assert(!progress.IsUnlocked(-1) && !progress.IsUnlocked(11), "Out-of-range levels must remain unavailable");
        }

        // Verifies focused levels are organized into five ordered proficiency groups.
        private static void TestCurriculumStages()
        {
            List<BlueprintLevel> levels = LevelData.GetAllLevels();
            string[] expectedStages = { "NOVICE", "APPRENTICE", "ADEPT", "EXPERT", "MASTER" };
            int[] expectedLevelCounts = { 3, 2, 2, 2, 2 };
            Assert(levels.Count == 11, "The learning path should contain eleven focused levels");

            int stageIndex = 0;
            int levelsInStage = 0;
            for (int i = 0; i < levels.Count; i++)
            {
                Assert(levels[i].Index == i, "Level indices should match their progression order");
                if (i == 0 || levels[i].Stage != levels[i - 1].Stage)
                {
                    if (i > 0)
                    {
                        Assert(levelsInStage == expectedLevelCounts[stageIndex],
                            "Each proficiency should contain its planned focused levels");
                        stageIndex++;
                    }
                    levelsInStage = 0;
                    Assert(stageIndex < expectedStages.Length && levels[i].Stage == expectedStages[stageIndex],
                        "Proficiency groups should follow the intended learning order");
                }
                levelsInStage++;
                Assert(!string.IsNullOrEmpty(levels[i].LearningFocus), "Each stage should explain its learning focus");
                Assert(!string.IsNullOrEmpty(levels[i].Milestone), "Each stage should define a milestone");
                Assert(levels[i].RequiredShapeCounts.Count == 7, "Each stage should specify all ERD symbol counts");
            }
            Assert(levelsInStage == expectedLevelCounts[stageIndex],
                "The final proficiency should contain its planned focused levels");
            for (int i = 0; i < 7; i++)
            {
                Assert(levels[0].GetRequiredCount((ShapeKind)i) > 0,
                    "The introductory lesson should include every ERD symbol type");
            }
            for (int levelIndex = 0; levelIndex < levels.Count; levelIndex++)
            {
                int requiredWordCount = 0;
                for (int kindIndex = 0; kindIndex < 7; kindIndex++)
                {
                    requiredWordCount += levels[levelIndex].GetRequiredCount((ShapeKind)kindIndex);
                }
                Assert(levels[levelIndex].NameWords.Count == requiredWordCount,
                    "Level " + (levelIndex + 1) + " must provide one naming word per required symbol (" +
                    levels[levelIndex].NameWords.Count + " words, " + requiredWordCount + " shapes)");
                Assert(levels[levelIndex].RequiredConnections.Count > 0,
                    "Each level must list its required semantic connections");
                for (int linkIndex = 0; linkIndex < levels[levelIndex].RequiredConnections.Count; linkIndex++)
                {
                    RequiredConnection link = levels[levelIndex].RequiredConnections[linkIndex];
                    Assert(HasNameWord(levels[levelIndex], link.FirstWord) &&
                           HasNameWord(levels[levelIndex], link.SecondWord),
                        "Every required connection must reference an available word-bank label");

                    NameWord first = FindNameWord(levels[levelIndex], link.FirstWord);
                    NameWord second = FindNameWord(levels[levelIndex], link.SecondWord);
                    bool entityRelationship =
                        ((first.Kind == ShapeKind.Rectangle || first.Kind == ShapeKind.WeakEntity) &&
                         (second.Kind == ShapeKind.Diamond || second.Kind == ShapeKind.IdentifyingRelationship)) ||
                        ((second.Kind == ShapeKind.Rectangle || second.Kind == ShapeKind.WeakEntity) &&
                         (first.Kind == ShapeKind.Diamond || first.Kind == ShapeKind.IdentifyingRelationship));
                    if (entityRelationship)
                    {
                        Assert(IsSupportedCardinality(link.ExpectedFirstCardinality) &&
                               IsSupportedCardinality(link.ExpectedSecondCardinality),
                            "Every required entity-relationship link must define both expected cardinalities");
                    }
                    else
                    {
                        Assert(string.IsNullOrEmpty(link.ExpectedFirstCardinality) &&
                               string.IsNullOrEmpty(link.ExpectedSecondCardinality),
                            "Non-entity-relationship links must not define cardinalities");
                    }
                }
            }
        }

        // Checks that names are restricted to unused words of the matching symbol category.
        private static void TestTypedWordBankAssignments()
        {
            BlueprintEngine engine = CreateTestEngine();
            engine.SetMode(GameMode.Sandbox);
            PlacedShape entity = engine.PlaceNewShape(ShapeKind.Rectangle, 20, 20, 80, 40, 0);
            PlacedShape secondEntity = engine.PlaceNewShape(ShapeKind.Rectangle, 120, 20, 80, 40, 0);
            Assert(entity != null && secondEntity != null, "Could not create symbols for word-bank test");
            Assert(!engine.AssignNameWord(entity.Id, "SELLS"),
                "A relationship verb must not label an entity");
            Assert(engine.AssignNameWord(entity.Id, "CUSTOMER"),
                "A matching unused entity word should be assignable");
            Assert(!engine.AssignNameWord(secondEntity.Id, "CUSTOMER"),
                "A naming word must not be assigned to more than one symbol");
        }

        // Builds a valid diagram for every curriculum level and verifies each can be completed.
        private static void TestAllCurriculumLevelsSolvable()
        {
            BlueprintEngine engine = CreateTestEngine();
            for (int levelIndex = 0; levelIndex < LevelData.GetAllLevels().Count; levelIndex++)
            {
                engine.LoadLevel(levelIndex);
                BuildValidDiagram(engine);
                Assert(engine.LevelCompleted,
                    "Level " + (levelIndex + 1) + " should complete with a valid labeled ER diagram: " + engine.CompletionMessage);
            }
        }

        // Constructs a complete labeled diagram, including required weak-entity links.
        private static void BuildValidDiagram(BlueprintEngine engine)
        {
            List<PlacedShape> entities;
            List<PlacedShape> relationships;
            List<PlacedShape> attributes;
            PlaceRequiredNamedShapes(engine, out entities, out relationships, out attributes);

            for (int i = 0; i < engine.CurrentLevel.RequiredConnections.Count; i++)
            {
                RequiredConnection required = engine.CurrentLevel.RequiredConnections[i];
                PlacedShape first = FindShapeByLabel(engine, required.FirstWord);
                PlacedShape second = FindShapeByLabel(engine, required.SecondWord);
                Assert(first != null && second != null, "A required link must reference assigned naming words");
                ConnectionEdge link = engine.AddManualLink(second.Id, first.Id);
                Assert(link != null,
                    "Could not create required semantic link " + required.FirstWord + " - " + required.SecondWord);
                if (!string.IsNullOrEmpty(required.ExpectedFirstCardinality))
                {
                    bool firstIsFrom = link.FromShapeId == first.Id;
                    link.FromCardinality = firstIsFrom
                        ? required.ExpectedFirstCardinality
                        : required.ExpectedSecondCardinality;
                    link.ToCardinality = firstIsFrom
                        ? required.ExpectedSecondCardinality
                        : required.ExpectedFirstCardinality;
                }
            }
            engine.EvaluateBlueprint();
        }

        // Finds a placed symbol by its assigned word-bank label.
        private static PlacedShape FindShapeByLabel(BlueprintEngine engine, string label)
        {
            for (int i = 0; i < engine.Shapes.Count; i++)
            {
                if (engine.Shapes[i].Label == label) return engine.Shapes[i];
            }
            return null;
        }

        // Checks whether a level's word bank includes the requested label.
        private static bool HasNameWord(BlueprintLevel level, string label)
        {
            for (int i = 0; i < level.NameWords.Count; i++)
            {
                if (level.NameWords[i].Text == label) return true;
            }
            return false;
        }

        private static NameWord FindNameWord(BlueprintLevel level, string label)
        {
            for (int i = 0; i < level.NameWords.Count; i++)
            {
                if (level.NameWords[i].Text == label) return level.NameWords[i];
            }
            return null;
        }

        private static bool IsSupportedCardinality(string cardinality)
        {
            return cardinality == "1" || cardinality == "M" || cardinality == "N";
        }

        // Places and names all required symbols, grouping them by ERD role for test setup.
        private static void PlaceRequiredNamedShapes(
            BlueprintEngine engine,
            out List<PlacedShape> entities,
            out List<PlacedShape> relationships,
            out List<PlacedShape> attributes)
        {
            entities = new List<PlacedShape>();
            relationships = new List<PlacedShape>();
            attributes = new List<PlacedShape>();
            int positionIndex = 0;
            for (int i = 0; i < engine.CurrentLevel.NameWords.Count; i++)
            {
                NameWord word = engine.CurrentLevel.NameWords[i];
                Size size = BlueprintEngine.GetDefaultSize(word.Kind);
                int x = 20 + (positionIndex % 5) * 100;
                int y = 20 + (positionIndex / 5) * 90;
                PlacedShape shape = engine.PlaceNewShape(word.Kind, x, y, size.Width, size.Height, 0);
                Assert(shape != null, "Expected required " + word.Kind + " symbol to fit on the diagram canvas");
                Assert(engine.AssignNameWord(shape.Id, word.Text),
                    "Could not assign word-bank label " + word.Text);

                if (word.Kind == ShapeKind.Rectangle || word.Kind == ShapeKind.WeakEntity)
                {
                    entities.Add(shape);
                }
                else if (word.Kind == ShapeKind.Diamond || word.Kind == ShapeKind.IdentifyingRelationship)
                {
                    relationships.Add(shape);
                }
                else
                {
                    attributes.Add(shape);
                }
                positionIndex++;
            }
        }
    }
}