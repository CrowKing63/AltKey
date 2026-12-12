using System.Globalization;
using System.Windows;
using System.Windows.Input;

namespace AltKey.Controls;

public partial class NumericAdjuster : System.Windows.Controls.UserControl
{
    private bool _isUpdating;

    public NumericAdjuster()
    {
        InitializeComponent();

        DecreaseButton.Click += (s, e) => ChangeValue(-Step);
        IncreaseButton.Click += (s, e) => ChangeValue(Step);

        ValueTextBox.GotKeyboardFocus += (s, e) => ValueTextBox.SelectAll();
        ValueTextBox.LostFocus += OnTextBoxLostFocus;
        ValueTextBox.PreviewKeyDown += OnTextBoxKeyDown;

        Loaded += (s, e) => UpdateTextBox();
    }


    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value), typeof(double), typeof(NumericAdjuster),
            new FrameworkPropertyMetadata(0.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnValueChanged));

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            nameof(Minimum), typeof(double), typeof(NumericAdjuster),
            new PropertyMetadata(0.0));

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum), typeof(double), typeof(NumericAdjuster),
            new PropertyMetadata(100.0));

    public double Step
    {
        get => (double)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    public static readonly DependencyProperty StepProperty =
        DependencyProperty.Register(
            nameof(Step), typeof(double), typeof(NumericAdjuster),
            new PropertyMetadata(1.0));

    public int DecimalPlaces
    {
        get => (int)GetValue(DecimalPlacesProperty);
        set => SetValue(DecimalPlacesProperty, value);
    }

    public string UnitText
    {
        get => (string)GetValue(UnitTextProperty);
        set => SetValue(UnitTextProperty, value);
    }

    public static readonly DependencyProperty UnitTextProperty =
        DependencyProperty.Register(
            nameof(UnitText), typeof(string), typeof(NumericAdjuster),
            new PropertyMetadata(string.Empty));

    public string LabelText
    {
        get => (string)GetValue(LabelTextProperty);
        set => SetValue(LabelTextProperty, value);
    }

    public static readonly DependencyProperty LabelTextProperty =
        DependencyProperty.Register(
            nameof(LabelText), typeof(string), typeof(NumericAdjuster),
            new PropertyMetadata(string.Empty, OnLabelChanged));

    public FontWeight LabelWeight
    {
        get => (FontWeight)GetValue(LabelWeightProperty);
        set => SetValue(LabelWeightProperty, value);
    }

    public static readonly DependencyProperty LabelWeightProperty =
        DependencyProperty.Register(
            nameof(LabelWeight), typeof(FontWeight), typeof(NumericAdjuster),
            new PropertyMetadata(FontWeights.Normal, OnLabelChanged));

    private static void OnLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericAdjuster ctrl)
            ctrl.ApplyLabel();
    }

    private void ApplyLabel()
    {
        if (LabelTextBlock == null) return;
        var text = (string)GetValue(LabelTextProperty);
        LabelTextBlock.Text = text;
        LabelTextBlock.FontWeight = (FontWeight)GetValue(LabelWeightProperty);
        LabelTextBlock.Visibility = string.IsNullOrWhiteSpace(text) ? Visibility.Collapsed : Visibility.Visible;
    }

    public static readonly DependencyProperty DecimalPlacesProperty =
        DependencyProperty.Register(
            nameof(DecimalPlaces), typeof(int), typeof(NumericAdjuster),
            new PropertyMetadata(0));


    public System.Windows.Media.Brush ButtonBackground
    {
        get => (System.Windows.Media.Brush)GetValue(ButtonBackgroundProperty);
        set => SetValue(ButtonBackgroundProperty, value);
    }

    public static readonly DependencyProperty ButtonBackgroundProperty =
        DependencyProperty.Register(
            nameof(ButtonBackground), typeof(System.Windows.Media.Brush), typeof(NumericAdjuster),
            new PropertyMetadata(null));

    public System.Windows.Media.Brush ButtonForeground
    {
        get => (System.Windows.Media.Brush)GetValue(ButtonForegroundProperty);
        set => SetValue(ButtonForegroundProperty, value);
    }

    public static readonly DependencyProperty ButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(ButtonForeground), typeof(System.Windows.Media.Brush), typeof(NumericAdjuster),
            new PropertyMetadata(null));

    public System.Windows.Media.Brush TextBoxBackground
    {
        get => (System.Windows.Media.Brush)GetValue(TextBoxBackgroundProperty);
        set => SetValue(TextBoxBackgroundProperty, value);
    }

    public static readonly DependencyProperty TextBoxBackgroundProperty =
        DependencyProperty.Register(
            nameof(TextBoxBackground), typeof(System.Windows.Media.Brush), typeof(NumericAdjuster),
            new PropertyMetadata(null));

    public System.Windows.Media.Brush TextBoxForeground
    {
        get => (System.Windows.Media.Brush)GetValue(TextBoxForegroundProperty);
        set => SetValue(TextBoxForegroundProperty, value);
    }

    public static readonly DependencyProperty TextBoxForegroundProperty =
        DependencyProperty.Register(
            nameof(TextBoxForeground), typeof(System.Windows.Media.Brush), typeof(NumericAdjuster),
            new PropertyMetadata(null));

    public System.Windows.Media.Brush TextBoxBorderBrush
    {
        get => (System.Windows.Media.Brush)GetValue(TextBoxBorderBrushProperty);
        set => SetValue(TextBoxBorderBrushProperty, value);
    }

    public static readonly DependencyProperty TextBoxBorderBrushProperty =
        DependencyProperty.Register(
            nameof(TextBoxBorderBrush), typeof(System.Windows.Media.Brush), typeof(NumericAdjuster),
            new PropertyMetadata(null));


    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericAdjuster ctrl && !ctrl._isUpdating)
        {
            ctrl.Value = Clamp(ctrl, (double)e.NewValue);
            ctrl.UpdateTextBox();
        }
    }

    private void ChangeValue(double delta)
    {
        Value = Clamp(this, Math.Round(Value + delta, DecimalPlaces));
    }

    private static double Clamp(NumericAdjuster ctrl, double v)
    {
        v = Math.Round(v, ctrl.DecimalPlaces);
        return Math.Clamp(v, ctrl.Minimum, ctrl.Maximum);
    }

    private string FormatValue() =>
        Value.ToString(DecimalPlaces <= 0 ? "F0" : $"F{DecimalPlaces}", CultureInfo.CurrentCulture) + UnitText;

    private void UpdateTextBox()
    {
        if (ValueTextBox == null) return;
        _isUpdating = true;
        ValueTextBox.Text = FormatValue();
        _isUpdating = false;
    }

    private void ApplyTextBox()
    {
        if (_isUpdating) return;
        _isUpdating = true;

        var text = ValueTextBox.Text.Trim();
        if (UnitText.Length > 0 && text.EndsWith(UnitText, StringComparison.Ordinal))
            text = text[..^UnitText.Length].Trim();

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed)
            || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
        {
            Value = Clamp(this, Math.Round(parsed, DecimalPlaces));
        }

        ValueTextBox.Text = FormatValue();
        _isUpdating = false;
    }

    private void OnTextBoxLostFocus(object sender, RoutedEventArgs e) => ApplyTextBox();

    private void OnTextBoxKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ApplyTextBox();
            Keyboard.ClearFocus();
        }
        else if (e.Key == Key.Up)
        {
            ChangeValue(Step);
        }
        else if (e.Key == Key.Down)
        {
            ChangeValue(-Step);
        }
    }
}