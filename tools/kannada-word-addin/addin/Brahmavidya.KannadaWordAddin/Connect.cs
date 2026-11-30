using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Brahmavidya.Kannada;
using Extensibility;
using Microsoft.Office.Core;
using Microsoft.Win32;

namespace Brahmavidya.KannadaWordAddin;

[ComVisible(true)]
[Guid("6E993E8A-63EF-4C9F-A9FC-37E5F31C99B4")]
[ProgId("Brahmavidya.KannadaWordAddin")]
[ClassInterface(ClassInterfaceType.AutoDual)]
public class Connect : IDTExtensibility2, IRibbonExtensibility
{
	private sealed class Stats
	{
		public int Runs;

		public int Chars;

		public HashSet<string> Unknown = new HashSet<string>();
	}

	private sealed class Leaf
	{
		public int A;

		public int B;

		public string Text;

		public string Font;

		public bool Legacy;

		public string NewText;
	}

	private const string Title = "Brahmavidya Kannada";

	private const string SettingsKey = "Software\\Brahmavidya\\KannadaWordAddin";

	private const double Undefined = 9999999.0;

	private static readonly string[] UnicodeFonts = new string[9] { "Nirmala UI", "Noto Sans Kannada", "Noto Serif Kannada", "Tunga", "Praja Unicode", "BV Matanga", "Kedage", "Mallige", "Arial Unicode MS" };

	private static readonly string[] LegacyFonts = new string[4] { "Nudi Akshar-01", "Nudi 01 e", "NUDI 05 e", "BRH Kannada" };

	private static readonly Regex KannadaRun = new Regex("[ಀ-\u0cff\u200c\u200d]+(?:[ \u00a0.,;:!?'\"()\\-–]+[ಀ-\u0cff\u200c\u200d]+)*");

	private object word;

	private object ribbon;

	private static string UnicodeFont => Setting("UnicodeFont", "Nirmala UI");

	private static string LegacyFont => Setting("LegacyFont", "Nudi Akshar-01");

	public Connect()
	{
		Log(string.Concat("created (", IntPtr.Size * 8, "-bit process, .NET ", Environment.Version, ")"));
	}

