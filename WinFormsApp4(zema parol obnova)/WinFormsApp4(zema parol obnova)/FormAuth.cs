using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Linq;

namespace WinFormsApp4_zema_parol_obnova_
{
    public class FormAuth : Form
    {
        private Panel panelLogin, panelRegister;
        private TextBox loginBox, passBox;
        private CheckBox rememberCheck;
        private Button loginBtn, switchToRegisterBtn;

        private TextBox regLoginBox, regPassBox, regRepeatBox;
        private Label passStrengthLabel, tipLower, tipUpper, tipDigit, tipSpecial;
        private CheckBox savePassCheck;
        private Button registerBtn, genPassBtn, switchToLoginBtn;

        private Button showPassBtn1, showPassBtn2;
        private string dataFile = "user_data.json";

        private bool shouldAskForAutofill = false; // 👈 чтобы спрашивало только при входе

        public FormAuth()
        {
            InitForm();
            CreateLoginPanel();
            CreateRegisterPanel();
        }

        private void InitForm()
        {
            this.Text = "Авторизация";
            this.Size = new Size(460, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(18, 18, 18); // ровный тёмный фон
            this.DoubleBuffered = true;

            var closeBtn = new Button
            {
                Text = "×",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(25, 25, 25),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(40, 40),
                Location = new Point(this.Width - 70, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            closeBtn.FlatAppearance.BorderSize = 0;
            closeBtn.Click += (s, e) => this.Close();
            closeBtn.MouseEnter += (s, e) => closeBtn.BackColor = Color.Red;
            closeBtn.MouseLeave += (s, e) => closeBtn.BackColor = Color.FromArgb(25, 25, 25);
            this.Controls.Add(closeBtn);
        }

        private void CreateLoginPanel()
        {
            panelLogin = new Panel { Size = this.ClientSize, BackColor = Color.Transparent };

            var title = NewLabel("Вход", 0, 50, 450, 60, 18, FontStyle.Bold);
            title.TextAlign = ContentAlignment.MiddleCenter;
            panelLogin.Controls.Add(title);

            loginBox = NewTextBox("Логин", 110, 140);
            passBox = NewTextBox("Пароль", 110, 190);
            passBox.PasswordChar = '*';
            panelLogin.Controls.AddRange(new Control[] { loginBox, passBox });

            var showPass = NewShowPassButton(360, 195, passBox);
            panelLogin.Controls.Add(showPass);

            loginBox.GotFocus += TryOfferAutofill;
            passBox.GotFocus += TryOfferAutofill;

            rememberCheck = new CheckBox
            {
                Text = "Запомнить меня",
                ForeColor = Color.White,
                Location = new Point(110, 230),
                AutoSize = true
            };
            panelLogin.Controls.Add(rememberCheck);

            loginBtn = NewButton("Войти", 110, 270, (s, e) => LoginAction());
            panelLogin.Controls.Add(loginBtn);

            switchToRegisterBtn = NewLinkButton("Нет аккаунта? Зарегистрируйтесь", 110, 320, (s, e) => SwitchToRegister());
            panelLogin.Controls.Add(switchToRegisterBtn);

            this.Controls.Add(panelLogin);
        }

        private void CreateRegisterPanel()
        {
            panelRegister = new Panel { Size = this.ClientSize, BackColor = Color.Transparent, Visible = false };

            var title = NewLabel("Регистрация", 0, 40, 400, 40, 18, FontStyle.Bold);
            title.TextAlign = ContentAlignment.MiddleCenter;
            panelRegister.Controls.Add(title);

            regLoginBox = NewTextBox("Логин", 110, 110);
            regPassBox = NewTextBox("Пароль", 110, 160);
            regRepeatBox = NewTextBox("Повтор пароля", 110, 210);
            regPassBox.PasswordChar = '*';
            regRepeatBox.PasswordChar = '*';
            regPassBox.TextChanged += (s, e) => CheckPasswordStrength(regPassBox.Text);

            showPassBtn1 = NewShowPassButton(360, 165, regPassBox);
            showPassBtn2 = NewShowPassButton(360, 215, regRepeatBox);

            panelRegister.Controls.AddRange(new Control[] { regLoginBox, regPassBox, regRepeatBox, showPassBtn1, showPassBtn2 });

            genPassBtn = NewButton("Сгенерировать пароль", 110, 260, (s, e) =>
            {
                string pass = GeneratePassword();
                regPassBox.Text = pass;
                regRepeatBox.Text = pass;
            });
            panelRegister.Controls.Add(genPassBtn);

            passStrengthLabel = NewLabel("Сложность: -", 110, 300, 200, 25, 10, FontStyle.Bold);
            tipLower = NewLabel("❌ Строчная буква", 110, 325, 200, 20);
            tipUpper = NewLabel("❌ Заглавная буква", 110, 345, 200, 20);
            tipDigit = NewLabel("❌ Цифра", 110, 365, 200, 20);
            tipSpecial = NewLabel("❌ Спецсимвол", 110, 385, 200, 20);
            panelRegister.Controls.AddRange(new Control[] { passStrengthLabel, tipLower, tipUpper, tipDigit, tipSpecial });

            savePassCheck = new CheckBox
            {
                Text = "Запомнить пароль?",
                ForeColor = Color.White,
                Location = new Point(110, 410),
                AutoSize = true
            };
            panelRegister.Controls.Add(savePassCheck);

            registerBtn = NewButton("Зарегистрироваться", 110, 430, (s, e) => RegisterAction());
            panelRegister.Controls.Add(registerBtn);

            switchToLoginBtn = NewLinkButton("Уже есть аккаунт? Войти", 110, 480, (s, e) => SwitchToLogin());
            panelRegister.Controls.Add(switchToLoginBtn);

            this.Controls.Add(panelRegister);
        }

        private void SwitchToRegister()
        {
            panelLogin.Visible = false;
            panelRegister.Visible = true;
        }

        private void SwitchToLogin()
        {
            panelRegister.Visible = false;
            panelLogin.Visible = true;
            shouldAskForAutofill = true;
        }

        private void TryOfferAutofill(object sender, EventArgs e)
        {
            if (!shouldAskForAutofill || !File.Exists(dataFile)) return;

            var user = JsonSerializer.Deserialize<UserData>(File.ReadAllText(dataFile));
            if (user?.Remember == true)
            {
                shouldAskForAutofill = false; // спросим один раз
                var result = ShowCustomDialog("Подставить сохранённые данные для входа?");
                if (result == DialogResult.Yes)
                {
                    loginBox.Text = user.Login;
                    passBox.Text = user.Password;
                    rememberCheck.Checked = true;
                }
            }
        }

        private void RegisterAction()
        {
            string login = regLoginBox.Text;
            string pass = regPassBox.Text;
            string repeat = regRepeatBox.Text;

            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(pass))
            {
                ShowToast("⚠️ Заполните все поля!");
                return;
            }
            if (pass != repeat)
            {
                ShowToast("❌ Пароли не совпадают!");
                return;
            }

            var user = new UserData { Login = login, Password = pass, Remember = savePassCheck.Checked };
            File.WriteAllText(dataFile, JsonSerializer.Serialize(user));
            ShowToast("✅ Регистрация успешна!");
            SwitchToLogin();
        }

        private void LoginAction()
        {
            if (!File.Exists(dataFile))
            {
                ShowToast("⚠️ Нет сохранённого пользователя!");
                return;
            }

            var user = JsonSerializer.Deserialize<UserData>(File.ReadAllText(dataFile));
            if (loginBox.Text == user.Login && passBox.Text == user.Password)
            {
                user.Remember = rememberCheck.Checked;
                File.WriteAllText(dataFile, JsonSerializer.Serialize(user));
                ShowToast("✅ Вход выполнен!");
            }
            else
            {
                ShowToast("❌ Неверный логин или пароль!");
            }
        }

        private string GeneratePassword(int len = 12)
        {
            const string lowers = "abcdefghijklmnopqrstuvwxyz";
            const string uppers = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string digits = "0123456789";
            const string specials = "!@#$%^&*()_+-=[]{};:,.<>?";

            var rnd = new Random();
            var allChars = lowers + uppers + digits + specials;
            var sb = new StringBuilder();

            // гарантируем все типы
            sb.Append(lowers[rnd.Next(lowers.Length)]);
            sb.Append(uppers[rnd.Next(uppers.Length)]);
            sb.Append(digits[rnd.Next(digits.Length)]);
            sb.Append(specials[rnd.Next(specials.Length)]);

            for (int i = 4; i < len; i++)
                sb.Append(allChars[rnd.Next(allChars.Length)]);

            return new string(sb.ToString().OrderBy(c => rnd.Next()).ToArray());
        }

        private void CheckPasswordStrength(string password)
        {
            bool hasLower = Regex.IsMatch(password, "[a-z]");
            bool hasUpper = Regex.IsMatch(password, "[A-Z]");
            bool hasDigit = Regex.IsMatch(password, "[0-9]");
            bool hasSpecial = Regex.IsMatch(password, "[^a-zA-Z0-9]");

            UpdateTip(tipLower, hasLower);
            UpdateTip(tipUpper, hasUpper);
            UpdateTip(tipDigit, hasDigit);
            UpdateTip(tipSpecial, hasSpecial);

            int score = new[] { hasLower, hasUpper, hasDigit, hasSpecial }.Count(x => x);
            string level; Color color;

            if (password.Length < 6 || score < 2) { level = "Слабый"; color = Color.Red; }
            else if (password.Length < 10) { level = "Средний"; color = Color.Orange; }
            else { level = "Сильный"; color = Color.Lime; }

            passStrengthLabel.Text = $"Сложность: {level}";
            passStrengthLabel.ForeColor = color;
        }

        private void UpdateTip(Label lbl, bool ok)
        {
            lbl.ForeColor = ok ? Color.Lime : Color.Red;
            lbl.Text = (ok ? "✅ " : "❌ ") + lbl.Text.Substring(2);
        }

        private Button NewButton(string text, int x, int y, EventHandler click)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(35, 35, 35),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(240, 35),
                Location = new Point(x, y)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.MouseEnter += (s, e) => btn.BackColor = Color.FromArgb(50, 50, 50);
            btn.MouseLeave += (s, e) => btn.BackColor = Color.FromArgb(35, 35, 35);
            btn.Click += click;
            return btn;
        }

        private TextBox NewTextBox(string placeholder, int x, int y)
        {
            var tb = new TextBox
            {
                Location = new Point(x, y),
                Size = new Size(240, 30),
                Font = new Font("Consolas", 12),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(25, 25, 25),
                BorderStyle = BorderStyle.FixedSingle,
                Tag = placeholder,
                Text = placeholder
            };
            tb.GotFocus += (s, e) => { if (tb.Text == placeholder) tb.Text = ""; };
            tb.LostFocus += (s, e) => { if (string.IsNullOrWhiteSpace(tb.Text)) tb.Text = placeholder; };
            return tb;
        }

        private Button NewShowPassButton(int x, int y, TextBox target)
        {
            var btn = new Button
            {
                Text = "👁",
                ForeColor = Color.LightGray,
                BackColor = Color.FromArgb(25, 25, 25),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(30, 30),
                Location = new Point(x, y)
            };
            btn.FlatAppearance.BorderSize = 0;
            bool visible = false;
            btn.Click += (s, e) => { visible = !visible; target.PasswordChar = visible ? '\0' : '*'; };
            return btn;
        }

        private Label NewLabel(string text, int x, int y, int w = 100, int h = 20, int size = 10, FontStyle style = FontStyle.Regular)
            => new Label { Text = text, Location = new Point(x, y), Size = new Size(w, h), ForeColor = Color.White, Font = new Font("Segoe UI", size, style) };

        private Button NewLinkButton(string text, int x, int y, EventHandler click)
        {
            var btn = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 9, FontStyle.Underline),
                ForeColor = Color.SkyBlue,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.Transparent,
                Location = new Point(x, y),
                AutoSize = true,
                Cursor = Cursors.Hand,
                TabStop = false // чтобы не подсвечивался белым при фокусе
            };

