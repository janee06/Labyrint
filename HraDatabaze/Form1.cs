using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.Sqlite;
using System.Data;

namespace HraDatabaze
{
    public partial class Form1 : Form
    {
        // ===== POHYB =====
        bool goLeft, goRight, goUp, goDown;
        int speed = 5;

        // ===== STAV HRY =====
        bool hraBezi = false;

        // ===== ZDI =====
        List<PictureBox> walls = new List<PictureBox>();
        Point startPosition;

        // ===== HVÌZDIÈKY =====
        List<PictureBox> stars = new List<PictureBox>();
        int collectedStars = 0;
        int totalStars = 0;

        // ===== ÈAS =====
        DateTime startTime;

        // ===== DATABÁZE =====
        string connectionString = "Data Source=labyrint.db";

        public Form1()
        {
            InitializeComponent();

            KeyPreview = true;
            KeyDown += Form1_KeyDown;
            KeyUp += Form1_KeyUp;

            timer1.Interval = 20;
            timer1.Tick += Timer1_Tick;
            timer1.Stop(); // hra se nespustí sama

            NajdiZdi();
            NajdiHvezdy();
            startPosition = player.Location;

            VytvorDatabazi();
            NactiVysledky();

            labelStars.Text = $"? 0/{totalStars}";
        }

        // ================== OVLÁDÁNÍ ==================
        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            if (!hraBezi) return;

            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) goLeft = true;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) goRight = true;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) goUp = true;
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) goDown = true;
        }

        private void Form1_KeyUp(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) goLeft = false;
            if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) goRight = false;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) goUp = false;
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) goDown = false;
        }

        // ================== TIMER ==================
        private void Timer1_Tick(object? sender, EventArgs e)
        {
            PohybHrace();
            KontrolaHvezd();
            KontrolaCile();
        }

        // ================== POHYB HRÁÈE ==================
        private void PohybHrace()
        {
            Point oldPos = player.Location;

            if (goLeft) player.Left -= speed;
            if (goRight) player.Left += speed;
            if (goUp) player.Top -= speed;
            if (goDown) player.Top += speed;

            foreach (PictureBox wall in walls)
            {
                if (player.Bounds.IntersectsWith(wall.Bounds))
                {
                    player.Location = oldPos;
                    return;
                }
            }
        }

        // ================== ZDI ==================
        private void NajdiZdi()
        {
            walls.Clear();

            foreach (Control c in Controls)
            {
                if (c is PictureBox pb && pb.Tag?.ToString() == "wall")
                {
                    walls.Add(pb);
                }
            }
        }

        // ================== HVÌZDIÈKY ==================
        private void NajdiHvezdy()
        {
            stars.Clear();

            foreach (Control c in Controls)
            {
                if (c is PictureBox pb && pb.Tag?.ToString() == "star")
                {
                    stars.Add(pb);
                }
            }

            totalStars = stars.Count;
        }

        private void KontrolaHvezd()
        {
            foreach (PictureBox star in stars.ToList())
            {
                if (player.Bounds.IntersectsWith(star.Bounds))
                {
                    collectedStars++;
                    star.Visible = false;
                    stars.Remove(star);

                    labelStars.Text = $"? {collectedStars}/{totalStars}";
                }
            }
        }

        // ================== CÍL ==================
        private void KontrolaCile()
        {
            foreach (Control c in Controls)
            {
                if (c is PictureBox pb && pb.Tag?.ToString() == "goal")
                {
                    if (player.Bounds.IntersectsWith(pb.Bounds))
                    {
                        if (collectedStars < totalStars)
                        {
                            MessageBox.Show("Nejdøív seber všechny hvìzdièky ?");
                            return;
                        }

                        ZastavHru();

                        int seconds = (int)(DateTime.Now - startTime).TotalSeconds;
                        UlozVyhru(seconds);
                        NactiVysledky();

                        MessageBox.Show($"Vyhrál/a jsi!\nÈas: {seconds} s");

                        RestartHry();
                        return;
                    }
                }
            }
        }

        // ================== OVLÁDÁNÍ HRY ==================
        private void SpustHru()
        {
            if (hraBezi) return;

            startTime = DateTime.Now;
            hraBezi = true;
            timer1.Start();
        }

        private void ZastavHru()
        {
            timer1.Stop();
            hraBezi = false;
        }

        private void ResetHry()
        {
            ZastavHru();
            player.Location = startPosition;
            startTime = DateTime.Now;

            collectedStars = 0;
            labelStars.Text = $"? 0/{totalStars}";
            NajdiHvezdy();
            foreach (PictureBox star in stars)
                star.Visible = true;
        }

        private void RestartHry()
        {
            player.Location = startPosition;
            startTime = DateTime.Now;

            collectedStars = 0;
            labelStars.Text = $"? 0/{totalStars}";

            NajdiHvezdy();
            foreach (PictureBox star in stars)
                star.Visible = true;

            timer1.Start();
        }

        // ================== DATABÁZE ==================
        private void VytvorDatabazi()
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText =
            @"CREATE TABLE IF NOT EXISTS Wins (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TimeInSeconds INTEGER,
                PlayedAt TEXT
            );";

            cmd.ExecuteNonQuery();
        }

        private void UlozVyhru(int seconds)
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText =
            @"INSERT INTO Wins (TimeInSeconds, PlayedAt)
              VALUES ($time, $date);";

            cmd.Parameters.AddWithValue("$time", seconds);
            cmd.Parameters.AddWithValue("$date",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            cmd.ExecuteNonQuery();
        }

        private void NactiVysledky()
        {
            using var conn = new SqliteConnection(connectionString);
            conn.Open();

            var cmd = conn.CreateCommand();
            cmd.CommandText =
            @"SELECT 
                TimeInSeconds AS 'Èas (s)',
                PlayedAt AS 'Datum'
              FROM Wins
              ORDER BY TimeInSeconds ASC;";

            var reader = cmd.ExecuteReader();

            DataTable table = new DataTable();
            table.Load(reader);

            dataGridView1.DataSource = table;
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            SpustHru();
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            ZastavHru();
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            ResetHry();
        }

        private void pictureBox15_Click(object sender, EventArgs e)
        {
        }

        private void labelStars_Click(object sender, EventArgs e)
        {

        }
    }
}
