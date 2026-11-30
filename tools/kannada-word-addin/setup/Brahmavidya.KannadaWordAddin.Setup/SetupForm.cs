using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Brahmavidya.KannadaWordAddin.Setup;

internal sealed class SetupForm : Form
{
	private readonly Label status = new Label();

	public SetupForm(bool removeFirst)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Expected O, but got Unknown
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Expected O, but got Unknown
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Expected O, but got Unknown
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Expected O, but got Unknown
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Expected O, but got Unknown
		((Control)this).Text = "Brahmavidya Kannada Word Add-in 2.0";
		((Form)this).FormBorderStyle = (FormBorderStyle)3;
		((Form)this).MaximizeBox = false;
		((Form)this).MinimizeBox = false;
		((Form)this).StartPosition = (FormStartPosition)1;
		((ContainerControl)this).AutoScaleMode = (AutoScaleMode)2;
		((Form)this).ClientSize = new Size(520, 300);
		((Control)this).BackColor = Color.FromArgb(250, 237, 224);
		((Control)this).Font = new Font("Segoe UI", 10f);
		Label val = new Label();
		((Control)val).Text = "Brahmavidya Kannada Converter for Word";
		((Control)val).Font = new Font("Georgia", 15f, (FontStyle)1);
		((Control)val).ForeColor = Color.FromArgb(76, 53, 8);
		((Control)val).AutoSize = false;
		((Control)val).Bounds = new Rectangle(24, 18, 480, 34);
		Label val2 = val;
		val = new Label();
		((Control)val).Text = "Version 2.0 adds a Brahmavidya Kannada tab to Word's ribbon:\r\nNudi to Unicode, Unicode to Nudi, for the selection or the whole document.\r\nBold, italics, sizes, footnotes and pictures are kept. Works offline.\r\nInstalls for you only; no administrator rights needed.\r\nIt replaces version 1 if you have it.";
		((Control)val).AutoSize = false;
		((Control)val).Bounds = new Rectangle(24, 60, 480, 110);
		((Control)val).ForeColor = Color.FromArgb(58, 54, 49);
		Label val3 = val;
		((Control)status).AutoSize = false;
		((Control)status).Bounds = new Rectangle(24, 176, 480, 44);
		((Control)status).ForeColor = Color.FromArgb(119, 86, 34);
		((Control)status).Text = "Close Microsoft Word before installing or removing.";
		Button val4 = Button("Install", 24, Color.FromArgb(119, 86, 34), Color.White);
		Button val5 = Button("Remove", 146, Color.White, Color.FromArgb(58, 54, 49));
		Button val6 = Button("Check", 268, Color.White, Color.FromArgb(58, 54, 49));
		Button val7 = Button("Close", 390, Color.White, Color.FromArgb(58, 54, 49));
		((Control)val4).Click += delegate
		{
			Run(install: true);
		};
		((Control)val5).Click += delegate
		{
			Run(install: false);
		};
		((Control)val7).Click += delegate
		{
			((Form)this).Close();
		};
		((Control)val6).Click += delegate
		{
			ShowReport(Installer.Check());
		};
		((Control)this).Controls.AddRange((Control[])(object)new Control[7]
		{
			(Control)val2,
			(Control)val3,
			(Control)status,
			(Control)val4,
			(Control)val5,
			(Control)val6,
			(Control)val7
		});
		((Form)this).AcceptButton = (IButtonControl)(object)val4;
		((Form)this).CancelButton = (IButtonControl)(object)val7;
		if (removeFirst)
		{
			((Form)this).Shown += delegate
			{
				Run(install: false);
			};
		}
	}

	private Button Button(string text, int x, Color back, Color fore)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected O, but got Unknown
		Button val = new Button();
		((Control)val).Text = text;
		((Control)val).Bounds = new Rectangle(x, 236, 108, 40);
		((Control)val).BackColor = back;
		((Control)val).ForeColor = fore;
		((ButtonBase)val).FlatStyle = (FlatStyle)0;
		return val;
	}

	private void ShowReport(string text)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected O, but got Unknown
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Expected O, but got Unknown
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Expected O, but got Unknown
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Expected O, but got Unknown
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Expected O, but got Unknown
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		Form val = new Form();
		((Control)val).Text = "Brahmavidya add-in check";
		val.ClientSize = new Size(720, 520);
		val.StartPosition = (FormStartPosition)4;
		((Control)val).Font = new Font("Consolas", 9.5f);
		Form val2 = val;
		TextBox val3 = new TextBox();
		((TextBoxBase)val3).Multiline = true;
		((TextBoxBase)val3).ReadOnly = true;
		val3.ScrollBars = (ScrollBars)3;
		((TextBoxBase)val3).WordWrap = false;
		((Control)val3).Dock = (DockStyle)5;
		((Control)val3).Text = text;
		TextBox val4 = val3;
		Button val5 = new Button();
		((Control)val5).Text = "Copy report";
		((Control)val5).Dock = (DockStyle)2;
		((Control)val5).Height = 40;
		((Control)val5).Font = new Font("Segoe UI", 10f);
		Button copy = val5;
		((Control)copy).Click += delegate
		{
			try
			{
				Clipboard.SetText(text);
				((Control)copy).Text = "Copied. Paste it into the chat with Claude.";
			}
			catch
			{
			}
		};
		((Control)val2).Controls.Add((Control)(object)val4);
		((Control)val2).Controls.Add((Control)(object)copy);
		val2.ShowDialog((IWin32Window)(object)this);
	}

	private void Run(bool install)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		if (Process.GetProcessesByName("WINWORD").Length > 0)
		{
			MessageBox.Show((IWin32Window)(object)this, "Microsoft Word is open. Close every Word window, then try again.", ((Control)this).Text, (MessageBoxButtons)0, (MessageBoxIcon)48);
			return;
		}
		try
		{
			((Control)this).Cursor = Cursors.WaitCursor;
			if (install)
			{
				Installer.Install();
				bool flag = Installer.RegisterMachineElevated();
				((Control)status).Text = ((!flag) ? "Installed for you only (the Windows permission prompt was declined). If Word does not show the tab, press Install again and allow the prompt." : "Installed. Open Word and look for the Brahmavidya Kannada tab.");
				MessageBox.Show((IWin32Window)(object)this, ((Control)status).Text, ((Control)this).Text, (MessageBoxButtons)0, (MessageBoxIcon)64);
				return;
			}
			if (Installer.HasMachineEntries())
			{
				Installer.RemoveMachineEntriesElevated();
			}
			Installer.Uninstall();
			((Control)status).Text = "The add-in has been removed.";
			MessageBox.Show((IWin32Window)(object)this, ((Control)status).Text, ((Control)this).Text, (MessageBoxButtons)0, (MessageBoxIcon)64);
		}
		catch (Exception ex)
		{
			((Control)status).Text = ((!install) ? "Removal" : "Installation") + " failed: " + ex.Message;
			MessageBox.Show((IWin32Window)(object)this, ((Control)status).Text, ((Control)this).Text, (MessageBoxButtons)0, (MessageBoxIcon)16);
		}
		finally
		{
			((Control)this).Cursor = Cursors.Default;
		}
	}
}
