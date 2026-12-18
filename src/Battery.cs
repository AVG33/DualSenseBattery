using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Threading;
using System.Diagnostics;
using System.ComponentModel;

public sealed class Reading
{
    public readonly string Link, Status;
    public readonly int Percent, Raw;
    public bool Charging
    {
        get
        {
            return Raw >= 0 && (Raw >> 4) == 1;
        }
    }
    public bool Low
    {
        get
        {
            return Percent >= 0 && Percent < 20 && !Charging;
        }
    }
    public Reading(string link, string status, int percent = -1, int raw = -1)
    {
        Link = link;
        Status = status;
        Percent = percent;
        Raw = raw;
    }
    public string Summary
    {
        get
        {
            return "DualSense  " + (Percent < 0 ? "" : Percent + "%  ") + Status + (Link == "" ? "" : "  ·  " + Link);
        }
    }
    public static Reading Parse(byte[] data, int size, bool bluetooth)
    {
        if (size > data.Length || size < (bluetooth ? 78 : 64) || data[0] != (bluetooth ? 0x31 : 1))
            return null;
        string link = bluetooth ? "Bluetooth" : "USB";
        int raw = data[bluetooth ? 54 : 53], level = raw & 15, state = raw >> 4;
        if (state == 2)
            return new Reading(link, "Полностью заряжен", 100, raw);
        if (state == 10 || state == 11)
            return new Reading(link, "Зарядка приостановлена", -1, raw);
        if (state == 15)
            return new Reading(link, "Ошибка зарядки", -1, raw);
        if (state > 1 || level > 10)
            return new Reading(link, "Нет данных о заряде", -1, raw);
        return new Reading(link, state == 1 ? "Заряжается" : "Не заряжается", Math.Min(100, level * 10 + 5), raw);
    }
}

public static class Pad
{
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out int count, ref Guid guid, string id, int flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid guid, string id, IntPtr list, int count, int flags);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern SafeFileHandle CreateFile(string path, uint access, int share, IntPtr security, int mode, uint flags, IntPtr template);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr d);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr d);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr d, [Out] ushort[] caps);
    [DllImport("hid.dll", SetLastError = true)] static extern bool HidD_GetFeature(SafeFileHandle h, [In, Out] byte[] bytes, int size);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool ReadFile(SafeFileHandle h, IntPtr buffer, int size, IntPtr count, IntPtr ov);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool GetOverlappedResult(SafeFileHandle h, IntPtr ov, out int count, bool wait);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool CancelIoEx(SafeFileHandle h, IntPtr ov);
    static string[] Paths()
    {
        Guid guid;
        HidD_GetHidGuid(out guid);
        for (int i = 0; i < 3; i++)
        {
            int length;
            if (CM_Get_Device_Interface_List_SizeW(out length, ref guid, null, 0) != 0)
                break;
            IntPtr mem = Marshal.AllocHGlobal(length * 2);
            try
            {
                if (CM_Get_Device_Interface_ListW(ref guid, null, mem, length, 0) == 0)
                    return Marshal.PtrToStringUni(mem, length).Split(new char[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
            }
            finally { Marshal.FreeHGlobal(mem); }
        }
        throw new InvalidOperationException("Список устройств недоступен");
    }
    // Each sample uses a new shared read handle to avoid queued, stale reports.
    static int Read(SafeFileHandle h, byte[] buf)
    {
        using (ManualResetEvent done = new ManualResetEvent(false))
        {
            int bytes = IntPtr.Size * 3 + 8;
            IntPtr ov = Marshal.AllocHGlobal(bytes + buf.Length);
            try
            {
                Marshal.Copy(new byte[bytes], 0, ov, bytes);
                Marshal.WriteIntPtr(ov, bytes - IntPtr.Size, done.SafeWaitHandle.DangerousGetHandle());
                IntPtr dest = IntPtr.Add(ov, bytes);
                if (!ReadFile(h, dest, buf.Length, IntPtr.Zero, ov))
                {
                    if (Marshal.GetLastWin32Error() != 997)
                        throw new Win32Exception();
                    if (!done.WaitOne(650))
                        CancelIoEx(h, ov);
                }
                int read;
                if (!GetOverlappedResult(h, ov, out read, true))
                    throw new Win32Exception();
                Marshal.Copy(dest, buf, 0, read);
                return read;
            }
            finally { Marshal.FreeHGlobal(ov); }
        }
    }
    static Reading Sample(string path)
    {
        using (var h = CreateFile(path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero))
        {
            if (h.IsInvalid)
                throw new Win32Exception();
            IntPtr d;
            if (!HidD_GetPreparsedData(h, out d))
                throw new Win32Exception();
            ushort[] caps = new ushort[32];
            try
            {
                if (HidP_GetCaps(d, caps) != 0x110000 || caps[1] != 1 || (caps[0] != 5 && caps[0] != 4))
                    return null;
            }
            finally { HidD_FreePreparsedData(d); }
            bool bt = caps[2] == 78;
            if (!bt && caps[2] != 64)
                return null;
            byte[] data = new byte[caps[2]];
            Stopwatch timer = Stopwatch.StartNew();
            bool requested = false;
            do
            {
                int n = Read(h, data);
                Reading r = Reading.Parse(data, n, bt);
                if (r != null)
                    return r;
                // Simple Bluetooth reports lack battery state. Request calibration once to enable 0x31.
                if (bt && n > 0 && data[0] == 1 && !requested)
                {
                    requested = true;
                    byte[] feature = new byte[Math.Max(41, (int)caps[4])];
                    feature[0] = 5;
                    if (!HidD_GetFeature(h, feature, feature.Length) && feature.Length != 41)
                    {
                        feature[0] = 5;
                        HidD_GetFeature(h, feature, 41);
                    }
                }
            } while (timer.ElapsedMilliseconds < 650);
            return new Reading(bt ? "Bluetooth" : "USB", "Нет данных о заряде");
        }
    }
    public static Reading Poll()
    {
        Reading problem = null;
        foreach (string path in Paths())
        {
            string p = path.ToLowerInvariant();
            if (!(p.Contains("vid_054c") || p.Contains("vid&0002054c") || p.Contains("vid&0001054c")) ||
               !(p.Contains("pid_0ce6") || p.Contains("pid&0ce6") || p.Contains("pid_0df2") || p.Contains("pid&0df2")))
                continue;
            try
            {
                Reading r = Sample(path);
                if (r == null)
                    continue;
                if (r.Raw >= 0)
                    return r;
                problem = r;
            }
            catch (Win32Exception ex)
            {
                problem = new Reading("", ex.NativeErrorCode == 5 || ex.NativeErrorCode == 32 ? "Устройство занято" : "Нет ответа от геймпада");
                Console.WriteLine("HID: " + ex.NativeErrorCode);
            }
        }
        return problem ?? new Reading("", "Не подключён");
    }
}
