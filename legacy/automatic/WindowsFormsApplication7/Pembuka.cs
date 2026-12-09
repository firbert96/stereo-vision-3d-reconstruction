using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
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
            Kamera obj = new Kamera();
            this.Hide();
            obj.Show();
        }
    }
}
