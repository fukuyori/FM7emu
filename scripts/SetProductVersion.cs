// FM7emu build utility (MIT). Windows API declarations follow Windows SDK winbase.h.
// SAVESYS footer contract: ForthSigma 39e9fce3de4258941acc52a5192c0a3561351e26,
// src/host_saved_image.zig: SIGEND01 + little-endian u32 image_len + u64 base_len.
using System;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

public static class FM7ProductVersion
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr BeginUpdateResourceW(string name, bool deleteExisting);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool UpdateResourceW(IntPtr handle, IntPtr type, IntPtr name, ushort language, byte[] data, uint size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool EndUpdateResourceW(IntPtr handle, bool discard);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadLibraryExW(string name, IntPtr file, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr FindResourceExW(IntPtr module, IntPtr type, IntPtr name, ushort language);
    [DllImport("kernel32.dll")]
    static extern bool FreeLibrary(IntPtr module);

    static void Align(BinaryWriter writer) { while ((writer.BaseStream.Position & 3) != 0) writer.Write((byte)0); }
    static byte[] Block(string key, ushort valueLength, ushort type, byte[] value, params byte[][] children)
    {
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream, Encoding.Unicode))
        {
            writer.Write((ushort)0); writer.Write(valueLength); writer.Write(type);
            writer.Write(Encoding.Unicode.GetBytes(key + "\0")); Align(writer);
            writer.Write(value);
            foreach (var child in children) { Align(writer); writer.Write(child); }
            long length = stream.Length;
            if (length > ushort.MaxValue) throw new InvalidDataException("Version resource exceeds WORD length.");
            stream.Position = 0; writer.Write((ushort)length);
            return stream.ToArray();
        }
    }
    static byte[] Text(string key, string value)
    {
        return Block(key, checked((ushort)(value.Length + 1)), 1, Encoding.Unicode.GetBytes(value + "\0"));
    }
    static byte[] Resource(string textVersion)
    {
        var version = Version.Parse(textVersion);
        int build = Math.Max(version.Build, 0), revision = Math.Max(version.Revision, 0);
        foreach (int part in new[] { version.Major, version.Minor, build, revision })
            if (part > ushort.MaxValue) throw new ArgumentOutOfRangeException("Version", "Each version component must be 0..65535.");
        uint high = (uint)(version.Major << 16 | version.Minor), low = (uint)(build << 16 | revision);
        byte[] fixedInfo;
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            foreach (uint word in new uint[] { 0xFEEF04BD, 0x00010000, high, low, high, low,
                                               0x3f, 0, 0x00040004, 1, 0, 0, 0 }) writer.Write(word);
            fixedInfo = stream.ToArray();
        }
        var strings = Block("040904B0", 0, 1, Array.Empty<byte>(),
            Text("CompanyName", "fukuyori"), Text("FileDescription", "FM7emu"),
            Text("FileVersion", textVersion), Text("InternalName", "FM7emu"),
            Text("OriginalFilename", "FM7emu.exe"), Text("ProductName", "FM7emu"), Text("ProductVersion", textVersion));
        var stringInfo = Block("StringFileInfo", 0, 1, Array.Empty<byte>(), strings);
        var translation = Block("Translation", 4, 0, new byte[] { 0x09, 0x04, 0xB0, 0x04 });
        var variables = Block("VarFileInfo", 0, 1, Array.Empty<byte>(), translation);
        return Block("VS_VERSION_INFO", 52, 0, fixedInfo, stringInfo, variables);
    }
    public static void CopyWithVersion(string input, string output, string version)
    {
        input = Path.GetFullPath(input); output = Path.GetFullPath(output);
        if (String.Equals(input, output, StringComparison.OrdinalIgnoreCase) || File.Exists(output))
            throw new IOException("Input must remain unchanged; output must be a new file.");
        byte[] resource = Resource(version), original = File.ReadAllBytes(input);
        if (original.Length < 20 || Encoding.ASCII.GetString(original, original.Length - 20, 8) != "SIGEND01")
            throw new InvalidDataException("Expected an unsigned Sigma SAVESYS image footer.");
        uint imageLength = BitConverter.ToUInt32(original, original.Length - 12);
        ulong baseLength = BitConverter.ToUInt64(original, original.Length - 8);
        if (baseLength == 0 || baseLength > int.MaxValue || imageLength == 0 || baseLength + imageLength + 20 != (ulong)original.Length)
            throw new InvalidDataException("Invalid SAVESYS image dimensions.");
        int pe = BitConverter.ToInt32(original, 0x3c), optional = checked(pe + 24);
        if (pe < 64 || optional + 152 > (long)baseLength || BitConverter.ToUInt32(original, pe) != 0x4550 ||
            BitConverter.ToUInt16(original, optional) != 0x20b)
            throw new InvalidDataException("Expected a PE32+ SAVESYS executable.");
        // Reject signed input. Resource editing is performed before signing only.
        if (BitConverter.ToUInt64(original, optional + 144) != 0)
            throw new InvalidDataException("Input has a PE certificate table; sign only after setting product version.");
        string temporary = output + ".version-" + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                stream.Write(original, 0, checked((int)baseLength));
            // Remove old neutral/English version resource #1, if present. Other
            // resources are retained. Verification by the caller rejects stale versions.
            bool neutral = false, english = false;
            IntPtr module = LoadLibraryExW(temporary, IntPtr.Zero, 2); // AS_DATAFILE: never execute code.
            if (module == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            try {
                neutral = FindResourceExW(module, new IntPtr(16), new IntPtr(1), 0) != IntPtr.Zero;
                english = FindResourceExW(module, new IntPtr(16), new IntPtr(1), 0x409) != IntPtr.Zero;
            } finally { FreeLibrary(module); }
            IntPtr handle = BeginUpdateResourceW(temporary, false);
            if (handle == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                if (neutral && !UpdateResourceW(handle, new IntPtr(16), new IntPtr(1), 0, null, 0))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                if (english && !UpdateResourceW(handle, new IntPtr(16), new IntPtr(1), 0x409, null, 0))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                if (!UpdateResourceW(handle, new IntPtr(16), new IntPtr(1), 0x409, resource, (uint)resource.Length))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                if (!EndUpdateResourceW(handle, false)) throw new Win32Exception(Marshal.GetLastWin32Error());
                handle = IntPtr.Zero;
            }
            finally { if (handle != IntPtr.Zero) EndUpdateResourceW(handle, true); }
            using (var stream = new FileStream(temporary, FileMode.Append, FileAccess.Write))
            using (var writer = new BinaryWriter(stream))
            {
                ulong updatedBase = (ulong)stream.Length;
                writer.Write(original, checked((int)baseLength), checked((int)imageLength));
                writer.Write(Encoding.ASCII.GetBytes("SIGEND01")); writer.Write(imageLength); writer.Write(updatedBase);
            }
            File.Move(temporary, output); // No replacement of either source or existing output.
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
