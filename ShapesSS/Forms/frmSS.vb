'--------------------------------------------------------------------------------------------------
' ShapesSS: frmSS.vb
'    © 2026 Remus Rigo
'       v1.0.20261118
'--------------------------------------------------------------------------------------------------

Imports ShapesSS.API

Public Class frmSS

#Region "Data"

   ' window / preview
   Private ReadOnly _screenBounds As Rectangle        ' the monitor this form must cover (preview: the parent's client area)
   Private ReadOnly _previewHandle As IntPtr = IntPtr.Zero
   Private mouseStart As Point? = Nothing             ' Nothing until the first MouseMove

   Private shapeType As Shapes                        ' which shape was picked (Circle, Square, ...)
   Private movementType As Movement                   ' how the shape moves (Bounce, Wave, Spiral)

   Private s As Shape                                 ' the selected shape (Circle, Square, ...)

   ' Shape properties
   Private ptCenter As Point                          ' current center of the moving shape
   Private radius As Integer                          ' current size: every shape fits inside the square of side 2 * radius
   Private velocity As Point                          ' current speed (pixels per tick) in X and Y directions
   Private TrailLength As Integer                      ' number of previous centers to keep for the trail (from settings)
   Private stepDown As Integer = 1                    ' reduce size by this many pixels for each older shape in the trail

   Private Const SpeedScale As Integer = 4            ' settings speed 1-10 -> 4-40 pixels per tick (5 -> 20)
   Private speed As Double                            ' pixels per tick along the path (Spiral)

   ' Wave: the shape moves left/right like Bounce, while Y follows a sine curve
   Private waveAngle As Double                        ' current position on the sine curve, in radians
   Private waveStep As Double                         ' how much waveAngle grows per tick
   Private waveAmplitude As Double                    ' how far (pixels) the shape goes above/below the middle line
   Private Const WavesPerScreen As Double = 2         ' full up-down waves seen across the screen width

   ' Spiral: the shape circles around the screen center while moving away from it, then back in
   Private spiralAngle As Double                      ' current angle around the center, in radians
   Private spiralDistance As Double                   ' current distance from the screen center, in pixels
   Private spiralMax As Double                        ' largest distance that keeps the shape on screen
   Private spiralDirection As Integer = 1             ' +1 = moving outwards, -1 = moving inwards
   Private spiralTurn As Integer = 1                  ' +1 = clockwise, -1 = counterclockwise
   Private Const SpiralLoops As Double = 6            ' loops from the center to the edge

   ' common data
   Private rnd As New Random()
   Private history As New List(Of Point)              ' previous centers (oldest first)
   Private hue As Double                              ' current hue, 0 to 360
   Private hueHistory As New List(Of Double)          ' one hue per saved center

   Private ReadOnly Property IsPreview As Boolean
      Get
         Return _previewHandle <> IntPtr.Zero
      End Get
   End Property

#End Region

#Region "Constructors"

   Public Sub New()
      Me.New(Screen.PrimaryScreen.Bounds)
   End Sub

   Public Sub New(bounds As Rectangle)
      InitializeComponent()
      _screenBounds = bounds
      ' border style and scaling must be set BEFORE the bounds: changing FormBorderStyle later keeps the
      ' ClientSize and shrinks the window, leaving an uncovered strip at the bottom/right of the screen
      Me.AutoScaleMode = AutoScaleMode.None
      Me.FormBorderStyle = FormBorderStyle.None
      Me.StartPosition = FormStartPosition.Manual
      Me.WindowState = FormWindowState.Normal
      Me.ShowInTaskbar = False                     ' set before the handle exists: changing it later recreates the window
      Me.Bounds = bounds
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' Preview constructor: draw inside the small monitor of the Screen Saver Settings dialog
   Public Sub New(previewHandle As IntPtr)
      Me.New(PreviewRect(previewHandle))
      _previewHandle = previewHandle
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' CreateParams: in preview mode the window is created directly as a child of the preview monitor
   Protected Overrides ReadOnly Property CreateParams As CreateParams
      Get
         Dim cp As CreateParams = MyBase.CreateParams
         If IsPreview Then
            cp.Parent = _previewHandle
            cp.Style = (cp.Style And Not WS_POPUP) Or WS_CHILD
            cp.X = 0
            cp.Y = 0
            cp.Width = _screenBounds.Width
            cp.Height = _screenBounds.Height
         End If
         Return cp
      End Get
   End Property

   Private Shared Function PreviewRect(hWnd As IntPtr) As Rectangle
      Dim r As RECT
      GetClientRect(hWnd, r)
      Return New Rectangle(0, 0, r.Right - r.Left, r.Bottom - r.Top)
   End Function

