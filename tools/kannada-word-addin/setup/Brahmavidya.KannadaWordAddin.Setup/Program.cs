using System;
using System.Windows.Forms;

namespace Brahmavidya.KannadaWordAddin.Setup;

internal static class Program
{
	[STAThread]
	private static void Main(string[] args)
	{
		Application.EnableVisualStyles();
		if (args.Length > 0 && args[0].Trim('-', '/').Equals("registermachine", StringComparison.OrdinalIgnoreCase))
		{
			try
			{
				Environment.Exit(Installer.RegisterMachine(unregister: false));
			}
			catch
			{
				Environment.Exit(1);
			}
		}
		if (args.Length > 0 && args[0].Trim('-', '/').Equals("unregistermachine", StringComparison.OrdinalIgnoreCase))
		{
			try
			{
				Environment.Exit(Installer.RegisterMachine(unregister: true));
			}
			catch
			{
				Environment.Exit(1);
			}
		}
		if (args.Length > 0 && args[0].Trim('-', '/').Equals("cleanmachine", StringComparison.OrdinalIgnoreCase))
		{
			try
			{
				Installer.RemoveMachineEntries();
				Environment.Exit(0);
			}
			catch
			{
				Environment.Exit(1);
			}
		}
		bool flag = args.Length > 0 && args[0].Trim('-', '/').Equals("uninstall", StringComparison.OrdinalIgnoreCase);
		if (flag && args.Length > 1 && args[1].Trim('-', '/').Equals("quiet", StringComparison.OrdinalIgnoreCase))
		{
			Installer.Uninstall();
		}
		else
		{
			Application.Run((Form)(object)new SetupForm(flag));
		}
	}
}
