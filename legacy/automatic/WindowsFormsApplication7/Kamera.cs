using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

using Emgu.CV;
using Emgu.CV.Util;
using Emgu.CV.Structure;

namespace WindowsFormsApplication7
{
    public partial class Kamera : Form
    {
        VideoCapture capture1;
        VideoCapture capture2;
        Mat img1;
        Mat img2;
        public Image LeftImage => pictureBox1.Image;
        public Image RightImage => pictureBox2.Image;

        public Kamera()
        {
            InitializeComponent();
            button2.Enabled = false;
            Run();
        }
        private void Run()
        {
            try
            {
                capture1 = new VideoCapture(1);
                capture2 = new VideoCapture(0);
            }
            catch (Exception Ex)
            {
                MessageBox.Show(Ex.Message);
                button1.Enabled = false;
                return;
            }
            Application.Idle += ProcessFrame;
        }
        private void ProcessFrame(object sender,EventArgs e)
        {
            var previousLeft = img1;
            var previousRight = img2;
            img1 = capture1.QueryFrame();
            img2 = capture2.QueryFrame();
            imageBox1.Image = img1;
            imageBox2.Image = img2;
            previousLeft?.Dispose();
            previousRight?.Dispose();
        }
        public void button1_Click(object sender, EventArgs e)
        {
            if (img1 == null || img2 == null || img1.IsEmpty || img2.IsEmpty || img1.Size != img2.Size)
            {
                MessageBox.Show(this, "Kedua kamera harus menyediakan citra dengan ukuran yang sama.");
                return;
            }

            using (var left = img1.ToImage<Bgr, byte>())
            using (var right = img2.ToImage<Bgr, byte>())
            {
                var previousLeft = LeftImage;
                var previousRight = RightImage;
                pictureBox1.Image = new Bitmap(left.Bitmap);
                pictureBox2.Image = new Bitmap(right.Bitmap);
                previousLeft?.Dispose();
                previousRight?.Dispose();
            }
            button2.Enabled = true;
        }

        private void button2_Click(object sender, EventArgs e)
        {

            DialogResult = DialogResult.OK;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Application.Idle -= ProcessFrame;
            imageBox1.Image = null;
            imageBox2.Image = null;
            img1?.Dispose();
            img2?.Dispose();
            capture1?.Dispose();
            capture2?.Dispose();
            base.OnFormClosed(e);
        }

        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            About obj = new About();
            obj.Show();
        }

        private void helpToolStripMenuItem_Click(object sender, EventArgs e)
        {
            HelpKamera obj = new HelpKamera();
            obj.Show();
        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void Kamera_Load(object sender, EventArgs e)
        {

        }
    }
}
