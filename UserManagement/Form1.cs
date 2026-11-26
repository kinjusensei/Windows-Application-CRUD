using Microsoft.Data.Sqlite;
using System.Data;
using System.Security.Cryptography;

namespace UserManagement
{
    public partial class Form1 : Form
    {
        private const string ConnString = "Data Source=accounts.db";
        private int selectedId = 0;

        private TextBox txtSearch = new(), txtUsername = new(), txtEmail = new(), txtPassword = new();
        private ComboBox cboRole = new();
        private CheckBox chkActive = new();
        private Button btnAdd = new(), btnUpdate = new(), btnDelete = new(), btnClear = new();
        private DataGridView dgvAccounts = new();

        private static readonly Color Blue = Color.FromArgb(37, 99, 235);

        public Form1()
        {
            InitializeComponent();
            BuildUi();
            InitDatabase();
            LoadData();
        }

        // ---------- Build the screen in code ----------
        private void BuildUi()
        {
            Text = "User Management";
            ClientSize = new Size(900, 560);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 10F);
            BackColor = Color.FromArgb(245, 246, 250);

            // Header
            var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Blue };
            header.Controls.Add(new Label
            {
                Text = "User Management",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(15, 14)
            });
            Controls.Add(header);

            // Input group
            var grp = new GroupBox { Text = "Account details", Location = new Point(15, 75), Size = new Size(300, 440) };
            Controls.Add(grp);

            AddField(grp, "Username", txtUsername, 30);
            AddField(grp, "Email", txtEmail, 95);
            AddField(grp, "Password", txtPassword, 160);
            txtPassword.UseSystemPasswordChar = true;

            grp.Controls.Add(new Label { Text = "Role", AutoSize = true, Location = new Point(15, 225) });
            cboRole.DropDownStyle = ComboBoxStyle.DropDownList;
            cboRole.Items.AddRange(new object[] { "Admin", "User" });
            cboRole.SelectedIndex = 1;
            cboRole.Location = new Point(15, 250);
            cboRole.Width = 270;
            grp.Controls.Add(cboRole);

            chkActive.Text = "Active";
            chkActive.Checked = true;
            chkActive.AutoSize = true;
            chkActive.Location = new Point(15, 295);
            grp.Controls.Add(chkActive);

            AddButton(grp, btnAdd, "Add", Color.FromArgb(37, 99, 235), 15, 340);
            AddButton(grp, btnUpdate, "Update", Color.FromArgb(22, 163, 74), 155, 340);
            AddButton(grp, btnDelete, "Delete", Color.FromArgb(220, 38, 38), 15, 385);
            AddButton(grp, btnClear, "Clear", Color.FromArgb(107, 114, 128), 155, 385);

            btnAdd.Click += btnAdd_Click;
            btnUpdate.Click += btnUpdate_Click;
            btnDelete.Click += btnDelete_Click;
            btnClear.Click += btnClear_Click;

            // Search
            Controls.Add(new Label { Text = "Search", AutoSize = true, Location = new Point(330, 83) });
            txtSearch.Location = new Point(395, 80);
            txtSearch.Width = 475;
            txtSearch.TextChanged += txtSearch_TextChanged;
            Controls.Add(txtSearch);

