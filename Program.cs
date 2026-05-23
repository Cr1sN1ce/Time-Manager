using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using NetCoreAudio;

namespace TimeManager
{
    class TaskItem
    {
        public Guid   Id              { get; set; } = Guid.NewGuid();
        public string Name            { get; set; } = "";
        public int    DurationMinutes { get; set; } = 30;
        public string SoundPath       { get; set; } = "";
        public string SoundName       { get; set; } = "—";
        public bool   IsCompleted     { get; set; }
        public bool   IsActive        { get; set; }

        public string DurationDisplay(Loc loc)
        {
            int h = DurationMinutes / 60, m = DurationMinutes % 60;
            return h > 0 ? (m > 0 ? $"{h}{loc["h"]} {m}{loc["min"]}" : $"{h}{loc["h"]}") : $"{m}{loc["min"]}";
        }

        public TaskItem Clone() => new TaskItem
        {
            Id = Id, Name = Name, DurationMinutes = DurationMinutes,
            SoundPath = SoundPath, SoundName = SoundName
        };
    }

    class TaskProfile
    {
        public Guid   Id        { get; set; } = Guid.NewGuid();
        public string Title     { get; set; } = "Profile";
        public string StartTime { get; set; } = "09:00";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public List<TaskItem> Tasks { get; set; } = new();

        public int    TotalMinutes  => Tasks.Sum(t => t.DurationMinutes);

        public string TotalDisplay(Loc loc)
        {
            int t = TotalMinutes, h = t / 60, m = t % 60;
            return h > 0 ? (m > 0 ? $"{h}{loc["h"]} {m}{loc["min"]}" : $"{h}{loc["h"]}") : $"{t}{loc["min"]}";
        }

        public string EndTimeDisplay
        {
            get
            {
                if (!TimeSpan.TryParse(StartTime, out var s)) return "—";
                var e = s.Add(TimeSpan.FromMinutes(TotalMinutes));
                int sec = ((int)e.TotalSeconds % 86400 + 86400) % 86400;
                return TimeSpan.FromSeconds(sec).ToString(@"hh\:mm");
            }
        }
    }

