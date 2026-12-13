using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace SolidShineUi;

/// <summary>
/// A standard selectable control that can be used with a <see cref="SelectPanel"/>. This has a number of customization options out of the box,
/// including being able to set left-aligned and right-aligned text, an image, and also indent the contents to mimic the appearance of a tree view.
/// If <see cref="AllowTextEditing"/> is set to true, users can even edit the text within the item.
/// </summary>
public class SelectableItem : ThemedTemplatedControl, IClickSelectableControl
{

    /// <summary>
    /// Create a SelectableItem to use with a SelectPanel.
    /// </summary>
    public SelectableItem()
    {
        Text = "";
    }

    /// <summary>
    /// Create a SelectableItem to use with a SelectPanel, with the text preset.
    /// </summary>
    /// <param name="text">The text to display in the item.</param>
    public SelectableItem(string? text)
    {
        Text = text ?? "";
    }

    /// <summary>
    /// Create a SelectableItem to use with a SelectPanel, with certain properties preset.
    /// </summary>
    /// <param name="text">The text to display in the item.</param>
    /// <param name="image">The image to display in the item. (If the image is wider than 16 pixels, you may need to update the <c>ImageWidth</c> property.) Set to <c>null</c> to not show an image.</param>
    /// <param name="indent">The left indent to apply to the item's content. The indent can be used to make an improvised tree view.</param>
    public SelectableItem(string? text, IImage? image, double indent = 0)
    {
        Text = text ?? "";
        ImageSource = image;
        Indent = indent;
    }

    #region Property Changes

