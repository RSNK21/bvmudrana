Brahmavidya Kannada Word Add-in 2.0.6
=====================================

Converts Kannada between Nudi / Baraha (legacy ASCII) and Unicode inside Microsoft Word.
Works offline. Windows 10 or 11, Word 2010 to Microsoft 365, 32-bit or 64-bit.

New in 2.0.6 (30 November 2026)
- "Unicode to Nudi" writes every syllable the way Karnataka typists stored it, so
  conjuncts draw correctly in the Nudi fonts: the repha in ಕಾರ್ಯ and ಸೂರ್ಯ, the length
  mark in ನಿರ್ದೇಶಕ, ಸಂಸ್ಕೃತಿ, ಪ್ರೋತ್ಸಾಹ, and a second ottu that no longer sits on the
  first (ಲಕ್ಷ್ಮೀ, ತತ್ತ್ವ) or collides with ಪು and ವು (ಕಪ್ಪು).
- No Unicode letter or vowel sign is ever left behind in the converted text.
- Same engine as the converter on brahmavidya.co.in and BV Mudrana 0.10.1.
- Installing over 2.0.5 keeps your settings.

Install
1. Close every Word window.
2. Double-click BV_Kannada_Word_AddIn.exe and press Install.
   Windows then asks once for permission to register the add-in for this computer;
   allow it (Microsoft 365 Word loads the add-in most reliably that way).
   If Windows shows "Windows protected your PC", choose More info, then Run anyway
   (the program is not commercially code-signed).
3. Open Word. A new tab, Brahmavidya Kannada, is on the ribbon.

Use
- Select text and press "Nudi to Unicode" or "Unicode to Nudi".
- Press with nothing selected to convert the whole document, including headers,
  footers, footnotes and text boxes. In a whole document only text set in a Nudi or
  Baraha font is converted, so English is never touched.
- Bold, italics, sizes, colours, footnotes, fields and pictures are kept.
- Choose the font for converted text from the two lists on the tab.
- Ctrl+Z undoes a conversion in one step.

If the tab does not appear
Run the same program and press Check. It tests the installation and shows a short
report; press Copy report and send it to Brahmavidya.

Remove
Run the same program and press Remove, or use: BV_Kannada_Word_AddIn.exe /uninstall

What's new in 2.0
- The new Brahmavidya conversion engine, the same one as on brahmavidya.co.in.
  Fixes stacked ottaksharas, arkavattu, the u-sign of pa, the vocalic-r sign after an ottu and more.
- Formatting is kept: conversion goes run by run instead of retyping the selection.
- Whole-document conversion, font choice, Kannada numerals option.

Brahmavidya, Mysuru . https://brahmavidya.co.in/kannada-ascii-to-unicode-converter/
