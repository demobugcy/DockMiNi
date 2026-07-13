using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace DockMini.Helpers;

public static class FileDialogHelper
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct OpenFileName
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        public string lpstrFilter;
        public string lpstrCustomFilter;
        public int nMaxCustFilter;
        public int nFilterIndex;
        public string lpstrFile;
        public int nMaxFile;
        public string lpstrFileTitle;
        public int nMaxFileTitle;
        public string lpstrInitialDir;
        public string lpstrTitle;
        public int Flags;
        public short nFileOffset;
        public short nFileExtension;
        public string lpstrDefExt;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public string lpTemplateName;
        public IntPtr pvReserved;
        public int dwReserved;
        public int flagsEx;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GetOpenFileName(ref OpenFileName ofn);

    private const int OFN_FILEMUSTEXIST = 0x00001000;
    private const int OFN_PATHMUSTEXIST = 0x00000800;
    private const int OFN_NOCHANGEDIR = 0x00000008;
    private const int OFN_HIDEREADONLY = 0x00000004;

    public static string? OpenFile(string filter, string title, string? initialDir = null)
    {
        try
        {
            var ofn = new OpenFileName();
            ofn.lStructSize = Marshal.SizeOf(ofn);
            ofn.hwndOwner = IntPtr.Zero;
            ofn.lpstrFilter = filter.Replace("|", "\0") + "\0";
            ofn.nFilterIndex = 1;
            ofn.lpstrFile = new string('\0', 260);
            ofn.nMaxFile = 260;
            ofn.lpstrTitle = title;
            ofn.Flags = OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR | OFN_HIDEREADONLY;

            if (!string.IsNullOrEmpty(initialDir) && Directory.Exists(initialDir))
            {
                ofn.lpstrInitialDir = initialDir;
            }

            bool result = GetOpenFileName(ref ofn);

            if (result && !string.IsNullOrEmpty(ofn.lpstrFile))
            {
                return ofn.lpstrFile.TrimEnd('\0');
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}
