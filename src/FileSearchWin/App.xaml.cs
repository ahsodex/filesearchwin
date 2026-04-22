namespace FileSearchWin;

public partial class App : System.Windows.Application
{
	protected override void OnStartup(System.Windows.StartupEventArgs e)
	{
		Services.ThemeService.ApplyAppTheme(this);
		base.OnStartup(e);
	}
}

