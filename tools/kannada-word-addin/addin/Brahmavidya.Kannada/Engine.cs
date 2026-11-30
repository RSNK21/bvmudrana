using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Brahmavidya.Kannada;

public static class Engine
{
	private sealed class Tok
	{
		public char T;

		public string C;

		public string Vv;

		public string U;

		public string M;
	}

	private sealed class Syl
	{
		public char Kind;

		public string C;

		public string Vv;

		public string U;

		public string Mods = "";

		public List<string> Ottus = new List<string>();

		public bool Repha;

		public bool Nukta;

		public int Start;
	}

	public const string Version = "2026.11.30";

	private static readonly string[] V;

	private static readonly Dictionary<string, string> SIGN;

	private static readonly Dictionary<char, string> SIGN_TO_V;

	private static readonly Dictionary<string, string[]> FORMS;

	private static readonly Dictionary<string, string> SUB;

	private static readonly Dictionary<string, string> SUB_READ;

	private static readonly HashSet<string> SPACED_OTTU;

	private static readonly Dictionary<string, string> VOWEL_OUT;

	private static readonly Dictionary<string, string> ASPIRATE;

	private static readonly Dictionary<string, int> TAIL_LEN;

	private static readonly Dictionary<string, string> HEAD_STATE;

	private const string TAIL_CHARS = "ÁÃÄÅÆÇÈÊËøï";

	private static readonly Dictionary<string, Tok> TOK;

	private static readonly Dictionary<char, List<string>> INDEX;

	private const char ENG_START = '\ue110';

	private const char ENG_END = '\ue111';

	private static readonly HashSet<string> COMMON;

	private static readonly Regex WORD;

	private static string[] ASCII_KEYS;

	private static readonly Dictionary<char, char> A_SIGN;

	private static readonly Regex LEGACY_FONT;

