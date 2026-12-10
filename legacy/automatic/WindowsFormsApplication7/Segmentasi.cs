using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;
using OpenTK;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;

namespace WindowsFormsApplication7
{
    public partial class Segmentasi : Form
    {
        int height;
        int width;
        double count;
        Bitmap bitmap;
        Bitmap citra_kiri;
        Bitmap citra_kanan;
        Random rnd = new Random();
        Matrix<double> list_img2, nilai_citra_kiri, nilai_citra_kanan, list_ncc, non_maxima_suppression_kiri, non_maxima_suppression_kanan,curr_d_inliers;
        int[,] list_kiri;
        int[,] list_kanan;
        double[] x = new double[8];
        double[] x1 = new double[8];
        double[] y = new double[8];
        double[] y1 = new double[8];
        double fokus = 0;
        double baseline = 0;
        private readonly Bitmap leftInput;
        private readonly Bitmap rightInput;
        private enum WorkflowStep { Input, Harris, Ncc, Ransac, Reconstruction }
        private WorkflowStep availableStep;

        public Segmentasi()
        {
            InitializeComponent();
            SetAvailableStep(WorkflowStep.Input);
        }

        public Segmentasi(Image leftImage, Image rightImage) : this()
        {
            leftInput = new Bitmap(leftImage);
            rightInput = new Bitmap(rightImage);
        }

        private void SetAvailableStep(WorkflowStep step)
        {
            availableStep = step;
            groupBox1.Enabled = step >= WorkflowStep.Harris;
            groupBox2.Enabled = step >= WorkflowStep.Ncc;
            groupBox3.Enabled = step >= WorkflowStep.Ransac;
            groupBox4.Enabled = step >= WorkflowStep.Reconstruction;
            if (step == WorkflowStep.Harris)
            {
                labelsiapharris.Text = "Pilih ukuran mask, lalu pilih Hitung Harris.";
                labelharris1.Text = "";
                labelharris2.Text = "";
            }
            if (step <= WorkflowStep.Ncc)
            {
                labelsiapncc.Text = step == WorkflowStep.Ncc ? "Pilih ukuran mask NCC." : "Selesaikan Harris terlebih dahulu";
                labelncc1.Text = "";
                pictureBox3.Image = null;
            }
            if (step <= WorkflowStep.Ransac)
            {
                labelsiapransac.Text = step == WorkflowStep.Ransac ? "Siap untuk dihitung" : "Selesaikan NCC terlebih dahulu";
                labelransac1.Text = "";
                pictureBox4.Image = null;
            }
            if (step < WorkflowStep.Reconstruction)
            {
                pictureBox5.Image = null;
            }
        }
        void repaint()
        {
            citra_kiri = (Bitmap)leftInput.Clone();
            citra_kanan = (Bitmap)rightInput.Clone();
            height = (int)citra_kiri.Height;
            width = (int)citra_kiri.Width;
            bitmap = new Bitmap(2 * width, height);
            int x, y;
            nilai_citra_kiri = Matrix<double>.Build.Dense(width, height);
            nilai_citra_kanan = Matrix<double>.Build.Dense(width, height);

            for (x = 0; x <= width - 1; x++)
            {
                for (y = 0; y <= height - 1; y++)
                {
                    bitmap.SetPixel(x, y, Color.FromArgb(citra_kiri.GetPixel(x, y).R, citra_kiri.GetPixel(x, y).G, citra_kiri.GetPixel(x, y).B));
                    bitmap.SetPixel(x + width, y, Color.FromArgb(citra_kanan.GetPixel(x, y).R, citra_kanan.GetPixel(x, y).G, citra_kanan.GetPixel(x, y).B));
                    nilai_citra_kiri.At(x, y, (citra_kiri.GetPixel(x, y).R + citra_kiri.GetPixel(x, y).G + citra_kiri.GetPixel(x, y).B) / 3);
                    nilai_citra_kanan.At(x, y, (citra_kanan.GetPixel(x, y).R + citra_kanan.GetPixel(x, y).G + citra_kanan.GetPixel(x, y).B) / 3);
                }
            }
        }

        private void Segmentasi_Load(object sender, EventArgs e)
        {
            if (leftInput == null || rightInput == null) return;
            WindowState = FormWindowState.Maximized;
            numericUpDown1.Minimum = 0.045m;
            numericUpDown1.Maximum = 0.5m;
            numericUpDown1.Increment = 0.001m;
            numericUpDown1.Value = 0.125m;
            numericUpDown1.DecimalPlaces = 3;
            numericUpDown2.Minimum = 0;
            numericUpDown2.Maximum = 9999999;
            numericUpDown2.Increment = 0.001m;
            numericUpDown2.DecimalPlaces = 3;
            numericUpDown2.Value = 500;
            numericUpDown3.Minimum = 1000;
            numericUpDown3.Maximum = 10000;
            numericUpDown3.Increment = 0;
            numericUpDown3.Value = 2000;
            numericUpDown4.Minimum = 0;
            numericUpDown4.Maximum = 9999999;
            numericUpDown4.Increment = 1;
            numericUpDown4.Value = 5000;
            numericUpDown5.Minimum = 500m;
            numericUpDown5.Maximum = 3000m;
            numericUpDown5.Increment = 0.001m;
            numericUpDown5.Value = 1086.35m;
            numericUpDown5.DecimalPlaces = 3;
            numericUpDown6.Minimum = 50;
            numericUpDown6.Maximum = 500;
            numericUpDown6.Increment = 50m;
            numericUpDown6.Value = 200m;
            numericUpDown6.DecimalPlaces = 3;
            WindowState = FormWindowState.Maximized;
            repaint();
            pictureBox1.Image = (Bitmap)citra_kiri.Clone();
            pictureBox2.Image = (Bitmap)citra_kanan.Clone();
            labelsiapharris.Text = "Siap untuk dihitung";
            labelsiapharris.Refresh();
            pictureBox3.Image = (Bitmap)bitmap.Clone();
            pictureBox4.Image = (Bitmap)bitmap.Clone();
            pictureBox5.Image = (Bitmap)bitmap.Clone();
            labelsiapharris.Text = "Siap untuk dihitung";
            labelsiapharris.Refresh();
            labelsiapncc.Text = "Siap untuk dihitung";
            labelsiapncc.Refresh();
            labelsiapransac.Text = "Siap untuk dihitung";
            labelsiapransac.Refresh();
            AllocConsole();
            SetAvailableStep(WorkflowStep.Harris);
            comboBox1.SelectedIndexChanged += (control, args) => SetAvailableStep(WorkflowStep.Harris);
            numericUpDown1.ValueChanged += (control, args) => SetAvailableStep(WorkflowStep.Harris);
            numericUpDown2.ValueChanged += (control, args) => SetAvailableStep(WorkflowStep.Harris);
            comboBox2.SelectedIndexChanged += (control, args) =>
            {
                if (availableStep >= WorkflowStep.Ncc) SetAvailableStep(WorkflowStep.Ncc);
            };
            numericUpDown3.ValueChanged += RansacSettingsChanged;
            numericUpDown4.ValueChanged += RansacSettingsChanged;
        }

