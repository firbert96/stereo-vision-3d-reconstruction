using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenTK;
using OpenTK.Graphics.OpenGL;

namespace WindowsFormsApplication7
{
    public class game
    {
        double[] z_3d = new double[8];
        double[] y_3d = new double[8];
        double[] x_3d = new double[8];
        //double[] x = new double[8] { 917, 1233, 1119, 853, 939, 1255, 1112, 867 };
        //double[] x1 = new double[8] { 240, 551, 595, 355, 267, 585, 607, 360 };
        //double[] y = new double[8] { 482, 482, 468, 459, 177, 176, 233, 232 };
        //double[] y1 = new double[8] { 483, 484, 469, 470, 172, 177, 237, 234 };
        double[] point_a, point_b, point_c, point_d, point_e, point_f, point_g, point_h;
        GameWindow window;
        double theta = 0.0;
        public game(GameWindow window,double baseline,double fokus,double[] x,double[]x1,double[]y,double[]y1)
        {

            this.window = window;
            for (int i = 0; i < 8; i++)
            {
                z_3d[i] = Math.Round(baseline * fokus / (x[i] - x1[i]), 3);
                x_3d[i] = Math.Round(x[i] * z_3d[i] / fokus, 3);
                y_3d[i] = Math.Round(y[i] * z_3d[i] / fokus, 3);
            }
            //Console.Write(z_3d[0].ToString() + " " + z_3d[1].ToString() + " " + z_3d[2].ToString() + " " + z_3d[3].ToString() + " " + z_3d[4].ToString() + " " + z_3d[5].ToString() + " " + z_3d[6].ToString() + " " + z_3d[7].ToString() + Environment.NewLine);
            //Console.Write(x_3d[0].ToString() + " " + x_3d[1].ToString() + " " + x_3d[2].ToString() + " " + x_3d[3].ToString() + " " + x_3d[4].ToString() + " " + x_3d[5].ToString() + " " + x_3d[6].ToString() + " " + x_3d[7].ToString() + Environment.NewLine);
            //Console.Write(y_3d[0].ToString() + " " + y_3d[1].ToString() + " " + y_3d[2].ToString() + " " + y_3d[3].ToString() + " " + y_3d[4].ToString() + " " + y_3d[5].ToString() + " " + y_3d[6].ToString() + " " + y_3d[7].ToString() + Environment.NewLine);
            double xa = x_3d[0];
            double ya = y_3d[0];
            double za = z_3d[0];

            double xb = x_3d[1];
            double yb = y_3d[1];
            double zb = z_3d[1];

            double xc = x_3d[2];
            double yc = y_3d[2];
            double zc = z_3d[2];

            double xd = x_3d[3];
            double yd = y_3d[3];
            double zd = z_3d[3];

            double xe = x_3d[4];
            double ye = y_3d[4];
            double ze = z_3d[4];

            double xf = x_3d[5];
            double yf = y_3d[5];
            double zf = z_3d[5];

            double xg = x_3d[6];
            double yg = y_3d[6];
            double zg = z_3d[6];

            double xh = x_3d[7];
            double yh = y_3d[7];
            double zh = z_3d[7];

            point_a = new double[3] { (xb - xa) / -2, (ye - ya) / -2, (za - zd) / 2 };
            point_b = new double[3] { (xb - xa) / 2, (yf - yb) / -2, (zb - zc) / 2 };
            point_c = new double[3] { (xc - xd) / 2, (yg - yc) / -2, (zb - zc) / -2 };
            point_d = new double[3] { (xc - xd) / -2, (yh - yd) / -2, (za - zd) / -2 };
            point_e = new double[3] { (xf - xe) / -2, (ye - ya) / 2, (ze - zh) / 2 };
            point_f = new double[3] { (xf - xe) / 2, (yf - yb) / 2, (zf - zg) / 2 };
            point_g = new double[3] { (xg - xh) / 2, (yg - yc) / 2, (zf - zg) / -2 };
            point_h = new double[3] { (xg - xh) / -2, (yh - yd) / 2, (ze - zh) / -2 };
            //point_a = new double[3] { xa, ya, za };
            //point_b = new double[3] { xb, yb, zb };
            //point_c = new double[3] { xc, yc, zc };
            //point_d = new double[3] { xd, yd, zd };
            //point_e = new double[3] { xe, ye, ze };
            //point_f = new double[3] { xf, yf, zf };
            //point_g = new double[3] { xg, yg, zg };
            //point_h = new double[3] { xh, yh, zh };
            Start();
        }
        void Start()
        {
            window.Load += loaded;
            window.Resize += resize;
            window.RenderFrame += renderF;
            window.Run(1.0 / 60.0);
        }
        void resize(object ob, EventArgs e)
        {
            GL.Viewport(0, 0, window.Width, window.Height);
            GL.MatrixMode(MatrixMode.Projection);
            GL.LoadIdentity();
            //GL.Ortho(0f,500f,0f,500f,-1000,0);
            Matrix4 matrix = Matrix4.Perspective(300.0f, (float)window.Width / window.Height, 1f, 500f);
            GL.LoadMatrix(ref matrix);
            GL.MatrixMode(MatrixMode.Modelview);
        }
        void loaded(object o, EventArgs e)
        {
            GL.ClearColor(0f, 0f, 0f, 0f);
            GL.Enable(EnableCap.DepthTest);
        }
        void renderF(object o, EventArgs e)
        {
            GL.LoadIdentity();
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
            GL.Translate(0.0, 0.0, -300.0f);
            GL.Rotate(theta, 1.0, 0.0, 0.0);
            GL.Rotate(theta, 1.0, 0.0, 1.0);

            //GL.Begin(BeginMode.Quads);

            ////bottom 
            //GL.Color3(1.0, 0.0, 0.0);
            //GL.Vertex3(point_a);
            //GL.Vertex3(point_b);
            //GL.Vertex3(point_c);
            //GL.Vertex3(point_d);

            ////top
            //GL.Color3(0.0, 1.0, 1.0);
            //GL.Vertex3(point_e);
            //GL.Vertex3(point_f);
            //GL.Vertex3(point_g);
            //GL.Vertex3(point_h);

            ////front
            //GL.Color3(1.0, 1.0, 0.0);
            //GL.Vertex3(point_a);
            //GL.Vertex3(point_b);
            //GL.Vertex3(point_f);
            //GL.Vertex3(point_e);

            ////right
            //GL.Color3(0.0, 1.0, 0.0);
            //GL.Vertex3(point_b);
            //GL.Vertex3(point_c);
            //GL.Vertex3(point_g);
            //GL.Vertex3(point_f);

            ////back
            //GL.Color3(1.0, 0.0, 1.0);
            //GL.Vertex3(point_c);
            //GL.Vertex3(point_d);
            //GL.Vertex3(point_h);
            //GL.Vertex3(point_g);

            ////left
            //GL.Color3(0.0, 0.0, 1.0);
            //GL.Vertex3(point_d);
            //GL.Vertex3(point_a);
            //GL.Vertex3(point_e);
            //GL.Vertex3(point_h);
            //GL.End();

            GL.Begin(BeginMode.Lines);

            //AB
            GL.Vertex3(point_a);
            GL.Vertex3(point_b);

            //BC
            GL.Vertex3(point_b);
            GL.Vertex3(point_c);

            //CD
            GL.Vertex3(point_c);
            GL.Vertex3(point_d);

            //DA
            GL.Vertex3(point_d);
            GL.Vertex3(point_a);

            //EF
            GL.Vertex3(point_e);
            GL.Vertex3(point_f);

            //FG
            GL.Vertex3(point_f);
            GL.Vertex3(point_g);

            //GH
            GL.Vertex3(point_g);
            GL.Vertex3(point_h);

            //HE
            GL.Vertex3(point_h);
            GL.Vertex3(point_e);

            //AE
            GL.Vertex3(point_a);
            GL.Vertex3(point_e);

            //BF
            GL.Vertex3(point_b);
            GL.Vertex3(point_f);
            
            //CG
            GL.Vertex3(point_c);
            GL.Vertex3(point_g);

            //DH
            GL.Vertex3(point_d);
            GL.Vertex3(point_h);
            GL.End();
            window.SwapBuffers();
            theta += 1.0;
            if (theta > 360)
            {
                theta -= 360;
            }
        }

    }
}