            // Полное отключение стандартных эффектов
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.Transparent;
            btn.FlatAppearance.MouseDownBackColor = Color.Transparent;

            // Мягкий эффект при наведении
            btn.MouseEnter += (s, e) => btn.ForeColor = Color.FromArgb(120, 200, 255);
            btn.MouseLeave += (s, e) => btn.ForeColor = Color.SkyBlue;

            btn.Click += click;
            return btn;
        }



        private void ShowToast(string text)
        {
            Form toast = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                BackColor = Color.FromArgb(30, 30, 30),
                Size = new Size(280, 70),
                TopMost = true,
                Opacity = 0
            };

            toast.Location = new Point(this.Location.X + (this.Width - toast.Width) / 2,
                                       this.Location.Y + (this.Height - toast.Height) / 2);

            var lbl = new Label
            {
                Text = text,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            toast.Controls.Add(lbl);

            var timer = new System.Windows.Forms.Timer { Interval = 40 };
            double opacityStep = 0.1;
            bool fadeOut = false;
            int visibleTime = 40;

            timer.Tick += (s, e) =>
            {
                if (!fadeOut && toast.Opacity < 1) toast.Opacity += opacityStep;
                else if (!fadeOut && --visibleTime <= 0) fadeOut = true;
                else if (fadeOut && toast.Opacity > 0) toast.Opacity -= opacityStep;
                else { timer.Stop(); toast.Close(); }
            };
            timer.Start();
            toast.Show(this);
        }

