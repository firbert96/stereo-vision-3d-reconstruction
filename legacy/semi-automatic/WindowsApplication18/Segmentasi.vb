Imports System.Math
Public Class Segmentasi
    'Dim bitmap_kiri As Bitmap = Kamera.PictureBox1.Image.Clone()
    'Dim bitmap_kanan As Bitmap = Kamera.PictureBox2.Image.Clone()

    Dim folder As String = GetStereoImageFolder()
    Dim id1 As String = "kiria"
    Dim id2 As String = "kanana"
    Dim bitmap_kiri As String = System.IO.Path.Combine(folder, id1 & ".jpg")
    Dim bitmap_kanan As String = System.IO.Path.Combine(folder, id2 & ".jpg")

    Private Shared Function GetStereoImageFolder() As String
        Dim configuredFolder = Environment.GetEnvironmentVariable("STEREO_IMAGE_FOLDER")
        If Not String.IsNullOrWhiteSpace(configuredFolder) Then Return configuredFolder

        Return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "datasets", "sample", "semi-automatic")
    End Function
    'Dim rgb_red() As Integer = {140, 250, 30, 50, 20, 70}
    'Dim rgb_orange() As Integer = {150, 230, 60, 140, 10, 50}
    'Dim rgb_yellow() As Integer = {200, 230, 200, 230, 50, 110}
    'Dim rgb_green() As Integer = {60, 80, 100, 160, 50, 110}
    'Dim rgb_blue() As Integer = {40, 100, 110, 190, 140, 230}
    'Dim rgb_navy() As Integer = {20, 75, 20, 80, 130, 170}
    'Dim rgb_purple() As Integer = {70, 130, 30, 70, 80, 160}
    'Dim rgb_pink() As Integer = {200, 250, 60, 100, 60, 100}

    'Dim hsb_red() As Single = {0, 9, 0.3, 0.9, 0.3, 0.9}
    'Dim hsb_orange() As Single = {10, 40, 0.3, 0.8, 0.3, 0.8}
    'Dim hsb_yellow() As Single = {50, 70, 0.75, 1, 0.3, 0.7}
    'Dim hsb_green() As Single = {90, 150, 0.2, 0.8, 0.2, 0.8}
    'Dim hsb_blue() As Single = {190, 240, 0.5, 0.8, 0.5, 0.8}
    'Dim hsb_navy() As Single = {220, 240, 0.4, 0.8, 0.3, 0.8}
    'Dim hsb_purple() As Single = {250, 310, 0.3, 0.8, 0.2, 0.8}
    'Dim hsb_pink() As Single = {330, 350, 0.25, 0.5, 0.3, 0.8}

    Dim rgb_red() As Integer = {120, 250, 20, 80, 20, 80}
    Dim rgb_orange() As Integer = {150, 230, 60, 140, 10, 50}
    Dim rgb_yellow() As Integer = {200, 250, 200, 250, 20, 110}
    Dim rgb_green() As Integer = {60, 80, 100, 160, 50, 110}
    Dim rgb_blue() As Integer = {40, 150, 110, 220, 140, 230}
    Dim rgb_navy() As Integer = {20, 90, 20, 90, 130, 170}
    Dim rgb_purple() As Integer = {70, 130, 30, 70, 80, 160}
    Dim rgb_pink() As Integer = {170, 250, 100, 150, 130, 180}

    Dim hsb_red() As Single = {0, 13, 0.2, 0.9, 0.2, 0.9}
    Dim hsb_orange() As Single = {14, 40, 0.3, 0.8, 0.3, 0.8}
    Dim hsb_yellow() As Single = {50, 70, 0.75, 1, 0.3, 0.7}
    Dim hsb_green() As Single = {90, 150, 0.2, 0.8, 0.2, 0.8}
    Dim hsb_blue() As Single = {190, 240, 0.5, 0.8, 0.5, 0.8}
    Dim hsb_navy() As Single = {210, 240, 0.2, 0.8, 0.2, 0.8}
    Dim hsb_purple() As Single = {250, 310, 0.25, 0.8, 0.2, 0.8}
    Dim hsb_pink() As Single = {330, 350, 0.2, 0.6, 0.2, 0.8}

    Dim nxy_red() As Integer = {0, 0, 0, 0, 0, 0}
    Dim nxy_orange() As Integer = {0, 0, 0, 0, 0, 0}
    Dim nxy_yellow() As Integer = {0, 0, 0, 0, 0, 0}
    Dim nxy_green() As Integer = {0, 0, 0, 0, 0, 0}
    Dim nxy_blue() As Integer = {0, 0, 0, 0, 0, 0}
    Dim nxy_navy() As Integer = {0, 0, 0, 0, 0, 0}
    Dim nxy_purple() As Integer = {0, 0, 0, 0, 0, 0}
    Dim nxy_pink() As Integer = {0, 0, 0, 0, 0, 0}

    Dim x1() As Integer = {0, 0, 0, 0, 0, 0, 0, 0}
    Dim y1() As Integer = {0, 0, 0, 0, 0, 0, 0, 0}
    Dim x() As Integer = {0, 0, 0, 0, 0, 0, 0, 0}
    Dim y() As Integer = {0, 0, 0, 0, 0, 0, 0, 0}

    'Dim x() As Integer = {917, 1233, 1119, 853, 939, 1255, 1112, 867}
    'Dim y() As Integer = {482, 482, 468, 459, 177, 176, 233, 232}
    'Dim x1() As Integer = {240, 551, 595, 355, 267, 585, 607, 360}
    'Dim y1() As Integer = {483, 484, 469, 470, 172, 177, 237, 234}

    Public X_3d() As Single = {0, 0, 0, 0, 0, 0, 0, 0}
    Public Y_3d() As Single = {0, 0, 0, 0, 0, 0, 0, 0}
    Public Z_3d() As Single = {0, 0, 0, 0, 0, 0, 0, 0}
    Dim value As Boolean

    Function rule_red_rgb_and_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_red(0) And r <= rgb_red(1) And g >= rgb_red(2) And g <= rgb_red(3) And b >= rgb_red(4) And b <= rgb_red(5)) And (hue >= hsb_red(0) And hue <= hsb_red(1) And sat >= hsb_red(2) And sat <= hsb_red(3) And bri >= hsb_red(4) And bri <= hsb_red(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_orange_rgb_and_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_orange(0) And r <= rgb_orange(1) And g >= rgb_orange(2) And g <= rgb_orange(3) And b >= rgb_orange(4) And b <= rgb_orange(5)) And (hue >= hsb_orange(0) And hue <= hsb_orange(1) And sat >= hsb_orange(2) And sat <= hsb_orange(3) And bri >= hsb_orange(4) And bri <= hsb_orange(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_yellow_rgb_and_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_yellow(0) And r <= rgb_yellow(1) And g >= rgb_yellow(2) And g <= rgb_yellow(3) And b >= rgb_yellow(4) And b <= rgb_yellow(5)) And (hue >= hsb_yellow(0) And hue <= hsb_yellow(1) And sat >= hsb_yellow(2) And sat <= hsb_yellow(3) And bri >= hsb_yellow(4) And bri <= hsb_yellow(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_green_rgb_and_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_green(0) And r <= rgb_green(1) And g >= rgb_green(2) And g <= rgb_green(3) And b >= rgb_green(4) And b <= rgb_green(5)) And (hue >= hsb_green(0) And hue <= hsb_green(1) And sat >= hsb_green(2) And sat <= hsb_green(3) And bri >= hsb_green(4) And bri <= hsb_green(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_blue_rgb_and_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_blue(0) And r <= rgb_blue(1) And g >= rgb_blue(2) And g <= rgb_blue(3) And b >= rgb_blue(4) And b <= rgb_blue(5)) And (hue >= hsb_blue(0) And hue <= hsb_blue(1) And sat >= hsb_blue(2) And sat <= hsb_blue(3) And bri >= hsb_blue(4) And bri <= hsb_blue(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_navy_rgb_and_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_navy(0) And r <= rgb_navy(1) And g >= rgb_navy(2) And g <= rgb_navy(3) And b >= rgb_navy(4) And b <= rgb_navy(5)) And (hue >= hsb_navy(0) And hue <= hsb_navy(1) And sat >= hsb_navy(2) And sat <= hsb_navy(3) And bri >= hsb_navy(4) And bri <= hsb_navy(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_purple_rgb_and_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_purple(0) And r <= rgb_purple(1) And g >= rgb_purple(2) And g <= rgb_purple(3) And b >= rgb_purple(4) And b <= rgb_purple(5)) And (hue >= hsb_purple(0) And hue <= hsb_purple(1) And sat >= hsb_purple(2) And sat <= hsb_purple(3) And bri >= hsb_purple(4) And bri <= hsb_purple(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_pink_rgb_and_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_pink(0) And r <= rgb_pink(1) And g >= rgb_pink(2) And g <= rgb_pink(3) And b >= rgb_pink(4) And b <= rgb_pink(5)) And (hue >= hsb_pink(0) And hue <= hsb_pink(1) And sat >= hsb_pink(2) And sat <= hsb_pink(3) And bri >= hsb_pink(4) And bri <= hsb_pink(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function

    Function rule_red_rgb_or_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_red(0) And r <= rgb_red(1) And g >= rgb_red(2) And g <= rgb_red(3) And b >= rgb_red(4) And b <= rgb_red(5)) Or (hue >= hsb_red(0) And hue <= hsb_red(1) And sat >= hsb_red(2) And sat <= hsb_red(3) And bri >= hsb_red(4) And bri <= hsb_red(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_orange_rgb_or_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_orange(0) And r <= rgb_orange(1) And g >= rgb_orange(2) And g <= rgb_orange(3) And b >= rgb_orange(4) And b <= rgb_orange(5)) Or (hue >= hsb_orange(0) And hue <= hsb_orange(1) And sat >= hsb_orange(2) And sat <= hsb_orange(3) And bri >= hsb_orange(4) And bri <= hsb_orange(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_yellow_rgb_or_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_yellow(0) And r <= rgb_yellow(1) And g >= rgb_yellow(2) And g <= rgb_yellow(3) And b >= rgb_yellow(4) And b <= rgb_yellow(5)) Or (hue >= hsb_yellow(0) And hue <= hsb_yellow(1) And sat >= hsb_yellow(2) And sat <= hsb_yellow(3) And bri >= hsb_yellow(4) And bri <= hsb_yellow(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_green_rgb_or_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_green(0) And r <= rgb_green(1) And g >= rgb_green(2) And g <= rgb_green(3) And b >= rgb_green(4) And b <= rgb_green(5)) Or (hue >= hsb_green(0) And hue <= hsb_green(1) And sat >= hsb_green(2) And sat <= hsb_green(3) And bri >= hsb_green(4) And bri <= hsb_green(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_blue_rgb_or_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_blue(0) And r <= rgb_blue(1) And g >= rgb_blue(2) And g <= rgb_blue(3) And b >= rgb_blue(4) And b <= rgb_blue(5)) Or (hue >= hsb_blue(0) And hue <= hsb_blue(1) And sat >= hsb_blue(2) And sat <= hsb_blue(3) And bri >= hsb_blue(4) And bri <= hsb_blue(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_navy_rgb_or_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_navy(0) And r <= rgb_navy(1) And g >= rgb_navy(2) And g <= rgb_navy(3) And b >= rgb_navy(4) And b <= rgb_navy(5)) Or (hue >= hsb_navy(0) And hue <= hsb_navy(1) And sat >= hsb_navy(2) And sat <= hsb_navy(3) And bri >= hsb_navy(4) And bri <= hsb_navy(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_purple_rgb_or_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_purple(0) And r <= rgb_purple(1) And g >= rgb_purple(2) And g <= rgb_purple(3) And b >= rgb_purple(4) And b <= rgb_purple(5)) Or (hue >= hsb_purple(0) And hue <= hsb_purple(1) And sat >= hsb_purple(2) And sat <= hsb_purple(3) And bri >= hsb_purple(4) And bri <= hsb_purple(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_pink_rgb_or_hsb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer, ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If (r >= rgb_pink(0) And r <= rgb_pink(1) And g >= rgb_pink(2) And g <= rgb_pink(3) And b >= rgb_pink(4) And b <= rgb_pink(5)) Or (hue >= hsb_pink(0) And hue <= hsb_pink(1) And sat >= hsb_pink(2) And sat <= hsb_pink(3) And bri >= hsb_pink(4) And bri <= hsb_pink(5)) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function

    Function rule_red_rgb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer) As Boolean
        If r >= rgb_red(0) And r <= rgb_red(1) And g >= rgb_red(2) And g <= rgb_red(3) And b >= rgb_red(4) And b <= rgb_red(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_orange_rgb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer) As Boolean
        If r >= rgb_orange(0) And r <= rgb_orange(1) And g >= rgb_orange(2) And g <= rgb_orange(3) And b >= rgb_orange(4) And b <= rgb_orange(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_yellow_rgb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer) As Boolean
        If r >= rgb_yellow(0) And r <= rgb_yellow(1) And g >= rgb_yellow(2) And g <= rgb_yellow(3) And b >= rgb_yellow(4) And b <= rgb_yellow(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_green_rgb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer) As Boolean
        If r >= rgb_green(0) And r <= rgb_green(1) And g >= rgb_green(2) And g <= rgb_green(3) And b >= rgb_green(4) And b <= rgb_green(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_blue_rgb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer) As Boolean
        If r >= rgb_blue(0) And r <= rgb_blue(1) And g >= rgb_blue(2) And g <= rgb_blue(3) And b >= rgb_blue(4) And b <= rgb_blue(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_navy_rgb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer) As Boolean
        If r >= rgb_navy(0) And r <= rgb_navy(1) And g >= rgb_navy(2) And g <= rgb_navy(3) And b >= rgb_navy(4) And b <= rgb_navy(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_purple_rgb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer) As Boolean
        If r >= rgb_purple(0) And r <= rgb_purple(1) And g >= rgb_purple(2) And g <= rgb_purple(3) And b >= rgb_purple(4) And b <= rgb_purple(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_pink_rgb(ByRef r As Integer, ByRef g As Integer, ByRef b As Integer) As Boolean
        If r >= rgb_pink(0) And r <= rgb_pink(1) And g >= rgb_pink(2) And g <= rgb_pink(3) And b >= rgb_pink(4) And b <= rgb_pink(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function

    Function rule_red_hsb(ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If hue >= hsb_red(0) And hue <= hsb_red(1) And sat >= hsb_red(2) And sat <= hsb_red(3) And bri >= hsb_red(4) And bri <= hsb_red(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_orange_hsb(ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If hue >= hsb_orange(0) And hue <= hsb_orange(1) And sat >= hsb_orange(2) And sat <= hsb_orange(3) And bri >= hsb_orange(4) And bri <= hsb_orange(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_yellow_hsb(ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If hue >= hsb_yellow(0) And hue <= hsb_yellow(1) And sat >= hsb_yellow(2) And sat <= hsb_yellow(3) And bri >= hsb_yellow(4) And bri <= hsb_yellow(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_green_hsb(ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If hue >= hsb_green(0) And hue <= hsb_green(1) And sat >= hsb_green(2) And sat <= hsb_green(3) And bri >= hsb_green(4) And bri <= hsb_green(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_blue_hsb(ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If hue >= hsb_blue(0) And hue <= hsb_blue(1) And sat >= hsb_blue(2) And sat <= hsb_blue(3) And bri >= hsb_blue(4) And bri <= hsb_blue(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_navy_hsb(ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If hue >= hsb_navy(0) And hue <= hsb_navy(1) And sat >= hsb_navy(2) And sat <= hsb_navy(3) And bri >= hsb_navy(4) And bri <= hsb_navy(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_purple_hsb(ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If hue >= hsb_purple(0) And hue <= hsb_purple(1) And sat >= hsb_purple(2) And sat <= hsb_purple(3) And bri >= hsb_purple(4) And bri <= hsb_purple(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function
    Function rule_pink_hsb(ByRef hue As Single, ByRef sat As Single, ByRef bri As Single) As Boolean
        If hue >= hsb_pink(0) And hue <= hsb_pink(1) And sat >= hsb_pink(2) And sat <= hsb_pink(3) And bri >= hsb_pink(4) And bri <= hsb_pink(5) Then
            value = True
        Else
            value = False
        End If
        Return value
    End Function



    Private Sub Segmentasi_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        'PictureBox_citra_kiri.Image = bitmap_kiri
        'PictureBox_citra_kanan.Image = bitmap_kanan
        PictureBox_citra_kiri.Image = Image.FromFile(bitmap_kiri)
        PictureBox_citra_kanan.Image = Image.FromFile(bitmap_kanan)
        Dim bitmap As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap_red As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap_orange As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap_yellow As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap_green As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap_blue As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap_navy As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap_purple As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap_pink As Bitmap = PictureBox_citra_kiri.Image.Clone()

        Dim bitmap1 As Bitmap = PictureBox_citra_kanan.Image.Clone()
        Dim bitmap_red1 As Bitmap = PictureBox_citra_kanan.Image.Clone()
        Dim bitmap_orange1 As Bitmap = PictureBox_citra_kanan.Image.Clone()
        Dim bitmap_yellow1 As Bitmap = PictureBox_citra_kanan.Image.Clone()
        Dim bitmap_green1 As Bitmap = PictureBox_citra_kanan.Image.Clone()
        Dim bitmap_blue1 As Bitmap = PictureBox_citra_kanan.Image.Clone()
        Dim bitmap_navy1 As Bitmap = PictureBox_citra_kanan.Image.Clone()
        Dim bitmap_purple1 As Bitmap = PictureBox_citra_kanan.Image.Clone()
        Dim bitmap_pink1 As Bitmap = PictureBox_citra_kanan.Image.Clone()

        Dim color As Color
        Dim resultcolor As Color

        Dim color1 As Color
        Dim resultcolor1 As Color

        Dim hue As Single
        Dim sat As Single
        Dim bri As Single

        Dim hue1 As Single
        Dim sat1 As Single
        Dim bri1 As Single

        Dim bitmap_clone As Bitmap = PictureBox_citra_kiri.Image.Clone()
        Dim bitmap1_clone As Bitmap = PictureBox_citra_kanan.Image.Clone()

        'For i As Integer = 0 To bitmap.Width - 1
        '    For j As Integer = 0 To bitmap.Height - 1
        '        color = bitmap.GetPixel(i, j)
        '        resultcolor = Color.FromArgb(color.R, color.G, color.B)
        '        hue = resultcolor.GetHue()
        '        sat = resultcolor.GetSaturation()
        '        bri = resultcolor.GetBrightness()
        '        bitmap.SetPixel(i, j, Color.Black)
        '        bitmap_red.SetPixel(i, j, Color.Black)
        '        bitmap_orange.SetPixel(i, j, Color.Black)
        '        bitmap_yellow.SetPixel(i, j, Color.Black)
        '        bitmap_green.SetPixel(i, j, Color.Black)
        '        bitmap_blue.SetPixel(i, j, Color.Black)
        '        bitmap_navy.SetPixel(i, j, Color.Black)
        '        bitmap_purple.SetPixel(i, j, Color.Black)
        '        bitmap_pink.SetPixel(i, j, Color.Black)

        '        If rule_red_rgb(color.R, color.G, color.B) = True Then
        '            bitmap.SetPixel(i, j, Color.Red)
        '            bitmap_red.SetPixel(i, j, Color.White)
        '            nxy_red(0) += 1
        '            nxy_red(1) += i
        '            nxy_red(2) += j
        '        End If

        '        If rule_orange_rgb(color.R, color.G, color.B) = True Then
        '            bitmap.SetPixel(i, j, Color.Orange)
        '            bitmap_orange.SetPixel(i, j, Color.White)
        '            nxy_orange(0) += 1
        '            nxy_orange(1) += i
        '            nxy_orange(2) += j
        '        End If

        '        If rule_yellow_rgb(color.R, color.G, color.B) = True Then
        '            bitmap.SetPixel(i, j, Color.Yellow)
        '            bitmap_yellow.SetPixel(i, j, Color.White)
        '            nxy_yellow(0) += 1
        '            nxy_yellow(1) += i
        '            nxy_yellow(2) += j
        '        End If

        '        If rule_green_rgb(color.R, color.G, color.B) = True Then
        '            bitmap.SetPixel(i, j, Color.Green)
        '            bitmap_green.SetPixel(i, j, Color.White)
        '            nxy_green(0) += 1
        '            nxy_green(1) += i
        '            nxy_green(2) += j
        '        End If

        '        If rule_blue_rgb(color.R, color.G, color.B) = True Then
        '            bitmap.SetPixel(i, j, Color.Blue)
        '            bitmap_blue.SetPixel(i, j, Color.White)
        '            nxy_blue(0) += 1
        '            nxy_blue(1) += i
        '            nxy_blue(2) += j
        '        End If

        '        If rule_navy_rgb(color.R, color.G, color.B) = True Then
        '            bitmap.SetPixel(i, j, Color.Navy)
        '            bitmap_navy.SetPixel(i, j, Color.White)
        '            nxy_navy(0) += 1
        '            nxy_navy(1) += i
        '            nxy_navy(2) += j
        '        End If

        '        If rule_purple_rgb(color.R, color.G, color.B) = True Then
        '            bitmap.SetPixel(i, j, Color.Purple)
        '            bitmap_purple.SetPixel(i, j, Color.White)
        '            nxy_purple(0) += 1
        '            nxy_purple(1) += i
        '            nxy_purple(2) += j
        '        End If

        '        If rule_pink_rgb(color.R, color.G, color.B) = True Then
        '            bitmap.SetPixel(i, j, Color.Pink)
        '            bitmap_pink.SetPixel(i, j, Color.White)
        '            nxy_pink(0) += 1
        '            nxy_pink(1) += i
        '            nxy_pink(2) += j
        '        End If

        '        color1 = bitmap1.GetPixel(i, j)
        '        resultcolor1 = Color.FromArgb(color1.R, color1.G, color1.B)
        '        hue1 = resultcolor1.GetHue()
        '        sat1 = resultcolor1.GetSaturation()
        '        bri1 = resultcolor1.GetBrightness()
        '        bitmap1.SetPixel(i, j, Color.Black)
        '        bitmap_red1.SetPixel(i, j, Color.Black)
        '        bitmap_orange1.SetPixel(i, j, Color.Black)
        '        bitmap_yellow1.SetPixel(i, j, Color.Black)
        '        bitmap_green1.SetPixel(i, j, Color.Black)
        '        bitmap_blue1.SetPixel(i, j, Color.Black)
        '        bitmap_navy1.SetPixel(i, j, Color.Black)
        '        bitmap_purple1.SetPixel(i, j, Color.Black)
        '        bitmap_pink1.SetPixel(i, j, Color.Black)
        '        If rule_red_hsb(hue1, sat1, bri1) = True Then
        '            bitmap_red1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Red)
        '            nxy_red(3) += 1
        '            nxy_red(4) += i
        '            nxy_red(5) += j
        '        ElseIf rule_orange_hsb(hue1, sat1, bri1) = True Then
        '            bitmap_orange1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Orange)
        '            nxy_orange(3) += 1
        '            nxy_orange(4) += i
        '            nxy_orange(5) += j
        '        ElseIf rule_yellow_hsb(hue1, sat1, bri1) = True Then
        '            bitmap_yellow1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Yellow)
        '            nxy_yellow(3) += 1
        '            nxy_yellow(4) += i
        '            nxy_yellow(5) += j
        '        ElseIf rule_green_hsb(hue1, sat1, bri1) = True Then
        '            bitmap_green1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Green)
        '            nxy_green(3) += 1
        '            nxy_green(4) += i
        '            nxy_green(5) += j
        '        ElseIf rule_blue_hsb(hue1, sat1, bri1) = True Then
        '            bitmap_blue1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Blue)
        '            nxy_blue(3) += 1
        '            nxy_blue(4) += i
        '            nxy_blue(5) += j
        '        ElseIf rule_navy_hsb(hue1, sat1, bri1) = True Then
        '            bitmap_navy1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Navy)
        '            nxy_navy(3) += 1
        '            nxy_navy(4) += i
        '            nxy_navy(5) += j
        '        ElseIf rule_purple_hsb(hue1, sat1, bri1) = True Then
        '            bitmap_purple1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Purple)
        '            nxy_purple(3) += 1
        '            nxy_purple(4) += i
        '            nxy_purple(5) += j
        '        ElseIf rule_pink_hsb(hue1, sat1, bri1) = True Then
        '            bitmap_pink1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Pink)
        '            nxy_pink(3) += 1
        '            nxy_pink(4) += i
        '            nxy_pink(5) += j
        '        End If
        '    Next
        'Next

        'For i As Integer = 0 To bitmap.Width - 1
        '    For j As Integer = 0 To bitmap.Height - 1
        '        'kiri
        '        color = bitmap.GetPixel(i, j)
        '        resultcolor = Color.FromArgb(color.R, color.G, color.B)
        '        hue = resultcolor.GetHue()
        '        sat = resultcolor.GetSaturation()
        '        bri = resultcolor.GetBrightness()
        '        bitmap.SetPixel(i, j, Color.Black)
        '        bitmap_red.SetPixel(i, j, Color.Black)
        '        bitmap_orange.SetPixel(i, j, Color.Black)
        '        bitmap_yellow.SetPixel(i, j, Color.Black)
        '        bitmap_green.SetPixel(i, j, Color.Black)
        '        bitmap_blue.SetPixel(i, j, Color.Black)
        '        bitmap_navy.SetPixel(i, j, Color.Black)
        '        bitmap_purple.SetPixel(i, j, Color.Black)
        '        bitmap_pink.SetPixel(i, j, Color.Black)

        '        If rule_red_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
        '            bitmap.SetPixel(i, j, Color.Red)
        '            bitmap_red.SetPixel(i, j, Color.White)
        '            nxy_red(0) += 1
        '            nxy_red(1) += i
        '            nxy_red(2) += j
        '        End If

        '        If rule_orange_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
        '            bitmap.SetPixel(i, j, Color.Orange)
        '            bitmap_orange.SetPixel(i, j, Color.White)
        '            nxy_orange(0) += 1
        '            nxy_orange(1) += i
        '            nxy_orange(2) += j
        '        End If

        '        If rule_yellow_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
        '            bitmap.SetPixel(i, j, Color.Yellow)
        '            bitmap_yellow.SetPixel(i, j, Color.White)
        '            nxy_yellow(0) += 1
        '            nxy_yellow(1) += i
        '            nxy_yellow(2) += j
        '        End If

        '        If rule_green_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
        '            bitmap.SetPixel(i, j, Color.Green)
        '            bitmap_green.SetPixel(i, j, Color.White)
        '            nxy_green(0) += 1
        '            nxy_green(1) += i
        '            nxy_green(2) += j
        '        End If

        '        If rule_blue_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
        '            bitmap.SetPixel(i, j, Color.Blue)
        '            bitmap_blue.SetPixel(i, j, Color.White)
        '            nxy_blue(0) += 1
        '            nxy_blue(1) += i
        '            nxy_blue(2) += j
        '        End If

        '        If rule_navy_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
        '            bitmap.SetPixel(i, j, Color.Navy)
        '            bitmap_navy.SetPixel(i, j, Color.White)
        '            nxy_navy(0) += 1
        '            nxy_navy(1) += i
        '            nxy_navy(2) += j
        '        End If

        '        If rule_purple_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
        '            bitmap.SetPixel(i, j, Color.Purple)
        '            bitmap_purple.SetPixel(i, j, Color.White)
        '            nxy_purple(0) += 1
        '            nxy_purple(1) += i
        '            nxy_purple(2) += j
        '        End If

        '        If rule_pink_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
        '            bitmap.SetPixel(i, j, Color.Pink)
        '            bitmap_pink.SetPixel(i, j, Color.White)
        '            nxy_pink(0) += 1
        '            nxy_pink(1) += i
        '            nxy_pink(2) += j
        '        End If

        '        'kanan
        '        color1 = bitmap1.GetPixel(i, j)
        '        resultcolor1 = Color.FromArgb(color1.R, color1.G, color1.B)
        '        hue1 = resultcolor1.GetHue()
        '        sat1 = resultcolor1.GetSaturation()
        '        bri1 = resultcolor1.GetBrightness()
        '        bitmap1.SetPixel(i, j, Color.Black)
        '        bitmap_red1.SetPixel(i, j, Color.Black)
        '        bitmap_orange1.SetPixel(i, j, Color.Black)
        '        bitmap_yellow1.SetPixel(i, j, Color.Black)
        '        bitmap_green1.SetPixel(i, j, Color.Black)
        '        bitmap_blue1.SetPixel(i, j, Color.Black)
        '        bitmap_navy1.SetPixel(i, j, Color.Black)
        '        bitmap_purple1.SetPixel(i, j, Color.Black)
        '        bitmap_pink1.SetPixel(i, j, Color.Black)
        '        If rule_red_rgb_or_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
        '            bitmap_red1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Red)
        '            nxy_red(3) += 1
        '            nxy_red(4) += i
        '            nxy_red(5) += j
        '        ElseIf rule_orange_rgb_or_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
        '            bitmap_orange1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Orange)
        '            nxy_orange(3) += 1
        '            nxy_orange(4) += i
        '            nxy_orange(5) += j
        '        ElseIf rule_yellow_rgb_or_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
        '            bitmap_yellow1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Yellow)
        '            nxy_yellow(3) += 1
        '            nxy_yellow(4) += i
        '            nxy_yellow(5) += j
        '        ElseIf rule_green_rgb_or_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
        '            bitmap_green1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Green)
        '            nxy_green(3) += 1
        '            nxy_green(4) += i
        '            nxy_green(5) += j
        '        ElseIf rule_blue_rgb_or_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
        '            bitmap_blue1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Blue)
        '            nxy_blue(3) += 1
        '            nxy_blue(4) += i
        '            nxy_blue(5) += j
        '        ElseIf rule_navy_rgb_or_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
        '            bitmap_navy1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Navy)
        '            nxy_navy(3) += 1
        '            nxy_navy(4) += i
        '            nxy_navy(5) += j
        '        ElseIf rule_purple_rgb_or_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
        '            bitmap_purple1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Purple)
        '            nxy_purple(3) += 1
        '            nxy_purple(4) += i
        '            nxy_purple(5) += j
        '        ElseIf rule_pink_rgb_or_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
        '            bitmap_pink1.SetPixel(i, j, Color.White)
        '            bitmap1.SetPixel(i, j, Color.Pink)
        '            nxy_pink(3) += 1
        '            nxy_pink(4) += i
        '            nxy_pink(5) += j
        '        End If
        '    Next
        'Next


        For i As Integer = 0 To bitmap.Width - 1
            For j As Integer = 0 To bitmap.Height - 1
                'kiri
                color = bitmap.GetPixel(i, j)
                resultcolor = Color.FromArgb(color.R, color.G, color.B)
                hue = resultcolor.GetHue()
                sat = resultcolor.GetSaturation()
                bri = resultcolor.GetBrightness()
                bitmap.SetPixel(i, j, Color.Black)
                bitmap_red.SetPixel(i, j, Color.Black)
                bitmap_orange.SetPixel(i, j, Color.Black)
                bitmap_yellow.SetPixel(i, j, Color.Black)
                bitmap_green.SetPixel(i, j, Color.Black)
                bitmap_blue.SetPixel(i, j, Color.Black)
                bitmap_navy.SetPixel(i, j, Color.Black)
                bitmap_purple.SetPixel(i, j, Color.Black)
                bitmap_pink.SetPixel(i, j, Color.Black)

                If rule_red_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                    bitmap.SetPixel(i, j, Color.Red)
                    bitmap_red.SetPixel(i, j, Color.White)
                    nxy_red(0) += 1
                    nxy_red(1) += i
                    nxy_red(2) += j
                End If

                If rule_orange_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                    bitmap.SetPixel(i, j, Color.Orange)
                    bitmap_orange.SetPixel(i, j, Color.White)
                    nxy_orange(0) += 1
                    nxy_orange(1) += i
                    nxy_orange(2) += j
                End If

                If rule_yellow_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                    bitmap.SetPixel(i, j, Color.Yellow)
                    bitmap_yellow.SetPixel(i, j, Color.White)
                    nxy_yellow(0) += 1
                    nxy_yellow(1) += i
                    nxy_yellow(2) += j
                End If

                If rule_green_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                    bitmap.SetPixel(i, j, Color.Green)
                    bitmap_green.SetPixel(i, j, Color.White)
                    nxy_green(0) += 1
                    nxy_green(1) += i
                    nxy_green(2) += j
                End If

                If rule_blue_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                    bitmap.SetPixel(i, j, Color.Blue)
                    bitmap_blue.SetPixel(i, j, Color.White)
                    nxy_blue(0) += 1
                    nxy_blue(1) += i
                    nxy_blue(2) += j
                End If

                If rule_navy_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                    bitmap.SetPixel(i, j, Color.Navy)
                    bitmap_navy.SetPixel(i, j, Color.White)
                    nxy_navy(0) += 1
                    nxy_navy(1) += i
                    nxy_navy(2) += j
                End If

                If rule_purple_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                    bitmap.SetPixel(i, j, Color.Purple)
                    bitmap_purple.SetPixel(i, j, Color.White)
                    nxy_purple(0) += 1
                    nxy_purple(1) += i
                    nxy_purple(2) += j
                End If

                If rule_pink_rgb_and_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                    bitmap.SetPixel(i, j, Color.Pink)
                    bitmap_pink.SetPixel(i, j, Color.White)
                    nxy_pink(0) += 1
                    nxy_pink(1) += i
                    nxy_pink(2) += j
                End If

                'kanan
                color1 = bitmap1.GetPixel(i, j)
                resultcolor1 = Color.FromArgb(color1.R, color1.G, color1.B)
                hue1 = resultcolor1.GetHue()
                sat1 = resultcolor1.GetSaturation()
                bri1 = resultcolor1.GetBrightness()
                bitmap1.SetPixel(i, j, Color.Black)
                bitmap_red1.SetPixel(i, j, Color.Black)
                bitmap_orange1.SetPixel(i, j, Color.Black)
                bitmap_yellow1.SetPixel(i, j, Color.Black)
                bitmap_green1.SetPixel(i, j, Color.Black)
                bitmap_blue1.SetPixel(i, j, Color.Black)
                bitmap_navy1.SetPixel(i, j, Color.Black)
                bitmap_purple1.SetPixel(i, j, Color.Black)
                bitmap_pink1.SetPixel(i, j, Color.Black)
                If rule_red_rgb_and_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
                    bitmap_red1.SetPixel(i, j, Color.White)
                    bitmap1.SetPixel(i, j, Color.Red)
                    nxy_red(3) += 1
                    nxy_red(4) += i
                    nxy_red(5) += j
                ElseIf rule_orange_rgb_and_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
                    bitmap_orange1.SetPixel(i, j, Color.White)
                    bitmap1.SetPixel(i, j, Color.Orange)
                    nxy_orange(3) += 1
                    nxy_orange(4) += i
                    nxy_orange(5) += j
                ElseIf rule_yellow_rgb_and_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
                    bitmap_yellow1.SetPixel(i, j, Color.White)
                    bitmap1.SetPixel(i, j, Color.Yellow)
                    nxy_yellow(3) += 1
                    nxy_yellow(4) += i
                    nxy_yellow(5) += j
                ElseIf rule_green_rgb_and_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
                    bitmap_green1.SetPixel(i, j, Color.White)
                    bitmap1.SetPixel(i, j, Color.Green)
                    nxy_green(3) += 1
                    nxy_green(4) += i
                    nxy_green(5) += j
                ElseIf rule_blue_rgb_and_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
                    bitmap_blue1.SetPixel(i, j, Color.White)
                    bitmap1.SetPixel(i, j, Color.Blue)
                    nxy_blue(3) += 1
                    nxy_blue(4) += i
                    nxy_blue(5) += j
                ElseIf rule_navy_rgb_and_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
                    bitmap_navy1.SetPixel(i, j, Color.White)
                    bitmap1.SetPixel(i, j, Color.Navy)
                    nxy_navy(3) += 1
                    nxy_navy(4) += i
                    nxy_navy(5) += j
                ElseIf rule_purple_rgb_and_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
                    bitmap_purple1.SetPixel(i, j, Color.White)
                    bitmap1.SetPixel(i, j, Color.Purple)
                    nxy_purple(3) += 1
                    nxy_purple(4) += i
                    nxy_purple(5) += j
                ElseIf rule_pink_rgb_and_hsb(color1.R, color1.G, color1.B, hue1, sat1, bri1) = True Then
                    bitmap_pink1.SetPixel(i, j, Color.White)
                    bitmap1.SetPixel(i, j, Color.Pink)
                    nxy_pink(3) += 1
                    nxy_pink(4) += i
                    nxy_pink(5) += j
                End If
            Next
        Next

        'rule cadangan kiri-------------------------------------------------------------------
        If nxy_red(0) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue = resultcolor.GetHue()
                    sat = resultcolor.GetSaturation()
                    bri = resultcolor.GetBrightness()
                    If rule_red_rgb_or_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                        bitmap.SetPixel(i, j, Color.Red)
                        bitmap_red.SetPixel(i, j, Color.White)
                        nxy_red(0) += 1
                        nxy_red(1) += i
                        nxy_red(2) += j
                    End If
                Next
            Next
        End If

        If nxy_orange(0) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue = resultcolor.GetHue()
                    sat = resultcolor.GetSaturation()
                    bri = resultcolor.GetBrightness()
                    If rule_orange_rgb_or_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                        bitmap.SetPixel(i, j, Color.Orange)
                        bitmap_orange.SetPixel(i, j, Color.White)
                        nxy_orange(0) += 1
                        nxy_orange(1) += i
                        nxy_orange(2) += j
                    End If
                Next
            Next
        End If

        If nxy_yellow(0) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue = resultcolor.GetHue()
                    sat = resultcolor.GetSaturation()
                    bri = resultcolor.GetBrightness()
                    If rule_yellow_rgb_or_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                        bitmap.SetPixel(i, j, Color.Yellow)
                        bitmap_yellow.SetPixel(i, j, Color.White)
                        nxy_yellow(0) += 1
                        nxy_yellow(1) += i
                        nxy_yellow(2) += j
                    End If
                Next
            Next
        End If

        If nxy_green(0) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue = resultcolor.GetHue()
                    sat = resultcolor.GetSaturation()
                    bri = resultcolor.GetBrightness()
                    If rule_green_rgb_or_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                        bitmap.SetPixel(i, j, Color.Green)
                        bitmap_green.SetPixel(i, j, Color.White)
                        nxy_green(0) += 1
                        nxy_green(1) += i
                        nxy_green(2) += j
                    End If
                Next
            Next
        End If

        If nxy_blue(0) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue = resultcolor.GetHue()
                    sat = resultcolor.GetSaturation()
                    bri = resultcolor.GetBrightness()
                    If rule_blue_rgb_or_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                        bitmap.SetPixel(i, j, Color.Blue)
                        bitmap_blue.SetPixel(i, j, Color.White)
                        nxy_blue(0) += 1
                        nxy_blue(1) += i
                        nxy_blue(2) += j
                    End If
                Next
            Next
        End If

        If nxy_navy(0) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue = resultcolor.GetHue()
                    sat = resultcolor.GetSaturation()
                    bri = resultcolor.GetBrightness()
                    If rule_navy_rgb_or_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                        bitmap.SetPixel(i, j, Color.Navy)
                        bitmap_navy.SetPixel(i, j, Color.White)
                        nxy_navy(0) += 1
                        nxy_navy(1) += i
                        nxy_navy(2) += j
                    End If
                Next
            Next
        End If

        If nxy_purple(0) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue = resultcolor.GetHue()
                    sat = resultcolor.GetSaturation()
                    bri = resultcolor.GetBrightness()
                    If rule_purple_rgb_or_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                        bitmap.SetPixel(i, j, Color.Purple)
                        bitmap_purple.SetPixel(i, j, Color.White)
                        nxy_purple(0) += 1
                        nxy_purple(1) += i
                        nxy_purple(2) += j
                    End If
                Next
            Next
        End If

        If nxy_pink(0) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue = resultcolor.GetHue()
                    sat = resultcolor.GetSaturation()
                    bri = resultcolor.GetBrightness()
                    If rule_pink_rgb_or_hsb(color.R, color.G, color.B, hue, sat, bri) = True Then
                        bitmap.SetPixel(i, j, Color.Pink)
                        bitmap_pink.SetPixel(i, j, Color.White)
                        nxy_pink(0) += 1
                        nxy_pink(1) += i
                        nxy_pink(2) += j
                    End If
                Next
            Next
        End If
        '-----------------------------------------------------------------------------------------

        'rule cadangan kanan-----------------------------------------------------------------------
        If nxy_red(3) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap1_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue1 = resultcolor.GetHue()
                    sat1 = resultcolor.GetSaturation()
                    bri1 = resultcolor.GetBrightness()
                    If rule_red_rgb_or_hsb(color.R, color.G, color.B, hue1, sat1, bri1) = True Then
                        bitmap1.SetPixel(i, j, Color.Red)
                        bitmap_red1.SetPixel(i, j, Color.White)
                        nxy_red(3) += 1
                        nxy_red(4) += i
                        nxy_red(5) += j
                    End If
                Next
            Next
        End If

        If nxy_orange(3) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap1_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue1 = resultcolor.GetHue()
                    sat1 = resultcolor.GetSaturation()
                    bri1 = resultcolor.GetBrightness()
                    If rule_orange_rgb_or_hsb(color.R, color.G, color.B, hue1, sat1, bri1) = True Then
                        bitmap1.SetPixel(i, j, Color.Orange)
                        bitmap_orange1.SetPixel(i, j, Color.White)
                        nxy_orange(3) += 1
                        nxy_orange(4) += i
                        nxy_orange(5) += j
                    End If
                Next
            Next
        End If

        If nxy_yellow(3) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap1_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue1 = resultcolor.GetHue()
                    sat1 = resultcolor.GetSaturation()
                    bri1 = resultcolor.GetBrightness()
                    If rule_yellow_rgb_or_hsb(color.R, color.G, color.B, hue1, sat1, bri1) = True Then
                        bitmap1.SetPixel(i, j, Color.Yellow)
                        bitmap_yellow1.SetPixel(i, j, Color.White)
                        nxy_yellow(3) += 1
                        nxy_yellow(4) += i
                        nxy_yellow(5) += j
                    End If
                Next
            Next
        End If

        If nxy_green(3) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap1_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue1 = resultcolor.GetHue()
                    sat1 = resultcolor.GetSaturation()
                    bri1 = resultcolor.GetBrightness()
                    If rule_green_rgb_or_hsb(color.R, color.G, color.B, hue1, sat1, bri1) = True Then
                        bitmap1.SetPixel(i, j, Color.Green)
                        bitmap_green1.SetPixel(i, j, Color.White)
                        nxy_green(3) += 1
                        nxy_green(4) += i
                        nxy_green(5) += j
                    End If
                Next
            Next
        End If

        If nxy_blue(3) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap1_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue1 = resultcolor.GetHue()
                    sat1 = resultcolor.GetSaturation()
                    bri1 = resultcolor.GetBrightness()
                    If rule_blue_rgb_or_hsb(color.R, color.G, color.B, hue1, sat1, bri1) = True Then
                        bitmap1.SetPixel(i, j, Color.Blue)
                        bitmap_blue1.SetPixel(i, j, Color.White)
                        nxy_blue(3) += 1
                        nxy_blue(4) += i
                        nxy_blue(5) += j
                    End If
                Next
            Next
        End If

        If nxy_navy(3) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap1_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue1 = resultcolor.GetHue()
                    sat1 = resultcolor.GetSaturation()
                    bri1 = resultcolor.GetBrightness()
                    If rule_navy_rgb_or_hsb(color.R, color.G, color.B, hue1, sat1, bri1) = True Then
                        bitmap1.SetPixel(i, j, Color.Navy)
                        bitmap_navy1.SetPixel(i, j, Color.White)
                        nxy_navy(3) += 1
                        nxy_navy(4) += i
                        nxy_navy(5) += j
                    End If
                Next
            Next
        End If

        If nxy_purple(3) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap1_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue1 = resultcolor.GetHue()
                    sat1 = resultcolor.GetSaturation()
                    bri1 = resultcolor.GetBrightness()
                    If rule_purple_rgb_or_hsb(color.R, color.G, color.B, hue1, sat1, bri1) = True Then
                        bitmap1.SetPixel(i, j, Color.Purple)
                        bitmap_purple1.SetPixel(i, j, Color.White)
                        nxy_purple(3) += 1
                        nxy_purple(4) += i
                        nxy_purple(5) += j
                    End If
                Next
            Next
        End If

        If nxy_pink(3) = 0 Then
            For i As Integer = 0 To bitmap.Width - 1
                For j As Integer = 0 To bitmap.Height - 1
                    color = bitmap1_clone.GetPixel(i, j)
                    resultcolor = Color.FromArgb(color.R, color.G, color.B)
                    hue1 = resultcolor.GetHue()
                    sat1 = resultcolor.GetSaturation()
                    bri1 = resultcolor.GetBrightness()
                    If rule_pink_rgb_or_hsb(color.R, color.G, color.B, hue1, sat1, bri1) = True Then
                        bitmap1.SetPixel(i, j, Color.Pink)
                        bitmap_pink1.SetPixel(i, j, Color.White)
                        nxy_pink(3) += 1
                        nxy_pink(4) += i
                        nxy_pink(5) += j
                    End If
                Next
            Next
        End If
        '-----------------------------------------------------------------------------------------


        PictureBox1.Image = bitmap
        PictureBox2.Image = bitmap_red
        PictureBox3.Image = bitmap_orange
        PictureBox4.Image = bitmap_yellow
        PictureBox5.Image = bitmap_green
        PictureBox6.Image = bitmap_blue
        PictureBox7.Image = bitmap_navy
        PictureBox8.Image = bitmap_purple
        PictureBox9.Image = bitmap_pink

        PictureBox10.Image = bitmap1
        PictureBox11.Image = bitmap_red1
        PictureBox12.Image = bitmap_orange1
        PictureBox13.Image = bitmap_yellow1
        PictureBox14.Image = bitmap_green1
        PictureBox15.Image = bitmap_blue1
        PictureBox16.Image = bitmap_navy1
        PictureBox17.Image = bitmap_purple1
        PictureBox18.Image = bitmap_pink1
    End Sub
    Sub selecteditem(ByRef items As Object, ByRef x As Integer, ByRef y As Integer, ByRef x1 As Integer, ByRef y1 As Integer)
        If items = "Red" Then
            x = nxy_red(1) / nxy_red(0)
            y = nxy_red(2) / nxy_red(0)
            x1 = nxy_red(4) / nxy_red(3)
            y1 = nxy_red(5) / nxy_red(3)
        ElseIf items = "Orange" Then
            x = nxy_orange(1) / nxy_orange(0)
            y = nxy_orange(2) / nxy_orange(0)
            x1 = nxy_orange(4) / nxy_orange(3)
            y1 = nxy_orange(5) / nxy_orange(3)
        ElseIf items = "Yellow" Then
            x = nxy_yellow(1) / nxy_yellow(0)
            y = nxy_yellow(2) / nxy_yellow(0)
            x1 = nxy_yellow(4) / nxy_yellow(3)
            y1 = nxy_yellow(5) / nxy_yellow(3)
        ElseIf items = "Green" Then
            x = nxy_green(1) / nxy_green(0)
            y = nxy_green(2) / nxy_green(0)
            x1 = nxy_green(4) / nxy_green(3)
            y1 = nxy_green(5) / nxy_green(3)
        ElseIf items = "Blue" Then
            x = nxy_blue(1) / nxy_blue(0)
            y = nxy_blue(2) / nxy_blue(0)
            x1 = nxy_blue(4) / nxy_blue(3)
            y1 = nxy_blue(5) / nxy_blue(3)
        ElseIf items = "Navy" Then
            x = nxy_navy(1) / nxy_navy(0)
            y = nxy_navy(2) / nxy_navy(0)
            x1 = nxy_navy(4) / nxy_navy(3)
            y1 = nxy_navy(5) / nxy_navy(3)
        ElseIf items = "Purple" Then
            x = nxy_purple(1) / nxy_purple(0)
            y = nxy_purple(2) / nxy_purple(0)
            x1 = nxy_purple(4) / nxy_purple(3)
            y1 = nxy_purple(5) / nxy_purple(3)
        ElseIf items = "Pink" Then
            x = nxy_pink(1) / nxy_pink(0)
            y = nxy_pink(2) / nxy_pink(0)
            x1 = nxy_pink(4) / nxy_pink(3)
            y1 = nxy_pink(5) / nxy_pink(3)
        End If
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        ListView1.GridLines = True
        ListView1.View = View.Details
        ListView1.AllowColumnReorder = True
        ListView1.Columns.Add("Titik", 75)
        ListView1.Columns.Add("x citra kiri", 75)
        ListView1.Columns.Add("y citra kiri", 75)
        ListView1.Columns.Add("x citra kanan", 75)
        ListView1.Columns.Add("y citra kanan", 75)

        Dim A0 As New ListViewItem("Titik A", 0)
        Dim B1 As New ListViewItem("Titik B", 1)
        Dim C2 As New ListViewItem("Titik C", 2)
        Dim D3 As New ListViewItem("Titik D", 3)
        Dim E4 As New ListViewItem("Titik E", 4)
        Dim F5 As New ListViewItem("Titik F", 5)
        Dim G6 As New ListViewItem("Titik G", 6)
        Dim H7 As New ListViewItem("Titik H", 7)

        selecteditem(ComboBox1.SelectedItem, x(0), y(0), x1(0), y1(0))
        selecteditem(ComboBox2.SelectedItem, x(1), y(1), x1(1), y1(1))
        selecteditem(ComboBox3.SelectedItem, x(2), y(2), x1(2), y1(2))
        selecteditem(ComboBox4.SelectedItem, x(3), y(3), x1(3), y1(3))
        selecteditem(ComboBox5.SelectedItem, x(4), y(4), x1(4), y1(4))
        selecteditem(ComboBox6.SelectedItem, x(5), y(5), x1(5), y1(5))
        selecteditem(ComboBox7.SelectedItem, x(6), y(6), x1(6), y1(6))
        selecteditem(ComboBox8.SelectedItem, x(7), y(7), x1(7), y1(7))

        A0.SubItems.Add(x(0))
        A0.SubItems.Add(y(0))
        A0.SubItems.Add(x1(0))
        A0.SubItems.Add(y1(0))
        B1.SubItems.Add(x(1))
        B1.SubItems.Add(y(1))
        B1.SubItems.Add(x1(1))
        B1.SubItems.Add(y1(1))
        C2.SubItems.Add(x(2))
        C2.SubItems.Add(y(2))
        C2.SubItems.Add(x1(2))
        C2.SubItems.Add(y1(2))
        D3.SubItems.Add(x(3))
        D3.SubItems.Add(y(3))
        D3.SubItems.Add(x1(3))
        D3.SubItems.Add(y1(3))
        E4.SubItems.Add(x(4))
        E4.SubItems.Add(y(4))
        E4.SubItems.Add(x1(4))
        E4.SubItems.Add(y1(4))
        F5.SubItems.Add(x(5))
        F5.SubItems.Add(y(5))
        F5.SubItems.Add(x1(5))
        F5.SubItems.Add(y1(5))
        G6.SubItems.Add(x(6))
        G6.SubItems.Add(y(6))
        G6.SubItems.Add(x1(6))
        G6.SubItems.Add(y1(6))
        H7.SubItems.Add(x(7))
        H7.SubItems.Add(y(7))
        H7.SubItems.Add(x1(7))
        H7.SubItems.Add(y1(7))
        ListView1.Items.Clear()
        ListView1.Items.AddRange(New ListViewItem() {A0, B1, C2, D3, E4, F5, G6, H7})
        Me.Controls.Add(ListView1)
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        ListView2.GridLines = True
        ListView2.View = View.Details
        ListView2.AllowColumnReorder = True
        ListView2.Columns.Add("Titik", 75)
        ListView2.Columns.Add("X", 50)
        ListView2.Columns.Add("Y", 50)
        ListView2.Columns.Add("Z", 50)

        Dim A0 As New ListViewItem("Titik A", 0)
        Dim B1 As New ListViewItem("Titik B", 1)
        Dim C2 As New ListViewItem("Titik C", 2)
        Dim D3 As New ListViewItem("Titik D", 3)
        Dim E4 As New ListViewItem("Titik E", 4)
        Dim F5 As New ListViewItem("Titik F", 5)
        Dim G6 As New ListViewItem("Titik G", 6)
        Dim H7 As New ListViewItem("Titik H", 7)

        Dim temp As New ListViewItem

        Dim baseline As Single
        Dim fokus As Single
        Single.TryParse(NumericUpDown1.Text, baseline)
        Single.TryParse(NumericUpDown2.Text, fokus)
        'isi pakai koma
        'MessageBox.Show(baseline.ToString() + " " + fokus.ToString())
        ''Dim baseline As Single = 200
        ''Dim fokus As Single = 1086.35

        For i As Integer = 0 To 7
            If i = 0 Then
                temp = A0
            ElseIf i = 1 Then
                temp = B1
            ElseIf i = 2 Then
                temp = C2
            ElseIf i = 3 Then
                temp = D3
            ElseIf i = 4 Then
                temp = E4
            ElseIf i = 5 Then
                temp = F5
            ElseIf i = 6 Then
                temp = G6
            ElseIf i = 7 Then
                temp = H7
            End If
            temp.SubItems.Add(x(i))
            temp.SubItems.Add(y(i))
            temp.SubItems.Add(x1(i))
            temp.SubItems.Add(y1(i))
            Z_3d(i) = Round(baseline * fokus / (x(i) - x1(i)), 3)
            temp.SubItems.Add(Z_3d(i))
            X_3d(i) = Round(x(i) * Z_3d(i) / fokus, 3)
            temp.SubItems.Add(x(i))
            Y_3d(i) = Round(y(i) * Z_3d(i) / fokus, 3)
            temp.SubItems.Add(y(i))
        Next
        ListView2.Items.Clear()
        ListView2.Items.AddRange(New ListViewItem() {A0, B1, C2, D3, E4, F5, G6, H7})
        Me.Controls.Add(ListView2)

    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Rekonstruksi_3d.Show()
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        Dim xOriginal As Integer
        Dim yOriginal As Integer
        Dim zOriginal As Integer
        Integer.TryParse(NumericUpDown3.Text, xOriginal)
        Integer.TryParse(NumericUpDown4.Text, yOriginal)
        Integer.TryParse(NumericUpDown5.Text, zOriginal)
        'MessageBox.Show(xOriginal.ToString() + " " + yOriginal.ToString() + " " + zOriginal.ToString())
        ListView3.GridLines = True
        ListView3.View = View.Details
        ListView3.AllowColumnReorder = True
        ListView3.Columns.Add("Rusuk", 75)
        ListView3.Columns.Add("Ukuran Asli", 75)
        ListView3.Columns.Add("Ukuran Rekonstruksi", 100)
        ListView3.Columns.Add("Error(%)", 75)

        Dim AB As New ListViewItem("Rusuk AB", 0)
        Dim EF As New ListViewItem("Rusuk EF", 1)
        Dim GH As New ListViewItem("Rusuk GH", 2)
        Dim CD As New ListViewItem("Rusuk CD", 3)
        Dim AE As New ListViewItem("Rusuk AE", 4)
        Dim BF As New ListViewItem("Rusuk BF", 5)
        Dim CG As New ListViewItem("Rusuk CG", 6)
        Dim DH As New ListViewItem("Rusuk DH", 7)
        Dim AD As New ListViewItem("Rusuk AD", 8)
        Dim BC As New ListViewItem("Rusuk BC", 9)
        Dim FG As New ListViewItem("Rusuk FG", 10)
        Dim EH As New ListViewItem("Rusuk EH", 11)
        Dim rata2error As New ListViewItem("Rata-rata Error", 12)

        Dim rusuk_ab As Integer = Abs(X_3d(0) - X_3d(1))
        Dim rusuk_ef As Integer = Abs(X_3d(4) - X_3d(5))
        Dim rusuk_gh As Integer = Abs(X_3d(6) - X_3d(7))
        Dim rusuk_cd As Integer = Abs(X_3d(2) - X_3d(3))
        Dim rusuk_ae As Integer = Abs(Y_3d(0) - Y_3d(4))
        Dim rusuk_bf As Integer = Abs(Y_3d(1) - Y_3d(5))
        Dim rusuk_cg As Integer = Abs(Y_3d(2) - Y_3d(6))
        Dim rusuk_dh As Integer = Abs(Y_3d(3) - Y_3d(7))
        Dim rusuk_ad As Integer = Abs(Z_3d(0) - Z_3d(3))
        Dim rusuk_bc As Integer = Abs(Z_3d(1) - Z_3d(2))
        Dim rusuk_fg As Integer = Abs(Z_3d(5) - Z_3d(6))
        Dim rusuk_eh As Integer = Abs(Z_3d(4) - Z_3d(7))

        Dim error_ab As Integer = Abs((rusuk_ab - xOriginal) * 100 / xOriginal)
        Dim error_ef As Integer = Abs((rusuk_ef - xOriginal) * 100 / xOriginal)
        Dim error_gh As Integer = Abs((rusuk_gh - xOriginal) * 100 / xOriginal)
        Dim error_cd As Integer = Abs((rusuk_cd - xOriginal) * 100 / xOriginal)
        Dim error_ae As Integer = Abs((rusuk_ae - yOriginal) * 100 / yOriginal)
        Dim error_bf As Integer = Abs((rusuk_bf - yOriginal) * 100 / yOriginal)
        Dim error_cg As Integer = Abs((rusuk_cg - yOriginal) * 100 / yOriginal)
        Dim error_dh As Integer = Abs((rusuk_dh - yOriginal) * 100 / yOriginal)
        Dim error_ad As Integer = Abs((rusuk_ad - zOriginal) * 100 / zOriginal)
        Dim error_bc As Integer = Abs((rusuk_bc - zOriginal) * 100 / zOriginal)
        Dim error_fg As Integer = Abs((rusuk_fg - zOriginal) * 100 / zOriginal)
        Dim error_eh As Integer = Abs((rusuk_eh - zOriginal) * 100 / zOriginal)

        AB.SubItems.Add(xOriginal)
        EF.SubItems.Add(xOriginal)
        GH.SubItems.Add(xOriginal)
        CD.SubItems.Add(xOriginal)
        AE.SubItems.Add(yOriginal)
        BF.SubItems.Add(yOriginal)
        CG.SubItems.Add(yOriginal)
        DH.SubItems.Add(yOriginal)
        AD.SubItems.Add(zOriginal)
        BC.SubItems.Add(zOriginal)
        FG.SubItems.Add(zOriginal)
        EH.SubItems.Add(zOriginal)
        rata2error.SubItems.Add("")

        AB.SubItems.Add(rusuk_ab)
        EF.SubItems.Add(rusuk_ef)
        GH.SubItems.Add(rusuk_gh)
        CD.SubItems.Add(rusuk_cd)
        AE.SubItems.Add(rusuk_ae)
        BF.SubItems.Add(rusuk_bf)
        CG.SubItems.Add(rusuk_cg)
        DH.SubItems.Add(rusuk_dh)
        AD.SubItems.Add(rusuk_ad)
        BC.SubItems.Add(rusuk_bc)
        FG.SubItems.Add(rusuk_fg)
        EH.SubItems.Add(rusuk_eh)
        rata2error.SubItems.Add("")

        AB.SubItems.Add(error_ab)
        EF.SubItems.Add(error_ef)
        GH.SubItems.Add(error_gh)
        CD.SubItems.Add(error_cd)
        AE.SubItems.Add(error_ae)
        BF.SubItems.Add(error_bf)
        CG.SubItems.Add(error_cg)
        DH.SubItems.Add(error_dh)
        AD.SubItems.Add(error_ad)
        BC.SubItems.Add(error_bc)
        FG.SubItems.Add(error_fg)
        EH.SubItems.Add(error_eh)
        rata2error.SubItems.Add(Round((error_ab + error_ef + error_gh + error_cd + error_ae + error_bf + error_cg + error_dh + error_ad + error_bc + error_fg + error_eh) / 12, 3))

        ListView3.Items.Clear()
        ListView3.Items.AddRange(New ListViewItem() {AB, EF, GH, CD, AE, BF, CG, DH, AD, BC, FG, EH, rata2error})
        Me.Controls.Add(ListView3)
    End Sub

End Class
