'--------------------------------------------------------------------------------------------------
' ShapesSS: Circle.vb
'    © 2026 Remus Rigo
'       v1.0.20261118
'--------------------------------------------------------------------------------------------------

Public Class Circle
   Inherits Shape

   Public Sub New(center As Point, radius As Integer)
      MyBase.New(center, radius)
   End Sub

   Public Overrides Sub Outline(g As Graphics, p As Pen, center As Point, r As Integer)
      If r <= 0 Then Return                      ' nothing to draw
      g.DrawEllipse(p, center.X - r, center.Y - r, r * 2, r * 2)
   End Sub

End Class
