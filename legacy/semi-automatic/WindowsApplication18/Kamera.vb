Imports Emgu.CV
Imports Emgu.CV.Util
Imports Emgu.CV.Structure
Public Class Kamera
    Dim cam1 As VideoCapture = New VideoCapture(1)
    Dim cam2 As VideoCapture = New VideoCapture(2)
    Dim img1 As Mat
    Dim img2 As Mat
    Dim PPoint As Point
    Dim CColor As Color
    Dim BBitmap1 As Bitmap
    Dim BBitmap2 As Bitmap

    Private Sub Kamera_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Timer1.Start()
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        img1 = cam1.QueryFrame()
        img2 = cam2.QueryFrame()
        ImageBox1.Image = img1
        ImageBox2.Image = img2
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        PictureBox1.Image = img1.ToImage(Of Bgr, Byte).ToBitmap()
        PictureBox2.Image = img2.ToImage(Of Bgr, Byte).ToBitmap()
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Segmentasi.Show()
    End Sub
End Class
