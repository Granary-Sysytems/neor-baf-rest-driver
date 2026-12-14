# NEOR capture.exe (32-bit helper)

P/Invoke до `DevCapture.dll` (x86). 1С 64-bit не вантажить DLL напряму — лише запускає цей EXE.

- Дефолтна ціль у сирці: **2592×1944** (макс. реальний preview).
- Збірка: `csc /platform:x86 /out:capture.exe CaptureMain.cs` (на ПК з WDAC нові EXE можуть блокуватись — тоді використовуйте вже дозволений `capture.exe` і передавайте розмір аргументами).
- Аргументи: `capture.exe [out.jpg] [cutType] [warmupMs] [width] [height]`
