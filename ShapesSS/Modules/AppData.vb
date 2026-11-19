'--------------------------------------------------------------------------------------------------
' ShapesSS: AppData.vb
'    © 2026 Remus Rigo
'       v1.0.20261118
'--------------------------------------------------------------------------------------------------

Public Module AppData

   Public Const appName As String = "Shapes ScreenSaver"
   Public Const appVersion As String = "v1.0"
   Public Const appBuild As String = "20261118"
   Public Const appAuthor As String = "Remus Rigo"
   Public Const appLink As String = "© 2026 " & appAuthor
   Public Const appTitle As String = appName & " " & appVersion & "." & appBuild

   Public cfg As New AppSettings()

   Public Enum Shapes
      Circle
      Square
      Triangle
      Diamond
      Pentagon
      Hexagon
      Octagon
      Star
      Heart
      MickeyMouse
   End Enum

   Public Enum Movement
      Bounce
      Wave
      Spiral
   End Enum

End Module

