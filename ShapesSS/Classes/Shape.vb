'--------------------------------------------------------------------------------------------------
' ShapesSS: Shape.vb: base class for all shapes (Circle, Square, ...)
'    © 2026 Remus Rigo
'       v1.0.20261118
' 
' a shape is defined by its center (X, Y) and Radius
'--------------------------------------------------------------------------------------------------

Public MustInherit Class Shape
   Implements IDisposable

   Public Property X As Integer
   Public Property Y As Integer
   Public Property Radius As Integer

   Public Property Brush As Brush = Nothing       ' Nothing = no fill    (assign only brushes created with New)
   Public Property Pen As Pen = Nothing           ' Nothing = no outline (assign only pens created with New)

   Private isDisposed As Boolean

   Protected Sub New(center As Point, radius As Integer)
      X = center.X
      Y = center.Y
      Me.Radius = radius
   End Sub

   ' every shape MUST say how it is drawn:
   ' draw the outline at the given center with the given pen and radius (used for the trail)
   Public MustOverride Sub Outline(g As Graphics, p As Pen, center As Point, r As Integer)

   '-----------------------------------------------------------------------------------------------
   ' PolygonPoints: the corners of a regular polygon that fits inside a circle of radius r
   '    sides      = number of corners (3 = triangle, 5 = pentagon, ...)
   '    startAngle = angle of the first corner in degrees (-90 = pointing up, 0 = pointing right)
   '    scaleX     = horizontal stretch (1 = regular, < 1 = narrower, e.g. a diamond)
   Protected Shared Function PolygonPoints(center As Point, r As Single, sides As Integer,
                                           startAngle As Double, Optional scaleX As Single = 1) As PointF()
      Dim pts(sides - 1) As PointF
      For i As Integer = 0 To sides - 1
         Dim a As Double = (startAngle + 360.0 * i / sides) * Math.PI / 180
         pts(i) = New PointF(center.X + CSng(r * scaleX * Math.Cos(a)), center.Y + CSng(r * Math.Sin(a)))
      Next
      Return pts
   End Function

   Protected Overridable Sub Dispose(disposing As Boolean)
      If Not isDisposed Then
         If disposing Then
            ' free managed resources (managed objects)
            Brush?.Dispose()
            Pen?.Dispose()
            Brush = Nothing
            Pen = Nothing
         End If
         isDisposed = True
      End If
   End Sub

   Public Sub Dispose() Implements IDisposable.Dispose
      Dispose(disposing:=True)
      GC.SuppressFinalize(Me)
   End Sub

End Class
