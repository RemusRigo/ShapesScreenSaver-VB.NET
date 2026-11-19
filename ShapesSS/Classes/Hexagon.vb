'--------------------------------------------------------------------------------------------------
' ShapesSS: Hexagon.vb
'    © 2026 Remus Rigo
'       v1.0.20261119
'--------------------------------------------------------------------------------------------------

Public Class Hexagon
   Inherits Shape

   ' regular hexagon, flat top and bottom (corners pointing left/right), corners on the circle of radius r

   Public Sub New(center As Point, radius As Integer)
      MyBase.New(center, radius)
   End Sub

   Public Overrides Sub Outline(g As Graphics, p As Pen, center As Point, r As Integer)
      If r <= 0 Then Return ' nothing to draw
      g.DrawPolygon(p, PolygonPoints(center, r, 6, 0))
   End Sub

End Class
