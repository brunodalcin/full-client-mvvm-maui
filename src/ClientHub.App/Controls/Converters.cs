using System.Globalization;
using ClientHub.Contracts;

namespace ClientHub.App.Controls;

/// <summary>Badge colours. All of them keep white text readable (at least 4.5:1).</summary>
public sealed class StatusColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        ClientStatus.Lead or FollowUpState.Pending => Color.FromArgb("#1D4ED8"),
        ClientStatus.Active or FollowUpState.Completed => Color.FromArgb("#15803D"),
        FollowUpState.Overdue => Color.FromArgb("#B42318"),
        _ => Color.FromArgb("#5B6870"),
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class IsNotNullConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