	static Engine()
	{
		V = new string[14]
		{
			"dead", "a", "aa", "i", "ii", "u", "uu", "r", "e", "ee",
			"ai", "o", "oo", "au"
		};
		SIGN = new Dictionary<string, string>
		{
			{ "dead", "\u0ccd" },
			{ "a", "" },
			{ "aa", "\u0cbe" },
			{ "i", "\u0cbf" },
			{ "ii", "\u0cc0" },
			{ "u", "\u0cc1" },
			{ "uu", "\u0cc2" },
			{ "r", "\u0cc3" },
			{ "rr", "\u0cc4" },
			{ "e", "\u0cc6" },
			{ "ee", "\u0cc7" },
			{ "ai", "\u0cc8" },
			{ "o", "\u0cca" },
			{ "oo", "\u0ccb" },
			{ "au", "\u0ccc" }
		};
		SIGN_TO_V = new Dictionary<char, string>();
		FORMS = new Dictionary<string, string[]>();
		SUB = new Dictionary<string, string>();
		SUB_READ = new Dictionary<string, string>();
		SPACED_OTTU = new HashSet<string>();
		VOWEL_OUT = new Dictionary<string, string>();
		ASPIRATE = new Dictionary<string, string>
		{
			{ "ದ", "ಧ" },
			{ "ಡ", "ಢ" },
			{ "ಪ", "ಫ" },
			{ "ಬ", "ಭ" }
		};
		TAIL_LEN = new Dictionary<string, int>
		{
			{ "dead", 1 },
			{ "a", 0 },
			{ "aa", 1 },
			{ "i", 0 },
			{ "ii", 1 },
			{ "u", 1 },
			{ "uu", 1 },
			{ "r", 1 },
			{ "e", 0 },
			{ "ee", 1 },
			{ "ai", 1 },
			{ "o", 1 },
			{ "oo", 2 },
			{ "au", 1 }
		};
		HEAD_STATE = new Dictionary<string, string>
		{
			{ "dead", "a" },
			{ "aa", "a" },
			{ "ii", "i" },
			{ "u", "a" },
			{ "uu", "a" },
			{ "r", "a" },
			{ "ee", "e" },
			{ "ai", "e" },
			{ "o", "e" },
			{ "oo", "o" },
			{ "au", "a" }
		};
		TOK = new Dictionary<string, Tok>();
		INDEX = new Dictionary<char, List<string>>();
		COMMON = new HashSet<string>("a an as at be by do go he if in is it me my no of on or so to up us we am vs dr mr mrs ms st no pm etc ie eg".Split(new char[1] { ' ' }));
		WORD = new Regex("[A-Za-z][A-Za-z0-9]*(?:['’][A-Za-z]+)*");
		A_SIGN = new Dictionary<char, char>
		{
			{ '\u0cbe', 'ಆ' },
			{ '\u0cbf', 'ಇ' },
			{ '\u0cc0', 'ಈ' },
			{ '\u0cc1', 'ಉ' },
			{ '\u0cc2', 'ಊ' },
			{ '\u0cc3', 'ಋ' },
			{ '\u0cc6', 'ಎ' },
			{ '\u0cc7', 'ಏ' },
			{ '\u0cc8', 'ಐ' },
			{ '\u0cca', 'ಒ' },
			{ '\u0ccb', 'ಓ' },
			{ '\u0ccc', 'ಔ' }
		};
		LEGACY_FONT = new Regex("(^|[^a-z])(nudi|brh\\s*kan|baraha\\s*kan|brh\\s*kannada|baraha)", RegexOptions.IgnoreCase);
		foreach (KeyValuePair<string, string> item in SIGN)
		{
			if (item.Value.Length > 0 && item.Key != "dead")
			{
				SIGN_TO_V[item.Value[0]] = item.Key;
			}
		}
		string[][] series = Tables.Series;
		foreach (string[] array in series)
		{
			FORMS[array[0]] = array.Skip(1).ToArray();
		}
		string[][] sub = Tables.Sub;
		foreach (string[] array2 in sub)
		{
			SUB[array2[0]] = array2[1];
			SUB_READ[array2[1]] = array2[0];
		}
		SUB_READ["ç"] = "ರ";
		foreach (string value2 in SUB.Values)
		{
			if (value2 != "å" && value2 != "æ" && value2 != "ß" && value2 != "Ï")
			{
				SPACED_OTTU.Add(value2);
			}
		}
		string[][] vowelOut = Tables.VowelOut;
		foreach (string[] array3 in vowelOut)
		{
			VOWEL_OUT[array3[0]] = array3[1];
		}
		string[][] series2 = Tables.Series;
		foreach (string[] array4 in series2)
		{
			for (int num = 1; num < array4.Length; num++)
			{
				Put(array4[num], new Tok
				{
					T = 'C',
					C = array4[0],
					Vv = V[num - 1]
				});
			}
		}
		string[][] altForms = Tables.AltForms;
		foreach (string[] array5 in altForms)
		{
			Put(array5[2], new Tok
			{
				T = 'C',
				C = array5[0],
				Vv = array5[1]
			});
		}
		string[][] series3 = Tables.Series;
		foreach (string[] array6 in series3)
		{
			for (int num4 = 1; num4 < array6.Length; num4++)
			{
				string[] array7 = Split(array6[num4], V[num4 - 1]);
				if (array7[1].Length > 0 && array7[0].Length > 0)
				{
					Put(array7[0], new Tok
					{
						T = 'C',
						C = array6[0],
						Vv = HEAD_STATE[V[num4 - 1]]
					});
				}
			}
		}
		string[][] vowels = Tables.Vowels;
		foreach (string[] array8 in vowels)
		{
			Put(array8[0], new Tok
			{
				T = 'V',
				U = array8[1]
			});
		}
		foreach (KeyValuePair<string, string> item2 in SUB_READ)
		{
			Put(item2.Key, new Tok
			{
				T = 'O',
				C = item2.Value
			});
		}
		string text = "ÁÃÄÅÆÇÈÊËÂÉøñïðÀüs";
		for (int num6 = 0; num6 < text.Length; num6++)
		{
			char c = text[num6];
			Put(c.ToString(), new Tok
			{
				T = 'M',
				M = c.ToString()
			});
		}
		Put("A", new Tok
		{
			T = 'A',
			U = "\u0c82"
		});
		Put("B", new Tok
		{
			T = 'A',
			U = "\u0c83"
		});
		Put("„", new Tok
		{
			T = 'X',
			U = "ಽ"
		});
		Put(",,", new Tok
		{
			T = 'X',
			U = "ಽ"
		});
		Put("ó", new Tok
		{
			T = 'M',
			M = "ó"
		});
		string[] array9 = new string[10] { "ö", "÷", "i", "õ", "\u00ad", "\u200b", "\u200e", "\u200f", "\u2060", "\ufeff" };
		foreach (string k2 in array9)
		{
			Put(k2, new Tok
			{
				T = 'Z'
			});
		}
		foreach (string item3 in from x in TOK.Keys.Select((string k, int n) => new { k, n })
			orderby x.k.Length descending, x.n
			select x.k)
		{
			if (!INDEX.TryGetValue(item3[0], out var value))
			{
				value = (INDEX[item3[0]] = new List<string>());
			}
			value.Add(item3);
		}
		ASCII_KEYS = TOK.Keys.Where((string k) => Regex.IsMatch(k, "^[A-Za-z0-9]+$")).ToArray();
	}

