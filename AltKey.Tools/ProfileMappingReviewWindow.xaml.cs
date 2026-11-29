using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using AltKey.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AltKey.Tools;

public partial class ProfileMappingReviewWindow : Window, INotifyPropertyChanged
{
    private readonly ConfigService _configService;
    private readonly LayoutService _layoutService;

    public ObservableCollection<ProfileMappingReviewEntry> Entries { get; } = [];

    private string _summaryText = string.Empty;
    public string SummaryText
    {
        get => _summaryText;
        private set
        {
            if (_summaryText == value) return;
            _summaryText = value;
            OnPropertyChanged(nameof(SummaryText));
        }
    }

    private string _riskText = string.Empty;
    public string RiskText
    {
        get => _riskText;
        private set
        {
            if (_riskText == value) return;
            _riskText = value;
            OnPropertyChanged(nameof(RiskText));
        }
    }

    private string _decisionText = string.Empty;
    public string DecisionText
    {
        get => _decisionText;
        private set
        {
            if (_decisionText == value) return;
            _decisionText = value;
            OnPropertyChanged(nameof(DecisionText));
        }
    }

    public ProfileMappingReviewWindow()
    {
        InitializeComponent();

        _configService = App.Services.GetRequiredService<ConfigService>();
        _layoutService = App.Services.GetRequiredService<LayoutService>();

        DataContext = this;

        Loaded += (_, _) => ReviewGrid.Focus();
        PreviewKeyDown += OnPreviewKeyDown;

        RefreshReview();
    }

    private void RefreshReview()
    {
        Entries.Clear();

        var config = _configService.Current;
        var availableLayouts = _layoutService.GetAvailableLayouts().ToHashSet(System.StringComparer.OrdinalIgnoreCase);

        var emptyLayoutCount = 0;
        var unknownLayoutCount = 0;

        foreach (var pair in config.Profiles.OrderBy(p => p.Key))
        {
            var processName = pair.Key?.Trim() ?? string.Empty;
            var layoutName = pair.Value?.Trim() ?? string.Empty;
            var status = "정상";

            if (string.IsNullOrWhiteSpace(layoutName))
            {
                status = "레이아웃 비어 있음";
                emptyLayoutCount++;
            }
            else if (!availableLayouts.Contains(layoutName))
            {
                status = "레이아웃 미존재";
                unknownLayoutCount++;
            }

            Entries.Add(new ProfileMappingReviewEntry(processName, layoutName, status));
        }

        SummaryText = $"총 {Entries.Count}개 매핑, 사용 가능 레이아웃 {availableLayouts.Count}개";
        RiskText = $"비어 있는 레이아웃 {emptyLayoutCount}개, 미존재 레이아웃 {unknownLayoutCount}개";

        DecisionText =
            "판단: 프로필 매핑은 별도 편집 도구로 분리하기 적합하지만, 적용/전환 로직은 메인 앱 런타임에 남겨야 합니다. " +
            "따라서 1단계에서는 검토 결과를 유지하고, 2단계 후보로 진행하는 것이 안전합니다.";
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
        {
            return;
        }

        e.Handled = true;
        Close();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed record ProfileMappingReviewEntry(string ProcessName, string LayoutName, string Status);
