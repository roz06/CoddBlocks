using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace CoddBlock
{
    public class MainForm : Form
    {
        private readonly BlueprintEngine _engine;
        private readonly List<ToolboxItem> _toolboxItems;
        private readonly List<BlueprintLevel> _levels;
        private readonly Timer _animTimer;
        private readonly LevelProgress _levelProgress;

        private AppScreen _screen = AppScreen.Welcome;
        private UiLayout _layout;
        private WelcomeLayout _welcomeLayout;
        private LevelSelectLayout _levelSelectLayout;
        private DragVisualState _drag;
        private LinkDragState _linkDrag;
        private string _draggingNameWord;
        private bool _linkModeActive;
        private Point _dragGrabOffset;
        private Point _hoverPos;
        private float _pulsePhase;
        private float _flowPhase;
        private float _zoom = 1.0f;
        private float _zoomTarget = 1.0f;
        private float _screenFade;
        private AppScreen _shownScreen;
        private float _uiScale = 1.0f;

        // Initializes the game engine, curriculum, layouts, and animation timer.
        public MainForm()
        {
            Text = "CODDBLOCK // ERD BLUEPRINT";
            float dpi;
            using (Graphics g = CreateGraphics()) dpi = g.DpiX / 96f;
            Rectangle work = Screen.PrimaryScreen.WorkingArea;
            ClientSize = new Size(
                Math.Min((int)(1060 * dpi), work.Width - 16),
                Math.Min((int)(660 * dpi), work.Height - 40));
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(26, 62, 232);
            KeyPreview = true;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer,
                true);
            UpdateStyles();

            _engine = new BlueprintEngine(ClientSize.Width, ClientSize.Height);
            _levels = LevelData.GetAllLevels();
            _levelProgress = new LevelProgress(_levels.Count);
            _toolboxItems = _engine.GetToolboxItems();
            SyncLayout(true);

            SetFullScreen(true);

            _animTimer = new Timer();
            _animTimer.Interval = 16;
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();
        }

        // Layouts and hit tests use logical units; this maps mouse input into them.
        private MouseEventArgs ToLogical(MouseEventArgs e)
        {
            return new MouseEventArgs(e.Button, e.Clicks,
                (int)(e.X / _uiScale), (int)(e.Y / _uiScale), e.Delta);
        }

        // Recomputes screen layouts and updates the engine's canvas and UI bounds.
        private void SyncLayout(bool fitToViewport)
        {
            _uiScale = Math.Max(1f, Math.Min(ClientSize.Width / 1060f, ClientSize.Height / 660f));
            Size view = new Size((int)(ClientSize.Width / _uiScale), (int)(ClientSize.Height / _uiScale));
            _engine.CanvasWidth = view.Width;
            _engine.CanvasHeight = view.Height;
            _engine.ViewScale = _zoom;
            _layout = Renderer.ComputeLayout(view.Width, view.Height, _engine);
            if (_zoom > _layout.MaxZoom || (fitToViewport && _zoom > _layout.FitZoom))
            {
                _zoom = Math.Min(_layout.MaxZoom, fitToViewport ? _layout.FitZoom : _layout.MaxZoom);
                _engine.ViewScale = _zoom;
                _zoomTarget = _zoom;
                _layout = Renderer.ComputeLayout(view.Width, view.Height, _engine);
            }
            _engine.PlayOrigin = _layout.PlayOrigin;
            _welcomeLayout = WelcomeRenderer.ComputeLayout(view.Width, view.Height);
            _levelSelectLayout = WelcomeRenderer.ComputeLevelSelectLayout(
                view.Width, view.Height, _levels);
            _engine.SetUiExclusionZones(new Rectangle[]
            {
                _layout.TopHudRect,
                _layout.ToolboxRect,
                _layout.NameBankRect,
                _layout.InstructionRect,
                _layout.BtnZoomOut,
                _layout.BtnZoomIn,
                new Rectangle(0, 0, _layout.BoardRect.Left, view.Height),
                new Rectangle(_layout.BoardRect.Right, 0,
                    Math.Max(0, view.Width - _layout.BoardRect.Right), view.Height),
                new Rectangle(_layout.BoardRect.Left, 0, _layout.BoardRect.Width, _layout.BoardRect.Top),
                new Rectangle(_layout.BoardRect.Left, _layout.BoardRect.Bottom, _layout.BoardRect.Width,
                    Math.Max(0, view.Height - _layout.BoardRect.Bottom))
            });
        }

        // Switches between borderless full screen and a normal resizable window.
        private void SetFullScreen(bool on)
        {
            WelcomeRenderer.IsFullScreen = on;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = on ? FormBorderStyle.None : FormBorderStyle.Sizable;
            if (on) WindowState = FormWindowState.Maximized;
            SyncLayout(true);
            Invalidate();
        }

        // Refreshes all responsive layouts after the window changes size.
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_engine != null)
            {
                SyncLayout(true);
                Invalidate();
            }
        }

        // Advances visual animations, records completed levels, and requests a redraw.
        private void OnAnimTick(object sender, EventArgs e)
        {
            _pulsePhase += 0.03f;
            if (_zoom != _zoomTarget)
            {
                _zoom += (_zoomTarget - _zoom) * 0.25f;
                if (Math.Abs(_zoomTarget - _zoom) < 0.005f) _zoom = _zoomTarget;
                SyncLayout(false);
            }
            _flowPhase += 0.012f;
            if (_flowPhase >= 1.0f) _flowPhase -= 1.0f;
            UpdateLevelProgress();
            for (int i = 0; i < _engine.Shapes.Count; i++)
            {
                PlacedShape s = _engine.Shapes[i];
                if (s.DropAnimProgress < 1.0f)
                {
                    s.DropAnimProgress = Math.Min(1.0f, s.DropAnimProgress + 0.08f);
                }
            }
            Invalidate();
        }

        // Draws the active welcome, settings, level-selection, or gameplay screen.
        protected override void OnPaint(PaintEventArgs e)
        {
            DrawScreen(e);
            if (_screen == AppScreen.Playing)
            {
                e.Graphics.ResetTransform();
                e.Graphics.ScaleTransform(_uiScale, _uiScale);
                Guide.Draw(e.Graphics, _layout, _engine, _hoverPos);
            }

            // Each newly opened screen fades in from the blueprint color.
            if (_screen != _shownScreen)
            {
                _shownScreen = _screen;
                _screenFade = 1f;
            }
            if (_screenFade > 0.01f)
            {
                using (SolidBrush veil = new SolidBrush(Color.FromArgb((int)(255 * _screenFade), 38, 66, 176)))
                {
                    e.Graphics.FillRectangle(veil, 0, 0, _engine.CanvasWidth, _engine.CanvasHeight);
                }
                _screenFade *= 0.78f;
                Invalidate();
            }
        }

        // Draws the current screen beneath any transition.
        private void DrawScreen(PaintEventArgs e)
        {
            e.Graphics.ScaleTransform(_uiScale, _uiScale);
            if (_screen == AppScreen.Welcome || _screen == AppScreen.Settings)
            {
                WelcomeRenderer.Render(
                    e.Graphics, _welcomeLayout, _engine, _screen == AppScreen.Settings,
                    _hoverPos, _pulsePhase, _levelProgress.HighestUnlockedIndex);
                return;
            }
            if (_screen == AppScreen.LevelSelect)
            {
                WelcomeRenderer.RenderLevelSelect(
                    e.Graphics,
                    _levelSelectLayout,
                    _levels,
                    _levelProgress.HighestUnlockedIndex,
                    _levelProgress.HighestCompletedIndex,
                    _engine.Mode == GameMode.Sandbox,
                    _hoverPos);
                return;
            }
            Renderer.RenderAll(e.Graphics, _layout, _engine, _toolboxItems, _drag, _linkDrag,
                _linkModeActive, _hoverPos, _zoom, _flowPhase, _draggingNameWord);
        }

        // Updates hover state and continuously refreshes any active drag operation.
        protected override void OnMouseMove(MouseEventArgs e)
        {
            e = ToLogical(e);
            base.OnMouseMove(e);
            _hoverPos = e.Location;

            if (_screen == AppScreen.Playing)
            {
                if (_linkDrag != null && _linkDrag.IsLinking)
                {
                    UpdateLinkDragState(e.Location);
                    Invalidate();
                    return;
                }
                if (_drag != null && _drag.IsDragging)
                {
                    UpdateDragState(e.Location);
                    Invalidate();
                    return;
                }
            }

            UpdateHoverCursor(e.Location);
            Invalidate();
        }

        // Handles clicks, screen navigation, toolbox actions, and starting shape/link drags.
        protected override void OnMouseDown(MouseEventArgs e)
        {
            e = ToLogical(e);
            base.OnMouseDown(e);
            if (_screen == AppScreen.Playing && e.Button == MouseButtons.Left && Guide.Click(e.Location))
            {
                Invalidate();
                return;
            }
            _hoverPos = e.Location;

            if (_screen == AppScreen.Playing && e.Button == MouseButtons.Right)
            {
                if (_drag != null && _drag.IsDragging)
                {
                    RotateActiveDrag();
                    Invalidate();
                    return;
                }

                if (_linkDrag != null && _linkDrag.IsLinking)
                {
                    _linkDrag = null;
                    Invalidate();
                    return;
                }

                if (IsOpenBlueprintPoint(e.Location))
                {
                    Point worldPt = ScreenToWorld(e.Location);
                    PlacedShape hit = _engine.HitTestShape(worldPt);
                    if (hit != null)
                    {
                        _engine.RemoveShape(hit.Id);
                        Invalidate();
                        return;
                    }

                    int part;
                    ConnectionEdge hitLink = _engine.HitTestLink(worldPt, out part);
                    if (hitLink != null)
                    {
                        if (hitLink.IsManual)
                            _engine.RemoveLink(hitLink.Id);
                        else
                            _engine.ToggleLinkParticipation(hitLink.Id);
                        Invalidate();
                        return;
                    }
                }
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            if (_screen == AppScreen.Playing)
            {
                for (int i = 0; i < _engine.CurrentLevel.NameWords.Count; i++)
                {
                    NameWord word = _engine.CurrentLevel.NameWords[i];
                    if (word.HitBounds.Contains(e.Location) && _engine.IsNameWordAvailable(word.Text))
                    {
                        _draggingNameWord = word.Text;
                        Invalidate();
                        return;
                    }
                }
            }

            if (_screen == AppScreen.LevelSelect)
            {
                if (_levelSelectLayout.BtnBack.Contains(e.Location))
                {
                    _screen = AppScreen.Welcome;
                    Invalidate();
                    return;
                }

                for (int i = 0; i < _levelSelectLayout.LevelCardRects.Length; i++)
                {
                    if (_levelSelectLayout.LevelCardRects[i].Contains(e.Location))
                    {
                        if (CanEnterLevel(i))
                        {
                            _engine.LoadLevel(i);
                            _screen = AppScreen.Playing;
                        }
                        Invalidate();
                        return;
                    }
                }
                return;
            }

            if (_screen == AppScreen.Welcome)
            {
                if (_welcomeLayout.BtnPlayNow.Contains(e.Location))
                {
                    _screen = AppScreen.LevelSelect;
                    Invalidate();
                    return;
                }
                if (_welcomeLayout.BtnSettings.Contains(e.Location))
                {
                    _screen = AppScreen.Settings;
                    Invalidate();
                    return;
                }
                if (_welcomeLayout.BtnExit.Contains(e.Location))
                {
                    Close();
                    return;
                }
                return;
            }

            if (_screen == AppScreen.Settings)
            {
                if (_welcomeLayout.BtnSetMode.Contains(e.Location))
                {
                    ToggleGameMode();
                    Invalidate();
                    return;
                }
                if (_welcomeLayout.BtnSetSnap.Contains(e.Location))
                {
                    CycleSnapMode();
                    Invalidate();
                    return;
                }
                if (_welcomeLayout.BtnSetPrevLvl.Contains(e.Location))
                {
                    int prev = _engine.CurrentLevelIndex - 1;
                    if (_engine.Mode == GameMode.Sandbox)
                    {
                        if (prev < 0) prev = _levels.Count - 1;
                        _engine.LoadLevel(prev);
                    }
                    else if (prev >= 0)
                    {
                        _engine.LoadLevel(prev);
                    }
                    Invalidate();
                    return;
                }
                if (_welcomeLayout.BtnSetNextLvl.Contains(e.Location))
                {
                    int next = _engine.CurrentLevelIndex + 1;
                    if (_engine.Mode == GameMode.Sandbox)
                    {
                        next %= _levels.Count;
                        _engine.LoadLevel(next);
                    }
                    else if (CanEnterLevel(next))
                    {
                        _engine.LoadLevel(next);
                    }
                    Invalidate();
                    return;
                }
                if (_welcomeLayout.BtnSetWindow.Contains(e.Location))
                {
                    SetFullScreen(!WelcomeRenderer.IsFullScreen);
                    return;
                }
                if (_welcomeLayout.BtnSetBack.Contains(e.Location) || !_welcomeLayout.SettingsCardRect.Contains(e.Location))
                {
                    _screen = AppScreen.Welcome;
                    Invalidate();
                    return;
                }
                return;
            }

            if (_layout.BtnZoomOut.Contains(e.Location))
            {
                ChangeZoom(-0.1f);
                return;
            }
            if (_layout.BtnZoomIn.Contains(e.Location))
            {
                ChangeZoom(0.1f);
                return;
            }

            // 1. Level Complete Banner Buttons
            if (_engine.Mode == GameMode.Challenge && _engine.LevelCompleted)
            {
                UpdateLevelProgress();
                if (_layout.BtnBannerReplay.Contains(e.Location))
                {
                    _engine.LoadLevel(_engine.CurrentLevelIndex);
                    Invalidate();
                    return;
                }
                if (_layout.BtnBannerNext.Contains(e.Location))
                {
                    int next = _engine.CurrentLevelIndex + 1;
                    if (CanEnterLevel(next))
                    {
                        _engine.LoadLevel(next);
                        Invalidate();
                    }
                    else if (next >= _levels.Count)
                    {
                        _engine.LoadLevel(_engine.CurrentLevelIndex);
                        Invalidate();
                    }
                    return;
                }
            }

            // 2. Top HUD Controls
            if (_layout.BtnModeToggle.Contains(e.Location))
            {
                ToggleGameMode();
                Invalidate();
                return;
            }
            if (_engine.Mode == GameMode.Challenge && _layout.BtnPrevLevel.Contains(e.Location))
            {
                int prev = _engine.CurrentLevelIndex - 1;
                if (prev >= 0)
                {
                    _engine.LoadLevel(prev);
                    Invalidate();
                }
                return;
            }
            if (_engine.Mode == GameMode.Challenge && _layout.BtnNextLevel.Contains(e.Location))
            {
                int next = _engine.CurrentLevelIndex + 1;
                if (CanEnterLevel(next))
                {
                    _engine.LoadLevel(next);
                    Invalidate();
                }
                return;
            }
            if (_layout.BtnUndo.Contains(e.Location))
            {
                _engine.Undo();
                Invalidate();
                return;
            }
            if (_layout.BtnReset.Contains(e.Location))
            {
                if (_engine.Mode == GameMode.Challenge)
                    _engine.LoadLevel(_engine.CurrentLevelIndex);
                else
                    _engine.ClearAll();
                Invalidate();
                return;
            }

            // 3. Toolbox Controls
            if (_layout.BtnSnapMode.Contains(e.Location))
            {
                CycleSnapMode();
                Invalidate();
                return;
            }

            if (_engine.SelectedLinkId.HasValue)
            {
                int linkId = _engine.SelectedLinkId.Value;
                if (_layout.BtnLinkCardA.Contains(e.Location))
                {
                    _engine.CycleLinkCardinality(linkId, true);
                    Invalidate();
                    return;
                }
                if (_layout.BtnLinkCardB.Contains(e.Location))
                {
                    _engine.CycleLinkCardinality(linkId, false);
                    Invalidate();
                    return;
                }
                if (_layout.BtnLinkPart.Contains(e.Location))
                {
                    _engine.ToggleLinkParticipation(linkId);
                    Invalidate();
                    return;
                }
                if (_layout.BtnLinkDel.Contains(e.Location))
                {
                    ConnectionEdge lnk = _engine.FindLink(linkId);
                    if (lnk != null && lnk.IsManual) _engine.RemoveLink(linkId);
                    Invalidate();
                    return;
                }
            }
            else
            {
                if (_layout.BtnRotate.Contains(e.Location) && _engine.SelectedShapeId.HasValue)
                {
                    _engine.RotateShape(_engine.SelectedShapeId.Value);
                    Invalidate();
                    return;
                }
                if (_layout.BtnLinkMode.Contains(e.Location))
                {
                    _linkModeActive = !_linkModeActive;
                    Invalidate();
                    return;
                }
                if (_layout.BtnDelete.Contains(e.Location) && _engine.SelectedShapeId.HasValue)
                {
                    _engine.RemoveShape(_engine.SelectedShapeId.Value);
                    Invalidate();
                    return;
                }
            }

            // 4. Drag from Toolbox Shape Cards
            for (int i = 0; i < _toolboxItems.Count; i++)
            {
                ToolboxItem item = _toolboxItems[i];
                if (item.HitBounds.Contains(e.Location))
                {
                    if (!_engine.CanSpawnFromToolbox(item.Kind))
                    {
                        return;
                    }
                    _linkModeActive = false;
                    _engine.SelectedLinkId = null;
                    Size defSize = BlueprintEngine.GetDefaultSize(item.Kind);
                    _drag = new DragVisualState
                    {
                        IsDragging = true,
                        FromToolbox = true,
                        MovingShapeId = null,
                        Kind = item.Kind,
                        Width = defSize.Width,
                        Height = defSize.Height,
                        RotationDeg = 0,
                        CursorScreenPos = e.Location
                    };
                    _dragGrabOffset = new Point(defSize.Width / 2, defSize.Height / 2);
                    UpdateDragState(e.Location);
                    Cursor = Cursors.SizeAll;
                    Invalidate();
                    return;
                }
            }

            // 5. Blueprint Interaction: Shapes & Relationship Links
            if (IsOpenBlueprintPoint(e.Location))
            {
                Point worldPt = ScreenToWorld(e.Location);

                // First check link cardinality/body click when not in Shift+Link drag start on a shape
                PlacedShape hitShape = _engine.HitTestShape(worldPt);
                if (hitShape != null)
                {
                    _engine.SelectedShapeId = hitShape.Id;
                    _engine.SelectedLinkId = null;

                    bool startLink = _linkModeActive || ((ModifierKeys & Keys.Shift) == Keys.Shift);
                    if (startLink)
                    {
                        _linkDrag = new LinkDragState
                        {
                            IsLinking = true,
                            FromShapeId = hitShape.Id,
                            StartWorldPos = hitShape.Center,
                            CursorWorldPos = worldPt,
                            HoverTargetShapeId = null
                        };
                        Cursor = Cursors.Cross;
                        Invalidate();
                        return;
                    }

                    _drag = new DragVisualState
                    {
                        IsDragging = true,
                        FromToolbox = false,
                        MovingShapeId = hitShape.Id,
                        Kind = hitShape.Kind,
                        Width = hitShape.Width,
                        Height = hitShape.Height,
                        RotationDeg = hitShape.RotationDeg,
                        CursorScreenPos = e.Location
                    };
                    _dragGrabOffset = new Point(worldPt.X - hitShape.X, worldPt.Y - hitShape.Y);
                    UpdateDragState(e.Location);
                    Cursor = Cursors.SizeAll;
                    Invalidate();
                    return;
                }

                int linkPart;
                ConnectionEdge hitLink = _engine.HitTestLink(worldPt, out linkPart);
                if (hitLink != null)
                {
                    _engine.SelectedShapeId = null;
                    bool wasAlreadySelected = _engine.SelectedLinkId.HasValue && _engine.SelectedLinkId.Value == hitLink.Id;
                    _engine.SelectedLinkId = hitLink.Id;

                    if (linkPart == 0)
                    {
                        _engine.CycleLinkCardinality(hitLink.Id, true);
                    }
                    else if (linkPart == 2)
                    {
                        _engine.CycleLinkCardinality(hitLink.Id, false);
                    }
                    else if (wasAlreadySelected)
                    {
                        _engine.ToggleLinkParticipation(hitLink.Id);
                    }
                    Invalidate();
                    return;
                }

                _engine.SelectedShapeId = null;
                _engine.SelectedLinkId = null;
                Invalidate();
            }
        }

        // Completes a link or shape drag and commits its valid final action.
        protected override void OnMouseUp(MouseEventArgs e)
        {
            e = ToLogical(e);
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            if (!string.IsNullOrEmpty(_draggingNameWord))
            {
                if (IsOpenBlueprintPoint(e.Location))
                {
                    PlacedShape target = _engine.HitTestShape(ScreenToWorld(e.Location));
                    if (target != null)
                    {
                        _engine.AssignNameWord(target.Id, _draggingNameWord);
                    }
                }
                _draggingNameWord = null;
                UpdateHoverCursor(e.Location);
                Invalidate();
                return;
            }

            if (_linkDrag != null && _linkDrag.IsLinking)
            {
                UpdateLinkDragState(e.Location);
                if (_linkDrag.HoverTargetShapeId.HasValue)
                {
                    _engine.AddManualLink(_linkDrag.FromShapeId, _linkDrag.HoverTargetShapeId.Value);
                }
                _linkDrag = null;
                UpdateHoverCursor(e.Location);
                Invalidate();
                return;
            }

            if (_drag == null || !_drag.IsDragging) return;

            UpdateDragState(e.Location);

            if (!_drag.FromToolbox && _drag.OverToolboxDelete && _drag.MovingShapeId.HasValue)
            {
                _engine.RemoveShape(_drag.MovingShapeId.Value);
            }
            else if (_drag.OverBlueprint && _drag.Snap != null && _drag.Snap.IsValid)
            {
                if (_drag.FromToolbox)
                {
                    _engine.PlaceNewShape(_drag.Kind, _drag.Snap.X, _drag.Snap.Y,
                        _drag.Width, _drag.Height, _drag.RotationDeg);
                }
                else if (_drag.MovingShapeId.HasValue)
                {
                    _engine.MoveShape(_drag.MovingShapeId.Value, _drag.Snap.X, _drag.Snap.Y);
                }
            }

            _drag = null;
            UpdateHoverCursor(e.Location);
            Invalidate();
        }

        // Maps keyboard shortcuts to navigation, editing, snapping, undo, and reset actions.
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (_screen == AppScreen.Welcome)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    _screen = AppScreen.LevelSelect;
                    Invalidate();
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    Close();
                }
                return;
            }

            if (_screen == AppScreen.LevelSelect)
            {
                if (e.KeyCode == Keys.Escape)
                {
                    _screen = AppScreen.Welcome;
                    Invalidate();
                }
                else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
                {
                    int levelIndex = CanEnterLevel(_engine.CurrentLevelIndex)
                        ? _engine.CurrentLevelIndex
                        : _levelProgress.HighestUnlockedIndex;
                    _engine.LoadLevel(levelIndex);
                    _screen = AppScreen.Playing;
                    Invalidate();
                }
                return;
            }

            if (_screen == AppScreen.Settings)
            {
                if (e.KeyCode == Keys.Escape || e.KeyCode == Keys.Enter)
                {
                    _screen = AppScreen.Welcome;
                    Invalidate();
                }
                return;
            }

            if (e.KeyCode == Keys.R && !e.Control)
            {
                if (_drag != null && _drag.IsDragging)
                {
                    RotateActiveDrag();
                    Invalidate();
                    return;
                }
                if (_engine.SelectedShapeId.HasValue)
                {
                    _engine.RotateShape(_engine.SelectedShapeId.Value);
                    Invalidate();
                    return;
                }
            }

            else if (e.KeyCode == Keys.L)
            {
                _linkModeActive = !_linkModeActive;
                Invalidate();
            }
            else if (e.KeyCode == Keys.T)
            {
                if (_engine.SelectedLinkId.HasValue)
                {
                    _engine.ToggleLinkParticipation(_engine.SelectedLinkId.Value);
                    Invalidate();
                }
            }
            else if (e.KeyCode == Keys.G)
            {
                CycleSnapMode();
                Invalidate();
            }
            else if (e.KeyCode == Keys.Delete || e.KeyCode == Keys.Back)
            {
                if (_engine.SelectedLinkId.HasValue)
                {
                    ConnectionEdge lnk = _engine.FindLink(_engine.SelectedLinkId.Value);
                    if (lnk != null && lnk.IsManual)
                    {
                        _engine.RemoveLink(lnk.Id);
                        Invalidate();
                    }
                }
                else if (_engine.SelectedShapeId.HasValue)
                {
                    _engine.RemoveShape(_engine.SelectedShapeId.Value);
                    Invalidate();
                }
            }
            else if (e.Control && e.KeyCode == Keys.Z)
            {
                _engine.Undo();
                Invalidate();
            }
            else if (e.Control && e.KeyCode == Keys.R)
            {
                if (_engine.Mode == GameMode.Challenge)
                    _engine.LoadLevel(_engine.CurrentLevelIndex);
                else
                    _engine.ClearAll();
                Invalidate();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                if (!string.IsNullOrEmpty(_draggingNameWord))
                {
                    _draggingNameWord = null;
                }
                else if (_linkDrag != null && _linkDrag.IsLinking)
                {
                    _linkDrag = null;
                    Cursor = Cursors.Default;
                }
                else if (_drag != null && _drag.IsDragging)
                {
                    _drag = null;
                    Cursor = Cursors.Default;
                }
                else if (_linkModeActive)
                {
                    _linkModeActive = false;
                }
                else
                {
                    _screen = AppScreen.Welcome;
                }
                Invalidate();
            }
        }

        // Returns whether a screen point is on the canvas rather than a fixed control.
        private bool IsOpenBlueprintPoint(Point pt)
        {
            return _layout.CanvasRect.Contains(pt)
                && !_layout.TopHudRect.Contains(pt)
                && !_layout.ToolboxRect.Contains(pt)
                && !_layout.NameBankRect.Contains(pt)
                && !_layout.InstructionRect.Contains(pt)
                && !_layout.BtnZoomOut.Contains(pt)
                && !_layout.BtnZoomIn.Contains(pt)
                && _layout.BoardRect.Contains(pt);
        }

        // Updates progression and checks whether a level may be entered.
        private bool CanEnterLevel(int levelIndex)
        {
            UpdateLevelProgress();
            return _engine.Mode == GameMode.Sandbox || _levelProgress.IsUnlocked(levelIndex);
        }

        // Records the current challenge level once its diagram is complete.
        private void UpdateLevelProgress()
        {
            if (_engine.Mode == GameMode.Challenge && _engine.LevelCompleted)
            {
                _levelProgress.RecordCompletion(_engine.CurrentLevelIndex);
            }
        }

        // Switches between challenge and sandbox and restores the highest unlocked lesson if needed.
        private void ToggleGameMode()
        {
            GameMode newMode = _engine.Mode == GameMode.Challenge ? GameMode.Sandbox : GameMode.Challenge;
            _engine.SetMode(newMode);
            if (newMode == GameMode.Challenge && !_levelProgress.IsUnlocked(_engine.CurrentLevelIndex))
            {
                _engine.LoadLevel(_levelProgress.HighestUnlockedIndex);
            }
        }

        // Converts window coordinates into zoom-adjusted diagram coordinates.
        private Point ScreenToWorld(Point screenPt)
        {
            return new Point(
                (int)Math.Round((screenPt.X - _layout.PlayOrigin.X) / _zoom),
                (int)Math.Round((screenPt.Y - _layout.PlayOrigin.Y) / _zoom));
        }

        // Changes zoom within its supported range and redraws the canvas.
        private void ChangeZoom(float amount)
        {
            _zoomTarget = Math.Max(0.45f, Math.Min(_layout.MaxZoom, (float)Math.Round(_zoomTarget + amount, 1)));
            Invalidate();
        }

        // Rotates the shape currently being dragged and recalculates its preview.
        private void RotateActiveDrag()
        {
            if (_drag == null) return;
            int tmp = _drag.Width;
            _drag.Width = _drag.Height;
            _drag.Height = tmp;
            _drag.RotationDeg = (_drag.RotationDeg + 90) % 360;
            _dragGrabOffset = new Point(_drag.Width / 2, _drag.Height / 2);
            UpdateDragState(_drag.CursorScreenPos);
        }

        // Advances through grid-and-align, grid-only, and free placement modes.
        private void CycleSnapMode()
        {
            if (_engine.Snap == SnapMode.GridAndAlign) _engine.Snap = SnapMode.GridOnly;
            else if (_engine.Snap == SnapMode.GridOnly) _engine.Snap = SnapMode.Free;
            else _engine.Snap = SnapMode.GridAndAlign;
        }

        // Updates the prospective target while the user is dragging a relationship link.
        private void UpdateLinkDragState(Point screenPos)
        {
            Point worldPos = ScreenToWorld(screenPos);
            _linkDrag.CursorWorldPos = worldPos;
            PlacedShape target = _engine.HitTestShape(worldPos);
            if (target != null && target.Id != _linkDrag.FromShapeId)
                _linkDrag.HoverTargetShapeId = target.Id;
            else
                _linkDrag.HoverTargetShapeId = null;
        }

        // Calculates the current shape-drag location, snap result, and drop-zone state.
        private void UpdateDragState(Point screenPos)
        {
            _drag.CursorScreenPos = screenPos;
            _drag.OverToolboxDelete = !_drag.FromToolbox && _layout.ToolboxRect.Contains(screenPos);
            _drag.OverBlueprint = !_drag.OverToolboxDelete
                && !_layout.TopHudRect.Contains(screenPos)
                && !_layout.ToolboxRect.Contains(screenPos)
                && !_layout.NameBankRect.Contains(screenPos)
                && !_layout.InstructionRect.Contains(screenPos)
                && !_layout.BtnZoomOut.Contains(screenPos)
                && !_layout.BtnZoomIn.Contains(screenPos)
                && _layout.BoardRect.Contains(screenPos);

            if (_drag.OverBlueprint)
            {
                Point worldCursor = ScreenToWorld(screenPos);
                int rawX = worldCursor.X - _dragGrabOffset.X;
                int rawY = worldCursor.Y - _dragGrabOffset.Y;
                _drag.Snap = _engine.ComputeSnap(
                    _drag.Kind,
                    rawX,
                    rawY,
                    _drag.Width,
                    _drag.Height,
                    _drag.MovingShapeId);
            }
            else
            {
                _drag.Snap = null;
            }
        }

        // Chooses a pointer cursor appropriate to the screen element under the mouse.
        private void UpdateHoverCursor(Point screenPos)
        {
            if (_screen == AppScreen.Welcome)
            {
                if (_welcomeLayout.BtnPlayNow.Contains(screenPos) ||
                    _welcomeLayout.BtnSettings.Contains(screenPos) ||
                    _welcomeLayout.BtnExit.Contains(screenPos))
                {
                    Cursor = Cursors.Hand;
                }
                else
                {
                    Cursor = Cursors.Default;
                }
                return;
            }

            if (_screen == AppScreen.Playing &&
                (_layout.BtnZoomOut.Contains(screenPos) || _layout.BtnZoomIn.Contains(screenPos)))
            {
                Cursor = Cursors.Hand;
                return;
            }

            if (_screen == AppScreen.Playing)
            {
                for (int i = 0; i < _engine.CurrentLevel.NameWords.Count; i++)
                {
                    NameWord word = _engine.CurrentLevel.NameWords[i];
                    if (word.HitBounds.Contains(screenPos) && _engine.IsNameWordAvailable(word.Text))
                    {
                        Cursor = Cursors.Hand;
                        return;
                    }
                }
            }

            if (_screen == AppScreen.LevelSelect)
            {
                bool overUnlockedLevel = false;
                for (int i = 0; i < _levelSelectLayout.LevelCardRects.Length; i++)
                {
                    if (CanEnterLevel(i) && _levelSelectLayout.LevelCardRects[i].Contains(screenPos))
                    {
                        overUnlockedLevel = true;
                        break;
                    }
                }
                Cursor = _levelSelectLayout.BtnBack.Contains(screenPos) || overUnlockedLevel
                    ? Cursors.Hand
                    : Cursors.Default;
                return;
            }

            if (_screen == AppScreen.Settings)
            {
                bool canGoPrevious = _engine.Mode == GameMode.Sandbox || _engine.CurrentLevelIndex > 0;
                bool canGoNext = _engine.Mode == GameMode.Sandbox || CanEnterLevel(_engine.CurrentLevelIndex + 1);
                if (_welcomeLayout.BtnSetMode.Contains(screenPos) ||
                    _welcomeLayout.BtnSetSnap.Contains(screenPos) ||
                    (canGoPrevious && _welcomeLayout.BtnSetPrevLvl.Contains(screenPos)) ||
                    (canGoNext && _welcomeLayout.BtnSetNextLvl.Contains(screenPos)) ||
                    _welcomeLayout.BtnSetBack.Contains(screenPos))
                {
                    Cursor = Cursors.Hand;
                }
                else
                {
                    Cursor = Cursors.Default;
                }
                return;
            }

            if (IsOpenBlueprintPoint(screenPos))
            {
                Point worldPt = ScreenToWorld(screenPos);
                PlacedShape hit = _engine.HitTestShape(worldPt);
                if (hit != null)
                {
                    Cursor = _linkModeActive ? Cursors.Cross : Cursors.Hand;
                    return;
                }
                int part;
                if (_engine.HitTestLink(worldPt, out part) != null)
                {
                    Cursor = Cursors.Hand;
                    return;
                }
                Cursor = Cursors.Cross;
                return;
            }

            for (int i = 0; i < _toolboxItems.Count; i++)
            {
                if (_toolboxItems[i].HitBounds.Contains(screenPos) && _engine.CanSpawnFromToolbox(_toolboxItems[i].Kind))
                {
                    Cursor = Cursors.Hand;
                    return;
                }
            }

            Cursor = Cursors.Default;
        }

        // Stops and releases the animation timer when the form is disposed.
        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}