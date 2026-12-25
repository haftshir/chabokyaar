namespace Chabokyaar.UI.Views.Components;

public sealed class MoneyNumericBox : NumericInputBox
{
    static MoneyNumericBox()
    {
        UnitProperty.OverrideMetadata(typeof(MoneyNumericBox), new System.Windows.PropertyMetadata("ریال"));
        InputNameProperty.OverrideMetadata(typeof(MoneyNumericBox), new System.Windows.PropertyMetadata("مبلغ"));
        AllowFractionProperty.OverrideMetadata(typeof(MoneyNumericBox), new System.Windows.PropertyMetadata(false));
    }
}