	private static void Put(string k, Tok t)
	{
		if (!string.IsNullOrEmpty(k) && !TOK.ContainsKey(k))
		{
			TOK[k] = t;
		}
	}

	private static string[] Split(string form, string v)
	{
		TAIL_LEN.TryGetValue(v, out var value);
		if (value == 0 || form.Length < value)
		{
			return new string[2] { form, "" };
		}
		string text = form.Substring(form.Length - value);
		return text.All((char c) => "ÁÃÄÅÆÇÈÊËøï".IndexOf(c) >= 0) ? new string[2]
		{
			form.Substring(0, form.Length - value),
			text
		} : new string[2] { form, "" };
	}

	private static string SyllableText(Syl s)
	{
		if (s.Kind == 'V')
		{
			return s.U + s.Mods;
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (s.Repha)
		{
			stringBuilder.Append("ರ\u0ccd");
		}
		stringBuilder.Append(s.C);
		if (s.Nukta)
		{
			stringBuilder.Append('\u0cbc');
		}
		foreach (string ottu in s.Ottus)
		{
			stringBuilder.Append('\u0ccd').Append(ottu);
		}
		stringBuilder.Append((!(s.Vv == "dead")) ? SIGN[s.Vv] : "\u0ccd");
		return stringBuilder.Append(s.Mods).ToString();
	}

	private static bool Mark(Syl s, string m)
	{
		string vv = s.Vv;
		switch (m)
		{
		case "À":
			return true;
		case "s":
		case "ü":
		{
			if (ASPIRATE.TryGetValue(s.C, out var value))
			{
				s.C = value;
				return true;
			}
			return s.C == "ಧ" || s.C == "ಢ" || s.C == "ಫ" || s.C == "ಭ";
		}
		case "Á":
			if (vv == "a")
			{
				s.Vv = "aa";
				return true;
			}
			return vv == "aa";
		case "Â":
			if (vv == "a")
			{
				s.Vv = "i";
				return true;
			}
			return vv == "i";
		case "É":
			if (vv == "a")
			{
				s.Vv = "e";
				return true;
			}
			return vv == "e";
		case "Ã":
			switch (vv)
			{
			case "i":
				s.Vv = "ii";
				break;
			case "e":
				s.Vv = "ee";
				break;
			case "o":
				s.Vv = "oo";
				break;
			default:
				return false;
			}
			return true;
		case "Ä":
			if (s.C == "ವ")
			{
				switch (vv)
				{
				case "a":
				case "i":
				case "e":
					s.C = "ಮ";
					return true;
				}
			}
			switch (vv)
			{
			case "a":
				s.Vv = "u";
				return true;
			case "e":
			case "i":
				if (s.C == "ಯ" || s.C == "ಝ" || s.C == "ಮ")
				{
					return true;
				}
				break;
			}
			return false;
		case "Å":
			if (vv == "a")
			{
				s.Vv = "u";
				return true;
			}
			return false;
		case "Æ":
			if (vv == "a")
			{
				s.Vv = "uu";
				return true;
			}
			if (vv == "e")
			{
				if (s.C == "ವ")
				{
					s.C = "ಮ";
				}
				s.Vv = "o";
				return true;
			}
			return false;
		case "Ç":
			if (vv == "a")
			{
				s.Vv = "uu";
				return true;
			}
			if (vv == "e")
			{
				s.Vv = "o";
				return true;
			}
			return false;
		case "È":
		case "ø":
			if (vv == "a")
			{
				s.Vv = "r";
				return true;
			}
			return vv == "r";
		case "ñ":
			if (vv == "a" || vv == "r")
			{
				s.Vv = "rr";
				return true;
			}
			return false;
		case "Ê":
			if (vv == "e")
			{
				s.Vv = "ai";
				return true;
			}
			return false;
		case "Ë":
			if (vv == "a")
			{
				s.Vv = "au";
				return true;
			}
			return false;
		case "ï":
			s.Vv = "dead";
			return true;
		case "ð":
			s.Repha = true;
			return true;
		case "ó":
			s.Nukta = true;
			return true;
		default:
			return false;
		}
	}

	private static bool IsHi(char c)
	{
		return c >= '\u0080' && c <= 'ÿ';
	}

	public static Result ToUnicode(string input, Options opts = null)
	{
		opts = opts ?? new Options();
		string text = (input ?? "").Replace('μ', 'µ');
		if (!opts.Segments)
		{
			text = Regex.Replace(text.Normalize(NormalizationForm.FormC), "[\u00ad\u200b\u200e\u200f\u202a-\u202e\u2060\ufeff]", "");
		}
		if (opts.KeepEnglish && !opts.Segments)
		{
			text = ProtectEnglish(text);
		}
		List<Piece> outp = new List<Piece>();
		Result result = new Result();
		int at = 0;
		Syl syl = null;
		bool flag = false;
		bool flag2 = false;
		bool repha = false;
		bool prevDead = false;
		Action<string> action = delegate(string str)
		{
			outp.Add(new Piece
			{
				Position = at,
				Text = str
			});
		};
		Action action2 = delegate
		{
			if (syl != null)
			{
				outp.Add(new Piece
				{
					Position = syl.Start,
					Text = SyllableText(syl)
				});
				prevDead = syl.Kind == 'C' && syl.Vv == "dead" && syl.Mods.Length == 0;
				syl = null;
			}
		};
		int num = 0;
		while (num < text.Length)
		{
			at = num;
			char c = text[num];
			switch (c)
			{
			case '\ue110':
			case '\ue111':
				action2();
				flag2 = c == '\ue110';
				num++;
				prevDead = false;
				continue;
			case '$':
				action2();
				flag = !flag;
				num++;
				prevDead = false;
				continue;
			}
			if (flag || flag2)
			{
				action(c.ToString());
				num++;
				continue;
			}
			string text2 = null;
			if (INDEX.TryGetValue(c, out var value))
			{
				foreach (string item in value)
				{
					if (string.CompareOrdinal(text, num, item, 0, item.Length) == 0)
					{
						text2 = item;
						break;
					}
				}
			}
			Tok tok = ((text2 == null) ? null : TOK[text2]);
			if (tok == null)
			{
				action2();
				prevDead = false;
				if (c >= '0' && c <= '9' && opts.KannadaDigits)
				{
					action(((char)(3302 + (c - 48))).ToString());
				}
				else
				{
					action(c.ToString());
					if (IsHi(c))
					{
						result.Unknown.Add(new Unknown
						{
							Char = c.ToString(),
							Position = num
						});
					}
				}
				num++;
				continue;
			}
			num += text2.Length;
			if (tok.T == 'C')
			{
				bool flag3 = syl != null && syl.Kind == 'C' && syl.Vv == "dead" && syl.Mods.Length == 0;
				action2();
				if (flag3 || prevDead)
				{
					action("\u200c");
				}
				syl = new Syl
				{
					Kind = 'C',
					C = tok.C,
					Vv = tok.Vv,
					Repha = repha,
					Start = at
				};
				repha = false;
				prevDead = false;
			}
			else if (tok.T == 'V')
			{
				action2();
				prevDead = false;
				syl = new Syl
				{
					Kind = 'V',
					U = tok.U,
					Start = at
				};
			}
			else if (tok.T == 'O')
			{
				if (syl != null && syl.Kind == 'C' && syl.Mods.Length == 0)
				{
					syl.Ottus.Add(tok.C);
					continue;
				}
				action2();
				action("\u0ccd" + tok.C);
				result.Unknown.Add(new Unknown
				{
					Char = text2,
					Position = num - text2.Length
				});
			}
			else if (tok.T == 'M')
			{
				if ((syl == null || syl.Kind != 'C' || syl.Mods.Length != 0 || !Mark(syl, tok.M)) && (syl == null || syl.Kind != 'V' || !(tok.M == "À")))
				{
					if (tok.M == "ü" && syl == null)
					{
						repha = true;
					}
					else if (tok.M == "ð" && syl != null && syl.Kind == 'C')
					{
						syl.Repha = true;
					}
					else if (tok.M == "s")
					{
						action2();
						action(tok.M);
					}
					else if (syl == null || syl.Kind != 'C' || syl.Mods.Length <= 0 || !(tok.M == "Ã"))
					{
						action2();
						result.Unknown.Add(new Unknown
						{
							Char = text2,
							Position = num - text2.Length
						});
						action(text2);
					}
				}
			}
			else if (tok.T == 'A')
			{
				if (syl != null && (syl.Kind == 'V' || syl.Vv != "dead"))
				{
					syl.Mods += tok.U;
					continue;
				}
				action2();
				action(tok.U);
			}
			else if (tok.T == 'X')
			{
				action2();
				action(tok.U);
			}
		}
		action2();
		List<Piece> list = new List<Piece>();
		for (int i = 0; i < outp.Count; i++)
		{
			Piece piece = outp[i];
			if (!(piece.Text == "\u200c") || (i + 1 < outp.Count && outp[i + 1].Text.Length > 0 && IsConsChar(outp[i + 1].Text[0])))
			{
				list.Add(new Piece
				{
					Position = piece.Position,
					Text = piece.Text.Replace("\ue110", "").Replace("\ue111", "").Normalize(NormalizationForm.FormC)
				});
			}
		}
		result.Text = string.Concat(list.Select((Piece x) => x.Text));
		if (opts.Segments)
		{
			result.Pieces = list;
		}
		return result;
	}

	private static bool IsConsChar(char c)
	{
		return (c >= 'ಕ' && c <= 'ಹ') || c == 'ೞ';
	}

	private static string ProtectEnglish(string text)
	{
		string[] array = Regex.Split(text, "(\r?\n)");
		StringBuilder stringBuilder = new StringBuilder();
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			if (Regex.IsMatch(text2, "^\r?\n$") || !Regex.IsMatch(text2, "[A-Za-z]"))
			{
				stringBuilder.Append(text2);
				continue;
			}
			bool flag = !text2.Any(IsHi) && Regex.IsMatch(text2, "[a-z]{3,}");
			List<int[]> list = new List<int[]>();
			List<bool> list2 = new List<bool>();
			foreach (Match item2 in WORD.Matches(text2))
			{
				int index = item2.Index;
				int num = index + item2.Length;
				char c = ((index <= 0) ? ' ' : text2[index - 1]);
				char c2 = ((num >= text2.Length) ? ' ' : text2[num]);
				if (!IsHi(c) && !IsHi(c2))
				{
					string value = item2.Value;
					bool item = flag || COMMON.Contains(value.ToLowerInvariant()) || (value.Length >= 3 && Regex.IsMatch(value, "[aeiouy]") && Regex.IsMatch(value, "[a-z]{2}"));
					list.Add(new int[2] { index, num });
					list2.Add(item);
				}
			}
			Regex regex = new Regex("^[\\s,.;:()'\"&/-]*$");
			int num2 = 0;
			for (int j = 0; j < list.Count; j++)
			{
				if (list2[j] || (j > 0 && list2[j - 1] && regex.IsMatch(text2.Substring(list[j - 1][1], list[j][0] - list[j - 1][1]))) || (j + 1 < list.Count && list2[j + 1] && regex.IsMatch(text2.Substring(list[j][1], list[j + 1][0] - list[j][1]))))
				{
					stringBuilder.Append(text2, num2, list[j][0] - num2).Append('\ue110').Append(text2, list[j][0], list[j][1] - list[j][0])
						.Append('\ue111');
					num2 = list[j][1];
				}
			}
			stringBuilder.Append(text2.Substring(num2));
		}
		return stringBuilder.ToString();
	}

