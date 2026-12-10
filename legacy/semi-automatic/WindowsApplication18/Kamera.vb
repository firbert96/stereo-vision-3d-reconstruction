Imports Emgu.CV
Imports Emgu.CV.Structure

Public Class Kamera
    Private leftCamera As VideoCapture
    Private rightCamera As VideoCapture
    Private leftFrame As Mat
    Private rightFrame As Mat
    Public ReadOnly Property LeftImage As Image
        Get
            Return PictureBox1.Image
        End Get
    End Property

    Public ReadOnly Property RightImage As Image
        Get
            Return PictureBox2.Image
        End Get
    End Property

    Private Sub Kamera_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Button1.Enabled = False
        Button2.Enabled = False
        Try
            ' Match the automatic app's left/right ordering for two cameras.
            leftCamera = New VideoCapture(1)
            rightCamera = New VideoCapture(0)
            Timer1.Start()
        Catch ex As Exception
            StopPreview()
            MessageBox.Show(Me, "Pasangan kamera tidak dapat dibuka: " & ex.Message)
        End Try
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Try
            Dim nextLeft As Mat = Nothing
            Dim nextRight As Mat = Nothing
            Try
                nextLeft = leftCamera.QueryFrame()
                nextRight = rightCamera.QueryFrame()
                ImageBox1.Image = nextLeft
                ImageBox2.Image = nextRight
                leftFrame?.Dispose()
                rightFrame?.Dispose()
                leftFrame = nextLeft
                rightFrame = nextRight
                nextLeft = Nothing
                nextRight = Nothing
            Finally
                nextLeft?.Dispose()
                nextRight?.Dispose()
            End Try
            Button1.Enabled = leftFrame IsNot Nothing AndAlso rightFrame IsNot Nothing AndAlso
                Not leftFrame.IsEmpty AndAlso Not rightFrame.IsEmpty AndAlso leftFrame.Size = rightFrame.Size
        Catch ex As Exception
            StopPreview()
            MessageBox.Show(Me, "Pratinjau kamera berhenti: " & ex.Message)
        End Try
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        If leftFrame Is Nothing OrElse rightFrame Is Nothing OrElse
           leftFrame.IsEmpty OrElse rightFrame.IsEmpty OrElse leftFrame.Size <> rightFrame.Size Then Return

        Using left = leftFrame.ToImage(Of Bgr, Byte)(), right = rightFrame.ToImage(Of Bgr, Byte)()
            Dim oldLeft = PictureBox1.Image
            Dim oldRight = PictureBox2.Image
            PictureBox1.Image = New Bitmap(left.Bitmap)
            PictureBox2.Image = New Bitmap(right.Bitmap)
            oldLeft?.Dispose()
            oldRight?.Dispose()
        End Using
        Button2.Enabled = True
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        If LeftImage Is Nothing OrElse RightImage Is Nothing Then Return
        DialogResult = DialogResult.OK
    End Sub

    Protected Overrides Sub OnFormClosed(e As FormClosedEventArgs)
        StopPreview()
        MyBase.OnFormClosed(e)
    End Sub

    Private Sub StopPreview()
        Timer1.Stop()
        Button1.Enabled = False
        ImageBox1.Image = Nothing
        ImageBox2.Image = Nothing
        leftFrame?.Dispose()
        rightFrame?.Dispose()
        leftCamera?.Dispose()
        rightCamera?.Dispose()
        leftFrame = Nothing
        rightFrame = Nothing
        leftCamera = Nothing
        rightCamera = Nothing
    End Sub
End Class
