'--------------------------------------------------------------------------------------------------
' ShapesSS: Star.vb
'    © 2026 Remus Rigo
'       v1.0.20261119
'--------------------------------------------------------------------------------------------------

Public Class Star
   Inherits Shape

   ' 5-pointed star, one point up: outer points on the circle of radius r,
   ' inner (concave) corners on a smaller circle of radius r * InnerRatio

   Private Const Points As Integer = 5
   Private Const InnerRatio As Single = 0.382F         ' 0.382 = classic star with straight edges

   Public Sub New(center As Point, radius As Integer)
      MyBase.New(center, radius)
   End Sub

   Public Overrides Sub Outline(g As Graphics, p As Pen, center As Point, r As Integer)
      If r <= 0 Then Return ' nothing to draw

      Dim outer As PointF() = PolygonPoints(center, r, Points, -90)
      Dim inner As PointF() = PolygonPoints(center, r * InnerRatio, Points, -90 + 180 / Points)

      ' alternate outer / inner corners
      Dim pts(Points * 2 - 1) As PointF
      For i As Integer = 0 To Points - 1
         pts(i * 2) = outer(i)
         pts(i * 2 + 1) = inner(i)
      Next

      g.DrawPolygon(p, pts)
   End Sub

End Class
