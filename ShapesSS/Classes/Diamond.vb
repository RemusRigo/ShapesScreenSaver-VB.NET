'--------------------------------------------------------------------------------------------------
' ShapesSS: Diamond.vb
'    © 2026 Remus Rigo
'       v1.0.20261119
'--------------------------------------------------------------------------------------------------

Public Class Diamond
   Inherits Shape

   ' rhombus:
   ' top/bottom corners at +-r
   ' left/right corners at +-0.7 * r

   Private Const Narrow As Single = 0.7F

   Public Sub New(center As Point, radius As Integer)
      MyBase.New(center, radius)
   End Sub

   Public Overrides Sub Outline(g As Graphics, p As Pen, center As Point, r As Integer)
      If r <= 0 Then Return ' nothing to draw
      g.DrawPolygon(p, PolygonPoints(center, r, 4, -90, Narrow))
   End Sub

End Class