#End Region

#Region "Form lifecycle"

   '-----------------------------------------------------------------------------------------------
   ' frmSS: Load
   Private Sub frmSS_Load(sender As Object, e As EventArgs) Handles MyBase.Load
      With Me
         .BackColor = Color.Black
         .DoubleBuffered = True
         .KeyPreview = True
      End With

      If IsPreview Then
         ' WinForms may park the child window under its own hidden window: attach it to the preview monitor
         ' (no TopMost and no hidden cursor in preview mode)
         SetParent(Me.Handle, _previewHandle)
         Me.Bounds = PreviewRect(_previewHandle)
         Return
      End If

#If Not DEBUG Then
      Me.TopMost = True
#End If
      Me.Bounds = _screenBounds                  ' re-apply in case anything resized the window
      Cursor.Hide()
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmSS: Shown
   Private Sub frmSS_Shown(sender As Object, e As EventArgs) Handles MyBase.Shown
      Dim w As Integer = Me.ClientSize.Width
      Dim h As Integer = Me.ClientSize.Height

      ' random radius that fits on this screen (Max=ScreenHeight/10)
      Dim maxR As Integer = Math.Min(h / 10, Math.Min(w, h) \ 2 - 1)
      radius = rnd.Next(Math.Min(20, maxR), maxR + 1)

      ' Set a random start position fully inside the screen
      ptCenter = New Point(rnd.Next(radius, w - radius), rnd.Next(radius, h - radius))

      ' Set a random shape
      Dim all = [Enum].GetValues(GetType(Shapes))
      shapeType = CType(all.GetValue(rnd.Next(all.Length)), Shapes)

      Select Case shapeType
         Case Shapes.Circle : s = New Circle(ptCenter, radius)
         Case Shapes.Square : s = New Square(ptCenter, radius)
         Case Shapes.Triangle : s = New Triangle(ptCenter, radius)
         Case Shapes.Diamond : s = New Diamond(ptCenter, radius)
         Case Shapes.Pentagon : s = New Pentagon(ptCenter, radius)
         Case Shapes.Hexagon : s = New Hexagon(ptCenter, radius)
         Case Shapes.Octagon : s = New Octagon(ptCenter, radius)
         Case Shapes.Star : s = New Star(ptCenter, radius)
         Case Shapes.Heart : s = New Heart(ptCenter, radius)
         Case Shapes.MickeyMouse : s = New MickeyMouse(ptCenter, radius)
         Case Else : s = New Circle(ptCenter, radius)  ' safety net for a shape added to the enum but not here
      End Select

      ' settings
      TrailLength = cfg.TrailLength
      Dim baseSpeed As Integer = cfg.Speed * SpeedScale

      ' random speed around the configured speed (never 0)
      velocity = New Point(RandomSpeed(rnd, baseSpeed), RandomSpeed(rnd, baseSpeed))
      speed = baseSpeed

      ' Set a random movement
      Dim moves = [Enum].GetValues(GetType(Movement))
      movementType = CType(moves.GetValue(rnd.Next(moves.Length)), Movement)

      Select Case movementType
         Case Movement.Wave
            ' highest wave that keeps the shape on screen (90%, so it does not touch the edges)
            waveAmplitude = Math.Max(0, h / 2 - radius) * 0.9
            ' one full wave (2 * PI radians) every (w / WavesPerScreen) pixels moved horizontally
            waveStep = 2 * Math.PI * Math.Abs(velocity.X) / (w / WavesPerScreen)
            waveAngle = rnd.NextDouble() * 2 * Math.PI       ' random start point on the wave

         Case Movement.Spiral
            spiralMax = Math.Max(1, Math.Min(w, h) / 2 - radius)
            spiralDistance = rnd.NextDouble() * spiralMax     ' random start distance
            spiralAngle = rnd.NextDouble() * 2 * Math.PI      ' random start angle
            spiralDirection = If(rnd.Next(2) = 0, 1, -1)
            spiralTurn = If(rnd.Next(2) = 0, 1, -1)
      End Select

      history.Clear()
      hue = rnd.Next(360)                        ' random starting color
      hueHistory.Clear()

      tmr.Interval = 80
      tmr.Enabled = True
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmSS: DpiChanged
   ' One form per monitor. With mixed scaling (e.g. 100% + 150%) WinForms would rescale/move the window
   ' and leave gaps. Cancel that and keep covering exactly this form's monitor.
   Private Sub frmSS_DpiChanged(sender As Object, e As DpiChangedEventArgs) Handles MyBase.DpiChanged
      If IsPreview Then Return
      e.Cancel = True
      Me.Bounds = _screenBounds
   End Sub