        private DialogResult ShowCustomDialog(string text)
        {
            Form dialog = new Form
            {
                Size = new Size(340, 180),
                FormBorderStyle = FormBorderStyle.None,
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(25, 25, 25),
                TopMost = true,
                ShowInTaskbar = false
            };

            Label lbl = new Label
            {
                Text = text,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11),
                Dock = DockStyle.Top,
                Height = 90,
                TextAlign = ContentAlignment.MiddleCenter
            };
            dialog.Controls.Add(lbl);

            // Создаём одинаковые по размеру кнопки
            Size btnSize = new Size(110, 38);
            int spacing = 20;
            int totalWidth = btnSize.Width * 2 + spacing;
            int startX = (dialog.ClientSize.Width - totalWidth) / 2;
            int y = 110;

            var yesBtn = new Button
            {
                Text = "Да",
                Size = btnSize,
                Location = new Point(startX, y),
                BackColor = Color.FromArgb(35, 35, 35),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            yesBtn.FlatAppearance.BorderSize = 0;
            yesBtn.MouseEnter += (s, e) => yesBtn.BackColor = Color.FromArgb(55, 55, 55);
            yesBtn.MouseLeave += (s, e) => yesBtn.BackColor = Color.FromArgb(35, 35, 35);

            var noBtn = new Button
            {
                Text = "Нет",
                Size = btnSize,
                Location = new Point(startX + btnSize.Width + spacing, y),
                BackColor = Color.FromArgb(35, 35, 35),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            noBtn.FlatAppearance.BorderSize = 0;
            noBtn.MouseEnter += (s, e) => noBtn.BackColor = Color.FromArgb(55, 55, 55);
            noBtn.MouseLeave += (s, e) => noBtn.BackColor = Color.FromArgb(35, 35, 35);

            yesBtn.Click += (s, e) => dialog.DialogResult = DialogResult.Yes;
            noBtn.Click += (s, e) => dialog.DialogResult = DialogResult.No;

            dialog.Controls.AddRange(new Control[] { yesBtn, noBtn });
            return dialog.ShowDialog(this);
        }


        private class UserData
        {
            public string Login { get; set; }
            public string Password { get; set; }
            public bool Remember { get; set; }
        }
    }
}