        private void RansacSettingsChanged(object sender, EventArgs e)
        {
            if (availableStep >= WorkflowStep.Ransac) SetAvailableStep(WorkflowStep.Ransac);
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool AllocConsole();
        private void button1_Click(object sender, EventArgs e)
        {
            if (availableStep < WorkflowStep.Reconstruction) return;
            repaint();
            pictureBox5.Image = (Bitmap)bitmap.Clone();
            pictureBox5.Refresh();
            fokus = Convert.ToDouble(numericUpDown5.Value);
            baseline = Convert.ToDouble(numericUpDown6.Value);
            //double[] x = new double[8] { 917, 1233, 1119, 853, 939, 1255, 1112, 867 };
            //double[] x1 = new double[8] { 240, 551, 595, 355, 267, 585, 607, 360 };
            //double[] y = new double[8] { 482, 482, 468, 459, 177, 176, 233, 232 };
            //double[] y1 = new double[8] { 483, 484, 469, 470, 172, 177, 237, 234 };
            int range = 32;
            int[,] cek_bin_kiri = new int[width / range, 2];
            int[,] cek_bin_kanan = new int[width / range, 2];

            int counter = 0;
            int max1_kiri = 0;
            int max2_kiri = 0;
            int max1_kanan = 0;
            int max2_kanan = 0;
            int bin1_kiri = 0;
            int bin2_kiri = 0;
            int bin1_kanan = 0;
            int bin2_kanan = 0;

            for (int a1 = 0; a1 < width; a1 += range)
            {
                for (int a2 = a1; a2 < a1 + range; a2++)
                {
                    for (int b = 0; b < count; b++)
                    {
                        if (a2 == curr_d_inliers[b, 0])
                        {
                            cek_bin_kiri[counter, 0]++;
                            cek_bin_kiri[counter, 1] = counter;
                        }
                        if (a2 == curr_d_inliers[b, 2])
                        {
                            cek_bin_kanan[counter, 0]++;
                            cek_bin_kanan[counter, 1] = counter;
                        }
                    }
                }
                if (max1_kiri < cek_bin_kiri[counter, 0])
                {
                    max2_kiri = max1_kiri;
                    max1_kiri = cek_bin_kiri[counter, 0];
                    bin2_kiri = bin1_kiri;
                    bin1_kiri = cek_bin_kiri[counter, 1];
                }
                else if (max2_kiri < cek_bin_kiri[counter, 0])
                {
                    max2_kiri = cek_bin_kiri[counter, 0];
                    bin2_kiri = cek_bin_kiri[counter, 1];
                }

                if (max1_kanan < cek_bin_kanan[counter, 0])
                {
                    max2_kanan = max1_kanan;
                    max1_kanan = cek_bin_kanan[counter, 0];
                    bin2_kanan = bin1_kanan;
                    bin1_kanan = cek_bin_kanan[counter, 1];
                }
                else if (max2_kanan < cek_bin_kanan[counter, 0])
                {
                    max2_kanan = cek_bin_kanan[counter, 0];
                    bin2_kanan = cek_bin_kanan[counter, 1];
                }

                if (a1 % range == 0)
                {
                    counter++;
                }

            }

            for (int a = 0; a < width / range; a++)
            {
                Console.Write(cek_bin_kiri[a, 0] + " " + cek_bin_kanan[a, 0] + Environment.NewLine);
            }
            //Console.Write(Environment.NewLine);
            //Console.Write("max1_kiri " + max1_kiri + " bin1_kiri " + bin1_kiri + Environment.NewLine);
            //Console.Write("max2_kiri " + max2_kiri + " bin2_kiri " + bin2_kiri + Environment.NewLine);
            //Console.Write("max1_kanan " + max1_kanan + " bin1_kanan " + bin1_kanan + Environment.NewLine);
            //Console.Write("max2_kanan " + max2_kanan + " bin2_kanan " + bin2_kanan + Environment.NewLine);

            int selected_bin1_kiri = bin1_kiri;
            int selected_bin2_kiri = bin2_kiri;
            int selected_bin1_kanan = bin1_kanan;
            int selected_bin2_kanan = bin2_kanan;
            int selected_max1_kiri = max1_kiri;
            int selected_max2_kiri = max2_kiri;
            int selected_max1_kanan = max1_kanan;
            int selected_max2_kanan = max2_kanan;

            if (bin2_kiri < bin1_kiri)
            {
                selected_bin1_kiri = bin2_kiri;
                selected_bin2_kiri = bin1_kiri;
                selected_max1_kiri = max2_kiri;
                selected_max2_kiri = max1_kiri;
            }
            if (bin2_kanan < bin1_kanan)
            {
                selected_bin1_kanan = bin2_kanan;
                selected_bin2_kanan = bin1_kanan;
                selected_max1_kanan = max2_kanan;
                selected_max2_kanan = max1_kanan;
            }

            //Console.Write(Environment.NewLine);
            //Console.Write("selected_max1_kiri " + selected_max1_kiri + " selected_bin1_kiri " + selected_bin1_kiri + Environment.NewLine);
            //Console.Write("selected_max2_kiri " + selected_max2_kiri + " selected_bin2_kiri " + selected_bin2_kiri + Environment.NewLine);
            //Console.Write("selected_max1_kanan " + selected_max1_kanan + " selected_bin1_kanan " + selected_bin1_kanan + Environment.NewLine);
            //Console.Write("selected_max2_kanan " + selected_max2_kanan + " selected_bin2_kanan " + selected_bin2_kanan + Environment.NewLine);

            int awal = selected_bin1_kiri * range;
            int akhir = (selected_bin1_kiri + 1) * range;
            int[,] x1_kiri = new int[selected_max1_kiri, 3];
            int cou = 0;

            for (int i = awal; i < akhir; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (i == curr_d_inliers[j, 0])
                    {
                        x1_kiri[cou, 0] = Convert.ToInt16(curr_d_inliers[j, 0]);
                        x1_kiri[cou, 1] = Convert.ToInt16(curr_d_inliers[j, 1]);
                        x1_kiri[cou, 2] = j;
                        cou++;
                    }
                }
            }
            //for (int a = 0; a < selected_max1_kiri; a++)
            //{
            //    Console.Write(x1_kiri[a, 0] + " " + x1_kiri[a, 1] + " "+ x1_kiri[a, 2] + Environment.NewLine);
            //}
            //using (var g = Graphics.FromImage(pictureBox5.Image))
            //{
            //    SolidBrush p;
            //    p = new SolidBrush(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
            //    for (int x = awal; x < akhir; x++)
            //    {

            //        for (int y = 0; y < height; y++)
            //        {
            //            g.FillRectangle(p, x, y, 1, 1);
            //        }
            //    }
            //}
            Console.Write(Environment.NewLine);
            awal = selected_bin2_kiri * range;
            akhir = (selected_bin2_kiri + 1) * range;
            int[,] x2_kiri = new int[selected_max2_kiri, 3];
            cou = 0;

            for (int i = awal; i < akhir; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (i == curr_d_inliers[j, 0])
                    {
                        x2_kiri[cou, 0] = Convert.ToInt16(curr_d_inliers[j, 0]);
                        x2_kiri[cou, 1] = Convert.ToInt16(curr_d_inliers[j, 1]);
                        x2_kiri[cou, 2] = j;
                        cou++;
                    }
                }
            }
            //using (var g = Graphics.FromImage(pictureBox5.Image))
            //{
            //    SolidBrush p;
            //    p = new SolidBrush(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
            //    for (int x = awal; x < akhir; x++)
            //    {

            //        for (int y = 0; y < height; y++)
            //        {
            //            g.FillRectangle(p, x, y, 1, 1);
            //        }
            //    }
            //}
            //for (int a = 0; a < selected_max2_kiri; a++)
            //{
            //    Console.Write(x2_kiri[a, 0] + " " + x2_kiri[a, 1] + " " + x2_kiri[a, 2] + Environment.NewLine);
            //}
            Console.Write(Environment.NewLine);
            awal = selected_bin1_kanan * range;
            akhir = (selected_bin1_kanan + 1) * range;
            int[,] x1_kanan = new int[selected_max1_kanan, 3];
            cou = 0;

            for (int i = awal; i < akhir; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (i == curr_d_inliers[j, 2])
                    {
                        x1_kanan[cou, 0] = Convert.ToInt16(curr_d_inliers[j, 2]);
                        x1_kanan[cou, 1] = Convert.ToInt16(curr_d_inliers[j, 3]);
                        x1_kanan[cou, 2] = j;
                        cou++;
                    }
                }
            }
            //for (int a = 0; a < selected_max1_kanan; a++)
            //{
            //    Console.Write(x1_kanan[a, 0] + " " + x1_kanan[a, 1] + " " + x1_kanan[a, 2] + Environment.NewLine);
            //}
            //using (var g = Graphics.FromImage(pictureBox5.Image))
            //{
            //    SolidBrush p;
            //    p = new SolidBrush(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
            //    for (int x = awal; x < akhir; x++)
            //    {

            //        for (int y = 0; y < height; y++)
            //        {
            //            g.FillRectangle(p, x+width, y, 1, 1);
            //        }
            //    }
            //}
            Console.Write(Environment.NewLine);
            awal = selected_bin2_kanan * range;
            akhir = (selected_bin2_kanan + 1) * range;
            int[,] x2_kanan = new int[selected_max2_kanan, 3];
            cou = 0;

            for (int i = awal; i < akhir; i++)
            {
                for (int j = 0; j < count; j++)
                {
                    if (i == curr_d_inliers[j, 2])
                    {
                        x2_kanan[cou, 0] = Convert.ToInt16(curr_d_inliers[j, 2]);
                        x2_kanan[cou, 1] = Convert.ToInt16(curr_d_inliers[j, 3]);
                        x2_kanan[cou, 2] = j;
                        cou++;
                    }
                }
            }
            //using (var g = Graphics.FromImage(pictureBox5.Image))
            //{
            //    SolidBrush p;
            //    p = new SolidBrush(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
            //    for (int x = awal; x < akhir; x++)
            //    {

            //        for (int y = 0; y < height; y++)
            //        {
            //            g.FillRectangle(p, x + width, y, 1, 1);
            //        }
            //    }
            //}
            //for (int a = 0; a < selected_max2_kanan; a++)
            //{
            //    Console.Write(x2_kanan[a, 0] + " " + x2_kanan[a, 1] + " " + x2_kanan[a, 2] + Environment.NewLine);
            //}

            int[,] list_x1 = new int[100, 5];
            Console.Write(Environment.NewLine);
            int cou1 = 0;
            for (int a = 0; a < selected_max1_kiri; a++)
            {
                for (int b = 0; b < selected_max1_kanan; b++)
                {
                    if (x1_kiri[a, 2] == x1_kanan[b, 2])
                    {
                        list_x1[cou1, 0] = x1_kiri[a, 0];
                        list_x1[cou1, 1] = x1_kiri[a, 1];
                        list_x1[cou1, 2] = x1_kanan[b, 0];
                        list_x1[cou1, 3] = x1_kanan[b, 1];
                        list_x1[cou1, 4] = x1_kiri[a, 2];
                        cou1++;
                    }
                }
            }
            for (int a = 0; a < cou1; a++)
            {
                for (int b = 0; b < 5; b++)
                {
                    Console.Write(list_x1[a, b] + " ");
                }
                Console.Write(Environment.NewLine);
            }

            int max1 = -1;
            int max2 = -1;
            int min1 = 999999999;
            int min2 = 999999999;
            int temp_a = 0;
            int temp_d = 0;
            int temp_e = 0;
            int temp_h = 0;
            int selisih = 75;
            //int[] tmp_max1 = new int[4];
            //int[] tmp_min1 = new int[4];
            for (int i = 0; i < cou1; i++)
            {
                if ((max1 < (list_x1[i, 1] * list_x1[i, 3])) && (Math.Abs(list_x1[i, 1] - list_x1[i, 3]) < selisih))
                {
                    max1 = (list_x1[i, 1] * list_x1[i, 3]);
                    temp_a = list_x1[i, 4];
                    //tmp_max1[0] = list_x1[i, 0];
                    //tmp_max1[1] = list_x1[i, 1];
                    //tmp_max1[2] = list_x1[i, 2];
                    //tmp_max1[3] = list_x1[i, 3];
                }
                if ((min1 > (list_x1[i, 1] * list_x1[i, 3])) && (Math.Abs(list_x1[i, 1] - list_x1[i, 3]) < selisih))
                {
                    min1 = (list_x1[i, 1] * list_x1[i, 3]);
                    temp_e = list_x1[i, 4];
                    //tmp_min1[0] = list_x1[i, 0];
                    //tmp_min1[1] = list_x1[i, 1];
                    //tmp_min1[2] = list_x1[i, 2];
                    //tmp_min1[3] = list_x1[i, 3];
                }
            }
            for (int i = 0; i < cou1; i++)
            {
                if (temp_a != list_x1[i, 4])
                {
                    if ((max2 < (list_x1[i, 1] * list_x1[i, 3])) && (Math.Abs(list_x1[i, 1] - list_x1[i, 3]) < selisih))
                    {
                        // if ((tmp_max1[0] != list_x1[i, 0]) && (tmp_max1[1] != list_x1[i, 1]) && (tmp_max1[2] != list_x1[i, 2]) && (tmp_max1[3] != list_x1[i, 3]))
                       // if ((tmp_max1[0] != list_x1[i, 0]) && (tmp_max1[2] != list_x1[i, 2]))
                        //{
                            max2 = (list_x1[i, 1] * list_x1[i, 3]);
                            temp_d = list_x1[i, 4];
                        //}
                    }
                }
                if (temp_e != list_x1[i, 4])
                {
                    if ((min2 > (list_x1[i, 1] * list_x1[i, 3]) && (Math.Abs(list_x1[i, 1] - list_x1[i, 3])) < selisih))
                    {
                        //if ((tmp_min1[0] != list_x1[i, 0]) && (tmp_min1[1] != list_x1[i, 1]) && (tmp_min1[2] != list_x1[i, 2]) && (tmp_min1[3] != list_x1[i, 3]))
                        //if ((tmp_max1[0] != list_x1[i, 0]) && (tmp_max1[2] != list_x1[i, 2]))
                        //{
                            min2 = (list_x1[i, 1] * list_x1[i, 3]);
                            temp_h = list_x1[i, 4];
                        //}
                    }
                }
            }
            Console.Write(temp_a + " " + temp_d + " " + temp_e + " " + temp_h + Environment.NewLine);