#End Region

#Region "Animation"

   '-----------------------------------------------------------------------------------------------
   ' tmr: Tick
   ' update the points and request a repaint
   Private Sub tmr_Tick(sender As Object, e As EventArgs) Handles tmr.Tick
      ' preview: exit when the Screen Saver Settings dialog closes or switches to another screensaver
      If IsPreview AndAlso Not IsWindow(_previewHandle) Then
         Me.Close()
         Return
      End If

      Dim w As Integer = Me.ClientSize.Width
      Dim h As Integer = Me.ClientSize.Height

      Select Case movementType
         Case Movement.Bounce : CalculateBounce(w, h)
         Case Movement.Wave : CalculateWave(w, h)
         Case Movement.Spiral : CalculateSpiral(w, h)
      End Select

      history.Add(ptCenter)                                'save the current center in the history (Point is copied)
      hue = (hue + 2) Mod 360                              'increment hue for the next shape
      hueHistory.Add(hue)                                  'save the current hue in the history
      If history.Count > TrailLength Then
         history.RemoveAt(0)                               'remove the oldest center from the history
         hueHistory.RemoveAt(0)                            'remove the oldest hue from the history
      End If

      Me.Invalidate()                                      'request a repaint of the form
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' CalculateBounce: move in straight lines, bouncing off all four edges
   Private Sub CalculateBounce(w As Integer, h As Integer)
      ptCenter.X += velocity.X
      ptCenter.Y += velocity.Y

      ' bounce on left/right edges
      If ptCenter.X - radius < 0 Then
         ptCenter.X = radius
         velocity.X = -velocity.X
      ElseIf ptCenter.X + radius > w - 1 Then
         ptCenter.X = w - 1 - radius
         velocity.X = -velocity.X
      End If

      ' bounce on top/bottom edges
      If ptCenter.Y - radius < 0 Then
         ptCenter.Y = radius
         velocity.Y = -velocity.Y
      ElseIf ptCenter.Y + radius > h - 1 Then
         ptCenter.Y = h - 1 - radius
         velocity.Y = -velocity.Y
      End If
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' CalculateWave: X moves like Bounce (left/right), Y follows a sine wave around the middle line
   '
   '    Sin(angle) goes smoothly  0 -> 1 -> 0 -> -1 -> 0  while angle goes 0 -> 2*PI (one full wave)
   '    Y = middle + amplitude * Sin(angle)  moves the shape between  middle - amplitude  and  middle + amplitude
   '    angle grows a little every tick, so the shape keeps going up and down
   Private Sub CalculateWave(w As Integer, h As Integer)
      ptCenter.X += velocity.X

      ' bounce on left/right edges
      If ptCenter.X - radius < 0 Then
         ptCenter.X = radius
         velocity.X = -velocity.X
      ElseIf ptCenter.X + radius > w - 1 Then
         ptCenter.X = w - 1 - radius
         velocity.X = -velocity.X
      End If

      waveAngle += waveStep
      If waveAngle > 2 * Math.PI Then waveAngle -= 2 * Math.PI    ' keep the number small (same point on the wave)

      ptCenter.Y = CInt(h / 2 + waveAmplitude * Math.Sin(waveAngle))
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' MoveSpiral: circle around the screen center while slowly moving away from it, then back in
   '
   '    a point on a circle:  X = centerX + distance * Cos(angle)
   '                          Y = centerY + distance * Sin(angle)
   '    growing the angle moves the shape around the circle,
   '    growing the distance at the same time turns the circle into a spiral
   '
   '    angle step : moving 'speed' pixels along a circle of radius 'distance' takes speed / distance radians,
   '                 so the shape moves at the same speed near the center and near the edges
   '    distance   : grows by spiralMax / SpiralLoops each full turn (2 * PI radians), so the loops are evenly spaced
   Private Sub CalculateSpiral(w As Integer, h As Integer)
      ' angle step, limited near the center (distance ~ 0 would give a huge step)
      Dim angleStep As Double = Math.Min(0.3, speed / Math.Max(1, spiralDistance))
      spiralAngle += spiralTurn * angleStep
      If Math.Abs(spiralAngle) > 2 * Math.PI Then spiralAngle -= spiralTurn * 2 * Math.PI

      ' move outwards / inwards by the part of a loop we just turned
      spiralDistance += spiralDirection * (spiralMax / SpiralLoops) * angleStep / (2 * Math.PI)

      ' turn around at the edge and at the center
      If spiralDistance >= spiralMax Then
         spiralDistance = spiralMax
         spiralDirection = -1
      ElseIf spiralDistance <= 0 Then
         spiralDistance = 0
         spiralDirection = 1
      End If

      ptCenter.X = CInt(w / 2 + spiralDistance * Math.Cos(spiralAngle))
      ptCenter.Y = CInt(h / 2 + spiralDistance * Math.Sin(spiralAngle))
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmSS: Paint
   Private Sub frmSS_Paint(sender As Object, e As PaintEventArgs) Handles MyBase.Paint
      e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias

      For i As Integer = 0 To history.Count - 1
         Dim age As Integer = history.Count - 1 - i          ' 0 = newest

         ' brightness: 100% (newest) down to 10% (oldest possible)
         Dim bright As Double = 1 - 0.9 * age / Math.Max(1, TrailLength - 1)

         ' size shrinks by stepDown for each older shape (newest = full radius)
         Dim r As Integer = radius - age * stepDown
         If r <= 0 Then Continue For                         ' too old: shrunk to nothing

         Using p As New Pen(ColorFromHsv(hueHistory(i), 1, bright), 1)
            s.Outline(e.Graphics, p, history(i), r)          ' calls the Outline of the selected shape
         End Using
      Next
   End Sub