    bool _updateCheckState = true;
    bool _updateSelState = true;

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        switch (change.Property.Name)
        {
            //case nameof(ColorScheme):
            //    ApplyColorScheme(ColorScheme);
            //    ColorSchemeChanged?.Invoke(this, change);
            //    break;
            case nameof(IsSelected):
                if (SelectOnCheck && _updateSelState)
                {
                    _updateSelState = false;
                    IsCheckboxChecked = IsSelected;
                    _updateSelState = true;
                }
                break;
            case nameof(CheckboxState):
                if (!_updateCheckState) return;
                _updateCheckState = false;
                IsCheckboxChecked = (CheckboxState != CheckState.Unchecked);
                _updateCheckState = true;
                break;
            case nameof(IsCheckboxChecked):
                if (!_updateCheckState) return;
                _updateCheckState = false;
                CheckboxState = IsCheckboxChecked ? CheckState.Checked : CheckState.Unchecked;
                _updateCheckState = true;
                if (SelectOnCheck && _updateSelState)
                {
                    _updateSelState = false;
                    IsSelected = IsCheckboxChecked;
                    _updateSelState = true;
                }
                break;
            case nameof(CanSelect):
                OnCanSelectChanged(change);
                break;
        }
    }

    #endregion

    #region Template IO

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        LoadTemplateItems(e);
    }

    bool itemsLoaded = false;

    LinkTextBlock? lblText = null;
    ClickSelectTextBox? txtText = null;

    private void LoadTemplateItems(TemplateAppliedEventArgs e)
    {
        if (!itemsLoaded)
        {
            lblText = (LinkTextBlock?)e.NameScope.Find("lblText");
            txtText = (ClickSelectTextBox?)e.NameScope.Find("txtText");

            if (lblText != null && txtText != null)
            {
                itemsLoaded = true;

                lblText.Click += lblText_Click;
                txtText.KeyDown += txtText_KeyDown;

                //sv.AddHandler(ScrollViewer.PointerWheelChangedEvent, HandlePreviewMouseWheel, Avalonia.Interactivity.RoutingStrategies.Tunnel, true);
                //sv.Unloaded += (s, _) => sv.RemoveHandler(ScrollViewer.PointerWheelChangedEvent, HandlePreviewMouseWheel);
            }
        }
    }

    #endregion

    #region Brushes

    /// <summary>
    /// Get or set the brush used for the background of the control while the mouse/pointer is clicking it.
    /// </summary>
    [Category("Brushes")]
    public IBrush? ClickBrush { get => GetValue(ClickBrushProperty); set => SetValue(ClickBrushProperty, value); }

    /// <summary>The backing styled property for <see cref="ClickBrush"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> ClickBrushProperty = FlatButton.ClickBrushProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the background of the button while it is selected
    /// (i.e. the <c>IsSelected</c> property is true).
    /// </summary>
    [Category("Brushes")]
    public IBrush? SelectedBrush { get => GetValue(SelectedBrushProperty); set => SetValue(SelectedBrushProperty, value); }

    /// <summary>The backing styled property for <see cref="SelectedBrush"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> SelectedBrushProperty = FlatButton.SelectedBrushProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the background of the control while the mouse/pointer is over it, or it has keyboard focus.
    /// </summary>
    [Category("Brushes")]
    public IBrush? HighlightBrush { get => GetValue(HighlightBrushProperty); set => SetValue(HighlightBrushProperty, value); }

    /// <summary>The backing styled property for <see cref="HighlightBrush"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> HighlightBrushProperty = FlatButton.HighlightBrushProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the background of the control when it is disabled.
    /// </summary>
    [Category("Brushes")]
    public IBrush? DisabledBrush { get => GetValue(DisabledBrushProperty); set => SetValue(DisabledBrushProperty, value); }

    /// <summary>The backing styled property for <see cref="DisabledBrush"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> DisabledBrushProperty = FlatButton.DisabledBrushProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the border around the control, when it is disabled.
    /// </summary>
    public IBrush? BorderDisabledBrush { get => GetValue(BorderDisabledBrushProperty); set => SetValue(BorderDisabledBrushProperty, value); }

    /// <summary>The backing styled property for <see cref="BorderDisabledBrush"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> BorderDisabledBrushProperty = FlatButton.BorderDisabledBrushProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the border while the control has the mouse/pointer over it (or it has keyboard focus).
    /// </summary>
    [Category("Brushes")]
    public IBrush? BorderHighlightBrush { get => GetValue(BorderHighlightBrushProperty); set => SetValue(BorderHighlightBrushProperty, value); }

    /// <summary>The backing styled property for <see cref="BorderHighlightBrush"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> BorderHighlightBrushProperty = FlatButton.BorderHighlightBrushProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the border while the control is selected
    /// (i.e. the <c>IsSelected</c> property is true).
    /// </summary>
    [Category("Brushes")]
    public IBrush? BorderSelectedBrush { get => GetValue(BorderSelectedBrushProperty); set => SetValue(BorderSelectedBrushProperty, value); }

    /// <summary>The backing styled property for <see cref="BorderSelectedBrush"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> BorderSelectedBrushProperty = FlatButton.BorderSelectedBrushProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the foreground while the control has the mouse over it, or it has keyboard focus.
    /// </summary>
    [Category("Brushes")]
    public IBrush? HighlightForeground { get => GetValue(HighlightForegroundProperty); set => SetValue(HighlightForegroundProperty, value); }

    /// <summary>The backing styled property for <see cref="HighlightForeground"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> HighlightForegroundProperty
        = FlatButton.HighlightForegroundProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the foreground while the control is selected (i.e., <c>IsSelected</c> is <c>true</c>).
    /// </summary>
    public IBrush? SelectedForeground { get => GetValue(SelectedForegroundProperty); set => SetValue(SelectedForegroundProperty, value); }

    /// <summary>The backing styled property for <see cref="SelectedForeground"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> SelectedForegroundProperty
        = FlatButton.SelectedForegroundProperty.AddOwner<SelectableItem>();

    /// <summary>
    /// Get or set the brush used for the foreground while the control is disabled.
    /// </summary>
    [Category("Brushes")]
    public IBrush? DisabledForeground { get => GetValue(DisabledForegroundProperty); set => SetValue(DisabledForegroundProperty, value); }

    /// <summary>The backing styled property for <see cref="DisabledForeground"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IBrush?> DisabledForegroundProperty = FlatButton.DisabledForegroundProperty.AddOwner<SelectableItem>();

    #endregion

    #region ColorScheme / SsuiTheme

    /// <summary>
    /// Apply a color scheme to this control. The color scheme can quickly apply a whole visual style to the control.
    /// </summary>
    /// <param name="cs">The color scheme to apply.</param>
    public void ApplyColorScheme(ColorScheme cs)
    {
        Foreground = cs.ForegroundColor.ToBrush();
        HighlightForeground = cs.ForegroundColor.ToBrush();
        // DisabledForeground = cs.DarkDisabledColor.ToBrush();
        SelectedForeground = cs.ForegroundColor.ToBrush();
        Foreground = cs.ForegroundColor.ToBrush();
        HighlightBrush = cs.ForegroundColor.ToBrush();
        SelectedBrush = cs.ThirdHighlightColor.ToBrush();
    }

    /// <inheritdoc/>
    protected override void OnApplySsuiTheme(SsuiTheme ssuiTheme, bool useLightBorder = false, bool useAccentTheme = false)
    {
        base.OnApplySsuiTheme(ssuiTheme, useLightBorder, useAccentTheme);

        if (useAccentTheme && ssuiTheme is SsuiAppTheme ssuiAppTheme)
        {
            ApplyTheme(ssuiAppTheme.AccentTheme);
        }
        else
        {
            ApplyTheme(ssuiTheme);
        }

        void ApplyTheme(SsuiTheme? theme)
        {
            // Border brush already applied in base
            // BaseBackground is set to transparent above

            ApplyThemeBinding(HighlightBrushProperty, SsuiTheme.HighlightBrushProperty, theme);
            ApplyThemeBinding(SelectedBrushProperty, SsuiTheme.SelectedBackgroundBrushProperty, theme);
            ApplyThemeBinding(ClickBrushProperty, SsuiTheme.ClickBrushProperty, theme);

            ApplyThemeBinding(ForegroundProperty, SsuiTheme.ForegroundProperty, theme);
            ApplyThemeBinding(HighlightForegroundProperty, SsuiTheme.HighlightForegroundProperty, theme);
            ApplyThemeBinding(SelectedForegroundProperty, SsuiTheme.SelectedForegroundProperty, theme);
            ApplyThemeBinding(DisabledForegroundProperty, SsuiTheme.DisabledForegroundProperty, theme);
        }
    }

    #endregion

    #region UI Elements / Layout

    #region Text

    /// <summary>
    /// Get or set the text to display within the item.
    /// <para/>
    /// This text can be edited by setting <see cref="AllowTextEditing"/> to true, or by calling <see cref="DisplayEditText()"/>.
    /// </summary>
    [Category("Common")]
    [Description("Get or set the text to display within the item.")]
    public string Text { get => GetValue(TextProperty); set => SetValue(TextProperty, value); }

    /// <summary>The backing styled property for <see cref="Text"/>. See the related property for details.</summary>
    public static readonly StyledProperty<string> TextProperty
        = AvaloniaProperty.Register<SelectableItem, string>(nameof(Text), "");


    /// <summary>
    /// Get or set the text trimming behavior to use when the text overflows the visible area.
    /// </summary>
    [Category("Text")]
    [Description("Get or set the text trimming behavior to use when the text overflows the visible area.")]
    public TextTrimming TextTrimming { get => GetValue(TextTrimmingProperty); set => SetValue(TextTrimmingProperty, value); }

    /// <summary>The backing styled property for <see cref="TextTrimming"/>. See the related property for details.</summary>
    public static readonly StyledProperty<TextTrimming> TextTrimmingProperty
        = AvaloniaProperty.Register<SelectableItem, TextTrimming>(nameof(TextTrimming), TextTrimming.CharacterEllipsis);


    /// <summary>
    /// Get or set the text to display on the far-right side of the item. This text cannot be edited directly by the user.
    /// </summary>
    [Category("Common")]
    [Description("Get or set the text to display on the far-right side of the item. This text cannot be edited directly by the user.")]
    public string RightText { get => GetValue(RightTextProperty); set => SetValue(RightTextProperty, value); }

    /// <summary>The backing styled property for <see cref="RightText"/>. See the related property for details.</summary>
    public static readonly StyledProperty<string> RightTextProperty
        = AvaloniaProperty.Register<SelectableItem, string>(nameof(RightText), "");


    /// <summary>
    /// Get or set the minimum width of the right text section of the control.
    /// <para/>
    /// This can be used to control the width of the right text section.
    /// </summary>
    [Category("Appearance")]
    [Description("Get or set the minimum width of the right text section of the control.")]
    public double RightTextMinWidth { get => GetValue(RightTextMinWidthProperty); set => SetValue(RightTextMinWidthProperty, value); }

    /// <summary>The backing styled property for <see cref="RightTextMinWidth"/>. See the related property for details.</summary>
    public static readonly StyledProperty<double> RightTextMinWidthProperty
        = AvaloniaProperty.Register<SelectableItem, double>(nameof(RightTextMinWidth), 0.0);

    #endregion

    #region Text Editing

    /// <summary>
    /// Get or set whether the user should be allowed to edit the text in the Text property. If enabled, a text box will appear when the user clicks on the text.
    /// </summary>
    /// <remarks>
    /// While editing, pressing the Enter key will confirm the edit, while pressing the Escape key will cancel the operation.
    /// Editing can also be confirmed via <see cref="ConfirmEdit"/> or cancelled via <see cref="CancelEdit"/>.
    /// </remarks>
    [Category("Common")]
    [Description("Get or set whether the user should be allowed to edit the text in the Text property. If enabled, a text box will appear when the user clicks on the text.")]
    public bool AllowTextEditing { get => GetValue(AllowTextEditingProperty); set => SetValue(AllowTextEditingProperty, value); }

    /// <summary>The backing styled property for <see cref="AllowTextEditing"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> AllowTextEditingProperty
        = AvaloniaProperty.Register<SelectableItem, bool>(nameof(AllowTextEditing), false);


    /// <summary>
    /// Get or set whether all of the text should be selected when the text-editing text box recieves focus.
    /// </summary>
    [Category("Common")]
    [Description("Get or set whether all of the text should be selected when the text-editing text box recieves focus.")]
    public bool SelectOnFocusTextEdit { get => GetValue(SelectOnFocusTextEditProperty); set => SetValue(SelectOnFocusTextEditProperty, value); }

    /// <summary>The backing styled property for <see cref="SelectOnFocusTextEdit"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> SelectOnFocusTextEditProperty
        = AvaloniaProperty.Register<SelectableItem, bool>(nameof(SelectOnFocusTextEdit), true);

    #endregion

    /// <summary>
    /// Get or set the left indent to apply to the item's content. This can be used to make an improvised tree view.
    /// </summary>
    [Category("Appearance")]
    [Description("Get or set the left indent to apply to the item's content. This can be used to make an improvised tree view.")]
    public double Indent { get => GetValue(IndentProperty); set => SetValue(IndentProperty, value); }

    /// <summary>The backing styled property for <see cref="Indent"/>. See the related property for details.</summary>
    public static readonly StyledProperty<double> IndentProperty
        = AvaloniaProperty.Register<SelectableItem, double>(nameof(Indent), 0);


    /// <summary>
    /// Get or set whether a checkbox should be displayed on the item. Checkboxes can make it easy to select mutliple items.
    /// </summary>
    [Category("Common")]
    [Description("Get or set whether a checkbox should be displayed on the item. Checkboxes can make it easy to select mutliple items.")]
    public bool ShowCheckbox { get => GetValue(ShowCheckboxProperty); set => SetValue(ShowCheckboxProperty, value); }

    /// <summary>The backing styled property for <see cref="ShowCheckbox"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> ShowCheckboxProperty
        = AvaloniaProperty.Register<SelectableItem, bool>(nameof(ShowCheckbox), false);


    /// <summary>
    /// Get or set the state of the checkbox. The checkbox is only shown if <see cref="ShowCheckbox"/> is set to true.
    /// </summary>
    [Category("Common")]
    [Description("Get or set the state of the checkbox. The checkbox is only shown if ShowCheckbox is set to true.")]
    public CheckState CheckboxState { get => GetValue(CheckboxStateProperty); set => SetValue(CheckboxStateProperty, value); }

    /// <summary>The backing styled property for <see cref="CheckboxState"/>. See the related property for details.</summary>
    public static readonly StyledProperty<CheckState> CheckboxStateProperty
        = AvaloniaProperty.Register<SelectableItem, CheckState>(nameof(CheckboxState), CheckState.Unchecked);


    /// <summary>
    /// Get or set if the checkbox is checked. The checkbox is only shown if <see cref="ShowCheckbox"/> is set to true.
    /// </summary>
    [Category("Common")]
    [Description("Get or set if the checkbox is checked. The checkbox is only shown if ShowCheckbox is set to true.")]
    public bool IsCheckboxChecked { get => GetValue(IsCheckboxCheckedProperty); set => SetValue(IsCheckboxCheckedProperty, value); }

    /// <summary>The backing styled property for <see cref="IsCheckboxChecked"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> IsCheckboxCheckedProperty
        = AvaloniaProperty.Register<SelectableItem, bool>(nameof(IsCheckboxChecked), false);

    /// <summary>
    /// Get or set if the checkbox's value should be changed if this control is selected (and vice-versa). By default, this value is <c>true</c>.
    /// </summary>
    /// <remarks>
    /// When <c>true</c>, changing the checkstate will also change whether this control is selected.
    /// When <c>false</c>, the checkstate can be changed without affecting whether this control is selected or not.
    /// </remarks>
    [Category("Common")]
    [Description("Get or set if the checkbox's value should be changed if this control is selected (and vice-versa). By default, this value is true.")]
    public bool SelectOnCheck { get => GetValue(SelectOnCheckProperty); set => SetValue(SelectOnCheckProperty, value); }

    /// <summary>The backing styled property for <see cref="SelectOnCheck"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> SelectOnCheckProperty
        = AvaloniaProperty.Register<SelectableItem, bool>(nameof(SelectOnCheck), true);


    /// <summary>
    /// Get or set the source for the image to show on the left side of the item.
    /// </summary>
    /// <remarks>
    /// If this is updated to a value other than null, then <c>ShowImage</c> is automatically set to <c>true</c> to display the image
    /// (unless <c>AutoShowImageOnSourceSet</c> is set to false).
    /// </remarks>
    [Category("Common")]
    [Description("Get or set the source for the image to show on the left side of the item.")]
    public IImage? ImageSource { get => GetValue(ImageSourceProperty); set => SetValue(ImageSourceProperty, value); }

    /// <summary>The backing styled property for <see cref="ImageSource"/>. See the related property for details.</summary>
    public static readonly StyledProperty<IImage?> ImageSourceProperty
        = AvaloniaProperty.Register<SelectableItem, IImage?>(nameof(ImageSource), null);


    /// <summary>
    /// Get or set whether to display an image on the left side of the item. Set the image via the <c>ImageSource</c> property.
    /// </summary>
    [Category("Common")]
    [Description("Get or set whether to display an image on the left side of the item. Set the image via the ImageSource property.")]
    public bool ShowImage { get => GetValue(ShowImageProperty); set => SetValue(ShowImageProperty, value); }

    /// <summary>The backing styled property for <see cref="ShowImage"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> ShowImageProperty
        = AvaloniaProperty.Register<SelectableItem, bool>(nameof(ShowImage), false);


    /// <summary>
    /// Get or set the width to afford to the image. By default, the width is set to 16, but larger images will require the width to be set higher.
    /// </summary>
    [Category("Appearance")]
    [Description("Get or set the width to afford to the image. By default, the width is set to 16, but larger images will require the width to be set higher.")]
    public double ImageWidth { get => GetValue(ImageWidthProperty); set => SetValue(ImageWidthProperty, value); }

    /// <summary>The backing styled property for <see cref="ImageWidth"/>. See the related property for details.</summary>
    public static readonly StyledProperty<double> ImageWidthProperty
        = AvaloniaProperty.Register<SelectableItem, double>(nameof(ImageWidth), 16.0);

    #endregion

    #region Text Editing Functionality

    bool _isCurrentlyEditingText = false;

    /// <summary>
    /// Get if this control is currently in text edit mode.
    /// </summary>
    /// <remarks>
    /// To activate text edit mode, either set <see cref="AllowTextEditing"/> is set to true to make the text editable by clicking on it, 
    /// or call the <see cref="DisplayEditText"/> method.
    /// </remarks>
    [ReadOnly(true)]
    public bool IsCurrentlyEditingText 
    { 
        get => _isCurrentlyEditingText; 
        private set => SetAndRaise(IsCurrentlyEditingTextProperty, ref _isCurrentlyEditingText, value);
    }

    /// <summary>The backing direct property for <see cref="IsCurrentlyEditingText"/>. See the related property for details.</summary>
    public static readonly DirectProperty<SelectableItem, bool> IsCurrentlyEditingTextProperty
        = AvaloniaProperty.RegisterDirect<SelectableItem, bool>(nameof(IsCurrentlyEditingText), (s) => s.IsCurrentlyEditingText, unsetValue: false);


    /// <summary>
    /// Display the text editing view to the user. This is the same as the user clicking on the text while <c>AllowTextEditing</c> is set to true.
    /// </summary>
    /// <remarks>This method will activate the text editing view even if <c>AllowTextEditing</c> is set to false.</remarks>
    public void DisplayEditText()
    {
        if (lblText == null || txtText == null) return;
        if (!IsCurrentlyEditingText)
        {
            txtText.Text = lblText.Text;
        }

        txtText.IsVisible = true;
        lblText.IsVisible = false;
        txtText.Focus();

        IsCurrentlyEditingText = true;
    }

    /// <summary>
    /// Confirm the user's edit to the text, as changed via the text editing view. Also exits the text editing view. 
    /// This can only be called when in the text editing view (see <see cref="IsCurrentlyEditingText"/>).
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if this item is not in the text editing view.</exception>
    public void ConfirmEdit()
    {
        if (lblText == null || txtText == null) return;
        if (IsCurrentlyEditingText)
        {
            string old = lblText.Text ?? "";
            lblText.Text = txtText.Text;

            txtText.IsVisible = false;
            lblText.IsVisible = true;
            IsCurrentlyEditingText = false;

            //RoutedPropertyChangedEventArgs<string> re = new RoutedPropertyChangedEventArgs<string>(old, lblText.Text, TextChangedEvent);
            //RaiseEvent(re);
        }
        else
        {
            throw new InvalidOperationException("This item is not in the text editing view.");
        }
    }

    /// <summary>
    /// Cancel the user's edit to the text and exits the text editing view (if in the view). This can be called at any time.
    /// </summary>
    public void CancelEdit()
    {
        if (lblText == null || txtText == null) return;
        txtText.IsVisible = false;
        lblText.IsVisible = true;
        IsCurrentlyEditingText = false;
    }

    private void lblText_Click(object? sender, RoutedEventArgs e)
    {
        if (AllowTextEditing)
        {
            DisplayEditText();
        }
    }

    private void txtText_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ConfirmEdit();
        }
        else if (e.Key == Key.Escape)
        {
            CancelEdit();
        }
    }

    #endregion

    #region Click / Selection Handling

    #region Routed Events

    /// <summary>
    /// The backing value for the <see cref="Click"/> event. See the related event for more details.
    /// </summary>
    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<SelectableItem, RoutedEventArgs>(nameof(Click), RoutingStrategies.Bubble);

    /// <summary>
    /// Raised when the user clicks on the control via a mouse click or via the keyboard.
    /// </summary>
    public event EventHandler<RoutedEventArgs> Click
    {
        add { AddHandler(ClickEvent, value); }
        remove { RemoveHandler(ClickEvent, value); }
    }

    /// <summary>
    /// The backing value for the <see cref="RightClick"/> event. See the related event for more details.
    /// </summary>
    public static readonly RoutedEvent<RoutedEventArgs> RightClickEvent = 
        RoutedEvent.Register<SelectableItem, RoutedEventArgs>(nameof(RightClick), RoutingStrategies.Bubble);

    /// <summary>
    /// Raised when the user right-clicks on the control via a mouse click or via the keyboard.
    /// </summary>
    public event EventHandler<RoutedEventArgs> RightClick
    {
        add { AddHandler(RightClickEvent, value); }
        remove { RemoveHandler(RightClickEvent, value); }
    }

    /// <summary>
    /// Defines the <see cref="IsSelectedChanged"/> event.
    /// </summary>
    public static readonly RoutedEvent<ItemSelectionChangedEventArgs> IsSelectedChangedEvent =
        RoutedEvent.Register<SelectableItem, ItemSelectionChangedEventArgs>(nameof(IsSelectedChanged), RoutingStrategies.Bubble);

    /// <summary>
    /// Raised when the <see cref="IsSelected"/> property changes.
    /// </summary>
    public event EventHandler<ItemSelectionChangedEventArgs> IsSelectedChanged
    {
        add { AddHandler(IsSelectedChangedEvent, value); }
        remove { RemoveHandler(IsSelectedChangedEvent, value); }
    }

    /// <summary>
    /// Defines the <see cref="CanSelectChanged"/> event.
    /// </summary>
    public static readonly RoutedEvent<RoutedEventArgs> CanSelectChangedEvent =
        RoutedEvent.Register<SelectableItem, RoutedEventArgs>(nameof(CanSelectChanged), RoutingStrategies.Bubble);

    /// <summary>
    /// Raised when the user right-clicks on the button, via a mouse click or via the keyboard.
    /// </summary>
    public event EventHandler<RoutedEventArgs> CanSelectChanged
    {
        add { AddHandler(CanSelectChangedEvent, value); }
        remove { RemoveHandler(CanSelectChangedEvent, value); }
    }

    #endregion

    #region Selection Properties

    bool sel = false;

    /// <summary>
    /// Gets or sets whether this control is selected. Use <c>SelectOnClick</c> to disable selecting this control via UI.
    /// </summary>
    public bool IsSelected
    {
        get
        {
            return sel;
        }
        set
        {
            SetIsSelectedWithSource(value, SelectionChangeTrigger.CodeUnknown);
        }
    }

    /// <summary>
    /// Set the <see cref="IsSelected"/> value of this control, while also defining how the selection was changed.
    /// </summary>
    /// <param name="value">The value to set <see cref="IsSelected"/> to.</param>
    /// <param name="triggerMethod">The source or method used to trigger the change in selection.</param>
    /// <param name="triggerSource">The object that triggered the change.</param>
    /// <remarks>If <see cref="CanSelect"/> is set to <c>false</c>, then nothing will occur (silent fail).</remarks>
    public void SetIsSelectedWithSource(bool value, SelectionChangeTrigger triggerMethod, object? triggerSource = null)
    {
        if (CanSelect)
        {
            bool curVal = sel;
            SetAndRaise(IsSelectedProperty, ref sel, value);
            //PseudoClasses.Set(pcSel, value);

            if (curVal != sel)
            {
                ItemSelectionChangedEventArgs e = new ItemSelectionChangedEventArgs(IsSelectedChangedEvent, curVal, sel, triggerMethod, triggerSource);
                RaiseEvent(e);
            }
        }
    }

    // TODO: change these properties to be directly owned by SelectableItem instead of FlatButton; more logical ownership

    /// <summary>The backing direct property for <see cref="IsSelected"/>. See the related property for details.</summary>
    public static readonly DirectProperty<SelectableItem, bool> IsSelectedProperty
        = FlatButton.IsSelectedProperty.AddOwner<SelectableItem>((s) => s.IsSelected, (s, v) => s.IsSelected = v, unsetValue: false);


    /// <summary>
    /// Gets or sets whether the button should change its IsSelected property when a click is performed. With this enabled, this allows the button to take on the functionality of a ToggleButton.
    /// </summary>
    /// <remarks>
    /// While SelectOnClick is true, the button will toggle between <see cref="IsSelected"/> being true and false (similar to a ToggleButton). A selected button will, by default, have some visual
    /// differences to help make it look distinct from unselected buttons. The button's Click event will still be raised while this property is set to <c>true</c>, but the event occurs after the
    /// IsSelected property has already changed. While you could use the Click event to check when the button's IsSelected property is changed, it is better to use the IsSelectedChanged event,
    /// in case of situations where IsSelected is changed via methods other than clicking, such as programmatically or via WPF binding.
    /// </remarks>
    public bool SelectOnClick { get => GetValue(SelectOnClickProperty); set => SetValue(SelectOnClickProperty, value); }

    /// <summary>The backing styled property for <see cref="SelectOnClick"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> SelectOnClickProperty
        = FlatButton.SelectOnClickProperty.AddOwner<SelectableItem>(new StyledPropertyMetadata<bool>(true));

    /// <summary>
    /// Get or set if this control can be selected.
    /// </summary>
    /// <remarks>
    /// If this is set to <c>false</c>, then this control cannot be selected via any method - even programmatically. Setting this to <c>false</c> will also deselect this control, 
    /// if currently selected. For more fine-tuned control, you can use <see cref="SelectOnClick"/> to limit how the user can select this control, 
    /// while still being able to change the selection status via <see cref="IsSelected"/>.
    /// </remarks>
    public bool CanSelect { get => GetValue(CanSelectProperty); set => SetValue(CanSelectProperty, value); }

    /// <summary>The backing styled property for <see cref="CanSelect"/>. See the related property for details.</summary>
    public static readonly StyledProperty<bool> CanSelectProperty
        = FlatButton.CanSelectProperty.AddOwner<SelectableItem>(new StyledPropertyMetadata<bool>(true));


    private void OnCanSelectChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (((bool?)e.NewValue ?? true) == false)
        {
            if (IsSelected)
            {
                SetIsSelectedWithSource(false, SelectionChangeTrigger.DisableSelecting, this);
            }
        }

        RoutedEventArgs cre = new RoutedEventArgs(CanSelectChangedEvent, this);
        RaiseEvent(cre);
    }

    #endregion

    #region Press State Properties

    private bool _isPressed = false;
    private bool _isRightPressed = false;
    private bool _isPressedByKey = false;

    /// <summary>
    /// The backing styled property for <see cref="ClickMode"/>. See the related property for details.
    /// </summary>
    public static readonly StyledProperty<ClickMode> ClickModeProperty
        = AvaloniaProperty.Register<SelectableItem, ClickMode>(nameof(ClickMode), ClickMode.Release);

    /// <summary>
    /// The backing direct property for <see cref="IsPressed"/>. See the related property for details.
    /// </summary>
    public static readonly DirectProperty<SelectableItem, bool> IsPressedProperty
        = AvaloniaProperty.RegisterDirect<SelectableItem, bool>(nameof(IsPressed), (si) => si.IsPressed, unsetValue: false);

    /// <summary>
    /// The backing direct property for <see cref="IsRightPressed"/>. See the related property for details.
    /// </summary>
    public static readonly DirectProperty<SelectableItem, bool> IsRightPressedProperty
        = AvaloniaProperty.RegisterDirect<SelectableItem, bool>(nameof(IsRightPressed), (si) => si.IsRightPressed, unsetValue: false);

    /// <summary>
    /// The backing direct property for <see cref="IsPressedByKey"/>. See the related proeprty for details.
    /// </summary>
    public static readonly DirectProperty<SelectableItem, bool> IsPressedByKeyProperty
        = AvaloniaProperty.RegisterDirect<SelectableItem, bool>(nameof(IsPressedByKey), (si) => si.IsPressedByKey, unsetValue: false);

    /// <summary>
    /// Gets or sets a value indicating how this button should react to clicks.
    /// </summary>
    public ClickMode ClickMode
    {
        get => GetValue(ClickModeProperty);
        set => SetValue(ClickModeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this button is currently being pressed down via the primary input.
    /// For being pressed by a key press, refer to <see cref="IsPressedByKey"/>.
    /// </summary>
    /// <remarks>
    /// Primary input includes the left mouse button, or a touch occurring with a pen on a tablet or a finger/stylus on a touchpad.
    /// </remarks>
    public bool IsPressed
    {
        get => _isPressed;
        private set => SetAndRaise(IsPressedProperty, ref _isPressed, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this button is currently being pressed down via the secondary input.
    /// </summary>
    /// <remarks>
    /// Secondary input primarily refers to the right mouse button, but other inputs could apply (such as holding a pen immediately above a tablet).
    /// </remarks>
    public bool IsRightPressed
    {
        get => _isRightPressed;
        private set => SetAndRaise(IsRightPressedProperty, ref _isRightPressed, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this button is currently being pressed down via the Enter or Space keys being held down.
    /// For being pressed by other inputs (e.g., mouse, touch, pen), see <see cref="IsPressed"/>.
    /// </summary>
    public bool IsPressedByKey
    {
        get => _isPressedByKey;
        private set => SetAndRaise(IsPressedProperty, ref _isPressedByKey, value);
    }

    #endregion

    #region Event Handlers

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        var pointerProperties = e.GetCurrentPoint(this).Properties;

        if (pointerProperties.IsRightButtonPressed)
        {
            RegisterRightPress();
            // e.Handled = true; // don't want to override base right-clicking functionality
        }
        else if (pointerProperties.IsLeftButtonPressed)
        {
            RegisterPress();
            e.Handled = true;
        }
    }

    void RegisterPress()
    {
        IsPressed = true;
        if (ClickMode == ClickMode.Press)
        {
            OnClick();
        }
    }

    void RegisterRightPress()
    {
        IsRightPressed = true;
        if (ClickMode == ClickMode.Press)
        {
            OnRightClick();
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        bool isInThis = this.GetVisualsAt(e.GetPosition(this)).Any(c => this == c || this.IsVisualAncestorOf(c));


        if (IsPressed && e.InitialPressMouseButton == MouseButton.Left)
        {
            IsPressed = false;

            if (ClickMode != ClickMode.Press && isInThis)
            {
                e.Handled = true;
                OnClick();
            }
        }
        else if (IsRightPressed && e.InitialPressMouseButton == MouseButton.Right)
        {
            IsRightPressed = false;

            if (ClickMode != ClickMode.Press && isInThis)
            {
                //e.Handled = true;
                OnRightClick();
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        IsPressed = false;
    }

#if AVALONIA11
    /// <inheritdoc/>
    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        IsPressed = false;
    }
#else
    /// <inheritdoc/>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);

        IsPressed = false;
    }
#endif


    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Enter || e.Key == Key.Space)
        {
            _isPressedByKey = true;

            if (ClickMode == ClickMode.Press)
            {
                OnClick();
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);

        if (_isPressedByKey && (e.Key == Key.Enter || e.Key == Key.Space))
        {
            if (ClickMode != ClickMode.Press)
            {
                OnClick();
            }
        }
        else if (e.Key == Key.Apps)
        {
            OnRightClick();
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        Highlight();
    }

    /// <inheritdoc/>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Unhighlight();
    }

    #endregion

    #region Base Click Functions

    /// <summary>
    /// Perform a click programmatically. This control responds the same way as if it was clicked by the user.
    /// </summary>
    public void DoClick()
    {
        OnClick();
    }

    /// <summary>
    /// Perform a click on this button, raising the <see cref="Click"/> event and causing any automatic actions like <see cref="SelectOnClick"/>.
    /// </summary>
    protected void OnClick()
    {
        if (SelectOnClick)
        {
            SetIsSelectedWithSource(!IsSelected, SelectionChangeTrigger.ControlClick, this);
        }

        //if (Command != null && Command.CanExecute(CommandParameter))
        //{
        //    Command.Execute(CommandParameter);
        //}

        RoutedEventArgs rre = new RoutedEventArgs(ClickEvent);
        RaiseEvent(rre);
    }

    /// <summary>
    /// Perform a right click on this button, raising the <see cref="RightClick"/> event.
    /// </summary>
    protected void OnRightClick()
    {
        RoutedEventArgs rre = new RoutedEventArgs(RightClickEvent);
        RaiseEvent(rre);
    }

    #endregion

    #region Highlighting

    private bool _highlighting = false;

    /// <summary>
    /// Get if this control is currently in a "highlight" state.
    /// <para/>
    /// Use <see cref="Highlight"/> and <see cref="Unhighlight"/> to change states.
    /// </summary>
    public bool Highlighting { get => _highlighting; private set => SetAndRaise(HighlightingProperty, ref _highlighting, value); }

    /// <summary>The backing direct property for <see cref="Highlighting"/>. See the related property for details.</summary>
    public static readonly DirectProperty<SelectableUserControl, bool> HighlightingProperty
        = AvaloniaProperty.RegisterDirect<SelectableUserControl, bool>(nameof(Highlighting), (s) => s.Highlighting, unsetValue: false);


    /// <summary>
    /// Change the control to a highlighted state, while it has focus or has the mouse or stylus over it.
    /// </summary>
    protected virtual void Highlight()
    {
        Highlighting = true;
    }

    /// <summary>
    /// Change the control to an unhighlighted state, when it no longer has focus or has the mouse or stylus over it.
    /// </summary>
    protected virtual void Unhighlight()
    {
        Highlighting = false;
    }

    #endregion

    #endregion

}
