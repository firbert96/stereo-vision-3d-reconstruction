<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class Kamera
    Inherits System.Windows.Forms.Form

    'Form overrides dispose to clean up the component list.
    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing Then
                StopPreview()
                LeftImage?.Dispose()
                RightImage?.Dispose()
            End If
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    'Required by the Windows Form Designer
    Private components As System.ComponentModel.IContainer

    'NOTE: The following procedure is required by the Windows Form Designer
    'It can be modified using the Windows Form Designer.  
    'Do not modify it using the code editor.
    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.components = New System.ComponentModel.Container()
        Me.Timer1 = New System.Windows.Forms.Timer(Me.components)
        Me.ImageBox1 = New Emgu.CV.UI.ImageBox()
        Me.ImageBox2 = New Emgu.CV.UI.ImageBox()
        Me.Button1 = New System.Windows.Forms.Button()
        Me.PictureBox1 = New System.Windows.Forms.PictureBox()
        Me.PictureBox2 = New System.Windows.Forms.PictureBox()
        Me.Button2 = New System.Windows.Forms.Button()
        CType(Me.ImageBox1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.ImageBox2, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.PictureBox1, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.PictureBox2, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        'Timer1
        '
        '
        'ImageBox1
        '
        Me.ImageBox1.Location = New System.Drawing.Point(13, 13)
        Me.ImageBox1.Name = "ImageBox1"
        Me.ImageBox1.Size = New System.Drawing.Size(640, 360)
        Me.ImageBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage
        Me.ImageBox1.TabIndex = 2
        Me.ImageBox1.TabStop = False
        '
        'ImageBox2
        '
        Me.ImageBox2.Location = New System.Drawing.Point(724, 13)
        Me.ImageBox2.Name = "ImageBox2"
        Me.ImageBox2.Size = New System.Drawing.Size(640, 360)
        Me.ImageBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage
        Me.ImageBox2.TabIndex = 3
        Me.ImageBox2.TabStop = False
        '
        'Button1
        '
        Me.Button1.Location = New System.Drawing.Point(517, 765)
        Me.Button1.Name = "Button1"
        Me.Button1.Size = New System.Drawing.Size(136, 63)
        Me.Button1.TabIndex = 4
        Me.Button1.Text = "Tangkap Citra"
        Me.Button1.UseVisualStyleBackColor = True
        '
        'PictureBox1
        '
        Me.PictureBox1.Location = New System.Drawing.Point(13, 407)
        Me.PictureBox1.Name = "PictureBox1"
        Me.PictureBox1.Size = New System.Drawing.Size(640, 320)
        Me.PictureBox1.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage
        Me.PictureBox1.TabIndex = 5
        Me.PictureBox1.TabStop = False
        '
        'PictureBox2
        '
        Me.PictureBox2.Location = New System.Drawing.Point(724, 407)
        Me.PictureBox2.Name = "PictureBox2"
        Me.PictureBox2.Size = New System.Drawing.Size(640, 320)
        Me.PictureBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage
        Me.PictureBox2.TabIndex = 6
        Me.PictureBox2.TabStop = False
        '
        'Button2
        '
        Me.Button2.Location = New System.Drawing.Point(724, 765)
        Me.Button2.Name = "Button2"
        Me.Button2.Size = New System.Drawing.Size(136, 63)
        Me.Button2.TabIndex = 7
        Me.Button2.Text = "Segmentasi"
        Me.Button2.UseVisualStyleBackColor = True
        '
        'Kamera
        '
        Me.AutoScaleDimensions = New System.Drawing.SizeF(8.0!, 16.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(1882, 953)
        Me.Controls.Add(Me.Button2)
        Me.Controls.Add(Me.PictureBox2)
        Me.Controls.Add(Me.PictureBox1)
        Me.Controls.Add(Me.Button1)
        Me.Controls.Add(Me.ImageBox2)
        Me.Controls.Add(Me.ImageBox1)
        Me.Name = "Kamera"
        Me.Text = "Kamera"
        CType(Me.ImageBox1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.ImageBox2, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.PictureBox1, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.PictureBox2, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)

    End Sub

    Friend WithEvents Timer1 As Timer
    Friend WithEvents ImageBox1 As Emgu.CV.UI.ImageBox
    Friend WithEvents ImageBox2 As Emgu.CV.UI.ImageBox
    Friend WithEvents Button1 As Button
    Friend WithEvents PictureBox1 As PictureBox
    Friend WithEvents PictureBox2 As PictureBox
    Friend WithEvents Button2 As Button
End Class