	internal static void Log(string msg)
	{
		try
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Brahmavidya", "KannadaWordAddin");
			Directory.CreateDirectory(text);
			string text2 = Path.Combine(text, "addin.log");
			if (File.Exists(text2) && new FileInfo(text2).Length > 64000)
			{
				File.Delete(text2);
			}
			File.AppendAllText(text2, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine);
		}
		catch
		{
		}
	}

	public void OnConnection(object Application, ext_ConnectMode ConnectMode, object AddInInst, [In][MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom)
	{
		word = Application;
		Log(string.Concat("connected to Word (mode ", ConnectMode, ")"));
	}

	public void OnDisconnection(ext_DisconnectMode RemoveMode, [In][MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom)
	{
		word = null;
		ribbon = null;
	}

	public void OnAddInsUpdate([In][MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom)
	{
	}

	public void OnStartupComplete([In][MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom)
	{
	}

	public void OnBeginShutdown([In][MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_VARIANT)] ref Array custom)
	{
	}

	public string GetCustomUI(string RibbonID)
	{
		Log("ribbon requested: " + RibbonID);
		return "<customUI xmlns='http://schemas.microsoft.com/office/2009/07/customui' onLoad='OnRibbonLoad'>\n  <ribbon><tabs><tab id='BrahmavidyaKannadaTab' label='Brahmavidya Kannada'>\n    <group id='bvConvert' label='Convert'>\n      <button id='bvToUnicode' label='Nudi to Unicode' size='large' imageMso='ReviewAcceptChange' onAction='OnConvert'\n        screentip='Nudi / Baraha to Unicode'\n        supertip='Converts the selected text. With nothing selected, offers to convert every Nudi and Baraha passage in the document, including headers, footers, footnotes and text boxes. Formatting is kept.'/>\n      <button id='bvToLegacy' label='Unicode to Nudi' size='large' imageMso='ReviewRejectChange' onAction='OnConvert'\n        screentip='Unicode to Nudi / Baraha'\n        supertip='Converts the Unicode Kannada in the selection, or in the whole document when nothing is selected, and sets it in the Nudi font chosen here. English is left alone.'/>\n    </group>\n    <group id='bvFonts' label='Fonts for converted text'>\n      <dropDown id='bvUnicodeFont' label='Unicode' sizeString='Noto Serif Kannada WW' getItemCount='GetItemCount' getItemLabel='GetItemLabel' getSelectedItemIndex='GetSelectedItemIndex' onAction='OnFontChosen'/>\n      <dropDown id='bvLegacyFont' label='Nudi' sizeString='Noto Serif Kannada WW' getItemCount='GetItemCount' getItemLabel='GetItemLabel' getSelectedItemIndex='GetSelectedItemIndex' onAction='OnFontChosen'/>\n      <checkBox id='bvDigits' label='Kannada numerals (&#x0CE7;&#x0CE8;&#x0CE9;)' getPressed='GetPressed' onAction='OnChecked'\n        supertip='When converting to Unicode, write 0 to 9 as Kannada numerals.'/>\n    </group>\n    <group id='bvAbout' label='Brahmavidya'>\n      <button id='bvSite' label='Online converter' size='large' imageMso='WebPagePreview' onAction='OnOpenSite'\n        supertip='Opens brahmavidya.co.in, where whole Word, Excel and PowerPoint files can be converted in the browser.'/>\n      <button id='bvInfo' label='About' size='large' imageMso='Info' onAction='OnAbout'/>\n    </group>\n  </tab></tabs></ribbon>\n</customUI>";
	}

	public void OnRibbonLoad(object ribbonUI)
	{
		ribbon = ribbonUI;
		Log("ribbon loaded");
	}

	private static string Id(object control)
	{
		try
		{
			return (string)((dynamic)control).Id;
		}
		catch
		{
			return "";
		}
	}

	public int GetItemCount(object control)
	{
		return (!(Id(control) == "bvUnicodeFont")) ? LegacyFonts.Length : UnicodeFonts.Length;
	}

	public string GetItemLabel(object control, int index)
	{
		string[] array = ((!(Id(control) == "bvUnicodeFont")) ? LegacyFonts : UnicodeFonts);
		return (index < 0 || index >= array.Length) ? "" : array[index];
	}

	public int GetSelectedItemIndex(object control)
	{
		bool flag = Id(control) == "bvUnicodeFont";
		int num = Array.IndexOf((!flag) ? LegacyFonts : UnicodeFonts, (!flag) ? LegacyFont : UnicodeFont);
		return (num >= 0) ? num : 0;
	}

	public void OnFontChosen(object control, string selectedId, int selectedIndex)
	{
		if (Id(control) == "bvUnicodeFont")
		{
			Save("UnicodeFont", UnicodeFonts[Math.Max(0, selectedIndex)]);
		}
		else
		{
			Save("LegacyFont", LegacyFonts[Math.Max(0, selectedIndex)]);
		}
	}

	public bool GetPressed(object control)
	{
		return Setting("KannadaDigits", "0") == "1";
	}

	public void OnChecked(object control, bool pressed)
	{
		Save("KannadaDigits", (!pressed) ? "0" : "1");
	}

	public void OnOpenSite(object control)
	{
		try
		{
			Process.Start("https://brahmavidya.co.in/kannada-ascii-to-unicode-converter/");
		}
		catch
		{
		}
	}

	public void OnAbout(object control)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		MessageBox.Show("Brahmavidya Kannada Word Add-in 2.0.6\n\nConverts Kannada between Nudi / Baraha (legacy ASCII) and Unicode, offline, with the same engine as the converter on brahmavidya.co.in (engine 2026.11.30).\n\nSelect text and press a button, or press with nothing selected to convert the whole document. Formatting, footnotes, fields and pictures are kept. Undo (Ctrl+Z) reverses a conversion in one step.\n\nBrahmavidya, Mysuru", "Brahmavidya Kannada", (MessageBoxButtons)0, (MessageBoxIcon)64);
	}

	private static string Setting(string name, string fallback)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Brahmavidya\\KannadaWordAddin");
			string text = ((registryKey != null) ? (registryKey.GetValue(name) as string) : null);
			return (!string.IsNullOrEmpty(text)) ? text : fallback;
		}
		catch
		{
			return fallback;
		}
	}

	private static void Save(string name, string value)
	{
		try
		{
			using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Brahmavidya\\KannadaWordAddin");
			registryKey.SetValue(name, value);
		}
		catch
		{
		}
	}

	public void OnConvert(object control)
	{
		Convert(Id(control) == "bvToLegacy");
	}

	public void ConvertAsciiToUnicode(object control)
	{
		Convert(toLegacy: false);
	}

	public void ConvertUnicodeToAscii(object control)
	{
		Convert(toLegacy: true);
	}

	private void Convert(bool toLegacy)
	{
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ccd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fee: Unknown result type (might be due to invalid IL or missing references)
		//IL_1016: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0478: Unknown result type (might be due to invalid IL or missing references)
		//IL_047e: Invalid comparison between Unknown and I4
		if (word == null)
		{
			return;
		}
		dynamic val = word;
		dynamic val2;
		try
		{
			val2 = val.ActiveDocument;
		}
		catch
		{
			MessageBox.Show("Open a document first.", "Brahmavidya Kannada");
			return;
		}
		dynamic val3;
		if ((!((val3 = val2.ReadOnly == true) ? true : false)) ? (val3 | ((int)val2.ProtectionType != -1)) : val3)
		{
			MessageBox.Show("This document is protected or read-only, so it cannot be changed.", "Brahmavidya Kannada");
			return;
		}
		dynamic val4 = val.Selection;
		int num = val4.Start;
		int num2 = val4.End;
		bool flag = num2 <= num;
		if (flag)
		{
			string text = ((!toLegacy) ? "every Nudi and Baraha passage in this document to Unicode" : "all Unicode Kannada in this document to Nudi");
			if ((int)MessageBox.Show("Nothing is selected.\n\nConvert " + text + "?\nHeaders, footers, footnotes and text boxes are included. Undo reverses it in one step.", "Brahmavidya Kannada", (MessageBoxButtons)1, (MessageBoxIcon)32) != 1)
			{
				return;
			}
		}
		Stats stats = new Stats();
		bool flag2 = true;
		dynamic val5 = null;
		try
		{
			try
			{
				flag2 = val.ScreenUpdating;
				val.ScreenUpdating = false;
			}
			catch
			{
			}
			try
			{
				val5 = val.UndoRecord;
				val5.StartCustomRecord((!toLegacy) ? "Nudi to Unicode" : "Unicode to Nudi");
			}
			catch
			{
				val5 = null;
			}
			if (flag)
			{
				foreach (object item in val2.StoryRanges)
				{
					dynamic val6 = item;
					while (val6 != null)
					{
						ConvertSpan(val, val6, (int)val6.Start, (int)val6.End, toLegacy, true, stats);
						try
						{
							val6 = val6.NextStoryRange;
						}
						catch
						{
							val6 = null;
						}
					}
				}
			}
			else
			{
				dynamic val7 = val4.Range;
				int num3 = ConvertSpan(val, val7, num, num2, toLegacy, false, stats);
				try
				{
					dynamic val8 = val7.Duplicate;
					val8.SetRange(num, num3);
					val8.Select();
				}
				catch
				{
				}
			}
		}
		catch (Exception ex)
		{
			Log("conversion failed: " + ex);
			Exception ex2 = ex;
			while (ex2.InnerException != null)
			{
				ex2 = ex2.InnerException;
			}
			MessageBox.Show("The conversion stopped part way: " + ex2.GetType().Name + ": " + ex2.Message + "\n\nUse Undo to go back. Details are in addin.log; Setup's Check button shows them.", "Brahmavidya Kannada", (MessageBoxButtons)0, (MessageBoxIcon)48);
		}
		finally
		{
			try
			{
				if (val5 != null)
				{
					val5.EndCustomRecord();
				}
			}
			catch
			{
			}
			try
			{
				val.ScreenUpdating = flag2;
				val.ScreenRefresh();
			}
			catch
			{
			}
		}
		string text2 = ((stats.Runs != 0) ? ("Converted " + stats.Chars.ToString("N0") + " characters in " + stats.Runs + " run" + ((stats.Runs != 1) ? "s" : "") + ".") : (toLegacy ? "No Unicode Kannada found." : ((!flag) ? "Nothing to convert in the selection." : "No text in a Nudi or Baraha font found. Select the text and try again to convert it whatever its font.")));
		try
		{
			val.StatusBar = "Brahmavidya Kannada: " + text2;
		}
		catch
		{
		}
		if (stats.Unknown.Count > 0)
		{
			MessageBox.Show(text2 + "\n\nThese characters had no Kannada match and were kept as they were:\n" + string.Join("  ", stats.Unknown.Take(20)) + "\n\nCheck the font of the original text.", "Brahmavidya Kannada", (MessageBoxButtons)0, (MessageBoxIcon)64);
		}
		else if (stats.Runs == 0 || flag)
		{
			MessageBox.Show(text2, "Brahmavidya Kannada", (MessageBoxButtons)0, (MessageBoxIcon)64);
		}
	}

	private int ConvertSpan(dynamic app, dynamic baseRange, int start, int end, bool toLegacy, bool wholeDocument, Stats stats)
	{
		Func<int, int, object> func = delegate(int a, int b)
		{
			dynamic val = baseRange.Duplicate;
			val.SetRange(a, b);
			return val;
		};
		List<int[]> list = new List<int[]>();
		foreach (dynamic item in ((dynamic)func(start, end)).Paragraphs)
		{
			int num = Math.Max(start, (int)item.Range.Start);
			int num2 = Math.Min(end, (int)item.Range.End);
			if (num2 > num)
			{
				list.Add(new int[2] { num, num2 });
			}
		}
		int num3 = 0;
		int num4 = 0;
		for (int num5 = list.Count - 1; num5 >= 0; num5--)
		{
			if (++num4 % 40 == 0)
			{
				try
				{
					app.StatusBar = "Brahmavidya Kannada: converting… " + 100 * num4 / list.Count + "%";
				}
				catch
				{
				}
				Application.DoEvents();
			}
			int a2 = list[num5][0];
			int b2 = list[num5][1];
			List<Leaf> list2 = new List<Leaf>();
			CollectLeaves(func, a2, b2, list2, 0);
			if (list2.Count != 0)
			{
				num3 += ((!toLegacy) ? ToUnicode(func, list2, wholeDocument, stats) : ToLegacy(func, list2, stats));
			}
		}
		return end + num3;
	}

	private static bool Special(char c)
	{
		return c < ' ' && c != '\t' && c != '\v';
	}

	private static double D(object o)
	{
		try
		{
			return System.Convert.ToDouble(o);
		}
		catch
		{
			return 9999999.0;
		}
	}

	private static void CollectLeaves(Func<int, int, dynamic> R, int a, int b, List<Leaf> outp, int depth)
	{
		if (b <= a)
		{
			return;
		}
		dynamic val = R(a, b);
		string text = ((string)val.Text) ?? "";
		bool flag = text.Length == b - a;
		bool flag2;
		if ((!(flag2 = flag && !text.Any(Special))) ? ((object)flag2) : (flag2 & Connect.Uniform(val)))
		{
			string text2 = "";
			try
			{
				text2 = ((string)val.Font.Name) ?? "";
			}
			catch
			{
			}
			outp.Add(new Leaf
			{
				A = a,
				B = b,
				Text = text,
				Font = text2,
				Legacy = Engine.IsLegacyFont(text2)
			});
		}
		else
		{
			if (b - a == 1 || depth > 40)
			{
				return;
			}
			int num = a + (b - a) / 2;
			if (flag)
			{
				int num2 = -1;
				for (int i = 0; i < (b - a) / 2; i++)
				{
					if (num2 >= 0)
					{
						break;
					}
					int[] array = new int[2]
					{
						num - a + i,
						num - a - i
					};
					foreach (int num3 in array)
					{
						if (num3 > 0 && num3 < text.Length && (Special(text[num3]) || Special(text[num3 - 1]) || text[num3 - 1] == ' '))
						{
							num2 = a + num3;
							break;
						}
					}
					if (i > 64)
					{
						break;
					}
				}
				if (num2 > a && num2 < b)
				{
					num = num2;
				}
			}
			CollectLeaves(R, a, num, outp, depth + 1);
			CollectLeaves(R, num, b, outp, depth + 1);
		}
	}

	private static bool Uniform(dynamic r)
	{
		try
		{
			dynamic val = r.Font;
			if (string.IsNullOrEmpty((string)val.Name))
			{
				return false;
			}
			object[] array = new object[9] { val.Size, val.Bold, val.Italic, val.Underline, val.Color, val.Superscript, val.Subscript, val.StrikeThrough, val.Hidden };
			foreach (object o in array)
			{
				if (D(o) == 9999999.0)
				{
					return false;
				}
			}
			if (Connect.D(r.HighlightColorIndex) == 9999999.0)
			{
				return false;
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void SetFont(dynamic r, string font, bool mirrorComplexScript)
	{
		dynamic val = r.Font;
		try
		{
			val.Name = font;
		}
		catch
		{
		}
		try
		{
			val.NameAscii = font;
			val.NameOther = font;
		}
		catch
		{
		}
		try
		{
			val.NameBi = font;
		}
		catch
		{
		}
		if (mirrorComplexScript)
		{
			try
			{
				val.SizeBi = val.Size;
			}
			catch
			{
			}
			try
			{
				val.BoldBi = val.Bold;
			}
			catch
			{
			}
			try
			{
				val.ItalicBi = val.Italic;
			}
			catch
			{
			}
		}
	}

	private int ToUnicode(Func<int, int, dynamic> R, List<Leaf> leaves, bool wholeDocument, Stats stats)
	{
		Options options = new Options();
		options.KeepEnglish = false;
		options.Segments = true;
		options.KannadaDigits = Setting("KannadaDigits", "0") == "1";
		Options options2 = options;
		int num = 0;
		while (num < leaves.Count)
		{
			if (!leaves[num].Legacy)
			{
				num++;
				continue;
			}
			int i;
			for (i = num + 1; i < leaves.Count && leaves[i].Legacy && leaves[i].A == leaves[i - 1].B; i++)
			{
			}
			List<Leaf> range = leaves.GetRange(num, i - num);
			List<int> list = new List<int>();
			StringBuilder stringBuilder = new StringBuilder();
			foreach (Leaf item in range)
			{
				list.Add(stringBuilder.Length);
				stringBuilder.Append(item.Text);
			}
			Result result = Engine.ToUnicode(stringBuilder.ToString(), options2);
			foreach (Unknown item2 in result.Unknown)
			{
				stats.Unknown.Add(item2.Char);
			}
			List<StringBuilder> list2 = range.Select((Leaf _) => new StringBuilder()).ToList();
			int j = 0;
			foreach (Piece piece in result.Pieces)
			{
				for (; j + 1 < range.Count && piece.Position >= list[j + 1]; j++)
				{
				}
				list2[j].Append(piece.Text);
			}
			for (int k = 0; k < range.Count; k++)
			{
				range[k].NewText = list2[k].ToString();
			}
			num = i;
		}
		if (!wholeDocument)
		{
			foreach (Leaf item3 in leaves.Where((Leaf x) => (!x.Legacy && Engine.HasLegacyBytes(x.Text)) || (!x.Legacy && !Engine.HasKannada(x.Text) && Regex.IsMatch(x.Text, "[A-Za-z]"))))
			{
				Result result2 = Engine.ToUnicode(item3.Text, new Options
				{
					KeepEnglish = true,
					KannadaDigits = options2.KannadaDigits
				});
				if (!Engine.HasKannada(result2.Text) || !(result2.Text != item3.Text))
				{
					continue;
				}
				item3.NewText = result2.Text;
				foreach (Unknown item4 in result2.Unknown)
				{
					stats.Unknown.Add(item4.Char);
				}
			}
		}
		int num2 = 0;
		string unicodeFont = UnicodeFont;
		for (int num3 = leaves.Count - 1; num3 >= 0; num3--)
		{
			Leaf leaf = leaves[num3];
			if (leaf.NewText != null && !(leaf.NewText == leaf.Text))
			{
				dynamic val = R(leaf.A, leaf.B);
				val.Text = leaf.NewText;
				int length = leaf.NewText.Length;
				if (leaf.Legacy)
				{
					SetFont((dynamic)R(leaf.A, leaf.A + length), unicodeFont, true);
				}
				else
				{
					foreach (Match item5 in KannadaRun.Matches(leaf.NewText))
					{
						SetFont((dynamic)R(leaf.A + item5.Index, leaf.A + item5.Index + item5.Length), unicodeFont, true);
					}
				}
				num2 += length - (leaf.B - leaf.A);
				stats.Runs++;
				stats.Chars += leaf.B - leaf.A;
			}
		}
		return num2;
	}

	private int ToLegacy(Func<int, int, dynamic> R, List<Leaf> leaves, Stats stats)
	{
		List<Leaf> list = new List<Leaf>();
		foreach (Leaf leaf3 in leaves)
		{
			Leaf leaf = ((list.Count <= 0) ? null : list[list.Count - 1]);
			if (leaf != null && leaf.B == leaf3.A && leaf3.Text.Length > 0 && leaf.Text.Length > 0 && (IsDependent(leaf3.Text[0]) || leaf.Text[leaf.Text.Length - 1] == '\u0ccd' || leaf.Text[leaf.Text.Length - 1] == '\u200d'))
			{
				leaf.B = leaf3.B;
				leaf.Text += leaf3.Text;
				continue;
			}
			list.Add(new Leaf
			{
				A = leaf3.A,
				B = leaf3.B,
				Text = leaf3.Text,
				Font = leaf3.Font,
				Legacy = leaf3.Legacy
			});
		}
		int num = 0;
		string legacyFont = LegacyFont;
		for (int num2 = list.Count - 1; num2 >= 0; num2--)
		{
			Leaf leaf2 = list[num2];
			if (Engine.HasKannada(leaf2.Text))
			{
				StringBuilder stringBuilder = new StringBuilder();
				List<int[]> list2 = new List<int[]>();
				int num3 = 0;
				foreach (Match item in KannadaRun.Matches(leaf2.Text))
				{
					stringBuilder.Append(leaf2.Text, num3, item.Index - num3);
					Result result = Engine.ToAscii(item.Value);
					foreach (Unknown item2 in result.Unknown)
					{
						stats.Unknown.Add(item2.Char);
					}
					list2.Add(new int[2]
					{
						stringBuilder.Length,
						result.Text.Length
					});
					stringBuilder.Append(result.Text);
					num3 = item.Index + item.Length;
				}
				stringBuilder.Append(leaf2.Text.Substring(num3));
				string text = stringBuilder.ToString();
				dynamic val = R(leaf2.A, leaf2.B);
				val.Text = text;
				foreach (int[] item3 in list2)
				{
					if (item3[1] > 0)
					{
						SetFont((dynamic)R(leaf2.A + item3[0], leaf2.A + item3[0] + item3[1]), legacyFont, false);
					}
				}
				num += text.Length - (leaf2.B - leaf2.A);
				stats.Runs++;
				stats.Chars += leaf2.B - leaf2.A;
			}
		}
		return num;
	}

	private static bool IsDependent(char c)
	{
		return (c >= '\u0cbc' && c <= '\u0cd6' && c != 'ಽ') || c == '\u0c82' || c == '\u0c83' || c == '\u200c' || c == '\u200d';
	}
}
