using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace DockMini.Helpers;

public static class FolderPickerHelper
{
    [ComImport]
    [Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
    private class FileOpenDialogRCW { }

    [ComImport]
    [Guid("42f85136-db7e-439c-85f1-e4075d135fc8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileDialog
    {
        [PreserveSig]
        int Show(IntPtr hwndOwner);

        [PreserveSig]
        int SetFileTypes(uint cFileTypes, IntPtr rgFilterSpec);

        [PreserveSig]
        int SetFileTypeIndex(uint iFileType);

        [PreserveSig]
        int GetFileTypeIndex(out uint piFileType);

        [PreserveSig]
        int Advise(IntPtr pfde, out uint pdwCookie);

        [PreserveSig]
        int Unadvise(uint dwCookie);

        [PreserveSig]
        int SetOptions(uint fos);

        [PreserveSig]
        int GetOptions(out uint fos);

        [PreserveSig]
        int SetDefaultFolder(IntPtr psi);

        [PreserveSig]
        int SetFolder(IntPtr psi);

        [PreserveSig]
        int GetFolder(out IntPtr ppsi);

        [PreserveSig]
        int GetCurrentSelection(out IntPtr ppsi);

        [PreserveSig]
        int SetFileName([MarshalAs(UnmanagedType.LPWStr)] string pszName);

        [PreserveSig]
        int GetFileName(out IntPtr pszName);

        [PreserveSig]
        int SetTitle([MarshalAs(UnmanagedType.LPWStr)] string pszTitle);

        [PreserveSig]
        int SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string pszText);

        [PreserveSig]
        int SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string pszLabel);

        [PreserveSig]
        int GetResult(out IntPtr ppsi);

        [PreserveSig]
        int AddPlace(IntPtr psi, uint fdap);

        [PreserveSig]
        int SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string pszDefaultExtension);

        [PreserveSig]
        int Close(int hr);

        [PreserveSig]
        int SetClientGuid(ref Guid guid);

        [PreserveSig]
        int ClearClientData();

        [PreserveSig]
        int SetFilter(IntPtr pFilter);
    }

    [ComImport]
    [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        [PreserveSig]
        int BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppvOut);

        [PreserveSig]
        int GetParent(out IShellItem ppsi);

        [PreserveSig]
        int GetDisplayName(uint sigdnName, out IntPtr ppszName);

        [PreserveSig]
        int GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);

        [PreserveSig]
        int Compare(IShellItem psi, uint hint, out int piOrder);
    }

    private const uint FOS_PICKFOLDERS = 0x00000020;
    private const uint FOS_FORCEFILESYSTEM = 0x00000040;
    private const uint FOS_PATHMUSTEXIST = 0x00000800;
    private const uint SIGDN_FILESYSPATH = 0x80058000;

    public static string? SelectFolder(string title)
    {
        string? result = null;
        Exception? ex = null;

        var thread = new Thread(() =>
        {
            try
            {
                result = SelectFolderInternal(title);
            }
            catch (Exception e)
            {
                ex = e;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (ex != null)
        {
            System.Diagnostics.Debug.WriteLine($"FolderPicker error: {ex.Message}");
            return null;
        }

        return result;
    }

    private static string? SelectFolderInternal(string title)
    {
        IFileDialog? dialog = (IFileDialog?)new FileOpenDialogRCW();
        if (dialog == null)
            return null;

        try
        {
            uint options = 0;
            dialog.GetOptions(out options);
            options |= FOS_PICKFOLDERS | FOS_PATHMUSTEXIST | FOS_FORCEFILESYSTEM;
            dialog.SetOptions(options);

            if (!string.IsNullOrEmpty(title))
            {
                dialog.SetTitle(title);
            }

            int hr = dialog.Show(IntPtr.Zero);
            if (hr != 0)
                return null;

            IntPtr shellItemPtr;
            hr = dialog.GetResult(out shellItemPtr);
            if (hr != 0 || shellItemPtr == IntPtr.Zero)
                return null;

            try
            {
                IShellItem? shellItem = (IShellItem?)Marshal.GetObjectForIUnknown(shellItemPtr);
                if (shellItem == null)
                    return null;

                IntPtr ppszName;
                hr = shellItem.GetDisplayName(SIGDN_FILESYSPATH, out ppszName);
                if (hr == 0 && ppszName != IntPtr.Zero)
                {
                    string? path = Marshal.PtrToStringUni(ppszName);
                    Marshal.FreeCoTaskMem(ppszName);
                    return path;
                }

                return null;
            }
            finally
            {
                Marshal.Release(shellItemPtr);
            }
        }
        finally
        {
            if (dialog != null)
            {
                Marshal.ReleaseComObject(dialog);
            }
        }
    }
}
