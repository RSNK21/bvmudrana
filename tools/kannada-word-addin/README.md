# Brahmavidya Kannada Word Add-in (source)

The MS Word add-in offered on https://brahmavidya.co.in/kannada-ascii-to-unicode-converter/
(`BV_Kan_ascii2uni.zip`). Recovered from the 2.0.5 build and kept here so it can be rebuilt.

- `addin/`: the COM add-in DLL (`Brahmavidya.KannadaWordAddin.dll`, .NET Framework 4.0).
  `Brahmavidya.Kannada/Engine.cs` is the converter; its Unicode to Nudi rules match
  `renderer/js/bvkannada.js` and the website's `bv-legacy-converters.js`.
- `setup/`: `BV_Kannada_Word_AddIn.exe`, which carries the DLL and the NUDI01 font as resources
  and installs, checks or removes the add-in.

Build (any OS with the .NET 8 SDK):

```bash
cd addin && dotnet build -c Release
cp bin/Release/net40/Brahmavidya.KannadaWordAddin.dll ../setup/
cd ../setup && dotnet build -c Release   # bin/Release/net40/BV_Kannada_Word_AddIn.exe
```

Then zip the exe with `README.txt` as `BV_Kan_ascii2uni.zip`.