    class SoundOption
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public bool   BuiltIn { get; set; }
        public override string ToString() => Name;
    }

    class Loc
    {
        public enum Lang { En, Ru, Ro, Fr, Es }

        static readonly Dictionary<Lang, Dictionary<string, string>> _data = new()
        {
            [Lang.En] = new() {
                ["appTitle"] = "Time Manager", ["myProfiles"] = "My Task Profiles", ["noProfiles"] = "No task profiles",
                ["createFirst"] = "＋ Create Profile", ["createNew"] = "＋ New Profile", ["start"] = "▶ Start", ["edit"] = "✏ Edit",
                ["newTask"] = "New Task", ["editTask"] = "Edit Task", ["taskName"] = "Task Name", ["duration"] = "Duration",
                ["sound"] = "Sound", ["cancel"] = "Cancel", ["save"] = "💾 Save", ["add"] = "✓ Add", ["hours"] = "Hours", ["minutes"] = "Minutes",
                ["quickPick"] = "Quick Pick", ["testBtn"] = "▶ Test", ["fileBtn"] = "📂 File", ["noSound"] = "None",
                ["yes"] = "Yes", ["no"] = "No", ["ok"] = "OK", ["h"] = "h", ["min"] = "m", ["errTitle"] = "Error",
                ["errTaskName"] = "Enter task name", ["errDuration"] = "Duration must be > 0", ["deleteConfirm"] = "Delete profile {0}?", ["confirm"] = "Confirm", ["stop"] = "■ Stop"
            },
            [Lang.Ru] = new() {
                ["appTitle"] = "Time Manager", ["myProfiles"] = "Мои профили задач", ["noProfiles"] = "Нет профилей задач",
                ["createFirst"] = "＋ Создать профиль", ["createNew"] = "＋ Новый профиль", ["start"] = "▶ Старт", ["edit"] = "✏ Изменить",
                ["newTask"] = "Новая задача", ["editTask"] = "Редактировать задачу", ["taskName"] = "Название задачи", ["duration"] = "Длительность",
                ["sound"] = "Звук", ["cancel"] = "Отмена", ["save"] = "💾 Сохранить", ["add"] = "✓ Добавить", ["hours"] = "Часы", ["minutes"] = "Минуты",
                ["quickPick"] = "Быстрый выбор", ["testBtn"] = "▶ Тест", ["fileBtn"] = "📂 Файл", ["noSound"] = "Нет",
                ["yes"] = "Да", ["no"] = "Нет", ["ok"] = "OK", ["h"] = "ч", ["min"] = "мин", ["errTitle"] = "Ошибка",
                ["errTaskName"] = "Введите название задачи", ["errDuration"] = "Укажите длительность > 0", ["deleteConfirm"] = "Удалить профиль {0}?", ["confirm"] = "Подтверждение", ["stop"] = "■ Стоп"
            },
            [Lang.Ro] = new() {
                ["appTitle"] = "Time Manager", ["myProfiles"] = "Profilurile mele", ["noProfiles"] = "Niciun profil",
                ["createFirst"] = "＋ Creare profil", ["createNew"] = "＋ Profil nou", ["start"] = "▶ Start", ["edit"] = "✏ Editare",
                ["newTask"] = "Sarcină nouă", ["editTask"] = "Editare sarcină", ["taskName"] = "Nume sarcină", ["duration"] = "Durată",
                ["sound"] = "Sunet", ["cancel"] = "Anulare", ["save"] = "💾 Salvare", ["add"] = "✓ Adăugare", ["hours"] = "Ore", ["minutes"] = "Minute",
                ["quickPick"] = "Alegere rapidă", ["testBtn"] = "▶ Test", ["fileBtn"] = "📂 Fișier", ["noSound"] = "Niciunul",
                ["yes"] = "Da", ["no"] = "Nu", ["ok"] = "OK", ["h"] = "h", ["min"] = "min", ["errTitle"] = "Eroare",
                ["errTaskName"] = "Introduceți numele", ["errDuration"] = "Durata trebuie să fie > 0", ["deleteConfirm"] = "Ștergeți profilul {0}?", ["confirm"] = "Confirmare", ["stop"] = "■ Stop"
            },
            [Lang.Fr] = new() {
                ["appTitle"] = "Time Manager", ["myProfiles"] = "Mes profils", ["noProfiles"] = "Aucun profil",
                ["createFirst"] = "＋ Créer un profil", ["createNew"] = "＋ Nouveau profil", ["start"] = "▶ Démarrer", ["edit"] = "✏ Modifier",
                ["newTask"] = "Nouvelle tâche", ["editTask"] = "Modifier la tâche", ["taskName"] = "Nom de la tâche", ["duration"] = "Durée",
                ["sound"] = "Son", ["cancel"] = "Annuler", ["save"] = "💾 Enregistrer", ["add"] = "✓ Ajouter", ["hours"] = "Heures", ["minutes"] = "Minutes",
                ["quickPick"] = "Choix rapide", ["testBtn"] = "▶  Test", ["fileBtn"] = "📂 Fichier", ["noSound"] = "Aucun",
                ["yes"] = "Oui", ["no"] = "Non", ["ok"] = "OK", ["h"] = "h", ["min"] = "min", ["errTitle"] = "Erreur",
                ["errTaskName"] = "Entrez le nom", ["errDuration"] = "La durée doit être > 0", ["deleteConfirm"] = "Supprimer le profil {0}?", ["confirm"] = "Confirmation", ["stop"] = "■ Arrêter"
            },
            [Lang.Es] = new() {
                ["appTitle"] = "Time Manager", ["myProfiles"] = "Mis perfiles", ["noProfiles"] = "No hay perfiles",
                ["createFirst"] = "＋ Crear perfil", ["createNew"] = "＋ Nuevo perfil", ["start"] = "▶ Iniciar", ["edit"] = "✏ Editar",
                ["newTask"] = "Nueva tarea", ["editTask"] = "Editar tarea", ["taskName"] = "Nombre de la tarea", ["duration"] = "Duración",
                ["sound"] = "Sonido", ["cancel"] = "Cancelar", ["save"] = "💾 Guardar", ["add"] = "✓ Agregar", ["hours"] = "Horas", ["minutes"] = "Minutos",
                ["quickPick"] = "Selección rápida", ["testBtn"] = "▶ Prueba", ["fileBtn"] = "📂 Archivo", ["noSound"] = "Ninguno",
                ["yes"] = "Sí", ["no"] = "No", ["ok"] = "OK", ["h"] = "h", ["min"] = "min", ["errTitle"] = "Error",
                ["errTaskName"] = "Ingrese el nombre", ["errDuration"] = "La duración debe ser > 0", ["deleteConfirm"] = "¿Eliminar el perfil {0}?", ["confirm"] = "Confirmation", ["stop"] = "■ Detener"
            }
        };

        public static Lang Current { get; set; } = Lang.En;
        public static event Action Changed;
        public static void Set(Lang lang) { Current = lang; Changed?.Invoke(); }
        public string this[string key] => _data[Current].TryGetValue(key, out var v) ? v : key;
        public static readonly Loc I = new();
        public static readonly (string Display, Lang Value)[] Languages = {
            ("English", Lang.En), ("Русский", Lang.Ru), ("Română", Lang.Ro), ("Français", Lang.Fr), ("Español", Lang.Es)
        };
    }

    static class DB
    {
        static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TimeManager");
        static string File   => Path.Combine(Folder, "profiles.xml");

        public static List<TaskProfile> Load()
        {
            var list = new List<TaskProfile>();
            if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);
            if (!System.IO.File.Exists(File)) return list;
            try
            {
                foreach (var p in XDocument.Load(File).Root!.Elements("P"))
                {
                    var prof = new TaskProfile {
                        Id        = Guid.TryParse((string?)p.Attribute("id"), out var g) ? g : Guid.NewGuid(),
                        Title     = (string?)p.Element("T") ?? "Profile",
                        StartTime = (string?)p.Element("S") ?? "09:00",
                        CreatedAt = DateTime.TryParse((string?)p.Element("C"), out var dt) ? dt : DateTime.Now
                    };
                    foreach (var t in p.Element("Tasks")?.Elements("I") ?? Enumerable.Empty<XElement>())
                        prof.Tasks.Add(new TaskItem {
                            Id              = Guid.TryParse((string?)t.Attribute("id"), out var tg) ? tg : Guid.NewGuid(),
                            Name            = (string?)t.Element("N") ?? "",
                            DurationMinutes = int.TryParse((string?)t.Element("D"), out var d) ? d : 30,
                            SoundPath       = (string?)t.Element("SP") ?? "",
                            SoundName       = (string?)t.Element("SN") ?? "—"
                        });
                    list.Add(prof);
                }
            } catch { }
            return list;
        }

        public static void Save(IEnumerable<TaskProfile> profiles)
        {
            if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);
            var root = new XElement("Root");
            foreach (var p in profiles)
            {
                var pe = new XElement("P", new XAttribute("id", p.Id),
                    new XElement("T", p.Title), new XElement("S", p.StartTime),
                    new XElement("C", p.CreatedAt.ToString("o")));
                var te = new XElement("Tasks");
                foreach (var t in p.Tasks)
                    te.Add(new XElement("I", new XAttribute("id", t.Id),
                        new XElement("N",  t.Name),       new XElement("D",  t.DurationMinutes),
                        new XElement("SP", t.SoundPath),  new XElement("SN", t.SoundName)));
                pe.Add(te); root.Add(pe);
            }
            new XDocument(root).Save(File);
        }
    }

    static class Audio
    {
        static Player _linuxPlayer;
        public static List<SoundOption> Sounds() => new() {
            new() { Name = Loc.I["noSound"], Path = "", BuiltIn = true }
        };

        public static void Play(string path) {
            if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return;

            // Явное приведение к Func<Task> решает проблему неоднозначности (Ambiguous invocation)
            Task.Run(new Func<Task>(async () => {
                try {
                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                    {
                        var soundPlayerType = Type.GetType("System.Media.SoundPlayer, System.Windows.Extensions") 
                                           ?? Type.GetType("System.Media.SoundPlayer, System.Desktop.App");
                        
                        if (soundPlayerType != null)
                        {
                            using (dynamic wmp = Activator.CreateInstance(soundPlayerType, path))
                            {
                                wmp.PlaySync();
                            }
                        }
                    }
                    else
                    {
                        _linuxPlayer ??= new Player();
                        await _linuxPlayer.Play(path);
                    }
                } catch { Console.Write('\a'); }
            }));
        }
        public static void Stop() { 
            try { 
                if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) _linuxPlayer?.Stop(); 
            } catch { } 
        }
    }

    static class F
    {
        public static readonly IBrush
            BgMain   = Hx("#121214"), BgCard  = Hx("#1A1A1E"), BgPanel = Hx("#16161A"),
            BgInput  = Hx("#222226"), Accent  = Hx("#6366F1"), AccHov  = Hx("#4F46E5"),
            Success  = Hx("#10B981"), SucHov  = Hx("#059669"), Danger  = Hx("#EF4444"), 
            DanHov   = Hx("#DC2626"), Sec     = Hx("#2D2D34"), SecHov  = Hx("#3F3F46"),
            TxtPri   = Hx("#F4F4F5"), TxtSec  = Hx("#A1A1AA"), TxtMut  = Hx("#52525B"), Brd1 = Hx("#27272A");

        static SolidColorBrush Hx(string hex) => new(Color.Parse(hex));

        public static Button Btn(string text, IBrush bg, IBrush hov, double fs = 13, Thickness? pad = null)
        {
            var btn = new Button {
                Content = text, Background = bg, Foreground = TxtPri, FontSize = fs,
                FontWeight = FontWeight.SemiBold, Padding = pad ?? new Thickness(14, 8, 14, 8),
                CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(0),
                Cursor = new Cursor(StandardCursorType.Hand),
            };
            btn.PointerEntered += (_, _) => btn.Background = hov;
            btn.PointerExited  += (_, _) => btn.Background = bg;
            return btn;
        }

        public static Button BtnAccent(string t, double fs = 13, Thickness? p = null) => Btn(t, Accent, AccHov, fs, p);
        public static Button BtnSuccess(string t, double fs = 13, Thickness? p = null) => Btn(t, Success, SucHov, fs, p);
        public static Button BtnDanger(string t, double fs = 13, Thickness? p = null) => Btn(t, Danger, DanHov, fs, p);
        public static Button BtnSec(string t, double fs = 13, Thickness? p = null) => Btn(t, Sec, SecHov, fs, p);

        public static TextBox TxtBox(double h = 36, double fs = 13) => new() {
            Background = BgInput, Foreground = TxtPri, BorderBrush = Brd1, BorderThickness = new Thickness(1),
            FontSize = fs, Height = h, Padding = new Thickness(10, 0, 10, 0),
            VerticalContentAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(6),
        };

        public static ComboBox Cmb(double h = 36) => new() {
            Background = BgInput, Foreground = TxtPri, BorderBrush = Brd1, BorderThickness = new Thickness(1),
            FontSize = 13, Height = h, CornerRadius = new CornerRadius(6)
        };

        public static TextBlock Lbl(string text, double fs = 13, IBrush fg = null, FontWeight? fw = null, Thickness? m = null) => new() {
            Text = text, FontSize = fs, Foreground = fg ?? TxtSec, FontWeight = fw ?? FontWeight.Normal, Margin = m ?? new Thickness(0),
        };

        public static Border Card(Control child) => new() {
            Background = BgCard, CornerRadius = new CornerRadius(10), Padding = new Thickness(14),
            Margin = new Thickness(0, 0, 0, 10), Child = child, BorderBrush = Brd1, BorderThickness = new Thickness(1)
        };

        public static Grid Grid2Col(Control c0, Control c1, string w0, string w1, double gap = 8)
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Parse(w0)));
            if (gap > 0) g.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(gap)));
            g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Parse(w1)));
            Grid.SetColumn(c0, 0); g.Children.Add(c0);
            Grid.SetColumn(c1, gap > 0 ? 2 : 1); g.Children.Add(c1);
            return g;
        }

        public static StackPanel HStack(double spacing = 8, params Control[] children) {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = spacing, VerticalAlignment = VerticalAlignment.Center };
            foreach (var c in children) sp.Children.Add(c);
            return sp;
        }

        public static StackPanel VStack(double spacing = 8, params Control[] children) {
            var sp = new StackPanel { Spacing = spacing };
            foreach (var c in children) sp.Children.Add(c);
            return sp;
        }
    }

    abstract class DialogWindow : Window
    {
        public bool? DialogResult { get; protected set; }
        public new async Task<bool?> ShowDialog(Window owner) { await base.ShowDialog(owner); return DialogResult; }
        protected void Accept() { DialogResult = true; Close(); }
        protected void Reject() { DialogResult = false; Close(); }
    }

    class ConfirmDialog : DialogWindow
    {
        public ConfirmDialog(string message, string title)
        {
            Title = title; Width = 340; Height = 150; CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = F.BgMain;
            var msg = F.Lbl(message, 13, F.TxtPri); msg.TextWrapping = TextWrapping.Wrap;
            var bYes = F.BtnSuccess(Loc.I["yes"]); var bNo = F.BtnSec(Loc.I["no"]);
            bYes.Click += (_, _) => Accept(); bNo.Click += (_, _) => Reject();
            Content = new StackPanel { Margin = new Thickness(20), Spacing = 16, Children = { msg, F.HStack(10, bYes, bNo) } };
        }
    }

    class TaskEditorDialog : DialogWindow
    {
        public TaskItem Result { get; private set; } = new();
        readonly TextBox _name, _hours, _mins;

        public TaskEditorDialog(TaskItem ex)
        {
            Title = ex == null ? Loc.I["newTask"] : Loc.I["editTask"];
            Width = 400; Height = 250; CanResize = false;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = F.BgMain;

            _name = F.TxtBox(38, 13);
            _hours = F.TxtBox(36); _hours.Width = 60; _hours.Text = "0";
            _mins = F.TxtBox(36); _mins.Width = 60; _mins.Text = "30";

            var bCancel = F.BtnSec(Loc.I["cancel"]);
            var bOk = F.BtnSuccess(Loc.I["add"]);
            bCancel.Click += (_, _) => Reject();
            bOk.Click += (_, _) => {
                if (string.IsNullOrWhiteSpace(_name.Text)) return;
                int.TryParse(_hours.Text, out int h);
                int.TryParse(_mins.Text, out int m);
                Result.Name = _name.Text;
                Result.DurationMinutes = (h * 60) + m;
                Accept();
            };

            if (ex != null) { _name.Text = ex.Name; _hours.Text = (ex.DurationMinutes / 60).ToString(); _mins.Text = (ex.DurationMinutes % 60).ToString(); }

            Content = F.VStack(14, 
                F.Lbl(Loc.I["taskName"], 12, F.TxtSec), _name,
                F.HStack(12, F.Lbl(Loc.I["hours"]), _hours, F.Lbl(Loc.I["minutes"]), _mins),
                new Border { Height = 10 },
                F.HStack(10, bCancel, bOk)
            );
            ((StackPanel)Content).Margin = new Thickness(20);
        }
    }

    class ProfileEditorWindow : Window
    {
        readonly TaskProfile _profile;
        readonly ListBox _tasksList;
        readonly TextBox _titleTxt, _startTxt;

        public ProfileEditorWindow(TaskProfile profile)
        {
            _profile = profile;
            Title = Loc.I["edit"]; Width = 500; Height = 600;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = F.BgMain;

            _titleTxt = F.TxtBox(36); _titleTxt.Text = profile.Title;
            _startTxt = F.TxtBox(36); _startTxt.Text = profile.StartTime; _startTxt.Width = 80;

            _tasksList = new ListBox { Background = Brushes.Transparent, Margin = new Thickness(0, 10, 0, 0) };

            var bAddTask = F.BtnAccent("＋ " + Loc.I["newTask"]);
            bAddTask.Click += async (_, _) => {
                var dlg = new TaskEditorDialog(null);
                if (await dlg.ShowDialog(this) == true) { _profile.Tasks.Add(dlg.Result); RefreshTasks(); }
            };

            var bSave = F.BtnSuccess(Loc.I["save"]);
            bSave.Click += (_, _) => {
                _profile.Title = _titleTxt.Text;
                _profile.StartTime = _startTxt.Text;
                Close();
            };

            Content = F.VStack(12,
                F.Lbl(Loc.I["taskName"], 11, F.TxtSec), _titleTxt,
                F.HStack(10, F.Lbl(Loc.I["start"], 12), _startTxt),
                _tasksList,
                F.HStack(10, bAddTask, bSave)
            );
            ((StackPanel)Content).Margin = new Thickness(16);
            RefreshTasks();
        }

        void RefreshTasks()
        {
            _tasksList.ItemsSource = null;
            _tasksList.ItemsSource = _profile.Tasks.Select(t => F.Card(
                F.Grid2Col(
                    F.VStack(4, F.Lbl(t.Name, 14, F.TxtPri, FontWeight.SemiBold), F.Lbl(t.DurationDisplay(Loc.I), 12)),
                    F.HStack(6, 
                        F.BtnSec("✏", 11, new Thickness(8,4,8,4)).WithClick(async () => {
                            var dlg = new TaskEditorDialog(t);
                            if (await dlg.ShowDialog(this) == true) { 
                                t.Name = dlg.Result.Name; t.DurationMinutes = dlg.Result.DurationMinutes; RefreshTasks(); 
                            }
                        }),
                        F.BtnDanger("✕", 11, new Thickness(8,4,8,4)).WithClick(() => { _profile.Tasks.Remove(t); RefreshTasks(); })
                    ), "*", "Auto"
                )
            )).ToList();
        }
    }

    class ActiveTimerWindow : Window
    {
        readonly TaskProfile _profile;
        readonly DispatcherTimer _timer;
        readonly TextBlock _lblTask, _lblTime;
        int _currentTaskIdx = 0;
        int _secondsLeft = 0;

        public ActiveTimerWindow(TaskProfile profile)
        {
            _profile = profile;
            Title = profile.Title; Width = 450; Height = 300;
            WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = F.BgMain;

            _lblTask = F.Lbl("—", 24, F.TxtPri, FontWeight.Bold); _lblTask.HorizontalAlignment = HorizontalAlignment.Center;
            _lblTime = F.Lbl("00:00", 48, F.Accent, FontWeight.Bold); _lblTime.HorizontalAlignment = HorizontalAlignment.Center;

            var bStop = F.BtnDanger(Loc.I["stop"], 14);
            bStop.HorizontalAlignment = HorizontalAlignment.Center;
            bStop.Click += (_, _) => Close();

            Content = F.VStack(24, new Border { Height = 10 }, _lblTask, _lblTime, bStop);
            ((StackPanel)Content).Margin = new Thickness(20);

            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += Timer_Tick;

            StartNextTask();
        }

        void StartNextTask()
        {
            if (_currentTaskIdx >= _profile.Tasks.Count) { Audio.Stop(); Close(); return; }
            var task = _profile.Tasks[_currentTaskIdx];
            _lblTask.Text = task.Name;
            _secondsLeft = task.DurationMinutes * 60;
            UpdateTimeDisplay();
            _timer.Start();
        }

        void Timer_Tick(object sender, EventArgs e)
        {
            if (_secondsLeft <= 0)
            {
                _timer.Stop();
                Audio.Play(_profile.Tasks[_currentTaskIdx].SoundPath);
                _currentTaskIdx++;
                StartNextTask();
            }
            else
            {
                _secondsLeft--;
                UpdateTimeDisplay();
            }
        }

        void UpdateTimeDisplay()
        {
            var ts = TimeSpan.FromSeconds(_secondsLeft);
            _lblTime.Text = $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
        }

        protected override void OnClosed(EventArgs e) { _timer.Stop(); Audio.Stop(); base.OnClosed(e); }
    }

    class MainWindow : Window
    {
        readonly List<TaskProfile> _profiles;
        readonly ListBox _list;
        readonly ComboBox _langCmb;
        readonly TextBlock _lblMyProfiles;
        readonly Button _btnNewProfile;

        public MainWindow()
        {
            Title = Loc.I["appTitle"]; Width = 700; Height = 550;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = F.BgMain;

            _profiles = DB.Load();
            _list = new ListBox { Background = Brushes.Transparent, BorderThickness = new Thickness(0), Margin = new Thickness(0, 10, 0, 0) };

            _lblMyProfiles = F.Lbl(Loc.I["myProfiles"], 18, F.TxtPri, FontWeight.Bold);
            _btnNewProfile = F.BtnAccent(Loc.I["createNew"]);
            _btnNewProfile.WithClick(() => {
                var p = new TaskProfile { Title = Loc.I["newProfile"] + " " + (_profiles.Count + 1) };
                _profiles.Add(p); DB.Save(_profiles); Refresh();
            });

            _langCmb = F.Cmb(30);
            _langCmb.ItemsSource = Loc.Languages.Select(l => l.Display).ToList();
            _langCmb.SelectedIndex = (int)Loc.Current;
            
            _langCmb.SelectionChanged += (s, e) => {
                Loc.Set(Loc.Languages[_langCmb.SelectedIndex].Value);
            };

            var topBar = F.Grid2Col(_lblMyProfiles, _langCmb, "*", "120");
            var mainStack = F.VStack(12, topBar, _list, _btnNewProfile);
            mainStack.Margin = new Thickness(20);
            Content = mainStack;

            Refresh();

            Loc.Changed += () => { 
                Title = Loc.I["appTitle"]; 
                UpdateTexts(); 
            };
        }

        void UpdateTexts()
        {
            _lblMyProfiles.Text = Loc.I["myProfiles"];
            _btnNewProfile.Content = Loc.I["createNew"];
            Refresh(); 
        }

        void Refresh()
        {
            _list.ItemsSource = null;
            _list.ItemsSource = _profiles.Select(p => F.Card(
                F.Grid2Col(
                    F.VStack(4, 
                        F.Lbl(p.Title, 14, F.TxtPri, FontWeight.SemiBold), 
                        F.Lbl($"{p.Tasks.Count} t. | {p.TotalDisplay(Loc.I)}", 12)
                    ),
                    F.HStack(6, 
                        F.BtnSuccess(Loc.I["start"]).WithClick(() => { if(p.Tasks.Any()) new ActiveTimerWindow(p).ShowDialog(this); }), 
                        F.BtnSec(Loc.I["edit"]).WithClick(async () => { await new ProfileEditorWindow(p).ShowDialog(this); DB.Save(_profiles); Refresh(); }), 
                        F.BtnDanger("✕").WithClick(async () => {
                            var dlg = new ConfirmDialog(string.Format(Loc.I["deleteConfirm"], p.Title), Loc.I["confirm"]);
                            if (await dlg.ShowDialog(this) == true) { _profiles.Remove(p); DB.Save(_profiles); Refresh(); }
                        })
                    ), "*", "Auto"
                )
            )).ToList();
        }
    }

    static class ControlExt
    {
        public static T WithColumn<T>(this T ctrl, int col) where T : Control { Grid.SetColumn(ctrl, col); return ctrl; }
        public static Button WithClick(this Button btn, Action act) { btn.Click += (_, _) => act(); return btn; }
    }

    class App : Application
    {
        public override void Initialize()
        {
            Styles.Add(new Avalonia.Themes.Fluent.FluentTheme());
            RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
        }
        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
                desktop.MainWindow = new MainWindow();
            base.OnFrameworkInitializationCompleted();
        }
    }

    class Program
    {
        [STAThread]
        public static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace();
    }
}