            int[,] list_x2 = new int[100, 5];
            Console.Write(Environment.NewLine);
            int cou2 = 0;
            for (int a = 0; a < selected_max2_kiri; a++)
            {
                for (int b = 0; b < selected_max2_kanan; b++)
                {
                    if (x2_kiri[a, 2] == x2_kanan[b, 2])
                    {
                        list_x2[cou2, 0] = x2_kiri[a, 0];
                        list_x2[cou2, 1] = x2_kiri[a, 1];
                        list_x2[cou2, 2] = x2_kanan[b, 0];
                        list_x2[cou2, 3] = x2_kanan[b, 1];
                        list_x2[cou2, 4] = x2_kiri[a, 2];
                        cou2++;
                    }
                }
            }
            for (int a = 0; a < cou2; a++)
            {
                for (int b = 0; b < 5; b++)
                {
                    Console.Write(list_x2[a, b] + " ");
                }
                Console.Write(Environment.NewLine);
            }
            int max3 = -1;
            int max4 = -1;
            int min3 = 999999999;
            int min4 = 999999999;
            int temp_b = 0;
            int temp_c = 0;
            int temp_g = 0;
            int temp_f = 0;
            //int[] tmp_max3 = new int[4];
            //int[] tmp_min3 = new int[4];
            for (int i = 0; i < cou2; i++)
            {
                if ((max3 < (list_x2[i, 1] * list_x2[i, 3])) && (Math.Abs(list_x2[i, 1] - list_x2[i, 3]) < selisih))
                {
                    max3 = (list_x2[i, 1] * list_x2[i, 3]);
                    temp_b = list_x2[i, 4];
                    //tmp_max3[0] = list_x2[i, 0];
                    //tmp_max3[1] = list_x2[i, 1];
                   // tmp_max3[2] = list_x2[i, 2];
                    //tmp_max3[3] = list_x2[i, 3];
                }
                if ((min3 > (list_x2[i, 1] * list_x2[i, 3])) && (Math.Abs(list_x2[i, 1] - list_x2[i, 3]) < selisih))
                {
                    min3 = (list_x2[i, 1] * list_x2[i, 3]);
                    temp_g = list_x2[i, 4];
                    //tmp_min3[0] = list_x2[i, 0];
                    //tmp_min3[1] = list_x2[i, 1];
                   // tmp_min3[2] = list_x2[i, 2];
                    //tmp_min3[3] = list_x2[i, 3];
                }
            }
            for (int i = 0; i < cou2; i++)
            {
                if (temp_b != list_x2[i, 4])
                {
                    if ((max4 < (list_x2[i, 1] * list_x2[i, 3])) && (Math.Abs(list_x2[i, 1] - list_x2[i, 3]) < selisih))
                    {
                        //if ((tmp_max3[0] != list_x2[i, 0]) && (tmp_max3[1] != list_x2[i, 1]) && (tmp_max3[2] != list_x2[i, 2]) && (tmp_max3[3] != list_x2[i, 3]))
                       // if ((tmp_max3[0] != list_x2[i, 0]) && (tmp_max3[2] != list_x2[i, 2]))
                        //{
                            max4 = (list_x2[i, 1] * list_x2[i, 3]);
                            temp_c = list_x2[i, 4];
                       // }
                    }
                }
                if (temp_g != list_x2[i, 4])
                {
                    if ((min4 > (list_x2[i, 1] * list_x2[i, 3])) && (Math.Abs(list_x2[i, 1] - list_x2[i, 3]) < selisih))
                    {
                        //if ((tmp_min3[0] != list_x2[i, 0]) && (tmp_min3[1] != list_x2[i, 1]) && (tmp_min3[2] != list_x2[i, 2]) && (tmp_min3[3] != list_x2[i, 3]))
                       // if ((tmp_min3[0] != list_x2[i, 0]) && (tmp_min3[2] != list_x2[i, 2]))
                       // {
                            min4 = (list_x2[i, 1] * list_x2[i, 3]);
                            temp_f = list_x2[i, 4];
                        //}
                    }
                }
            }
            Console.Write(temp_b + " " + temp_c + " " + temp_g + " " + temp_f + Environment.NewLine);
            Console.Write(Environment.NewLine);

            x[0] = curr_d_inliers[temp_a, 0];
            x1[0] = curr_d_inliers[temp_a, 1];
            y[0] = curr_d_inliers[temp_a, 2];
            y1[0] = curr_d_inliers[temp_a, 3];

            x[1] = curr_d_inliers[temp_b, 0];
            x1[1] = curr_d_inliers[temp_b, 1];
            y[1] = curr_d_inliers[temp_b, 2];
            y1[1] = curr_d_inliers[temp_b, 3];

            x[2] = curr_d_inliers[temp_c, 0];
            x1[2] = curr_d_inliers[temp_c, 1];
            y[2] = curr_d_inliers[temp_c, 2];
            y1[2] = curr_d_inliers[temp_c, 3];

            x[3] = curr_d_inliers[temp_d, 0];
            x1[3] = curr_d_inliers[temp_d, 1];
            y[3] = curr_d_inliers[temp_d, 2];
            y1[3] = curr_d_inliers[temp_d, 3];

            x[4] = curr_d_inliers[temp_e, 0];
            x1[4] = curr_d_inliers[temp_e, 1];
            y[4] = curr_d_inliers[temp_e, 2];
            y1[4] = curr_d_inliers[temp_e, 3];

            x[5] = curr_d_inliers[temp_f, 0];
            x1[5] = curr_d_inliers[temp_f, 1];
            y[5] = curr_d_inliers[temp_f, 2];
            y1[5] = curr_d_inliers[temp_f, 3];

            x[6] = curr_d_inliers[temp_g, 0];
            x1[6] = curr_d_inliers[temp_g, 1];
            y[6] = curr_d_inliers[temp_g, 2];
            y1[6] = curr_d_inliers[temp_g, 3];

            x[7] = curr_d_inliers[temp_h, 0];
            x1[7] = curr_d_inliers[temp_h, 1];
            y[7] = curr_d_inliers[temp_h, 2];
            y1[7] = curr_d_inliers[temp_h, 3];

            for (int i = 0; i < 8; i++)
            {
                Console.Write(x[i] + " " + x1[i] + " " + y[i] + " " + y1[i] + Environment.NewLine);
            }

