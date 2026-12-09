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

        public Kamera()
        {
            InitializeComponent();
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
                return;
            }
            Application.Idle += ProcessFrame;
        }
        private void ProcessFrame(object sender,EventArgs e)
        {
            img1= capture1.QueryFrame();
            img2= capture2.QueryFrame();
            imageBox1.Image = img1;
            imageBox2.Image = img2;
        }
        public void button1_Click(object sender, EventArgs e)
        {
            pictureBox1.Image = img1.ToImage<Bgr, byte>().Bitmap;
            pictureBox2.Image = img2.ToImage<Bgr, byte>().Bitmap;
            pictureBox1.Image.Save("kiri123.jpg");
            pictureBox2.Image.Save("kanan123.jpg");
        }

        private void button2_Click(object sender, EventArgs e)
        {

            Segmentasi obj = new Segmentasi();
            this.Dispose();
            obj.Show();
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
