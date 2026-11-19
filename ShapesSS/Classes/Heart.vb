'--------------------------------------------------------------------------------------------------
' ShapesSS: Heart.vb
'    © 2026 Remus Rigo
'       v1.0.20261119
'--------------------------------------------------------------------------------------------------

Public Class Heart
   Inherits Shape

   ' classic heart curve:
   '    x = 16 sin^3(t)
   '    y = 13 cos(t) - 5 cos(2t) - 2 cos(3t) - cos(4t)
   ' x goes from -16 to 16 and y from about -17 to 12, so it is scaled by r / 17
   ' and moved up by 2.5 units to center it vertically: it always fits inside the square of side 2r

   Private Const Segments As Integer = 60             ' number of straight lines that approximate the curve
   Private Const Size As Single = 17.0F               ' largest extent of the curve (bottom tip)
   Private Const OffsetY As Single = 2.5F             ' (12 + -17) / 2: middle of the y range

   ' unit curve, computed once
   Private Shared ReadOnly unitCurve As PointF() = BuildCurve()

   Public Sub New(center As Point, radius As Integer)
      MyBase.New(center, radius)
   End Sub

   Private Shared Function BuildCurve() As PointF()
      Dim pts(Segments - 1) As PointF
      For i As Integer = 0 To Segments - 1
         Dim t As Double = 2 * Math.PI * i / Segments
         Dim x As Double = 16 * Math.Pow(Math.Sin(t), 3)
         Dim y As Double = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t)
         pts(i) = New PointF(CSng(x / Size), CSng(-(y + OffsetY) / Size))   ' screen Y grows downwards
      Next
      Return pts
   End Function

   Public Overrides Sub Outline(g As Graphics, p As Pen, center As Point, r As Integer)
      If r <= 0 Then Return ' nothing to draw

      Dim pts(Segments - 1) As PointF
      For i As Integer = 0 To Segments - 1
         pts(i) = New PointF(center.X + unitCurve(i).X * r, center.Y + unitCurve(i).Y * r)
      Next

      g.DrawPolygon(p, pts)
   End Sub

End Class
