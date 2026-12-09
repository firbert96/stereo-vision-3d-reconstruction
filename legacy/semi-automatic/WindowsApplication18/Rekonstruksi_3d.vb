Imports OpenTK
Imports OpenTK.Graphics
Imports OpenTK.Graphics.OpenGL

Public Class Rekonstruksi_3d
    Dim loaded As Boolean = True

    Dim xa As Single = Segmentasi.X_3d(0)
    Dim ya As Single = Segmentasi.Y_3d(0)
    Dim za As Single = Segmentasi.Z_3d(0)

    Dim xb As Single = Segmentasi.X_3d(1)
    Dim yb As Single = Segmentasi.Y_3d(1)
    Dim zb As Single = Segmentasi.Z_3d(1)

    Dim xc As Single = Segmentasi.X_3d(2)
    Dim yc As Single = Segmentasi.Y_3d(2)
    Dim zc As Single = Segmentasi.Z_3d(2)

    Dim xd As Single = Segmentasi.X_3d(3)
    Dim yd As Single = Segmentasi.Y_3d(3)
    Dim zd As Single = Segmentasi.Z_3d(3)

    Dim xe As Single = Segmentasi.X_3d(4)
    Dim ye As Single = Segmentasi.Y_3d(4)
    Dim ze As Single = Segmentasi.Z_3d(4)

    Dim xf As Single = Segmentasi.X_3d(5)
    Dim yf As Single = Segmentasi.Y_3d(5)
    Dim zf As Single = Segmentasi.Z_3d(5)

    Dim xg As Single = Segmentasi.X_3d(6)
    Dim yg As Single = Segmentasi.Y_3d(6)
    Dim zg As Single = Segmentasi.Z_3d(6)

    Dim xh As Single = Segmentasi.X_3d(7)
    Dim yh As Single = Segmentasi.Y_3d(7)
    Dim zh As Single = Segmentasi.Z_3d(7)

    Dim point_a() As Single = {(xb - xa) / -2, (ye - ya) / -2, (za - zd) / 2}
    Dim point_b() As Single = {(xb - xa) / 2, (yf - yb) / -2, (zb - zc) / 2}
    Dim point_c() As Single = {(xc - xd) / 2, (yg - yc) / -2, (zb - zc) / -2}
    Dim point_d() As Single = {(xc - xd) / -2, (yh - yd) / -2, (za - zd) / -2}
    Dim point_e() As Single = {(xf - xe) / -2, (ye - ya) / 2, (ze - zh) / 2}
    Dim point_f() As Single = {(xf - xe) / 2, (yf - yb) / 2, (zf - zg) / 2}
    Dim point_g() As Single = {(xg - xh) / 2, (yg - yc) / 2, (zf - zg) / -2}
    Dim point_h() As Single = {(xg - xh) / -2, (yh - yd) / 2, (ze - zh) / -2}

    Private Sub Rekonstruksi_3d_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        loaded = False
        GL.ClearColor(Color.White)
    End Sub
    Private Sub NumericUpDown1_ValueChanged(sender As Object, e As EventArgs) Handles NumericUpDown1.ValueChanged
        GlControl1.Invalidate()
    End Sub

    Private Sub NumericUpDown2_ValueChanged(sender As Object, e As EventArgs) Handles NumericUpDown2.ValueChanged
        GlControl1.Invalidate()
    End Sub

    Private Sub NumericUpDown3_ValueChanged(sender As Object, e As EventArgs) Handles NumericUpDown3.ValueChanged
        GlControl1.Invalidate()
    End Sub

    Private Sub GlControl1_Paint(sender As Object, e As PaintEventArgs) Handles GlControl1.Paint
        'first clear buffers
        GL.Clear(ClearBufferMask.ColorBufferBit)
        GL.Clear(ClearBufferMask.DepthBufferBit)

        'basic setup
        Dim perspective As Matrix4 = Matrix4.CreatePerspectiveFieldOfView(2, 4 / 3, 1, 1500)
        Dim lookat As Matrix4 = Matrix4.LookAt(150, 150, 150, 0, 0, 0, 0, 1, 0)
        'Dim lookat As Matrix4 = Matrix4.LookAt(500, 500, 500, 0, 0, 0, 0, 1, 0)

        GL.MatrixMode(MatrixMode.Projection)
        GL.LoadIdentity()
        GL.LoadMatrix(perspective)

        GL.MatrixMode(MatrixMode.Modelview)
        GL.LoadIdentity()
        GL.LoadMatrix(lookat)

        GL.Viewport(0, 0, GlControl1.Width, GlControl1.Height)
        GL.Enable(EnableCap.DepthTest)
        GL.DepthFunc(DepthFunction.Less)

        'rotate
        GL.Rotate(NumericUpDown1.Value, 1, 0, 0)
        GL.Rotate(NumericUpDown2.Value, 0, 1, 0)
        GL.Rotate(NumericUpDown3.Value, 0, 0, 1)

        'bangun ruang
        GL.Begin(BeginMode.Quads)

        'bottom 
        GL.Color3(Color.Red)
        GL.Vertex3(point_a)
        GL.Vertex3(point_b)
        GL.Vertex3(point_c)
        GL.Vertex3(point_d)

        'top
        GL.Color3(Color.Blue)
        GL.Vertex3(point_e)
        GL.Vertex3(point_f)
        GL.Vertex3(point_g)
        GL.Vertex3(point_h)

        'front
        GL.Color3(Color.Yellow)
        GL.Vertex3(point_a)
        GL.Vertex3(point_b)
        GL.Vertex3(point_f)
        GL.Vertex3(point_e)

        'right
        GL.Color3(Color.Green)
        GL.Vertex3(point_b)
        GL.Vertex3(point_c)
        GL.Vertex3(point_g)
        GL.Vertex3(point_f)

        'back
        GL.Color3(Color.Black)
        GL.Vertex3(point_c)
        GL.Vertex3(point_d)
        GL.Vertex3(point_h)
        GL.Vertex3(point_g)

        'left
        GL.Color3(Color.Purple)
        GL.Vertex3(point_d)
        GL.Vertex3(point_a)
        GL.Vertex3(point_e)
        GL.Vertex3(point_h)
        GL.End()

        ''titik
        'GL.PointSize(3.0F)
        'GL.Begin(BeginMode.Points)
        'GL.Color3(Color.Red)
        'GL.Vertex3(point_a)
        'GL.Color3(Color.Orange)
        'GL.Vertex3(point_b)
        'GL.Color3(Color.Yellow)
        'GL.Vertex3(point_c)
        'GL.Color3(Color.Green)
        'GL.Vertex3(point_d)
        'GL.Color3(Color.Blue)
        'GL.Vertex3(point_e)
        'GL.Color3(Color.Magenta)
        'GL.Vertex3(point_f)
        'GL.Color3(Color.Brown)
        'GL.Vertex3(point_g)
        'GL.Color3(Color.Black)
        'GL.Vertex3(point_h)
        'GL.End()

        GraphicsContext.CurrentContext.VSync = True
        GlControl1.SwapBuffers()
    End Sub


End Class