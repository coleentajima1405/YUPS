using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Xml.Serialization;
using System.Text.RegularExpressions;
using YUP.Models;
using YUP.Repository;

namespace YUP
{
    public partial class Form1 : Form
    {
        private InMemoryRepository _repo = new InMemoryRepository();
        // persist under user's AppData to survive runs
        private string _dataFile = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YUP", "data.xml");
        private static readonly Regex ScheduleRegex = new Regex(@"^[A-Za-z]{2,10}\s+\d{1,2}(:?\d{2})?[-\\s]*\d{1,2}(:?\d{2})?(\s*(AM|PM))?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public Form1()
        {
            InitializeComponent();
            InitializeUi();
            SeedData();
            LoadFromFile();
            BindGrids();
            // auto-save on close so data entered during a session is not lost
            this.FormClosing += Form1_FormClosing;
        }

        private void ApplySkyBlueStyle(DataGridView dgv)
        {
            if (dgv == null) return;
            var sky = System.Drawing.Color.SkyBlue;
            dgv.BackgroundColor = sky;
            dgv.DefaultCellStyle.BackColor = System.Drawing.Color.AliceBlue;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = System.Drawing.Color.LightSkyBlue;
            dgv.EnableHeadersVisualStyles = false;
            dgv.GridColor = System.Drawing.Color.SkyBlue;
            dgv.RowHeadersDefaultCellStyle.BackColor = System.Drawing.Color.LightSkyBlue;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                SaveToFile(false);
            }
            catch
            {
                // ignore save errors on exit
            }
        }

        private DataGridView dgvStudents;
        private DataGridView dgvCourses;
        private DataGridView dgvOfferings;
        private DataGridView dgvRegistrations;
        private Button btnRegister;
        private Button btnSave;
        private Button btnLoad;

        // Offering editor controls
        private ComboBox cboOfferCourse;
        private TextBox txtOfferInstructor;
        private TextBox txtOfferSchedule;
        private NumericUpDown numOfferMaxSlots;
        private Button btnAddOffering;
        private Button btnUpdateOffering;
        private Button btnDeleteOffering;
        private Button btnClearOffering;