	private static bool IsC(char ch)
	{
		return (ch >= 'ಕ' && ch <= 'ಹ' && FORMS.ContainsKey(ch.ToString())) || ch == 'ೞ';
	}

	// Ottus in the order Karnataka typists stored them. A second ottu would sit on top of the
	// first, so it follows the spacer ö (ಲಕ್ಷ್ಮೀ = ®QëöäÃ); the low ra ç needs no room.
	// Same rules as BV Mudrana 0.10.1 and the brahmavidya.co.in converter (Nov 30 2026).
	private static string OttuBytes(List<string> list)
	{
		StringBuilder sb = new StringBuilder();
		for (int i = 0; i < list.Count; i++)
		{
			if (i == 0) { sb.Append(SUB[list[i]]); continue; }
			if (list[i] == "ರ") { sb.Append('ç'); continue; }
			sb.Append('ö').Append(SUB[list[i]]);
		}
		return sb.ToString();
	}

	// base with its vowel parts, every ottu, then ೃ / ೈ / the length mark, and the arkavattu ð last
	// (ನಿರ್ದೇಶಕ = ¤zÉÃð±ÀPÀ, ಕಾರ್ಯ = PÁAiÀÄð, ಸಂಸ್ಕೃತಿ = ¸ÀA¸ÀÌøw, ಕಪ್ಪು = PÀ¥ÀÅöà)
	private static string ClusterToLegacy(string c, List<string> ottus, string v, bool repha)
	{
		if (!FORMS.TryGetValue(c, out var forms)) return null;
		if (ottus.Any((string o) => !SUB.ContainsKey(o))) return null;
		if (v == "rr")
		{
			string t = ClusterToLegacy(c, ottus, "a", repha);
			if (t.EndsWith("ð")) t = t.Substring(0, t.Length - 1);
			return t + "ñ" + (repha ? "ð" : "");
		}
		string form = forms[Array.IndexOf(V, v)];
		string right = "";
		string head = form;
		if (form.Length > 0 && "ÈÊÃ".IndexOf(form[form.Length - 1]) >= 0)
		{
			right = form.Substring(form.Length - 1);
			head = form.Substring(0, form.Length - 1);
		}
		string ot = ottus.Count > 0 ? OttuBytes(ottus) : "";
		if (right == "È" && ot.Length > 0) right = "ø";
		string spacer = (ot.Length > 0 && v == "u" && (c == "ಪ" || c == "ಫ" || c == "ವ")) ? "ö" : "";
		return head + spacer + ot + right + (repha ? "ð" : "");
	}

