using System.Runtime.InteropServices;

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
