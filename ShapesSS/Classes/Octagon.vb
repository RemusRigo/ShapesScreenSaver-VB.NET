'--------------------------------------------------------------------------------------------------
' ShapesSS: Octagon.vb
'    © 2026 Remus Rigo
'       v1.0.20261119
'--------------------------------------------------------------------------------------------------

Public Class Octagon
   Inherits Shape

   ' regular octagon with flat top, bottom and sides (stop sign), corners on the circle of radius r

   Public Sub New(center As Point, radius As Integer)
      MyBase.New(center, radius)
   End Sub

   Public Overrides Sub Outline(g As Graphics, p As Pen, center As Point, r As Integer)
      If r <= 0 Then Return ' nothing to draw
      g.DrawPolygon(p, PolygonPoints(center, r, 8, 22.5))
   End Sub

End Class
