using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

// 32-bit helper for 1C/BAF: writes JPEG and exits 0 on success.
class CaptureMain
{
    const string Dll = "DevCapture.dll";

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetDllDirectory(string path);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern int GetDeviceCount();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern int GetResolutionCount(int index);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern int GetResolution(int index, ref int width, ref int height);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern int OpenDevice(int index, int width, int height, IntPtr hwnd, bool isDisplay);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern int CloseDevice();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr CaptureFromPreview(byte[] path, int isBarCode);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern void SetFormatType(int type);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern void SetJpgQuality(int val);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    static extern void SetCutType(int type);

    static int Main(string[] args)
    {
        // Usage: capture.exe [out.jpg] [cutType] [warmupMs] [width] [height]
        // Default: max advertised preview for this NEOR device = 2592x1944
        string outPath = args.Length > 0 ? args[0] : @"C:\NEOR\last-capture.jpg";
        int cutType = args.Length > 1 ? int.Parse(args[1]) : 0;
        int warmupMs = args.Length > 2 ? int.Parse(args[2]) : 2000;
        int preferW = args.Length > 3 ? int.Parse(args[3]) : 2592;
        int preferH = args.Length > 4 ? int.Parse(args[4]) : 1944;

        string dllDir = Path.Combine(@"C:\NEOR\WIN_SDK\DLL_SDK\dll");
        if (!Directory.Exists(dllDir))
        {
            Console.Error.WriteLine("ERR dll dir missing: " + dllDir);
            return 10;
        }
        SetDllDirectory(dllDir);
        Directory.SetCurrentDirectory(dllDir);

        try
        {
            int n = GetDeviceCount();
            Console.WriteLine("devices=" + n);
            if (n <= 0)
            {
                Console.Error.WriteLine("ERR no camera");
                return 3;
            }

            int w = preferW, h = preferH;
            int rc = GetResolutionCount(0);
            bool found = false;
            int bestW = 0, bestH = 0;
            for (int i = 0; i < rc; i++)
            {
                int tw = 0, th = 0;
                GetResolution(i, ref tw, ref th);
                if (tw * th > bestW * bestH) { bestW = tw; bestH = th; }
                if (tw == preferW && th == preferH) { w = tw; h = th; found = true; }
            }
            if (!found)
            {
                if (bestW > 0) { w = bestW; h = bestH; }
            }

            if (File.Exists(outPath)) File.Delete(outPath);
            string dir = Path.GetDirectoryName(Path.GetFullPath(outPath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            SetFormatType(0);
            try { SetJpgQuality(92); } catch { }

            int open = OpenDevice(0, w, h, IntPtr.Zero, false);
            Console.WriteLine("OpenDevice=" + open + " " + w + "x" + h);
            if (open != 0)
            {
                Console.Error.WriteLine("ERR OpenDevice " + open);
                return 5;
            }
            Thread.Sleep(Math.Max(500, warmupMs));

            SetCutType(cutType);
            Thread.Sleep(400);

            byte[] pathBytes = Encoding.Default.GetBytes(outPath + "\0");
            IntPtr p = CaptureFromPreview(pathBytes, 0);
            Console.WriteLine("CaptureFromPreview ptr=" + p);
            try { CloseDevice(); } catch { }

            if (!File.Exists(outPath) || new FileInfo(outPath).Length < 100)
            {
                Console.Error.WriteLine("ERR no output");
                return 4;
            }
            Console.WriteLine("OK " + outPath + " size=" + new FileInfo(outPath).Length);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ERR " + ex.GetType().Name + ": " + ex.Message);
            try { CloseDevice(); } catch { }
            return 2;
        }
    }
}
