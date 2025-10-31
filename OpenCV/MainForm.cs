using System;
using System.Drawing;
using System.Windows.Forms;
using OpenCvSharp;

namespace OpenCV
{
    public partial class MainForm : Form
    {
        private VideoCapture camera;
        private CascadeClassifier faceCascade;
        private PictureBox pictureBox;
        private Button btnStart;
        private Button btnStop;
        private Label lblStatus;
        private System.Windows.Forms.Timer timer;

        public MainForm()
        {
            InitializeComponents();
            LoadFaceClassifier();
        }

        private void InitializeComponents()
        {
            this.Text = "Basit Yüz Tanıma";
            this.Size = new System.Drawing.Size(700, 600);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.LightGray;

            // PictureBox
            pictureBox = new PictureBox();
            pictureBox.Location = new System.Drawing.Point(20, 20);
            pictureBox.Size = new System.Drawing.Size(640, 480);
            pictureBox.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox.BorderStyle = BorderStyle.FixedSingle;
            pictureBox.BackColor = Color.Black;
            this.Controls.Add(pictureBox);

            // Butonlar
            btnStart = new Button();
            btnStart.Location = new System.Drawing.Point(20, 510);
            btnStart.Size = new System.Drawing.Size(100, 30);
            btnStart.Text = "Başlat";
            btnStart.BackColor = Color.LightGreen;
            btnStart.Click += BtnStart_Click;
            this.Controls.Add(btnStart);

            btnStop = new Button();
            btnStop.Location = new System.Drawing.Point(130, 510);
            btnStop.Size = new System.Drawing.Size(100, 30);
            btnStop.Text = "Durdur";
            btnStop.BackColor = Color.LightCoral;
            btnStop.Click += BtnStop_Click;
            btnStop.Enabled = false;
            this.Controls.Add(btnStop);

            // Durum Label
            lblStatus = new Label();
            lblStatus.Location = new System.Drawing.Point(240, 510);
            lblStatus.Size = new System.Drawing.Size(300, 30);
            lblStatus.Text = "Hazır - Başlat butonuna tıkla";
            this.Controls.Add(lblStatus);

            // Timer
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 30;
            timer.Tick += ProcessFrame;
        }

        private void LoadFaceClassifier()
        {
            try
            {
                faceCascade = new CascadeClassifier("haarcascade_frontalface_default.xml");
                lblStatus.Text = "✅ Yüz tanıma hazır!";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "❌ Yüz tanıma yüklenemedi";
                MessageBox.Show($"Haar cascade dosyası yüklenemedi: {ex.Message}");
            }
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            try
            {
                camera = new VideoCapture(0);
                camera.Set(VideoCaptureProperties.FrameWidth, 640);
                camera.Set(VideoCaptureProperties.FrameHeight, 480);

                if (!camera.IsOpened())
                {
                    MessageBox.Show("Kamera açılamadı!");
                    return;
                }

                timer.Start();
                btnStart.Enabled = false;
                btnStop.Enabled = true;
                lblStatus.Text = "Kamera çalışıyor... Yüzler aranıyor";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kamera başlatılamadı: {ex.Message}");
            }
        }

        private void BtnStop_Click(object sender, EventArgs e)
        {
            timer.Stop();
            camera?.Release();
            pictureBox.Image = null;
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            lblStatus.Text = "Kamera durduruldu";
        }

        private void ProcessFrame(object sender, EventArgs e)
        {
            if (camera == null || !camera.IsOpened()) return;

            try
            {
                using (Mat frame = new Mat())
                {
                    camera.Read(frame);
                    if (frame.Empty()) return;

                    DetectFaces(frame);
                    pictureBox.Image = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(frame);
                }
            }
            catch
            {
                // Hata durumunda sessizce devam et
            }
        }

        private void DetectFaces(Mat frame)
        {
            if (faceCascade == null) return;

            using (Mat gray = new Mat())
            {
                Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);

                // Yüzleri tespit et
                var faces = faceCascade.DetectMultiScale(
                    gray,
                    scaleFactor: 1.1,
                    minNeighbors: 5,
                    minSize: new OpenCvSharp.Size(30, 30)
                );

                // Yüzleri işaretle
                foreach (var face in faces)
                {
                    Cv2.Rectangle(frame, face, new Scalar(0, 255, 0), 2);

                    // Yüz yazısı
                    Cv2.PutText(frame, "YUZ", new OpenCvSharp.Point(face.X, face.Y - 10),
                               HersheyFonts.HersheySimplex, 0.6, new Scalar(0, 255, 0), 2);
                }

                // Yüz sayısını göster
                Cv2.PutText(frame, $"Yuz Sayisi: {faces.Length}", new OpenCvSharp.Point(10, 30),
                           HersheyFonts.HersheySimplex, 0.7, new Scalar(255, 255, 255), 2);

                lblStatus.Text = $"Çalışıyor - {faces.Length} yüz tespit edildi";
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            timer?.Stop();
            camera?.Release();
            Cv2.DestroyAllWindows();
            base.OnFormClosing(e);
        }
    }
}