            // Grid
            dgvAccounts.Location = new Point(330, 120);
            dgvAccounts.Size = new Size(540, 395);
            dgvAccounts.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvAccounts.ReadOnly = true;
            dgvAccounts.AllowUserToAddRows = false;
            dgvAccounts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvAccounts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvAccounts.RowHeadersVisible = false;
            dgvAccounts.BackgroundColor = Color.White;
            dgvAccounts.BorderStyle = BorderStyle.None;
            dgvAccounts.EnableHeadersVisualStyles = false;
            dgvAccounts.ColumnHeadersDefaultCellStyle.BackColor = Blue;
            dgvAccounts.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvAccounts.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 244, 255);
            dgvAccounts.CellClick += dgvAccounts_CellClick;
            Controls.Add(dgvAccounts);
        }

        private void AddField(GroupBox parent, string label, TextBox box, int y)
        {
            parent.Controls.Add(new Label { Text = label, AutoSize = true, Location = new Point(15, y) });
            box.Location = new Point(15, y + 25);
            box.Width = 270;
            parent.Controls.Add(box);
        }

        private void AddButton(GroupBox parent, Button btn, string text, Color color, int x, int y)
        {
            btn.Text = text;
            btn.Size = new Size(130, 36);
            btn.Location = new Point(x, y);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = color;
            btn.ForeColor = Color.White;
            btn.Cursor = Cursors.Hand;
            parent.Controls.Add(btn);
        }

        // ---------- Database ----------
        private void InitDatabase()
        {
            using var conn = new SqliteConnection(ConnString);
            conn.Open();
            var cmd = conn.CreateCommand();
            cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Accounts (
                                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                    Username TEXT NOT NULL UNIQUE,
                                    Email TEXT,
                                    PasswordHash TEXT NOT NULL,
                                    Role TEXT NOT NULL,
                                    IsActive INTEGER NOT NULL DEFAULT 1,
                                    CreatedAt TEXT NOT NULL)";
            cmd.ExecuteNonQuery();
        }

        // ---------- READ ----------
        private void LoadData(string search = "")
        {
            using var conn = new SqliteConnection(ConnString);
            conn.Open();
            var cmd = new SqliteCommand(
                @"SELECT Id, Username, Email, Role, IsActive, CreatedAt
                  FROM Accounts
                  WHERE Username LIKE @s OR Email LIKE @s
                  ORDER BY Username", conn);
            cmd.Parameters.AddWithValue("@s", "%" + search + "%");

            var table = new DataTable();
            using var reader = cmd.ExecuteReader();
            table.Load(reader);
            dgvAccounts.DataSource = table;
        }

        private void txtSearch_TextChanged(object? sender, EventArgs e)
        {
            LoadData(txtSearch.Text.Trim());
        }

        // ---------- CREATE ----------
        private void btnAdd_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                MessageBox.Show("Username and password are required.");
                return;
            }

            try
            {
                using var conn = new SqliteConnection(ConnString);
                conn.Open();
                var cmd = new SqliteCommand(
                    @"INSERT INTO Accounts (Username, Email, PasswordHash, Role, IsActive, CreatedAt)
                      VALUES (@user, @email, @hash, @role, @active, @created)", conn);
                cmd.Parameters.AddWithValue("@user", txtUsername.Text.Trim());
                cmd.Parameters.AddWithValue("@email", txtEmail.Text.Trim());
                cmd.Parameters.AddWithValue("@hash", HashPassword(txtPassword.Text));
                cmd.Parameters.AddWithValue("@role", cboRole.Text);
                cmd.Parameters.AddWithValue("@active", chkActive.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue("@created", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                cmd.ExecuteNonQuery();
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                MessageBox.Show("That username already exists.");
                return;
            }

            LoadData(txtSearch.Text.Trim());
            ClearFields();
        }

        // ---------- UPDATE ----------
        private void btnUpdate_Click(object? sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Select an account from the list first.");
                return;
            }
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                MessageBox.Show("Username is required.");
                return;
            }

            bool changePassword = !string.IsNullOrWhiteSpace(txtPassword.Text);
            string sql = changePassword
                ? "UPDATE Accounts SET Username=@user, Email=@email, Role=@role, IsActive=@active, PasswordHash=@hash WHERE Id=@id"
                : "UPDATE Accounts SET Username=@user, Email=@email, Role=@role, IsActive=@active WHERE Id=@id";

            try
            {
                using var conn = new SqliteConnection(ConnString);
                conn.Open();
                var cmd = new SqliteCommand(sql, conn);
                cmd.Parameters.AddWithValue("@user", txtUsername.Text.Trim());
                cmd.Parameters.AddWithValue("@email", txtEmail.Text.Trim());
                cmd.Parameters.AddWithValue("@role", cboRole.Text);
                cmd.Parameters.AddWithValue("@active", chkActive.Checked ? 1 : 0);
                cmd.Parameters.AddWithValue("@id", selectedId);
                if (changePassword)
                    cmd.Parameters.AddWithValue("@hash", HashPassword(txtPassword.Text));
                cmd.ExecuteNonQuery();
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                MessageBox.Show("That username already exists.");
                return;
            }

            LoadData(txtSearch.Text.Trim());
            ClearFields();
        }

        // ---------- DELETE ----------
        private void btnDelete_Click(object? sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show("Select an account from the list first.");
                return;
            }

            var result = MessageBox.Show("Delete this account?", "Confirm",
                                         MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes) return;

            using var conn = new SqliteConnection(ConnString);
            conn.Open();
            var cmd = new SqliteCommand("DELETE FROM Accounts WHERE Id=@id", conn);
            cmd.Parameters.AddWithValue("@id", selectedId);
            cmd.ExecuteNonQuery();

            LoadData(txtSearch.Text.Trim());
            ClearFields();
        }

        // ---------- Select a row ----------
        private void dgvAccounts_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dgvAccounts.Rows[e.RowIndex];
            selectedId = Convert.ToInt32(row.Cells["Id"].Value);
            txtUsername.Text = row.Cells["Username"].Value?.ToString();
            txtEmail.Text = row.Cells["Email"].Value?.ToString();
            cboRole.Text = row.Cells["Role"].Value?.ToString();
            chkActive.Checked = Convert.ToInt32(row.Cells["IsActive"].Value) == 1;
            txtPassword.Clear();
        }

        // ---------- Clear ----------
        private void btnClear_Click(object? sender, EventArgs e) => ClearFields();

        private void ClearFields()
        {
            selectedId = 0;
            txtUsername.Clear();
            txtEmail.Clear();
            txtPassword.Clear();
            cboRole.SelectedIndex = 1;
            chkActive.Checked = true;
            txtUsername.Focus();
        }

        // ---------- Password hashing ----------
        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password, salt, 100000, HashAlgorithmName.SHA256, 32);
            return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
        }
    }
}