#End Region

#Region "exit on key/mouse"

   '-----------------------------------------------------------------------------------------------
   ' frmSS: KeyDown
   Private Sub frmSS_KeyDown(sender As Object, e As KeyEventArgs) Handles MyBase.KeyDown
      If IsPreview Then Return
      Me.Close()
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmSS: MouseDown
   Private Sub frmSS_MouseDown(sender As Object, e As MouseEventArgs) Handles MyBase.MouseDown
      If IsPreview Then Return
      Me.Close()
   End Sub

   '-----------------------------------------------------------------------------------------------
   ' frmSS: MouseMove
   Private Sub frmSS_MouseMove(sender As Object, e As MouseEventArgs) Handles MyBase.MouseMove
      If IsPreview Then Return

      ' remember the first position
      If Not mouseStart.HasValue Then
         mouseStart = e.Location
         Return
      End If

      ' exit if the mouse moved more than 4 pixels
      Dim start As Point = mouseStart.Value
      If Math.Abs(e.X - start.X) > 4 OrElse Math.Abs(e.Y - start.Y) > 4 Then
         Me.Close()
      End If
   End Sub

#End Region

#Region "Form end"

   '-----------------------------------------------------------------------------------------------
   ' frmSS: FormClosed
   Private Sub frmSS_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
      tmr.Enabled = False
      Cursor.Show()
      s?.Dispose()                                    ' s is Nothing if the form closes before Shown
      Application.Exit()
   End Sub

#End Region

End Class