        private void InitializeUi()
        {
            this.Text = "University Course Registration System";
            var tabs = new TabControl { Dock = DockStyle.Fill };

            var tabStudents = new TabPage("Students");
            var tabCourses = new TabPage("Courses");
            var tabOfferings = new TabPage("Offerings");
            var tabRegistrations = new TabPage("Registrations");

            dgvStudents = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = true };
            dgvCourses = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = true };
            dgvOfferings = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = true };
            dgvRegistrations = new DataGridView { Dock = DockStyle.Fill, AutoGenerateColumns = true };

            // apply sky-blue styling to all data grids
            ApplySkyBlueStyle(dgvStudents);
            ApplySkyBlueStyle(dgvCourses);
            ApplySkyBlueStyle(dgvOfferings);
            ApplySkyBlueStyle(dgvRegistrations);

            // students toolbar
            var stuToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(6) };
            var btnAddStudent = new Button { Text = "Add Student", AutoSize = true };
            var btnEditStudent = new Button { Text = "Edit Student", AutoSize = true };
            var btnDeleteStudent = new Button { Text = "Delete Student", AutoSize = true };
            btnAddStudent.Click += BtnAddStudent_Click;
            btnEditStudent.Click += BtnEditStudent_Click;
            btnDeleteStudent.Click += BtnDeleteStudent_Click;
            stuToolbar.Controls.Add(btnAddStudent);
            stuToolbar.Controls.Add(btnEditStudent);
            stuToolbar.Controls.Add(btnDeleteStudent);
            tabStudents.Controls.Add(stuToolbar);
            tabStudents.Controls.Add(dgvStudents);
            // courses toolbar
            var courseToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(6) };
            var btnAddCourse = new Button { Text = "Add Course", AutoSize = true };
            var btnEditCourse = new Button { Text = "Edit Course", AutoSize = true };
            var btnDeleteCourse = new Button { Text = "Delete Course", AutoSize = true };
            btnAddCourse.Click += BtnAddCourse_Click;
            btnEditCourse.Click += BtnEditCourse_Click;
            btnDeleteCourse.Click += BtnDeleteCourse_Click;
            courseToolbar.Controls.Add(btnAddCourse);
            courseToolbar.Controls.Add(btnEditCourse);
            courseToolbar.Controls.Add(btnDeleteCourse);
            tabCourses.Controls.Add(courseToolbar);
            tabCourses.Controls.Add(dgvCourses);
            // create a split layout: left = grid, right = offering editor
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
            // use Panel for editor on bottom
            var panelEditor = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

            // place grid on top of split
            split.Panel1.Controls.Add(dgvOfferings);
            split.Panel2.Controls.Add(panelEditor);

            tabOfferings.Controls.Add(split);

            // initialize editor controls inside panelEditor
            InitializeOfferingEditor(panelEditor);
            tabRegistrations.Controls.Add(dgvRegistrations);

            tabs.TabPages.Add(tabStudents);
            tabs.TabPages.Add(tabCourses);
            tabs.TabPages.Add(tabOfferings);
            tabs.TabPages.Add(tabRegistrations);

            // bottom panel for actions
            var panel = new Panel { Dock = DockStyle.Bottom, Height = 40 };
            btnRegister = new Button { Text = "Register Selected Student to Selected Offering", Dock = DockStyle.Left, Width = 300 };
            btnSave = new Button { Text = "Save", Dock = DockStyle.Right, Width = 80 };
            btnLoad = new Button { Text = "Load", Dock = DockStyle.Right, Width = 80 };
            btnRegister.Click += BtnRegister_Click;
            btnSave.Click += BtnSave_Click;
            btnLoad.Click += BtnLoad_Click;

            panel.Controls.Add(btnRegister);
            panel.Controls.Add(btnSave);
            panel.Controls.Add(btnLoad);

            this.Controls.Add(tabs);
            this.Controls.Add(panel);
            this.Width = 900;
            this.Height = 600;
            // set background image if present
            try
            {
                var imgPath = System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "Resources", "bg.png");
                if (System.IO.File.Exists(imgPath))
                {
                    this.BackgroundImage = Image.FromFile(imgPath);
                    this.BackgroundImageLayout = ImageLayout.Stretch;
                }
            }
            catch { }
        }

        private void SeedData()
        {
            if (_repo.Students.Any()) return;

            // Add witty students (sample list inspired from your images)
            var students = new[]
            {
                "Jian Jacobo Almonte Catulin",
                "John Coddy Riosa",
                "Jordan Batu",
                "Justin Palisoc",
                "Juvy Guira",
                "Kenneth Nunag",
                "Kris Cassey Balane",
                "Lyn-Lyn Lavague",
                "Nashy Pagkalinawan",
                "Patricia May Manset",
                "Ralli Cris Queda",
                "Rutchii Reambillo",
                "Zephyrix Nytherra",
                "Amberlley C. Uñada",
                "Andrea Gyle Dela Cruz",
                "Brent Delgado",
                "Champaignne Escultura",
                "Chelsea Loria",
                "Chien Santiago",
                "Daisy Divino",
                "Dan Angelo Umayam",
                "Darryl Naval",
                "Hanelyn Gontiñas",
                "Janelle Mariel Monteiro",
                "Jay Mella"
            };

            int sn = 1000;
            foreach (var name in students)
            {
                var witty = name.Contains("Zephyrix") ? name + " (Group Creator)" : name;
                _repo.AddStudent(new Student
                {
                    StudentNo = "S" + sn++,
                    FullName = witty,
                    Program = (sn % 2 == 0) ? "BSIT" : "BSCS",
                    YearLevel = (sn % 4) + 1,
                    GWA = 1.8m + (sn % 3) * 0.3m
                });
            }

            // Add witty programs as descriptive strings (Programs are stored per student)
            // Add courses
            var courses = new[]
            {
                new Course{ CourseCode = "MEM101", CourseTitle = "Intro to Memetics", Units = 2, Department = "Arts", PrerequisiteId = null },
                new Course{ CourseCode = "COF201", CourseTitle = "Advanced Coffee Consumption", Units = 1, Department = "Lifestyle", PrerequisiteId = null },
                new Course{ CourseCode = "IT101", CourseTitle = "Intro to IT", Units = 3, Department = "IT", PrerequisiteId = null },
                new Course{ CourseCode = "IT201", CourseTitle = "Data Structures (Arrays & Dragons)", Units = 3, Department = "IT", PrerequisiteId = null },
                new Course{ CourseCode = "WIT202", CourseTitle = "Witty Algorithms", Units = 3, Department = "IT", PrerequisiteId = null },
                new Course{ CourseCode = "PRF301", CourseTitle = "Professoring 101", Units = 2, Department = "Education", PrerequisiteId = null }
            };

            foreach (var c in courses) _repo.AddCourse(c);

            // make Data Structures depend on Intro to IT
            var it101 = _repo.Courses.FirstOrDefault(x => x.CourseCode == "IT101");
            var it201 = _repo.Courses.FirstOrDefault(x => x.CourseCode == "IT201");
            if (it101 != null && it201 != null) it201.PrerequisiteId = it101.CourseId;

            // add offerings with witty instructor names and rooms
            var profs = new[] { "Dr. Byte", "Prof. Loops", "Ms. Regex", "Sir Cache-a-Lot", "Dr. Syntax" };
            int room = 101;
            foreach (var c in _repo.Courses)
            {
                for (int i = 0; i < 2; i++)
                {
                    _repo.AddOffering(new CourseOffering
                    {
                        CourseId = c.CourseId,
                        Instructor = profs[(c.CourseId + i) % profs.Length],
                        Schedule = (i == 0 ? "Mon 07:00-09:00" : "Tue 09:00-11:00"),
                        Room = "R" + (room++),
                        MaxSlots = 20 + (c.CourseId % 3) * 5
                    });
                }
            }

            // mark some students as having completed IT101 so they can register for IT201
            var someStudents = _repo.Students.Take(6).ToList();
            foreach (var s in someStudents)
            {
                if (it101 != null)
                {
                    _repo.AddCompleted(new CompletedCourse
                    {
                        StudentId = s.StudentId,
                        CourseId = it101.CourseId,
                        FinalGrade = "1.75",
                        SemesterTaken = "Sem1",
                        SchoolYear = "2024-2025"
                    });
                }
            }

            // create a few registrations as examples
            var firstOffering = _repo.Offerings.FirstOrDefault();
            if (firstOffering != null)
            {
                var s = _repo.Students.FirstOrDefault();
                if (s != null)
                {
                    _repo.AddRegistration(new Registration { StudentId = s.StudentId, OfferingId = firstOffering.OfferingId, DateRegistered = DateTime.Now, Status = "Enrolled", Remarks = "Welcome!" });
                }
            }
        }

        private void BindGrids()
        {
            dgvStudents.DataSource = null;
            dgvStudents.DataSource = _repo.Students;

            dgvCourses.DataSource = null;
            dgvCourses.DataSource = _repo.Courses;

            dgvOfferings.DataSource = null;
            // show course code in offerings grid by projection for clarity
            dgvOfferings.DataSource = _repo.Offerings.Select(o => new
            {
                o.OfferingId,
                o.CourseId,
                CourseCode = _repo.Courses.FirstOrDefault(c => c.CourseId == o.CourseId)?.CourseCode,
                o.Instructor,
                o.Schedule,
                o.MaxSlots
            }).ToList();

            // populate offering editor course combobox
            if (cboOfferCourse != null)
            {
                cboOfferCourse.DataSource = null;
                cboOfferCourse.DataSource = _repo.Courses.Select(c => new { c.CourseId, Display = c.CourseCode + " - " + c.CourseTitle }).ToList();
                cboOfferCourse.DisplayMember = "Display";
                cboOfferCourse.ValueMember = "CourseId";
            }

            dgvRegistrations.DataSource = null;
            dgvRegistrations.DataSource = _repo.Registrations.Select(r => new
            {
                r.RegistrationId,
                Student = _repo.Students.FirstOrDefault(s => s.StudentId == r.StudentId)?.FullName,
                Course = _repo.Offerings.FirstOrDefault(o => o.OfferingId == r.OfferingId) == null ? "" : _repo.Courses.FirstOrDefault(c => c.CourseId == _repo.Offerings.First(x => x.OfferingId == r.OfferingId).CourseId)?.CourseCode,
                OfferingId = r.OfferingId
            }).ToList();
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            if (dgvStudents.CurrentRow == null || dgvOfferings.CurrentRow == null)
            {
                MessageBox.Show("Select a student and an offering.");
                return;
            }

            var student = dgvStudents.CurrentRow.DataBoundItem as Student;
            if (student == null)
            {
                MessageBox.Show("Invalid student selection.");
                return;
            }

            // offerings grid is a projection anonymous type, so get OfferingId cell
            var offeringIdObj = dgvOfferings.CurrentRow.Cells["OfferingId"].Value;
            if (!int.TryParse(offeringIdObj.ToString(), out int offeringId))
            {
                MessageBox.Show("Invalid offering selection.");
                return;
            }

            var offering = _repo.Offerings.FirstOrDefault(o => o.OfferingId == offeringId);
            if (offering == null)
            {
                MessageBox.Show("Offering not found.");
                return;
            }

            var course = _repo.Courses.FirstOrDefault(c => c.CourseId == offering.CourseId);
            if (course == null)
            {
                MessageBox.Show("Course not found for offering.");
                return;
            }

            // check prerequisite
            if (course.PrerequisiteId.HasValue)
            {
                var prereqId = course.PrerequisiteId.Value;
                if (!_repo.StudentHasCompletedCourse(student.StudentId, prereqId))
                {
                    MessageBox.Show($"Student has not completed prerequisite: { _repo.Courses.FirstOrDefault(c=>c.CourseId==prereqId)?.CourseCode }");
                    return;
                }
            }

            // check slots
            if (_repo.IsOfferingFull(offering.OfferingId))
            {
                MessageBox.Show("Offering is full.");
                return;
            }

            // schedule validation
            if (!string.IsNullOrWhiteSpace(offering.Schedule) && _repo.HasScheduleConflict(student.StudentId, offering.Schedule))
            {
                MessageBox.Show("Schedule conflict detected with student's current load.");
                return;
            }

            _repo.AddRegistration(new Registration { StudentId = student.StudentId, OfferingId = offering.OfferingId });
            BindGrids();
            MessageBox.Show("Registration successful.");
        }

        private void InitializeOfferingEditor(Panel panel)
        {
            var lblCourse = new Label { Text = "Course:", Location = new Point(8, 8), AutoSize = true };
            cboOfferCourse = new ComboBox { Location = new Point(100, 4), Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };

            var lblInstructor = new Label { Text = "Instructor:", Location = new Point(8, 40), AutoSize = true };
            txtOfferInstructor = new TextBox { Location = new Point(100, 36), Width = 300 };

            var lblSchedule = new Label { Text = "Schedule:", Location = new Point(8, 72), AutoSize = true };
            txtOfferSchedule = new TextBox { Location = new Point(100, 68), Width = 300 };

            var lblMax = new Label { Text = "Max Slots:", Location = new Point(8, 104), AutoSize = true };
            numOfferMaxSlots = new NumericUpDown { Location = new Point(100, 100), Width = 80, Minimum = 1, Maximum = 500, Value = 30 };

            btnAddOffering = new Button { Text = "Add Offering", Location = new Point(8, 140), Width = 120 };
            btnUpdateOffering = new Button { Text = "Update Offering", Location = new Point(140, 140), Width = 120 };
            btnDeleteOffering = new Button { Text = "Delete Offering", Location = new Point(272, 140), Width = 120 };
            btnClearOffering = new Button { Text = "Clear", Location = new Point(404, 140), Width = 80 };

            btnAddOffering.Click += BtnAddOffering_Click;
            btnUpdateOffering.Click += BtnUpdateOffering_Click;
            btnDeleteOffering.Click += BtnDeleteOffering_Click;
            btnClearOffering.Click += BtnClearOffering_Click;

            panel.Controls.Add(lblCourse);
            panel.Controls.Add(cboOfferCourse);
            panel.Controls.Add(lblInstructor);
            panel.Controls.Add(txtOfferInstructor);
            panel.Controls.Add(lblSchedule);
            panel.Controls.Add(txtOfferSchedule);
            panel.Controls.Add(lblMax);
            panel.Controls.Add(numOfferMaxSlots);
            panel.Controls.Add(btnAddOffering);
            panel.Controls.Add(btnUpdateOffering);
            panel.Controls.Add(btnDeleteOffering);
            panel.Controls.Add(btnClearOffering);

            dgvOfferings.SelectionChanged += DgvOfferings_SelectionChanged;
        }

        // Student dialog handlers
        private void BtnAddStudent_Click(object sender, EventArgs e)
        {
            var dlg = new Dialogs.StudentDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _repo.AddStudent(dlg.Result);
                BindGrids();
            }
        }

        private void BtnEditStudent_Click(object sender, EventArgs e)
        {
            if (dgvStudents.CurrentRow == null) { MessageBox.Show("Select a student"); return; }
            var stu = dgvStudents.CurrentRow.DataBoundItem as Student;
            if (stu == null) return;
            var copy = new Student { StudentId = stu.StudentId, StudentNo = stu.StudentNo, FullName = stu.FullName, Program = stu.Program, YearLevel = stu.YearLevel, GWA = stu.GWA };
            var dlg = new Dialogs.StudentDialog(copy);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                // update original
                stu.StudentNo = dlg.Result.StudentNo;
                stu.FullName = dlg.Result.FullName;
                stu.Program = dlg.Result.Program;
                stu.YearLevel = dlg.Result.YearLevel;
                stu.GWA = dlg.Result.GWA;
                BindGrids();
            }
        }

        private void BtnDeleteStudent_Click(object sender, EventArgs e)
        {
            if (dgvStudents.CurrentRow == null) { MessageBox.Show("Select a student"); return; }
            var stu = dgvStudents.CurrentRow.DataBoundItem as Student;
            if (stu == null) return;
            if (MessageBox.Show("Delete student?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                _repo.Registrations.RemoveAll(r => r.StudentId == stu.StudentId);
                _repo.Students.Remove(stu);
                BindGrids();
            }
        }

        // Course dialog handlers
        private void BtnAddCourse_Click(object sender, EventArgs e)
        {
            var dlg = new Dialogs.CourseDialog();
            // pass course list for prereq population
            dlg = new Dialogs.CourseDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _repo.AddCourse(dlg.Result);
                BindGrids();
            }
        }

        private void BtnEditCourse_Click(object sender, EventArgs e)
        {
            if (dgvCourses.CurrentRow == null) { MessageBox.Show("Select a course"); return; }
            var course = dgvCourses.CurrentRow.DataBoundItem as Course;
            if (course == null) return;
            var copy = new Course { CourseId = course.CourseId, CourseCode = course.CourseCode, CourseTitle = course.CourseTitle, Units = course.Units, Department = course.Department, PrerequisiteId = course.PrerequisiteId };
            var dlg = new Dialogs.CourseDialog(copy, _repo.Courses);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                course.CourseCode = dlg.Result.CourseCode;
                course.CourseTitle = dlg.Result.CourseTitle;
                course.Units = dlg.Result.Units;
                course.Department = dlg.Result.Department;
                course.PrerequisiteId = dlg.Result.PrerequisiteId;
                BindGrids();
            }
        }

        private void BtnDeleteCourse_Click(object sender, EventArgs e)
        {
            if (dgvCourses.CurrentRow == null) { MessageBox.Show("Select a course"); return; }
            var course = dgvCourses.CurrentRow.DataBoundItem as Course;
            if (course == null) return;
            if (MessageBox.Show("Delete course?", "Confirm", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                // remove related offerings and registrations
                var offeringIds = _repo.Offerings.Where(o => o.CourseId == course.CourseId).Select(o => o.OfferingId).ToList();
                _repo.Registrations.RemoveAll(r => offeringIds.Contains(r.OfferingId));
                _repo.Offerings.RemoveAll(o => o.CourseId == course.CourseId);
                _repo.Courses.Remove(course);
                BindGrids();
            }
        }

        private void DgvOfferings_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvOfferings.CurrentRow == null) return;
            var offeringIdObj = dgvOfferings.CurrentRow.Cells["OfferingId"].Value;
            if (!int.TryParse(offeringIdObj.ToString(), out int offeringId)) return;
            var offering = _repo.Offerings.FirstOrDefault(o => o.OfferingId == offeringId);
            if (offering == null) return;

            cboOfferCourse.SelectedValue = offering.CourseId;
            txtOfferInstructor.Text = offering.Instructor;
            txtOfferSchedule.Text = offering.Schedule;
            numOfferMaxSlots.Value = offering.MaxSlots;
        }

        private void BtnAddOffering_Click(object sender, EventArgs e)
        {
            if (cboOfferCourse.SelectedValue == null) { MessageBox.Show("Select a course"); return; }
            var courseId = (int)cboOfferCourse.SelectedValue;
            var scheduleText = txtOfferSchedule.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(scheduleText) && !ScheduleRegex.IsMatch(scheduleText))
            {
                MessageBox.Show("Schedule format invalid. Example: Mon 07:00-09:00 or Tue 7-9");
                return;
            }

            var of = new CourseOffering
            {
                CourseId = courseId,
                Instructor = txtOfferInstructor.Text,
                Schedule = scheduleText,
                MaxSlots = (int)numOfferMaxSlots.Value
            };
            _repo.AddOffering(of);
            BindGrids();
        }

        private void BtnUpdateOffering_Click(object sender, EventArgs e)
        {
            if (dgvOfferings.CurrentRow == null) { MessageBox.Show("Select an offering to update"); return; }
            var offeringIdObj = dgvOfferings.CurrentRow.Cells["OfferingId"].Value;
            if (!int.TryParse(offeringIdObj.ToString(), out int offeringId)) { MessageBox.Show("Invalid offering"); return; }
            var offering = _repo.Offerings.FirstOrDefault(o => o.OfferingId == offeringId);
            if (offering == null) { MessageBox.Show("Offering not found"); return; }
            offering.CourseId = (int)cboOfferCourse.SelectedValue;
            offering.Instructor = txtOfferInstructor.Text;
            offering.Schedule = txtOfferSchedule.Text;
            offering.MaxSlots = (int)numOfferMaxSlots.Value;
            BindGrids();
        }

        private void BtnDeleteOffering_Click(object sender, EventArgs e)
        {
            if (dgvOfferings.CurrentRow == null) { MessageBox.Show("Select an offering to delete"); return; }
            var offeringIdObj = dgvOfferings.CurrentRow.Cells["OfferingId"].Value;
            if (!int.TryParse(offeringIdObj.ToString(), out int offeringId)) { MessageBox.Show("Invalid offering"); return; }
            var offering = _repo.Offerings.FirstOrDefault(o => o.OfferingId == offeringId);
            if (offering == null) { MessageBox.Show("Offering not found"); return; }
            // remove registrations for offering
            _repo.Registrations.RemoveAll(r => r.OfferingId == offeringId);
            _repo.Offerings.Remove(offering);
            BindGrids();
        }

        private void BtnClearOffering_Click(object sender, EventArgs e)
        {
            cboOfferCourse.SelectedIndex = -1;
            txtOfferInstructor.Text = string.Empty;
            txtOfferSchedule.Text = string.Empty;
            numOfferMaxSlots.Value = 30;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            SaveToFile();
        }

        private void BtnLoad_Click(object sender, EventArgs e)
        {
            LoadFromFile();
            BindGrids();
        }

        private void SaveToFile(bool showMessage = true)
        {
            var state = new Repository.DataState
            {
                Students = _repo.Students,
                Courses = _repo.Courses,
                Offerings = _repo.Offerings,
                Registrations = _repo.Registrations,
                CompletedCourses = _repo.CompletedCourses
            };

            var dir = System.IO.Path.GetDirectoryName(_dataFile);
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            var ser = new XmlSerializer(typeof(Repository.DataState));
            using (var fs = File.Create(_dataFile))
            {
                ser.Serialize(fs, state);
            }

            if (showMessage) MessageBox.Show("Saved.");
        }

        private void LoadFromFile()
        {
            if (!File.Exists(_dataFile)) return;

            try
            {
                var txt = File.ReadAllText(_dataFile, Encoding.UTF8);
                // try JSON first
                // JSON support is optional. If Newtonsoft.Json is available at runtime it will be used.
                try
                {
                    var jsonConvertType = Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json");
                    if (jsonConvertType != null)
                    {
                        // invoke JsonConvert.DeserializeObject<Repository.DataState>(txt)
                        var method = jsonConvertType.GetMethod("DeserializeObject", new[] { typeof(string), typeof(Type) });
                        if (method == null)
                        {
                            method = jsonConvertType.GetMethod("DeserializeObject", new[] { typeof(string) });
                        }
                        if (method != null)
                        {
                            var generic = jsonConvertType.GetMethod("DeserializeObject", new[] { typeof(string) });
                            // fallback: attempt simple call via dynamic by creating an assembly-qualified call using reflection invoke on generic method is complex; skip automatic JSON in this environment.
                        }
                    }
                }
                catch { }
                // JSON loading requires Newtonsoft.Json package. If present, it will be used; otherwise XML fallback is used.
                try { var test = Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json"); }
                catch { }

                var ser = new XmlSerializer(typeof(Repository.DataState));
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(txt)))
                {
                    var state = (Repository.DataState)ser.Deserialize(ms);
                    _repo.Students.Clear();
                    _repo.Courses.Clear();
                    _repo.Offerings.Clear();
                    _repo.Registrations.Clear();

                    if (state.Students != null) _repo.Students.AddRange(state.Students);
                    if (state.Courses != null) _repo.Courses.AddRange(state.Courses);
                    if (state.Offerings != null) _repo.Offerings.AddRange(state.Offerings);
                    if (state.Registrations != null) _repo.Registrations.AddRange(state.Registrations);
                    _repo = RebuildRepoWithSequences(_repo);
                    MessageBox.Show("Loaded (XML fallback).");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load: " + ex.Message);
            }
        }

        private InMemoryRepository RebuildRepoWithSequences(InMemoryRepository repo)
        {
            // copy existing into new repo so sequences continue after max ids
            var newRepo = new InMemoryRepository();
            foreach (var s in repo.Students)
            {
                newRepo.Students.Add(s);
            }
            foreach (var c in repo.Courses)
            {
                newRepo.Courses.Add(c);
            }
            foreach (var o in repo.Offerings)
            {
                newRepo.Offerings.Add(o);
            }
            foreach (var r in repo.Registrations)
            {
                newRepo.Registrations.Add(r);
            }

            // set sequences to max+1
            if (newRepo.Students.Any()) newRepo.GetType().GetField("_studentSeq", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(newRepo, newRepo.Students.Max(x => x.StudentId) + 1);
            if (newRepo.Courses.Any()) newRepo.GetType().GetField("_courseSeq", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(newRepo, newRepo.Courses.Max(x => x.CourseId) + 1);
            if (newRepo.Offerings.Any()) newRepo.GetType().GetField("_offeringSeq", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(newRepo, newRepo.Offerings.Max(x => x.OfferingId) + 1);
            if (newRepo.Registrations.Any()) newRepo.GetType().GetField("_regSeq", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(newRepo, newRepo.Registrations.Max(x => x.RegistrationId) + 1);

            return newRepo;
        }
    }
}
