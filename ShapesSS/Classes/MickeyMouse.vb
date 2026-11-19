'--------------------------------------------------------------------------------------------------
' ShapesSS: MickeyMouse.vb
'    © 2026 Remus Rigo
'       v1.0.20261119
'--------------------------------------------------------------------------------------------------

Public Class MickeyMouse
   Inherits Shape

   ' mouse head silhouette: one big circle (head) + two small circles (ears) up-left and up-right
   ' only the OUTER outline is drawn: the parts of each circle that are inside another circle are skipped
   '
   ' all sizes are fractions of r, chosen so the whole shape fits inside the square of side 2r:
   '    head radius 0.60, ear radius 0.36, ear centers 0.80 from the head center at 45 degrees
   '    -> from the top of the ears (-0.92) to the bottom of the head (+0.60): moved down by 0.16 to center it

   Private Const HeadR As Double = 0.6
   Private Const EarR As Double = 0.36
   Private Const EarDist As Double = HeadR + EarR * 0.55     ' ears overlap the head a little
   Private Const EarAngle As Double = 45                     ' degrees from straight up
   Private Const HeadY As Double = 0.16                      ' head center, below the shape center

   ' angles in degrees, clockwise from the right (the GDI+ DrawArc convention, screen Y grows downwards)
   Private Shared ReadOnly rightEarDir As Double = -90 + EarAngle      ' direction head -> right ear (up-right)
   Private Shared ReadOnly leftEarDir As Double = -90 - EarAngle       ' direction head -> left ear  (up-left)

   ' where two circles cross (law of cosines), seen from each circle's center:
   '    headCut = half of the head arc hidden inside one ear
   '    earCut  = half of the ear arc hidden inside the head
   Private Shared ReadOnly headCut As Double = Degrees(Math.Acos((EarDist ^ 2 + HeadR ^ 2 - EarR ^ 2) / (2 * EarDist * HeadR)))
   Private Shared ReadOnly earCut As Double = Degrees(Math.Acos((EarDist ^ 2 + EarR ^ 2 - HeadR ^ 2) / (2 * EarDist * EarR)))

   Public Sub New(center As Point, radius As Integer)
      MyBase.New(center, radius)
   End Sub

   Private Shared Function Degrees(radians As Double) As Double
      Return radians * 180 / Math.PI
   End Function

   Public Overrides Sub Outline(g As Graphics, p As Pen, center As Point, r As Integer)
      If r <= 0 Then Return ' nothing to draw

      Dim hx As Single = center.X
      Dim hy As Single = CSng(center.Y + HeadY * r)
      Dim hr As Single = CSng(HeadR * r)
      Dim er As Single = CSng(EarR * r)
      If hr < 1 OrElse er < 1 Then Return               ' too small to draw arcs

      ' head: the big arc around the bottom (right ear -> bottom -> left ear) ...
      DrawArc(g, p, hx, hy, hr, rightEarDir + headCut, (leftEarDir + 360 - headCut) - (rightEarDir + headCut))
      ' ... and the small arc on top, between the ears
      DrawArc(g, p, hx, hy, hr, leftEarDir + headCut, (rightEarDir - headCut) - (leftEarDir + headCut))

      ' ears: everything except the part inside the head
      For Each dir As Double In {leftEarDir, rightEarDir}
         Dim a As Double = dir * Math.PI / 180
         Dim ex As Single = CSng(hx + EarDist * r * Math.Cos(a))
         Dim ey As Single = CSng(hy + EarDist * r * Math.Sin(a))
         Dim towardHead As Double = dir + 180
         DrawArc(g, p, ex, ey, er, towardHead + earCut, 360 - 2 * earCut)
      Next
   End Sub

   ' DrawArc: arc of the circle (cx, cy, radius), from startAngle, sweeping clockwise
   Private Shared Sub DrawArc(g As Graphics, p As Pen, cx As Single, cy As Single, radius As Single,
                              startAngle As Double, sweep As Double)
      If sweep <= 0 Then Return
      g.DrawArc(p, cx - radius, cy - radius, radius * 2, radius * 2, CSng(startAngle), CSng(sweep))
   End Sub

End Class
