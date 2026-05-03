using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using YUP.Repository;

namespace YUP
{
    public class MainDashboard : Form
    {
        public MainDashboard()
        {
            Initialize();
        }

        private void Initialize()
        {
            this.Text = "University Course Registration - Dashboard";
            this.Size = new Size(600, 400);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.WhiteSmoke;
            // try to load background image from Resources/bg.png and stretch
            try
            {
                var imgPath = Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "Resources", "bg.png");
                if (File.Exists(imgPath))
                {
                    this.BackgroundImage = Image.FromFile(imgPath);
                    this.BackgroundImageLayout = ImageLayout.Stretch;
                }
            }
            catch { }

            // Use a TableLayoutPanel to center the buttons vertically and horizontally
            var table = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 1, RowCount = 3 };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            var btnStudents = new Button { Text = "Student Academic Profile", Width = 300, Height = 40 };
            var btnCourses = new Button { Text = "Course Catalog / Offerings", Width = 300, Height = 40 };
            var btnRegistrations = new Button { Text = "Registration", Width = 300, Height = 40 };

            btnStudents.Click += (s, e) => OpenStudents();
            btnCourses.Click += (s, e) => OpenCourses();
            btnRegistrations.Click += (s, e) => OpenRegistrations();

            var buttonsPanel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
            buttonsPanel.Controls.Add(btnStudents);
            buttonsPanel.Controls.Add(btnCourses);
            buttonsPanel.Controls.Add(btnRegistrations);
            buttonsPanel.Anchor = AnchorStyles.None;

            table.Controls.Add(buttonsPanel, 0, 1);
            this.Controls.Add(table);
        }

        private void OpenStudents()
        {
            var f = new Form1(); // Form1 already contains Students tab
            f.Show();
        }

        private void OpenCourses()
        {
            var f = new Form1();
            f.Show();
            f.Select();
        }

        private void OpenRegistrations()
        {
            var f = new Form1();
            f.Show();
            f.Select();
        }
    }
}
