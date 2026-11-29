using System.Windows.Controls;

namespace RoCheck.UI.Views;

public partial class WelcomeView : UserControl
{
    public WelcomeView()
    {
        InitializeComponent();
        UpdateAdminHintVisibility();
    }

    private void UpdateAdminHintVisibility()
    {
        if (IsRunningAsAdmin())
        {
            AdminHintBorder.Visibility = System.Windows.Visibility.Collapsed;
        }
    }

    private static bool IsRunningAsAdmin()
    {
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
}