            //using (var g = Graphics.FromImage(pictureBox5.Image))
            //{
            //    SolidBrush p;
            //    for (int x1 = 0; x1 < width; x1 += 10)
            //    {
            //        p = new SolidBrush(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
            //        for (int x2 = x1; x2 < x1 + 10; x2++)
            //        {
            //            for (int y = 0; y < height; y++)
            //            {
            //                g.FillRectangle(p, x2, y, 1, 1);
            //            }
            //        }
            //    }
            //    for (int x1 = width; x1 < width * 2; x1 += 10)
            //    {
            //        p = new SolidBrush(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
            //        for (int x2 = x1; x2 < x1 + 10; x2++)
            //        {
            //            for (int y = 0; y < height; y++)
            //            {
            //                g.FillRectangle(p, x2, y, 1, 1);
            //            }
            //        }
            //    }
            //}
            pictureBox5.Refresh();
            GameWindow window = new GameWindow(500, 500);
            game gm = new game(window, baseline, fokus, x, x1, y, y1);

        }
        private void button2_Click(object sender, EventArgs e)
        {
            if (availableStep < WorkflowStep.Harris) return;
            SetAvailableStep(WorkflowStep.Harris);
            if (comboBox1.SelectedItem == null)
            {
                MessageBox.Show(this, "Pilih ukuran mask Harris.");
                return;
            }
            repaint();
            pictureBox1.Image = citra_kiri;
            pictureBox1.Refresh();
            pictureBox2.Image = citra_kanan;
            pictureBox2.Refresh();
            labelsiapharris.Text = "Proses Harris ...............................";
            labelsiapharris.Refresh();

            int padding = 2;
            int masking = 3;
            int pad = 1;
            if (comboBox1.SelectedItem == "3x3")
            {
                padding = 2;
                masking = 3;
                pad = 1;
            }
            else if (comboBox1.SelectedItem == "7x7")
            {
                padding = 6;
                masking = 7;
                pad = 3;
            }
            else if (comboBox1.SelectedItem == "9x9")
            {
                padding = 8;
                masking = 9;
                pad = 4;
            }
            else if (comboBox1.SelectedItem == "15x15")
            {
                padding = 14;
                masking = 15;
                pad = 7;
            }
            else
            {
                MessageBox.Show("Pilih ukuran masking untuk HAARRIS");
            }

            //Harris Interest Point
            int threshold = Convert.ToInt32(numericUpDown2.Value);
            int sigma = 1;
            double alpha = Convert.ToDouble(numericUpDown1.Value); //0.045-0.5
            int a1, a2, a3, a4, a5, a6, a7, a8, a11, a12, a13, a14, a15, a16, a17, a18, a19, a20, a21, a22, x_harris, y_harris, a23, a24, a, b, c, d;
            Matrix<double> padding_nilai_citra_kiri = Matrix<double>.Build.Dense(width + 2, height + 2);
            Matrix<double> padding_nilai_citra_kanan = Matrix<double>.Build.Dense(width + 2, height + 2);
            Matrix<double> gxy_kiri = Matrix<double>.Build.Dense(width, height);
            Matrix<double> gx2_kiri = Matrix<double>.Build.Dense(width, height);
            Matrix<double> gy2_kiri = Matrix<double>.Build.Dense(width, height);
            Matrix<double> gxy_kanan = Matrix<double>.Build.Dense(width, height);
            Matrix<double> gx2_kanan = Matrix<double>.Build.Dense(width, height);
            Matrix<double> gy2_kanan = Matrix<double>.Build.Dense(width, height);
            Matrix<double> h_kiri = Matrix<double>.Build.Dense(width, height);
            Matrix<double> h_kanan = Matrix<double>.Build.Dense(width, height);
            Matrix<double> sy_kiri = Matrix<double>.Build.Dense(width, height);
            Matrix<double> sx_kiri = Matrix<double>.Build.Dense(width, height);
            Matrix<double> nabla_kiri = Matrix<double>.Build.Dense(width, height);
            Matrix<double> nabla_kanan = Matrix<double>.Build.Dense(width, height);
            Matrix<double> sy_kanan = Matrix<double>.Build.Dense(width, height);
            Matrix<double> sx_kanan = Matrix<double>.Build.Dense(width, height);
            non_maxima_suppression_kiri = Matrix<double>.Build.Dense(width, height);
            non_maxima_suppression_kanan = Matrix<double>.Build.Dense(width, height);
            Matrix<double> kernel3x3_kiri = Matrix<double>.Build.Dense(3, 3);
            Matrix<double> kernel3x3_kanan = Matrix<double>.Build.Dense(3, 3);

            for (a1 = 1; a1 <= width; a1++)
            {
                for (a2 = 1; a2 <= height; a2++)
                {
                    padding_nilai_citra_kiri.At(a1, a2, nilai_citra_kiri[a1 - 1, a2 - 1]);
                    padding_nilai_citra_kanan.At(a1, a2, nilai_citra_kanan[a1 - 1, a2 - 1]);
                }
            }

            Matrix<double> lx = DenseMatrix.OfArray(new double[3, 3]
            {
                { 1,2,1},
                { 0,0,0},
                { -1,-2,-1}
            });
            Matrix<double> ly = DenseMatrix.OfArray(new double[3, 3]
            {
                { -1,0,1},
                { -2,0,2},
                { -1,0,1}
            });
            Matrix<double> lx2 = DenseMatrix.OfArray(new double[3, 3]
            {
                { 1,4,1},
                { 0,0,0},
                { -1,-4,-1}
            });
            Matrix<double> ly2 = DenseMatrix.OfArray(new double[3, 3]
            {
                { -1,0,1},
                { -4,0,4},
                { -1,0,1}
            });
            Matrix<double> lxy = DenseMatrix.OfArray(new double[3, 3]
            {
                { -1,0,1},
                { 0,0,0},
                { 1,0,-1}
            });

            Matrix<double> mul_gxy_kiri = Matrix<double>.Build.Dense(3, 3);
            Matrix<double> mul_gx2_kiri = Matrix<double>.Build.Dense(3, 3);
            Matrix<double> mul_gy2_kiri = Matrix<double>.Build.Dense(3, 3);
            Matrix<double> mul_gxy_kanan = Matrix<double>.Build.Dense(3, 3);
            Matrix<double> mul_gx2_kanan = Matrix<double>.Build.Dense(3, 3);
            Matrix<double> mul_gy2_kanan = Matrix<double>.Build.Dense(3, 3);

            for (a5 = 1; a5 <= width; a5++)
            {
                for (a6 = 1; a6 <= height; a6++)
                {
                    for (a7 = a5 - 1; a7 <= a5 + 1; a7++)
                    {
                        for (a8 = a6 - 1; a8 <= a6 + 1; a8++)
                        {
                            kernel3x3_kiri.At(a7 - a5 + 1, a8 - a6 + 1, padding_nilai_citra_kiri[a7, a8]);
                            kernel3x3_kanan.At(a7 - a5 + 1, a8 - a6 + 1, padding_nilai_citra_kanan[a7, a8]);
                        }
                    }
                    mul_gxy_kiri = lxy.PointwiseMultiply(kernel3x3_kiri);
                    mul_gx2_kiri = lx2.PointwiseMultiply(kernel3x3_kiri);
                    mul_gy2_kiri = ly2.PointwiseMultiply(kernel3x3_kiri);
                    mul_gxy_kanan = lxy.PointwiseMultiply(kernel3x3_kanan);
                    mul_gx2_kanan = lx2.PointwiseMultiply(kernel3x3_kanan);
                    mul_gy2_kanan = ly2.PointwiseMultiply(kernel3x3_kanan);

                    if ((mul_gxy_kiri.RowSums().Sum()) < 0)
                    {
                        gxy_kiri.At(a5 - 1, a6 - 1, 0);
                    }
                    else if ((mul_gxy_kiri.RowSums().Sum()) > 255)
                    {
                        gxy_kiri.At(a5 - 1, a6 - 1, 255);
                    }
                    else
                    {
                        gxy_kiri.At(a5 - 1, a6 - 1, Math.Round(mul_gxy_kiri.RowSums().Sum()));
                    }

                    if ((mul_gx2_kiri.RowSums().Sum()) < 0)
                    {
                        gx2_kiri.At(a5 - 1, a6 - 1, 0);
                    }
                    else if ((mul_gx2_kiri.RowSums().Sum()) > 255)
                    {
                        gx2_kiri.At(a5 - 1, a6 - 1, 255);
                    }
                    else
                    {
                        gx2_kiri.At(a5 - 1, a6 - 1, Math.Round(mul_gx2_kiri.RowSums().Sum()));
                    }

                    if ((mul_gy2_kiri.RowSums().Sum()) < 0)
                    {
                        gy2_kiri.At(a5 - 1, a6 - 1, 0);
                    }
                    else if ((mul_gy2_kiri.RowSums().Sum()) > 255)
                    {
                        gy2_kiri.At(a5 - 1, a6 - 1, 255);
                    }
                    else
                    {
                        gy2_kiri.At(a5 - 1, a6 - 1, Math.Round(mul_gy2_kiri.RowSums().Sum()));
                    }

                    if ((mul_gxy_kanan.RowSums().Sum()) < 0)
                    {
                        gxy_kanan.At(a5 - 1, a6 - 1, 0);
                    }
                    else if ((mul_gxy_kanan.RowSums().Sum()) > 255)
                    {
                        gxy_kanan.At(a5 - 1, a6 - 1, 255);
                    }
                    else
                    {
                        gxy_kanan.At(a5 - 1, a6 - 1, Math.Round(mul_gxy_kanan.RowSums().Sum()));
                    }

                    if ((mul_gx2_kanan.RowSums().Sum()) < 0)
                    {
                        gx2_kanan.At(a5 - 1, a6 - 1, 0);
                    }
                    else if ((mul_gx2_kanan.RowSums().Sum()) > 255)
                    {
                        gx2_kanan.At(a5 - 1, a6 - 1, 255);
                    }
                    else
                    {
                        gx2_kanan.At(a5 - 1, a6 - 1, Math.Round(mul_gx2_kanan.RowSums().Sum()));
                    }

                    if ((mul_gy2_kanan.RowSums().Sum()) < 0)
                    {
                        gy2_kanan.At(a5 - 1, a6 - 1, 0);
                    }
                    else if ((mul_gy2_kanan.RowSums().Sum()) > 255)
                    {
                        gy2_kanan.At(a5 - 1, a6 - 1, 255);
                    }
                    else
                    {
                        gy2_kanan.At(a5 - 1, a6 - 1, Math.Round(mul_gy2_kanan.RowSums().Sum()));
                    }
                }
            }

            Matrix<double> gauss = DenseMatrix.OfArray(new double[5, 5]
            {
                {1,4,7,4,1 },
                {4,16,26,16,4 },
                {7,26,41,26,7 },
                {4,16,26,16,4 },
                {1,4,7,4,1 }
            });
            Matrix<double> gaussian_blur = gauss.Divide(273);
            Matrix<double> kernel_gxy_kiri = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> kernel_gx2_kiri = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> kernel_gy2_kiri = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> kernel_gxy_kanan = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> kernel_gx2_kanan = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> kernel_gy2_kanan = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> mul_blur_gxy_kiri = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> mul_blur_gx2_kiri = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> mul_blur_gy2_kiri = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> mul_blur_gxy_kanan = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> mul_blur_gx2_kanan = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> mul_blur_gy2_kanan = Matrix<double>.Build.Dense(5, 5);
            Matrix<double> padding_gxy_kiri = Matrix<double>.Build.Dense(width + 4, height + 4);
            Matrix<double> padding_gxy_kanan = Matrix<double>.Build.Dense(width + 4, height + 4);
            Matrix<double> padding_gx2_kiri = Matrix<double>.Build.Dense(width + 4, height + 4);
            Matrix<double> padding_gx2_kanan = Matrix<double>.Build.Dense(width + 4, height + 4);
            Matrix<double> padding_gy2_kiri = Matrix<double>.Build.Dense(width + 4, height + 4);
            Matrix<double> padding_gy2_kanan = Matrix<double>.Build.Dense(width + 4, height + 4);

            for (a1 = 2; a1 <= width + 1; a1++)
            {
                for (a2 = 2; a2 <= height + 1; a2++)
                {
                    padding_gxy_kiri.At(a1, a2, gxy_kiri[a1 - 2, a2 - 2]);
                    padding_gx2_kiri.At(a1, a2, gx2_kiri[a1 - 2, a2 - 2]);
                    padding_gy2_kiri.At(a1, a2, gy2_kiri[a1 - 2, a2 - 2]);
                    padding_gxy_kanan.At(a1, a2, gxy_kanan[a1 - 2, a2 - 2]);
                    padding_gx2_kanan.At(a1, a2, gx2_kanan[a1 - 2, a2 - 2]);
                    padding_gy2_kanan.At(a1, a2, gy2_kanan[a1 - 2, a2 - 2]);
                }
            }

            for (a5 = 2; a5 <= width + 1; a5++)
            {
                for (a6 = 2; a6 <= height + 1; a6++)
                {
                    for (a7 = a5 - 2; a7 <= a5 + 2; a7++)
                    {
                        for (a8 = a6 - 2; a8 <= a6 + 2; a8++)
                        {
                            kernel_gxy_kiri.At(a7 - a5 + 2, a8 - a6 + 2, padding_gxy_kiri[a7, a8]);
                            kernel_gx2_kiri.At(a7 - a5 + 2, a8 - a6 + 2, padding_gx2_kiri[a7, a8]);
                            kernel_gy2_kiri.At(a7 - a5 + 2, a8 - a6 + 2, padding_gy2_kiri[a7, a8]);
                            kernel_gxy_kanan.At(a7 - a5 + 2, a8 - a6 + 2, padding_gxy_kanan[a7, a8]);
                            kernel_gx2_kanan.At(a7 - a5 + 2, a8 - a6 + 2, padding_gx2_kanan[a7, a8]);
                            kernel_gy2_kanan.At(a7 - a5 + 2, a8 - a6 + 2, padding_gy2_kanan[a7, a8]);
                        }
                    }
                    mul_blur_gxy_kiri = gaussian_blur.PointwiseMultiply(kernel_gxy_kiri);
                    mul_blur_gx2_kiri = gaussian_blur.PointwiseMultiply(kernel_gx2_kiri);
                    mul_blur_gy2_kiri = gaussian_blur.PointwiseMultiply(kernel_gy2_kiri);
                    mul_blur_gxy_kanan = gaussian_blur.PointwiseMultiply(kernel_gxy_kanan);
                    mul_blur_gx2_kanan = gaussian_blur.PointwiseMultiply(kernel_gx2_kanan);
                    mul_blur_gy2_kanan = gaussian_blur.PointwiseMultiply(kernel_gy2_kanan);
                    if ((mul_blur_gxy_kiri.RowSums().Sum()) < 0)
                    {
                        gxy_kiri.At(a5 - 2, a6 - 2, 0);
                    }
                    else if ((mul_blur_gxy_kiri.RowSums().Sum()) > 255)
                    {
                        gxy_kiri.At(a5 - 2, a6 - 2, 255);
                    }
                    else
                    {
                        gxy_kiri.At(a5 - 2, a6 - 2, Math.Round(mul_blur_gxy_kiri.RowSums().Sum()));
                    }

                    if ((mul_blur_gx2_kiri.RowSums().Sum()) < 0)
                    {
                        gx2_kiri.At(a5 - 2, a6 - 2, 0);
                    }
                    else if ((mul_blur_gx2_kiri.RowSums().Sum()) > 255)
                    {
                        gx2_kiri.At(a5 - 2, a6 - 2, 255);
                    }
                    else
                    {
                        gx2_kiri.At(a5 - 2, a6 - 2, Math.Round(mul_blur_gx2_kiri.RowSums().Sum()));
                    }

                    if ((mul_blur_gy2_kiri.RowSums().Sum()) < 0)
                    {
                        gy2_kiri.At(a5 - 2, a6 - 2, 0);
                    }
                    else if ((mul_blur_gy2_kiri.RowSums().Sum()) > 255)
                    {
                        gy2_kiri.At(a5 - 2, a6 - 2, 255);
                    }
                    else
                    {
                        gy2_kiri.At(a5 - 2, a6 - 2, Math.Round(mul_blur_gy2_kiri.RowSums().Sum()));
                    }

                    if ((mul_blur_gxy_kanan.RowSums().Sum()) < 0)
                    {
                        gxy_kanan.At(a5 - 2, a6 - 2, 0);
                    }
                    else if ((mul_blur_gxy_kanan.RowSums().Sum()) > 255)
                    {
                        gxy_kanan.At(a5 - 2, a6 - 2, 255);
                    }
                    else
                    {
                        gxy_kanan.At(a5 - 2, a6 - 2, Math.Round(mul_blur_gxy_kanan.RowSums().Sum()));
                    }

                    if ((mul_blur_gx2_kanan.RowSums().Sum()) < 0)
                    {
                        gx2_kanan.At(a5 - 2, a6 - 2, 0);
                    }
                    else if ((mul_blur_gx2_kanan.RowSums().Sum()) > 255)
                    {
                        gx2_kanan.At(a5 - 2, a6 - 2, 255);
                    }
                    else
                    {
                        gx2_kanan.At(a5 - 2, a6 - 2, Math.Round(mul_blur_gx2_kanan.RowSums().Sum()));
                    }

                    if ((mul_blur_gy2_kanan.RowSums().Sum()) < 0)
                    {
                        gy2_kanan.At(a5 - 2, a6 - 2, 0);
                    }
                    else if ((mul_blur_gy2_kanan.RowSums().Sum()) > 255)
                    {
                        gy2_kanan.At(a5 - 2, a6 - 2, 255);
                    }
                    else
                    {
                        gy2_kanan.At(a5 - 2, a6 - 2, Math.Round(mul_blur_gy2_kanan.RowSums().Sum()));
                    }
                }
            }

            for (x_harris = 0; x_harris <= width - 1; x_harris++)
            {
                for (y_harris = 0; y_harris <= height - 1; y_harris++)
                {
                    if (gx2_kiri.At(x_harris, y_harris) * gy2_kiri.At(x_harris, y_harris) - Math.Pow(gxy_kiri.At(x_harris, y_harris), 2) - alpha * Math.Pow((gx2_kiri.At(x_harris, y_harris) + gy2_kiri.At(x_harris, y_harris)), 2) > threshold)
                    {
                        h_kiri.At(x_harris, y_harris, gx2_kiri.At(x_harris, y_harris) * gy2_kiri.At(x_harris, y_harris) - Math.Pow(gxy_kiri.At(x_harris, y_harris), 2) - alpha * Math.Pow((gx2_kiri.At(x_harris, y_harris) + gy2_kiri.At(x_harris, y_harris)), 2));
                    }
                    else
                    {
                        h_kiri.At(x_harris, y_harris, 0);
                    }
                    if (gx2_kanan.At(x_harris, y_harris) * gy2_kanan.At(x_harris, y_harris) - Math.Pow(gxy_kanan.At(x_harris, y_harris), 2) - alpha * Math.Pow((gx2_kanan.At(x_harris, y_harris) + gy2_kanan.At(x_harris, y_harris)), 2) > threshold)
                    {
                        h_kanan.At(x_harris, y_harris, gx2_kanan.At(x_harris, y_harris) * gy2_kanan.At(x_harris, y_harris) - Math.Pow(gxy_kanan.At(x_harris, y_harris), 2) - alpha * Math.Pow((gx2_kanan.At(x_harris, y_harris) + gy2_kanan.At(x_harris, y_harris)), 2));
                    }
                    else
                    {
                        h_kanan.At(x_harris, y_harris, 0);
                    }
                }
            }
            SolidBrush p;
            Matrix<double> padding_h_kiri = Matrix<double>.Build.Dense(width + padding, height + padding);
            Matrix<double> padding_h_kanan = Matrix<double>.Build.Dense(width + padding, height + padding);
            Matrix<double> padding_nabla_kiri = Matrix<double>.Build.Dense(width + padding, height + padding);
            Matrix<double> padding_nabla_kanan = Matrix<double>.Build.Dense(width + padding, height + padding);
            Matrix<double> kernel_kiri = Matrix<double>.Build.Dense(masking, masking);
            Matrix<double> kernel_kanan = Matrix<double>.Build.Dense(masking, masking);

            for (a15 = pad; a15 <= width - 1 + pad; a15++)
            {
                for (a16 = pad; a16 <= height - 1 + pad; a16++)
                {
                    padding_h_kiri.At(a15, a16, h_kiri[a15 - pad, a16 - pad]);
                    padding_h_kanan.At(a15, a16, h_kanan[a15 - pad, a16 - pad]);
                }
            }
            double max1 = 0;
            double max2 = 0;
            for (a = pad; a <= width - 1 + pad; a++)
            {
                for (b = pad; b <= height - 1 + pad; b++)
                {
                    for (c = a - pad; c <= a + pad; c++)
                    {
                        for (d = b - pad; d <= b + pad; d++)
                        {
                            kernel_kiri.At(c - a + pad, d - b + pad, padding_h_kiri[c, d]);
                            kernel_kanan.At(c - a + pad, d - b + pad, padding_h_kanan[c, d]);
                            if (max1 < padding_h_kiri[c, d])
                            {
                                max1 = padding_h_kiri[c, d];
                            }
                            else
                            {
                                padding_h_kiri.At(c, d, 0);
                            }

                            if (max2 < padding_h_kanan[c, d])
                            {
                                max2 = padding_h_kanan[c, d];
                            }
                            else
                            {
                                padding_h_kanan.At(c, d, 0);
                            }
                        }
                    }
                    max1 = 0;
                    max2 = 0;
                }
            }

            for (a17 = 1; a17 <= width; a17++)
            {
                for (a18 = 1; a18 <= height; a18++)
                {
                    sy_kiri.At(a17 - 1, a18 - 1, (padding_h_kiri[a17, a18 + 1] - padding_h_kiri[a17, a18 - 1]) / 2);
                    sx_kiri.At(a17 - 1, a18 - 1, (padding_h_kiri[a17 + 1, a18] - padding_h_kiri[a17 - 1, a18]) / 2);
                    nabla_kiri.At(a17 - 1, a18 - 1, Math.Sqrt(Math.Pow(sx_kiri[a17 - 1, a18 - 1], 2) + Math.Pow(sy_kiri[a17 - 1, a18 - 1], 2)));

                    sy_kanan.At(a17 - 1, a18 - 1, (padding_h_kanan[a17, a18 + 1] - padding_h_kanan[a17, a18 - 1]) / 2);
                    sx_kanan.At(a17 - 1, a18 - 1, (padding_h_kanan[a17 + 1, a18] - padding_h_kanan[a17 - 1, a18]) / 2);
                    nabla_kanan.At(a17 - 1, a18 - 1, Math.Sqrt(Math.Pow(sx_kanan[a17 - 1, a18 - 1], 2) + Math.Pow(sy_kanan[a17 - 1, a18 - 1], 2)));
                }
            }

            for (a19 = 1; a19 <= width; a19++)
            {
                for (a20 = 1; a20 <= height; a20++)
                {
                    padding_nabla_kiri.At(a19, a20, nabla_kiri[a19 - 1, a20 - 1]);
                    padding_nabla_kanan.At(a19, a20, nabla_kanan[a19 - 1, a20 - 1]);
                }
            }
            int cou1 = 0;
            int cou2 = 0;
            using (var g = Graphics.FromImage(pictureBox1.Image))
            {
                for (a21 = 1; a21 <= width; a21++)
                {
                    for (a22 = 1; a22 <= height; a22++)
                    {
                        p = new SolidBrush(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
                        if (padding_nabla_kiri[a21, a22] > padding_nabla_kiri[a21 + 1, a22 - 1] && padding_nabla_kiri[a21, a22] > padding_nabla_kiri[a21 - 1, a22 + 1])
                        {
                            non_maxima_suppression_kiri.At(a21 - 1, a22 - 1, padding_nabla_kiri[a21, a22]);
                            g.FillRectangle(p, a21, a22, 3, 3);
                            cou1++;
                        }
                        else
                        {
                            non_maxima_suppression_kiri.At(a21 - 1, a22 - 1, 0);
                        }
                    }
                }
            }
            pictureBox1.Refresh();
            using (var h = Graphics.FromImage(pictureBox2.Image))
            {
                for (a23 = 1; a23 <= width; a23++)
                {
                    for (a24 = 1; a24 <= height; a24++)
                    {
                        p = new SolidBrush(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)));
                        if (padding_nabla_kanan[a23, a24] > padding_nabla_kanan[a23 + 1, a24 - 1] && padding_nabla_kanan[a23, a24] > padding_nabla_kanan[a23 - 1, a24 + 1])
                        {
                            non_maxima_suppression_kanan.At(a23 - 1, a24 - 1, padding_nabla_kanan[a23, a24]);
                            h.FillRectangle(p, a23, a24, 3, 3);
                            cou2++;
                        }
                        else
                        {
                            non_maxima_suppression_kanan.At(a23 - 1, a24 - 1, 0);
                        }
                    }
                }
            }
            pictureBox2.Refresh();
            labelsiapharris.Text = "Selesai";
            labelsiapharris.Refresh();
            labelharris1.Text = "Jumlah Titik Citra Kiri :" + cou1.ToString();
            labelharris1.Refresh();
            labelharris2.Text = "Jumlah Titik Citra Kanan : " + cou2.ToString();
            if (cou1 > 0 && cou2 > 0)
            {
                SetAvailableStep(WorkflowStep.Ncc);
            }
            else
            {
                labelsiapharris.Text = "Tidak ada titik pada salah satu citra. Periksa pengaturan Harris.";
            }
            labelharris2.Refresh();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (availableStep < WorkflowStep.Ncc) return;
            SetAvailableStep(WorkflowStep.Ncc);
            if (comboBox2.SelectedItem == null)
            {
                MessageBox.Show(this, "Pilih ukuran mask NCC.");
                return;
            }
            repaint();
            pictureBox3.Image = bitmap;
            pictureBox3.Refresh();
            labelsiapncc.Text = "Proses NCC ...............................";
            labelsiapncc.Refresh();
            int b1, b2, b3, b4, b5, b6, b7, b8, b9, b10, counter_list_kiri, counter_list_kanan;
            double sum_mul_subs, sum_pow_subs_kanan, sum_pow_subs_kiri, sqrt_sum_pow_subs_kanan, sqrt_sum_pow_subs_kiri;
            double max = 0;
            int temp_x = -1;
            int temp_y = -1;
            counter_list_kiri = 0;
            counter_list_kanan = 0;
            double rata2_citra_kiri = nilai_citra_kiri.RowSums().Sum() / (height * width);
            double rata2_citra_kanan = nilai_citra_kanan.RowSums().Sum() / (height * width);
            Matrix<double> padding_ncc_kiri, padding_ncc_kanan, kernel_ncc_kiri, kernel_ncc_kanan, subs_kiri, subs_kanan, mul_subs, pow_subs_kiri, pow_subs_kanan;
            list_kiri = new int[width * height, 2];
            list_kanan = new int[width * height, 2];
            int padding = 8;
            int masking = 9;
            int pad = 4;
            if (comboBox2.SelectedItem == "9x9")
            {
                padding = 8;
                masking = 9;
                pad = 4;
            }
            else if (comboBox2.SelectedItem == "13x13")
            {
                padding = 12;
                masking = 13;
                pad = 6;
            }
            else if (comboBox2.SelectedItem == "17x17")
            {
                padding = 16;
                masking = 17;
                pad = 8;
            }
            else if (comboBox2.SelectedItem == "19x19")
            {
                padding = 18;
                masking = 19;
                pad = 9;
            }
            else if (comboBox2.SelectedItem == "21x21")
            {
                padding = 20;
                masking = 21;
                pad = 10;
            }
            else
            {
                MessageBox.Show("Pilih ukuran masking untuk NCC");
            }

            //Normalized Cross-Correlation
            padding_ncc_kiri = Matrix<double>.Build.Dense(width + padding, height + padding);
            padding_ncc_kanan = Matrix<double>.Build.Dense(width + padding, height + padding);
            kernel_ncc_kiri = Matrix<double>.Build.Dense(masking, masking);
            kernel_ncc_kanan = Matrix<double>.Build.Dense(masking, masking);
            subs_kiri = Matrix<double>.Build.Dense(masking, masking);
            subs_kanan = Matrix<double>.Build.Dense(masking, masking);
            mul_subs = Matrix<double>.Build.Dense(masking, masking);
            pow_subs_kiri = Matrix<double>.Build.Dense(masking, masking);
            pow_subs_kanan = Matrix<double>.Build.Dense(masking, masking);

            for (b1 = pad; b1 <= width - 1 + pad; b1++)
            {
                for (b2 = pad; b2 <= height - 1 + pad; b2++)
                {
                    padding_ncc_kiri.At(b1, b2, nilai_citra_kiri[b1 - pad, b2 - pad]);
                    padding_ncc_kanan.At(b1, b2, nilai_citra_kanan[b1 - pad, b2 - pad]);
                    if (non_maxima_suppression_kiri[b1 - pad, b2 - pad] > 0)
                    {
                        list_kiri[counter_list_kiri, 0] = b1;
                        list_kiri[counter_list_kiri, 1] = b2;
                        counter_list_kiri++;
                    }
                    if (non_maxima_suppression_kanan[b1 - pad, b2 - pad] > 0)
                    {
                        list_kanan[counter_list_kanan, 0] = b1;
                        list_kanan[counter_list_kanan, 1] = b2;
                        counter_list_kanan++;
                    }
                }
            }

            if (counter_list_kiri <= counter_list_kanan)
            {
                list_ncc = Matrix<double>.Build.Dense(counter_list_kiri, 5);
                for (b3 = 0; b3 <= counter_list_kiri - 1; b3++)
                {
                    for (b4 = 0; b4 <= counter_list_kanan - 1; b4++)
                    {
                        for (b5 = list_kiri[b3, 0] - pad; b5 <= list_kiri[b3, 0] + pad; b5++)
                        {
                            for (b6 = list_kiri[b3, 1] - pad; b6 <= list_kiri[b3, 1] + pad; b6++)
                            {
                                kernel_ncc_kiri.At(b5 - list_kiri[b3, 0] + pad, b6 - list_kiri[b3, 1] + pad, padding_ncc_kiri[b5, b6]);
                            }
                        }
                        for (b7 = list_kanan[b4, 0] - pad; b7 <= list_kanan[b4, 0] + pad; b7++)
                        {
                            for (b8 = list_kanan[b4, 1] - pad; b8 <= list_kanan[b4, 1] + pad; b8++)
                            {
                                kernel_ncc_kanan.At(b7 - list_kanan[b4, 0] + pad, b8 - list_kanan[b4, 1] + pad, padding_ncc_kanan[b7, b8]);
                            }
                        }
                        subs_kiri = kernel_ncc_kiri.Subtract(rata2_citra_kiri);
                        subs_kanan = kernel_ncc_kanan.Subtract(rata2_citra_kanan);
                        mul_subs = subs_kiri.PointwiseMultiply(subs_kanan);
                        sum_mul_subs = mul_subs.RowSums().Sum();

                        pow_subs_kiri = subs_kiri.PointwisePower(2);
                        pow_subs_kanan = subs_kanan.PointwisePower(2);
                        sum_pow_subs_kiri = pow_subs_kiri.RowSums().Sum();
                        sum_pow_subs_kanan = pow_subs_kanan.RowSums().Sum();
                        sqrt_sum_pow_subs_kiri = Math.Sqrt(sum_pow_subs_kiri);
                        sqrt_sum_pow_subs_kanan = Math.Sqrt(sum_pow_subs_kanan);

                        if (max < (sum_mul_subs / (sqrt_sum_pow_subs_kiri * sqrt_sum_pow_subs_kanan)))
                        {
                            max = sum_mul_subs / (sqrt_sum_pow_subs_kiri * sqrt_sum_pow_subs_kanan);
                            temp_x = list_kanan[b4, 0];
                            temp_y = list_kanan[b4, 1];
                        }
                    }
                    max = 0;
                    using (var g = Graphics.FromImage(pictureBox3.Image))
                    {
                        Pen p;
                        list_ncc.At(b3, 0, list_kiri[b3, 0]);
                        list_ncc.At(b3, 1, list_kiri[b3, 1]);
                        list_ncc.At(b3, 2, temp_x);
                        list_ncc.At(b3, 3, temp_y);
                        list_ncc.At(b3, 4, max);
                        p = new Pen(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)), 1);
                        g.DrawLine(p, Convert.ToInt32(list_ncc[b3, 0]), Convert.ToInt32(list_ncc[b3, 1]), Convert.ToInt32(list_ncc[b3, 2]) + width, Convert.ToInt32(list_ncc[b3, 3]));
                    }
                }
                count = counter_list_kiri;
                labelncc1.Text = "Jumlah Koresponden : " + counter_list_kiri.ToString();
                labelncc1.Refresh();
            }
            else
            {
                list_ncc = Matrix<double>.Build.Dense(counter_list_kanan, 5);
                for (b3 = 0; b3 <= counter_list_kanan - 1; b3++)
                {
                    for (b4 = 0; b4 <= counter_list_kiri - 1; b4++)
                    {
                        for (b5 = list_kanan[b3, 0] - pad; b5 <= list_kanan[b3, 0] + pad; b5++)
                        {
                            for (b6 = list_kanan[b3, 1] - pad; b6 <= list_kanan[b3, 1] + pad; b6++)
                            {
                                kernel_ncc_kanan.At(b5 - list_kanan[b3, 0] + pad, b6 - list_kanan[b3, 1] + pad, padding_ncc_kanan[b5, b6]);
                            }
                        }
                        for (b7 = list_kiri[b4, 0] - pad; b7 <= list_kiri[b4, 0] + pad; b7++)
                        {
                            for (b8 = list_kiri[b4, 1] - pad; b8 <= list_kiri[b4, 1] + pad; b8++)
                            {
                                kernel_ncc_kiri.At(b7 - list_kiri[b4, 0] + pad, b8 - list_kiri[b4, 1] + pad, padding_ncc_kiri[b7, b8]);
                            }
                        }
                        subs_kiri = kernel_ncc_kiri.Subtract(rata2_citra_kiri);
                        subs_kanan = kernel_ncc_kanan.Subtract(rata2_citra_kanan);
                        mul_subs = subs_kiri.PointwiseMultiply(subs_kanan);
                        sum_mul_subs = mul_subs.RowSums().Sum();

                        pow_subs_kiri = subs_kiri.PointwisePower(2);
                        pow_subs_kanan = subs_kanan.PointwisePower(2);
                        sum_pow_subs_kiri = pow_subs_kiri.RowSums().Sum();
                        sum_pow_subs_kanan = pow_subs_kanan.RowSums().Sum();
                        sqrt_sum_pow_subs_kiri = Math.Sqrt(sum_pow_subs_kiri);
                        sqrt_sum_pow_subs_kanan = Math.Sqrt(sum_pow_subs_kanan);

                        if (max < (sum_mul_subs / (sqrt_sum_pow_subs_kiri * sqrt_sum_pow_subs_kanan)))
                        {
                            max = sum_mul_subs / (sqrt_sum_pow_subs_kiri * sqrt_sum_pow_subs_kanan);
                            temp_x = list_kiri[b4, 0];
                            temp_y = list_kiri[b4, 1];
                        }
                    }
                    max = 0;
                    using (var g = Graphics.FromImage(pictureBox3.Image))
                    {
                        Pen p;
                        list_ncc.At(b3, 0, temp_x);
                        list_ncc.At(b3, 1, temp_y);
                        list_ncc.At(b3, 2, list_kanan[b3, 0]);
                        list_ncc.At(b3, 3, list_kanan[b3, 1]);
                        list_ncc.At(b3, 4, max);
                        p = new Pen(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)), 1);
                        g.DrawLine(p, Convert.ToInt32(list_ncc[b3, 0]), Convert.ToInt32(list_ncc[b3, 1]), Convert.ToInt32(list_ncc[b3, 2]) + width, Convert.ToInt32(list_ncc[b3, 3]));
                    }
                }
                count = counter_list_kanan;
                labelncc1.Text = "Jumlah Koresponden : " + counter_list_kanan.ToString();
                labelncc1.Refresh();
            }
            pictureBox3.Refresh();
            //int colLength = 5;
            //int rowLength = counter_list_kiri;
            //Console.Write("NCC" + Environment.NewLine + Environment.NewLine + Environment.NewLine);
            //for (int i = 0; i < rowLength; i++)
            //{
            //    for (int j = 0; j < colLength; j++)
            //    {
            //        Console.Write(string.Format("{0} ", list_ncc[i, j]));
            //    }
            //    Console.Write(Environment.NewLine + Environment.NewLine);
            //}
            //Console.Write(Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine);
            labelsiapncc.Text = "Selesai";
            if (count >= 5 && count <= short.MaxValue)
            {
                SetAvailableStep(WorkflowStep.Ransac);
            }
            else
            {
                labelsiapncc.Text = "Jumlah korespondensi di luar rentang RANSAC.";
            }
            labelsiapncc.Refresh();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (availableStep < WorkflowStep.Ransac) return;
            SetAvailableStep(WorkflowStep.Ransac);
            if (numericUpDown3.Value > short.MaxValue || numericUpDown4.Value > short.MaxValue)
            {
                MessageBox.Show(this, "Nilai RANSAC harus paling banyak " + short.MaxValue + ".");
                return;
            }
            repaint();
            pictureBox4.Image = bitmap;
            pictureBox4.Refresh();
            labelsiapransac.Text = "Proses RANSAC ...........................";
            labelsiapransac.Refresh();

            //Random Sample Consensus, Normalized Direct Linier Transform, Direct Linier Transform, Singular Value Decomposition
            //RANSAC
            int max_eval = Convert.ToInt16(numericUpDown3.Value);
            double iterasi_n = 0;
            int sample = 4;
            double maks_inliers = 0;
            double min_std = 0;
            double p = 0.99;
            int threshold_dist = Convert.ToInt16(numericUpDown4.Value);
            int counter_kolinier = 0;
            int counter123 = 0;
            int cou = 0;
            double temp_x = -1;
            double temp_y = -1;
            int c1, c2, c3, d1, d2, rnd0, rnd1, rnd2, rnd3;
            double if_1, if_2, if_3, if_4, if_5, if_6, if_7, if_8, if_1_rev, if_2_rev, if_3_rev, if_4_rev, if_5_rev, if_6_rev, if_7_rev, if_8_rev, sum_subs_x, sum_subs_y, sum_subs_x_aksen, sum_subs_y_aksen, s_kiri, s_kanan, tx_kiri, ty_kiri, tx_kanan, ty_kanan, sqrt_d1, sqrt_d2, dist, mean_xx, curr_std, outliers_e, jumlah_inliers;
            Matrix<double> couple, couple2, tnorm_kiri, tnorm_kanan, matriks_a, matriks_h, periksa_kolinier, matriks;
            Vector<double> xi_kiri, xi_kanan, sum_xx, img1;
            Matrix<double> matriks_x_kiri = Matrix<double>.Build.Dense(4, 3);
            Matrix<double> matriks_x_kanan = Matrix<double>.Build.Dense(4, 3);
            Matrix<double> normalized_dlt_kiri = Matrix<double>.Build.Dense(3, 4);
            Matrix<double> normalized_dlt_kanan = Matrix<double>.Build.Dense(3, 4);
            Matrix<double> kv = Matrix<double>.Build.Dense(9, 9);
            Matrix<double> vector_v = Matrix<double>.Build.Dense(9, 9);
            Matrix<double> denorm_matriks_h = Matrix<double>.Build.Dense(3, 3);
            Matrix<double> curr_matriks_h = Matrix<double>.Build.Dense(3, 3);
            Vector<double> sum_row = Vector<double>.Build.Dense(4);
            Vector<double> mul_h_xi_kiri = Vector<double>.Build.Dense(3);
            Vector<double> mul_inv_h_xi_kanan = Vector<double>.Build.Dense(3);
            Vector<double> img2 = Vector<double>.Build.Dense(3);
            Matrix<double> d_inliers = Matrix<double>.Build.Dense(Convert.ToInt16(count), 5);
            curr_d_inliers = Matrix<double>.Build.Dense(Convert.ToInt16(count), 5);
            c1 = 0;
            while (c1 <= max_eval || c1 <= iterasi_n)
            {
                rnd0 = rnd.Next(0, Convert.ToInt16(count) - 1);
                rnd1 = rnd.Next(0, Convert.ToInt16(count) - 1);
                rnd2 = rnd.Next(0, Convert.ToInt16(count) - 1);
                rnd3 = rnd.Next(0, Convert.ToInt16(count) - 1);
                couple = DenseMatrix.OfArray(new double[4, 4]
                {
                                    { list_ncc[rnd0,0], list_ncc[rnd0,1], list_ncc[rnd0,2], list_ncc[rnd0,3]},
                                    { list_ncc[rnd1,0], list_ncc[rnd1,1], list_ncc[rnd1,2], list_ncc[rnd1,3]},
                                    { list_ncc[rnd2,0], list_ncc[rnd2,1], list_ncc[rnd2,2], list_ncc[rnd2,3]},
                                    { list_ncc[rnd3,0], list_ncc[rnd3,1], list_ncc[rnd3,2], list_ncc[rnd3,3]},
                });
                periksa_kolinier = DenseMatrix.OfArray(new double[3, 4]
                {
                                    { couple[1,0]-couple[0,0], couple[1,1]-couple[0,1], couple[1,2]-couple[0,2], couple[1,3]-couple[0,3]},
                                    { couple[2,0]-couple[1,0], couple[2,1]-couple[1,1], couple[2,2]-couple[1,2], couple[2,3]-couple[1,3]},
                                    { couple[3,0]-couple[2,0], couple[3,1]-couple[2,1], couple[3,2]-couple[2,2], couple[3,3]-couple[2,3]}
                });
                if_1 = periksa_kolinier[0, 0] % periksa_kolinier[1, 0];
                if_2 = periksa_kolinier[1, 0] % periksa_kolinier[2, 0];
                if_3 = periksa_kolinier[0, 1] % periksa_kolinier[1, 1];
                if_4 = periksa_kolinier[1, 1] % periksa_kolinier[2, 1];
                if_5 = periksa_kolinier[0, 2] % periksa_kolinier[1, 2];
                if_6 = periksa_kolinier[1, 2] % periksa_kolinier[2, 2];
                if_7 = periksa_kolinier[0, 3] % periksa_kolinier[1, 3];
                if_8 = periksa_kolinier[1, 3] % periksa_kolinier[2, 3];
                if_1_rev = periksa_kolinier[1, 0] % periksa_kolinier[0, 0];
                if_2_rev = periksa_kolinier[2, 0] % periksa_kolinier[1, 0];
                if_3_rev = periksa_kolinier[1, 1] % periksa_kolinier[0, 1];
                if_4_rev = periksa_kolinier[2, 1] % periksa_kolinier[1, 1];
                if_5_rev = periksa_kolinier[1, 2] % periksa_kolinier[0, 2];
                if_6_rev = periksa_kolinier[2, 2] % periksa_kolinier[1, 2];
                if_7_rev = periksa_kolinier[1, 3] % periksa_kolinier[0, 3];
                if_8_rev = periksa_kolinier[2, 3] % periksa_kolinier[1, 3];

                if ((if_1 == 0 && if_2 == 0 && if_3 == 0 && if_4 == 0) || (if_5 == 0 && if_6 == 0 && if_7 == 0 && if_8 == 0) || (if_1_rev == 0 && if_2_rev == 0 && if_3_rev == 0 && if_4_rev == 0) || (if_5_rev == 0 && if_6_rev == 0 && if_7_rev == 0 && if_8_rev == 0))
                {
                    counter_kolinier++;
                }
                else
                {
                    //Normalized Direct Linier Transform, Direct Linier Transform, Singular Value Decomposition
                    //NDLT
                    sum_row = couple.ColumnSums().Divide(sample);
                    sum_subs_x = 0;
                    sum_subs_y = 0;
                    sum_subs_x_aksen = 0;
                    sum_subs_y_aksen = 0;
                    for (d1 = 0; d1 <= sample - 1; d1++)
                    {
                        sum_subs_x = sum_subs_x + Math.Pow((couple[d1, 0] - sum_row[0]), 2);
                        sum_subs_y = sum_subs_y + Math.Pow((couple[d1, 1] - sum_row[1]), 2);
                        sum_subs_x_aksen = sum_subs_x_aksen + Math.Pow((couple[d1, 2] - sum_row[2]), 2);
                        sum_subs_y_aksen = sum_subs_y_aksen + Math.Pow((couple[d1, 3] - sum_row[3]), 2);
                    }
                    if (!((sum_subs_x == 0 && sum_subs_y == 0) || (sum_subs_x_aksen == 0 && sum_subs_y_aksen == 0)))
                    {
                        s_kiri = Math.Sqrt(2) / (Math.Sqrt(sum_subs_x + sum_subs_y) / sample);
                        s_kanan = Math.Sqrt(2) / (Math.Sqrt(sum_subs_x_aksen + sum_subs_y_aksen) / sample);
                        tx_kiri = -s_kiri * sum_row[0];
                        ty_kiri = -s_kiri * sum_row[1];
                        tx_kanan = -s_kanan * sum_row[2];
                        ty_kanan = -s_kanan * sum_row[3];
                        tnorm_kiri = DenseMatrix.OfArray(new double[3, 3]
                        {
                                        {s_kiri,0,tx_kiri },
                                        {0,s_kiri,ty_kiri },
                                        {0,0,1 }
                        });
                        tnorm_kanan = DenseMatrix.OfArray(new double[3, 3]
                        {
                                        {s_kanan,0,tx_kanan },
                                        {0,s_kanan,ty_kanan },
                                        {0,0,1 }
                        });

                        for (d2 = 0; d2 <= sample - 1; d2++)
                        {
                            matriks_x_kiri.At(d2, 0, couple[d2, 0]);
                            matriks_x_kiri.At(d2, 1, couple[d2, 1]);
                            matriks_x_kiri.At(d2, 2, 1);
                            matriks_x_kanan.At(d2, 0, couple[d2, 2]);
                            matriks_x_kanan.At(d2, 1, couple[d2, 3]);
                            matriks_x_kanan.At(d2, 2, 1);
                        }
                        normalized_dlt_kiri = tnorm_kiri * matriks_x_kiri.Transpose();
                        normalized_dlt_kanan = tnorm_kanan * matriks_x_kanan.Transpose();

                        double[,] xy_kiri = new double[4, 2]
                            {
                            { normalized_dlt_kiri[0, 0]  /normalized_dlt_kiri[2,0], normalized_dlt_kiri[1, 0] / normalized_dlt_kiri[2, 0] },
                            { normalized_dlt_kiri[0, 1] / normalized_dlt_kiri[2, 1], normalized_dlt_kiri[1, 1] / normalized_dlt_kiri[2, 1] },
                            { normalized_dlt_kiri[0, 2] / normalized_dlt_kiri[2, 2], normalized_dlt_kiri[1, 2] / normalized_dlt_kiri[2, 2] },
                            { normalized_dlt_kiri[0, 3] / normalized_dlt_kiri[2, 3], normalized_dlt_kiri[1, 3] / normalized_dlt_kiri[2, 3] },

                            };
                        double[,] xy_kanan = new double[4, 2]
                            {
                            { normalized_dlt_kanan[0, 0]  /normalized_dlt_kanan[2,0], normalized_dlt_kanan[1, 0] / normalized_dlt_kanan[2, 0] },
                            { normalized_dlt_kanan[0, 1] / normalized_dlt_kanan[2, 1], normalized_dlt_kanan[1, 1] / normalized_dlt_kanan[2, 1] },
                            { normalized_dlt_kanan[0, 2] / normalized_dlt_kanan[2, 2], normalized_dlt_kanan[1, 2] / normalized_dlt_kanan[2, 2] },
                            { normalized_dlt_kanan[0, 3] / normalized_dlt_kanan[2, 3], normalized_dlt_kanan[1, 3] / normalized_dlt_kanan[2, 3] },

                            };
                        //Console.Write("ndlt_kiri" + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //for (int i = 0; i < 3; i++)
                        //{
                        //    for (int j = 0; j < 4; j++)
                        //    {
                        //        Console.Write(string.Format("{0} ", normalized_dlt_kiri[i, j]));
                        //    }
                        //    Console.Write(Environment.NewLine + Environment.NewLine);
                        //}
                        //Console.Write(Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //Console.Write("ndlt_kanan" + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //for (int i = 0; i < 3; i++)
                        //{
                        //    for (int j = 0; j < 4; j++)
                        //    {
                        //        Console.Write(string.Format("{0} ", normalized_dlt_kanan[i, j]));
                        //    }
                        //    Console.Write(Environment.NewLine + Environment.NewLine);
                        //}
                        //Console.Write(Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //Console.Write("xy_kiri" + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //for (int i = 0; i < 4; i++)
                        //{
                        //    for (int j = 0; j < 2; j++)
                        //    {
                        //        Console.Write(string.Format("{0} ", xy_kiri[i, j]));
                        //    }
                        //    Console.Write(Environment.NewLine + Environment.NewLine);
                        //}
                        //Console.Write(Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //Console.Write("xy_kanan" + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //for (int i = 0; i < 4; i++)
                        //{
                        //    for (int j = 0; j < 2; j++)
                        //    {
                        //        Console.Write(string.Format("{0} ", xy_kanan[i, j]));
                        //    }
                        //    Console.Write(Environment.NewLine + Environment.NewLine);
                        //}
                        //Console.Write(Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine);

                        //SVD
                        couple2 = DenseMatrix.OfArray(new double[4, 4]
                        {
                        {xy_kiri[0,0],xy_kiri[0,1],xy_kanan[0,0],xy_kanan[0,1] },
                        {xy_kiri[1,0],xy_kiri[1,1],xy_kanan[1,0],xy_kanan[1,1] },
                        {xy_kiri[2,0],xy_kiri[2,1],xy_kanan[2,0],xy_kanan[2,1] },
                        {xy_kiri[3,0],xy_kiri[3,1],xy_kanan[3,0],xy_kanan[3,1] },
                        });
                        //Console.Write("couple2" + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //for (int i = 0; i < 4; i++)
                        //{
                        //    for (int j = 0; j < 4; j++)
                        //    {
                        //        Console.Write(string.Format("{0} ", couple2[i, j]));
                        //    }
                        //    Console.Write(Environment.NewLine + Environment.NewLine);
                        //}
                        //Console.Write(Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine);

                        matriks_a = DenseMatrix.OfArray(new double[8, 9]
                        {
                                        {-couple2[0,0],-couple2[0,1],-1,            0,            0, 0,couple2[0,2]*couple2[0,0],couple2[0,2]*couple2[0,1],couple2[0,2] },
                                        {            0,            0, 0,-couple2[0,0],-couple2[0,1],-1,couple2[0,3]*couple2[0,0],couple2[0,3]*couple2[0,1],couple2[0,3] },
                                        {-couple2[1,0],-couple2[1,1],-1,            0,            0, 0,couple2[1,2]*couple2[1,0],couple2[1,2]*couple2[1,1],couple2[1,2] },
                                        {            0,            0, 0,-couple2[1,0],-couple2[1,1],-1,couple2[1,3]*couple2[1,0],couple2[1,3]*couple2[1,1],couple2[1,3] },
                                        {-couple2[2,0],-couple2[2,1],-1,            0,            0, 0,couple2[2,2]*couple2[2,0],couple2[2,2]*couple2[2,1],couple2[2,2] },
                                        {            0,            0, 0,-couple2[2,0],-couple2[2,1],-1,couple2[2,3]*couple2[2,0],couple2[2,3]*couple2[2,1],couple2[2,3] },
                                        {-couple2[3,0],-couple2[3,1],-1,            0,            0, 0,couple2[3,2]*couple2[3,0],couple2[3,2]*couple2[3,1],couple2[3,2] },
                                        {            0,            0, 0,-couple2[3,0],-couple2[3,1],-1,couple2[3,3]*couple2[3,0],couple2[3,3]*couple2[3,1],couple2[3,3] }
                        });
                        kv = matriks_a.Transpose() * matriks_a;
                        //Console.Write("matrik_a" + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //for (int i = 0; i < 8; i++)
                        //{
                        //    for (int j = 0; j < 9; j++)
                        //    {
                        //        Console.Write(string.Format("{0} ", matriks_a[i, j]));
                        //    }
                        //    Console.Write(Environment.NewLine + Environment.NewLine);
                        //}
                        //Console.Write(Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //Console.Write("kv" + Environment.NewLine + Environment.NewLine + Environment.NewLine);
                        //for (int i = 0; i < 9; i++)
                        //{
                        //    for (int j = 0; j < 9; j++)
                        //    {
                        //        Console.Write(string.Format("{0} ", kv[i, j]));
                        //    }
                        //    Console.Write(Environment.NewLine + Environment.NewLine);
                        //}
                        //Console.Write(Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine + Environment.NewLine);

                        var evd = kv.Evd(Symmetricity.Symmetric);
                        vector_v = evd.EigenVectors;
                        matriks_h = DenseMatrix.OfArray(new double[3, 3]
                        {
                                            {vector_v[0,8],vector_v[1,8],vector_v[2,8] },
                                            {vector_v[3,8],vector_v[4,8],vector_v[5,8] },
                                            {vector_v[6,8],vector_v[7,8],1}
                        });

                        //NDLT
                        denorm_matriks_h = tnorm_kanan.Inverse() * matriks_h * tnorm_kiri;

                        //RANSAC
                        jumlah_inliers = 0;
                        for (c2 = 0; c2 <= count - 1; c2++)
                        {
                            xi_kiri = DenseVector.OfArray(new double[3] { list_ncc[c2, 0], list_ncc[c2, 1], 1 });
                            xi_kanan = DenseVector.OfArray(new double[3] { list_ncc[c2, 2], list_ncc[c2, 3], 1 });
                            mul_h_xi_kiri = denorm_matriks_h * xi_kiri;
                            mul_inv_h_xi_kanan = denorm_matriks_h.Inverse() * xi_kanan;
                            sqrt_d1 = Math.Sqrt(((xi_kanan - mul_h_xi_kiri).PointwisePower(2)).Sum());
                            sqrt_d2 = Math.Sqrt(((xi_kiri - mul_inv_h_xi_kanan).PointwisePower(2)).Sum());
                            dist = sqrt_d1 + sqrt_d2;
                            if (dist < threshold_dist)
                            {
                                d_inliers.At(c2, 0, list_ncc[c2, 0]);
                                d_inliers.At(c2, 1, list_ncc[c2, 1]);
                                d_inliers.At(c2, 2, list_ncc[c2, 2]);
                                d_inliers.At(c2, 3, list_ncc[c2, 3]);
                                d_inliers.At(c2, 4, dist);
                                jumlah_inliers++;
                            }
                        }

                        mean_xx = (couple[0, 0] + couple[1, 0] + couple[2, 0] + couple[3, 0]) / 4;
                        sum_xx = DenseVector.OfArray(new double[4] { Math.Pow(couple[0, 0] - mean_xx, 2), Math.Pow(couple[1, 0] - mean_xx, 2), Math.Pow(couple[2, 0] - mean_xx, 2), Math.Pow(couple[3, 0] - mean_xx, 2) });
                        curr_std = (Math.Sqrt(sum_xx.Sum()) / (sample - 1));
                        outliers_e = 1 - (jumlah_inliers / count);
                        if ((jumlah_inliers > maks_inliers) || (jumlah_inliers == maks_inliers && curr_std < min_std))
                        {
                            curr_matriks_h = denorm_matriks_h;
                            maks_inliers = jumlah_inliers;
                            min_std = curr_std;
                            iterasi_n = Math.Round(Math.Log(1 - p) / Math.Log((1 - Math.Pow((1 - outliers_e), sample))));
                            curr_d_inliers = d_inliers;
                        }
                        //Console.Write("loop " + string.Format("{0} ", c1 + Environment.NewLine));
                        //Console.Write("jumlah_inliers " + string.Format("{0} ", jumlah_inliers + Environment.NewLine));
                    }
                }
                c1++;
            }

            using (var g = Graphics.FromImage(pictureBox4.Image))
            {
                Pen pen;
                for (int fk = 0; fk <= maks_inliers - 1; fk++)
                {
                    pen = new Pen(Color.FromArgb(rnd.Next(256), rnd.Next(256), rnd.Next(256)), 1);
                    g.DrawLine(pen, Convert.ToInt32(curr_d_inliers[fk, 0]), Convert.ToInt32(curr_d_inliers[fk, 1]), Convert.ToInt32(curr_d_inliers[fk, 2]) + width, Convert.ToInt32(curr_d_inliers[fk, 3]));
                }
                pictureBox4.Refresh();
            }

            labelsiapransac.Text = "Selesai";
            labelsiapransac.Refresh();
            c1 = c1 - 1;
            labelransac1.Text = "Jumlah Looping : " + c1.ToString();
            labelransac1.Refresh();
            if (maks_inliers >= 8)
            {
                SetAvailableStep(WorkflowStep.Reconstruction);
            }
            else
            {
                labelsiapransac.Text = "Perlu sedikitnya delapan pasangan inlier.";
            }
            
        }
        private void aboutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            About obj = new About();
            obj.Show();
        }

        private void helpToolStripMenuItem_Click(object sender, EventArgs e)
        {
            HelpSegmentasi obj = new HelpSegmentasi();
            obj.Show();
        }

    }
}
