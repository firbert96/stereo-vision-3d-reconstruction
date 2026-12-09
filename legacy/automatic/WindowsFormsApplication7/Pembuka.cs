using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApplication7
{
    public partial class Pembuka : Form
    {
        public Pembuka()
        {
            InitializeComponent();
        }

        private void Rekonstruksi3D_Load(object sender, EventArgs e)
        {
            
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Segmentasi segmentation;
            using (var camera = new Kamera())
            {
                if (camera.ShowDialog(this) != DialogResult.OK) return;
                segmentation = new Segmentasi(camera.LeftImage, camera.RightImage);
            }
            ShowSegmentation(segmentation);
        }

        private void openSamplesButton_Click(object sender, EventArgs e)
        {
            var sampleFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "datasets", "sample", "automatic");
            using (var picker = new OpenFileDialog
            {
                InitialDirectory = sampleFolder,
                Filter = "JPEG (*.jpg;*.jpeg)|*.jpg;*.jpeg",
                Title = "Pilih citra kiri"
            })
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                string left = picker.FileName;
                picker.Title = "Pilih citra kanan";
                picker.InitialDirectory = Path.GetDirectoryName(left);
                picker.FileName = "";
                if (picker.ShowDialog(this) != DialogResult.OK) return;

                string right = picker.FileName;
                Segmentasi segmentation;
                try
                {
                    using (var leftImage = Image.FromFile(left))
                    using (var rightImage = Image.FromFile(right))
                    {
                        if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase) || leftImage.Size != rightImage.Size)
                        {
                            MessageBox.Show(this, "Pilih dua citra berbeda dengan ukuran yang sama.");
                            return;
                        }
                        segmentation = new Segmentasi(leftImage, rightImage);
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is OutOfMemoryException)
                {
                    MessageBox.Show(this, "Citra tidak dapat dibuka.");
                    return;
                }
                ShowSegmentation(segmentation);
            }
        }

        private void ShowSegmentation(Segmentasi segmentation)
        {
            segmentation.FormClosed += (sender, args) => Show();
            Hide();
            segmentation.Show();
        }
    }
}
