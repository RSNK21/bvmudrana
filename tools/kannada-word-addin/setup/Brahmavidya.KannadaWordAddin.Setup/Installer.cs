using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Xml;
using Microsoft.Win32;

namespace Brahmavidya.KannadaWordAddin.Setup;

internal static class Installer
{
	private const string Clsid = "{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}";

	private const string ProgId = "Brahmavidya.KannadaWordAddin";

	private const string ClassName = "Brahmavidya.KannadaWordAddin.Connect";

	private const string AssemblyName = "Brahmavidya.KannadaWordAddin, Version=1.2.0.0, Culture=neutral, PublicKeyToken=null";

	private const string DllName = "Brahmavidya.KannadaWordAddin.dll";

	private const string FontFile = "NUDI01.TTF";

	private const string FontValue = "Nudi Akshar-01 (TrueType)";

	private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Brahmavidya", "KannadaWordAddin");

	[DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
	private static extern int AddFontResourceEx(string name, uint fl, IntPtr res);

	[DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
	private static extern bool RemoveFontResourceEx(string name, uint fl, IntPtr res);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

	public static void Install()
	{
		Directory.CreateDirectory(Dir);
		string text = Path.Combine(Dir, "Brahmavidya.KannadaWordAddin.dll");
		string text2 = Path.Combine(Dir, "NUDI01.TTF");
		Extract("Brahmavidya.KannadaWordAddin.dll", text);
		RegistryView[] array = new RegistryView[2]
		{
			RegistryView.Registry64,
			RegistryView.Registry32
		};
		foreach (RegistryView view in array)
		{
			RegisterCom(view, text);
		}
		using (RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Office\\Word\\Addins\\Brahmavidya.KannadaWordAddin"))
		{
			registryKey.SetValue("FriendlyName", "Brahmavidya Kannada Converter");
			registryKey.SetValue("Description", "Offline Nudi / Baraha and Unicode conversion for Kannada text");
			registryKey.SetValue("LoadBehavior", 3, RegistryValueKind.DWord);
			registryKey.SetValue("CommandLineSafe", 0, RegistryValueKind.DWord);
		}
		string[] array2 = new string[2] { "15.0", "16.0" };
		foreach (string text3 in array2)
		{
			using RegistryKey registryKey2 = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Office\\" + text3 + "\\Word\\Resiliency\\DoNotDisableAddinList");
			registryKey2.SetValue("Brahmavidya.KannadaWordAddin", 1, RegistryValueKind.DWord);
		}
		ClearDisabledMarks();
		if (!File.Exists(text2))
		{
			Extract("NUDI01.TTF", text2);
		}
		using (RegistryKey registryKey3 = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows NT\\CurrentVersion\\Fonts"))
		{
			if (registryKey3.GetValue("Nudi Akshar-01 (TrueType)") == null && !SystemFontInstalled())
			{
				registryKey3.SetValue("Nudi Akshar-01 (TrueType)", text2);
			}
		}
		try
		{
			AddFontResourceEx(text2, 0u, IntPtr.Zero);
			Broadcast();
		}
		catch
		{
		}
	}

	private static void ClearDisabledMarks()
	{
		string[] array = new string[2] { "15.0", "16.0" };
		foreach (string text in array)
		{
			string[] array2 = new string[2] { "DisabledItems", "CrashingAddinList" };
			foreach (string text2 in array2)
			{
				try
				{
					using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Office\\" + text + "\\Word\\Resiliency\\" + text2, writable: true);
					if (registryKey == null)
					{
						continue;
					}
					string[] valueNames = registryKey.GetValueNames();
					foreach (string text3 in valueNames)
					{
						object value = registryKey.GetValue(text3);
						string text4 = ((!(value is byte[])) ? Convert.ToString(value) : Encoding.Unicode.GetString((byte[])value));
						if ((text4 ?? "").IndexOf("brahmavidya", StringComparison.OrdinalIgnoreCase) >= 0 || text3.IndexOf("brahmavidya", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							registryKey.DeleteValue(text3, throwOnMissingValue: false);
						}
					}
				}
				catch
				{
				}
			}
		}
	}

	public static bool HasMachineEntries()
	{
		RegistryView[] array = new RegistryView[2]
		{
			RegistryView.Registry32,
			RegistryView.Registry64
		};
		foreach (RegistryView view in array)
		{
			try
			{
				using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
				using RegistryKey registryKey2 = registryKey.OpenSubKey("Software\\Classes\\CLSID\\{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}");
				if (registryKey2 != null)
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	public static void RemoveMachineEntries()
	{
		RegistryView[] array = new RegistryView[2]
		{
			RegistryView.Registry32,
			RegistryView.Registry64
		};
		foreach (RegistryView view in array)
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
			registryKey.DeleteSubKeyTree("Software\\Classes\\CLSID\\{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}", throwOnMissingSubKey: false);
			registryKey.DeleteSubKeyTree("Software\\Classes\\Brahmavidya.KannadaWordAddin", throwOnMissingSubKey: false);
			registryKey.DeleteSubKeyTree("Software\\Classes\\Record\\{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}", throwOnMissingSubKey: false);
			try
			{
				registryKey.DeleteSubKeyTree("Software\\Microsoft\\Office\\Word\\Addins\\Brahmavidya.KannadaWordAddin", throwOnMissingSubKey: false);
			}
			catch
			{
			}
		}
	}

	public static bool RegisterMachineElevated()
	{
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "/registermachine");
			processStartInfo.Verb = "runas";
			processStartInfo.UseShellExecute = true;
			Process process = Process.Start(processStartInfo);
			process.WaitForExit();
			return process.ExitCode == 0;
		}
		catch
		{
			return false;
		}
	}

	public static int RegisterMachine(bool unregister)
	{
		string text = Path.Combine(Dir, "Brahmavidya.KannadaWordAddin.dll");
		if (!unregister)
		{
			RemoveMachineEntries();
		}
		string folderPath = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
		int num = 0;
		int num2 = 0;
		string[] array = new string[2] { "Microsoft.NET\\Framework\\v4.0.30319\\RegAsm.exe", "Microsoft.NET\\Framework64\\v4.0.30319\\RegAsm.exe" };
		foreach (string path in array)
		{
			string text2 = Path.Combine(folderPath, path);
			if (!File.Exists(text2))
			{
				continue;
			}
			num2++;
			ProcessStartInfo processStartInfo = new ProcessStartInfo(text2, "\"" + text + "\" /nologo /silent " + ((!unregister) ? "/codebase" : "/unregister"));
			processStartInfo.UseShellExecute = false;
			processStartInfo.CreateNoWindow = true;
			ProcessStartInfo startInfo = processStartInfo;
			using Process process = Process.Start(startInfo);
			process.WaitForExit(60000);
			if (process.ExitCode != 0)
			{
				num++;
			}
		}
		if (unregister)
		{
			RemoveMachineEntries();
		}
		return (num2 <= 0 || num >= num2) ? 1 : 0;
	}

	public static bool RemoveMachineEntriesElevated()
	{
		try
		{
			ProcessStartInfo processStartInfo = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location, "/cleanmachine");
			processStartInfo.Verb = "runas";
			processStartInfo.UseShellExecute = true;
			Process process = Process.Start(processStartInfo);
			process.WaitForExit();
			return process.ExitCode == 0 && !HasMachineEntries();
		}
		catch
		{
			return false;
		}
	}

	public static string Check()
	{
		//IL_0735: Unknown result type (might be due to invalid IL or missing references)
		//IL_073c: Expected O, but got Unknown
		StringBuilder r = new StringBuilder();
		Action<string> action = delegate(string x)
		{
			r.AppendLine(x);
		};
		action("Brahmavidya Kannada Word Add-in check, setup " + FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location).FileVersion + ", " + DateTime.Now);
		action(string.Concat("Windows ", Environment.OSVersion.Version, (!Environment.Is64BitOperatingSystem) ? " 32-bit" : " 64-bit", ", this check runs ", IntPtr.Size * 8, "-bit, .NET ", Environment.Version));
		try
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey("SOFTWARE\\Microsoft\\Office\\ClickToRun\\Configuration");
			action("Office Click-to-Run platform: " + ((registryKey != null) ? string.Concat(registryKey.GetValue("Platform"), ", version ", registryKey.GetValue("VersionToReport")) : "(not Click-to-Run)"));
		}
		catch (Exception ex)
		{
			action("Office platform: " + ex.Message);
		}
		string text = Path.Combine(Dir, "Brahmavidya.KannadaWordAddin.dll");
		action("DLL: " + text + ((!File.Exists(text)) ? "  (MISSING)" : ("  (present, " + FileVersionInfo.GetVersionInfo(text).FileVersion + ")")));
		RegistryView[] array = new RegistryView[2]
		{
			RegistryView.Registry32,
			RegistryView.Registry64
		};
		foreach (RegistryView registryView in array)
		{
			try
			{
				using (RegistryKey registryKey2 = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, registryView))
				{
					using RegistryKey registryKey3 = registryKey2.OpenSubKey("Software\\Classes\\CLSID\\{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}\\InprocServer32");
					action(string.Concat("HKCU CLSID (", registryView, "): ", (registryKey3 != null) ? string.Concat(registryKey3.GetValue(""), " | ", registryKey3.GetValue("Assembly"), " | ", registryKey3.GetValue("CodeBase")) : "missing"));
				}
				using RegistryKey registryKey4 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, registryView);
				using RegistryKey registryKey5 = registryKey4.OpenSubKey("Software\\Classes\\CLSID\\{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}\\InprocServer32");
				action(string.Concat("HKLM CLSID (", registryView, "): ", (registryKey5 != null) ? string.Concat(registryKey5.GetValue(""), " | ", registryKey5.GetValue("Assembly"), " | ", registryKey5.GetValue("CodeBase")) : "none"));
			}
			catch (Exception ex2)
			{
				action(string.Concat("registry ", registryView, ": ", ex2.Message));
			}
		}
		using (RegistryKey registryKey6 = Registry.CurrentUser.OpenSubKey("Software\\Classes\\Brahmavidya.KannadaWordAddin\\CLSID"))
		{
			action("ProgId -> " + ((registryKey6 != null) ? registryKey6.GetValue("") : "missing"));
		}
		using (RegistryKey registryKey7 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Office\\Word\\Addins\\Brahmavidya.KannadaWordAddin"))
		{
			action("Word Addins key: " + ((registryKey7 != null) ? ("LoadBehavior=" + registryKey7.GetValue("LoadBehavior")) : "missing"));
		}
		using (RegistryKey registryKey8 = Registry.LocalMachine.OpenSubKey("Software\\Microsoft\\Office\\Word\\Addins\\Brahmavidya.KannadaWordAddin"))
		{
			if (registryKey8 != null)
			{
				action("HKLM Word Addins key exists: LoadBehavior=" + registryKey8.GetValue("LoadBehavior"));
			}
		}
		string[] array2 = new string[2] { "DisabledItems", "CrashingAddinList" };
		foreach (string text2 in array2)
		{
			using RegistryKey registryKey9 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Office\\16.0\\Word\\Resiliency\\" + text2);
			if (registryKey9 == null)
			{
				continue;
			}
			string[] valueNames = registryKey9.GetValueNames();
			foreach (string text3 in valueNames)
			{
				object value = registryKey9.GetValue(text3);
				string text4 = ((!(value is byte[])) ? Convert.ToString(value) : Encoding.Unicode.GetString((byte[])value));
				if (text4.IndexOf("brahmavidya", StringComparison.OrdinalIgnoreCase) >= 0 || text3.IndexOf("brahmavidya", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					action("Word has it in Resiliency\\" + text2 + " (" + text3 + ")");
				}
			}
		}
		try
		{
			Type typeFromProgID = Type.GetTypeFromProgID("Brahmavidya.KannadaWordAddin", throwOnError: true);
			object obj = Activator.CreateInstance(typeFromProgID);
			action("Created through COM: " + obj.GetType().FullName + " from " + obj.GetType().Assembly.Location);
			IntPtr iUnknownForObject = Marshal.GetIUnknownForObject(obj);
			string[][] array3 = new string[3][]
			{
				new string[2] { "IDTExtensibility2", "B65AD801-ABAF-11D0-BB8B-00A0C90F2744" },
				new string[2] { "IRibbonExtensibility", "000C0396-0000-0000-C000-000000000046" },
				new string[2] { "IDispatch", "00020400-0000-0000-C000-000000000046" }
			};
			foreach (string[] array4 in array3)
			{
				Guid iid = new Guid(array4[1]);
				IntPtr ppv;
				int num = Marshal.QueryInterface(iUnknownForObject, ref iid, out ppv);
				action("  " + array4[0] + ": " + ((num != 0) ? ("FAILED 0x" + num.ToString("X8")) : "OK"));
				if (num == 0)
				{
					Marshal.Release(ppv);
				}
			}
			Marshal.Release(iUnknownForObject);
			string text5 = (string)obj.GetType().GetMethod("GetCustomUI").Invoke(obj, new object[1] { "Microsoft.Word.Document" });
			XmlDocument val = new XmlDocument();
			val.LoadXml(text5);
			action("  ribbon XML: OK (" + text5.Length + " chars)");
			try
			{
				Type type = obj.GetType().Assembly.GetType("Brahmavidya.Kannada.Engine");
				object obj2 = type.GetMethod("ToAscii").Invoke(null, new object[2] { "ಶ\u0ccdರ\u0cc0", null });
				action(string.Concat("  engine: OK (", obj2.GetType().GetField("Text").GetValue(obj2), ")"));
			}
			catch (Exception ex3)
			{
				Exception ex4 = ex3;
				while (ex4.InnerException != null)
				{
					ex4 = ex4.InnerException;
				}
				action("  ENGINE FAILED: " + ex4.GetType().FullName + ": " + ex4.Message);
				action(ex4.StackTrace);
			}
		}
		catch (Exception ex5)
		{
			action("LOADING FAILED: " + ex5.GetType().Name + ": " + ex5.Message + ((ex5.InnerException == null) ? "" : (" / " + ex5.InnerException.Message)));
		}
		string path = Path.Combine(Dir, "addin.log");
		action("");
		action("addin.log (what happened inside Word):");
		try
		{
			if (File.Exists(path))
			{
				string[] array5 = File.ReadAllLines(path);
				foreach (string item in array5.Skip(Math.Max(0, array5.Length - 25)))
				{
					action("  " + item);
				}
			}
			else
			{
				action("  (no log yet: Word has not created the add-in)");
			}
		}
		catch (Exception ex6)
		{
			action("  " + ex6.Message);
		}
		return r.ToString();
	}

	public static void Uninstall()
	{
		RegistryView[] array = new RegistryView[2]
		{
			RegistryView.Registry64,
			RegistryView.Registry32
		};
		foreach (RegistryView view in array)
		{
			using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view);
			registryKey.DeleteSubKeyTree("Software\\Classes\\CLSID\\{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}", throwOnMissingSubKey: false);
			registryKey.DeleteSubKeyTree("Software\\Classes\\Brahmavidya.KannadaWordAddin", throwOnMissingSubKey: false);
		}
		Registry.CurrentUser.DeleteSubKeyTree("Software\\Microsoft\\Office\\Word\\Addins\\Brahmavidya.KannadaWordAddin", throwOnMissingSubKey: false);
		string[] array2 = new string[2] { "15.0", "16.0" };
		foreach (string text in array2)
		{
			using RegistryKey registryKey2 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Office\\" + text + "\\Word\\Resiliency\\DoNotDisableAddinList", writable: true);
			registryKey2?.DeleteValue("Brahmavidya.KannadaWordAddin", throwOnMissingValue: false);
		}
		string text2 = Path.Combine(Dir, "NUDI01.TTF");
		using (RegistryKey registryKey3 = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows NT\\CurrentVersion\\Fonts", writable: true))
		{
			if (registryKey3 != null && string.Equals(registryKey3.GetValue("Nudi Akshar-01 (TrueType)") as string, text2, StringComparison.OrdinalIgnoreCase))
			{
				registryKey3.DeleteValue("Nudi Akshar-01 (TrueType)", throwOnMissingValue: false);
			}
		}
		try
		{
			RemoveFontResourceEx(text2, 0u, IntPtr.Zero);
			Broadcast();
		}
		catch
		{
		}
		try
		{
			if (Directory.Exists(Dir))
			{
				Directory.Delete(Dir, recursive: true);
			}
		}
		catch
		{
		}
	}

	private static void RegisterCom(RegistryView view, string dll)
	{
		using RegistryKey registryKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, view);
		registryKey.DeleteSubKeyTree("Software\\Classes\\CLSID\\{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}", throwOnMissingSubKey: false);
		using (RegistryKey registryKey2 = registryKey.CreateSubKey("Software\\Classes\\CLSID\\{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}"))
		{
			registryKey2.SetValue("", "Brahmavidya Kannada Word Add-in");
			using (RegistryKey registryKey3 = registryKey2.CreateSubKey("ProgId"))
			{
				registryKey3.SetValue("", "Brahmavidya.KannadaWordAddin");
			}
			using (RegistryKey k = registryKey2.CreateSubKey("InprocServer32"))
			{
				WriteCom(k, dll, server: true);
			}
			using (RegistryKey k2 = registryKey2.CreateSubKey("InprocServer32\\1.2.0.0"))
			{
				WriteCom(k2, dll, server: false);
			}
			using (registryKey2.CreateSubKey("Implemented Categories\\{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}"))
			{
			}
		}
		using RegistryKey registryKey5 = registryKey.CreateSubKey("Software\\Classes\\Brahmavidya.KannadaWordAddin");
		registryKey5.SetValue("", "Brahmavidya Kannada Word Add-in");
		using RegistryKey registryKey6 = registryKey5.CreateSubKey("CLSID");
		registryKey6.SetValue("", "{6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4}");
	}

	private static void WriteCom(RegistryKey k, string dll, bool server)
	{
		if (server)
		{
			k.SetValue("", "mscoree.dll");
			k.SetValue("ThreadingModel", "Both");
		}
		k.SetValue("Class", "Brahmavidya.KannadaWordAddin.Connect");
		k.SetValue("Assembly", "Brahmavidya.KannadaWordAddin, Version=1.2.0.0, Culture=neutral, PublicKeyToken=null");
		k.SetValue("RuntimeVersion", "v4.0.30319");
		k.SetValue("CodeBase", new Uri(dll).AbsoluteUri);
	}

	private static bool SystemFontInstalled()
	{
		using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("Software\\Microsoft\\Windows NT\\CurrentVersion\\Fonts");
		return registryKey != null && registryKey.GetValue("Nudi Akshar-01 (TrueType)") != null;
	}

	private static void Broadcast()
	{
		SendMessageTimeout((IntPtr)65535, 29u, IntPtr.Zero, null, 2u, 1000u, out var _);
	}

	private static void Extract(string resource, string path)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
		if (stream == null)
		{
			throw new InvalidOperationException("The installer is missing " + resource + ". Download it again.");
		}
		using FileStream destination = File.Create(path);
		stream.CopyTo(destination);
	}
}
