using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace CydLan.Desktop;

internal static class TaskbarWindowProperties
{
    private static readonly Guid AppUserModel = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");
    internal static readonly PropertyKey RelaunchCommand = new(AppUserModel, 2);
    internal static readonly PropertyKey RelaunchIcon = new(AppUserModel, 3);
    internal static readonly PropertyKey RelaunchDisplayName = new(AppUserModel, 4);
    internal static readonly PropertyKey Id = new(AppUserModel, 5);

    internal static IPropertyStore? Open(IntPtr window)
    {
        Guid interfaceId = typeof(IPropertyStore).GUID;
        return SHGetPropertyStoreForWindow(window, in interfaceId, out var store) >= 0 ? store : null;
    }

    /// <summary>The shell resource and stable taskbar group key for the current logo.</summary>
    internal static (string Resource, string LogoKey) CurrentIcon(string executable)
    {
        if (ThemeManager.CustomAppIcon is not BitmapSource source) return (executable + ",0", "Default");
        int stride = (source.PixelWidth * source.Format.BitsPerPixel + 7) / 8;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        string logoKey = Convert.ToHexString(SHA256.HashData(pixels));
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CydLan", "taskbar-icons");
        Directory.CreateDirectory(folder);
        string iconPath = Path.Combine(folder, logoKey + ".ico");
        if (!File.Exists(iconPath))
        {
            string draft = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var icon = App.MakeIcon(source.PixelWidth))
                using (var output = File.Create(draft))
                    icon.Save(output);
                File.Move(draft, iconPath, overwrite: true);
            }
            finally { File.Delete(draft); }
        }
        return (iconPath + ",0", logoKey);
    }

    internal static bool ApplyIcon(IPropertyStore store, string executable, bool preview, (string Resource, string LogoKey) icon)
    {
        var lab = (System.Windows.Application.Current as App)?.LabAddress;
        string suffix = preview ? ".Preview" : lab is null ? "" : ".Lab";
        string arguments = preview ? " --preview" : lab is null ? "" : $" --lab {lab}";
        // Explorer can keep the old icon for an existing group even after its resource path changes.
        // Publish the new resource before assigning the group for that logo.
        return Set(store, RelaunchCommand, $"\"{executable}\"{arguments}") &&
               Set(store, RelaunchDisplayName, "CydLan") &&
               Set(store, RelaunchIcon, icon.Resource) &&
               Set(store, Id, $"CydLan.Desktop{suffix}.Logo.{icon.LogoKey}");
    }

    internal static void Clear(IPropertyStore store)
    {
        Set(store, Id, null);
        Set(store, RelaunchIcon, null);
        Set(store, RelaunchCommand, null);
        Set(store, RelaunchDisplayName, null);
        Marshal.ReleaseComObject(store);
    }

    /// <summary>Gives a top-level window the current logo on its taskbar button until it closes.</summary>
    internal static void Brand(Window window)
    {
        IPropertyStore? store = null;
        window.SourceInitialized += (_, _) =>
        {
            if (Environment.ProcessPath is not { } executable) return;
            try
            {
                store = Open(new WindowInteropHelper(window).Handle);
                if (store is null) return;
                ApplyIcon(store, executable, preview: false, CurrentIcon(executable));
            }
            catch (IOException) { } // The window still shows its own icon if the shell icon cannot be cached.
            catch (UnauthorizedAccessException) { }
            catch (COMException) { }
        };
        window.Closing += (_, args) =>
        {
            if (args.Cancel || store is null) return;
            Clear(store);
            store = null;
        };
    }

    internal static bool Set(IPropertyStore store, PropertyKey key, string? value)
    {
        var property = new PropertyValue();
        if (value is not null)
        {
            property.Type = (ushort)VarEnum.VT_LPWSTR;
            property.Pointer = Marshal.StringToCoTaskMemUni(value);
        }
        try { return store.SetValue(in key, in property) >= 0; }
        finally { Marshal.FreeCoTaskMem(property.Pointer); }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal readonly struct PropertyKey(Guid format, uint id)
    {
        private readonly Guid formatId = format;
        private readonly uint propertyId = id;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyValue
    {
        public ushort Type;
        private ushort reserved1, reserved2, reserved3;
        public IntPtr Pointer;
        private IntPtr padding;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(in PropertyKey key, out PropertyValue value);
        [PreserveSig] int SetValue(in PropertyKey key, in PropertyValue value);
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(IntPtr window, in Guid interfaceId,
        [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? store);
}
