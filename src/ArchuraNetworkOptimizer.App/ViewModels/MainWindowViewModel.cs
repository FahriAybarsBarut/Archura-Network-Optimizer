using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace ArchuraNetworkOptimizer.App.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private string _selectedOperator = "Otomatik algila";
    private string _selectedInfrastructure = "Otomatik";
    private string _statusLine = "Hazir. Once Hizli ag testi ile baslayin.";
    private string _lastReportTime = DateTime.Now.ToString("HH:mm:ss");

    public MainWindowViewModel()
    {
        OperatorOptions =
        [
            "Otomatik algila",
            "Turk Telekom VDSL",
            "Turk Telekom Fiber",
            "TurkNet VDSL",
            "TurkNet GigaFiber",
            "Superonline Fiber",
            "Vodafone Net",
            "Millenicom",
            "Netspeed",
            "Comnet",
            "Kablonet DOCSIS",
            "Turkcell Mobil",
            "Vodafone TR Mobil",
            "Turk Telekom Mobil",
            "Ozel / Bilmiyorum"
        ];

        InfrastructureOptions =
        [
            "Otomatik",
            "Fiber",
            "VDSL",
            "DOCSIS / Kablonet",
            "Mobil 4G",
            "Mobil 5G",
            "Bilmiyorum"
        ];

        QuickActions = new ObservableCollection<ActionItem>
        {
            new("OYUN", "Oyun icin optimize et", "Jitter dalgalanmasini azaltmaya odakli guvenli profil.", false),
            new("AGRESIF", "Agresif oyun modu", "Daha iddiali TCP/registry adimlari, test-first.", true),
            new("THROUGHPUT", "Download/Upload optimize et", "Tekli ve coklu baglanti performansina odaklanir.", false),
            new("RESET", "Varsayilana don", "Tum optimizasyonlari Windows varsayilanina yaklastirir.", true),
            new("DRY-RUN", "Dry-run goster", "Uygulamadan once degisecek komutlari listeler.", false)
        };

        TestActions = new ObservableCollection<ActionItem>
        {
            new("PING", "Hizli ag testi", "Ping/Jitter/Paket kaybi anlik tarama.", false),
            new("LOSS", "Paket kaybi testi", "Gateway - DNS - dis hedef ayrimi.", false),
            new("DNS", "DNS benchmark", "Gecikme, tutarlilik ve hata oranina gore siralar.", false),
            new("MTU", "MTU testi", "Path MTU Discovery + fragmentation kontrolu.", false),
            new("BLOAT", "Bufferbloat testi", "Idle ve yuk altinda ping artisina bakar.", false),
            new("GAME", "Oyun sunucusu testi", "ICMP yoksa TCP latency fallback.", false)
        };

        Processes = new ObservableCollection<ProcessTrafficItem>
        {
            new("steam.exe", 18440, 4_281_200, 214_420, 32, "C:\\Program Files (x86)\\Steam\\steam.exe"),
            new("discord.exe", 6224, 1_021_550, 188_170, 14, "C:\\Users\\User\\AppData\\Local\\Discord\\discord.exe"),
            new("chrome.exe", 17120, 612_220, 96_420, 18, "C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe"),
            new("svchost.exe", 1284, 224_900, 33_180, 6, "C:\\Windows\\System32\\svchost.exe")
        };

        Recommendations = new ObservableCollection<RecommendationItem>
        {
            new("Gateway kaybi tespit edilirse DNS/TCP ana cozum degildir.",
                "Yuksek", "Dusuk", "Evet"),
            new("Oyun hedefinde sistem geneli bypass yerine split tunneling kullanin.",
                "Yuksek", "Dusuk", "Evet"),
            new("DNS benchmark tutarsizsa otomatik DNS degisimi yapmayin.",
                "Orta", "Dusuk", "Evet"),
            new("Bufferbloat supheliyse router tarafinda SQM/CAKE/FQ-CoDel degerlendirin.",
                "Yuksek", "Dusuk", "Evet")
        };

        GeneralMetrics = new ObservableCollection<MetricItem>
        {
            new("Aktif adaptor", "Intel I225-V Ethernet"),
            new("Baglanti turu", "Ethernet"),
            new("DNS", "1.1.1.1 / 1.0.0.1"),
            new("Ortalama ping", "24 ms"),
            new("Jitter", "4.7 ms"),
            new("Paket kaybi", "0.3%"),
            new("MTU", "1500 (oneri: 1492)"),
            new("Saglik puani", "86 / 100")
        };

        RunQuickActionCommand = new RelayCommand(ExecuteQuickAction);
        RunTestCommand = new RelayCommand(ExecuteTestAction);
        RefreshProcessesCommand = new RelayCommand(_ => UpdateStatus("Arka plan process listesi yenilendi."));
        ExportProcessesCommand = new RelayCommand(_ => UpdateStatus("Process listesi CSV olarak disa aktarma kuyruuna alindi."));
        ApplyOperatorProfileCommand = new RelayCommand(_ => UpdateStatus($"'{SelectedOperator}' profili icin degisiklik plani hazirlaniyor."));
        ShowOperatorSuggestionsCommand = new RelayCommand(_ => UpdateStatus("Operator profili sadece onerileri gosterecek sekilde calistirildi."));
        VerifyOperatorCommand = new RelayCommand(_ => UpdateStatus("Operator profili tanilama sonuclariyla dogrulaniyor."));
        CreateCustomProfileCommand = new RelayCommand(_ => UpdateStatus("Ozel operator profili sihirbazi aciliyor."));
        GenerateReportCommand = new RelayCommand(_ =>
            UpdateStatus("Detayli saglik raporu olusturuldu. Komutlar ve rollback adimlari loglandi."));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<MetricItem> GeneralMetrics { get; }

    public ObservableCollection<ActionItem> QuickActions { get; }

    public ObservableCollection<ActionItem> TestActions { get; }

    public ObservableCollection<ProcessTrafficItem> Processes { get; }

    public ObservableCollection<RecommendationItem> Recommendations { get; }

    public IReadOnlyList<string> OperatorOptions { get; }

    public IReadOnlyList<string> InfrastructureOptions { get; }

    public ICommand RunQuickActionCommand { get; }

    public ICommand RunTestCommand { get; }

    public ICommand RefreshProcessesCommand { get; }

    public ICommand ExportProcessesCommand { get; }

    public ICommand ApplyOperatorProfileCommand { get; }

    public ICommand ShowOperatorSuggestionsCommand { get; }

    public ICommand VerifyOperatorCommand { get; }

    public ICommand CreateCustomProfileCommand { get; }

    public ICommand GenerateReportCommand { get; }

    public string SelectedOperator
    {
        get => _selectedOperator;
        set
        {
            if (_selectedOperator == value)
            {
                return;
            }

            _selectedOperator = value;
            OnPropertyChanged();
        }
    }

    public string SelectedInfrastructure
    {
        get => _selectedInfrastructure;
        set
        {
            if (_selectedInfrastructure == value)
            {
                return;
            }

            _selectedInfrastructure = value;
            OnPropertyChanged();
        }
    }

    public string StatusLine
    {
        get => _statusLine;
        private set
        {
            if (_statusLine == value)
            {
                return;
            }

            _statusLine = value;
            OnPropertyChanged();
        }
    }

    public string LastReportTime
    {
        get => _lastReportTime;
        private set
        {
            if (_lastReportTime == value)
            {
                return;
            }

            _lastReportTime = value;
            OnPropertyChanged();
        }
    }

    private void ExecuteQuickAction(object? parameter)
    {
        if (parameter is not ActionItem action)
        {
            return;
        }

        UpdateStatus($"Hizli aksiyon: {action.Title} | Not: Tum degisiklikler once dry-run ve rollback plani ile dogrulanir.");
    }

    private void ExecuteTestAction(object? parameter)
    {
        if (parameter is not ActionItem action)
        {
            return;
        }

        UpdateStatus($"Test calisti: {action.Title}. Sonuc raporu guncelleniyor.");
    }

    private void UpdateStatus(string message)
    {
        StatusLine = message;
        LastReportTime = DateTime.Now.ToString("HH:mm:ss");
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed record MetricItem(string Label, string Value);

public sealed record ActionItem(string Code, string Title, string Subtitle, bool IsDestructive);

public sealed record ProcessTrafficItem(
    string ProcessName,
    int Pid,
    double DownloadBytesPerSec,
    double UploadBytesPerSec,
    int ConnectionCount,
    string Path);

public sealed record RecommendationItem(
    string Text,
    string Impact,
    string Risk,
    string Reversible);