	private static readonly Dictionary<char, string> LOOSE = new Dictionary<char, string>
	{
		{ '\u0ccd', "ï" }, { '\u0cbe', "Á" }, { '\u0cbf', "Â" }, { '\u0cc0', "ÂÃ" }, { '\u0cc1', "Ä" }, { '\u0cc2', "Æ" },
		{ '\u0cc3', "È" }, { '\u0cc4', "ÈÈ" }, { '\u0cc6', "É" }, { '\u0cc7', "ÉÃ" }, { '\u0cc8', "ÉÊ" }, { '\u0cca', "ÉÆ" },
		{ '\u0ccb', "ÉÆÃ" }, { '\u0ccc', "Ë" }, { '\u0cd5', "Ã" }, { '\u0cd6', "Ê" }
	};

	private static string ReplaceFirst(string s, string a, string b)
	{
		int num = s.IndexOf(a, StringComparison.Ordinal);
		return (num >= 0) ? (s.Substring(0, num) + b + s.Substring(num + a.Length)) : s;
	}

	public static Result ToAscii(string input, Options opts = null)
	{
		string input2 = Regex.Replace((input ?? "").Normalize(NormalizationForm.FormC), "[\u00ad\u200b\u200e\u200f\u2060\ufeff]", "").Replace('ऽ', 'ಽ');
		input2 = Regex.Replace(input2, "ಅ([\u0cbe\u0cbf\u0cc0\u0cc1\u0cc2\u0cc3\u0cc6\u0cc7\u0cc8\u0cca\u0ccb\u0ccc])", (Match m) => A_SIGN[m.Groups[1].Value[0]].ToString());
		StringBuilder stringBuilder = new StringBuilder();
		Result result = new Result();
		int num = 0;
		while (num < input2.Length)
		{
			char c = input2[num];
			if (IsC(c))
			{
				int num2 = num;
				List<string> list = new List<string>();
				list.Add(c.ToString());
				List<string> list2 = list;
				int i = num + 1;
				bool flag = false;
				bool flag2 = false;
				bool flag3 = false;
				if (i < input2.Length && input2[i] == '\u0cbc')
				{
					flag = true;
					i++;
				}
				if (c == 'ರ' && i + 1 < input2.Length && input2[i] == '\u200d' && input2[i + 1] == '\u0ccd')
				{
					flag2 = true;
					i++;
				}
				while (i < input2.Length && input2[i] == '\u0ccd')
				{
					int num3 = i + 1;
					if (num3 < input2.Length && input2[num3] == '\u200d')
					{
						num3++;
					}
					if (num3 < input2.Length && IsC(input2[num3]))
					{
						list2.Add(input2[num3].ToString());
						i = num3 + 1;
						if (i < input2.Length && input2[i] == '\u0cbc')
						{
							i++;
						}
						continue;
					}
					flag3 = true;
					i++;
					if (i < input2.Length && (input2[i] == '\u200c' || input2[i] == '\u200d'))
					{
						i++;
					}
					break;
				}
				string v = ((!flag3) ? "a" : "dead");
				if (!flag3 && i < input2.Length && SIGN_TO_V.ContainsKey(input2[i]))
				{
					v = SIGN_TO_V[input2[i]];
					i++;
				}
				StringBuilder stringBuilder2 = new StringBuilder();
				for (; i < input2.Length && (input2[i] == '\u0c82' || input2[i] == '\u0c83'); i++)
				{
					stringBuilder2.Append((input2[i] != '\u0c82') ? 'B' : 'A');
				}
				bool flag4 = list2[0] == "ರ" && list2.Count > 1 && !flag2;
				string c2 = ((!flag4) ? list2[0] : list2[1]);
				List<string> ottus = list2.Skip((!flag4) ? 1 : 2).ToList();
				string text = ClusterToLegacy(c2, ottus, v, flag4);
				if (text == null)
				{
					stringBuilder.Append(input2, num2, i - num2);
					result.Unknown.Add(new Unknown
					{
						Char = input2.Substring(num2, i - num2),
						Position = num2
					});
				}
				else
				{
					stringBuilder.Append(text).Append((!flag) ? "" : "ó").Append((object?)stringBuilder2);
				}
				num = i;
				continue;
			}
			if (VOWEL_OUT.TryGetValue(c.ToString(), out var value))
			{
				int j = num + 1;
				StringBuilder stringBuilder3 = new StringBuilder();
				for (; j < input2.Length && (input2[j] == '\u0c82' || input2[j] == '\u0c83'); j++)
				{
					stringBuilder3.Append((input2[j] != '\u0c82') ? 'B' : 'A');
				}
				stringBuilder.Append(value).Append((object?)stringBuilder3);
				num = j;
				continue;
			}
			switch (c)
			{
			case '\u0c82':
				stringBuilder.Append('A');
				num++;
				continue;
			case '\u0c83':
				stringBuilder.Append('B');
				num++;
				continue;
			case 'ಽ':
				stringBuilder.Append('„');
				num++;
				continue;
			case '೦':
			case '೧':
			case '೨':
			case '೩':
			case '೪':
			case '೫':
			case '೬':
			case '೭':
			case '೮':
			case '೯':
				stringBuilder.Append((char)(48 + (c - 3302)));
				num++;
				continue;
			}
			if (c == '\u200c' || c == '\u200d')
			{
				num++;
				continue;
			}
			// a vowel sign or halant with no letter of its own: write its glyph, never leave Unicode behind
			if (LOOSE.TryGetValue(c, out var loose))
			{
				result.Unknown.Add(new Unknown { Char = c.ToString(), Position = num });
				stringBuilder.Append(loose);
				num++;
				continue;
			}
			if (c >= 'ಀ' && c <= '\u0cff')
			{
				result.Unknown.Add(new Unknown
				{
					Char = c.ToString(),
					Position = num
				});
			}
			stringBuilder.Append(c);
			num++;
		}
		result.Text = stringBuilder.ToString();
		return result;
	}

	public static bool HasKannada(string s)
	{
		string text = s ?? "";
		foreach (char c in text)
		{
			if (c >= 'ಀ' && c <= '\u0cff')
			{
				return true;
			}
		}
		return false;
	}

	public static bool HasLegacyBytes(string s)
	{
		string text = s ?? "";
		foreach (char c in text)
		{
			if (IsHi(c) || c == '„')
			{
				return true;
			}
		}
		return false;
	}

	public static bool IsLegacyFont(string name)
	{
		return !string.IsNullOrEmpty(name) && LEGACY_FONT.IsMatch(name) && name.IndexOf("uni", StringComparison.OrdinalIgnoreCase) < 0;
	}
}
